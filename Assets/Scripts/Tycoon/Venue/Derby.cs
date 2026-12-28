using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Mekanik at yarışı (#932): beş teneke at oval pistte bir tur atar. Oyuncu ilk iki atı bilmeye çalışır, sıra önemsizdir. Çalışan istemez, ayarı yoktur.
    public class DerbyPack : GamePack
    {
        public const string Id = "horsederby";
        public const int Horses = 5;
        public override string Key => Id;
        public override string EnglishName => "Derby machine";
        public override string Does => "Five toy horses race. Guests bet small on the first two.";
        public override int Venue => 2;
        public override bool OnlyHere => false; // kumarhanede de satılır (#932)
        public override bool NeedsDealer => false;
        // Atlar gerçekten koşar, ekran yok.
        public override bool HasScreen => false;
        public override bool SharedRace => true;
        public override bool DrawsCrowd => true;
        public override string Model => "videopoker";
        public override string HandSound => "derbybell";
        public override string WinSound => "beep";
        public override float? BigPay => Odds[^1] - 1;
        public override ItemStat MakeStats() => new() { price = 1800, nightly = 20, appeal = 4, breaks = true };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard(Model);
            card.a = new Swatch(card.a.label, new[] { Pal.RedDark, Pal.GreenDark, Pal.Navy, Pal.Purple, Pal.Charcoal });
            card.b = new Swatch(PackWords.Wood, Palette.Woods);
            card.build = Shapes.Derby;
            return card;
        }

        /// On ikili (atlar 0'dan sayılır) ve bahis dahil kaç kat ödedikleri. Öndeki numara daha iyi koşar.
        public static readonly (int a, int b)[] Pairs = { (0, 1), (0, 2), (1, 2), (0, 3), (1, 3), (0, 4), (2, 3), (1, 4), (2, 4), (3, 4) };
        public static readonly int[] Odds = { 3, 5, 6, 9, 12, 16, 20, 30, 40, 60 };
        static readonly double Sum = Odds.Sum(o => 1.0 / o);
        /// İkilinin gelme ihtimali ödemesiyle ters orantılıdır: hangisine oynanırsa oynansın kasanın payı aynıdır.
        public static double Chance(int pair) => 1 / (Odds[pair] * Sum);
        public static readonly float Edge = (float)(1 - 1 / Sum);

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Büyük ödemesi seyrek: şans düzeltmesi video poker gibi uzun.
            pace = 5, stake = .16f, leash = 60,
            rules = new HouseEdge.Rule[] { new() { name = "Fixed odds", edge = Edge } },
            play = (bet, edge, _, dice) => Settle(DrawResult(dice), bet, edge, dice)
        };

        public override int DrawResult(Random dice)
        {
            double pick = dice.NextDouble();
            for (int i = 0; i < Pairs.Length; i++) if ((pick -= Chance(i)) < 0) return i;
            return 0;
        }
        /// Oyuncu ikilisini gelme ihtimaline göre seçer: favoriye çok kişi oynar. Gelen ikiliye oynamış olma ihtimali de budur.
        /// Gecenin şans düzeltmesi (edge) yalnız bu ihtimali oynatır, ödenen kat değişmez.
        public override int Settle(int result, int bet, float edge, Random dice) =>
            dice.NextDouble() < Chance(result) * (1 - edge) / (1 - Edge) ? -bet * (Odds[result] - 1) : bet;

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new DerbyRound(visual, seats);
    }

    /// Makinedeki yarış: zil çalar, atlar bir tur atar, ilk iki at çizgiyi geçince tabelada ampulleri yanar ve şahlanırlar.
    /// "Fewer effects" açıkken atlar sallanmadan kayar, şahlanmaz.
    public class DerbyRound : PackRound
    {
        public const float Run = 2.4f;
        const float Stride = .15f, Joy = .7f;
        protected override (float land, float seconds, float rest) Times => (Run, 3.1f, .9f);

        public static string Horse(int i) => "horse" + i;
        public static string Lamp(int i) => TableBets.Live + "lamp" + i;
        public static string Glow(int i) => TableBets.Live + "glow" + i;

        /// Pistin ölçüleri, Tools/item_models/newgames_derby.py ile aynı: düz yolun yarısı, kulvarlar, bitiş çizgisi, pistin üstü.
        public const float Half = .42f, Inner = .2425f, Lane = .085f, Line = .15f, Top = .802f;
        /// Bitişte atların çizgiye göre yeri, tur payı olarak: ilk ikisi geçmiş, ötekiler geride.
        static readonly float[] Ends = { .06f, .03f, -.025f, -.055f, -.09f };

        readonly Transform[] horses = new Transform[DerbyPack.Horses], lamps = new Transform[DerbyPack.Horses], glows;
        readonly float[] from = new float[DerbyPack.Horses], to = new float[DerbyPack.Horses], sway = new float[DerbyPack.Horses];
        readonly bool[] won;
        int next = -1;

        public DerbyRound(Transform visual, int seats)
        {
            for (int i = 0; i < horses.Length; i++) (horses[i], lamps[i]) = (visual.Find(Horse(i)), visual.Find(Lamp(i)));
            glows = new Transform[seats]; won = new bool[seats];
            for (int i = 0; i < seats; i++) glows[i] = visual.Find(Glow(i));
            Dark();
        }

        /// Kulvarda, çizgiden başlayarak turun bu payındaki yer (makinenin ortasından) ve atın yönü. Turu soldan sağa, sonra arkadan döner.
        public static (Vector3 at, float yaw) At(int lane, float lap)
        {
            const float mid = Inner + Lane * 2; // her kulvar aynı payda yan yana kalsın diye tur orta kulvardan ölçülür
            float r = Inner + Lane * lane, arc = Mathf.PI * mid, all = 4 * Half + 2 * arc, d = Mathf.Repeat(lap * all + Line + Half, all);
            if (d < 2 * Half) return (new Vector3(d - Half, Top, -r), 0);
            d -= 2 * Half;
            if (d < arc) { float a = d / mid; return (new Vector3(Half + Mathf.Sin(a) * r, Top, -Mathf.Cos(a) * r), -a * Mathf.Rad2Deg); }
            d -= arc;
            if (d < 2 * Half) return (new Vector3(Half - d, Top, r), 180);
            d -= 2 * Half;
            { float a = d / mid; return (new Vector3(-Half - Mathf.Sin(a) * r, Top, Mathf.Cos(a) * r), 180 - a * Mathf.Rad2Deg); }
        }

        /// Gösterilen ikili ve atın kaç tur attığı (testler).
        public int Pair { get; private set; } = -1;
        public float Lap(int horse) => Mathf.Lerp(from[horse], to[horse], Eased) + sway[horse] * Mathf.Sin(Mathf.PI * Ran) * Mathf.Sin(Mathf.PI * 2.5f * Ran);
        float Ran => Pair < 0 ? 1 : Mathf.Clamp01(t / Run);
        /// Kapıdan hızlanarak çıkar, çizgiyi geçince yavaşlar.
        float Eased { get { float u = Ran; return Mathf.Lerp(u, u * u * (3 - 2 * u), .8f); } }

        public override void Expect(int result) => next = result;

        public override void Begin(IReadOnlyList<int?> results, Random dice)
        {
            Dark();
            for (int i = 0; i < horses.Length; i++) from[i] = to[i] >= .5f ? to[i] - 1 : to[i];
            // F1'deki denemede hesap yoktur, ikili burada çekilir
            Pair = next >= 0 ? next : dice.Next(DerbyPack.Pairs.Length); next = -1;
            for (int i = 0; i < won.Length; i++) won[i] = i < results.Count && results[i] is > 0;
            var (a, b) = DerbyPack.Pairs[Pair];
            var order = new List<int> { a, b }; if (dice.Next(2) == 0) order.Reverse();
            order.AddRange(Enumerable.Range(0, horses.Length).Where(h => h != a && h != b).OrderBy(_ => dice.Next()));
            for (int place = 0; place < order.Count; place++)
            {
                to[order[place]] = 1 + Ends[place];
                sway[order[place]] = .02f + .05f * (float)dice.NextDouble() * (dice.Next(2) * 2 - 1);
            }
            t = before = 0;
            Pose();
        }

        public override void Step(float dt)
        {
            if (t >= Times.seconds + Times.rest) return;
            before = t; t += dt;
            if (before < Run && Mathf.Floor(t / Stride) > Mathf.Floor(before / Stride)) Say("peg", .8f + .1f * (Mathf.FloorToInt(t / Stride) % 3));
            if (Just(Run))
            {
                var (a, b) = DerbyPack.Pairs[Pair];
                TableBets.Set(lamps[a], true); TableBets.Set(lamps[b], true);
                for (int i = 0; i < glows.Length; i++) TableBets.Set(glows[i], won[i]);
            }
            Pose();
        }

        void Pose()
        {
            bool still = Effects.Fewer;
            var (a, b) = Pair < 0 ? (-1, -1) : DerbyPack.Pairs[Pair];
            for (int i = 0; i < horses.Length; i++)
            {
                var (at, yaw) = At(i, Lap(i));
                float nose = 0, up = 0;
                if (!still && t < Run) nose = 9 * Mathf.Sin((t / Stride + i * .37f) * Mathf.PI);
                else if (!still && (i == a || i == b)) { float k = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - Run) / Joy)); nose = 30 * k; up = .02f * k; }
                horses[i].localPosition = visualAt + at + Vector3.up * up;
                horses[i].localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, nose);
            }
        }
        static readonly Vector3 visualAt = new(0, 0, Shapes.DerbyZ);

        void Dark()
        {
            foreach (var l in lamps) TableBets.Set(l, false);
            foreach (var g in glows) TableBets.Set(g, false);
        }
        public override void Hide(int seat) { if (seat >= 0 && seat < glows.Length) { won[seat] = false; TableBets.Set(glows[seat], false); } }
        /// Herkes kalkınca yarış yarıda kalmaz: atlar bitişteki yerinde durur.
        public override void Clear()
        {
            if (t == float.MaxValue) return;
            t = float.MaxValue; next = -1;
            Dark(); Pose();
        }
    }
}
