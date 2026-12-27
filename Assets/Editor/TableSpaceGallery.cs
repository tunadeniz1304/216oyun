using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Masa alanı, müzik kutusunun arkası ve kasa bankosunun yanları (#782). Resimler Builds/space_*.png.
    public static class TableSpaceGallery
    {
        const int Settle = 45;

        [MenuItem("Casino/Masa Alanı Galerisi")]
        public static void Run() => PlayGallery.Run("MASAYER", Walk);

        static Vector3 Ground(Vector3 at)
        {
            var f = Quaternion.Euler(IsoCamera.Pitch, IsoCamera.I.Yaw, 0) * Vector3.forward;
            return at - f * (at.y / f.y);
        }

        static int Focus(Vector3 at, float size)
        {
            IsoCamera.I.target = Ground(at);
            IsoCamera.I.size = size;
            return Settle;
        }

        static IEnumerator Walk()
        {
            yield return 10;
            GameRunner.I.StartNew();
            yield return 5;
            Check(Game.I.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Game.I.Set(Stat.Cash, 80000, "Test");
            Game.I.Find<FirstNight>().Again(false);
            Game.I.Find<FirstNight>().EndTour();
            Game.I.Find<Renovation>().DoAll();
            yield return 10;

            var w = World.I;
            Root.style.display = DisplayStyle.None;

            // 1) İki blackjack masası izin verilen en yakın mesafede (0 ve 45 derece)
            var bj1 = Catalog.Get("blackjack").NewData();
            (bj1.x, bj1.z, bj1.rot, bj1.variant) = (-2f, 0f, 0f, 1);
            var p1 = w.Add(bj1);

            var bj2 = Catalog.Get("blackjack").NewData();
            (bj2.z, bj2.rot, bj2.variant) = (0f, 0f, 1);
            float fitX = 0f;
            for (float x = -1f; x <= 6f; x += .02f) { bj2.x = x; if (w.CanPlace(bj2, out _)) { fitX = x; break; } }
            Check(fitX > 0f, "ikinci blackjack yerleştirilemedi");
            bj2.x = fitX;
            var p2 = w.Add(bj2);
            foreach (var p in new[] { p1, p2 })
                foreach (var s in p.seats)
                    Check(Agent.Reachable(s), "blackjack koltuğuna ulaşılamıyor");

            yield return Focus(new Vector3((bj1.x + bj2.x) / 2f, .4f, 0f), 2.7f);
            Shot("space_blackjack_close");

            var turned = p2.data.Clone();
            turned.rot = 45f;
            float fit45 = 0f;
            for (float x = -1f; x <= 6f; x += .02f) { turned.x = x; if (w.CanPlace(turned, out _)) { fit45 = x; break; } }
            Check(fit45 > 0f, "45 derece blackjack yerleştirilemedi");
            turned.x = fit45;
            w.Replace(turned, false);
            yield return Focus(new Vector3((bj1.x + turned.x) / 2f, .4f, 0f), 2.9f);
            Shot("space_blackjack_turned");

            w.Remove(p2.data.id);
            w.Remove(p1.data.id);

            // 2) Müzik kutusu arkadan görünüm (kamera 180 derece döner: +z arka yüz)
            var juke = Catalog.Get("jukebox").NewData();
            (juke.x, juke.z, juke.rot) = (0f, 0f, 0f);
            var pj = w.Add(juke);
            IsoCamera.I.Turn(1);
            IsoCamera.I.Turn(1);
            yield return Focus(new Vector3(0f, .75f, 0f), 1.5f);
            Shot("space_jukebox_back");
            w.Remove(pj.data.id);

            // 3) Kasa bankosu sağdan, soldan ve önden görünüm
            var desk = Catalog.Get("cashier").NewData();
            (desk.x, desk.z, desk.rot) = (0f, 0f, 0f);
            var pc = w.Add(desk);
            yield return Focus(new Vector3(0f, .85f, .1f), 2.3f);
            Shot("space_cashier_right");

            IsoCamera.I.Turn(-1);
            yield return Focus(new Vector3(0f, .85f, .1f), 2.3f);
            Shot("space_cashier_left");

            IsoCamera.I.Turn(-1);
            yield return Focus(new Vector3(0f, .85f, .1f), 2.3f);
            Shot("space_cashier_front");

            w.Remove(pc.data.id);
            Root.style.display = DisplayStyle.Flex;
        }
    }
}
