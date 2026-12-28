using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Boş yere basınca açılan oda kartlarının resimleri (#991): döşenmiş odalar yakından, Builds/roompic_*.png.
    /// Oyundakiler (Assets/Resources/Rooms/*.jpg) bunların 480x360'a küçültülmüşüdür. Sonunda boş yerler ve pencere çekilir (places_*.png).
    public static class RoomPictureGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Oda Resimleri Galerisi")]
        public static void Run() => PlayGallery.Run("ODARESIM", Walk);

        static void Put(string type, RoomKind room, float x, float z, float rot)
        {
            var r = Rooms.Area(room).Value;
            var d = Catalog.Get(type).NewData(); (d.x, d.z, d.rot) = (r.center.x + x, r.center.y + z, rot);
            World.I.ClampToRoom(d);
            Check(World.I.CanPlace(d, out var why), $"{type} sığmadı: {why}");
            World.I.Add(d);
        }

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                GameRunner.I.StartNew(); yield return 5;
                G.Find<Moving>().Jump(tier); IntroStage.I.End(); G.Find<FirstNight>().Again(false);
                G.Set(Stat.Cash, 200000, "Test"); yield return 10;
                Size(1280, 720); IsoCamera.I.Frame(); yield return 60;
                PlayGallery.Shot($"places_{tier}");
                var view = Object.FindFirstObjectByType<PlaceView>();
                Check(view && view.Shown.Any(), $"{tier}: boş yer görünmüyor");
                int n = 0;
                foreach (var here in Rooms.Places())
                {
                    G.Find<Rooms>().Pick(here); yield return 20;
                    var window = Root.Q(className: "rooms-pick-window");
                    Check(window != null, "pencere açılmadı");
                    if (window != null)
                    {
                        var w = window.worldBound; var screen = Root.worldBound;
                        Check(w.yMin >= 0 && w.yMax <= screen.yMax && w.xMin >= 0 && w.xMax <= screen.xMax, $"{tier}: pencere taşıyor {w} {screen}");
                        foreach (var c in window.Query(className: "rooms-pick-card").ToList())
                            foreach (var e in c.Query<VisualElement>().ToList())
                                Check(e.worldBound.xMax <= c.worldBound.xMax + 1 && e.worldBound.yMax <= c.worldBound.yMax + 1, $"{tier}: karttan taşan {e.name} {string.Join(" ", e.GetClasses())}");
                    }
                    PlayGallery.Shot($"places_{tier}_{++n}");
                    TycoonHud.I.CloseWindow(); yield return 3;
                }
                G.Find<Renovation>().DoAll(); yield return 5;
                if (tier == 1)
                {
                    G.Find<Rooms>().OpenAll(); yield return 5;
                    Put("wc", RoomKind.Toilet, 1, 0, 90);
                }
                else Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyaların hepsi sığmadı");
                if (Rooms.Has(RoomKind.Security)) Put(SecurityRoom.Desk, RoomKind.Security, 0, .4f, 0); // hazır salonda masa yok (#993)
                yield return 10;
                Check(!Rooms.Places().Any() == !view.Shown.Any(), "işaretler yenilenmedi");
                Size(800, 600);
                Root.style.display = DisplayStyle.None;
                foreach (var r in Rooms.OnSale)
                {
                    if (r.outside || Rooms.Area(r.kind) is not { } a) continue;
                    IsoCamera.I.target = new Vector3(a.center.x, .5f, a.center.y); IsoCamera.I.size = Mathf.Clamp(Mathf.Max(a.width, a.height) * .5f, 1.9f, 3.4f);
                    yield return 60; PlayGallery.Shot($"roompic_{tier}_{r.kind}");
                }
                Root.style.display = DisplayStyle.Flex;
                GameRunner.I.ToMenu(); yield return 10;
            }
            // müdür odası öteki odalarla birlikte sığmaz: boş kumarhanede tek başına
            GameRunner.I.StartNew(); yield return 5;
            G.Find<Moving>().Jump(3); IntroStage.I.End(); G.Find<FirstNight>().Again(false); yield return 10;
            Check(G.Find<Rooms>().OpenOffice(), "müdür odası açılmadı"); yield return 10;
            Size(800, 600);
            Root.style.display = DisplayStyle.None;
            if (Rooms.Area(RoomKind.Office) is { } o) { IsoCamera.I.target = new Vector3(o.center.x, .5f, o.center.y); IsoCamera.I.size = 2.2f; yield return 60; PlayGallery.Shot("roompic_3_Office"); }
            Root.style.display = DisplayStyle.Flex;
        }
    }
}
