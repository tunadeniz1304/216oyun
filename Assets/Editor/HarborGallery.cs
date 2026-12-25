using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Çevre (#692): üç mekân dört açıdan, gündüz ve gece; dünyanın kenarı ve siyah boşluk görünüyor mu, limanda tekneler ve yayalar kıpırdıyor mu? Resimler Builds/harbor_*.png.
    public static class HarborGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Liman Galerisi")]
        public static void Run() => PlayGallery.Run("LİMAN", Walk);
        static void Shot(string name) => PlayGallery.Shot("harbor_" + name);

        static IEnumerator Enter(int tier)
        {
            GameRunner.I.StartNew(); yield return 5;
            if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
            yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Core.seed = 692; G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test");
            if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
            else { var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d); var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.data.items[^1].id); }
            G.Find<Events>().Data.waiting.Clear(); yield return 30;
        }

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                for (var e = Enter(tier); e.MoveNext();) yield return e.Current;
                Hud.I.SetSpeed(1);
                for (var e = Round(tier + "_day"); e.MoveNext();) yield return e.Current;
                if (tier == 1)
                {
                    float left = -World.I.data.room.w / 2, front = -World.I.data.room.d / 2;
                    for (var e = Near("day_quay", left - 7, -2, 6); e.MoveNext();) yield return e.Current;
                    for (var e = Near("day_pier", left + 4, front - 4, 5); e.MoveNext();) yield return e.Current;
                    float back = World.I.data.room.d / 2;
                    for (var e = Near("day_dock", 4, back + 13, 7); e.MoveNext();) yield return e.Current;
                    Street.I.Clear(); foreach (var p in G.Systems.OfType<Patrol>()) Check(p.Here, "devriye limanda değil");
                    float wait = 0; while (!Street.I.Busy && wait < 40) { wait += Sim.Dt; yield return 1; }
                    Check(Street.I.Busy && !Street.I.Police, "gündüz yoldan araba geçmiyor"); yield return 40; Shot("day_car");
                }
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 260;
                for (var e = Round(tier + "_night"); e.MoveNext();) yield return e.Current;
                if (tier == 1)
                {
                    float left = -World.I.data.room.w / 2, front = -World.I.data.room.d / 2;
                    for (var e = Near("night_quay", left - 7, -2, 6); e.MoveNext();) yield return e.Current;
                    for (var e = Near("night_pier", left + 4, front - 4, 5); e.MoveNext();) yield return e.Current;
                }
                G.SkipNight(); yield return 30; GameRunner.I.ToMenu(); yield return 5;
            }
        }

        /// Dört açı: önce olağan bakış, sonra kamera en uzakta.
        static IEnumerator Round(string name)
        {
            for (int i = 0; i < 4; i++)
            {
                IsoCamera.I.Frame(); yield return 60; Shot($"{name}_turn{i}");
                IsoCamera.I.size = 24; yield return 60; Shot($"{name}_far{i}"); Edge($"{name} {i}");
                IsoCamera.I.Frame(); IsoCamera.I.Turn(1); yield return 5;
            }
        }

        /// Ekranın dört köşesindeki bakış çizgisi suyun ölçüsü içinde yere değer.
        static void Edge(string name)
        {
            var cam = IsoCamera.I.cam;
            foreach (var c in new[] { Vector2.zero, Vector2.up, Vector2.right, Vector2.one })
            {
                var ray = cam.ViewportPointToRay(c); var p = ray.origin + ray.direction * ((-.62f - ray.origin.y) / ray.direction.y);
                Check(Mathf.Abs(p.x) < SurroundingShapes.Sea && Mathf.Abs(p.z) < SurroundingShapes.Sea, $"{name}: ekranın köşesi suyun dışında {p}");
            }
        }

        static IEnumerator Near(string name, float x, float z, float size)
        {
            IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; Root.visible = false; yield return 70;
            var life = Object.FindAnyObjectByType<StreetLife>(); Check(life, "limanda hareket yok"); if (!life) yield break;
            var was = life.Places().ToArray(); Shot(name + "_0");
            for (float t = 0; t < 1.6f; t += Sim.Dt) yield return 1;
            int moved = was.Zip(life.Places(), (a, b) => (a - b).magnitude > .1f).Count(m => m);
            Debug.Log($"LİMAN {name}: {life.Boats} tekne, {life.Gulls} martı, {moved}/{was.Length} parça yer değiştirdi"); Check(moved >= StreetLife.Walkers, name + ": kıpırdamıyor"); Shot(name + "_1"); Root.visible = true;
        }
    }
}
