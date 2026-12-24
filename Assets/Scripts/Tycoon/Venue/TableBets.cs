using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masada oyuncuların önündeki fiş ve kartlar (#441, #507, yalnız House Edge): blackjack, rulet, Hi-Lo ve barbut. Sandalye boşken hiçbiri görünmez.
    /// El bitince bahis kazanana ya da kasaya kayar, yığını büyür ya da küçülür, kartlar yenilenir, yeni bahis konur.
    /// Eller hesapta saniyede bir oynanır, burada birkaçı tek harekette toplanır.
    /// Hi-Lo ve barbutta önce bahisler 7'nin altına ya da üstüne sürülür, sonra kart açılır ya da zar atılır (TableThrow), en son ödenir. Zamanı dışarıdan alır: hızla hızlanır, duraklatınca durur.
    public class TableBets
    {
        /// Bir hareketin süresi ve iki hareketin başlangıcı arasındaki en kısa süre.
        public const float Seconds = 1, Rest = 2.6f;
        /// Yığın bu kadar fişlik tek modeldir; azalınca masanın içine gömülür, altı görünmez.
        public const int Most = 10, Least = 1;
        public const float ChipHigh = .013f;
        const float Hop = .09f;

        /// Parçaların adı (Built.partMeshes). Live ile başlayanlar yalnız burada, Still yalnız eski modlarda ve küçük resimde görünür.
        public const string Live = "seat", Still = "still", Dealer = Live + "dealer";
        public static string Stack(int i) => $"{Live}{i}stack";
        public static string Bet(int i) => $"{Live}{i}bet";
        public static string Cards(int i, int hand) => $"{Live}{i}cards{hand}";
        public static bool IsLive(string kind) => kind.StartsWith(Live);

        /// Bir oyuncunun ya da krupiyenin iki kartlık eli. İki ayrı el sırayla gelir: kartların değiştiği görünsün.
        class Hand
        {
            public Transform[] pair; public Vector3[] at; public int now; public bool swapped;
            public void Show(bool on) { for (int i = 0; i < 2; i++) Set(pair[i], on && i == now); }
            /// k: hareketin payı (0-1). Eski kartlar toplanır, yenileri kutudan gelir.
            public void Move(float k, Vector3 bank, Vector3 shoe)
            {
                if (k < .4f) pair[now].localPosition = Slide(at[now], bank, k / .4f);
                else pair[now].localPosition = Slide(shoe, at[now], (k - .45f) / .4f);
            }
        }

        class Place
        {
            public Transform stack, bet; public Vector3 stackAt, betAt, from; public Hand hand;
            public bool taken, waiting, won, paid, inHand, left; public int count, pending; public float t = Seconds;
        }

        readonly List<Place> places = new();
        readonly Hand dealer; float dealerT = Seconds;
        readonly TableThrow toss;
        /// 7 gelirse ya da kart eşitse hepsi kasanın mı (masanın kuralı, HouseEdge). Değilse o sonuç hiç gösterilmez: hesapta kaybeden bahsin hepsini verir.
        public bool SevenToHouse;
        /// Hi-Lo'nun kartı ya da barbutun zarları. Rulet ve blackjack'te null.
        public TableThrow Toss => toss;
        readonly Vector3 bank, shoe; readonly Rect layout; readonly System.Random dice;

        /// Masada canlı parça yoksa null.
        public static TableBets Of(Transform visual, Built b, int seed) => b.partMeshes.Exists(p => p.kind == Stack(0)) ? new TableBets(visual, b, seed) : null;

        TableBets(Transform visual, Built b, int seed)
        {
            (bank, shoe, layout, dice) = (b.bank, b.shoe, b.layout, new System.Random(seed));
            Hand Pair(string a, string c) => visual.Find(a) is { } x && visual.Find(c) is { } y ? new Hand { pair = new[] { x, y }, at = new[] { x.localPosition, y.localPosition } } : null;
            for (int i = 0; visual.Find(Stack(i)) is { } stack; i++)
            {
                var bet = visual.Find(Bet(i));
                places.Add(new Place { stack = stack, bet = bet, stackAt = stack.localPosition, betAt = bet.localPosition, hand = Pair(Cards(i, 0), Cards(i, 1)) });
            }
            dealer = Pair(Dealer + 0, Dealer + 1);
            toss = TableThrow.Of(visual, shoe, layout, places.Count);
            foreach (var p in places) Clear(p);
            dealer?.Show(false);
        }

        // ---------- sorular (testler ve galeri) ----------
        public int Count => places.Count;
        public int Chips(int seat) => places[seat].count;
        public bool Shown(int seat) => places[seat].stack.gameObject.activeSelf;
        public bool Moving(int seat) => places[seat].taken && (places[seat].inHand || places[seat].t < Seconds);
        public bool InHand(int seat) => places[seat].inHand;
        public bool Won(int seat) => places[seat].won;
        public int HandOf(int seat) => places[seat].hand?.now ?? 0;

        /// Bir el oynandı. gain: kasanın kazancı, eksiyse oyuncu kazandı.
        public void Played(int seat, int gain)
        {
            if (seat < 0 || seat >= places.Count) return;
            places[seat].pending += gain; places[seat].waiting = true;
        }

        /// taken: sandalyede oturan var mı. ready: sonuç belli mi (rulette top düştü mü).
        public void Step(float dt, IReadOnlyList<bool> taken, bool ready)
        {
            bool any = false, dealt = false;
            for (int i = 0; i < places.Count; i++)
            {
                var p = places[i]; bool sits = i < taken.Count && taken[i];
                if (sits != p.taken) { if (sits) Sit(p); else if (p.inHand) Leave(p); else Clear(p); }
                any |= sits || p.left; if (p.left) { if (dt > 0) Collect(p, dt); continue; }
                if (!sits || dt <= 0) continue;
                p.t += dt;
                if (toss == null && p.waiting && ready && p.t >= Rest) { Resolve(p); dealt = true; }
                if (p.t < Seconds + dt) Move(p);
            }
            if (toss != null) Round(dt, any);
            if (dealer == null) return;
            dealer.Show(any);
            if (dt <= 0) return;
            dealerT += dt;
            if (dealt && dealerT >= Rest) dealerT = 0;
            if (dealerT < Seconds + dt) Turn(dealer, dealerT);
        }

        /// Hi-Lo ve barbutun eli: masada bekleyen sonuçların hepsi tek atışta görülür.
        void Round(float dt, bool any)
        {
            if (!any) { toss.Clear(); return; }
            if (dt <= 0) return;
            if (toss.Ready) Begin();
            bool was = toss.Playing; toss.Step(dt);
            foreach (var p in places)
            {
                if (!p.inHand) continue;
                if (toss.Playing) p.bet.localPosition = Slide(p.betAt, p.from, toss.Pushed);
                else if (was) { p.inHand = p.paid = false; p.t = 0; if (!p.left) Move(p); }
            }
        }
        /// Sonuçlar belli, zar onlara uyar: kazananın bahsi gelen tarafa, kaybedeninki öbür tarafa konur. Kazanan yoksa 7 de gelebilir.
        void Begin()
        {
            int n = 0, wins = 0; Place shooter = null;
            foreach (var p in places)
            {
                if (!p.waiting) continue;
                (p.inHand, p.won, p.pending, p.waiting) = (true, p.pending < 0, 0, false);
                if (p.won) wins++;
                if (dice.Next(++n) == 0) shooter = p;
            }
            if (n == 0) return;
            int side = wins == 0 && SevenToHouse && dice.NextDouble() < toss.Sevens ? 0 : Coin();
            for (int i = 0; i < places.Count; i++) if (places[i] is { inHand: true } p) p.from = toss.Spot(side == 0 ? Coin() : p.won ? side : -side, i);
            toss.Throw(side, shooter.stackAt, dice);
        }
        int Coin() => dice.Next(2) * 2 - 1;

        void Sit(Place p)
        {
            Clear(p);
            p.taken = true; p.count = dice.Next(4, 8); p.t = Rest; p.betAt = Spot(p);
            p.bet.localPosition = p.betAt; Height(p);
            Set(p.stack, true); Set(p.bet, true); p.hand?.Show(true);
        }
        static void Clear(Place p)
        {
            p.taken = p.waiting = p.inHand = p.left = false; p.pending = 0;
            Set(p.stack, false); Set(p.bet, false);
            if (p.hand == null) return;
            for (int i = 0; i < 2; i++) p.hand.pair[i].localPosition = p.hand.at[i];
            p.hand.Show(false);
        }
        /// Parası biten, atış sürerken kalkar: yığını kalkar, ortadaki bahsi elin sonunu bekler.
        static void Leave(Place p) { (p.taken, p.waiting, p.pending, p.left) = (false, false, 0, true); Set(p.stack, false); }
        void Collect(Place p, float dt)
        {
            if (p.inHand) return; // Round sürüyor
            p.t += dt; float k = p.t / Seconds;
            if (k >= .4f) Clear(p); else p.bet.localPosition = Slide(p.from, p.won ? p.stackAt : bank, k / .4f);
        }
        void Resolve(Place p)
        {
            p.won = p.pending < 0; p.pending = 0; p.waiting = false; p.paid = false; p.t = 0; p.from = p.betAt; p.betAt = Spot(p);
        }

        /// Rulette bahis her elde örtünün başka yerine konur; ötekilerde yeri bellidir.
        Vector3 Spot(Place p) => layout.width <= 0 || toss != null ? p.betAt
            : new Vector3(Mathf.Clamp(p.stackAt.x + Next(.16f), layout.xMin, layout.xMax), p.betAt.y, Mathf.Lerp(layout.yMin, layout.yMax, (float)dice.NextDouble()));
        float Next(float far) => ((float)dice.NextDouble() * 2 - 1) * far;

        void Move(Place p)
        {
            float k = Mathf.Clamp01(p.t / Seconds);
            if (k >= .4f && !p.paid) { p.paid = true; p.count = Mathf.Clamp(p.count + (p.won ? 2 : -1), Least, Most); Height(p); }
            p.bet.localPosition = k < .4f ? Slide(p.from, p.won ? p.stackAt : bank, k / .4f) : Slide(p.stackAt, p.betAt, (k - .55f) / .35f);
            Set(p.bet, k < .4f || k >= .55f); // arada fişler yığında ya da kasada
            if (p.hand != null) Turn(p.hand, p.t);
        }
        void Turn(Hand h, float t)
        {
            float k = Mathf.Clamp01(t / Seconds);
            // ilk yarıda eski kartlar gider, sonra yenileri gelir
            if (k >= .4f && !h.swapped) { h.pair[h.now].localPosition = h.at[h.now]; h.now = 1 - h.now; h.swapped = true; h.Show(true); }
            else if (k < .4f) h.swapped = false;
            h.Move(k, bank, shoe);
        }

        static void Height(Place p) => p.stack.localPosition = p.stackAt + Vector3.down * ((Most - p.count) * ChipHigh);
        internal static Vector3 Slide(Vector3 a, Vector3 b, float k) { k = Mathf.SmoothStep(0, 1, k); return Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * Hop); }
        internal static void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }

    /// Hi-Lo'nun açılan kartı ve barbutun zarları (#507, yalnız House Edge). İkisinde de sonuç 7'nin altı ya da üstüdür (BALANCE 10.1 ve 10.2):
    /// kart masadaki açık 7'den, zarların toplamı 7'den küçük ya da büyüktür. Kazanan tarafın çevresi yanar.
    public class TableThrow
    {
        /// Bahisler sürülür (Push), kart ya da zar gelir (Land), sonuç okunsun diye biraz beklenir (Seconds). Sonra ödeme, Rest sonra yeni el.
        public const float Push = .5f, Land = 1.4f, Seconds = 1.85f, Rest = 1.35f;
        /// Zarın yarı kenarı; uzaktan seçilsin diye House Edge'de büyür.
        public const float DieHalf = .037f; const float Big = 1.3f;
        /// Açılan kartların sayıları. Papaz 13.
        public static readonly int[] Cards = { 2, 3, 5, 7, 9, 10, 13 };

        public const string Mark = TableBets.Live + "mark", SevenMark = TableBets.Live + "markseven";
        public static string Card(int number) => $"{TableBets.Live}card{number}";

        readonly Transform[] die, cards; readonly Transform mark, seven;
        readonly Vector3[] from = new Vector3[2], to = new Vector3[2], hold = new Vector3[2], axis = new Vector3[2];
        readonly Quaternion[] was = new Quaternion[2], end = new Quaternion[2];
        readonly Vector3 deck, spot; readonly Rect cloth; readonly float high; readonly int seats;
        int now = -1, next = -1; float t = float.MaxValue;

        /// Gelen kart ya da zarların toplamı. Daha el oynanmadıysa 0.
        public int Number { get; private set; }
        /// Bir zarın gösterdiği ya da göstereceği yüz.
        public int Face(int i) => faces[i];
        readonly int[] faces = { 1, 1 };
        bool Dice => die != null;
        public bool Playing => t < Seconds;
        public bool Ready => t >= Seconds + Rest;
        /// Kart açıldı ya da zarlar durdu mu?
        public bool Landed => Number > 0 && t >= Land;
        /// Bahislerin sürülme payı (0-1).
        public float Pushed => Mathf.Clamp01(t / Push);
        /// Herkes kaybettiyse 7 gelme payı: iki zarda sık, kartta seyrek.
        public float Sevens => Dice ? .28f : .1f;

        /// Masada kart ya da zar yoksa null.
        public static TableThrow Of(Transform visual, Vector3 deck, Rect cloth, int seats) => visual.Find(Mark) ? new TableThrow(visual, deck, cloth, seats) : null;

        TableThrow(Transform visual, Vector3 deck, Rect cloth, int seats)
        {
            (this.deck, this.cloth, this.seats, mark, seven) = (deck, cloth, seats, visual.Find(Mark), visual.Find(SevenMark)); high = mark.localPosition.y;
            if (visual.Find("die0") is { } a && visual.Find("die1") is { } b)
            {
                die = new[] { a, b };
                for (int i = 0; i < 2; i++) { die[i].localScale = Vector3.one * Big; to[i] = Flat(die[i].localPosition, high + DieHalf * Big); end[i] = Quaternion.Euler(0, 20 + i * 50, 0); Settle(i); }
            }
            else
            {
                cards = System.Array.ConvertAll(Cards, n => visual.Find(Card(n))); spot = cards[0].localPosition;
                if (visual.Find("flip") is { } open) open.localPosition = new Vector3(-spot.x, spot.y, spot.z); // masanın 7'si hep açık durur
            }
            Clear();
        }
        static Vector3 Flat(Vector3 p, float y) => new(p.x, y, p.z);

        // ---------- örtünün yerleri (Tools/make_textures.py: 512 x 256, y aşağı) ----------
        static Rect On(Rect c, float x0, float y0, float x1, float y1) => Rect.MinMaxRect(c.xMin + x0 / 512 * c.width, c.yMax - y1 / 256 * c.height, c.xMin + x1 / 512 * c.width, c.yMax - y0 / 256 * c.height);
        /// Sayının örtüdeki yeri: barbutta kendi karesi, Hi-Lo'da LOW ya da HIGH.
        public static Rect Field(Rect cloth, bool dice, int number)
        {
            if (!dice) return number == 7 ? On(cloth, 204, 66, 308, 216) : number < 7 ? On(cloth, 14, 14, 186, 242) : On(cloth, 326, 14, 498, 242);
            if (number == 7) return On(cloth, 361, 10, 502, 246);
            float x = 8 + (number < 7 ? number - 2 : number - 8) * 70, y = number < 7 ? 8 : 160; return On(cloth, x, y, x + 70, y + 88);
        }
        /// 7'nin altı (-1) ya da üstü (1) için bahis konan yer.
        public static Rect Side(Rect cloth, bool dice, int side)
        {
            if (!dice) return Field(cloth, false, 7 + side);
            Rect a = Field(cloth, true, side < 0 ? 2 : 8), b = Field(cloth, true, side < 0 ? 6 : 12); return Rect.MinMaxRect(a.xMin, a.yMin, b.xMax, b.yMax);
        }
        /// Oyuncunun o taraftaki yeri: iki bahis üst üste gelmez, sayılar ve oklar açıkta kalır. Barbutta ortaya yakın durur: masanın yüksek kenarı örtmesin.
        public Vector3 Spot(int side, int seat)
        {
            var r = Side(cloth, Dice, side);
            return Dice ? new Vector3(Mathf.Lerp(r.xMin, r.xMax, (seat + .5f) / seats), high, side < 0 ? r.yMin + r.height * .15f : r.yMax - r.height * .15f)
                : new Vector3(Mathf.Lerp(r.xMin, r.xMax, seat % 2 == 0 ? .13f : .87f), high, Mathf.Lerp(r.yMin, r.yMax, .14f + seat / 2 * .33f));
        }

        // ---------- atış ----------
        /// side: 7'nin altı -1, üstü 1, kendisi 0. shooter: zarı atanın fişleri.
        public void Throw(int side, Vector3 shooter, System.Random dice)
        {
            Dark(); t = 0;
            if (!Dice)
            {
                do next = dice.Next(Cards.Length); while (SideOf(Cards[next]) != side || next == now && side != 0);
                Number = Cards[next]; return;
            }
            do { faces[0] = dice.Next(1, 7); faces[1] = dice.Next(1, 7); } while (SideOf(faces[0] + faces[1]) != side);
            Number = faces[0] + faces[1];
            var band = On(cloth, 8, 96, 358, 160); float Next(float far) => ((float)dice.NextDouble() * 2 - 1) * far;
            var at = new Vector3(Mathf.Lerp(band.xMin, band.xMax, .32f + (float)dice.NextDouble() * .36f), high + DieHalf * Big, band.center.y);
            var hand = Vector3.Lerp(Flat(shooter, high + .32f), Flat(at, high + .32f), .16f);
            for (int i = 0; i < 2; i++)
            {
                (from[i], was[i]) = (die[i].localPosition, die[i].localRotation);
                hold[i] = hand + new Vector3(i * .1f - .05f, i * .03f, 0);
                to[i] = at + new Vector3((i * 2 - 1) * (.08f + Next(.015f)), 0, Next(band.height * .12f));
                end[i] = Quaternion.Euler(0, Next(40), 0) * Up(faces[i]);
                axis[i] = new Vector3(Next(1), Next(.4f), i * 2 - 1).normalized;
            }
        }
        static int SideOf(int number) => System.Math.Sign(number - 7);

        /// Zarın bu yüzü üste gelsin (Shapes.Die: üstte 1, altta 6, sağda 2, solda 5, arkada 3, önde 4).
        public static Quaternion Up(int face) => face switch { 2 => Quaternion.Euler(0, 0, 90), 3 => Quaternion.Euler(-90, 0, 0), 4 => Quaternion.Euler(90, 0, 0), 5 => Quaternion.Euler(0, 0, -90), 6 => Quaternion.Euler(180, 0, 0), _ => Quaternion.identity };

        public void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            t += dt; float k = Mathf.Clamp01((t - Push) / (Land - Push));
            if (Dice) for (int i = 0; i < 2; i++) Roll(i, k); else Deal(k);
            if (t < Land) return;
            bool on7 = Number == 7; TableBets.Set(mark, !on7); if (seven) TableBets.Set(seven, on7);
            if (!on7) { var f = Side(cloth, Dice, SideOf(Number)).center; mark.localPosition = new Vector3(f.x, high, f.y); }
        }
        /// Zarlar atanın eline gider, oradan ortaya yuvarlanır.
        void Roll(int i, float k)
        {
            if (k >= 1) { Settle(i); return; }
            if (k <= 0) { float h = Pushed; die[i].localPosition = TableBets.Slide(from[i], hold[i], h); die[i].localRotation = Quaternion.Slerp(was[i], Quaternion.AngleAxis(900, axis[i]) * end[i], h); return; }
            float left = 1 - k; var p = Vector3.Lerp(hold[i], to[i], 1 - left * left);
            p.y = to[i].y + (hold[i].y - to[i].y) * Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2.5f)) * left;
            die[i].localPosition = p; die[i].localRotation = Quaternion.AngleAxis(left * left * 900, axis[i]) * end[i];
        }
        void Settle(int i) { die[i].localPosition = to[i]; die[i].localRotation = end[i]; }
        /// Eski kart desteye döner, yenisi kapalı gelir ve yerinde açılır.
        void Deal(float k)
        {
            if (k <= 0) { if (now >= 0) Turn(now, 1 - Pushed); return; }
            if (now != next) { if (now >= 0) TableBets.Set(cards[now], false); now = next; TableBets.Set(cards[now], true); }
            Turn(now, k);
        }
        void Turn(int i, float k)
        {
            cards[i].localPosition = TableBets.Slide(deck, spot, k / .7f); // Slide payı kendisi sınırlar
            cards[i].localPosition += Vector3.up * (Mathf.Sin(Mathf.Clamp01((k - .5f) / .5f) * Mathf.PI) * .07f);
            cards[i].localRotation = Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, (k - .5f) / .5f)));
        }
        void Dark() { TableBets.Set(mark, false); if (seven) TableBets.Set(seven, false); }
        /// Masa boşaldı: ışık söner, açılan kart kalkar, zarlar düşeceği yerde durur.
        public void Clear()
        {
            Dark();
            if (Dice) { if (Playing) for (int i = 0; i < 2; i++) Settle(i); }
            else foreach (var c in cards) TableBets.Set(c, false);
            now = next = -1; t = float.MaxValue;
        }
    }
}
