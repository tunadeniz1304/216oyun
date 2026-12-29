using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Çekilişin arabaları. Sayı, standın çeşididir (ItemData.variant): 0 boş stand.
    public enum RaffleCar { None, City, Classic, Sport }

    /// Araba çekilişinin sayıları (#987): öneri, üçü de botla ölçüldü (docs/DENGE.md).
    public static class RaffleNumbers
    {
        public const int MinTier = 3, Nights = 7;
        public class Row
        {
            public RaffleCar car; public string key;
            public int price;
            /// Tutma ihtimali; 1: güvenli araba. good ve poor: tutarsa ve tutmazsa müşteri çarpanı.
            public float chance, good, poor;
            /// Araba salondayken soygun şansına eklenen pay (#994, arabaya göre #1235). Güvenlik odasında ekranların başında biri varsa yarısı.
            public float robbery;
            /// Zarın iki yüzünün ortalaması: arabanın beklenen müşteri çarpanı.
            public float Average => chance * good + (1 - chance) * poor;
        }
        public static readonly Row[] All =
        {
            new() { car = RaffleCar.City, key = "city", price = 4000, chance = 1, good = 1.1f, poor = 1.1f, robbery = 0 },
            new() { car = RaffleCar.Classic, key = "classic", price = 8000, chance = .6f, good = 1.3f, poor = 1.05f, robbery = .5f },
            new() { car = RaffleCar.Sport, key = "sport", price = 13000, chance = .5f, good = 1.6f, poor = 1.05f, robbery = 1 },
        };
        public static Row Of(RaffleCar car) => Array.Find(All, r => r.car == car);
        public static Row Of(string key) => Array.Find(All, r => r.key == key);
        /// Kart kasada bu kadar varken gelir: üç araba da alınabilsin, salon da gelen kalabalığı kazanca çevirecek kadar kurulmuş olsun.
        public const int Ready = 16000;
        static string Guests(float times) => $"+{Mathf.RoundToInt((times - 1) * 100)}%";
        /// Zar tutarsa (hit) ya da tutmazsa ne olur? Tutanın yanında ortalama da yazar: üç araba aynı ölçüyle karşılaştırılsın (#1235).
        public static string Say(Row r, bool hit) => $"{Guests(hit ? r.good : r.poor)} guests for {Nights} nights" +
            (hit && r.chance < 1 ? $", {Guests(r.Average)} on average" : "") + Thieves(r);
        static string Thieves(Row r) => r.robbery <= 0 ? "" : r.robbery < 1 ? ". Draws thieves" : ". Draws many thieves";
        /// Son gecenin kaçıncı saniyesinde numara okunur (Tuning.NightLength içinde).
        public const float DrawAt = 58;
    }

    /// Bir hafta süren araba çekilişi (#987). Kart 3. mekânda bir kez gelir; araba standı kutuya konur, salonda durduğu her gece daha çok müşteri çeker.
    /// Yedinci gecenin sonunda araba kazananıyla gider, boş stand kutuya döner.
    public class CarRaffle : GameSystem<CarRaffle.Save>
    {
        /// asked: kart cevaplandı. car: süren çekilişin arabası. nights: standın salonda geçirdiği geceler. back: boş stand sabah kutuya girecek.
        [Serializable] public class Save { public bool asked, hit, back; public RaffleCar car; public int nights; }

        public const string Card = "9.9", Why = "Car raffle";

        /// Kartları kuran Events'ten (20) ve gecenin planını kuran NightShift'ten sonra, giderlerden (Costs 40) önce.
        public override int Order => 25;

        LayoutData Hall => G.Venue?.hall;
        static bool HasCar(ItemData d) => d.type == CarStand.Type && d.variant > 0;
        /// Çekiliş sürüyor mu? Stand kutudayken de sürer, gece sayılmaz.
        public bool Running => Data.car != RaffleCar.None;
        /// Araba salonda sergileniyor: çekiliş bu gece müşteri çeker.
        public bool OnShow => Running && G.Venue != null && !G.OnBoat && Hall.items.Exists(HasCar);
        public int NightsLeft => Running ? RaffleNumbers.Nights - Data.nights : 0;
        RaffleNumbers.Row Row => RaffleNumbers.Of(Data.car);

        /// Çekilişsiz geceyle karşılaştırırken kapatılır (NightShift.Compare).
        bool off;
        /// Bu gecenin müşterilerinin çekiliş için gelen payı.
        float share;
        bool tonight;
        /// Son gecede arabanın getirdiği para, araba salonda değilse null. Last: o çekilişin arabası. Denge botu okur.
        internal int? Tonight { get; private set; }
        internal (RaffleCar car, bool hit) Last { get; private set; }

        // ---------- kart ----------
        internal bool CanAsk => !Data.asked && !Running && G.Venue?.tier >= RaffleNumbers.MinTier;
        bool TimeLeft => G.Core.endless || G.Night + RaffleNumbers.Nights - 1 <= Tuning.Nights;

        public override void DayStart()
        {
            if (Data.back) SendHome();
            if (Running) KeepOne();
            // İlk sabah evin tarzı sorulur; çekiliş ertesi günlerin kart sorulmayan ilk sabahına kalır.
            if (CanAsk && TimeLeft && !G.OnBoat && G.Night > G.Venue.moved && G.Cash >= RaffleNumbers.Ready && G.Find<Events>() is { } events && events.Data.waiting.Count == 0)
                events.Data.waiting.Add(Card);
        }

        /// Kartta bir araba seçildi. true: araba tuttu.
        internal bool Begin(RaffleCar car)
        {
            Data.asked = true;
            if (car == RaffleCar.None) return true;
            Data.car = car;
            Data.nights = 0;
            Data.hit = G.Dice("car raffle").NextDouble() < Row.chance;
            KeepOne();
            return Data.hit;
        }

        public override void Mods(ModSheet m)
        {
            if (Crowd > 1) m.Times(Mod.Demand, Crowd, Why);
            if (OnShow) m.Times(Press.RobberyTimes, 1 + Row.robbery * (Guarded ? .5f : 1), Why);
        }
        /// Güvenlik odası çalışıyor mu: oda var, masasında bir fedai oturuyor.
        bool Guarded => Rooms.Ready(RoomKind.Security) && SecurityRoom.Manned(G);
        /// Çekilişin müşteri çarpanı, araba salonda değilse 1. Ayakta bakana yer gerekmediği için salonun tavanı da bu kadar yükselir (NightShift.Plan).
        internal float Crowd => off || !OnShow ? 1 : Data.hit ? Row.good : Row.poor;

        /// Arabanın bu gece çektiği hırsızların beklenen zararı. Denge botu okur.
        internal float ThievesCost()
        {
            float times = 1 + Row.robbery * (Guarded ? .5f : 1);
            return RobberyEvent.Risk(G) * (1 - 1 / times) * (1 - RobberyEvent.Block(G)) * RobberyEvent.LossOf(G);
        }

        // ---------- stand ----------
        static ItemData NewStand(LayoutData l, RaffleCar car)
        {
            var d = Catalog.Get(CarStand.Type).NewData();
            (d.id, d.variant) = (l.nextId++, (int)car);
            return d;
        }

        /// Ekrandaki salonda geri alma listesi de aynı değişikliği görür.
        void Change(Action<LayoutData> change)
        {
            if (World.I && World.I.data == Hall) World.I.Extend(change); else change(Hall);
        }

        /// Çekilişin tek bir standı vardır: silinen ya da eski mekânda kalan stand kutuya yeniden gelir.
        void KeepOne()
        {
            if (G.Venue == null || Hall.items.Exists(HasCar) || Hall.box.Exists(HasCar)) return;
            int id = 0;
            Change(l =>
            {
                var d = NewStand(l, Data.car);
                if (id == 0) id = d.id; else d.id = id; // geri alma listesinde de aynı numara
                l.nextId = Mathf.Max(l.nextId, id + 1);
                l.box.Add(d);
            });
        }

        /// Araba gitti, boş stand kutuya döner.
        void SendHome()
        {
            Data.back = false;
            if (G.Venue == null || Hall.items.Find(i => i.type == CarStand.Type) is not { } d) return;
            if (World.I && World.I.data == Hall) { World.I.PutInBox(d.id); World.I.ClearUndo(); }
            else { Hall.items.Remove(d); Hall.box.Add(d); }
        }

        // ---------- gece ----------
        public override void NightStart()
        {
            share = 0;
            Tonight = null;
            drawing = -1;
            Dim = 0;
            tonight = OnShow;
            if (!tonight || G.Find<NightShift>() is not { } shift) return;
            var (before, after) = shift.Compare(ref off, true, false);
            share = Mathf.Max(0, after.guests - before.guests) / (float)Mathf.Max(1, after.Total);
        }

        public override void NightEnd(NightReport report)
        {
            if (!tonight) return;
            tonight = false;
            int brought = Mathf.RoundToInt(share * report.FromGuests);
            Tonight = brought;
            Last = (Data.car, Data.hit);
            if (brought > 0) report.good.Add($"The car brought in {Lang.Money(brought)}.");
            if (++Data.nights < RaffleNumbers.Nights) return;
            Leave(); // geceyi atlayan ya da erken kapatan oyuncunun arabası da gider
            Data.car = RaffleCar.None;
            Data.back = true;
            Dim = 0;
        }

        // ---------- son gece ----------
        /// Salon ne kadar kararsın (0-1)? GameRunner okur.
        public static float Dim { get; private set; }
        const float Dark = .75f, Read = 1.3f, Go = 3.4f, Light = 4.6f;
        /// Kısa anın saniyesi. -1: başlamadı.
        float drawing = -1;
        bool LastNight => tonight && Data.nights == RaffleNumbers.Nights - 1;

        public override void Tick(float dt)
        {
            if (!LastNight || G.Skipping) { Dim = 0; return; }
            if (drawing < 0)
            {
                if (G.Clock < RaffleNumbers.DrawAt) return;
                drawing = 0;
                Dim = Dark;
                Sfx.Play("bell");
                return;
            }
            if (drawing > Light) return;
            float was = drawing;
            drawing += dt / Mathf.Max(1, Sim.Speed); // hızlandırılmış gecede de okunacak kadar sürer
            if (was < Read && drawing >= Read) Win();
            if (was < Go && drawing >= Go) Leave(true);
            if (drawing >= Light) Dim = 0;
        }

        void Win()
        {
            int number = G.Dice("car number").Next(100, 1000);
            if (Hud.I) Hud.I.Toast($"Number {number} wins the car!", true);
            Sfx.Play("cheer");
            var floor = G.Find<NightFloor>();
            var inside = G.Find<NightShift>()?.Sim?.Inside;
            if (floor == null || inside == null) return;
            // Standa en yakın müşteri kazanır: ışık oradayken görünsün.
            Agent winner = null;
            var at = Stand is { } item && item ? item.transform.position : Vector3.zero;
            foreach (var g in inside)
                if (floor.BodyOf(g) is { } a && a && !a.wantsOut && (!winner || (a.transform.position - at).sqrMagnitude < (winner.transform.position - at).sqrMagnitude)) winner = a;
            if (!winner) return;
            winner.Celebrate(2.6f);
            WinSpark.Show(winner.transform.position + Vector3.up * 1.9f);
        }

        PlacedItem Stand
        {
            get
            {
                if (!World.I || World.I.data != Hall || Hall.items.Find(HasCar) is not { } d) return null;
                return World.I.items.TryGetValue(d.id, out var item) ? item : null;
            }
        }

        /// Araba standdan iner. shown: ekranda, küçük bir ışıkla.
        void Leave(bool shown = false)
        {
            if (Hall?.items.Find(HasCar) is not { } d) return;
            if (shown && Stand is { } item && item)
            {
                WinSpark.Show(item.transform.position + Vector3.up);
                Sfx.Play("vip");
            }
            var empty = d.Clone();
            empty.variant = 0;
            if (World.I && World.I.data == Hall) World.I.Replace(empty, false); else Hall.items[Hall.items.IndexOf(d)] = empty;
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Ask for the car raffle", () =>
            {
                if (Running) { Hud.I.Toast("A raffle is running"); return; }
                Data.asked = false;
                if (G.Cash < RaffleNumbers.Ready) G.Add(Stat.Cash, RaffleNumbers.Ready, "Dev menu");
                m.Toggle();
                if (!G.Find<Events>().Open(Card)) Hud.I.Toast("Only by day, in venue 3");
            });
            m.Button("Last raffle night", () =>
            {
                if (!Running) { Hud.I.Toast("No raffle now"); return; }
                Data.nights = RaffleNumbers.Nights - 1;
                Hud.I.Toast("The car goes tonight");
            });
            m.Row("Car raffle", () => Running ? $"{Data.car}, {NightsLeft} nights left" : Data.asked ? "Over" : "Not asked");
        }
    }

    /// 9.9 Araba çekilişi: hangi araba?
    public class CarEvent : CardEvent
    {
        public override string Id => CarRaffle.Card;
        public override int MinTier => RaffleNumbers.MinTier;
        /// Zarla gelmez, CarRaffle bir kez sorar.
        public override float Weight => 0;
        public override bool Morning => true;
        public override string Default => "no";
        CarRaffle Raffle => G.Find<CarRaffle>();
        public override bool Prepare() => Raffle?.CanAsk == true;
        public override int Cost(string key) => RaffleNumbers.Of(key)?.price ?? 0;
        /// Tutmasa da parası ödenmiştir.
        public override StatChange[] FailEffects(string key) => RaffleNumbers.Of(key) is { chance: < 1 } r ? new[] { Change(Stat.Cash, -r.price) } : None;
        public override float? Chance(string key) => RaffleNumbers.Of(key) is { chance: < 1 } r ? r.chance : null;
        public override string Note(string key) => RaffleNumbers.Of(key) is { } r ? RaffleNumbers.Say(r, true) : null;
        public override string FailNote(string key) => RaffleNumbers.Of(key) is { chance: < 1 } r ? RaffleNumbers.Say(r, false) : null;
        public override Outcome Choose(string key) => Raffle.Begin(RaffleNumbers.Of(key)?.car ?? RaffleCar.None) ? Outcome.Done : Outcome.Failed;
    }
}
