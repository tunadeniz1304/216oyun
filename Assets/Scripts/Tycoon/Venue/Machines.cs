using System;
using System.Collections.Generic;
using Random = System.Random;

namespace Casino.Tycoon
{
    // ---------- oynanmış bir el ----------

    /// Makinede oynanmış bir el. Ekran bunu gösterir: ekranda yazan kat, ödenen kattır.
    public abstract class MachineRound
    {
        /// Müşteri bahsinin kaç katını geri aldı (bahsi dahil). 0: kaybetti.
        public float pays;
        public bool Won => pays > 0;
        /// Paketin kendi eli: sonucun belli olduğu an. Boşsa ScreenArt bilir.
        public virtual float? EndAt => null;
        /// Sonuç belli olunca elin ekranda kaldığı süre.
        public virtual float Hold => .75f;
    }

    /// stop: müşterinin kolu çekeceği kat. crash: roketin patladığı kat.
    public class RocketRound : MachineRound { public float stop, crash; }

    /// order: kutuların açılma sırası, ilk `opened` tanesi açıldı. mines: mayınlı kutular.
    public class MinesRound : MachineRound
    {
        public int[] order; public int opened; public bool[] mines; internal double back;
        /// Bu kadar kutu açıkken bırakılırsa ödenen kat. Hiç açılmadıysa 1.
        public float PaysAt(int boxes) => boxes == 0 ? 1 : (float)(back / MachineGames.Clear(boxes));
    }

    /// stops: ortadaki çizgide duran üç sembol (ScreenArt.Symbols sırası). Kazanan elde üçü aynıdır.
    public class SlotRound : MachineRound
    {
        public int[] stops;
        /// İlk iki makara tuttu, üçüncüsü tutmadı (#927). Semboller zardan nasıl geldiyse öyledir, bunun için el seçilmez.
        public bool Close => !Won && stops != null && stops[0] == stops[1];
        /// Üçüncü makaranın ağırlaştığı süre sonucun bekleyişinden düşer: el öteki kayıplarla aynı sürede biter, sıradaki el gecikmez.
        public override float Hold => Close ? base.Hold - ScreenArt.Drag : base.Hold;
    }

    /// Plinko: topun yolu, bit başına bir çivi sırası (1 sağa, 0 sola). Kutu, sağa kaç kere gittiğidir. shake: yalnız görüntüdeki küçük sekme farkları.
    public class PlinkoRound : MachineRound
    {
        public int path; public float shake;
        public override float Hold => .4f;
        public int Box { get { int n = 0; for (int i = 0; i < MachineGames.PegRows; i++) n += path >> i & 1; return n; } }
    }

    public enum PokerHand { Nothing, Jacks, TwoPair, Three, Straight, Flush, FullHouse, Four, StraightFlush, Royal }

    /// Kart: sıra × 4 + renk. Sıra 0 = 2, 12 = as. held: tutulan kartların bitleri.
    public class PokerRound : MachineRound { public int[] dealt, final; public int held, table; public PokerHand hand; }

    // ---------- oyunların hesabı ----------

    /// Üç makinenin kuralları. Geri ödeme bu kurallardan çıkar, zarla seçilen hazır bir kazançtan değil.
    /// edge: bu elin kasa payı, gece hesabı onu şansa göre oynatır (NightNumbers.Leash). keep: edge'e en yakın ayarın kasa payı (HouseEdge.Deal);
    /// ödeme tablosu ve kutuların katı ona göredir, aradaki fark yalnız kazanma şansına yansır. Ekran elin gerçekten ödenen katını gösterir.
    /// Dönen sayı kasanın kazancıdır: +bahis kaybetti, eksi kazandı.
    public static class MachineGames
    {
        /// Son oynanan el. NightSim eli oynatır oynatmaz Played olayını verir, ekran o anda buradan okur.
        public static MachineRound Last { get; private set; }

        // F1 denemesi son gerçek eli değiştirmez.
        internal static MachineRound PreviewWin(ItemData item)
        {
            var saved = Last;
            try
            {
                var dice = new Random(911);
                var sample = Machines.Sample(item, true, dice);
                if (GamePacks.Of(item.type) != null) return sample;
                for (int i = 0; i < 128 && sample.pays <= NightNumbers.BigWin; i++)
                    sample = Machines.Sample(item, true, dice);
                return sample;
            }
            finally { Last = saved; }
        }

