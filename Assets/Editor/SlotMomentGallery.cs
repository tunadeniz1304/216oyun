using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Slot anları (#927): ağırlaşan üçüncü makara ve sıfıra inen ikramiye tabelası. Resimler Builds/moment_*.png.
    public static class SlotMomentGallery
    {
        [MenuItem("Casino/Slot Anları Galerisi")]
        public static void Run() => PlayGallery.Run("SLOT", Walk);

        static Game G => Game.I;
        static BigPot Pot => G.Find<BigPot>();
        static Transform Board => World.I.transform.Find("Jackpot");

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); ClubVenue.Furnish(G); yield return 30;
            (Pot.Data.amount, Pot.Data.tonight) = (18000, true); yield return 5;
            Check(Board, "tabela yok"); if (!Board) yield break;
            G.OpenNight();
            while (G.Clock < 12) yield return 1;

            // ekran, bir misafirin oynadığı makineden yakın
            var row = World.I.items.Values.First(p => p.data.type == "slot");
            Root.style.display = DisplayStyle.None;
            var screen = row.Screens[0];
            var close = new SlotRound { stops = new[] { 2, 2, 4 } };
            var usual = new SlotRound { stops = new[] { 2, 3, 4 } };
            foreach (var (r, name) in new[] { (close, "near"), (usual, "usual") })
            {
                screen.On = false; screen.On = true; screen.Play(r);
                float start = G.Clock, told = 0;
                while (G.Clock < start + 2.4f) { if (told == 0 && screen.Round == r && screen.Told) told = screen.Age; yield return 1; if (screen.Round != r) break; }
                Debug.Log($"SLOT {name}: sonuç {told:0.00} sn");
                Check(Mathf.Abs(told - ScreenArt.End(r)) < .1f, $"{name}: {told}");
            }
            for (int i = 0; i < 6; i++) Reels(close, .6f + i * .19f, "moment_reel_" + i);

            // ikramiye
            var at = Board.position; var f = IsoCamera.I.cam.transform.forward; at -= f * (at.y / f.y);
            (IsoCamera.I.target, IsoCamera.I.size) = (at, 2.6f); yield return 40;
            Shot("moment_sign_full"); yield return 1;
            float until = PotNumbers.Latest + 8; int last = Pot.Shown, steps = 0, shot = 0; float fell = 0, zero = 0, quiet = 1;
            var sim = G.Find<NightShift>().Sim; float next = 0;
            while (Pot.Data.tonight && G.Clock < until && G.Phase == Phase.Night)
            {
                // slotlar boş kalırsa ikramiye düşmez
                if (G.Clock > next && !sim.Plan.tables.Exists(t => t.type == "slot" && t.players.Count > 0)) { next = G.Clock + 4; sim.Bring(GuestType.Local, 4); }
                yield return 1;
            }
            Check(!Pot.Data.tonight, $"ikramiye düşmedi: {G.Phase}, {G.Clock:0}. saniye"); if (Pot.Data.tonight) { Root.style.display = DisplayStyle.Flex; yield break; } fell = G.Clock;
            while (G.Clock < fell + 1.2f)
            {
                quiet = Mathf.Min(quiet, Pot.Hush);
                if (Pot.Shown != last) { steps++; Check(Pot.Shown < last, "sayı arttı"); last = Pot.Shown; if (last == 0) zero = G.Clock - fell; if (shot < 7) { yield return 1; Shot("moment_sign_" + shot++); } }
                yield return 1;
            }
            Debug.Log($"SLOT tabela: {steps} adım, sıfıra {zero:0.00} sn, slot sesi {quiet:0.00}");
            Check(last == 0 && Pot.Shown == 0, "sıfıra inmedi: " + last); Check(quiet == HallCheer.BreathHum, "ses " + quiet);
            if (Object.FindAnyObjectByType<JackpotLamp>() is { } lamp)
            {
                Debug.Log($"SLOT kazanan makine: {lamp.transform.localPosition.x}, düşüşten {G.Clock - fell:0.0} sn sonra");
                (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(lamp.transform.position.x, 0, lamp.transform.position.z), 3.2f); yield return 12;
                // lamba yavaşça yanıp söner: en parlak anı
                var light = lamp.GetComponent<Light>(); float best = 0;
                for (float t = 0; t < 1.2f && lamp; t += Time.unscaledDeltaTime) { if (light.intensity > best) { best = light.intensity; Shot("moment_winner"); } yield return 1; }
                Debug.Log("SLOT lamba " + best);
            }
            else Check(false, "kazanan makine parlamadı");
            Root.style.display = DisplayStyle.Flex;
            while (G.Clock < fell + 8 && G.Phase == Phase.Night) yield return 1;
            Check(Pot.Hush == 1, "slot sesi geri gelmedi");
        }

        /// Makaranın o anki resmi, yalnız ekran.
        static void Reels(SlotRound r, float t, string file)
        {
            const int far = 900;
            var frame = ScreenArt.Frame("slot"); var canvas = new ScreenCanvas(frame); var mesh = new Mesh();
            ScreenArt.Draw(canvas, "slot", r, t); canvas.Into(mesh);
            var g = Mats.Spawn("Reels", mesh, new[] { (int)Sub.Glow }, null, new Vector3(far, 0, far), false); g.layer = 0;
            var cam = new GameObject("ReelCam").AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = frame.h * .54f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            (cam.nearClipPlane, cam.farClipPlane) = (.01f, 5);
            cam.transform.SetPositionAndRotation(g.transform.position + frame.at + frame.Out * 1.5f, frame.Rot);
            var target = new RenderTexture(360, 330, 24); cam.targetTexture = target; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = target; var tex = new Texture2D(360, 330, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 360, 330), 0, 0); RenderTexture.active = old;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Builds", file + ".png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); cam.targetTexture = null; Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(target); Object.DestroyImmediate(g); Object.DestroyImmediate(mesh);
        }
    }
}
