using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Under and over 7: bardakta iki zar. 7'nin altı ya da üstü 1'e 1 öder, tam 7'de bahsin yarısı geri döner (#1126).
    /// Kasanın payı 6/36'nın yarısı, %8,3'tür. Kural ve masa canlandırması bu dosyada; model OverUnderShapes.cs içinde.
    public class OverUnder : GamePack
    {
        public const string Id = "overunder";
        public const float HouseShare = 1 / 12f;
        const double SevenOdds = 1 / 6.0;

        public override string Key => Id;
        public override string EnglishName => "Under and over 7";
        public override int Venue => 1;
        public override string Does => "Bet under or over 7. On a 7, half the bet comes back.";
        public override string DealerKind => Id; // elinde deste değil zar bardağı vardır
        public override string HandSound => "dice";
        public override string WinSound => "dice";

        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard("hilo");
            card.len = new Dim(PackWords.Length, 1.2f, 2.2f, .1f, 1.5f);
            card.wid = new Dim(PackWords.Width, .8f, 1.4f, .1f, 1.0f);
            card.a = new Swatch(PackWords.Cloth, Palette.Felts, 2);
            card.b = new Swatch(PackWords.Wood, Palette.Woods, 0);
            card.build = Shapes.OverUnder;
            return card;
        }

        public override ItemStat MakeStats() => new() { price = 500, breaks = true };

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 2.4f, stake = .14f, start = 0,
            rules = new HouseEdge.Rule[] { new() { name = "Fixed odds", edge = HouseShare } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } },
            play = (bet, edge, _, dice) => Settle(DrawResult(dice), bet, edge, dice)
        };

        /// Masadakiler aynı atışı izler, herkes kendi tarafına oynar: 7 gelince hepsi yarısını geri alır.
        public override bool SharedRace => true;
        /// Zarların toplamı.
        public override int DrawResult(Random dice) => dice.Next(1, 7) + dice.Next(1, 7);
        /// Tek dolarlık bahiste küsur müşterinindir. Şans düzeltmesi (edge) yalnız 7 gelmeyen eldeki kazanma ihtimalini oynatır.
        public override int Settle(int result, int bet, float edge, Random dice)
        {
            int half = bet / 2;
            if (result == 7) return half;
            double won = (1 - SevenOdds + SevenOdds * half / bet - edge) / 2;
            return dice.NextDouble() < won / (1 - SevenOdds) ? -bet : bet;
        }

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new OverUnderRound(visual, built, seats);
    }

    /// Masadaki kısa zar canlandırması: bardak kısa bir süre sallanır, zarlar çuha üstüne düşer ve kazanan taraf yanar.
    /// Fewer effects açıkken sallanma, uçuş ve yanıp sönme yoktur; zarlar hemen yerinde durur ve süre kısalır.
    public class OverUnderRound : PackRound
    {
        public const float Roll = .36f, LandTime = .8f, SecondsTime = 1.22f, RestTime = 1.0f;
        public const float CalmLand = .30f, CalmSeconds = .60f, CalmRest = .9f;

        static readonly (int a, int b)[] Low = Combos(s => s < 7), High = Combos(s => s > 7), Seven = Combos(s => s == 7);

        readonly Transform cup, die0, die1, glowUnder, glowOver, glow7;
        readonly Vector3 cupHome, dieHome0, dieHome1, cupMouth;
        readonly Quaternion cupRest, dieRest0, dieRest1;
        readonly int[] faces = new int[2];
        bool calm;
        int next;
        Quaternion land0, land1; Vector3 axis0, axis1; float spin0, spin1;

        public bool Calm => calm;
        public int Face(int i) => i is 0 or 1 ? faces[i] : 0;
        public int Total => faces[0] + faces[1];
        public override bool HalfBack => Total == 7;
        public override void Expect(int result) => next = result;
        public int Side => Total < 7 ? -1 : Total > 7 ? 1 : 0;
        protected override (float land, float seconds, float rest) Times => calm ? (CalmLand, CalmSeconds, CalmRest) : (LandTime, SecondsTime, RestTime);

        static (int a, int b)[] Combos(Func<int, bool> keep)
        {
            var list = new List<(int, int)>();
            for (int a = 1; a <= 6; a++) for (int b = 1; b <= 6; b++) if (keep(a + b)) list.Add((a, b));
            return list.ToArray();
        }

        public OverUnderRound(Transform visual, Built built, int seats)
        {
            cup = visual.Find(OverUnderBoard.Cup); die0 = visual.Find(OverUnderBoard.Die0); die1 = visual.Find(OverUnderBoard.Die1);
            glowUnder = visual.Find(OverUnderBoard.GlowUnder); glowOver = visual.Find(OverUnderBoard.GlowOver); glow7 = visual.Find(OverUnderBoard.Glow7);
            if (cup) { cupHome = cup.localPosition; cupRest = cup.localRotation; cupMouth = cupHome + Vector3.up * (OverUnderBoard.CupH * .78f); }
            if (die0) { dieHome0 = die0.localPosition; dieRest0 = die0.localRotation; }
            if (die1) { dieHome1 = die1.localPosition; dieRest1 = die1.localRotation; }
            Clear();
        }

        static bool AnyWin(IReadOnlyList<int?> results)
        {
            foreach (int? r in results) if (r is > 0) return true;
            return false;
        }

        static (int a, int b) SideRoll(Random dice) => (dice.Next(2) == 0 ? Low : High)[dice.Next(15)];

        /// Hesabın attığı toplam gösterilir. Hesap yoksa (F1) ya da kazanan varken 7 beklenmişse sonuca uyan bir atış seçilir.
        (int a, int b) Shown(Random dice, bool anyWin)
        {
            int sum = next; next = 0;
            if (sum is >= 2 and <= 12 && !(anyWin && sum == 7)) { var all = Combos(s => s == sum); return all[dice.Next(all.Length)]; }
            return anyWin ? SideRoll(dice) : dice.Next(7) < 2 ? Seven[dice.Next(6)] : SideRoll(dice);
        }

        public override void Begin(IReadOnlyList<int?> results, Random dice)
        {
            calm = Effects.Fewer; t = 0;
            var roll = Shown(dice, AnyWin(results));
            faces[0] = roll.a; faces[1] = roll.b;
            if (dice.Next(2) == 0) (faces[0], faces[1]) = (faces[1], faces[0]);
            land0 = Quaternion.Euler(0, dice.Next(4) * 90, 0) * TableThrow.Up(faces[0]);
            land1 = Quaternion.Euler(0, dice.Next(4) * 90, 0) * TableThrow.Up(faces[1]);
            axis0 = RandomAxis(dice); axis1 = RandomAxis(dice); spin0 = 480 + dice.Next(240); spin1 = 480 + dice.Next(240);
            Lights(false);
            if (calm)
            {
                Place(cup, cupHome, cupRest);
                Place(die0, dieHome0, land0); Place(die1, dieHome1, land1);
                return;
            }
            Place(cup, cupHome, cupRest);
            if (die0) TableBets.Set(die0, false);
            if (die1) TableBets.Set(die1, false);
        }
        static Vector3 RandomAxis(Random dice) => new Vector3((float)dice.NextDouble() * 2 - 1, .35f, (float)dice.NextDouble() * 2 - 1).normalized;

        static void Place(Transform part, Vector3 at, Quaternion rot)
        {
            if (!part) return; part.localPosition = at; part.localRotation = rot; TableBets.Set(part, true);
        }

        void Lights(bool on)
        {
            if (glowUnder) TableBets.Set(glowUnder, on && Side < 0);
            if (glowOver) TableBets.Set(glowOver, on && Side > 0);
            if (glow7) TableBets.Set(glow7, on && Side == 0);
        }

        public override Vector3? Hand => cup && !calm && t >= 0 && t < LandTime ? cup.localPosition + cup.localRotation * Quaternion.Inverse(cupRest) * Vector3.up * (OverUnderBoard.CupH * .8f) : (Vector3?)null;

        public override void Step(float dt)
        {
            if (t >= Times.seconds + Times.rest) return;
            before = t; t += dt;
            if (calm)
            {
                Lights(t >= Times.land);
                return;
            }
            if (t < Roll)
            {
                float u = t / Roll, wob = Mathf.Sin(u * Mathf.PI * 5f);
                if (cup)
                {
                    cup.localPosition = cupHome + Vector3.up * (Mathf.Abs(wob) * .03f);
                    cup.localRotation = cupRest * Quaternion.Euler(wob * 11f, 0, wob * 6f);
                }
                Lights(false);
                return;
            }
            if (t < Times.land)
            {
                float k = (t - Roll) / (Times.land - Roll), tilt = Mathf.Sin(k * Mathf.PI);
                if (cup)
                {
                    cup.localPosition = cupHome + Vector3.up * (tilt * .035f);
                    cup.localRotation = cupRest * Quaternion.Euler(-38f * tilt, 0, 0);
                }
                Fly(die0, dieHome0, land0, axis0, spin0, k, 0);
                Fly(die1, dieHome1, land1, axis1, spin1, k, 1);
                Lights(false);
                return;
            }
            if (cup) { cup.localPosition = cupHome; cup.localRotation = cupRest; }
            Place(die0, dieHome0, land0); Place(die1, dieHome1, land1);
            float late = t - Times.land;
            bool blink = late < .32f && Mathf.Repeat(late, .16f) >= .075f;
            Lights(!blink);
        }

        void Fly(Transform die, Vector3 home, Quaternion rest, Vector3 axis, float spin, float k, int i)
        {
            if (!die) return;
            TableBets.Set(die, true);
            var from = cupMouth + new Vector3(i == 0 ? -.022f : .022f, 0, i == 0 ? -.012f : .012f);
            float e = Mathf.SmoothStep(0, 1, k);
            die.localPosition = Vector3.Lerp(from, home, e) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .085f);
            die.localRotation = Quaternion.AngleAxis((1 - k) * spin, axis) * rest;
        }

        public override void Clear()
        {
            t = float.MaxValue; calm = false; next = 0; faces[0] = faces[1] = 0; Lights(false);
            Place(cup, cupHome, cupRest); Place(die0, dieHome0, dieRest0); Place(die1, dieHome1, dieRest1);
        }
    }
}
