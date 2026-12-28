using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// High card (#964): herkese ve krupiyeye tek kart, büyük olan alır. Kural, sayılar ve masadaki el bu dosyada.
    public class HighCard : GamePack
    {
        /// Altı desteyle oynanan "eşitlikte bir kart daha" kuralının kasa payı (Casino War).
        public const float HouseShare = .0288f;
        public const int Players = 3;

        public override string Key => "highcard";
        public override string EnglishName => "High card";
        public override int Venue => 1;
        public override string Does => "One card each. The higher card takes the bet.";
        // Krupiyenin kart dağıtan eli ve sesler blackjack'inkidir.
        public override string Model => "blackjack";
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 2, stake = .22f,
            rules = new HouseEdge.Rule[] { new() { name = "Ties: one more card", edge = HouseShare } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
        };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard("hilo");
            (card.len, card.wid, card.seatsAdjustable, card.build) = (null, null, false, Shapes.HighCard);
            return card;
        }
        public override ItemStat MakeStats() => new() { price = 500, appeal = 2, breaks = true };
        public override PackRound MakeRound(Transform visual, Built built, int seats) => new HighCardRound(visual, built, seats);
    }

    /// Masadaki el: eski kartlar toplanır, herkese bir açık kart gelir, krupiyenin kapalı kartı en son döner.
    /// Kartlar hesabın sonucuna uyar: kazananınki krupiyeninkinden büyük, kaybedeninki küçüktür. "Fewer effects" açıkken kart uçmaz.
    public class HighCardRound : PackRound
    {
        const float Sweep = .25f, Dealt = .95f, Land = 1.25f, Seconds = 1.7f, Rest = 1.2f, Fly = .2f;
        protected override (float land, float seconds, float rest) Times => (Land, Seconds, Rest);
        public override bool TieReturns => true;

        /// Baskıdaki dört kart küçükten büyüğe: yedi, onlu, papaz, as (yüz sırası TableCards.Faces).
        static readonly int[] order = { 2, 3, 1, 0 };
        public static string Card(int seat) => TableBets.Cards(seat, 0);
        public const string DealerCard = TableBets.Dealer + "0";

        class Spot { public Transform card; public Vector3 at; public Quaternion lies; public int rank, next = -1; public bool shown; }
        readonly Spot[] seats; readonly Spot dealer; readonly Mesh[] faces = new Mesh[TableCards.Faces];
        readonly List<Spot> deal = new(); readonly Vector3 bank, shoe;
        bool swept = true;

        public HighCardRound(Transform visual, Built built, int count)
        {
            (bank, shoe) = (built.bank, built.shoe);
            for (int i = 0; i < faces.Length; i++)
                if (visual.Find(TableCards.Face(i)) is { } f) { faces[i] = f.TryGetComponent(out MeshFilter m) ? m.sharedMesh : null; TableBets.Set(f, false); }
            Spot Of(string name, float yaw) { var c = visual.Find(name); return new Spot { card = c, at = c.localPosition, lies = Quaternion.Euler(0, yaw, 0) }; }
            seats = new Spot[count];
            for (int i = 0; i < count; i++) seats[i] = Of(Card(i), built.seats[i].yaw);
            dealer = Of(DealerCard, 0);
            Clear();
        }

        /// Kartın sırası, 0 en küçük. Kartı yoksa -1 (testler).
        public int Rank(int seat) => seats[seat].shown ? seats[seat].rank : -1;
        public int DealerRank => dealer.shown ? dealer.rank : -1;

        public override void Begin(IReadOnlyList<int?> results, System.Random dice)
        {
            t = 0; swept = false; deal.Clear();
            bool wins = false, losses = false;
            foreach (var r in results) { wins |= r > 0; losses |= r < 0; }
            dealer.next = dice.Next(losses ? 1 : 0, wins ? order.Length - 1 : order.Length);
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].next = i < results.Count && results[i] is { } r ? r > 0 ? dice.Next(dealer.next + 1, order.Length) : r < 0 ? dice.Next(0, dealer.next) : dealer.next : -1;
                if (seats[i].next >= 0) deal.Add(seats[i]);
            }
            deal.Add(dealer);
        }

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt;
            if (before == 0 && dealer.shown) Say("gather");
            if (!swept)
            {
                if (t < Sweep)
                {
                    if (!Effects.Fewer) { foreach (var s in seats) Back(s); Back(dealer); }
                    return;
                }
                New();
            }
            float one = (Dealt - Sweep) / deal.Count;
            for (int i = 0; i < deal.Count; i++)
            {
                float from = Sweep + i * one;
                if (Just(from)) Say("deal");
                Bring(deal[i], (t - from) / Mathf.Min(Fly, one));
            }
            if (Just(Mathf.Lerp(Dealt, Land, .4f))) Say("flip");
        }

        void Back(Spot s) { if (s.shown) s.card.localPosition = TableBets.Slide(s.at, bank, t / Sweep); }

        void New()
        {
            swept = true;
            foreach (var s in seats) Hide(s);
            Hide(dealer);
            foreach (var s in deal)
            {
                (s.shown, s.rank) = (s.next >= 0, s.next);
                if (s.shown && faces[order[s.rank]] && s.card.TryGetComponent(out MeshFilter m)) m.sharedMesh = faces[order[s.rank]];
            }
        }

        void Bring(Spot s, float k)
        {
            if (k <= 0 || !s.shown) return;
            TableBets.Set(s.card, true);
            bool still = Effects.Fewer;
            float open = s == dealer ? (t - Dealt) / (Land - Dealt) : still ? 1 : (k - .4f) / .5f;
            if (still && s == dealer) open = t >= Land ? 1 : 0;
            open = Mathf.Clamp01(open);
            var up = s == dealer && !still ? Vector3.up * (Mathf.Sin(open * Mathf.PI) * .07f) : Vector3.zero;
            s.card.localPosition = (still ? s.at : TableBets.Slide(shoe, s.at, k)) + up;
            s.card.localRotation = s.lies * Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, open)));
        }

        /// Krupiyenin eli dağıttığı kartın, sonra kendi kartının üstündedir.
        public override Vector3? Hand
        {
            get
            {
                if (t >= Land + .1f) return null;
                if (!swept) return dealer.shown && !Effects.Fewer ? dealer.card.localPosition : bank;
                if (t >= Dealt) return dealer.at;
                float one = (Dealt - Sweep) / deal.Count;
                var s = deal[Mathf.Clamp((int)((t - Sweep) / one), 0, deal.Count - 1)];
                return s.shown && s.card.gameObject.activeSelf ? s.card.localPosition : shoe;
            }
        }

        static void Hide(Spot s) { s.shown = false; TableBets.Set(s.card, false); }
        public override void Hide(int seat) { seats[seat].next = -1; Hide(seats[seat]); }
        public override void Clear()
        {
            t = float.MaxValue; swept = true; deal.Clear();
            foreach (var s in seats) { s.next = -1; Hide(s); }
            Hide(dealer);
        }
    }
}