        /// Ödenen para tam dolardır; kuruşu zar belirler, böylece küçük bahiste de ortalama kaymaz.
        static int Settle(int bet, MachineRound r, double pays, Random dice)
        {
            r.pays = (float)pays;
            Last = r;
            return bet - (int)(bet * pays + dice.NextDouble());
        }

        /// Müşterinin huyu: on kişiden altısı erken bırakır, üçü bekler, biri sonuna kadar gider.
        /// Ne kadar beklediği geri ödemeyi değiştirmez, yalnız kazancın ne kadar seyrek ve büyük olduğunu değiştirir.
        static T Habit<T>(Random dice, T careful, T usual, T bold)
        {
            double p = dice.NextDouble();
            return p < .6 ? careful : p < .9 ? usual : bold;
        }

        // ---------- slot ----------
        public const int Symbols = 6;
        /// Slotun eli hesapta kazanç tablosuyla oynanır (HouseEdge); burada yalnız makaralarda görünecek semboller seçilir. Büyük kazanç yedidir.
        public static SlotRound Reels(float pays, Random dice)
        {
            var r = new SlotRound { pays = pays, stops = new int[3] };
            int same = pays > 10 ? 0 : pays > 4 ? 1 + dice.Next(2) : 3 + dice.Next(3);
            do for (int i = 0; i < 3; i++) r.stops[i] = r.Won ? same : dice.Next(Symbols);
            while (!r.Won && r.stops[0] == r.stops[1] && r.stops[1] == r.stops[2]);
            return r;
        }

        // ---------- roket ----------
        /// Roketin x katına varma ihtimali (1 - pay) / x. Müşteri kendi katında kolu çeker; roket önce patlarsa bahis gider.
        public static int Rocket(int bet, float edge, float keep, Random dice)
        {
            var (low, high) = Habit(dice, (1.2, 2.0), (2.0, 4.0), (4.0, 10.0));
            double stop = Math.Round(low + dice.NextDouble() * (high - low), 2), crash = Math.Clamp((1 - edge) / (1 - dice.NextDouble()), 1, 100);
            return Settle(bet, new RocketRound { stop = (float)stop, crash = (float)crash }, crash >= stop ? stop : 0, dice);
        }

        // ---------- mayın ----------
        public const int Boxes = 25, Mines = 5;
        /// İlk k kutunun hiçbirinde mayın olmama ihtimali.
        public static double Clear(int k)
        {
            double p = 1;
            for (int i = 0; i < k; i++) p *= (Boxes - Mines - i) / (double)(Boxes - i);
            return p;
        }

        /// 25 kutuda 5 mayın. k temiz kutunun karşılığı (1 - pay) / Clear(k) kattır, her kutu katı büyütür.
        public static int Minefield(int bet, float edge, float keep, Random dice)
        {
            var (few, many) = Habit(dice, (2, 3), (4, 5), (6, 8));
            int k = dice.Next(few, many + 1);
            var r = new MinesRound { order = Shuffled(Boxes, Boxes, dice), mines = new bool[Boxes], opened = k, back = 1 - keep };
            bool won = dice.NextDouble() < (1 - edge) / (1 - keep) * Clear(k);
            int next = k; // mayınlar bu sıradan sonraki kutularda
            if (!won)
            {
                // kaçıncı kutuda patladı: ilk mayının o kutudan çıkma ihtimaline göre
                double u = dice.NextDouble() * (1 - Clear(k));
                for (next = 0; next < k - 1 && 1 - Clear(next + 1) <= u; next++) { }
                r.opened = next + 1;
            }
            for (int i = 0; i < Mines; i++) r.mines[r.order[next + i]] = true;
            return Settle(bet, r, won ? r.PaysAt(k) : 0, dice);
        }

        /// 0..n-1 sayılarından karışık `take` tanesi.
        static int[] Shuffled(int n, int take, Random dice)
        {
            var all = new int[n];
            for (int i = 0; i < n; i++) all[i] = i;
            for (int i = 0; i < take; i++) { int j = dice.Next(i, n); (all[i], all[j]) = (all[j], all[i]); }
            if (take < n) Array.Resize(ref all, take);
            return all;
        }

