using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masadaki bir elin süresi: başlar, sonuç görünür (Land), okunsun diye biraz durur (Seconds), ödeme ve yeni bahisten sonra (Rest) yenisi gelebilir.
    public abstract class TableRound
    {
        protected float t = float.MaxValue;
        /// Masada duyulan an: ses ve perdesi (TableBets.Sounded). before: önceki karedeki zaman.
        public System.Action<string, float> Sounded;
        protected float before;
        protected void Say(string sound, float pitch = 1) => Sounded?.Invoke(sound, pitch);
        /// Elin bu anı bu karede mi geçildi?
        protected bool Just(float at) => before < at && t >= at;
        protected abstract (float land, float seconds, float rest) Times { get; }
        /// Elin başından beri geçen saniye.
        public float Time => t;
        public bool Playing => t < Times.seconds;
        public bool Ready => t >= Times.seconds + Times.rest;
        /// Sonuç masada görünüyor mu?
        public virtual bool Landed => t < float.MaxValue && t >= Times.land;
        /// Bahislerin örtüye sürülme payı (0-1). Bahsin yeri belliyse hep 0.
        public virtual float Pushed => 0;
        /// Krupiyenin elinin olması gereken yer; işi yoksa null.
        public abstract Vector3? Hand { get; }
        public abstract void Step(float dt);
        public abstract void Clear();
        /// Oyuncu kalktı: önündeki kartlar da kalkar.
        public virtual void Hide(int seat) { }
    }

    /// Blackjack'in eli (#557, yalnız House Edge). Eski kartlar toplanır, oyunculara ve krupiyeye ikişer kart dağıtılır, krupiyenin kapalı kartı açılır.
    /// Kartlar hesabın sonucuna uyar: kazananın toplamı krupiyeninkinden büyük, kaybedeninki küçüktür. Kimse 21'i geçmez.
    public class TableCards : TableRound
    {
        /// Toplama, dağıtma ve krupiyenin kapalı kartının açılması, elin başından (saniye).
        public const float Sweep = .3f, Dealt = 1.3f, Land = 1.6f, Seconds = 2.05f, Rest = 1.15f;
        /// Bir kartın bölünüşü, gerçek krupiye videosundan (#771; saniyede 24 kare, üç kart: 29, 30 ve yaklaşık 30 kare).
        /// Elin karta gidip onu yerine götürmesi 11, 10 ve 11 kare; kartın üstünde durması 5, 7 ve 10; boş dönüp yenisini alması kalanı.
        public const float Carry = .36f, Press = .22f;
        /// Kart bundan kısa sürede gitmez (saniye): kalabalık masada göz izleyebilsin. Fark, üstünde durmadan düşer.
        const float Fly = .08f;
        /// Bir kartın süresi one iken yerine gitme süresi.
        static float Flight(float one) => Mathf.Max(one * Carry, Mathf.Min(Fly, one * (Carry + Press)));
        protected override (float, float, float) Times => (Land, Seconds, Rest);

        /// Baskıdaki dört kart: as, papaz, yedi, onlu (Tools/make_textures.py).
        public const int Faces = 4;
        static readonly int[] worth = { 11, 10, 7, 10 };
        /// Yüzlerin modelleri: masada hiç görünmez, kartlar buradan alır.
        public static string Face(int face) => $"{TableBets.Live}face{face}";
        /// İki kartın toplamı. İki as 12 eder.
        public static int Total(int a, int b) => worth[a] + worth[b] is > 21 ? 12 : worth[a] + worth[b];

        class Pair
        {
            public Transform[] card; public Vector3[] at; public Quaternion[] lies; public int[] face = new int[2]; public (int a, int b) next;
            /// Kartları masada. Yeni ele giriyor.
            public bool old, plays;
            public int Sum => Total(face[0], face[1]);
        }
        readonly Pair[] seats; readonly Pair dealer; readonly Mesh[] faces = new Mesh[Faces];
        readonly Vector3 bank, shoe; readonly List<(Pair pair, int card)> order = new();
        readonly List<(int a, int b)> fits = new();

        /// Masada kart yoksa null.
        public static TableCards Of(Transform visual, Built b, int seats) => visual.Find(TableBets.Dealer + 0) ? new TableCards(visual, b, seats) : null;

        /// shoe: kartların elden çıktığı yer. Kutu krupiyenin erişebileceği uzaklıktadır; geniş masada eli kutunun kenarına kadar uzanır.
        TableCards(Transform visual, Built b, int count)
        {
            var stand = b.seats.Find(s => s.kind == SeatKind.Dealer);
            (bank, shoe) = (b.bank, HandReach.Near(stand.pos, b.shoe, HandReach.Standing * .92f));
            for (int i = 0; i < Faces; i++) if (visual.Find(Face(i)) is { } f) { faces[i] = f.TryGetComponent(out MeshFilter m) ? m.sharedMesh : null; TableBets.Set(f, false); }
            Pair Of(string a, string c, float yaw) => new()
            {
                card = new[] { visual.Find(a), visual.Find(c) }, at = new[] { visual.Find(a).localPosition, visual.Find(c).localPosition },
                lies = new[] { Quaternion.Euler(0, yaw + 6, 0), Quaternion.Euler(0, yaw - 6, 0) }
            };
            seats = new Pair[count];
            for (int i = 0; i < count; i++) seats[i] = Of(TableBets.Cards(i, 0), TableBets.Cards(i, 1), b.seats[i].yaw);
            dealer = Of(TableBets.Dealer + 0, TableBets.Dealer + 1, 0);
            Clear();
        }

        // ---------- sorular (testler ve galeri) ----------
        /// Oyuncunun ve krupiyenin toplamı. Eli yoksa 0.
        public int Sum(int seat) => seats[seat].old ? seats[seat].Sum : 0;
        public int DealerSum => dealer.old ? dealer.Sum : 0;

        /// Yeni el. result: oynamayan null, kazanan 1, kaybeden -1, berabere 0.
        /// Oyuncunun ilk iki kartı 21: as ve onluk (#694).
        public const int Natural = 2;
        public void Deal(IReadOnlyList<int?> result, System.Random dice)
        {
            t = 0; order.Clear();
            bool plain = false; foreach (var r in result) plain |= r == 1; // krupiyede 20 varken yalnız 21 kazanır, o da blackjacktir
            Pick(dealer, s => s is 17 or 18 || s == 20 && !plain, dice);
            int sum = Total(dealer.next.a, dealer.next.b);
            for (int i = 0; i < seats.Length; i++)
            {
                var p = seats[i]; p.plays = result[i] != null; if (!p.plays) continue;
                int want = result[i].Value; Pick(p, s => want == Natural ? s == 21 : s < 21 && System.Math.Sign(s - sum) == want, dice);
            }
            dealer.plays = true;
            for (int c = 0; c < 2; c++) { foreach (var p in seats) if (p.plays) order.Add((p, c)); order.Add((dealer, c)); }
            swept = false;
        }
        bool swept;

        void Pick(Pair p, System.Predicate<int> right, System.Random dice)
        {
            fits.Clear();
            for (int a = 0; a < Faces; a++) for (int b = 0; b < Faces; b++) if (right(Total(a, b))) fits.Add((a, b));
            p.next = fits[dice.Next(fits.Count)];
        }

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt;
            if (before == 0 && dealer.old) Say("gather");
            if (!swept) { if (t < Sweep) { Gather(t / Sweep); return; } Swept(); }
            float one = (Dealt - Sweep) / Mathf.Max(1, order.Count);
            float fly = Flight(one);
            for (int i = 0; i < order.Count; i++) { Bring(order[i].pair, order[i].card, (t - Sweep - i * one) / fly); if (Just(Sweep + i * one)) Say("deal"); }
            if (order.Count > 0 && Just(Mathf.Lerp(Dealt, Land, .4f))) Say("flip"); // krupiyenin kapalı kartı
        }

        internal static Vector3 GatherAt(Vector3 at, Vector3 bank, float k, int i)
        {
            float pull = Mathf.SmoothStep(0, 1, (k - i * .22f) / .32f) * Mathf.SmoothStep(1, 0, (k - .62f) / .38f);
            return Vector3.Lerp(at, bank + Vector3.up * (i * .012f), pull);
        }

        internal void GatherWin(int seat, float k)
        {
            var p = seats[seat];
            for (int i = 0; i < 2; i++) p.card[i].localPosition = GatherAt(p.at[i], bank, k, i);
        }

        /// Eski kartlar krupiyeye döner.
        void Gather(float k)
        {
            void Back(Pair p) { if (p.old) for (int c = 0; c < 2; c++) p.card[c].localPosition = TableBets.Slide(p.at[c], bank, k); }
            foreach (var p in seats) Back(p); Back(dealer);
        }
        void Swept()
        {
            swept = true;
            void New(Pair p)
            {
                p.old = p.plays; for (int c = 0; c < 2; c++) TableBets.Set(p.card[c], false);
                if (!p.plays) return;
                (p.face[0], p.face[1]) = p.next; p.plays = false;
                for (int c = 0; c < 2; c++) if (faces[p.face[c]] && p.card[c].TryGetComponent(out MeshFilter m)) m.sharedMesh = faces[p.face[c]];
            }
            foreach (var p in seats) New(p); New(dealer);
        }

        /// Kart kutudan kapalı gelir ve yerinde açılır. Krupiyenin ikinci kartı en son açılır.
        void Bring(Pair p, int c, float k)
        {
            if (k <= 0 || !p.old) return;
            var card = p.card[c]; TableBets.Set(card, true); bool hole = p == dealer && c == 1;
            float open = hole ? (t - Dealt) / (Land - Dealt) : (k - .5f) / .35f; // videoda kart yolun üçte ikisinde yan durur, varmadan açıktır
            card.localPosition = TableBets.Slide(shoe, p.at[c], k) + (hole ? Vector3.up * (Mathf.Sin(Mathf.Clamp01(open) * Mathf.PI) * .06f) : Vector3.zero);
            card.localRotation = p.lies[c] * Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, open)));
        }

        /// Toplarken kartların peşinde, dağıtırken elden çıkan kartta, sonra kapalı kartta.
        public override Vector3? Hand
        {
            get
            {
                if (t >= Land + .1f) return null;
                if (!swept)
                {
                    var sum = Vector3.zero; int n = 0; foreach (var p in seats) if (p.old) { sum += p.card[0].localPosition; n++; }
                    return n > 0 ? sum / n : bank;
                }
                if (t >= Dealt - .08f) return dealer.card[1].localPosition;
                if (order.Count == 0) return bank;
                float one = (Dealt - Sweep) / Mathf.Max(1, order.Count);
                int now = Mathf.Clamp((int)((t - Sweep) / Mathf.Max(.001f, one)), 0, order.Count - 1);
                var (pair, card) = order[now]; float into = t - Sweep - now * one, back = one * (Carry + Press);
                // kartla gider, üstünde durur, boş el sıradaki kart için kutuya döner
                if (into > back) return Vector3.Lerp(pair.at[card], shoe, Mathf.SmoothStep(0, 1, (into - back) / (one - back)));
                return pair.card[card].gameObject.activeSelf ? pair.card[card].localPosition : shoe;
            }
        }

        /// Kalkanın kartları kalkar.
        public override void Hide(int seat) { seats[seat].old = seats[seat].plays = false; foreach (var c in seats[seat].card) TableBets.Set(c, false); }
        /// Masa boşaldı.
        public override void Clear()
        {
            t = float.MaxValue; order.Clear(); swept = true; dealer.old = dealer.plays = false; foreach (var c in dealer.card) TableBets.Set(c, false);
            for (int i = 0; i < seats.Length; i++) Hide(i);
        }
    }

    /// Pokerin eli (#651, yalnız House Edge). Eski kartlar toplanır, oynayanlara ikişer kapalı kart dağıtılır, bahisler ortaya sürülür, ortaya beş kart açılır, sonra eller açılır.
    /// Kartlar hesabın sonucuna uyar: kazananların eli aynı ve en iyisidir, kaybedenlerinki daha kötüdür. Kimse kazanmadıysa herkes elini kapalı bırakır, bahisleri krupiye toplar.
    public class TablePoker : TableRound
    {
        /// Toplama, dağıtma, ortadaki ilk kart ve sonuncunun gelişi, ellerin açılması (saniye, elin başından).
        public const float Sweep = .3f, Dealt = .95f, Flop = 1.05f, River = 1.65f, Land = 2.2f, Seconds = 2.85f, Rest = 1.1f;
        /// Bahislerin ortaya sürülmesi: kartlar geldikten sonra.
        const float PushFrom = .6f, Push = .5f, Fly = .26f;
        /// Kartın geldikten bu kadar sonra yüzü döner.
        const float Turn = Fly * .45f;
        public const int OnBoard = 5;
        protected override (float, float, float) Times => (Land, Seconds, Rest);
        public override float Pushed => Mathf.Clamp01((t - PushFrom) / Push);

        /// Ortadaki kartların ve destenin parçaları.
        public const string Deck = TableBets.Live + "deck";
        public static string Board(int i) => $"{TableBets.Live}board{i}";

        class Card { public Transform card; public Vector3 at; public Quaternion lies; public int face, next; public bool old; }
        readonly Card[] board = new Card[OnBoard]; readonly Card[][] seats; readonly bool[] plays, left; readonly Mesh[] faces = new Mesh[TableCards.Faces];
        readonly Vector3 bank, shoe; readonly Rect pot; readonly float high; readonly List<Card> order = new(); bool swept = true, shown;

        /// Masada ortadaki kartlar yoksa null.
        public static TablePoker Of(Transform visual, Built b, int seats) => visual.Find(Board(0)) ? new TablePoker(visual, b, seats) : null;

        TablePoker(Transform visual, Built b, int count)
        {
            (bank, shoe, pot) = (b.bank, b.shoe, b.layout);
            for (int i = 0; i < faces.Length; i++) if (visual.Find(TableCards.Face(i)) is { } f) { faces[i] = f.TryGetComponent(out MeshFilter m) ? m.sharedMesh : null; TableBets.Set(f, false); }
            Card Of(string name, float yaw) { var c = visual.Find(name); return new Card { card = c, at = c.localPosition, lies = Quaternion.Euler(0, yaw, 0) }; }
            for (int i = 0; i < OnBoard; i++) board[i] = Of(Board(i), 0);
            seats = new Card[count][]; plays = new bool[count]; left = new bool[count];
            for (int i = 0; i < count; i++) seats[i] = new[] { Of(TableBets.Cards(i, 0), b.seats[i].yaw + 5), Of(TableBets.Cards(i, 1), b.seats[i].yaw - 7) };
            high = visual.Find(TableBets.Bet(0)).localPosition.y; Clear();
        }

        // ---------- sorular (testler ve galeri) ----------
        /// Oyuncunun ortadaki kartlarla en iyi eli. Büyük olan kazanır, eli yoksa 0.
        public int Best(int seat) => seats[seat][0].old ? Rank(Count(c => c.face), seats[seat][0].face, seats[seat][1].face) : 0;
        /// Bu el sonunda kartlar açılıyor mu? Kazanan yoksa açılmaz.
        public bool Shown => shown;
        /// Bahsin ortadaki yeri: iki sıra, üst üste gelmez.
        public Vector3 Spot(int seat) => new(Mathf.Lerp(pot.xMin, pot.xMax, (seat + .5f) / seats.Length), high, seat % 2 == 0 ? pot.yMax : pot.yMin);

        // ---------- elin gücü ----------
        /// Yüzlerin sırası, baskıdaki dört karttan: as, papaz, onlu, yedi.
        static readonly int[] value = { 3, 2, 0, 1 };
        readonly int[] counted = new int[4];
        int[] Count(System.Func<Card, int> face) { System.Array.Clear(counted, 0, 4); foreach (var c in board) counted[value[face(c)]]++; return counted; }

        /// Yedi kartın en iyi beşi. common: ortadaki kartların sayısı, değerine göre. Bu dört değerle kent olmaz; bir değerden dörtten çok kart çıkarsa böyle el yoktur (0).
        public static int Rank(IReadOnlyList<int> common, int a, int b)
        {
            int Has(int v) => common[v] + (value[a] == v ? 1 : 0) + (value[b] == v ? 1 : 0);
            int four = -1, three = -1, two = -1, second = -1;
            for (int v = 3; v >= 0; v--)
            {
                int n = Has(v); if (n > 4) return 0;
                if (n == 4) four = v; else if (n == 3 && three < 0) three = v; else if (n >= 2) { if (two < 0) two = v; else if (second < 0) second = v; }
            }
            // eldeki kartlardan sonra kalan en büyükler
            int Rest(int count, int skip, int skip2) { int sum = 0; for (int v = 3; v >= 0 && count > 0; v--) for (int n = v == skip || v == skip2 ? 0 : Has(v); n > 0 && count > 0; n--, count--) sum = sum * 4 + v; return sum; }
            if (four >= 0) return 5000 + four * 64 + Rest(1, four, -1);
            if (three >= 0 && two >= 0) return 4000 + three * 64 + two;
            if (three >= 0) return 3000 + three * 64 + Rest(2, three, -1);
            if (second >= 0) return 2000 + two * 64 + second * 16 + Rest(1, two, second);
            return 1000 + two * 64 + Rest(3, two, -1);
        }

        // ---------- el ----------
        readonly List<(int a, int b, int rank)> hands = new(); readonly List<int> levels = new();

        /// Yeni el. result: oynamayan null, kazanan 1, kaybeden -1.
        public void Deal(IReadOnlyList<int?> result, System.Random dice)
        {
            t = 0; swept = shown = false; order.Clear(); bool lost = false;
            foreach (var r in result) { shown |= r == 1; lost |= r is <= 0; }
            // ortada bir değerden en çok iki kart: ellerin gücü birbirinden ayrılır
            for (int i = 0; i < OnBoard; i++) do board[i].next = dice.Next(TableCards.Faces); while (Same(i) > 1);
            var common = Count(c => c.next); hands.Clear(); levels.Clear();
            for (int a = 0; a < TableCards.Faces; a++) for (int b = 0; b < TableCards.Faces; b++) if (Rank(common, a, b) is > 0 and var rank) { hands.Add((a, b, rank)); if (!levels.Contains(rank)) levels.Add(rank); }
            levels.Sort(); int best = levels[dice.Next(lost ? levels.Count / 2 : 0, levels.Count)];
            for (int i = 0; i < seats.Length; i++)
            {
                plays[i] = result[i] != null; left[i] = false; if (!plays[i]) continue;
                bool won = result[i] == 1; int n = 0; (int a, int b, int rank) take = default;
                foreach (var h in hands) if ((won ? h.rank == best : !shown || h.rank < best) && dice.Next(++n) == 0) take = h;
                (seats[i][0].next, seats[i][1].next) = (take.a, take.b);
            }
        }
        int Same(int i) { int n = 0; for (int j = 0; j < i; j++) if (board[j].next == board[i].next) n++; return n; }

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt;
            if (before == 0 && board[0].old) Say("gather");
            if (!swept) { if (t < Sweep) { Gather(t / Sweep); return; } Swept(); }
            float one = Gap, fly = Mathf.Min(Fly, one * 2);
            for (int i = 0; i < order.Count; i++) if (order[i].old) { Bring(order[i], (t - Sweep - i * one) / fly, shown ? (t - River - Fly) / (Land - River - Fly) : 0); if (Just(Sweep + i * one)) Say("deal"); }
            for (int i = 0; i < OnBoard; i++) { float k = (t - Comes(i)) / Fly; Bring(board[i], k, (k - .45f) / .55f); }
            if (Just(PushFrom)) Say("chips"); // bahisler ortaya
            if (Just(Comes(0) + Turn)) Say("card"); // üç kart birlikte, sonra birer birer
            if (Just(Comes(3) + Turn)) Say("flip"); if (Just(Comes(4) + Turn)) Say("flip", .94f);
            if (shown && Just(River + Fly)) Say("show");
        }
        float Gap => (Dealt - Sweep) / (order.Count + 1);
        /// Ortadaki kartın geldiği an: üçü birlikte, sonra birer birer.
        static float Comes(int i) => i < 3 ? Flop + i * .06f : i == 3 ? (Flop + River) / 2 + .04f : River;

        void Gather(float k)
        {
            foreach (var c in board) if (c.old) c.card.localPosition = TableBets.Slide(c.at, shoe, k);
            foreach (var s in seats) foreach (var c in s) if (c.old) c.card.localPosition = TableBets.Slide(c.at, shoe, k);
        }
        void Swept()
        {
            swept = true;
            void New(Card c, bool comes)
            {
                TableBets.Set(c.card, false); c.old = comes; if (!comes) return;
                c.face = c.next; if (faces[c.face] && c.card.TryGetComponent(out MeshFilter m)) m.sharedMesh = faces[c.face];
            }
            foreach (var c in board) New(c, true);
            for (int i = 0; i < seats.Length; i++) foreach (var c in seats[i]) New(c, plays[i] && !left[i]);
            for (int h = 0; h < 2; h++) for (int i = 0; i < seats.Length; i++) if (seats[i][h].old) order.Add(seats[i][h]);
        }
        /// Kart desteden kapalı gelir; open: açılma payı.
        void Bring(Card c, float k, float open)
        {
            if (k <= 0) return; TableBets.Set(c.card, true); open = Mathf.Clamp01(open);
            c.card.localPosition = TableBets.Slide(shoe, c.at, k) + Vector3.up * (k >= 1 ? Mathf.Sin(open * Mathf.PI) * .05f : 0);
            c.card.localRotation = c.lies * Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, open)));
        }

        /// Kartları toplarken ve dağıtırken elden çıkan kartta, sonra ortaya açtığı kartta.
        public override Vector3? Hand
        {
            get
            {
                if (t >= River + Fly + .1f) return null;
                if (!swept) return board[2].old ? board[2].card.localPosition : shoe;
                if (t < Dealt && order.Count > 0) { var c = order[Mathf.Clamp((int)((t - Sweep) / Gap), 0, order.Count - 1)].card; return c.gameObject.activeSelf ? c.localPosition : shoe; }
                for (int i = OnBoard - 1; i >= 0; i--) if (t >= Comes(i)) return board[i].card.gameObject.activeSelf ? board[i].card.localPosition : shoe;
                return shoe;
            }
        }

        public override void Hide(int seat) { left[seat] = true; foreach (var c in seats[seat]) { c.old = false; TableBets.Set(c.card, false); } }
        /// Masa boşaldı.
        public override void Clear()
        {
            t = float.MaxValue; order.Clear(); swept = true; shown = false; foreach (var c in board) { c.old = false; TableBets.Set(c.card, false); }
            for (int i = 0; i < seats.Length; i++) Hide(i);
        }
    }
}
