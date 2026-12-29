using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Craps (#971): iki krupiyeli büyük zar masası. Herkes aynı atışa oynar, masa birlikte kazanır ya da kaybeder.
    /// Denge turu (#1162): kasa payı %8,3, bahis cebin %22'si. Eski %1,41 pay ve %74 bahis iki krupiyenin maaşını karşılamıyordu.
    public class CrapsPack : GamePack
    {
        public const float Edge = 1f / 12f;
        public override string Key => "craps";
        public override string EnglishName => "Craps";
        public override int Venue => 3;
        public override string Model => "barbut";
        public override string HandSound => "crapsdice";
        public override string WinSound => "dice";
        public override int Dealers => 2;
        public override bool SharedRoll => true;
        public override ItemStat MakeStats() => new() { price = 3000, breaks = false };
        public override ItemDef MakeCard()
        {
            var card = base.MakeCard();
            card.len = card.wid = null;
            card.seatsAdjustable = false;
            card.build = Shapes.Craps;
            return card;
        }

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Denge turu (#1162): yüksek bahis çabuk batırıp kasaya bir şey bırakmıyordu; düşük bahis, yüksek pay.
            stake = .22f, pace = 4f,
            rules = new HouseEdge.Rule[] { new() { name = "Pass line", edge = Edge } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
        };

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new CrapsRound(visual, built);
    }

    public class CrapsRound : PackRound
    {
        const float Release = .35f, Wall = .98f, Land = 1.45f, End = 2.5f;
        protected override (float, float, float) Times => (Land, End, TableBets.Seconds);
        public static string Die(int i) => TableBets.Live + "die" + i;
        readonly Built built;
        readonly PlacedItem table;
        readonly Transform[] dice = new Transform[2];
        readonly Quaternion[] up = new Quaternion[2];
        int shooter = -1;
        Vector3 start;
        bool won;

        public CrapsRound(Transform visual, Built built)
        {
            this.built = built;
            table = visual.GetComponentInParent<PlacedItem>();
            for (int i = 0; i < 2; i++) dice[i] = visual.Find(Die(i));
        }

        public override void Begin(IReadOnlyList<int?> results, Random random)
        {
            for (int n = 0; n < results.Count; n++)
            {
                shooter = (shooter + 1) % results.Count;
                if (results[shooter] is not int result) continue;
                base.Begin(results, random);
                won = result > 0;
                var seat = built.seats[shooter].pos;
                start = new Vector3(Mathf.Clamp(seat.x, -1.1f, 1.1f), built.bank.y + TableThrow.DieHalf, seat.z * .42f);
                int a, b;
                do
                {
                    a = random.Next(1, 7);
                    b = random.Next(1, 7);
                } while (won ? (a + b) is not (7 or 11) : (a + b) is not (2 or 3 or 12));
                up[0] = TableThrow.Up(a);
                up[1] = TableThrow.Up(b);
                Step(0);
                return;
            }
        }

        public override Vector3? ThrowerHand(int seat) =>
            seat == shooter && t < Release + .1f && !Effects.Fewer ? dice[0].localPosition : null;

        public override void Step(float dt)
        {
            if (!Playing) { base.Step(dt); return; }
            before = t;
            base.Step(dt);
            bool fewer = Effects.Fewer;
            if (Just(Wall) && !fewer) Say("crapsdice");
            if (Just(Land) && won && table) HallCheer.CelebrateTable(table);
            float side = start.x > 0 ? -1 : 1;
            for (int i = 0; i < 2; i++)
            {
                var die = dice[i];
                TableBets.Set(die, Playing && (!fewer || Landed));
                if (!die.gameObject.activeSelf) continue;
                float z = i == 0 ? -.075f : .075f;
                var wall = new Vector3(side * 1.28f, start.y, z);
                var end = new Vector3(side * (.62f + .2f * i), start.y, z);
                if (Landed)
                {
                    die.localPosition = end;
                    die.localRotation = up[i];
                    continue;
                }
                // Önce karşı duvara, sekince ortaya.
                bool back = t >= Wall;
                float k = back ? (t - Wall) / (Land - Wall) : Mathf.Clamp01((t - Release) / (Wall - Release));
                var from = start + new Vector3(0, .16f, z);
                var p = back ? Vector3.Lerp(wall, end, k) : Vector3.Lerp(from, wall, k);
                p.y += (back ? .09f : .17f) * 4 * k * (1 - k) + .022f * (back ? 1 - k : k);
                die.localPosition = p;
                die.localRotation = Quaternion.AngleAxis((Land - Mathf.Max(t, Release)) * (840 + i * 130),
                    new Vector3(.4f, .2f, side)) * up[i];
            }
        }

        public override void Clear()
        {
            if (t == float.MaxValue) return;
            base.Clear();
            for (int i = 0; i < 2; i++)
            {
                dice[i].localPosition = new Vector3(i * .16f - .08f, start.y, 0);
                dice[i].localRotation = up[i];
                TableBets.Set(dice[i], true);
            }
        }
    }
}
