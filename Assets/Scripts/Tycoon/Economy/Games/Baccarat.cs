using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Bakara (#970): kumarhanenin ağır masası. Az pay bırakır, büyük bahis oynanır. VIP odasında balinaların masasıdır.
    public class BaccaratPack : GamePack
    {
        public override string Key => "baccarat";
        public override string EnglishName => "Baccarat";
        public override int Venue => 3;
        public override string Model => "poker";
        public override float? BigPay => 1;
        public override ItemStat MakeStats() => new() { price = 3000, breaks = false };
        public override ItemDef MakeCard()
        {
            var card = base.MakeCard();
            card.len = card.wid = null;
            card.build = Shapes.Baccarat;
            return card;
        }

        const float Banker = .0106f, Player = .0124f;
        public const float Edge = (Banker + Player) / 2;
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Koltuk başına saniyede cebin %0,23'ü, standart pokerde %0,30'u.
            stake = .72f, pace = 3.6f,
            rules = new HouseEdge.Rule[]
            {
                new() { name = "5% commission", edge = Edge },
                new() { name = "Tie returns bet", edge = Edge }
            },
            play = Deal
        };

        static int Deal(int bet, float edge, float setting, Random dice)
        {
            bool banker = dice.Next(2) == 0;
            double roll = dice.NextDouble();
            const double tie = .095;
            if (roll < tie) return 0;
            // Krupiyenin becerisi ve şans düzeltmesi iki tarafa eşit eklenir.
            double target = edge + (banker ? Banker : Player) - Edge;
            int win = banker ? (int)System.Math.Round(bet * .95, System.MidpointRounding.AwayFromZero) : bet;
            // Tam dolara yuvarlanan ödemenin olasılığını da düzelt.
            return roll - tie < (1 - tie - target) * bet / (bet + (double)win) ? -win : bet;
        }

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new BaccaratRound(visual, built);
    }

    /// Oyuncuya ve bankaya ikişer kart açılır, kazanan tarafın kartları öne gelir. Beraberlikte bahisler geri döner.
    public class BaccaratRound : PackRound
    {
        const float Start = .25f, Gap = .4f, Fly = .26f, Land = Start + 4 * Gap, Sweep = 2.35f, End = 2.6f;
        protected override (float, float, float) Times => (Land, End, TableBets.Seconds);
        public override bool TieReturns => true;
        readonly Transform[] cards = new Transform[4];
        readonly Vector3[] spots = new Vector3[4];
        readonly Mesh[] faces = new Mesh[TableCards.Faces];
        readonly int[] face = new int[4];
        readonly Vector3 shoe;
        static readonly int[] points = { 1, 0, 7, 0 };
        int winner;
        int Total(int side) => (points[face[side]] + points[face[side + 2]]) % 10;

        public BaccaratRound(Transform visual, Built built)
        {
            shoe = built.shoe;
            for (int i = 0; i < faces.Length; i++)
            {
                var f = visual.Find(TableCards.Face(i));
                faces[i] = f.GetComponent<MeshFilter>().sharedMesh;
                TableBets.Set(f, false);
            }
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = visual.Find(TablePoker.Board(i));
                spots[i] = cards[i].localPosition;
                TableBets.Set(cards[i], false);
            }
        }

        public override void Begin(IReadOnlyList<int?> results, Random dice)
        {
            base.Begin(results, dice);
            // Gizli bahisleri görselde sırayla Player ve Banker say.
            winner = -1;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i] > 0) { winner = i % 2; break; }
                if (winner < 0 && results[i] < 0) winner = 1 - i % 2;
            }
            do
            {
                for (int i = 0; i < cards.Length; i++) face[i] = dice.Next(faces.Length);
            } while (winner < 0 ? Total(0) != Total(1) : Total(winner) <= Total(1 - winner));
            for (int i = 0; i < cards.Length; i++)
            {
                TableBets.Set(cards[i], false);
                cards[i].GetComponent<MeshFilter>().sharedMesh = faces[face[i]];
            }
        }

        public override Vector3? Hand
        {
            get
            {
                if (!Playing || Effects.Fewer) return null;
                if (t >= Sweep) return Vector3.Lerp((spots[0] + spots[3]) / 2, shoe, (t - Sweep) / (End - Sweep));
                if (t < Start || t >= Land) return null;
                int i = Mathf.Min(3, (int)((t - Start) / Gap));
                return Vector3.Lerp(cards[i].localPosition, shoe, (t - Start - i * Gap - Fly) / (Gap - Fly));
            }
        }

        public override void Step(float dt)
        {
            if (!Playing) { base.Step(dt); return; }
            before = t;
            base.Step(dt);
            bool fewer = Effects.Fewer;
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                float start = Start + i * Gap, age = t - start;
                bool visible = Playing && age >= (fewer ? Fly : 0);
                TableBets.Set(card, visible);
                if (!visible) continue;
                if (Just(start + Fly)) Say("flip");
                if (fewer) { card.localPosition = spots[i]; card.localRotation = Quaternion.identity; continue; }
                var at = spots[i];
                if (winner == i % 2) at.z -= .075f * Mathf.SmoothStep(0, 1, (t - Land) / .18f);
                float turn = Mathf.Clamp01((age - Fly) / (Gap - Fly));
                card.localRotation = Quaternion.Euler(0, 0, 180 * (1 - turn));
                card.localPosition = t >= Sweep ? TableBets.Slide(at, shoe, (t - Sweep) / (End - Sweep))
                    : TableBets.Slide(shoe, at, age / Fly) + Vector3.up * (.04f * Mathf.Sin(turn * Mathf.PI));
            }
        }

        public override void Clear()
        {
            if (t == float.MaxValue) return;
            base.Clear();
            foreach (var card in cards) TableBets.Set(card, false);
        }
    }
}
