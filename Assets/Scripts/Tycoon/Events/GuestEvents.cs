using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Özel müşteri olaylarının (OLAYLAR.md 6.2-6.7) bütün sayıları. Hepsi öneri, denge işi (#343) burayı ayarlar.
    public static class SpecialTuning
    {
        // 6.2 VIP kapıda: ihtimal itibarla artar, ilk balinadan sonra VIP'ler daha sık gelir (6.5 de)
        public const float DoorSeconds = 18, DoorChance = .6f, AfterWhale = 1.5f;
        public const int WelcomeReputation = 2;
        // 6.3 jackpot: ihtimal çalışan makine başına. Sıra da tek makineler de aynı sayılır (#549)
        public static readonly int[] Jackpot = { 600, 2800, 13500 };   // mekâna göre, gecelik kârın ~%70'i (#652, #1234)
        public const float JackpotPerSlot = .01f, JackpotMost = .12f, PayAfter = 1.5f, LightSeconds = 6, WinnerStay = 4;
        public const int PaidTrust = 3, PaidReputation = 2;
        /// Öneri (#742): taksitle de olsa ödeyen sözünü tutmuştur; hemen ödeyenden az kazanır.
        public const int PartsTrust = 1, PartsReputation = 1;
        /// Öneri (#743): kasası jackpota dar gelen salonda jackpot daha sık çıkar. Yoksa 6.4 kartını oyuncuların çoğu hiç görmüyordu.
        public const float ShortCash = 2.5f;
        // 6.4 kasa yetmiyor: kasa jackpotun bu kadarına bile yetmiyorsa dar sayılır
        public const float EmptySafeMargin = 1.5f;
        /// Bu jackpot için kasa ne zaman dar sayılır?
        public static int EmptySafeLimit(int amount) => Mathf.CeilToInt(amount * EmptySafeMargin);
        /// Öneri (#688): taksitli ödemenin farkı. Faizsizken kasayı sınırın altına indiren, ikramiyenin dörtte üçünü bedavaya erteliyordu. Rıza'nın borcu daha pahalı ama güven ve itibar kazandırır.
        public const float PartsFee = .15f;
        public static int InParts(int owed) => Mathf.CeilToInt(owed * (1 + PartsFee) - .001f);
        public const int Parts = 4, BrokenTrust = 10, BrokenReputation = 8, LateTrust = 3, LateReputation = 1;
        /// Öneri (#835): "bir el daha" tutarsa borç silinir, tutmazsa ikiye katlanır. Ortalama ödenen 0,55 × 2 = borcun 1,1 katıdır:
        /// hemen ödemekten %10 pahalı, güven ve itibar da kazandırmaz. %50 olsaydı denemek ortalamada bedava olurdu.
        public const float HandChance = .45f;
        // 6.8 teknesini ya da dükkânını koyan müşteri (#835). Tutar mekâna göre, gecelik kâr kadardır.
        /// Ortalama kazanç tutarın onda biri (0,55 - 0,45). Denemenin peşin bedeli ısıdır: kazansan da kaybetsen de gelir.
        public static readonly int[] Stake = { 800, 4000, 18000 };
        public const float StakeChance = .55f, StakeWeight = .5f;
        public const int StakeHeat = 8, StakeCooldown = 12;
        // 6.5 ünlü
        public static readonly int[] Treat = { 130, 600, 2800 };      // mekâna göre, gecelik kârın ~%15'i (#652, #1234)
        public const float TreatDemand = 1.35f, LeakDemand = 1.25f;
        public const int TreatNights = 3, TreatReputation = 2, LeakNights = 2, LeakHeat = 12;
        public const float PhotoWait = 10;
        // 6.6 senet: ödenme ihtimali müşteri güveniyle artar
        public static readonly int[] Loan = { 75, 370, 1700 };       // mekâna göre, gecelik kârın ~%9'u (#652, #1234)
        /// Interest (#1167, öneri): 1,5 iken senet her güvende kazandırıyordu; 1,1 ile güven ~62'nin altındayken zarar eder.
        public const float Interest = 1.1f, PaysBack = .5f, PaysPerTrust = .0045f, NearlyBroke = .4f, LoanStay = 25;
        public const int DueSoonest = 2, DueLatest = 4;
        // 6.7 turist kafilesi
        public const int GroupLeast = 6, GroupMost = 8, GroupReputation = 2, EdgeReputation = 6, FreeSeats = 4;
        public static readonly int[] Discount = { 50, 250, 1150 };     // mekâna göre, gecelik kârın ~%6'sı (#652, #1234)
        public const float GroupGap = .5f, GroupUntil = 60, EdgeUp = .025f;
    }

    /// Özel müşterilerden geceler sonrasına kalanlar: jackpot taksitleri, senetler, ünlünün getirdiği kalabalık.
    public class SpecialGuests : GameSystem<SpecialGuests.Save>
    {
        /// Jackpot kazananına kalan borç. from: sıradaki taksidin gecesi (eski kayıtta ilk taksidinki, geçmişte kalabilir).
        [Serializable] public class Payment { public int left, part, from; }
        /// Müşterinin imzaladığı senet. due: belli olacağı gece. chance: kartta yazan ödenme ihtimali, eski kayıtta 0.
        [Serializable] public class Note { public int amount, due; public float chance; }

        [Serializable]
        public class Save
        {
            public List<Payment> owed = new();
            public List<Note> notes = new();
            /// Ünlünün geldiği konuşulan geceler, 0: yok. leaked: gazeteden duyuldu.
            public int fameFrom, fameUntil;
            public bool leaked;
            /// Bugüne dek 6.4'te oynanan "bir el daha" sayısı: aynı gecenin ikinci eli ayrı zar atsın (#835).
            public int hands;
        }

        /// Guests'ten (5) sonra, NightFloor'dan (10) önce: ünlünün yüzü beden yollanmadan hazır olur. Gece sonunda da borç taksitinden önce öder.
        public override int Order => 7;

        internal NightSim Sim => G.Phase == Phase.Night ? G.Find<NightShift>()?.Sim : null;

        /// İlk balinayı ağırlayanın mekânına VIP'ler daha sık gelir (hedefin ödülü).
        internal static float Often => Goals.Has(Goals.FirstWhale) ? SpecialTuning.AfterWhale : 1;

        /// VIP odada boş yer var mı?
        internal bool VipSeat => Sim?.Plan.tables.Exists(t => t.vip && t.HasSeat) == true;

        public override void MovedIn()
        {
            Data.fameFrom = Data.fameUntil = 0;
            Data.leaked = false;
        }

        // ---------- 6.5 ünlü ----------
        Guest star;
        bool entering, shoot;
        float waited;

        /// Yarından başlayarak bu kadar gece konuşulur.
        public void Fame(int nights, bool leaked)
        {
            (Data.fameFrom, Data.fameUntil) = (G.Night + 1, G.Night + nights);
            Data.leaked = leaked;
            shoot = leaked;
            waited = 0;
        }

        public override void Mods(ModSheet m)
        {
            if (Data.fameFrom > G.Night || G.Night > Data.fameUntil) return;
            if (Data.leaked) m.Times(Mod.Demand, SpecialTuning.LeakDemand, "Star in the paper");
            else m.Times(Mod.Demand, SpecialTuning.TreatDemand, "Famous guest");
        }

        /// Ünlü kapıdan girer ve müşteri olarak oynar.
        public void Enter(bool vip)
        {
            entering = true;
            star = Sim?.Bring(GuestType.Gambler, 1, vip && VipSeat).FirstOrDefault();
            entering = false;
        }

        public override void NightStart()
        {
            star = null;
            shoot = false;
            if (Sim is not { } sim) return;
            sim.Arrived += _ =>
            {
                if (entering && Crowd.I && World.I && World.I.nav != null && !G.Skipping) Crowd.I.nextLook = EventFaces.Of(Speaker.Celebrity);
            };
        }

        /// Sızan fotoğraf, ünlü yerine oturunca çekilir; oturamazsa ayakta.
        public override void Tick(float dt)
        {
            if (!shoot || star == null || G.Skipping || G.Find<NightFloor>()?.BodyOf(star) is not { } body) return;
            if (!body.Using && (waited += dt) < SpecialTuning.PhotoWait) return;
            shoot = false;
            PressPhoto.Take(NewsTexts.Star, body.transform.position, 2.4f);
        }

        // ---------- 6.3 ve 6.4 jackpot ----------
        public int JackpotAmount => StaffEventTuning.ByTier(SpecialTuning.Jackpot, G.Venue.tier);

        /// Kazananın parası kasadan ödenir. who null: F1'den açılan kartta kazanan yok.
        public void PayWinner(Guest who, int amount)
        {
            string why = who is { kind: GuestType.Whale } ? Whales.Paid : EventTexts.Get("6.3").title;
            G.Add(Stat.Cash, -amount, why);
            Thanks(who, amount);
        }
        /// Parasını hemen ve tam alan kazanan herkese anlatır.
        public void Thanks(Guest who, int amount)
        {
            string why = who is { kind: GuestType.Whale } ? Whales.Paid : EventTexts.Get("6.3").title;
            G.Add(Stat.Trust, SpecialTuning.PaidTrust, why);
            G.Add(Stat.Reputation, SpecialTuning.PaidReputation, why);
            Leaves(who, amount);
        }

        /// Eline para geçen kazanan bir el daha oynamaz, birkaç saniye içinde sevinçle çıkar.
        void Leaves(Guest who, int amount)
        {
            if (who == null) return;
            who.wallet += amount;
            who.mood = 100;
            who.stay = Mathf.Min(who.stay, SpecialTuning.WinnerStay);
            who.next = who.stay + 1;
        }

        /// İlk parça ödendi, kalanı yarından başlayarak her gece.
        /// amount: farkıyla birlikte ödenecek toplam, part: şimdi verilen ve her gece verilecek.
        public void PayLater(Guest who, int amount, int part)
        {
            Data.owed.Add(new Payment { left = amount - part, part = part, from = G.Night + 1 });
            Show();
            Leaves(who, part);
        }

        // ---------- 6.6 senet ----------
        /// Bugün imzalanan senedin ödenme ihtimali: müşteri güveniyle artar.
        public float PayBack => SpecialTuning.PaysBack + G.Get(Stat.Trust) * SpecialTuning.PaysPerTrust;
        float ChanceOf(Note n) => n.chance > 0 ? n.chance : PayBack;

        public void Sign(int amount)
        {
            var note = new Note { amount = amount, due = G.Night + G.Dice("note").Next(SpecialTuning.DueSoonest, SpecialTuning.DueLatest + 1), chance = PayBack };
            Data.notes.Add(note);
            Show();
            if (Hud.I) Hud.I.Toast($"Signed note: {Lang.Money(amount)} is due on night {note.due}", true);
        }

        // ---------- bekleyen taksitlerin ve senetlerin kutusu ----------
        TycoonHud hud;
        VisualElement panel;

        public override void BuildUI(TycoonHud hud) => this.hud = hud;
        public override void NewGame() => Show();
        public override void Loaded() => Show();
        public override void DayStart() => Show();

        /// Bekleyen senetler, günü en yakın olandan başlar: tutar ve gece, altında ihtimal.
        public IEnumerable<(string what, string odds)> Waiting => Data.notes.OrderBy(n => n.due)
            .Select(n => ($"{Lang.Money(n.amount)} on night {n.due}", $"{Mathf.RoundToInt(ChanceOf(n) * 100)}% chance"));

        /// Büyük kazananlara kalan borç (6.4): sıradaki ödeme ve gecesi, altında kalan tutar ve son gece. Birden çok kazanan tek satırda toplanır, kutu uzamasın.
        public IEnumerable<(string what, string left)> Owing
        {
            get
            {
                if (Data.owed.Count == 0) yield break;
                int From(Payment p) => Mathf.Max(p.from, G.Night);
                int next = Data.owed.Min(From), last = Data.owed.Max(p => From(p) + Mathf.CeilToInt(p.left / (float)p.part) - 1);
                yield return ($"{Lang.Money(Data.owed.Where(p => From(p) == next).Sum(p => Mathf.Min(p.part, p.left)))} on night {next}",
                    $"{Lang.Money(Data.owed.Sum(p => p.left))} left, until night {last}");
            }
        }

        /// Sağda, borç kutusunun biçiminde: önce ödeyeceklerimiz, sonra bize gelecekler. İkisi de yoksa kalkar.
        void Show()
        {
            if (hud == null) return;
            if (panel != null) hud.Drop(panel);
            panel = null;
            if (Data.notes.Count == 0 && Data.owed.Count == 0) return;
            panel = hud.Panel("Notes", Slot.Right, When.Always, "Debt");
            panel.AddToClassList("debt");
            List("Big win owed", Owing);
            List("Signed notes", Waiting);
        }

        void List(string title, IEnumerable<(string what, string more)> rows)
        {
            if (!rows.Any()) return;
            var head = Hud.Text(title, "debt-title");
            if (panel.childCount > 0) head.style.marginTop = 6; // ikinci başlık üstteki satıra yapışmasın
            panel.Add(head);
            foreach (var (what, more) in rows)
            {
                var box = TycoonHud.Box("debt-loan", panel);
                box.Add(Hud.Text(what, "debt-next"));
                box.Add(Hud.Text(more, "debt-left"));
            }
        }

        // ---------- gece sonu ----------
        public override void NightEnd(NightReport report)
        {
            Collect(report);
            if (!G.FinalNight) PayOwed(report);
        }

        /// Son gecede kazananlara kalan borcun hepsi ödenir, kasa eksiye düşebilir (#1159).
        public override void NightDone(NightReport report)
        {
            int left = Data.owed.Sum(p => p.left);
            if (!G.FinalNight || left <= 0) return;
            Data.owed.Clear();
            G.Add(Stat.Cash, -left, EventTexts.Get("6.4").title);
            report.notes.Add($"Last night: the big winner got the last {Lang.Money(left)}.");
            Show();
        }

        void Collect(NightReport report)
        {
            var text = EventTexts.Get("6.6");
            var dice = G.Dice("signed notes");
            foreach (var note in Data.notes.ToArray())
            {
                if (note.due > G.Night) continue;
                Data.notes.Remove(note);
                if (dice.NextDouble() < ChanceOf(note))
                {
                    G.Add(Stat.Cash, note.amount, text.title);
                    report.good.Add(text.Option("accept").result);
                }
                else report.notes.Add(text.Option("accept").fail);
            }
            Show();
        }

        void PayOwed(NightReport report)
        {
            string why = EventTexts.Get("6.4").title;
            foreach (var p in Data.owed.ToArray())
            {
                if (p.from > G.Night) continue;
                int part = Mathf.Min(p.part, p.left);
                p.from = G.Night + 1;
                if (G.Cash >= part)
                {
                    G.Add(Stat.Cash, -part, why);
                    if ((p.left -= part) <= 0) Data.owed.Remove(p);
                    report.good.Add(p.left > 0 ? $"The big winner got {Lang.Money(part)}. {Lang.Money(p.left)} is still owed."
                        : $"The big winner got the last {Lang.Money(part)}. Nothing more is owed.");
                    continue;
                }
                G.Add(Stat.Trust, -SpecialTuning.LateTrust, why);
                G.Add(Stat.Reputation, -SpecialTuning.LateReputation, why);
                report.notes.Add($"You could not pay the big winner {Lang.Money(part)} ({StatNames.Of(Stat.Trust)} −{SpecialTuning.LateTrust}, reputation −{SpecialTuning.LateReputation}). {Lang.Money(p.left)} is still owed.");
            }
            Show();
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Row("Jackpot still owed", () => Lang.Money(Data.owed.Sum(p => p.left)));
            m.Row("Signed notes", () => Data.notes.Count == 0 ? "None" : string.Join(", ", Data.notes.Select(n => $"{Lang.Money(n.amount)} on night {n.due}")));
            m.Button("Signed notes are due tonight", () =>
            {
                foreach (var n in Data.notes) n.due = G.Night;
                Show();
            });
            m.Row("Jackpot cash limit", () => G.Venue != null ? Lang.Money(SpecialTuning.EmptySafeLimit(JackpotAmount)) : "-");
        }
    }

    /// 6.2 VIP kapıda: karşılanırsa VIP odaya geçer ve adımızı duyurur, bırakılırsa sıradan müşteri gibi oynar.
    public class VipDoorEvent : InstantEvent
    {
        public override string Id => "6.2";
        public override Ico Icon => Ico.Star;
        public override int MinTier => 2;
        public override float Seconds => SpecialTuning.DoorSeconds;
        public override float Chance => Mathf.Clamp01(G.Get(Stat.Reputation) / 100 * SpecialTuning.DoorChance * SpecialGuests.Often);
        public override Role[] Helpers => new[] { Role.Doorman, Role.Waiter };
        public override Act Work => Act.Serve;
        /// Karşılamak oyuncunun işidir, personel kendiliğinden gitmez.
        public override bool Alone => false;

        SpecialGuests Special => G.Find<SpecialGuests>();

        public override bool CanHappen() => Special?.VipSeat == true;

        public override bool Place(Live e)
        {
            if (!CanHappen()) return false;
            e.guest = Special.Sim.Bring(GuestType.Gambler, 1, true)[0];
            Hold(e);
            e.agent = G.Find<NightFloor>()?.BodyOf(e.guest);
            return true;
        }

        /// Olay sürdükçe kapıda bekler; olay nasıl kalkarsa kalksın bir an sonra yürür.
        void Hold(Live e) => Special.Sim?.Keep(e.guest, 2);
        public override void Watch()
        {
            foreach (var e in owner.Lives)
                if (e.what == this) Hold(e);
        }

        public override bool Over(Live e) => e.guest.why != Leave.None;

        public override void Solved(Live e)
        {
            Special.Sim?.Keep(e.guest, 0);
            G.Add(Stat.Reputation, SpecialTuning.WelcomeReputation, Text.title);
        }

        public override void Missed(Live e)
        {
            Special.Sim?.Keep(e.guest, 0);
            e.guest.vip = false;
            e.guest.budget = e.guest.wallet = Mathf.RoundToInt(e.guest.budget / NightNumbers.VipPocket);
        }
    }

    /// 6.3 Slotta jackpot: makinenin üstünde ışık yanar, para kendiliğinden ödenir. Kasa yetmezse 6.4 sorulur.
    public class JackpotEvent : InstantEvent
    {
        public override string Id => "6.3";
        public override Ico Icon => Ico.Coin;
        public override int MinTier => 2;
        /// Süreyle kaçmaz, ışık sönünce kendisi kalkar (Over).
        public override float Seconds => float.MaxValue;
        public override float Chance => Mathf.Min(SpecialTuning.JackpotMost, Slots * SpecialTuning.JackpotPerSlot) *
            (G.Venue != null && Special != null && G.Cash < SpecialTuning.EmptySafeLimit(Special.JackpotAmount) ? SpecialTuning.ShortCash : 1);
        public override bool CanAttend => false;
        public override bool Alone => false;

        SpecialGuests Special => G.Find<SpecialGuests>();
        /// Çalışan slot makineleri; bir sıradaki her makine ayrı sayılır.
        int Slots => G.Venue?.hall.items.Sum(d => d.type == "slot" && G.OutOfUse(d) == null ? Renovation.Machines(d) : 0) ?? 0;

        List<Guest> Playing => Special?.Sim?.Inside.FindAll(g => g.table is { type: "slot" } && g.hands > 0) ?? new();
        public override bool CanHappen() => Playing.Count > 0;

        public override bool Place(Live e)
        {
            var playing = Playing;
            if (playing.Count == 0) return false;
            e.guest = playing[G.Dice("jackpot").Next(playing.Count)];
            e.item = e.guest.table.id;
            Special.Sim.Keep(e.guest, SpecialTuning.LightSeconds); // şaşkınlıktan oynamaz

            if (World.I && World.I.items.TryGetValue(e.item, out var item) && item)
            {
                JackpotLamp.On(item); // sesi EventSounds'tan gelir
            }
            if (G.Find<NightFloor>()?.BodyOf(e.guest) is { } body)
            {
                body.Stay(SpecialTuning.LightSeconds);
                body.React(true);
            }
            return true;
        }

        public override bool Over(Live e)
        {
            if (!e.paid)
            {
                if (e.age < SpecialTuning.PayAfter || owner.Card != null) return false; // ödenmeden kalkmaz
                int amount = Special.JackpotAmount;
                // kasa yetmiyorsa veya dar sayılıyorsa: sonucu 6.4 söyler. paid boş kalır, jackpot ödendi diye ne yazılır ne raporda çözülmüş sayılır (#549)
                if (G.Cash < SpecialTuning.EmptySafeLimit(amount) && owner.Find("6.4") is EmptySafeEvent card && card.Ask(e.guest, amount)) return true;
                e.paid = true;
                Special.PayWinner(e.guest, amount);
                if (World.I && World.I.items.TryGetValue(e.item, out var item) && item) StoryUI.I.Gain(item, -amount);
            }
            if (e.age < SpecialTuning.LightSeconds) return false;
            if (Hud.I) Hud.I.Toast(Text.solved, true);
            return true;
        }
    }

    /// Jackpot ışığı: makinenin üstünde birkaç saniye yumuşakça yanıp sönen sarı bir lamba.
    public class JackpotLamp : MonoBehaviour
    {
        const float Power = 9;
        Light lamp;
        float left;

        /// seat verilirse yalnız o makinenin üstünde, yanındakine taşmadan yanar.
        public static void On(PlacedItem item, Seat seat = null)
        {
            var g = new GameObject("JackpotLamp");
            g.transform.SetParent(item.transform, false);
            g.transform.localPosition = seat == null ? new Vector3(0, item.built.height + .45f, .3f) : new Vector3(seat.spec.pos.x, item.built.height * .8f, -.55f); // tek makinede ışık duvara değil öne vurur
            var me = g.AddComponent<JackpotLamp>();
            me.left = SpecialTuning.LightSeconds;
            me.lamp = g.AddComponent<Light>();
            (me.lamp.type, me.lamp.color, me.lamp.range, me.lamp.intensity) = (LightType.Point, new Color(1, .78f, .35f), seat == null ? 4 : 1.6f, 0);
            me.lamp.shadows = LightShadows.None;
        }

        void Update()
        {
            left -= Time.unscaledDeltaTime;
            if (left <= 0) { Destroy(gameObject); return; }
            lamp.intensity = Power * (.6f + .4f * Mathf.Sin(left * 7)) * Mathf.Clamp01(left);
        }
    }

    /// 6.4 Jackpot büyük, kasa yetmiyor. Yalnız 6.3'ten ya da F1'den gelir.
    public class EmptySafeEvent : CardEvent
    {
        Guest winner;
        int owed;

        public override string Id => "6.4";
        public override string Default => "broken";
        public override StatChange[] Effects(string key) => key switch
        {
            "pay" or "borrow" => new[] { Change(Stat.Trust, SpecialTuning.PaidTrust), Change(Stat.Reputation, SpecialTuning.PaidReputation) },
            "instalments" => new[] { Change(Stat.Trust, SpecialTuning.PartsTrust), Change(Stat.Reputation, SpecialTuning.PartsReputation) },
            "broken" => new[] { Change(Stat.Trust, -SpecialTuning.BrokenTrust), Change(Stat.Reputation, -SpecialTuning.BrokenReputation) },
            _ => None
        };
        public override float? Chance(string key) => key == "onemore" ? SpecialTuning.HandChance : null;
        /// El tutmazsa borcun iki katı taksitlenir, ilk parçası hemen çıkar.
        public override StatChange[] FailEffects(string key) => key == "onemore" ? new[] { Change(Stat.Cash, -PartOf(Doubled)) } : None;
        public override string FailNote(string key) => key != "onemore" ? null :
            G.FinalNight ? $"{Lang.Money(Doubled)} owed, all paid tonight" :
            $"{Lang.Money(Doubled)} owed, the rest in {NightsLeft(Doubled)} more nights. If late: Customer trust −{SpecialTuning.LateTrust}, Reputation −{SpecialTuning.LateReputation}";
        int Doubled => Owed * 2;
        public override int MinTier => 2;
        public override float Weight => 0;

        SpecialGuests Special => G.Find<SpecialGuests>();
        Debt Debt => G.Find<Debt>();
        bool Whale => winner is { kind: GuestType.Whale };
        /// Kazananın alacağı. F1'den açılınca jackpot kadardır.
        public int Owed => owed > 0 ? owed : Special.JackpotAmount;
        static int PartOf(int owed) => Mathf.CeilToInt(owed / (float)SpecialTuning.Parts);
        /// Taksitle ödenecek toplam ve bir taksidi.
        int Total => SpecialTuning.InParts(Owed);
        int Part => PartOf(Total);
        /// İlk parçadan sonra kaç gece daha ödenir. total: farkıyla birlikte.
        public static int NightsLeft(int total) => Mathf.CeilToInt(total / (float)PartOf(total)) - 1;

        /// Kazananın parasını oyuncuya sorar. false: kart şimdi açılamıyor, açık olan başkasınınsa onunki kalır.
        public bool Ask(Guest who, int amount)
        {
            var before = (winner, owed);
            (winner, owed) = (who, amount);
            if (owner.Open(Id)) return true;
            (winner, owed) = before;
            return false;
        }

        public override bool Prepare() => Special != null && G.Venue != null;
        public override string Intro(int times) => Whale ? Whales.EmptySafe : base.Intro(times);
        public override string Note(string key) => key switch
        {
            "borrow" when G.FinalNight => $"{Lang.Money(Debt.Total(Lender.Shark, Owed))}, all paid tonight",
            "instalments" when G.FinalNight => $"{Lang.Money(Total)}, all paid tonight",
            "borrow" => $"{Lang.Money(Debt.PerNight(Lender.Shark, Owed))} a night for {Debt.Nights(Lender.Shark)} nights, {Lang.Money(Debt.Total(Lender.Shark, Owed))} in total",
            "instalments" => $"Now and {NightsLeft(Total)} more nights, {Lang.Money(Total)} in total, {Odds(SpecialTuning.PartsFee)} more. If late: Customer trust −{SpecialTuning.LateTrust}, Reputation −{SpecialTuning.LateReputation}",
            "onemore" => "Win: you owe nothing",
            _ => null
        };

        public override string Fill(string text)
        {
            if (Whale && text == Text.Option("broken").label) return "Say the dealer miscounted";
            return text.Replace("{cost}", Lang.Money(Owed));
        }
        public override int Cost(string key) => key == "instalments" ? Part : key == "pay" ? Owed : 0;
        public override string WhyNot(string key) => key switch
        {
            "borrow" => Debt == null ? "" : Debt.Of(Lender.Shark).left > 0 ? "You still owe Rıza" : null,
            // taksit gibi: tutmazsa çıkacak ilk parça kasada olmalı
            "onemore" => G.Cash < PartOf(Doubled) ? "Not enough cash" : null,
            _ => null
        };

        public override Outcome Choose(string key)
        {
            if (key == "onemore")
            {
                // sayaç akşamın kaydındadır: gece baştan oynanınca aynı el aynı sonucu verir (#835)
                bool won = G.Dice("one more hand " + Special.Data.hands++).NextDouble() < SpecialTuning.HandChance;
                if (!won)
                {
                    int part = PartOf(Doubled);
                    G.Add(Stat.Cash, -part, Text.title);
                    Special.PayLater(winner, Doubled, part);
                }
                Forget();
                return won ? Outcome.Done : Outcome.Failed;
            }
            if (key == "borrow")
            {
                Debt.BorrowTonight(Owed);
                Special.PayWinner(winner, Owed);
            }
            else if (key == "pay") Special.Thanks(winner, Owed); // parasını kart kesti
            else if (key == "broken")
            {
                string why = Whale ? "Whale not paid" : "Jackpot not paid";
                G.Add(Stat.Trust, -SpecialTuning.BrokenTrust, why);
                G.Add(Stat.Reputation, -SpecialTuning.BrokenReputation, why);
                if (winner != null)
                {
                    winner.mood = NightNumbers.MoodNotPaid;
                    Special.Sim?.SendAway(winner, Leave.NotPaid);
                }
            }
            else
            {
                Special.PayLater(winner, Total, Part);
                G.Add(Stat.Trust, SpecialTuning.PartsTrust, Text.title);
                G.Add(Stat.Reputation, SpecialTuning.PartsReputation, Text.title);
            }
            Forget();
            return Outcome.Done;
        }

        void Forget() => (winner, owed) = (null, 0);
        public override void NightEnd(NightReport report) => Forget();
    }

    /// 6.5 Ünlü biri geldi: ağırlanır, fotoğrafı gazeteye sızdırılır ya da herkes gibi oynar.
    public class StarEvent : CardEvent
    {
        public override string Id => "6.5";
        public override string Default => "normal";
        public override StatChange[] Effects(string key) => key switch
        {
            "vip" => new[] { Change(Stat.Reputation, SpecialTuning.TreatReputation) },
            "leak" => new[] { Change(Stat.Heat, SpecialTuning.LeakHeat) },
            _ => None
        };
        public override string Note(string key) => key switch
        {
            "vip" => $"+{Odds(SpecialTuning.TreatDemand - 1)} guests, next {SpecialTuning.TreatNights} nights",
            "leak" => $"+{Odds(SpecialTuning.LeakDemand - 1)} guests, next {SpecialTuning.LeakNights} nights",
            _ => null
        };
        public override int MinTier => 2;
        public override int Cooldown => 8;
        public override float Weight => SpecialGuests.Often * VenueStats.StyleFactor(G);

        SpecialGuests Special => G.Find<SpecialGuests>();

        public override bool Prepare() => Special != null;
        public override int Cost(string key) => key == "vip" ? StaffEventTuning.ByTier(SpecialTuning.Treat, G.Venue.tier) : 0;

        /// VIP gecesi VIP odada geçer: oda ve orada boş bir yer ister. Gündüz (F1) yalnız odaya bakılır.
        public override string WhyNot(string key) =>
            key != "vip" || Special.VipSeat ? null :
            !Rooms.Ready(RoomKind.Vip) ? "Needs a VIP room" :
            Special.Sim != null ? "No free seat in the VIP room" : null;

        /// Süreli müşteri artışı, itibar ve ısı etkisi seçmeden önce ve sonuçta açıkça yazsın.
        public override string Fill(string text)
        {
            if (text == Text.Option("vip").result)
                return $"You spare no expense. Word spreads fast: +{Odds(SpecialTuning.TreatDemand - 1)} guests for the next {SpecialTuning.TreatNights} nights.";
            if (text == Text.Option("leak").result)
                return $"The photo is in the paper. Expect +{Odds(SpecialTuning.LeakDemand - 1)} guests for the next {SpecialTuning.LeakNights} nights, and curious police.";
            return text;
        }

        public override Outcome Choose(string key)
        {
            if (key == "vip")
            {
                G.Add(Stat.Reputation, SpecialTuning.TreatReputation, Text.title);
                Special.Fame(SpecialTuning.TreatNights, false);
            }
            else if (key == "leak")
            {
                G.Add(Stat.Heat, SpecialTuning.LeakHeat, Text.title);
                Special.Fame(SpecialTuning.LeakNights, true);
                G.Find<Press>()?.Tell(NewsTexts.Star);
            }
            Special.Enter(key == "vip");
            return Outcome.Done;
        }
    }

    /// 6.6 Parası biten müşteri senetle oynamak ister. Verilen fiş hemen kasadan çıkar, senedin sonucu birkaç gece sonra raporda yazar.
    public class CreditEvent : CardEvent
    {
        Guest who;

        public override string Id => "6.6";
        public override string Default => "refuse";
        public override int MinTier => 2;

        SpecialGuests Special => G.Find<SpecialGuests>();
        int Loan => StaffEventTuning.ByTier(SpecialTuning.Loan, G.Venue.tier);

        static float Pocket(Guest g) => g.wallet / (float)Mathf.Max(1, g.budget);

        /// Masada oturanlardan cebi en boş olan.
        Guest Emptiest()
        {
            Guest best = null;
            if (Special?.Sim is { } sim)
                foreach (var g in sim.Inside)
                    if (g.table != null && !g.vip && g.kind is GuestType.Local or GuestType.Tourist or GuestType.Gambler && (best == null || Pocket(g) < Pocket(best))) best = g;
            return best;
        }

        /// Gündüz yalnız sayısı ayrılır, kimin isteyeceği gece belli olur.
        public override bool CanHappen() => G.Phase == Phase.Day || Emptiest() is { } g && Pocket(g) <= SpecialTuning.NearlyBroke;
        public override bool Prepare() => (who = Emptiest()) != null;

        public override Look MakeFace() => G.Find<NightFloor>()?.BodyOf(who) is { } body ? body.body.look : base.MakeFace();
        public override int Cost(string key) => key == "accept" ? Loan : 0;
        int Owed => Mathf.RoundToInt(Loan * SpecialTuning.Interest);

        /// Ne kadar, ne zaman ve hangi ihtimalle döneceği imzadan önce yazsın.
        public override float? Chance(string key) => key == "accept" ? Special.PayBack : null;
        public override string Note(string key) => key == "accept"
            ? $"{Lang.Money(Owed)} back in {SpecialTuning.DueSoonest} to {SpecialTuning.DueLatest} nights" : "Guest leaves";
        public override string FailNote(string key) => key == "accept" ? "No repayment" : null;

        public override Outcome Choose(string key)
        {
            if (key == "refuse")
            {
                Special.Sim?.SendAway(who, Leave.Broke);
                return Outcome.Done;
            }
            who.wallet += Loan;
            who.stay = Mathf.Max(who.stay, SpecialTuning.LoanStay);
            Special.Sign(Owed);
            return Outcome.Later;
        }
    }

    /// 6.7 Turist kafilesi: altı ile sekiz turist birlikte girer. Kasa payı yükseltilirse bütün oyunlarda (makinelerde de), yalnız bu gece.
    public class CoachEvent : CardEvent
    {
        bool raised;

        public override string Id => "6.7";
        public override string Default => "edge";
        public override StatChange[] Effects(string key) => key == "discount" ? new[] { Change(Stat.Reputation, SpecialTuning.GroupReputation) } : None;
        public override string Note(string key) => $"{SpecialTuning.GroupLeast} to {SpecialTuning.GroupMost} tourists" +
            (key == "edge" ? $". +{Points} on all games tonight, machines too. Reputation −{SpecialTuning.EdgeReputation} at closing" : "");
        public override int MinTier => 2;

        SpecialGuests Special => G.Find<SpecialGuests>();

        /// Kafile oturacak yer ve oynayacak zaman ister.
        public override bool CanHappen() => G.Phase == Phase.Day ||
            Special?.Sim is { } sim && G.Clock <= SpecialTuning.GroupUntil && sim.Plan.tables.Sum(t => t.open && !t.vip ? t.seats - t.players.Count : 0) >= SpecialTuning.FreeSeats;
        public override bool Prepare() => Special?.Sim != null;

        public override int Cost(string key) => key == "discount" ? StaffEventTuning.ByTier(SpecialTuning.Discount, G.Venue.tier) : 0;

        /// Kasa payı artışı ve gece sonundaki itibar cezası seçmeden önce ve sonuçta açıkça yazsın.
        static string Points => (SpecialTuning.EdgeUp * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " points";
        public override string Fill(string text)
        {
            if (text == Text.Option("edge").result)
                return $"Every game keeps {Points} more tonight, machines too. At closing, tourists take the story home (−{SpecialTuning.EdgeReputation} reputation).";
            return text;
        }

        public override Outcome Choose(string key)
        {
            var sim = Special.Sim;
            if (key == "discount") G.Add(Stat.Reputation, SpecialTuning.GroupReputation, Text.title);
            else
            {
                raised = true;
                if (sim != null)
                    foreach (var t in sim.Plan.tables) t.edge += SpecialTuning.EdgeUp;
            }
            sim?.Bring(GuestType.Tourist, G.Dice("coach").Next(SpecialTuning.GroupLeast, SpecialTuning.GroupMost + 1), false, SpecialTuning.GroupGap);
            return Outcome.Done;
        }

        /// Turistler hikâyeyi evlerine götürür.
        public override void NightEnd(NightReport report)
        {
            if (raised) G.Add(Stat.Reputation, -SpecialTuning.EdgeReputation, Text.title);
            raised = false;
        }
    }

    /// 6.8 Müşteri teknesini ya da dükkânını masaya koyar: kabul edersen tek el, karşılığı kasadan (#835).
    public class StakeEvent : CardEvent
    {
        public override string Id => "6.8";
        public override string Default => "refuse";
        public override int MinTier => 2;
        public override int Cooldown => SpecialTuning.StakeCooldown;
        public override float Weight => SpecialTuning.StakeWeight;

        int Stake => StaffEventTuning.ByTier(SpecialTuning.Stake, G.Venue.tier);
        /// Isı 100'ü aşamaz. Bedel sığmıyorsa el oynanmaz: yoksa ısı tavandayken bahis bedavaya gelirdi (#742).
        bool TooHot => G.Get(Stat.Heat) + SpecialTuning.StakeHeat > 100;

        /// Salon boşsa, karşılığı kasada yoksa ya da ısı tavandaysa kart rastgele gelmez.
        public override bool MayHappen() => G.Venue != null && G.Cash >= Stake && !TooHot;
        public override bool CanHappen() => MayHappen() && GuestsToday;
        public override bool Prepare() => G.Venue != null;

        public override float? Chance(string key) => key == "accept" ? SpecialTuning.StakeChance : null;
        public override StatChange[] Effects(string key) => key == "accept" ? Result(Stake) : None;
        public override StatChange[] FailEffects(string key) => key == "accept" ? Result(-Stake) : None;
        static StatChange[] Result(int money) => new[] { Change(Stat.Cash, money), Change(Stat.Heat, SpecialTuning.StakeHeat) };
        public override string WhyNot(string key) => key != "accept" ? null : G.Cash < Stake ? "Not enough cash" : TooHot ? "The police are watching" : null;

        public override Outcome Choose(string key)
        {
            if (key != "accept") return Outcome.Done;
            // kart gecede bir kez gelir; verilen cevap da zar da kayıttan aynı çıkar
            bool won = G.Dice("stake").NextDouble() < SpecialTuning.StakeChance;
            G.Add(Stat.Cash, won ? Stake : -Stake, Text.title);
            G.Add(Stat.Heat, SpecialTuning.StakeHeat, Text.title);
            return won ? Outcome.Done : Outcome.Failed;
        }
    }
}
