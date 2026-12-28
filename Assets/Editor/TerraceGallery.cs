using System;
using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Teras (#1006): iki mekânda açık havada ve yağmurda, F1'in çağırdığı yoldan. Resimler Builds/terrace_*.png.
    public static class TerraceGallery
    {
        [MenuItem("Casino/Teras Galerisi")]
        public static void Run() => PlayGallery.Run("TERAS", Walk);

        static Game G => Game.I;
        static RoomZone Zone => World.I.data.rooms.First(z => z.Is(RoomKind.Terrace));

        /// Oyunun kamerasından ayrı, yakın bir bakış.
        static void Close(string name, Vector3 at, float size, float yaw, float pitch = 30)
        {
            var cam = new GameObject("CloseCamera").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.position = at - cam.transform.forward * IsoCamera.Dist;
            var rt = new RenderTexture(1280, 800, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(cam.gameObject);
            Object.Destroy(rt);
            Object.Destroy(tex);
        }
        static int Outside => Crowd.I.all.Count(a => a && Rooms.At(a.Pos2) == RoomKind.Terrace);

        static void Put(string type, float x, float z, float rot)
        {
            var r = HallPlan.Of(Zone);
            var d = Catalog.Get(type).NewData();
            (d.x, d.z, d.rot) = (r.xMin + x, r.yMin + z, rot);
            Check(World.I.CanPlace(d, out var why), $"{type} terasa konamadı: {why}");
            World.I.Add(d);
        }

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                Rain.Force = Sky.Clear;
                GameRunner.I.StartNew(); yield return 10;
                G.Find<Moving>().Jump(tier); yield return 5; IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Set(Stat.Cash, 300000, "Test"); yield return 10;
                Check(G.Find<Rooms>().OpenFree(RoomKind.Terrace), "teras açılmadı"); yield return 5;
                Put("plant", .35f, 2.6f, 0);
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                yield return 20;
                G.Find<Events>().Data.waiting.Clear();
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; yield return 200;
                var sim = G.Find<NightShift>().Sim; var visits = G.Find<RoomVisits>();
                var at = new Vector3(HallPlan.Of(Zone).center.x, .7f, HallPlan.Of(Zone).center.y);
                float until = Time.realtimeSinceStartup + 75; int most = 0; bool shot = false;
                while (Time.realtimeSinceStartup < until && G.Phase == Phase.Night)
                {
                    if (G.Find<Events>().Card != null) { G.Find<Events>().Data.waiting.Clear(); G.Find<Events>().Continue(); }
                    sim.HurryAir();
                    int now = Crowd.I.all.Count(a => a && Rooms.At(a.Pos2) == RoomKind.Terrace && a.StateName == "Think"); most = Mathf.Max(most, now);
                    if (now >= 2 && !shot)
                    {
                        shot = true;
                        Close($"terrace_{tier}_near", at, 2.4f, 45); Close($"terrace_{tier}_wide", at, 6.5f, 45);
                        break;
                    }
                    yield return 1;
                }
                Debug.Log($"TERAS {tier}: {sim.AirVisits} kişi çıktı, aynı anda en çok {most}, sayılan uğrama {visits.Count(RoomKind.Terrace)}, ortalama keyif {sim.Mood:0}");
                Check(shot, $"{tier}. mekânda iki kişi birlikte dışarı çıkmadı");

                // oyunun kendi kamerası arkaya döner: terasın ötesinde çarşı ya da deniz
                IsoCamera.I.Turn(1); IsoCamera.I.Turn(1); yield return 60;
                IsoCamera.I.target = new Vector3(at.x, 0, at.z - 1.5f); IsoCamera.I.size = 5; yield return 60;
                Shot($"terrace_{tier}_back");
                IsoCamera.I.Turn(1); IsoCamera.I.Turn(1); yield return 30;

                // yağmur başlar: içeridekiler çıkar, yenisi gelmez
                Rain.Force = Sky.Rain; until = Time.realtimeSinceStartup + 25;
                while (Time.realtimeSinceStartup < until && Outside > 0) yield return 1;
                yield return 60;
                Check(Outside == 0, $"yağmurda terasta {Outside} kişi var"); Check(!sim.HurryAir() || sim.Plan.air == 0, "yağmurda biri çıktı");
                Check(Object.FindAnyObjectByType<TerraceChain>().Shut, "zincir takılmadı");
                Close($"terrace_{tier}_rain", at, 2.4f, 45);
                Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
            }
            Rain.Force = null;
        }
    }
}
