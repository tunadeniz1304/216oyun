using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dükkân şeridi, kart bilgileri, alan önizlemesi ve bildirimin yeri (#675); resimleri Builds/shop_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class ShopGallery
    {
        [MenuItem("Casino/Dükkân Galerisi")]
        public static void Run() => PlayGallery.Run("DUKKAN", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static VisualElement Drawer => Root.Q(className: "drawer");
        static VisualElement Card(string key) => Root.Query(className: "card").ToList().Find(c => (string)c.userData == key);
        static VisualElement Tab(string name) => Drawer.Query<Label>(className: "tab").ToList().Find(t => t.text == Lang.T(name));

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            KeepCard = true;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 300000, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            while (G.Find<Events>().Card != null) { G.Find<Events>().Pick(G.Find<Events>().Card.choices.Last(c => c.why == null).key); G.Find<Events>().Continue(); }
            BuildController.I.Select(null);
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            yield return Quiet;

            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (2560, 1080) })
            {
                Size(w, h);
                yield return Quiet;
                foreach (var cat in Catalog.Categories)
                {
                    if (Tab(cat) is not { } tab || tab.resolvedStyle.display == DisplayStyle.None) continue;
                    Click(tab);
                    yield return 10;
                    Fits($"{w}_{System.Array.IndexOf(Catalog.Categories, cat)}");
                }
            }

            // ---------- üstüne gelince ayrıntı ve alan ----------
            Size(1600, 900);
            foreach (var key in new[] { "slot", "aircon", "sofa", "camera" })
            {
                Click(Tab(Catalog.Get(key).cat));
                yield return 10;
                var clock = System.Diagnostics.Stopwatch.StartNew();
                Send<PointerEnterEvent>(Card(key));
                Debug.Log($"DUKKAN {key}: önizleme {clock.ElapsedMilliseconds} ms");
                yield return 10;
                var tip = Root.Q(className: "card-tip");
                Check(tip != null && tip.worldBound.xMin >= 0 && tip.worldBound.xMax <= Root.worldBound.xMax && tip.worldBound.yMax <= Drawer.worldBound.yMin, key + ": ayrıntı kutusu yok ya da yeri yanlış");
                if (Zones.Radius(key) > 0) Check(ItemShop.Preview != null && Object.FindAnyObjectByType<ZoneView>().Shown == ItemShop.Preview, key + ": alan önizlenmedi");
                Shot("shop_look_" + key);
                Send<PointerLeaveEvent>(Card(key));
                yield return 3;
                Check(Root.Q(className: "card-tip") == null && ItemShop.Preview == null, key + ": fare gidince kalkmadı");
            }

            // ---------- bildirim eşyanın düğmelerine binmesin ----------
            foreach (var item in World.I.items.Values.Where(i => HouseEdge.Of(i.data.type) != null).ToList())
            {
                BuildController.I.Select(item);
                yield return 3;
                Hud.I.Toast("Guests cannot reach this table");
                yield return 5;
                if (Hud.I.ToastBox.Overlaps(Root.Q(className: "float").worldBound)) Problems.Add($"{item.data.type}: bildirim düğmelerin üstünde");
            }
            Shot("shop_toast");
        }

        /// Şerit ekranda, ortada ve kartların yazıları sığıyor mu?
        static void Fits(string name)
        {
            Shot("shop_" + name);
            var d = Drawer.worldBound; var screen = Root.worldBound;
            if (d.xMin < 0 || d.xMax > screen.xMax || Mathf.Abs(d.center.x - screen.center.x) > 2) Problems.Add($"{name}: şerit ortada değil ya da taşıyor {d}");
            var scroll = Drawer.Q<ScrollView>();
            if (scroll.horizontalScroller.resolvedStyle.display != DisplayStyle.None && scroll.contentContainer.layout.width <= scroll.contentViewport.layout.width + 1) Problems.Add($"{name}: kartlar sığdığı halde kaydırma çubuğu var");
            foreach (var l in Root.Query<Label>(className: "card-fx").ToList())
                if (l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > l.layout.width + (l.ClassListContains("gist") || l.ClassListContains("burden") ? -4 : 1)) Problems.Add($"{name}: '{l.text}' karta sığmıyor");
        }

        static void Send<T>(VisualElement e) where T : PointerEventBase<T>, new()
        {
            using var ev = EventBase<T>.GetPooled();
            ev.target = e;
            e.SendEvent(ev);
        }
    }
}