        // ---------- plinko ----------
        /// Top her çivi sırasında yarı yarıya sağa ya da sola gider. Kutuların payı buradan çıkar: 1, 7, 21, 35, 35, 21, 7, 1 / 128.
        public const int PegRows = 7;
        /// Kutuların ödediği kat, soldan sağa. Ayarı yoktur (#837): geri ödeme 118 / 128, kasada %7,8 kalır.
        public static readonly int[] PlinkoPays = { 10, 4, 1, 0, 0, 1, 4, 10 };
        /// Topun boş kutuya düşme ihtimali ve tahtanın tek, sabit kasa payı.
        public const double PlinkoMiss = 70 / 128.0; public const float PlinkoEdge = 10 / 128f;

        /// Sonuç top bırakılmadan bellidir; tahtada görünen yol o kutuya götürür (PlinkoBoard).
        public static int Plinko(int bet, float edge, float keep, Random dice)
        {
            // edge sabit paydan büyükse bazı kazançlar, küçükse bazı kayıplar yeniden atılır (video poker gibi).
            double luck = (1 - edge) / (1 - keep);
            var r = Drop(dice);
            if (r.Won && dice.NextDouble() > luck) do r = Drop(dice); while (r.Won);
            else if (!r.Won && dice.NextDouble() < (luck - 1) / PlinkoMiss) r = Drop(dice);
            return Settle(bet, r, r.pays, dice);
        }
        static PlinkoRound Drop(Random dice)
        {
            var r = new PlinkoRound { path = dice.Next(1 << PegRows), shake = (float)dice.NextDouble() };
            r.pays = PlinkoPays[r.Box];
            return r;
        }

        // ---------- video poker ----------
        const int Jack = 9, Ace = 12;
        /// Ödeme tabloları 9/6, 8/5 ve 6/5: yalnız full house ve flush satırında ayrılırlar. Sıra HouseEdge.Games içindeki kurallarla aynı.
        static readonly int[] PayFull = { 9, 8, 6 }, PayFlush = { 6, 5, 5 };
        public static int Pays(PokerHand h, int table) => h switch
        {
            PokerHand.Royal => 800,
            PokerHand.StraightFlush => 50,
            PokerHand.Four => 25,
            PokerHand.FullHouse => PayFull[table],
            PokerHand.Flush => PayFlush[table],
            PokerHand.Straight => 4,
            PokerHand.Three => 3,
            PokerHand.TwoPair => 2,
            PokerHand.Jacks => 1,
            _ => 0,
        };
        /// Hold ile oynayan müşterinin eli boş bitirme ihtimali. Bütün 2.598.960 el sayılarak bulundu (MachineGameTests).
        public const double Miss = .544798;

        /// Jacks or Better: beş kart dağıtılır, müşteri tuttuklarını tutar, kalanlar bir kere değişir.
        public static int VideoPoker(int bet, float edge, float keep, Random dice)
        {
            var rules = HouseEdge.Of("videopoker").rules;
            int table = 0;
            for (int i = 1; i < rules.Length; i++) if (Math.Abs(rules[i].edge - keep) < Math.Abs(rules[table].edge - keep)) table = i;
            var r = Draw(table, dice);
            // edge ayardan büyükse bazı kazançlar, küçükse bazı kayıplar yeniden dağıtılır.
            double luck = (1 - edge) / (1 - keep);
            if (r.Won && dice.NextDouble() > luck) do r = Draw(table, dice); while (r.Won);
            else if (!r.Won && dice.NextDouble() < (luck - 1) / Miss) r = Draw(table, dice);
            return Settle(bet, r, r.pays, dice);
        }

        static PokerRound Draw(int table, Random dice)
        {
            var deck = Shuffled(52, 10, dice);
            var r = new PokerRound { dealt = new int[5], final = new int[5], table = table };
            Array.Copy(deck, r.dealt, 5);
            r.held = Hold(r.dealt);
            for (int i = 0; i < 5; i++) r.final[i] = (r.held >> i & 1) == 1 ? r.dealt[i] : deck[5 + i];
            r.hand = HandOf(r.final);
            r.pays = Pays(r.hand, table);
            return r;
        }

        /// Sıraların bitleri olarak on düzlük: A2345'ten 10JQKA'ya.
        static readonly int[] Straights = { 0x100F, 0x1F, 0x3E, 0x7C, 0xF8, 0x1F0, 0x3E0, 0x7C0, 0xF80, 0x1F00 };

