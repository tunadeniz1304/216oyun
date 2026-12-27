using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kilitli odalar ve personel puanları (#777). Resimler Builds/lock_*.png.
    public static class LockGallery
    {
        [MenuItem("Casino/Kilit Galerisi")]
        public static void Run() => PlayGallery.Run("KILIT", Walk);

        static IEnumerator Walk()
        {
            CheckText = true;
            var before = Settings.Text;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor);
            yield return 10;
            var g = Game.I;
            g.Set(Stat.Cash, 90000, "Test");
            Check(g.MoveIn(VenueDefs.Of(3).Make(), 0), "kumarhane açılmadı");
            yield return 10;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            g.Find<FirstNight>().Again(false);
            g.Find<FirstNight>().EndTour();
            var staff = g.Find<Staff>();
            int k = 0;
            foreach (var r in new[] { Role.Guard, Role.Janitor, Role.Waiter, Role.Dealer }) { var w = staff.ForceHire(r); (w.skill, w.loyalty) = (1 + k, 1 + k++); }
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = size;
                foreach (var (w, h) in new[] { (1280, 720), (1024, 768) })
                {
                    Size(w, h);
                    foreach (var window in new[] { "Rooms", "Staff" })
                    {
                        TycoonHud.I.Press(window);
                        yield return 15;
                        if (window == "Rooms")
                        {
                            var locked = Root.Query(className: "locked").ToList().Where(e => e.ClassListContains("rooms-card") || e.ClassListContains("rooms-wider")).ToList();
                            Check(locked.Count > 0, "kilitli oda yok");
                            Check(locked.All(e => e.Q<Icon>("lock") != null), "kilit rozeti eksik");
                            PlayGallery.Shot($"lock_{window}_{w}_{size}");
                            var list = Root.Q(className: "rooms-window").Q<ScrollView>();
                            list.scrollOffset = new Vector2(0, list.verticalScroller.highValue); yield return 6;
                            PlayGallery.Shot($"lock_{window}_{w}_{size}_end");
                        }
                        else PlayGallery.Shot($"lock_{window}_{w}_{size}");
                        TycoonHud.I.CloseWindow(); yield return 4;
                    }
                }
            }
            var hall = World.I; var venue = g.Venue; string saved = JsonUtility.ToJson(venue);
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = size; Size(1280, 720);
                TycoonHud.I.Press("Ranking"); yield return 10;
                PlayGallery.Shot($"lock_Ranking_{size}");
                for (int i = 0; i < 3; i++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    Click(Root.Query(className: "rank-hall").ToList()[i]);
                    Debug.Log($"KILIT rakip {i} {size}: {watch.ElapsedMilliseconds} ms");
                    yield return 10;
                    PlayGallery.Shot($"lock_Rival{i}_{size}");
                    Check(World.I == hall && g.Venue == venue && JsonUtility.ToJson(g.Venue) == saved, "bizim mekân değişti");
                    Check(!GameObject.Find("RivalHall"), "rakip salon sahnede kaldı");
                    Click(Root.Q(className: "rank-next")); yield return 6;
                }
                TycoonHud.I.CloseWindow(); yield return 4;
            }
            Settings.Text = before;
        }
    }
}
