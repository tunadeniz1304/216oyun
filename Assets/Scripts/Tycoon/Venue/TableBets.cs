using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Blackjack ve rulette oyuncuların önündeki fiş ve kartlar (#441, yalnız House Edge). Sandalye boşken hiçbiri görünmez.
    /// El bitince bahis kazanana ya da kasaya kayar, yığını büyür ya da küçülür, kartlar yenilenir, yeni bahis konur.
    /// Eller hesapta saniyede bir oynanır, burada birkaçı tek harekette toplanır. Zamanı dışarıdan alır: hızla hızlanır, duraklatınca durur.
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
            public bool taken, waiting, won, paid; public int count, pending; public float t = Seconds;
        }

        readonly List<Place> places = new();
        readonly Hand dealer; float dealerT = Seconds;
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
            foreach (var p in places) Clear(p);
            dealer?.Show(false);
        }

        // ---------- sorular (testler ve galeri) ----------
        public int Count => places.Count;
        public int Chips(int seat) => places[seat].count;
        public bool Shown(int seat) => places[seat].stack.gameObject.activeSelf;
        public bool Moving(int seat) => places[seat].taken && places[seat].t < Seconds;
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
                if (sits != p.taken) { if (sits) Sit(p); else Clear(p); }
                any |= sits;
                if (!sits || dt <= 0) continue;
                p.t += dt;
                if (p.waiting && ready && p.t >= Rest) { Resolve(p); dealt = true; }
                if (p.t < Seconds + dt) Move(p);
            }
            if (dealer == null) return;
            dealer.Show(any);
            if (dt <= 0) return;
            dealerT += dt;
            if (dealt && dealerT >= Rest) dealerT = 0;
            if (dealerT < Seconds + dt) Turn(dealer, dealerT);
        }

        void Sit(Place p)
        {
            Clear(p);
            p.taken = true; p.count = dice.Next(4, 8); p.t = Rest; p.betAt = Spot(p);
            p.bet.localPosition = p.betAt; Height(p);
            Set(p.stack, true); Set(p.bet, true); p.hand?.Show(true);
        }
        static void Clear(Place p)
        {
            p.taken = p.waiting = false; p.pending = 0;
            Set(p.stack, false); Set(p.bet, false);
            if (p.hand == null) return;
            for (int i = 0; i < 2; i++) p.hand.pair[i].localPosition = p.hand.at[i];
            p.hand.Show(false);
        }
        void Resolve(Place p)
        {
            p.won = p.pending < 0; p.pending = 0; p.waiting = false; p.paid = false; p.t = 0; p.from = p.betAt; p.betAt = Spot(p);
        }

        /// Rulette bahis her elde örtünün başka yerine konur; blackjack'te yeri bellidir.
        Vector3 Spot(Place p) => layout.width <= 0 ? p.betAt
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
        static Vector3 Slide(Vector3 a, Vector3 b, float k) { k = Mathf.SmoothStep(0, 1, k); return Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * Hop); }
        static void Set(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }
    }
}
