using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oda penceresi ve uzak iki odanın yer değişimi (#732). Resimler Builds/roomwin_*.png.
    public static class RoomWindowGallery
    {
        [MenuItem("Casino/Oda Penceresi Galerisi")]
        public static void Run() => PlayGallery.Run("ODAPENCERE", Walk);

        static void Picture(string file)
        {
            var window = Root.Q(className: "rooms-window");
            if (window == null) { Check(false, file + ": pencere yok"); return; }
            Rect screen = Root.worldBound;
            void Inside(VisualElement e)
            {
                Rect r = e.worldBound;
                Check(r.width > 0 && r.height > 0 && r.xMin >= screen.xMin - 1 && r.xMax <= screen.xMax + 1
                    && r.yMin >= screen.yMin - 1 && r.yMax <= screen.yMax + 1, $"{file}: {e.name} ekrandan taşıyor {r} / {screen}");
            }
            Inside(window);
            Inside(window.Q(className: "rooms-plan"));
            Inside(window.Q(className: "x"));
            Check(!window.worldBound.Overlaps(Hud.I.ToastBox), file + ": uyarı pencereyi kapatıyor");
            var scroll = window.Q<ScrollView>();
            Rect view = scroll.contentViewport.worldBound;
            Inside(scroll.verticalScroller);
            foreach (var b in window.Query(className: "btn").ToList())
            {
                if (b.resolvedStyle.display == DisplayStyle.None || !b.visible) continue;
                if (scroll.contentContainer.Contains(b))
                {
                    Check(b.worldBound.xMin >= view.xMin - 1 && b.worldBound.xMax <= view.xMax + 1, $"{file}: düğme yana taşıyor {b.worldBound}");
                    if (!view.Overlaps(b.worldBound)) continue;
                }
                Inside(b);
            }
            PlayGallery.Shot(file);
        }

        /// Planda odanın üstünde bir nokta (pencere değil panel koordinatı).
        static Vector2 On(VisualElement plan, RoomKind room)
        {
            var box = plan.contentRect; var sum = Vector2.zero; int n = 0;
            for (float y = 2; y < box.height; y += 4)
                for (float x = 2; x < box.width; x += 4)
                    if (Rooms.PlanHit(Game.I.Venue.hall, Rooms.OnSale, box, new Vector2(x, y)) == room) { sum += new Vector2(x, y); n++; }
            Check(n > 0, room + " planda bulunamadı");
            return plan.LocalToWorld(sum / Mathf.Max(1, n));
        }
        static void Mouse(VisualElement plan, EventType type, Vector2 at)
        {
            var raw = new Event { type = type, mousePosition = at, button = 0 };
            using EventBase e = type switch
            {
                EventType.MouseDown => PointerDownEvent.GetPooled(raw),
                EventType.MouseUp => PointerUpEvent.GetPooled(raw),
                _ => PointerMoveEvent.GetPooled(raw),
            };
            e.target = plan; plan.SendEvent(e);
        }
        static string Order() => string.Join(" ", RoomOrder.Sorted(Game.I.Venue.hall).Select(z => z.room));

        static IEnumerator Walk()
        {
            var before = Settings.Text;
            CheckText = true;
            yield return 10;
            try
            {
                foreach (int tier in new[] { 2, 3 })
                {
                    GameRunner.I.StartNew(); yield return 5;
                    var g = Game.I;
                    Check(g.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
                    IntroStage.I.End();
                    g.Find<FirstNight>().Again(false);
                    g.Set(Stat.Cash, 900000, "Test");
                    g.Find<Renovation>().DoAll(); yield return 5;
                    var rooms = g.Find<Rooms>();
                    foreach (var k in new[] { RoomKind.Bar, RoomKind.Stage, RoomKind.Toilet, RoomKind.Vip })
                    {
                        if (tier == 2 && k == RoomKind.Stage) continue;
                        Check(rooms.Buy(Rooms.Def(k), Rooms.Sizes(k)[0]), $"{tier}: {k} alınamadı");
                    }
                    yield return 10;
                    TycoonHud.I.Press("Rooms");
                    foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (1024, 768), (1600, 1200) })
                    {
                        PlayGallery.Size(w, h);
                        foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                        {
                            Settings.Text = size;
                            Hud.I.Toast("Rooms are ready", true);
                            yield return 15;
                            Picture($"roomwin_{tier}_{w}x{h}_{size}");
                        }
                    }
                    if (tier == 3)
                    {
                        var bar = Root.Query(className: "rooms-card").ToList()
                            .Find(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(RoomKind.Bar).name);
                        Check(bar.Q(className: "rooms-near") == null && bar.Q<Label>(className: "rooms-step-name").text == $"Level 1 of 3. Next: {Rooms.NextStep(RoomKind.Bar).name}", "Unexpected bar upgrade");
                        Click(bar); yield return 4;
                        Picture("roomwin_selected");
                        Click(Root.Q(className: "rooms-pick")); yield return 4;
                        Picture("roomwin_targets");
                        // Swap with... sonra VIP'e tıkla
                        var plan = Root.Q(className: "rooms-plan"); string was = Order();
                        Mouse(plan, EventType.MouseDown, On(plan, RoomKind.Vip)); Mouse(plan, EventType.MouseUp, On(plan, RoomKind.Vip)); yield return 4;
                        Check(Order() == "Vip Stage Toilet Bar", $"tıklayınca yer değişmedi: {was} > {Order()}");
                        // sürükleyip bırak: eski yerine döner
                        plan = Root.Q(className: "rooms-plan");
                        Mouse(plan, EventType.MouseDown, On(plan, RoomKind.Bar)); yield return 2;
                        Mouse(plan, EventType.MouseMove, On(plan, RoomKind.Toilet)); yield return 2;
                        Mouse(plan, EventType.MouseMove, On(plan, RoomKind.Vip)); yield return 4;
                        Picture("roomwin_drag");
                        Check(Root.Query<Label>().ToList().Any(l => l.text == "Drinks +10%, VIP guests -1"), "sürüklerken sonuç yazmıyor");
                        Mouse(plan, EventType.MouseUp, On(plan, RoomKind.Vip)); yield return 4;
                        Check(Order() == was, $"sürükleyince yer değişmedi: {was} > {Order()}");
                        // boşa bırakınca hiçbir şey değişmez
                        plan = Root.Q(className: "rooms-plan");
                        Mouse(plan, EventType.MouseDown, On(plan, RoomKind.Bar)); Mouse(plan, EventType.MouseMove, On(plan, RoomKind.Vip));
                        Mouse(plan, EventType.MouseUp, plan.LocalToWorld(new Vector2(plan.contentRect.center.x, 30))); yield return 4;
                        Check(Order() == was, "boşa bırakınca yer değişti: " + Order());
                    }
                    TycoonHud.I.CloseWindow();
                }
            }
            finally { Settings.Text = before; }
        }
    }
}
