using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    public class AutoRoulettePack : GamePack
    {
        public override string Key => "autoroulette";
        public override string EnglishName => "Electronic roulette";
        public override int Venue => 3;
        public override bool NeedsDealer => false;
        public override bool HasScreen => false;
        public override string Model => "roulette";
        public override string WinSound => "beep";
        public override ItemStat MakeStats() => new() { price = 3200, breaks = true };

        public override ItemDef MakeCard()
        {
            var card = base.MakeCard();
            card.cat = Catalog.GameCard("videopoker").cat;
            card.len = card.wid = null;
            card.seatsAdjustable = false;
            card.build = Shapes.AutoRoulette;
            return card;
        }

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Maaş yok. Sekiz yer doluyken de krupiyeli ruletin altında kalsın.
            stake = .09f, pace = 4.5f, leash = 60,
            rules = new HouseEdge.Rule[] { new() { name = "Single zero", edge = 1f / 37 } },
            wins = new HouseEdge.Win[]
            {
                new() { share = .7f, pays = 1 }, new() { share = .2f, pays = 2 },
                new() { share = .08f, pays = 8 }, new() { share = .02f, pays = 35 }
            }
        };

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new AutoRouletteRound(visual, seats);
    }

    public class AutoRouletteRound : PackRound
    {
        const float Land = RouletteBall.Seconds, End = Land + .5f;
        protected override (float, float, float) Times => (Land, End, TableBets.Seconds);
        public static string Glow(int i) => TableBets.Live + "glow" + i;
        readonly Transform wheel, ball;
        readonly Transform[] stacks;
        readonly MeshFilter[] screens;
        readonly Mesh red, black;
        readonly bool[] active;
        float angle, start, target, speed = 12;

        public AutoRouletteRound(Transform visual, int seats)
        {
            wheel = visual.Find("wheel");
            ball = visual.Find("ball");
            screens = new MeshFilter[seats];
            stacks = new Transform[seats];
            active = new bool[seats];
            for (int i = 0; i < seats; i++)
            {
                var screen = visual.Find(Glow(i));
                screen.localRotation = Quaternion.Euler(0, i * 45, 0);
                screens[i] = screen.GetComponent<MeshFilter>();
                stacks[i] = visual.Find(TableBets.Stack(i));
                TableBets.Set(screen, false);
            }
            red = screens[0].sharedMesh;
            black = screens[1].sharedMesh;
            TableBets.Set(ball, false);
        }

        public override void Begin(IReadOnlyList<int?> results, Random dice)
        {
            base.Begin(results, dice);
            bool won = false;
            for (int i = 0; i < active.Length; i++)
            {
                active[i] = i < results.Count && results[i].HasValue;
                if (active[i] && results[i] > 0) won = true;
            }
            // Yeşilde herkes kaybeder. Kazananların ekranı ceple aynı renktir.
            int pocket = dice.Next(won ? 1 : 0, RouletteBall.Pockets);
            bool redWins = RouletteBall.ColourOf(pocket) == RouletteBall.Colour.Red;
            for (int i = 0; i < active.Length; i++)
                if (active[i]) screens[i].sharedMesh = (results[i] > 0) == redWins ? red : black;
            target = (pocket + .5f) * 360 / RouletteBall.Pockets;
            start = dice.Next(360);
            Step(0);
        }

        public override void Step(float dt)
        {
            base.Step(dt);
            bool fewer = Effects.Fewer;
            if (!fewer)
            {
                speed = Mathf.MoveTowards(speed, Playing && !Landed ? 90 : 12, 100 * dt);
                angle = Mathf.Repeat(angle + speed * dt, 360);
                wheel.localRotation = Quaternion.Euler(0, angle, 0);
            }
            if (t == float.MaxValue) return;
            TableBets.Set(ball, !fewer || Landed);
            if (ball.gameObject.activeSelf)
            {
                var (a, radius, height) = RouletteBall.At(Mathf.Clamp01(t / Land), start, target);
                float rad = (angle + a) * Mathf.Deg2Rad;
                ball.localPosition = wheel.localPosition + new Vector3(Mathf.Sin(rad) * radius, height, Mathf.Cos(rad) * radius);
            }
            bool lit = Playing && (fewer || Settings.FewerFlashes || t < .6f || Landed);
            for (int i = 0; i < screens.Length; i++)
                TableBets.Set(screens[i].transform, lit && active[i] && stacks[i].gameObject.activeSelf);
        }

        public override void Clear()
        {
            if (t == float.MaxValue) return;
            base.Clear();
            TableBets.Set(ball, false);
            foreach (var screen in screens) TableBets.Set(screen.transform, false);
        }
    }
}
