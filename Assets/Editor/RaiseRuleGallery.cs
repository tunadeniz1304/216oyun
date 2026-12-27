using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kuralı gece bir kez yükselt (#843): gece masa kartı, basmadan önce ve sonra. Resimler Builds/raise_*.png.
    public static class RaiseRuleGallery
    {
        [MenuItem("Casino/Kuralı Yükselt Galerisi")]
        public static void Run() => PlayGallery.Run("KURAL", Walk);

        static Game G => Game.I;
        static VisualElement Root => Hud.I.GetComponent<UIDocument>().rootVisualElement;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); ClubVenue.Furnish(G);
            foreach (var d in G.Venue.hall.items) if (d.type == "blackjack") HouseEdge.SetRule(d, 0);
            G.Set(Stat.Cash, 60000, "Test"); yield return 30; Hud.I.SetSpeed(1); Check(G.OpenNight(), "gece açılmadı " + G.WhyClosed());
            var ev = G.Find<Events>(); var panel = G.Find<EdgePanel>();
            GameTable Best() => G.Find<NightShift>().Sim.Plan.tables.Where(t => t.type == "blackjack" && t.open).OrderByDescending(t => t.players.Count).First();
            while (G.Phase == Phase.Night && (G.Clock < 25 || Best().players.Count < 3 && G.Clock < 60))
            {
                G.Tick(.03f); while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); } yield return 1;
            }
            var table = Best(); var item = World.I.items[table.id]; panel.Clicked(item);
            IsoCamera.I.target = item.transform.position; IsoCamera.I.size = 4.5f; yield return 30;
            Shot("raise_0_before"); yield return 2;
            var button = Root.Q(className: "edge-raise"); Check(button != null && !button.ClassListContains("off"), "düğme basılamıyor"); if (button == null) yield break;
            int sitting = table.players.Count; float edge = table.edge; Click(button); yield return 10;
            Check(table.edge > edge && button.ClassListContains("off"), "kural yükselmedi"); Shot("raise_1_after"); yield return 2;
            for (int i = 0; i < 120; i++) { G.Tick(.02f); yield return 1; }
            Shot("raise_2_later"); Debug.Log($"KURAL oturan {sitting} -> {table.players.Count}"); yield return 2;
            Settings.Text = TextSize.Large; yield return 20; Shot("raise_3_large"); yield return 2; Settings.Text = TextSize.Normal;
        }
    }
}
