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

        /// Kategoriler, seçim ve sağ panel değişirken çekmece, düğmeleri ve ✕ kıpırdamıyor mu (#1211)?
        static IEnumerator Still(string name)
        {
            string Place() => string.Join(" ", new[] { Drawer, Drawer.Q(className: "card-scroll"), Shut }.Concat(Drawer.Query(className: "tab").ToList().Where(t => t.resolvedStyle.display != DisplayStyle.None)).Select(e => $"{e.worldBound.x:0},{e.worldBound.y:0},{e.worldBound.width:0},{e.worldBound.height:0}"));
            var cards = Drawer.Q<ScrollView>(className: "card-scroll");
            string first = null;
            void Same(string step)
            {
                first ??= Place();
                Check(Place() == first, $"{name}, {step}: çekmece oynadı\n{first}\n{Place()}");
                var tall = Root.Query(className: "card").ToList().Select(c => Mathf.Round(c.worldBound.height)).Distinct().ToList();
                Check(tall.Count == 1, $"{name}, {step}: kartların boyu farklı: {string.Join(" ", tall)}");
                foreach (var c in Root.Query(className: "card").ToList())
                    if (c.Children().Where(x => x.resolvedStyle.position == Position.Relative).Max(x => x.worldBound.yMax) > c.worldBound.yMax + .5f) Problems.Add($"{name}, {step}: {c.userData} kartının yazısı taşıyor");
                Shot($"drawer_still_{name}_{step}");
            }
            foreach (var (group, _, sections) in Hud.DrawerGroups)
            {
                if (Tab(sections[0]).resolvedStyle.display == DisplayStyle.None) continue;
                Click(Tab(sections[0])); yield return 10;
                Check(cards.scrollOffset.x == 0, $"{name}, {group}: kartlar baştan başlamadı");
                Same(group.Split(' ')[0]);
                cards.scrollOffset = new Vector2(400, 0); yield return 2;
            }
            Click(Card("floor:5")); yield return 10; Same("paint");
            Decorating.Stop(); Hud.I.ClosePanels(); yield return 5;
            if (World.I.items.Values.FirstOrDefault(p => p.data.type == "roulette") is { } table)
            {
                int cash = G.Cash; G.Set(Stat.Cash, 5, "Test");
                BuildController.I.Select(table); yield return 15; Same("item");
                var side = Root.Q(className: "side");
                Check(Hud.I.SideOpen && !side.worldBound.Overlaps(Drawer.worldBound), $"{name}: sağ panel çekmeceye biniyor {side.worldBound} {Drawer.worldBound}");
                BuildController.I.Select(null); G.Set(Stat.Cash, cash, "Test"); yield return 5;
            }
            Click(Tab(Catalog.Categories[0])); yield return 10;
        }

        static IEnumerator Walk()
        {
            var before = Settings.Text;
            GameRunner.I.StartNew(); yield return 10;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return Quiet;
            Head("first_night");
            for (var e = Still("first_night"); e.MoveNext();) yield return e.Current;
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
                    for (var e = Still($"{w}_{text}"); e.MoveNext();) yield return e.Current;
                }
            Size(1024, 768); Settings.Text = TextSize.Large; yield return Quiet;
            for (var e = Still("1024_Large"); e.MoveNext();) yield return e.Current;
            Settings.Text = TextSize.Normal; yield return Quiet;
            for (var e = Still("1024_Normal"); e.MoveNext();) yield return e.Current;
            Size(1920, 1080); yield return Quiet;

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
