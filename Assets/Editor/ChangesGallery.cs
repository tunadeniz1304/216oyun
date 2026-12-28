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
        static string[] Tags => Root.Query(className: "ev-result").ToList().Select(row => row.Q<Label>(className: "ev-stat").text + " " + row.Q<Label>(className: "ev-change").text).ToArray();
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
            Check(Choice("Give the raise").Query<Label>(className: "ev-cost").ToList().Any(t => t.text.StartsWith("+$")), "zam düğmesinde tutar yok");
            Click(Choice("Give the raise"));
            yield return 10;
            Check(Tags.Length == 0, "zam hiçbir göstergeyi değiştirmez ama etiket çıktı: " + string.Join(", ", Tags));
            Shot("changes_4_no_tags");
            Next();

            // ---------- zam ve bonus, iki yazı boyunda (#645) ----------
            var staff = G.Find<Staff>();
            var asker = staff.All[0];
            asker.name = "Muzaffer 2"; // en uzun adlardan
            staff.Raise(asker, 300);   // kumarhane boyunda maaş
            foreach (var key in new[] { "accept", "bonus" })
            {
                asker.loyalty = 2;
                Open("3.1");
                yield return Quiet;
                for (var walk = BothSizes("changes_5_" + key); walk.MoveNext();) yield return walk.Current;
                Events.Pick(key);
                yield return 10;
                Check(Tags.Any(t => t.Contains("loyalty")) == (key == "accept"), $"{key}: {string.Join(", ", Tags)}");
                for (var walk = BothSizes($"changes_5_{key}_result"); walk.MoveNext();) yield return walk.Current;
                Next();
                yield return 5;
            }

            // ---------- kartsız hırsızlık raporda çalanın adıyla ----------
            var d = Catalog.Get("barbut").NewData(); // adı en uzun masa
            Check(ItemShop.FindSpot(World.I, d), "masaya yer yok");
            staff.Assign(asker, World.I.Add(d).data.id);
            asker.hired = -5;
            string row = "Missing cash: Muzaffer 2 (Street craps)";
            for (int i = 0; i < 30; i++)
            {
                while (Events.Card != null) { if (Events.Card.result == null) Events.Pick(Events.Card.choices.Last(c => c.why == null).key); Events.Continue(); }
                asker.loyalty = 1;
                G.Set(Stat.Cash, 9000, "Test");
                G.SkipNight();
                yield return Quiet;
                if (G.Report.lines.Any(l => l.why == row)) break;
                G.NextDay();
                yield return 5;
            }
            var name = Root.Query<Label>(className: "rp-name").ToList().Find(l => l.text == row);
            Check(name != null, "raporda çalanın adı yok");
            if (name == null) yield break;
            name.GetFirstAncestorOfType<ScrollView>().ScrollTo(name);
            for (var walk = BothSizes("changes_6_thief"); walk.MoveNext();) yield return walk.Current;
        }

        static IEnumerator BothSizes(string file)
        {
            var text = Settings.Text;
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size;
                yield return 20;
                TextFit.Look(Root, $"{file}_{size}");
                Shot($"{file}_{size}".ToLowerInvariant());
            }
            Settings.Text = text;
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
