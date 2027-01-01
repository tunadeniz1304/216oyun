using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bina olaylarının (OLAYLAR.md 2. grup) bütün sayıları. Yıpranmanınkiler WearNumbers içinde.
    /// Hepsi öneri: MASTER'da ve kararlarda sayı yok, denge işi (#343) burayı ayarlar. Diziler 1., 2. ve 3. mekân içindir.
    public static class BuildingNumbers
    {
        // 2.1 arıza ve 2.2 çark
        public const float StopSeconds = 20, WheelSeconds = 20;
        public const int WheelTrust = 5;
        // 2.5 tesisat: eski borularla ihtimal iki katıdır (VenueNumbers.BurstsWithOldPipes)
        public const float PipeChance = .04f, PipeSeconds = 25;
        // Bedeller üç mekânın gecelik kârıyla orantılı (#547, #652, #1162: docs/DENGE.md #1010 kârı $850/$4.122/$18.918).
        public static readonly int[] Plumber = { 90, 400, 2050 };
        // 2.6 komşu
        public static readonly int[] Soundproofing = { 350, 1650, 8250 }, Gift = { 90, 400, 2050 };
        public const int GiftNights = 7, NoiseHeat = 8;
        // 2.8 kira
        public const float RaiseShare = .2f;
        /// Pazarlık tutmazsa zam bu kadar olur: kabul etmenin de bir sebebi olsun (#418).
        public const float HardRaiseShare = .3f;
        public const int MostRaises = 3, RentCooldown = 10;
        /// Ev sahibi, dün gece en az bu kadar kâr varsa gelir: üç mekânda da gecelik kârın ~%35'i (#1234).
        public static readonly int[] GoodNight = { 300, 1450, 6600 };
        /// Pazarlığın tutma ihtimali itibarın yüzdesidir, bu sınırlar içinde.
        public const float HaggleLeast = .1f, HaggleMost = .9f;
        /// #1162: bina bedeli de kira gibi büyür; 2. ve 3. mekânda kendini yine ~14-30 gecede çıkarır.
        public static readonly int[] BuildingPrice = { 1500, 9000, 26000 };
        /// Öneri (#688): ev sahibi binayı adı iyi olana satar. İtibar 50'de %35, 100'de %60. Eskiden hep %50 idi, pazarlıktan her zaman iyiydi.
        public static float SellChance(float reputation) => Mathf.Clamp(.1f + reputation / 200, .1f, .6f);

        public static int ByTier(int[] list, int tier) => list[Mathf.Clamp(tier, 1, list.Length) - 1];
    }

    /// Binanın kendi durumu: su basan oda, ses yalıtımı, ev sahibinin zamları. Olay sınıfları kayda girmediği için burada durur.
    /// Her mekânın binası ayrı saklanır (tier), eski mekân çalışmaya devam edince (#333) onunki de bilinir.
    public class Building : GameSystem<Building.Save>
    {
        [Serializable] public class House
        {
            public int tier, raises, calmUntil;
            public bool quiet, owned;
            /// Tutmayan pazarlıkların olağan zamma eklediği pay.
            public float extra;
        }
        [Serializable] public class Save { public List<House> houses = new(); }

        /// Kiranın çarpanı: her zam +0.2 (pazarlık tutmazsa +0.3), bina satın alındıysa 0. Mekânın kirasını yazan iş (#316): (mekân kirası + Rooms.Rent) * G.Value(Building.RentTimes)
        public static readonly Mod RentTimes = new("Rent", 1);

        /// Gece sonunda en son: su basan oda, geceyi kapanışta sayan sistemler için de kapalıdır.
        public override int Order => 30;

        House Of(int tier)
        {
            var h = Data.houses.Find(x => x.tier == tier);
            if (h == null) Data.houses.Add(h = new House { tier = tier });
            return h;
        }
        House Here => Of(G.Venue?.tier ?? 1);

        // ---------- kira ----------
        /// Bir mekânın kira çarpanı.
        public float RentTimesOf(int tier) => Data.houses.Find(x => x.tier == tier) is not { } h ? 1 : h.owned ? 0 : 1 + h.raises * BuildingNumbers.RaiseShare + h.extra;
        public bool CanRaise => !Here.owned && Here.raises < BuildingNumbers.MostRaises;
        /// hard: pazarlık tutmadı, zam daha büyük.
        public void Raise(bool hard = false)
        {
            if (!CanRaise) return;
            Here.raises++;
            if (hard) Here.extra += BuildingNumbers.HardRaiseShare - BuildingNumbers.RaiseShare;
        }
        public void BuyBuilding() => Here.owned = true;

        public override void Mods(ModSheet m)
        {
            if (G.Venue != null) m.Times(RentTimes, RentTimesOf(G.Venue.tier), "Landlord");
        }

        // ---------- komşu ----------
        public bool Soundproof => Here.quiet;
        /// Hediyeden sonra bir süre ses çıkmaz.
        public bool Calm => Here.quiet || G.Night < Here.calmUntil;
        public void Quiet() => Here.quiet = true;
        public void Sweeten() => Here.calmUntil = StaffEventTuning.Until(G, BuildingNumbers.GiftNights);

        // ---------- su basan oda ----------
        public const string Water = "Flooded";
        /// Su basmış oda, yoksa null. Kaydedilmez: sabaha kurur.
        public RoomKind? Flooded { get; private set; }
        public static bool IsFlooded(RoomKind room) => Game.I?.Find<Building>()?.Flooded == room;

        /// Odadaki hiçbir şey çalışmaz.
        public override string OutOfUse(ItemData d) => Flooded is { } room && Rooms.Area(room) is { } area && area.Contains(HallPlan.Spot(G.Venue.hall, d)) ? Water : null;

        public void Flood(RoomKind room)
        {
            VenueStats.DuringNight(G, () => Flooded = room);
            FloodView.Show(this, G);
        }
        public void Dry() => VenueStats.DuringNight(G, () => Flooded = null);

        public override void NightStart() => Flooded = null;
        public override void NightEnd(NightReport report) => Flooded = null;
        public override void MovedIn() => Flooded = null;

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            if (G.Venue == null) return;
            m.Row("Rent", () => "x" + VenueStats.Number(G.Value(RentTimes)));
            m.Row("Neighbour", () => Soundproof ? "soundproof" : Calm ? $"calm until night {Here.calmUntil}" : "can complain");
            m.Button("Forget the landlord and the neighbour", () => Data.houses.Remove(Here));
        }
    }

    // ---------- 2.1 ve 2.2: yıpranan eşya ----------

    /// Bir eşyaya bağlı arıza. Hangi eşya olduğunu Wear söyler; F1'den gelirse en yıpranmışı.
    public abstract class WearEvent : InstantEvent
    {
        static readonly Role[] technician = { Role.Technician };

        protected Wear Wear => G.Find<Wear>();
        protected ItemData Item(Live e) => G.Venue.hall.items.Find(i => i.id == e.item);
        protected abstract bool Fits(ItemData d);

        public override Role[] Helpers => technician;
        public override Act Work => Act.Fix;
        public override float WorkSeconds => Wear.WorkSeconds(G) * StaffHelp.RepairTimes(G, G.Venue.hall.items.Find(i => i.id == worn));
        int worn; // aynı anda tek arıza sürer

        public override bool Place(Live e)
        {
            if (Wear == null || G.Venue == null) return false;
            var d = Wear.Due != 0 ? G.Venue.hall.items.Find(i => i.id == Wear.Due) : Wear.Worst(Fits);
            if (d == null || !Fits(d)) return false;
            e.item = worn = d.id;
            return true;
        }
    }

    /// 2.1 Makine arızası: eşya durur. Tıklanınca fiyatının beşte birine tamir edilir, teknisyen varsa bedava kendisi yapar.
    /// Bakılmazsa gece boyu kapalı kalır; gündüz panelinden (ya da işe alınan teknisyenle) onarılana kadar da çalışmaz.
    public class BreakdownEvent : WearEvent
    {
        public override string Id => "2.1";
        public override Ico Icon => Ico.Wrench;
        public override float Seconds => BuildingNumbers.StopSeconds;
        public override int Cost(Live e) => Wear.TechnicianCanGo(G, e) ? 0 : Wear.RepairPrice(Item(e));
        protected override bool Fits(ItemData d) => !Wear.IsWheel(d);

        public override bool Place(Live e)
        {
            if (!base.Place(e)) return false;
            var d = Item(e);
            Wear.Stop(d);
            string it = ItemNames.InText(d);
            Say(($"The {it} has stopped. Click to repair it.", $"A few turns of the wrench and the {it} works again.", $"The {it} stays out of use for the rest of the night."));
            return true;
        }

        public override string Hint(Live e) => e.Told > 0 ? Text.hint.Replace("Click to repair it.", $"Repair for {Lang.Money(e.Told)}.") : Text.hint;

        /// Ortak yazı "a machine" der ve ışıktan söz eder; klimaya, lavaboya uymaz. Aynı anda tek arıza sürdüğü için duranın adı yazılır, gece bitince ortak yazı geri gelir.
        void Say((string hint, string solved, string missed) t) => (Text.hint, Text.solved, Text.missed) = t;
        static readonly (string, string, string) shared;
        static BreakdownEvent() { var t = EventTexts.Get("2.1"); shared = (t.hint, t.solved, t.missed); } // ilk arızadan önce
        public override void NightEnd(NightReport report) => Say(shared);

        public override bool Over(Live e) => Item(e)?.broken != true;
        public override void Solved(Live e) { if (Item(e) is { } d) Wear.Fix(d); }
    }

    /// 2.2 Rulet çarkı kaydı: masa çalışmaya devam eder, bakılmazsa müşteriler fark eder ve güven düşer. Ayarlamak bedavadır ama çarkı yenilemez: panelden tamir edilene kadar yine kayabilir.
    public class DriftEvent : WearEvent
    {
        public override string Id => "2.2";
        public override int MinTier => 2;
        public override Ico Icon => Ico.Bang;
        public override float Seconds => BuildingNumbers.WheelSeconds;
        protected override bool Fits(ItemData d) => Wear.IsWheel(d);

        public override void Missed(Live e) => G.Add(Stat.Trust, -BuildingNumbers.WheelTrust, "Leaning wheel");
    }

    // ---------- 2.5 ----------

    /// 2.5 Tesisat patlaması: alınmış odalardan birini su basar, oda kapanır. Tamirci çağrılmazsa gece boyu kapalı kalır.
    /// Ana salonu su basmaz: bütün oyunlar orada, gece biterdi.
    public class PipeEvent : InstantEvent
    {
        static readonly Role[] technician = { Role.Technician };

        public override string Id => "2.5";
        public override Ico Icon => Ico.Drop;
        public override float IconHeight => 1.2f;
        public override float Seconds => BuildingNumbers.PipeSeconds;
        public override float Chance => BuildingNumbers.PipeChance * G.Value(Renovation.PipeBurst) * (Rain.CurrentSeason(G) == Season.Winter ? 1.35f : 1f);
        public override Role[] Helpers => technician;
        public override Act Work => Act.Fix;
        public override float WorkSeconds => Wear.WorkSeconds(G);
        public override int Cost(Live e) => Wear.TechnicianCanGo(G, e) ? 0 : BuildingNumbers.ByTier(BuildingNumbers.Plumber, G.Venue.tier);

        Building Building => G.Find<Building>();

        public override bool CanHappen() => Rooms.Owned.Exists(r => Rooms.Ready(r.kind));

        public override bool Place(Live e)
        {
            var rooms = Rooms.Owned.FindAll(r => Rooms.Ready(r.kind));
            if (Building == null || Building.Flooded != null || rooms.Count == 0) return false;
            var room = rooms[G.Dice("pipe").Next(rooms.Count)].kind;
            e.spot = Rooms.Area(room).Value.center;
            if (World.I && Crowd.I && World.I.nav.Nearest(e.spot, 2.5f, out var free, Mathf.Max(1, World.I.nav.Region(Crowd.I.DoorInside)))) e.spot = free; // üstünde eşya olabilir
            Building.Flood(room);
            G.Find<Memories>()?.Remember(Memories.BurstPipe);
            return true;
        }

        public override string Hint(Live e) => "Water everywhere! " + (e.Told > 0 ? $"Plumber for {Lang.Money(e.Told)}." : "Send your technician.");

        public override void Solved(Live e) => Building.Dry();
    }

    // ---------- 2.6 ----------

    /// 2.6 Komşular gürültüden şikâyetçi. Onarılmış duvar seyrekleştirir, ses yalıtımı bitirir.
    public class NoiseEvent : CardEvent
    {
        public override string Id => "2.6";
        public override string Default => "ignore";
        public override StatChange[] Effects(string key) => key == "ignore" ? new[] { Change(Stat.Heat, BuildingNumbers.NoiseHeat) } : None;
        public override string Note(string key) => key switch
        {
            "gift" => $"No complaints for {BuildingNumbers.GiftNights} nights",
            "soundproof" => "No more noise complaints here",
            _ => null
        };
        public override float Weight => G.Value(Renovation.Complaints);

        Building Building => G.Find<Building>();

        public override bool MayHappen() => Building is { Calm: false };
        public override bool CanHappen() => MayHappen() && G.Phase == Phase.Night &&
            G.Find<NightShift>()?.Sim is { } sim && (sim.Inside.Count > 0 || sim.Plan.tables.Exists(t => t.hands > 0));

        public override int Cost(string key) =>
            key == "soundproof" ? BuildingNumbers.ByTier(BuildingNumbers.Soundproofing, G.Venue.tier) :
            key == "gift" ? BuildingNumbers.ByTier(BuildingNumbers.Gift, G.Venue.tier) : 0;

        /// Hediye geçicidir: ne kadar sürdüğü seçmeden önce yazsın.
        public override string Fill(string text) => EventTexts.At(G.Venue.tier, text);
        /// Bodrumun üstünde komşu değil otelin müşterisi var.
        public override string SpeakerName => G.Venue.tier >= 3 ? "The hotel guest" : base.SpeakerName;
        public override Look MakeFace() => G.Venue.tier >= 3 ? EventFaces.HotelGuest : base.MakeFace();

        public override string WhyNot(string key) => key == "soundproof" && Building?.Soundproof == true ? "Already done" : null;

        public override Outcome Choose(string key)
        {
            if (key == "soundproof") Building?.Quiet();
            else if (key == "gift") Building?.Sweeten();
            else G.Add(Stat.Heat, BuildingNumbers.NoiseHeat, "Noise complaint");
            return Outcome.Done;
        }
    }

    // ---------- 2.8 ----------

    /// 2.8 Bina sahibi kirayı artırıyor. Pazarlık itibara bağlıdır; bina satılırsa kira biter.
    public class RentEvent : CardEvent
    {
        public override string Id => "2.8";
        public override string Default => "accept";
        public override int MinTier => 2;
        public override int Cooldown => BuildingNumbers.RentCooldown;

        Building Building => G.Find<Building>();
        int Price => BuildingNumbers.ByTier(BuildingNumbers.BuildingPrice, G.Venue.tier);

        /// İşler iyiyse: dün gece kârlı geçti. Taşınılan gün gelmez, o kâr eski mekânındı.
        public override bool CanHappen() =>
            Building is { CanRaise: true } && G.Report != null && G.Report.night >= G.Venue.moved && G.Report.Profit >= BuildingNumbers.ByTier(BuildingNumbers.GoodNight, G.Venue.tier);

        public override bool Prepare() => Building == null || Building.CanRaise;

        /// Yazının sonuna eklenen: istenen zam, sonra kiranın yeni hâli.
        string more = "";
        public override void Shown() => more = $" I want {Odds(BuildingNumbers.RaiseShare)} more.";
        public override string Fill(string text) =>
            Array.Exists(Text.options, o => o.label == text) ? text : EventTexts.At(G.Venue.tier, text) + more;
        public override float? Chance(string key) => key switch
        {
            "buy" => BuildingNumbers.SellChance(G.Get(Stat.Reputation)),
            "haggle" => HaggleChance(G.Get(Stat.Reputation)),
            _ => null
        };
        public override StatChange[] Effects(string key) => key == "buy" ? new[] { Change(Stat.Cash, -Price) } : None;
        public override string Note(string key) => key switch
        {
            "buy" => "No more rent here",
            "haggle" => "Rent stays the same",
            _ => $"Rent +{Odds(RaiseOf(key))}"
        };
        public override string FailNote(string key) => key == "accept" ? null : $"Rent +{Odds(RaiseOf(key))}";
        static float RaiseOf(string key) => key is "haggle" or "buy" ? BuildingNumbers.HardRaiseShare : BuildingNumbers.RaiseShare;
        /// Teklif tutmazsa ne olacağı seçmeden önce de okunur (#496).
        public override string WhyNot(string key) => key == "buy" && G.Cash < Price ? "Not enough cash" : null;

        public static float HaggleChance(float reputation) => Mathf.Clamp(reputation / 100, BuildingNumbers.HaggleLeast, BuildingNumbers.HaggleMost);

        public override Outcome Choose(string key)
        {
            more = "";
            if (key == "haggle" && G.Dice("rent").NextDouble() < HaggleChance(G.Get(Stat.Reputation))) return Outcome.Done;
            if (key == "buy" && G.Dice("building").NextDouble() < BuildingNumbers.SellChance(G.Get(Stat.Reputation)))
            {
                G.Add(Stat.Cash, -Price, "The building");
                Building?.BuyBuilding();
                more = " You pay no rent here any more.";
                return Outcome.Done;
            }
            Building?.Raise(key is "haggle" or "buy");
            more = $" You pay {Odds(RaiseOf(key))} more from now on.";
            return key == "accept" ? Outcome.Done : Outcome.Failed;
        }
    }
}
