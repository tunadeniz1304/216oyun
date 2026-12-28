using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// At yarışı makinesi (#932): model yakından, kulüpte bir yarış, gece oynayanlar, seyirciler, rapor, arıza.
    /// Resimler Builds/derby_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class DerbyGallery
    {
        [MenuItem("Casino/At Yarışı Galerisi")]
        public static void Run() => PlayGallery.Run("DERBI", Walk);

        static Game G => Game.I;
        static World W => World.I;

        /// Oyunun kamerasından ayrı, yakın bir bakış. yaw: eşyanın önünden kaç derece yana.
        static void Close(string name, PlacedItem p, float size, float pitch, float yaw, float high = 1.2f, int w = 1100, int h = 1100)
        {
            var cam = new GameObject("CloseCamera").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(pitch, p.transform.eulerAngles.y + yaw, 0);
            cam.transform.position = p.transform.position + Vector3.up * high - cam.transform.forward * IsoCamera.Dist;
            cam.nearClipPlane = IsoCamera.Dist - 2.4f; // sokaktaki palmiyeler önünü kapatmasın
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(cam.gameObject);
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        static PlacedItem Put(string key, float x, float z, int colour = -1, int rot = 0)
        {
            var d = Catalog.Get(key).NewData();
            (d.x, d.z, d.rot) = (x, z, rot);
            if (colour >= 0) d.colA = colour;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{key} {x},{z}: {why}"); return null; }
            return W.Add(d);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(2).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 60000, "Test");
            G.Find<Renovation>().DoAll();
            yield return 10;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 10;
            var at = new Vector2(0, 1);
            foreach (var i in W.items.Values.Where(i => !i.def.wall && (i.Footprint.c - at).magnitude < 3).ToList()) W.Remove(i.data.id);
            yield return 5;
            var derby = Put(DerbyPack.Id, at.x, at.y);
            if (!derby) yield break;
            yield return 40;
            BuildController.I.Select(null);
            Close("derby_front", derby, 1.35f, 28, 0, .7f);
            Close("derby_side", derby, 1.45f, 34, 40, .7f);
            Close("derby_top", derby, .8f, 60, 0, .8f);
            BuildController.I.Select(derby);
            yield return 20;
            Shot("derby_panel");
            BuildController.I.Select(null);

            // ---------- F1'deki deneme ----------
            Check(Machines.Preview(DerbyPack.Id), "F1 denemesi başlamadı");
            for (int i = 0; i < 6; i++) { while (derby.Bets.HandTime is var t && (t > 100 || t < .1f + i * .5f)) yield return 1; Close("derby_run" + i, derby, .95f, 38, 0, .8f, 800, 560); }
            while (derby.Bets.HandTime < 3) yield return 1;
            Close("derby_win", derby, .95f, 38, 0, .8f);

            // ---------- gece ----------
            G.Set(Stat.Reputation, 90, "Test");
            G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Heat, 0, "Test");
            yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 20;
            var sim = G.Find<NightShift>().Sim;
            var table = sim.Plan.tables.Find(t => t.id == derby.data.id);
            foreach (var t in sim.Plan.tables.Where(t => t != table).OrderBy(t => t.seats).Skip(9)) t.seats = 0;
            int races = 0, wrong = 0, crowd = 0, sitting = 0; float before = 99;
            bool shown = false;
            var rows = new List<int>();
            sim.Played += (g, t, gain) => { if (t == table) rows.Add(t.Result); };
            IsoCamera.I.target = derby.transform.position;
            IsoCamera.I.size = 3.4f;
            while (G.Phase == Phase.Night && G.Clock < 78)
            {
                crowd = Mathf.Max(crowd, Crowd.I.all.Count(a => a && a.WatchingTable));
                int now = derby.seats.Count(s => s.user && s.user.Using);
                sitting = Mathf.Max(sitting, now);
                float t = derby.Bets.HandTime;
                if (t < before && t < 10)
                {
                    races++;
                }
                before = t;
                if (!shown && now >= 4 && t is > 1.5f and < 2 && (crowd > 1 || G.Clock > 45))
                {
                    shown = true;
                    IsoCamera.I.target = derby.transform.position;
                    IsoCamera.I.size = 3.4f;
                    yield return 2;
                    Shot("derby_night");
                    Close("derby_people", derby, 1.9f, 30, 25, .8f);
                    while (derby.Bets.HandTime < 2.7f) yield return 1;
                    Shot("derby_finish");
                }
                if (t is > 2.45f and < 3 && rows.Count > 0)
                {
                    var (a, b) = DerbyPack.Pairs[rows[^1]];
                    var visual = derby.transform.GetChild(0);
                    if (!visual.Find(DerbyRound.Lamp(a)).gameObject.activeSelf || !visual.Find(DerbyRound.Lamp(b)).gameObject.activeSelf) wrong++;
                }
                yield return 1;
            }
            Debug.Log($"DERBI yarış {races}, hesaptaki yarış {rows.Count} el, oturan en çok {sitting}, seyirci {crowd}, ampulü hesaba uymayan kare {wrong}, kazanç {table.take}, bahis {table.bets}");
            Check(races > 4, "yarış az koştu");
            Check(sitting >= 3, "makineye az kişi oturdu");
            Check(crowd > 1, "seyirci toplanmadı");
            Check(wrong == 0, "tabela hesaptan başka ikiliyi gösterdi");
            Check(shown, "gece fotoğrafı çekilemedi");
            float limit = Time.realtimeSinceStartup + 120;
            Sim.Speed = 3;
            while (G.Phase != Phase.Report && Time.realtimeSinceStartup < limit) yield return 10;
            Check(G.Report != null && G.Report.lines.Any(l => l.why == "Derby machine"), "raporda oyunun adı yok");
            yield return 60;
            Shot("derby_report");
        }
    }
}
