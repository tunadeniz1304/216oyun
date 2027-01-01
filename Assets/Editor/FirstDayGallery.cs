using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// İlk gün ve gece (#1332): sahipsiz eşya çubuğu, yardım, renk adları, ad yazarken P, "Available now", toplu çiçek, ilk gecede ışık düğmesi.
    public static class FirstDayGallery
    {
        [MenuItem("Casino/İlk Gün Galerisi")]
        public static void Run() => PlayGallery.Run("ILKGUN", Walk);

        static Game G => Game.I;
        static VisualElement Float => Root.Query(className: "he-float").ToList().First(f => f.Q(className: "sell") != null);
        static bool On(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return false; return true; }
        static int Cards => Root.Query(className: "card").ToList().Count(c => c.userData is string);

        static IEnumerator Walk()
        {
            HelpGallery.Devices();
            GameRunner.I.StartNew(); yield return 10;
            for (int i = 0; i < 2; i++) { Click(Root.Q(className: "map-buy")); yield return 4; } // ilk basış sorar
            Check(G.Venue != null, "mekân alınamadı");
            IntroStage.I.End(); yield return 20;
            Check(!On(Float), "ilk gün eşya çubuğu seçim yokken duruyor");
            Shot("firstday_1_start");
            G.Find<FirstNight>().Again(false);

            // ---------- yardım ----------
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720), (1024, 768) })
            {
                Size(w, h); yield return 12;
                Click(HelpGallery.Help); yield return 8;
                var help = Root.Q(className: "help").worldBound;
                Check(help.yMin >= Root.Q("gauge " + Stat.Heat).worldBound.yMax && help.yMax <= Root.worldBound.yMax, $"yardım {w}x{h} ekrana sığmıyor: {help}");
                Shot($"firstday_2_help_{w}");
                Click(HelpGallery.Help); yield return 5;
            }
            Size(1280, 720); yield return 12;

            // ---------- Available now kasayı izler ----------
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            Click(Hud.I.TabOf("Masalar")); yield return 4;
            G.Set(Stat.Cash, 450, "Test"); yield return 3;
            Click(Root.Q(className: "tray-now")); yield return 6;
            int poor = Cards;
            G.Set(Stat.Cash, 9000, "Test"); yield return 6;
            Check(Cards > poor, $"para gelince süzgeç bayat kaldı: {poor} / {Cards}");
            int rich = Cards;
            G.Set(Stat.Cash, 450, "Test"); yield return 6;
            Check(Cards == poor && rich > poor, $"para gidince süzgeç bayat kaldı: {Cards}");
            Click(Root.Q(className: "tray-now")); G.Set(Stat.Cash, 20000, "Test"); yield return 4;

            // ---------- solmuş kuleler ve renk adları ----------
            ItemData last = null;
            for (int i = 0; i < 3; i++) { var d = Catalog.Get(ShortLived.Flowers).NewData(); d.x = -1.5f + i * 1.5f; d.z = 0; last = World.I.Add(d).data; last.wear = ShortLived.FreshNights; }
            BuildController.I.Select(World.I.items[last.id]); yield return 8;
            var all = Root.Q(className: "flowers-all");
            Check(On(Float), "eşya seçilince çubuk çıkmadı");
            Check(all != null, "toplu çiçek düğmesi yok");
            Shot("firstday_3_flowers");
            int cash = G.Cash;
            Click(all); yield return 4;
            yield return 20; Check(G.Cash == cash, "toplu çiçek sormadan ödedi");
            Shot("firstday_3_flowers_ask");
            Click(Root.Q(className: "flowers-all")); yield return 8;
            Check(G.Cash == cash - 3 * ShortLived.FreshPrice && ShortLived.AllWilted.Count == 0 && Root.Q(className: "flowers-all") == null, $"toplu çiçek: {cash} > {G.Cash}, solmuş {ShortLived.AllWilted.Count}");
            BuildController.I.Select(null); yield return 4;
            Check(!On(Float), "seçim kalkınca çubuk kaldı");

            var table = Catalog.Get("hilo").NewData(); table.x = 0; table.z = 2;
            var placed = World.I.Add(table);
            BuildController.I.Select(placed); yield return 8;
            var swatches = Root.Query(className: "sw").ToList();
            Check(swatches.Count > 0 && swatches.All(s => !string.IsNullOrEmpty(s.tooltip)), "adsız renk karesi var");
            ItemCard.ToggleLook(Root.Q(className: "he-look")); yield return 4;
            Root.Q<ScrollView>(className: "side-scroll").scrollOffset = new UnityEngine.Vector2(0, 9999); yield return 4;
            for (var e = Hover(swatches[1]); e.MoveNext();) yield return e.Current;
            Check(TycoonHud.I.ShownTip == swatches[1].tooltip, $"renk ipucu çıkmadı: {TycoonHud.I.ShownTip}");
            Shot("firstday_4_swatch");
            BuildController.I.Select(null); yield return 4;

            // ---------- tabela adı yazarken P ----------
            Click(MenuButton("Venue")); yield return 6;
            Click(Root.Query(className: "vs-tab").ToList()[1]); yield return 6;
            Check(Root.Query(className: "br-colour").ToList().All(c => !string.IsNullOrEmpty(c.tooltip)), "Look sekmesinde adsız renk var");
            for (var e = Hover(Root.Query(className: "br-colour").ToList()[1]); e.MoveNext();) yield return e.Current;
            Check(!string.IsNullOrEmpty(TycoonHud.I.ShownTip), "Look sekmesinde ipucu çıkmadı");
            Shot("firstday_5_look");
            Root.Q<TextField>("br-name").Focus(); yield return 4;
            Check(BrandPanel.Typing, "ad kutusu odak almadı");
            for (var e = HelpGallery.Tap(Key.P); e.MoveNext();) yield return e.Current;
            Check(!PhotoMode.On, "ad yazarken P fotoğraf modunu açtı");
            TycoonHud.I.CloseWindow(); yield return 5;
            for (var e = HelpGallery.Tap(Key.P); e.MoveNext();) yield return e.Current;
            Check(PhotoMode.On, "P fotoğraf modunu açmıyor");
            PhotoMode.Exit(); yield return 5;

            // ---------- ilk gece ışık düğmesi yok, ikincide var ----------
            G.Find<Staff>().FillTables(); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 20;
            Check(!On(Root.Q("Lights")?.Q(className: "light")), "ilk gecede ışık düğmesi var");
            Shot("firstday_6_first_night");
            G.SkipNight(); yield return 10; G.NextDay(); yield return 20;
            G.Find<Staff>().FillTables(); yield return 5;
            Check(G.OpenNight(), "ikinci gece açılmadı: " + G.WhyClosed()); yield return 20;
            Check(On(Root.Q("Lights")?.Q(className: "light")), "ikinci gecede ışık düğmesi yok");
            Shot("firstday_7_second_night");
        }

        static IEnumerator Hover(VisualElement e)
        {
            for (int i = 0; i < 5 && TycoonHud.I.ShownTip == null; i++) // ekrandaki gerçek fare ipucunu kapatabiliyor
            {
                using (var over = PointerOverEvent.GetPooled()) { over.target = e; e.SendEvent(over); }
                yield return 2;
            }
        }
    }
}
