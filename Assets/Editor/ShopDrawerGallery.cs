using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dükkân şeridinin Close düğmesi, zemin fırçasının canlı önizlemesi ve kartın üstüne gelince çıkan "Best free spot" (#776).
    /// Resimler Builds/drawer_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class ShopDrawerGallery
    {
        [MenuItem("Casino/Dükkân Şeridi Galerisi")]
        public static void Run() => PlayGallery.Run("SERIT", Walk);

        const int Quiet = 40;
        static Game G => Game.I;
        static VisualElement Drawer => Root.Q(className: "drawer");
        static VisualElement Shut => Root.Q(className: "drawer-close");
        static VisualElement Card(string key) => Root.Query(className: "card").ToList().Find(c => (string)c.userData == key);
        static VisualElement Tab(string name) => Hud.I.TabOf(name);
        static Ray At(Vector3 p) { var c = IsoCamera.I.cam; return c.ScreenPointToRay(c.WorldToScreenPoint(p)); }
        static void Send<T>(VisualElement e) where T : PointerEventBase<T>, new() { using var ev = EventBase<T>.GetPooled(); ev.target = e; e.SendEvent(ev); }

        /// Düğme şeridin sağ üst köşesinde, sekmelerin ve ilk gece notunun dışında mı?
        static void Head(string name)
        {
            Shot("drawer_" + name);
            var (b, d) = (Shut.worldBound, Drawer.worldBound);
            Check(b.width > 30 && b.xMax <= d.xMax && b.yMin >= d.yMin && d.xMax - b.xMax < 30 && b.yMin - d.yMin < 30, $"{name}: Close sağ üstte değil {b}, şerit {d}");
            foreach (var t in Drawer.Query(className: "tab").ToList()) if (t.resolvedStyle.display != DisplayStyle.None && t.worldBound.Overlaps(b)) Problems.Add($"{name}: Close sekmenin üstünde: {t.tooltip}");
            if (Root.Q(className: "fn-note-text")?.parent is { } note && note.resolvedStyle.display != DisplayStyle.None && note.worldBound.Overlaps(b)) Problems.Add($"{name}: not Close'un üstünde");
            foreach (var c in Root.Query(className: "card").ToList())
            {
                float low = c.Children().Where(x => x.resolvedStyle.position == Position.Relative).Max(x => x.worldBound.yMax);
                if (low > c.worldBound.yMax + .5f) Problems.Add($"{name}: {c.userData} kartının yazısı taşıyor");
            }
            Debug.Log($"SERIT {name}: şerit {d.width:0}x{d.height:0}, ekranın yüzde {100 * d.height / Root.worldBound.height:0}'i");
        }

        static IEnumerator Walk()
        {
            var before = Settings.Text;
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return Quiet;
            Head("first_night");
            Check(Hud.I.DrawerOpen, "şerit açık başlamadı");
            Click(Shut); yield return Quiet;
            Check(!Hud.I.DrawerOpen && Drawer.resolvedStyle.display == DisplayStyle.None, "Close şeridi kapatmadı");
            Shot("drawer_closed");
            Click(Root.Q(className: "bl").Q(className: "btn")); yield return Quiet;
            Check(Hud.I.DrawerOpen, "Items yeniden açmadı");

            G.Find<FirstNight>().Again(false);
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Set(Stat.Cash, 60000, "Test"); yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı"); G.Find<Events>().Data.waiting.Clear(); BuildController.I.Select(null); yield return Quiet;
            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
                foreach (var text in new[] { TextSize.Large, TextSize.Normal })
                {
                    Size(w, h); Settings.Text = text; yield return Quiet;
                    Head($"{w}_{text}");
                }

            // ---------- dükkân kartı değerleri: simge ve ipucu (#904) ----------
            Click(Tab(Catalog.Get("plant").cat)); yield return 10;
            var plant = Card("plant");
            var fx = plant?.Q<Label>(className: "card-fx");
            Check(fx != null && fx.tooltip?.StartsWith("Appeal +") == true, "bitki kartında Appeal ipucu yok: " + fx?.tooltip);
            var fxIcon = plant != null ? plant.Query<Icon>().ToList().FirstOrDefault() : null;
            Check(fxIcon != null && fxIcon.Kind != Ico.Star, "Appeal hâlâ yıldız");
            if (fx != null)
            {
                Check(HoverStep.On(fx), "bitki değerine fare değmedi"); yield return 8;
                Check(TycoonHud.I.ShownTip == fx.tooltip, "dükkân ipucu çıkmadı: " + TycoonHud.I.ShownTip);
                Shot("drawer_tip_appeal");
                HoverStep.Off(); yield return 5;
                Check(TycoonHud.I.ShownTip == null, "fare çekilince ipucu kaldı");
            }
            Click(Tab(Catalog.Get("stool").cat)); yield return 10;
            var stool = Card("stool");
            Check(stool?.Q<Label>(className: "card-fx")?.tooltip == "Comfort +1", "taburede Comfort ipucu yok");
            Check(stool?.Q<Label>(className: "card-unit")?.tooltip == "1 seat", "taburede oturacak yer ipucu yok");
            var stoolIcon = stool != null ? stool.Query<Icon>().ToList().FirstOrDefault() : null;
            Check(stoolIcon?.Kind == Ico.Heart, "Comfort kalp değil");

            // ---------- en iyi boş yer ----------
            foreach (var key in new[] { "sofa", "aircon", "camera" })
            {
                Click(Tab(Catalog.Get(key).cat)); yield return 10;
                Send<PointerEnterEvent>(Card(key)); yield return 10;
                Shot("drawer_spot_" + key);
                var tag = Root.Q(className: "spot-tag");
                Check(ZoneView.Best != null && tag.resolvedStyle.display != DisplayStyle.None && tag.worldBound.width > 60, key + ": boş yer yazısı yok");
                if (ZoneView.Best is { } p)
                {
                    var sp = IsoCamera.I.cam.WorldToScreenPoint(p); var at = RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(sp.x, Screen.height - sp.y));
                    float far = Vector2.Distance(at, new Vector2(tag.worldBound.center.x, tag.worldBound.yMax));
                    Debug.Log($"SERIT {key}: yazı yerinden {far:0} birim uzakta");
                    Check(far < 40, $"{key}: yazı yerinden {far:0} uzakta");
                    if (Root.Q(className: "card-tip") is { } tip) Check(!tip.worldBound.Overlaps(tag.worldBound), key + ": yazı ayrıntı kutusunun üstünde");
                }
                Send<PointerLeaveEvent>(Card(key)); yield return 5;
                Check(ZoneView.Best == null && tag.resolvedStyle.display == DisplayStyle.None, key + ": fare gidince yazı kaldı");
            }

            // ---------- zemin önizlemesi ----------
            Vector3 a = new(-1.6f, 0, -2.4f), b = new(1.6f, 0, .4f);
            foreach (var floor in new[] { 5, 1, 4 })
            {
                Click(Tab("Floors")); yield return 5;
                Click(Card("floor:" + floor)); yield return Quiet;
                BuildController.I.enabled = false; // fare yok: yerini burası verir
                Decorating.Aim(At(a), false, true, true); Decorating.Aim(At(b), false, false, true); yield return 2;
                var look = GameObject.Find("FloorSample");
                Check(look && look.activeInHierarchy, $"zemin {floor}: önizleme yok");
                Shot($"drawer_floor_{floor}_before");
                if (floor == 4) { G.Set(Stat.Cash, 5, "Test"); Decorating.Aim(At(b), false, false, true); yield return 2; Shot("drawer_floor_poor"); G.Set(Stat.Cash, 60000, "Test"); }
                int cash = G.Cash;
                Decorating.Aim(At(b), false, false, false); Decorating.Aim(new Ray(Vector3.up, Vector3.up), false, false, false); yield return 5;
                Check(G.Cash < cash && !GameObject.Find("FloorSample"), $"zemin {floor}: alınmadı ya da önizleme kaldı");
                Shot($"drawer_floor_{floor}_after");
                BuildController.I.enabled = true; Decorating.Stop(); Hud.I.ClosePanels(); yield return 3;
            }

            // ---------- Serbest Mod değişmedi ----------
            GameRunner.I.ToMenu(); yield return Quiet;
            GameRunner.I.OpenFree(); yield return Quiet;
            Check(Shut.resolvedStyle.display == DisplayStyle.None, "Serbest Mod'da Close düğmesi var");
            Shot("drawer_free");
            Settings.Text = before;
        }
    }
}
