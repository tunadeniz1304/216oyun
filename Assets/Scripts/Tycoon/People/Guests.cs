using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Müşteri tiplerinin sayıları. Bütçe, tolerans ve temel pay NightNumbers'ta durur.
    public static class GuestTuning
    {
        /// Kasa payı yüksek olunca çarpanın ineceği en düşük değer.
        public const float PullFloor = .3f;
        /// Keyfe etkinin bu kadar puanı çarpanı 1'den 0'a götürür.
        public const float PullPerMood = 40;
        /// Çarpan her gece hedefe bu kadar yaklaşır.
        public const float PullStep = .5f;
        /// Keyfi en az bu olan esnaf arkadaş getirir.
        public const float FriendMood = 60;
        /// Gelişinden sonra bu kadar saniye içinde bütçesinin bu kadarını kaybeden turist kötü söz yayar.
        public const float FastSeconds = 36, FastLoss = .4f;
        public const int HurtReputation = 1, HurtTrust = 1, HurtMost = 3;
        /// Açık duran her sevilen oyun türü o tipi bu kadar çeker (#893). Tip başına tavan vardır, aynı türden ikinci masa saymaz.
        public const float CallPerGame = .04f, CallMost = .2f;
        /// Raporda oyunun kısa adı: "Tourists came for the wheel."
        public static string Called(string type) => type switch { "hilo" => "Hi-Lo", "slot" => "the slots", "roulette" => "the wheel", "blackjack" => "blackjack", "barbut" => "the dice", "poker" => "poker", _ => HouseEdge.Of(type)?.name ?? type };
    }

    /// Müşteri tipleri: hangi tip ne kadar gelir, salonda nasıl görünür, giderken ne bırakır.
    public class Guests : GameSystem<Guests.Save>
    {
        /// Kayıtlı hafıza: esnaf ve turist çarpanı, arkadaş getiren esnaf oranı.
        [Serializable] public class Save
        {
            public float locals = 1, tourists = 1, friends = 0;
            public List<RememberedName> banned = new();
            /// Raporda bir kez "came for" diye yazılmış oyunlar (#893).
            public List<string> called = new();
            /// Oyunun ilk gecesine gelenlerin adları, geliş sırasıyla (#1365). Bu sistemden önceki kayıtta boştur.
            public List<string> first = new();
        }

        // Müşterinin yalnız sıra numarası var. Aynı gece aynı numaraya, görünüşüyle uyumlu aynı ad düşer.
        public string NameOf(int no)
        {
            if (Sim?.Guests.Find(g => g.no == no) is { } g)
            {
                if (g.old != null) return g.old.name;
                if (!string.IsNullOrEmpty(g.name)) return g.name;
                return g.name = NameFor(Dress(g), no, G.Night);
            }
            return Name(no, G.Night);
        }
        string Name(int no, int night) => NameFor(MakeLook(no, GuestType.None, false, false, night), no, night);
        string NameFor(in Look look, int no, int night)
        {
            var pool = StaffTuning.NamesFor(look);
            return pool[(G.Dice("guest names", night).Next(pool.Length) + no) % pool.Length];
        }
        /// Oyunun ilk gecesinde bu numarayla gelenin adı.
        public string FirstNightName(int no) => Data.first is { } first && no >= 1 && no <= first.Count ? first[no - 1] : Name(no, 1);
        public void Ban(string name) => RememberedName.Add(Data.banned ??= new(), name, G.Night);

        static readonly Dictionary<GuestType, Mod> pulls = new();
        /// Tipin karışımdaki çarpanı, 1'den başlar. Her sistem Mods içinde etkileyebilir.
        public static Mod PullOf(GuestType t) => pulls.TryGetValue(t, out var m) ? m : pulls[t] = new Mod(t + "s", 1);

        int hurt; // bu gece kötü söz yayan turist
        /// NightShift'ten sonra, NightFloor'dan önce: görünüş beden yollanmadan hazır olur.
        public override int Order => 5;
        NightSim Sim => G.Find<NightShift>()?.Sim;

        public override void MovedIn() { Data.locals = Data.tourists = 1; Data.friends = 0; }

        // ---------- karışım ----------
        public override void Mods(ModSheet m)
        {
            m.Times(PullOf(GuestType.Local), Data.locals, "House edge");
            m.Times(PullOf(GuestType.Local), 1 + Data.friends, "Friends");
            m.Times(PullOf(GuestType.Tourist), Data.tourists, "House edge");
            ApplySeason(m, Rain.CurrentSeason(G));
            if (G.Venue == null) return;
            foreach (var t in NightNumbers.Types) if (Call(t) is var call and > 0) m.Times(PullOf(t.kind), 1 + call, "Open games");
            // Karışım yalnız oranı değiştirir; gelmeyenin yeri başka tiple dolmasın diye toplam da değişir.
            float usual = 0, now = 0;
            foreach (var t in NightNumbers.Types)
            {
                float share = NightNumbers.Share(t, G.Venue.tier);
                usual += share;
                now += share * Own(t.kind);
            }
            if (usual > 0) m.Times(Mod.Demand, now / usual, "Word of mouth");
        }

        /// Mevsimlerin müşteri karışımı, talep ve içki gelirine hafif etkisi.
        static void ApplySeason(ModSheet m, Season season)
        {
            switch (season)
            {
                case Season.Autumn:
                    m.Times(PullOf(GuestType.Local), 1.08f, "Autumn regulars");
                    break;
                case Season.Winter:
                    m.Times(Mod.Demand, .94f, "Winter chill");
                    m.Times(PullOf(GuestType.Tourist), .85f, "Winter season");
                    m.Times(PullOf(GuestType.Gambler), 1.15f, "Winter season");
                    m.Times(Mod.DrinkIncome, 1.10f, "Winter warmers");
                    break;
                case Season.Spring:
                    m.Times(Mod.Demand, 1.06f, "Spring breeze");
                    m.Times(PullOf(GuestType.Local), 1.08f, "Spring season");
                    m.Times(PullOf(GuestType.Tourist), 1.08f, "Spring season");
                    break;
                case Season.Summer:
                    m.Times(Mod.Demand, 1.08f, "Summer crowd");
                    m.Times(PullOf(GuestType.Tourist), 1.25f, "Summer tourists");
                    m.Times(Mod.DrinkIncome, 1.12f, "Summer drinks");
                    break;
            }
        }

        float Own(GuestType t) => t switch { GuestType.Local => Data.locals * (1 + Data.friends), GuestType.Tourist => Data.tourists, _ => 1 };

        /// Açık oyunlar bu tipi ne kadar çeker? Yalnız karışımı değiştirir, toplam müşteri aynı kalır (#893).
        /// Hileci ve sivil polis kendini ele vermez, balina karışıma girmez; VIP masası sıradan müşteriyi çağırmaz.
        float Call(GuestRow t)
        {
            if (!Callable(t.kind)) return 0;
            int open = 0;
            foreach (var game in t.likes)
                if (G.Venue.hall.items.Exists(d => d.type == game && G.OutOfUse(d) == null && !VipRoom.Holds(d))) open++;
            return Mathf.Min(open * GuestTuning.CallPerGame, GuestTuning.CallMost);
        }
        static bool Callable(GuestType t) => t is GuestType.Local or GuestType.Tourist or GuestType.Gambler;

        // ---------- gece ----------
        readonly List<(string game, string who)> came = new(); // bu gece sevdiği oyunu oynayanlar
        public override void NightStart()
        {
            boss = null;
            came.Clear();
            hurt = 0;
            if (Sim is not { } sim) return;
            sim.Arrived += Arrived;
            sim.Left += g => Left(sim, g);
            sim.Played += (g, t, _) => { if (Callable(g.kind) && !t.vip && g.Type.Likes(t.type) && !came.Exists(c => c.game == t.type)) came.Add((t.type, g.Type.name)); };
        }

        void Arrived(Guest g)
        {
            if (Crowd.I && World.I && World.I.nav != null && !G.Skipping) Crowd.I.nextLook = Dress(g);
        }
        public static Look Dress(Guest g) => g.look ??= g.old != null ? g.old.Dress() : MakeLook(g.no, g.kind, g.crew, g.vip, Game.I?.Night ?? 1);

        static Look MakeLook(int no, GuestType kind, bool crew, bool vip, int night)
        {
            var before = UnityEngine.Random.state;
            int seed = unchecked(no * 486187739 ^ (int)kind * 16777619 ^ night * (int)2654435761u ^ (crew ? 1 : 0) ^ (vip ? 2 : 0));
            UnityEngine.Random.InitState(seed == 0 ? 1 : seed);
            var l = crew ? Look.Sailor() : vip && kind != GuestType.Whale ? VipRoom.Dress() : Look.For(kind);
            UnityEngine.Random.state = before;
            return l;
        }

        /// Masa kiralayan kulübün üyeleri (#938): hepsi aynı ceketi giyer.
        public static Look ClubDress()
        {
            var l = Look.For(GuestType.Gambler);
            l.top = Pal.GreenDark; l.bottom = Pal.Charcoal; l.accent = Pal.Cream; l.skirt = false;
            l.gear = Gear.Tie | Gear.Badge;
            return l;
        }

        void Left(NightSim sim, Guest g)
        {
            if (g.kind != GuestType.Tourist || hurt >= GuestTuning.HurtMost) return;
            if (sim.Time - g.arrive > GuestTuning.FastSeconds || -g.Net < g.budget * GuestTuning.FastLoss) return;
            hurt++;
            G.Add(Stat.Reputation, -GuestTuning.HurtReputation, "Tourist lost too fast");
            // yalnız yüksek güveni aşağı çeker (#1379): her güvende kesilince güven dibe iniyordu
            if (G.Trust == TrustLevel.High) G.Add(Stat.Trust, -GuestTuning.HurtTrust, "Tourists felt burned");
        }

        // ---------- rakip patron (#833) ----------
        // Yalnız görüntüdür: hesaptaki müşteri değildir. Ne zaman geldiğini ve nereye oturduğunu Rivals söyler.
        // Kapanışta ve baskından kaçışta öbür müşterilerle birlikte çıkar (GameRunner, SecretExit).
        Agent boss;
        string bossName;

        public void BossIn(District d)
        {
            if (!Crowd.I || !World.I || World.I.nav == null || G.Skipping) return;
            var who = WeekBetEvent.BossOf(d);
            bossName = EventTexts.Name(who);
            boss = Crowd.I.Send(Role.Guest, EventFaces.Of(who));
            boss.hurry = 1.35f;
            boss.brain = BossThinks;
        }

        /// Salondaki bu insan patronsa adı, değilse null.
        public string BossName(Agent a) => boss && a == boss ? bossName : null;

        void BossThinks(Agent a)
        {
            if (G.Find<Rivals>() is not { } rivals) { a.SendOut(); return; }
            if (World.I.items.TryGetValue(rivals.VisitTable, out var table) && table)
            {
                foreach (var s in table.seats)
                    if (s.spec.kind is SeatKind.Table or SeatKind.Slot && !s.user && Agent.Reachable(s) && a.GoToSeat(s)) return;
                if (a.GoNear(new Vector2(table.data.x, table.data.z), Act.Look, 1.5f, table.transform.position)) return;
            }
            a.Halt(Act.Look, 1);
        }

        public override void Tick(float dt)
        {
            if (!boss || boss.wantsOut || Sim is not { } sim || G.Find<Rivals>() is not { } rivals) return;
            if (sim.Time >= rivals.VisitLeaves) boss.SendOut();
            else if (boss.Using) boss.KeepSeat();
        }

        public override void NightEnd(NightReport report)
        {
            boss = null;
            if (Sim is not { } sim) return;
            if (G.Night == 1) Data.first = sim.Guests.OrderBy(g => g.no).Select(g => NameOf(g.no)).ToList();
            if (sim.Plan.friends.Count > 0) report.good.Add(OldFriend.List(sim.Plan.friends) + " came back for the last call.");
            Data.locals = Toward(Data.locals, GuestType.Local, sim);
            Data.tourists = Toward(Data.tourists, GuestType.Tourist, sim);
            int locals = 0, happy = 0;
            foreach (var g in sim.Guests)
            {
                if (g.kind != GuestType.Local) continue;
                locals++;
                if (g.hands > 0 && g.mood >= GuestTuning.FriendMood) happy++;
            }
            Data.friends = locals > 0 ? (float)happy / locals : 0;
            // Her oyun ilk müşterisini çektiğinde bir kez, gecede en çok bir satır.
            Data.called ??= new();
            int first = came.FindIndex(c => !Data.called.Contains(c.game));
            if (first < 0) return;
            Data.called.Add(came[first].game);
            report.good.Add($"{came[first].who} came for {GuestTuning.Called(came[first].game)}.");
        }

        /// Bu gece oynanan masaların hissedilen payı bu tipi ne kadar kaçırdı ya da geri getirdi?
        static float Toward(float pull, GuestType kind, NightSim sim)
        {
            var row = NightNumbers.Of(kind);
            float mood = 0;
            int hands = 0;
            foreach (var t in sim.Plan.tables)
            {
                mood += NightNumbers.EdgeMood(row, t.Felt) * t.hands;
                hands += t.hands;
            }
            float target = hands > 0 ? Mathf.Clamp(1 + mood / hands / GuestTuning.PullPerMood, GuestTuning.PullFloor, 1) : 1;
            return pull + (target - pull) * GuestTuning.PullStep;
        }

        public override void Dev(DevMenu m)
        {
            string Show(GuestType t) => G.Value(PullOf(t)).ToString("0.00", CultureInfo.InvariantCulture);
            m.Row("Locals pull", () => Show(GuestType.Local));
            m.Row("Tourists pull", () => Show(GuestType.Tourist));
            m.Row("Tourist penalties tonight", () => $"{hurt} / {GuestTuning.HurtMost}");
            m.Button("Scare off tourists", () => Data.tourists = GuestTuning.PullFloor);
            m.Button("Happy shopkeepers", () => Data.friends = 1);
            m.Button("Reset guest mix", MovedIn);
            m.Button("Ban a guest, open 1.3", () => { Ban(NameOf(1)); G.Find<Events>()?.Open("1.3"); });
        }
    }
}
