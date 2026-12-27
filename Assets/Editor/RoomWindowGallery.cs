using System.Collections;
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
                        Click(bar); yield return 4;
                        Picture("roomwin_selected");
                        Click(Root.Q(className: "rooms-pick")); yield return 4;
                        Picture("roomwin_targets");
                        Check(rooms.Swap(RoomKind.Bar, RoomKind.Vip), "uzak odalar yer değiştirmedi");
                        TycoonHud.I.CloseWindow();
                        TycoonHud.I.Press("Rooms"); yield return 12;
                        Picture("roomwin_swap");
                    }
                    TycoonHud.I.CloseWindow();
                }
            }
            finally { Settings.Text = before; }
        }
    }
}
