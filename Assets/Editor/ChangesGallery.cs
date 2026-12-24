using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Seçimin sonucunu oyunun içinde gezer: karttaki etiketler, üst çubuğun parlaması, zam düğmesi, yanlış kovma.
    /// Resimler Builds/changes_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class ChangesGallery
    {
        [MenuItem("Casino/Sonuç Galerisi")]
        public static void Run() => PlayGallery.Run("SONUC", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static string[] Tags => Root.Query<Label>(className: "ev-change").ToList().Select(l => l.text).ToArray();
        static string Gauge(string stat) => Root.Q("gauge " + stat).Q<Label>(className: "stat-value").text;
        static VisualElement Choice(string text) => Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text));

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(2).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            yield return 200;
            G.Set(Stat.Heat, 20, "Test");
            G.Set(Stat.Cash, 9000, "Test");
            yield return 120; // parlama sönsün

            // ---------- komşuyu duymazdan gel ----------
            Open("2.6");
            yield return Quiet;
            Check(Tags.Length == 0, "etiket seçimden önce göründü");
            int before = int.Parse(Gauge("Heat"));
            Click(Choice("Ignore"));
            yield return 6;
            int diff = int.Parse(Gauge("Heat")) - before;
            Check(diff > 0 && Tags.Contains("Heat +" + diff), $"ısı {diff} değişti, yazan: {string.Join(", ", Tags)}");
            Check(Root.Q("gauge Heat").ClassListContains("flash-bad"), "ısı göstergesi parlamadı");
            yield return 6;
            Shot("changes_1_heat");
            Inside();
            Next();
            for (float end = Time.realtimeSinceStartup + 3; Time.realtimeSinceStartup < end;) yield return 1; // parlama kareyle değil süreyle söner
            Check(!Root.Q("gauge Heat").ClassListContains("flash-bad"), "parlama sönmedi");

            // ---------- Haydar ----------
            Open("5.1");
            yield return Quiet;
            Click(Root.Query(className: "ev-choice").ToList()[0]);
            yield return 10;
            Shot("changes_2_haydar");
            Check(Tags.Length == 2 && Tags[0].StartsWith("Cash −$") && Tags[1].StartsWith("Heat −"), "Haydar: " + string.Join(", ", Tags));
            Inside();
            Next();

            // ---------- zam ----------
            yield return 5;
            Open("3.1");
            yield return Quiet;
            Shot("changes_3_raise");
            Check(Choice("Give the raise (+$") != null, "zam düğmesinde tutar yok");
            Click(Choice("Give the raise"));
            yield return 10;
            Check(Tags.Length == 0, "zam hiçbir göstergeyi değiştirmez ama etiket çıktı: " + string.Join(", ", Tags));
            Shot("changes_4_no_tags");
            Next();
        }

        static void Open(string id)
        {
            while (Events.Card != null)
            {
                if (Events.Card.result == null) Events.Pick(Events.Card.choices.Last(c => c.why == null).key);
                Events.Continue();
            }
            Check(Events.Try(id) == null, id + " açılmadı");
        }

        static void Next() => Click(Root.Q(className: "ev-next"));

        static void Inside()
        {
            var card = Root.Q(className: "ev-card").worldBound;
            foreach (var l in Root.Query<Label>(className: "ev-change").ToList())
                if (l.worldBound.xMax > card.xMax || l.worldBound.yMax > card.yMax) Problems.Add($"'{l.text}' karttan taşıyor");
        }
    }
}