        public static PokerHand HandOf(int[] cards)
        {
            Span<int> count = stackalloc int[13];
            int ranks = 0, pairs = 0, most = 0;
            bool flush = true, high = false;
            foreach (int c in cards) { count[c >> 2]++; ranks |= 1 << (c >> 2); flush &= (c & 3) == (cards[0] & 3); }
            for (int i = 0; i < 13; i++) { most = Math.Max(most, count[i]); if (count[i] == 2) { pairs++; high |= i >= Jack; } }
            bool straight = Array.IndexOf(Straights, ranks) >= 0;
            if (straight && flush) return ranks == Straights[9] ? PokerHand.Royal : PokerHand.StraightFlush;
            if (most == 4) return PokerHand.Four;
            if (most == 3 && pairs == 1) return PokerHand.FullHouse;
            if (flush) return PokerHand.Flush;
            if (straight) return PokerHand.Straight;
            if (most == 3) return PokerHand.Three;
            return pairs == 2 ? PokerHand.TwoPair : high ? PokerHand.Jacks : PokerHand.Nothing;
        }

        /// Müşterinin oynayışı: 32 tutuş seçeneğinden ortalaması en yüksek olanı seçer. Eşitse küçük kartları tutar.
        public static int Hold(int[] dealt)
        {
            var full = HandOf(dealt);
            int best = 0, bestSum = 0;
            double top = -1;
            for (int mask = 0; mask < 32; mask++)
            {
                double w = Worth(dealt, mask, full, out int sum);
                if (w < 0 || w < top || (w == top && sum >= bestSum)) continue;
                top = w; best = mask; bestSum = sum;
            }
            return best;
        }

        /// Bir tutuşun ortalama değeri, bahis = 1. Tutmaya değmezse -1.
        /// En iyi oyuna çok yakındır: 9/6 tabloda yüzde 99,53 geri öder, en iyi oyun 99,54.
        static double Worth(int[] dealt, int mask, PokerHand full, out int sum)
        {
            const double no = -1;
            int n = 0, ranks = 0, high = 0, low = 99, top = -1, suit = -1;
            bool suited = true;
            sum = 0;
            for (int i = 0; i < 5; i++)
            {
                if ((mask >> i & 1) == 0) continue;
                int r = dealt[i] >> 2, s = dealt[i] & 3;
                n++; sum += r; ranks |= 1 << r; low = Math.Min(low, r); top = Math.Max(top, r);
                if (r >= Jack) high++;
                if (suit >= 0 && s != suit) suited = false;
                suit = s;
            }
            if (n == 0) return .35;
            if (n == 5) return full >= PokerHand.Straight ? Pays(full, 1) : no;

            int kinds = 0, straights = 0; // kaç ayrı sıra var, kaç düzlüğe gider
            for (int m = ranks; m != 0; m &= m - 1) kinds++;
            foreach (int s in Straights) if ((ranks & ~s) == 0) straights++;

            if (kinds < n) return (n, kinds) switch
            {
                (4, 1) => 25,
                (4, 2) when full == PokerHand.TwoPair => 2.4,
                (3, 1) => 4.1,
                (2, 1) => high > 0 ? 1.5 : .8,
                _ => no,
            };
            if (n == 1) return high > 0 ? .47 : no;
            if (suited && low >= Jack - 1) return n == 4 ? 18 : n == 3 ? 1.3 : high == 2 ? .57 : top < Ace ? .48 : no; // royal yolunda
            if (n == 4 && suited) return straights > 0 ? 1.1 * (straights + 1) : 1;
            if (n == 4) return straights == 2 ? .68 + .06 * high : straights == 1 && high > 2 ? .34 + .06 * high : no;
            if (n == 3) return suited && straights > 0 ? .29 + .1 * (straights + high) : high == 3 && top < Ace ? .51 : no;
            return high == 2 ? .49 : no;
        }
    }

    // ---------- gece ----------

