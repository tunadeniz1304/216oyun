using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Nehir gemisi (#826): dört yönden, gündüz ve gece, en yakından. Resimler Builds/boat_*.png.
    public static class RiverBoatGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Nehir Gemisi Galerisi")]
        public static void Run() => PlayGallery.Run("GEMI", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); BuildController.I.Select(null); yield return 20;
            RiverBoat.Show(); yield return 40; Shot("boat_day"); yield return 3;
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return 60; if (i < 3) Shot("boat_day" + (i + 1)); yield return 3; }
            RiverBoat.Hide(); yield return 5;
            World.I.Add(Catalog.Get("hilo").NewData()); G.Find<Staff>().Assign(G.Find<Staff>().All[0], World.I.data.items[^1].id); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 90; RiverBoat.Show(); yield return 60;
            for (int i = 0; i < 4; i++)
            {
                yield return 60; Shot("boat_night" + i); yield return 3; IsoCamera.I.Turn(1);
            }
            yield return 60;
            Close("boat_wheel", new Vector3(10.2f, .4f, -4.5f), new Vector3(-3.5f, 3.2f, -9));
            Close("boat_bow", new Vector3(-11, .3f, 0), new Vector3(-6.5f, 4, -7));
            Close("boat_water", new Vector3(-12, -.8f, -2.5f), new Vector3(-6, 3.4f, -8));
            Close("boat_salon", new Vector3(-1.5f, .4f, .4f), new Vector3(-6.5f, 7, -7.5f));
            Close("boat_stage", new Vector3(5.6f, .7f, .6f), new Vector3(-5, 4.2f, -5));
            Close("boat_side", new Vector3(0, .6f, 0), new Vector3(-6, 5, -30));
            yield return 3;
            RiverBoat.Hide(); yield return 20; Shot("boat_back");
            Check(!RiverBoat.I && World.I.items.Count == G.Venue.hall.items.Count, "gemiden dönünce salon eksik");
        }

        [MenuItem("Casino/Nehir Gemisi Yolculuğu Galerisi")]
        public static void Voyage() => PlayGallery.Run("YOLCULUK", Trip);

        /// Yolculuk (#838): iskeleden dönüşe on kare, dört yön, yakından kıyı. Resimler Builds/trip_*.png.
        static IEnumerator Trip()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); BuildController.I.Select(null); yield return 10;
            RiverBoat.Show(); yield return 40; Shot("trip_day"); yield return 3; RiverBoat.I.Sail(.45f); yield return 20; Shot("trip_day_way"); yield return 3; RiverBoat.Hide(); yield return 5;
            World.I.Add(Catalog.Get("hilo").NewData()); G.Find<Staff>().Assign(G.Find<Staff>().All[0], World.I.data.items[^1].id); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 90; RiverBoat.Show(); yield return 60;
            foreach (float t in new[] { 0, .08f, .14f, .2f, .3f, .4f, .44f, .5f, .6f, .75f, .9f, .97f })
            {
                RiverBoat.I.Sail(t); yield return 4; Shot($"trip_{t * 100:00}"); yield return 3;
            }
            foreach (float t in new[] { .32f, .6f }) for (int i = 0; i < 4; i++) { RiverBoat.I.Sail(t); IsoCamera.I.Turn(1); yield return 50; RiverBoat.I.Sail(t); yield return 3; if (i < 3) Shot($"trip_turn{t * 100:00}_{i}"); yield return 3; }
            RiverBoat.I.Sail(.1f); yield return 3; Close("trip_pier", new Vector3(2, 0, 9), new Vector3(-14, 9, -17));
            RiverBoat.I.Sail(.42f); yield return 3; Close("trip_bridge", new Vector3(2, 0, 14), new Vector3(-8, 11, -24)); Close("trip_wake", new Vector3(13, 0, -2), new Vector3(9, 8, -14));
            RiverBoat.I.Sail(.6f); yield return 3; Close("trip_light", new Vector3(4, 0, -14), new Vector3(-12, 9, 22));
            yield return 3; RiverBoat.Hide(); yield return 5;
        }

        static void Close(string name, Vector3 look, Vector3 from)
        {
            const int w = 960, h = 640; var cam = new GameObject("BoatCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); look += RiverBoat.Far;
            cam.orthographic = false; cam.fieldOfView = 40; cam.nearClipPlane = .2f; cam.farClipPlane = 200; cam.rect = new Rect(0, 0, 1, 1); cam.transform.position = look + from; cam.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
            System.IO.File.WriteAllBytes($"Builds/{name}.png", tex.EncodeToPNG()); cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
