using System.Collections;
using System.Collections.Generic;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar, haritayı düğmelerine basarak gezer, her adımı Builds/map_*.png olarak çeker ve taşma arar.
    /// Oyuncunun kaydına dokunmaz: geçici bir klasöre kaydeder. Komut satırından -quit olmadan çalıştırılır.
    public static class MapGallery
    {
        [MenuItem("Casino/Harita Galerisi")]
        public static void Run()
        {
            PlayGallery.Run("HARITA", Walk);
        }

        // ---------- gezinti ----------
        static List<string> problems => PlayGallery.Problems;
        static VisualElement root => PlayGallery.Root;
        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            Check(G.Phase == Phase.Map, "yeni oyun haritada açılmadı");
            Shot("new");

            Click(Pin("Altın Saray")); yield return 4; Shot("rival");
            Click(Pin("Nightclub")); yield return 4; Shot("order");
            Click(Pin("Back room")); yield return 4;
            Click(root.Q(className: "map-buy")); yield return 10;
            IntroStage.I.End(); yield return 6; // ara sahneyi FirstNightGallery çeker
            Check(G.Phase == Phase.Day && G.Cash == 1500 && G.Venue?.tier == 1, $"1. mekân: {G.Phase}, {G.Cash}");
            Shot("day");

            string before = JsonUtility.ToJson(G.ToSave());
            Click(MenuButton("City map")); yield return 6;
            Check(G.Phase == Phase.Map, "gündüzden haritaya geçilmedi");
            Shot("locked");
            Click(Pin("Back room")); yield return 4; Shot("mine");
            Click(root.Q(className: "map-back")); yield return 6;
            Check(G.Phase == Phase.Day && JsonUtility.ToJson(G.ToSave()) == before, "gidip dönmek bir şeyi değiştirdi");

            // aynı kare içinde kaç milisaniye: harita ilk açılışta takılıyor mu?
            Click(MenuButton("City map"));
            float slow = 0;
            for (int i = 0; i < 6; i++) { yield return 1; slow = Mathf.Max(slow, Time.unscaledDeltaTime); }
            Debug.Log($"HARITA en yavaş kare {slow * 1000:0} ms");

            Click(Pin("Casino")); yield return 4; Shot("casino");
            foreach (var (w, h) in new[] { (1024, 768), (1680, 720), (1920, 1080) })
            {
                Size(w, h);
                yield return 6;
                Click(Pin("Nightclub")); yield return 4; Shot($"{w}x{h}");
            }
            Size(1280, 720);
            yield return 4;

            // bir şart dolunca kart hemen değişir, hepsi dolunca kilit açılır
            G.Set(Stat.Reputation, 45, "Test"); yield return 4; Shot("mixed");
            foreach (var goal in VenueDefs.Of(2).goals) G.Find<Goals>().Force(goal.key);
            G.Set(Stat.Cash, 6000, "Test");
            yield return 4; Shot("ready");
            Click(root.Q(className: "map-buy")); yield return 10;
            Click(root.Query(className: "old-pick").Last()); yield return 3; // sat (#1140)
            Click(root.Q(className: "move-go")); yield return 10; // kim gelecek (MoveView)
            Check(G.Phase == Phase.Day && G.Venue.tier == 2 && G.Cash == 900, "2. mekân alınamadı"); // arka oda $900'a satıldı (#333)

            // menüye dönüp kayıttan devam
            GameRunner.I.ToMenu(); yield return 4;
            GameRunner.I.Continue(); yield return 10;
            Check(G.Phase == Phase.Day && G.Venue.tier == 2, "kayıttan devam edilemedi");
            Click(MenuButton("City map")); yield return 6; Shot("second");
            GameRunner.I.ToMenu(); yield return 4;

            // eski modlar açılıyor mu?
            GameRunner.I.OpenFree(); yield return 10;
            Check(G == null && root.Q(className: "map") == null, "Serbest Mod'da harita kaldı");
            GameRunner.I.BackToHouseEdge(); yield return 4;
        }

        static void Shot(string name) { PlayGallery.Shot("map_" + name); Overflow(name); }

        // ---------- taşma ----------
        /// Haritadaki her yazı ekranın içinde mi, kesiliyor mu, tabelalar birbirine ya da karta biniyor mu?
        static void Overflow(string name)
        {
            var map = root.Q(className: "map");
            if (map == null) return;
            var screen = map.worldBound;
            var solid = new List<(string what, Rect at)>();
            foreach (var e in map.Query().Where(e => e.ClassListContains("map-card") || e.ClassListContains("map-head") || e.ClassListContains("map-stats") || e.ClassListContains("map-back") || e.ClassListContains("map-sign")).ToList())
                solid.Add((e.Q<Label>()?.text ?? "kart", e.worldBound));
            foreach (var (what, at) in solid)
                if (at.xMin < screen.xMin || at.yMin < screen.yMin || at.xMax > screen.xMax || at.yMax > screen.yMax) problems.Add($"{name}: '{what}' ekrandan taşıyor {at}");
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                    if (solid[i].at.Overlaps(solid[j].at)) problems.Add($"{name}: '{solid[i].what}' ile '{solid[j].what}' üst üste");
            foreach (var l in map.Query<Label>().ToList())
            {
                var box = l.contentRect;
                var need = l.MeasureTextSize(l.text, box.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if ((wraps ? need.y > box.height + 1 : one.x > box.width + 1) && !l.ClassListContains("map-district")) problems.Add($"{name}: '{l.text}' kesiliyor");
                VisualElement card = l;
                while (card != null && !card.ClassListContains("map-card")) card = card.parent;
                if (card != null && (l.worldBound.xMax > card.worldBound.xMax || l.worldBound.yMax > card.worldBound.yMax && !card.Q<ScrollView>().contentContainer.Contains(l))) problems.Add($"{name}: '{l.text}' karttan taşıyor");
            }
            var c = map.Q(className: "map-card").worldBound;
            Debug.Log($"HARITA {name}: ekran {screen.width:0}x{screen.height:0}, kart {c.width:0}x{c.height:0}");
        }
    }
}