    /// Roket, mayın, video poker, slot ve plinko: gece oynanan elleri makinelerin ekranında ve tahtada gösterir. Makineyi yalnız müşteri oynar.
    /// Hesap yukarıda, modeller MachineShapes.cs ve PlinkoShapes.cs içinde, fiyatlar ItemStats'ta.
    public class Machines : GameSystem
    {
        /// Salondaki insanlardan (NightFloor) sonra.
        public override int Order => 20;
        static readonly string[] builtIn = { "rocket", "mines", "videopoker" };
        static int version = -1;
        static string[] keys;
        public static string[] Keys
        {
            get
            {
                if (Catalog.OldMode) return builtIn;
                if (version == ItemPacks.Version) return keys;
                var list = new List<string>(builtIn);
                foreach (var item in ItemPacks.All) if (item is GamePack { HasScreen: true }) list.Add(item.Key);
                keys = list.ToArray();
                version = ItemPacks.Version;
                return keys;
            }
        }
        NightSim Sim => G.Find<NightShift>()?.Sim;
        readonly PlinkoCrowd crowd = new();
        float look; readonly Random reels = new(); // yalnız görüntünün zarı, hesaba karışmaz

        static PlacedItem Item(int id) => World.I && World.I.items.TryGetValue(id, out var p) && p ? p : null;
        static void Light(int id, bool on) { if (Item(id) is { } p) foreach (var s in p.Screens) s.On = on; }

        /// Hesap müşteri daha yürürken de el oynatabilir; ekran yalnız başında biri otururken oynar.
        static bool Taken(PlacedItem p) { foreach (var s in p.seats) if (s.user && s.user.Seated) return true; return false; }

        /// Plinkoda top, tahtanın başındaki kişinin elidir: kalkmak üzere olan müşterinin önünde sıradakinin topu düşmez.
        bool AtBoard(Guest g, PlacedItem p) => G.Find<NightFloor>()?.BodyOf(g) is { } a && a.Using && a.seat.item == p;

        public override void NightStart()
        {
            look = 0; crowd.Clear(); clock = G.Minutes;
            if (Sim != null) Sim.Played += Show;
        }
        void Show(Guest g, GameTable t, int gain)
        {
            if (G.Skipping || Item(t.id) is not { } p || p.Screens.Count == 0) return;
            if (GamePacks.Of(t.type) is { } pack)
            {
                if (pack.DrawMinutes > 0) return; // çekilişi saat yapar (Draws)
                if (pack.SharedRoll && p.Screen && p.Screen.Round != null && p.Screen.Age <= 0) return; // aynı dönüş, ikinci oyuncu
                if (G.Find<NightFloor>()?.BodyOf(g) is not { Seated: true } body || body.seat?.item != p) return;
                int index = p.Screen ? 0 : p.seats.IndexOf(body.seat);
                int stake = Math.Min(Math.Max(1, (int)Math.Round(g.bet * Sim.BetMultiplier)), g.wallet + gain);
                if (index >= 0 && index < p.Screens.Count && stake > 0)
                    p.Screens[index].Play(pack.ScreenHand(1 - gain / (float)stake, reels));
                return;
            }
            if (p.Screen) { if (t.type == PlinkoBoard.Key ? AtBoard(g, p) : Taken(p)) p.Screen.Play(MachineGames.Last); return; }
            // slot sırası: el, müşterinin oturduğu makinede döner
            if (G.Find<NightFloor>()?.BodyOf(g) is not { } a || !a.Seated || a.seat?.item != p) return;
            int bet = Math.Min(g.bet, g.wallet + gain), at = p.seats.IndexOf(a.seat);
            if (at < p.Screens.Count) p.Screens[at].Play(MachineGames.Reels(gain < 0 && bet > 0 ? 1 - gain / (float)bet : 0, reels));
        }

        /// Saatle çekiliş yapan oyunlar (Keno). Panoda oynayan olmasa da çekilir, hesap da aynı dakikaya bakar (NightSim.Draws).
        int clock;
        void Draws()
        {
            if (G.Minutes == clock) return;
            clock = G.Minutes;
            foreach (var t in Sim.Plan.tables)
                if (GamePacks.Of(t.type) is { DrawMinutes: > 0 } pack && clock % pack.DrawMinutes == 0 && Item(t.id) is { } p && p.Screen) p.Screen.Play(pack.ScreenHand(0, reels));
        }

        /// Bozulan ya da kapatılan makinenin ekranı kararır.
        public override void Tick(float dt)
        {
            if (Sim == null || G.Skipping) return;
            Draws();
            foreach (var t in Sim.Plan.tables) if (t.type == PlinkoBoard.Key && Item(t.id) is { } p) crowd.Step(p);
            if ((look -= dt) > 0) return;
            look = .5f;
            foreach (var t in Sim.Plan.tables) Light(t.id, t.open);
        }
        public override void NightEnd(NightReport report)
        {
            Lights();
        }

