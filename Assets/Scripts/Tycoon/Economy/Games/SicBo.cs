using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Sic Bo (#967): üç zarın toplamı. Küçük 4-10, büyük 11-17; üçlü (üç zar da aynı) gelirse ikisi de kaybeder.
    /// Bahis 1'e 1 öder. Denge turunda kasa payı %8,3'e çekildi (#1162): eski %2,8 kulüpte krupiye maaşını karşılamıyordu.
    /// Tek kural olduğu için ayar düğmesi yoktur.
    public class SicBoPack : GamePack
    {
        public const string Id = "sicbo";
        public const float Edge = 1f / 12f;

        public override string Key => Id;
        public override string EnglishName => "Sic Bo";
        public override int Venue => 2;
        public override string Model => Id;
        public override string HandSound => "sicbodice";
        public override string WinSound => "chips";
        public override string Does => "Bet small (4-10) or big (11-17). Triples lose.";

        public override ItemDef MakeCard()
        {
            var d = Catalog.GameCard("hilo"); // kumaş, ahşap, oturma seçenekleri ve tablo kategorisi hazır gelsin
            d.len = new Dim(PackWords.Length, 1.4f, 2.8f, .2f, 1.8f);
            d.wid = new Dim(PackWords.Width, .9f, 1.7f, .1f, 1.1f);
            d.a = new Swatch(PackWords.Cloth, Palette.Felts, 3);
            d.b = new Swatch(PackWords.Wood, Palette.Woods, 4);
            d.variantDef = 1; // varsayılan tabure
            d.build = Shapes.SicBo;
            return d;
        }

        public override ItemStat MakeStats() => new() { price = 900, breaks = true };

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 2.4f, stake = .15f,
            rules = new HouseEdge.Rule[] { new() { name = "Small or big", edge = Edge } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
        };

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new SicBoRound(visual, built, seats);
    }

    /// Masadaki üç zarın kısa eli: cam fanus sallanır, zarlar döner, sonra masadaki herkesin kazanıp kaybettiğine uyar.
    /// Kazanan varsa zarlar onun tarafını (küçük ya da büyük) getirir; kimse kazanmadıysa sonuç serbesttir.
    public class SicBoRound : PackRound
    {
        static readonly int[][] All = Build((a, b, c) => true);
        static readonly int[][] SmallWins = Build((a, b, c) => (a + b + c) is >= 4 and <= 10 && !(a == b && b == c));
        static readonly int[][] BigWins = Build((a, b, c) => (a + b + c) is >= 11 and <= 17 && !(a == b && b == c));
        static int[][] Build(Func<int, int, int, bool> ok)
        {
            var list = new List<int[]>();
            for (int a = 1; a <= 6; a++) for (int b = 1; b <= 6; b++) for (int c = 1; c <= 6; c++) if (ok(a, b, c)) list.Add(new int[] { a, b, c });
            return list.ToArray();
        }

        readonly Transform dome;
        readonly Transform[] cubes = new Transform[3];
        readonly Vector3[] home = new Vector3[3], axis = new Vector3[3];
        readonly Quaternion[] lie = new Quaternion[3], from = new Quaternion[3];
        readonly int[] turns = new int[3], faces = { 1, 2, 3 };
        readonly Vector3 domeHome; readonly Quaternion domeLie;
        bool calm;

        protected override (float land, float seconds, float rest) Times => (SicBoTable.Land, SicBoTable.Seconds, SicBoTable.Rest);

        /// Zarın üstteki yüzü (1-6).
        public int Face(int i) => faces[i];
        public int Total => faces[0] + faces[1] + faces[2];
        public bool Triple => faces[0] == faces[1] && faces[1] == faces[2];
        /// Küçük (4-10) ya da büyük (11-17). Üçlüde ikisi de yoktur.
        public bool Small => !Triple && Total <= 10 && Total >= 4;
        public bool Big => !Triple && Total >= 11 && Total <= 17;

        public SicBoRound(Transform visual, Built built, int seats)
        {
            if (visual != null)
            {
                dome = visual.Find(SicBoTable.DomePart);
                for (int i = 0; i < 3; i++) cubes[i] = visual.Find(SicBoTable.DiePart(i));
            }
            domeHome = dome != null ? dome.localPosition : SicBoTable.DomeHome;
            domeLie = dome != null ? dome.localRotation : Quaternion.identity;
            for (int i = 0; i < 3; i++)
            {
                home[i] = cubes[i] != null ? cubes[i].localPosition : SicBoTable.DieHome(i);
                lie[i] = Quaternion.Euler(0, 18 + i * 47, 0) * TableThrow.Up(faces[i]);
                from[i] = lie[i];
                if (cubes[i] != null) { cubes[i].localPosition = home[i]; cubes[i].localRotation = lie[i]; }
            }
        }

        public override void Begin(IReadOnlyList<int?> results, System.Random roll)
        {
            base.Begin(results, roll);
            bool any = false, winner = false;
            if (results != null)
                foreach (int? r in results) { if (r == null) continue; any = true; if (r > 0) winner = true; }
            int[] pick;
            if (any && !winner) pick = All[roll.Next(All.Length)];
            else { int[][] side = roll.Next(2) == 0 ? SmallWins : BigWins; pick = side[roll.Next(side.Length)]; }
            calm = Effects.Fewer;
            for (int i = 0; i < 3; i++)
            {
                faces[i] = pick[i];
                from[i] = cubes[i] != null ? cubes[i].localRotation : lie[i];
                lie[i] = Quaternion.Euler(0, 12 + roll.Next(72), 0) * TableThrow.Up(faces[i]);
                float x = (float)roll.NextDouble() * 2f - 1f, y = (float)roll.NextDouble() * .8f - .4f, z = (float)roll.NextDouble() * 2f - 1f;
                var a = new Vector3(x, y, z);
                axis[i] = a.sqrMagnitude < .01f ? Vector3.right : a.normalized;
                turns[i] = calm ? 1 : roll.Next(2, 4);
            }
            Pose(0f);
        }

        /// Krupiye fanusu topuzundan tutup sallar (#1172).
        public override Vector3? Hand => dome != null && !calm && t < SicBoTable.Land ? dome.localPosition + dome.localRotation * Quaternion.Inverse(domeLie) * Vector3.up * SicBoTable.Knob : null;

        public override void Step(float dt)
        {
            if (t >= SicBoTable.Seconds + SicBoTable.Rest) return;
            before = t; t += dt;
            if (Just(SicBoTable.Land)) Say("sicbodice");
            Pose(Clamp01(t / SicBoTable.Land));
        }

        void Pose(float k)
        {
            if (k <= 0f)
            {
                if (dome != null) { dome.localPosition = domeHome; dome.localRotation = domeLie; }
                for (int i = 0; i < 3; i++) if (cubes[i] != null) { cubes[i].localPosition = home[i]; cubes[i].localRotation = from[i]; }
                return;
            }
            if (k >= 1f)
            {
                if (dome != null) { dome.localPosition = domeHome; dome.localRotation = domeLie; }
                for (int i = 0; i < 3; i++) if (cubes[i] != null) { cubes[i].localPosition = home[i]; cubes[i].localRotation = lie[i]; }
                return;
            }
            float amp = calm ? SicBoTable.Calm : 1f, env = 1f - k, arch = Sin(k * PI);
            if (dome != null)
            {
                float sway = Sin(k * PI * 5f) * 4.5f * amp * env;
                dome.localPosition = domeHome + Vector3.up * (arch * .04f * amp);
                dome.localRotation = domeLie * Quaternion.Euler(sway * .6f, 0, sway);
            }
            for (int i = 0; i < 3; i++)
            {
                if (cubes[i] == null) continue;
                float hop = Abs(Sin(k * PI * (1f + i * .35f))) * .052f * amp * env;
                float wob = arch * (calm ? 0f : 1f);
                cubes[i].localPosition = home[i] + new Vector3(Sin(k * 15f + i * 2.1f) * .022f * wob, hop, Cos(k * 12f + i * 1.7f) * .014f * wob);
                float smooth = SmoothStep(0f, 1f, k);
                cubes[i].localRotation = Quaternion.AngleAxis((1f - smooth) * 360f * turns[i], axis[i]) * Quaternion.Slerp(from[i], lie[i], smooth);
            }
        }

        public override void Clear()
        {
            base.Clear();
            if (dome != null) { dome.localPosition = domeHome; dome.localRotation = domeLie; }
            for (int i = 0; i < 3; i++) if (cubes[i] != null) { cubes[i].localPosition = home[i]; cubes[i].localRotation = lie[i]; }
        }
    }
}
