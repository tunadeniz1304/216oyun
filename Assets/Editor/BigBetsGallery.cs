using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Üç büyük bahis kartı (#835): 6.4 bir el daha, 7.2 Rıza ile son el, 6.8 malını koyan müşteri. Resimler Builds/bet_*.png.
    public static class BigBetsGallery
    {
        static Game G => Game.I;
        static Events E => G.Find<Events>();
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));

        [MenuItem("Casino/Büyük Bahisler Galerisi")]
        public static void Run() => PlayGallery.Run("BAHIS", Walk);

        static void Close() { while (E.Card != null) { if (E.Card.result == null && !E.Card.stuck) E.Card.result = "x"; E.Continue(); } }

        /// Kartı iki yazı boyunda gösterir. says: üstünde yazması gereken.
        static IEnumerator Card(string id, params string[] says)
        {
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size;
                Check(E.Open(id), id + " açılmadı"); yield return 15;
                foreach (var s in says) Check(Says(s), $"{id} kartında '{s}' yazmıyor");
                var box = Root.Q(className: "ev-card")?.worldBound;
                Check(box is { } b && b.yMin >= Root.worldBound.yMin - 1 && b.yMax <= Root.worldBound.yMax + 1, $"{id} {size} ekrana sığmıyor: {box}");
                Shot($"bet_{id}_{size}"); yield return 3;
                if (size == TextSize.Large) { Close(); yield return 5; }
            }
        }

        /// Kaybedilen eli arar: tohum değişir, kart kaybedince sonucu gösterir.
        static IEnumerator Lose(string id, string key, string dice, float chance)
        {
            for (int i = 0; i < 300 && G.Dice(dice).NextDouble() < chance; i++) G.Core.seed++;
            E.Pick(key); yield return 15;
            Check(E.Card?.outcome == Outcome.Failed, id + " kaybedilen hâli görülemedi");
            Shot($"bet_{id}_lost"); yield return 3; Close(); yield return 5;
        }

        static IEnumerator Walk()
        {
            KeepCard = true;
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); ClubVenue.Furnish(G);
            G.Core.night = 12; G.Set(Stat.Cash, 9000, "Test"); G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Heat, 20, "Test"); Close(); Size(1280, 720); yield return 20;

            for (var e = Card("6.4", "One more hand", "45%", "Win: you owe nothing"); e.MoveNext();) yield return e.Current;
            for (var e = Lose("6.4", "onemore", "one more hand " + G.Find<SpecialGuests>().Data.hands, SpecialTuning.HandChance); e.MoveNext();) yield return e.Current;

            var debt = G.Find<Debt>(); Check(debt.Borrow(Lender.Shark, 1500), "Rıza borç vermedi"); debt.Of(Lender.Shark).misses = 1;
            for (var e = Card("7.2", "One hand for the debt", "30%", "Hands left: 2"); e.MoveNext();) yield return e.Current;
            for (var e = Lose("7.2", "hand", "riza hand " + debt.Data.hands, DebtNumbers.HandChance); e.MoveNext();) yield return e.Current;

            for (var e = Card("6.8", "Accept the stake", "55%"); e.MoveNext();) yield return e.Current;
            for (var e = Lose("6.8", "accept", "stake", SpecialTuning.StakeChance); e.MoveNext();) yield return e.Current;
        }
    }
}