        // ---------- gündüz ----------
        /// Eşya konunca, tadilat bitince, kayıt açılınca: elektriksiz ya da bozuk makinenin ekranı gündüz de karanlıktır.
        public override void BuildUI(TycoonHud hud) { if (World.I) World.I.Changed += HallChanged; }
        void HallChanged()
        {
            if (Game.I != G) { World.I.Changed -= HallChanged; return; }
            if (G.Phase == Phase.Day) Lights();
        }
        void Lights()
        {
            if (G.Venue == null) return;
            foreach (var d in G.Venue.hall.items) Light(d.id, G.OutOfUse(d) == null);
        }

        // ---------- deneme ----------
        /// Ekranda denemek için, bu makinenin ayarıyla kazanılan ya da kaybedilen bir el. Kasaya yazılmaz.
        public static MachineRound Sample(ItemData d, bool won, Random dice)
        {
            if (GamePacks.Of(d.type) is { } pack)
                return pack.ScreenHand(won ? CostNumbers.BigPay(HouseEdge.Of(d.type)) + 1 : 0, dice);
            if (d.type == "slot") return MachineGames.Reels(won ? HouseEdge.Of("slot").wins[dice.Next(3)].pays + 1 : 0, dice);
            do HouseEdge.Deal(HouseEdge.Of(d.type), 10, HouseEdge.Edge(d), dice); while (MachineGames.Last.Won != won);
            return MachineGames.Last;
        }

        public override void Dev(DevMenu m)
        {
            foreach (var game in HouseEdge.Games)
                m.Row(game.name, () => "", ("place", () => Place(game.key)), ("play", () => { if (!Preview(game.key)) Hud.I.Toast("Place an active game first"); }));
            m.Button("Place the 3 machines", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                foreach (var key in builtIn) if (G.Find<ItemShop>()?.Gift(Catalog.Get(key)) != true) Hud.I.Toast("No room for " + Lang.T(Catalog.Get(key).name));
            });
            m.Button("Place a plinko wall", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                if (G.Find<ItemShop>()?.Gift(Catalog.Get(PlinkoBoard.Key)) != true) Hud.I.Toast("No free wall for it");
            });
            m.Button("Screens: win", () => PlayAll(true));
            m.Button("Screens: lose", () => PlayAll(false));
            m.Row("Slot win lights", () => "", ("small", () => SlotWin(3)), ("big", () => SlotWin(9)));
            m.Button("Slots: first two match", () => PlayAll(false, true));
        }
        /// Her slot sırasının ortasındaki makine kazanır: koşan ampuller (#1001).
        internal static void SlotWin(float pays)
        {
            if (!World.I) return;
            foreach (var item in World.I.items.Values)
                if (item && item.data.type == "slot" && item.Screens.Count > 0) item.Screens[item.Screens.Count / 2].Play(MachineGames.Reels(pays, new Random()));
        }
        void Place(string key)
        {
            if (!GameMode.Building || !World.I) { Hud.I.Toast("Only by day"); return; }
            if (G.Find<ItemShop>()?.Gift(Catalog.Get(key)) != true) Hud.I.Toast("No free space");
        }

        public static bool Preview(string key)
        {
            if (!World.I) return false;
            foreach (var item in World.I.items.Values)
            {
                if (!item || item.data.type != key) continue;
                if (item.Bets != null) { item.Bets.Preview(); return true; }
                foreach (var screen in item.Screens)
                {
                    if (!screen.On) continue;
                    screen.Play(MachineGames.PreviewWin(item.data));
                    return true;
                }
            }
            return false;
        }

        static void PlayAll(bool won, bool close = false)
        {
            var dice = new Random();
            bool any = false;
            foreach (var p in World.I.items.Values)
            {
                if (close && p.data.type != "slot") continue;
                foreach (var s in p.Screens)
                {
                    var r = Sample(p.data, won, dice);
                    while (close && r is SlotRound { Close: false }) r = Sample(p.data, won, dice);
                    any = true;
                    s.Play(r);
                }
            }
            if (!any) Hud.I.Toast("Place a machine first");
        }
    }
}
