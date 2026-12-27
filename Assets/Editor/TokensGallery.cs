using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Ana ekranın ortak rengi ve mekâna göre değişen ince kenarı (#816); resimleri Builds/tokens_*.png.
    public static class TokensGallery
    {
        [MenuItem("Casino/Renk Galerisi")]
        public static void Run() => PlayGallery.Run("RENK", Walk);

        static Game G => Game.I;
        static void Clear()
        {
            var events = G.Find<Events>();
            while (events.Card != null)
            {
                var open = events.Card.result == null ? events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) events.Pick(open.key);
                events.Continue();
            }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true; G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Core.night = 12;
            var fills = new UnityEngine.Color[4]; var edges = new UnityEngine.Color[4];
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier > 1) { Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi"); yield return 5; }
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Clear(); G.Set(Stat.Cash, 60000, "Test"); yield return 40;
                var bar = Root.Q(className: "he-stat"); fills[tier] = bar.resolvedStyle.backgroundColor; edges[tier] = bar.resolvedStyle.unityBackgroundImageTintColor;
                Shot($"tokens_{tier}"); yield return 2;
                if (tier != 1) continue;
                G.Add(Stat.Heat, 9, "Test"); yield return 4; Shot("tokens_flash"); yield return 40;
            }
            Check(fills[1] == fills[2] && fills[2] == fills[3] && fills[1].a > .9f, "ana renk mekâna göre değişti");
            Check(edges.Skip(1).Distinct().Count() == 3, "ince kenar mekâna göre değişmedi");
        }
    }
}
