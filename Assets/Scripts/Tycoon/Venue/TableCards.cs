using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masadaki bir elin süresi: başlar, sonuç görünür (Land), okunsun diye biraz durur (Seconds), ödeme ve yeni bahisten sonra (Rest) yenisi gelebilir.
    public abstract class TableRound
    {
        protected float t = float.MaxValue;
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
    }

    /// Blackjack'in eli (#557, yalnız House Edge). Eski kartlar toplanır, oyunculara ve krupiyeye ikişer kart dağıtılır, krupiyenin kapalı kartı açılır.
    /// Kartlar hesabın sonucuna uyar: kazananın toplamı krupiyeninkinden büyük, kaybedeninki küçüktür. Kimse 21'i geçmez.
    public class TableCards : TableRound
    {
        /// Toplama, dağıtma ve krupiyenin kapalı kartının açılması, elin başından (saniye).
        public const float Sweep = .3f, Dealt = 1.3f, Land = 1.6f, Seconds = 2.05f, Rest = 1.15f;
        const float Fly = .26f;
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
        public void Deal(IReadOnlyList<int?> result, System.Random dice)
        {
            t = 0; order.Clear();
            Pick(dealer, s => s is 17 or 18 or 20, dice);
            int sum = Total(dealer.next.a, dealer.next.b);
            for (int i = 0; i < seats.Length; i++)
            {
                var p = seats[i]; p.plays = result[i] != null; if (!p.plays) continue;
                int want = result[i].Value; Pick(p, s => System.Math.Sign(s - sum) == want, dice);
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
            t += dt;
            if (!swept) { if (t < Sweep) { Gather(t / Sweep); return; } Swept(); }
            float one = (Dealt - Sweep) / Mathf.Max(1, order.Count);
            float fly = Mathf.Min(Fly, one);
            for (int i = 0; i < order.Count; i++) Bring(order[i].pair, order[i].card, (t - Sweep - i * one) / fly);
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
            float open = hole ? (t - Dealt) / (Land - Dealt) : (k - .45f) / .55f;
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
                var c = order[now].pair.card[order[now].card];
                return c.gameObject.activeSelf ? c.localPosition : shoe;
            }
        }

        /// Kalkanın kartları kalkar.
        public void Hide(int seat) { seats[seat].old = seats[seat].plays = false; foreach (var c in seats[seat].card) TableBets.Set(c, false); }
        /// Masa boşaldı.
        public override void Clear()
        {
            t = float.MaxValue; order.Clear(); swept = true; dealer.old = dealer.plays = false; foreach (var c in dealer.card) TableBets.Set(c, false);
            for (int i = 0; i < seats.Length; i++) Hide(i);
        }
    }
}
