using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Plinko duvarı (#837): model yakından, üç ahşap renginde ve oyunun açısından; gece topun düşüşü, kolu çeken müşteri ve dönüp bakanlar.
    /// Resimler Builds/plinko_*.png, film kareleri plinko_film_*.jpg. Komut satırından -quit olmadan çalıştırılır.
    public static class PlinkoGallery
    {
        [MenuItem("Casino/Plinko Galerisi")]
        public static void Run() => PlayGallery.Run("PLINKO", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static List<PlacedItem> Boards => W.items.Values.Where(p => p.data.type == PlinkoBoard.Key).ToList();

        /// Oyunun kamerasından ayrı, yakın bir bakış. yaw: tahtanın önünden kaç derece yana.
        static void Close(string name, PlacedItem p, float size, float pitch, float yaw, float high = 1.35f, int w = 1200, int h = 1200)
        {
            var cam = new GameObject("PlinkoCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.rect = new Rect(0, 0, 1, 1); cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(pitch, p.transform.eulerAngles.y + yaw, 0); cam.transform.position = p.transform.position + Vector3.up * high - cam.transform.forward * IsoCamera.Dist;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
        }

        static PlacedItem Put(float x, float z, int wood, int glow)
        {
            var d = Catalog.Get(PlinkoBoard.Key).NewData(); (d.x, d.z, d.colB, d.colA) = (x, z, wood, glow); W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{x},{z}: {why}"); return null; }
            return W.Add(d);
        }

        /// Bir topun düşüşü tek seferde çekilir, oyunun hızından etkilenmez: Builds/plinko_box<kutu>_00.jpg, saniyede 30 kare.
        static void FilmDrop(PlacedItem p, int box)
        {
            const int w = 480, h = 640; const float gap = 1 / 30f; string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            foreach (var past in Directory.GetFiles(dir, $"plinko_box{box}_*.jpg")) File.Delete(past);
            var dice = new System.Random(box * 7 + 1); int path = 0; while (new PlinkoRound { path = path }.Box != box) path = dice.Next(1 << PlinkoBoard.Rows);
            var r = new PlinkoRound { path = path, shake = (float)dice.NextDouble(), pays = MachineGames.PlinkoPays[box] }; p.Screen.On = false; p.Screen.On = true; p.Screen.Play(r);
            var cam = new GameObject("PlinkoCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.rect = new Rect(0, 0, 1, 1); cam.orthographicSize = 1.12f;
            cam.transform.rotation = Quaternion.Euler(12, p.transform.eulerAngles.y + 14, 0); cam.transform.position = p.transform.position + Vector3.up * 1.3f - cam.transform.forward * IsoCamera.Dist;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); cam.targetTexture = rt;
            for (int i = 0; i * gap < PlinkoBoard.End(r) + .5f; i++)
            {
                if (i > 0) p.Screen.Step(gap); cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(dir, $"plinko_box{box}_{i:00}.jpg"), tex.EncodeToJPG(92));
            }
            Check(Mathf.Abs(p.Screen.transform.localPosition.x - PlinkoBoard.BoxX(box)) < .001f, $"top {box}. kutuya inmedi"); Debug.Log($"PLINKO kutu {box}: yol {path}, {PlinkoBoard.Taps(r)} çarpma, {PlinkoBoard.End(r):0.00} sn");
            cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0); yield return 2; IntroStage.I.End(); G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 90000, "Test"); G.Find<Renovation>().DoAll(); yield return 10;

            // ---------- model ----------
            var a = Put(-5, 5, 1, 0); var b = Put(-2, 5, 3, 0); var c = Put(1, 5, 4, 3); yield return 60;
            if (!a || !b || !c) yield break;
            BuildController.I.Select(null);
            Close("plinko_front", b, 1.55f, 8, 0); Close("plinko_iso", b, 1.7f, IsoCamera.Pitch, 45); Close("plinko_side", b, 1.55f, 14, -38);
            Close("plinko_near", b, .62f, 12, 18, .5f); Close("plinko_back", b, 1.7f, 20, 160);
            Close("plinko_three", b, 2.2f, 18, 20, 1.25f, 1600, 900);
            foreach (var p in new[] { a, b, c })
            {
                var r = Machines.Sample(p.data, p != b, new System.Random(p == a ? 5 : 11)); p.Screen.Play(r);
            }
            yield return 60; Close("plinko_drop", b, 1.55f, 8, 0);
            // sekiz kutunun her birine düşen top: filmi ve bıraktığı iz (#1206)
            for (int box = 0; box < PlinkoBoard.Boxes; box++) { FilmDrop(b, box); yield return 1; }
            IsoCamera.I.target = new Vector3(-2, 0, 3); IsoCamera.I.size = 4; yield return 40; Shot("plinko_hall");
            BuildController.I.Select(b); yield return 20; Shot("plinko_panel"); BuildController.I.Select(null);
            W.Remove(a.data.id); W.Remove(c.data.id); yield return 5;

            // ---------- yerleştirme: kendisi duvara döner ----------
            foreach (var (x, z, rot) in new[] { (8.5f, 0f, 90f), (0f, -4.5f, 180f), (-1f, 9f, 0f) })
            {
                var d = b.data.Clone(); d.id = 0; (d.x, d.z) = (x, z); W.ClampToRoom(d);
                Check(d.rot == rot && WallBacked.WhyNot(W, d) != "Put its back to a wall", $"{x},{z}: yönü {d.rot}, {WallBacked.WhyNot(W, d)}");
            }
            W.Remove(b.data.id); yield return 2;

            // ---------- kulüpte gece ----------
            GameRunner.I.StartNew(); yield return 10;
            G.MoveIn(VenueDefs.Of(2).Make(), 0); yield return 2; IntroStage.I.End(); G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 60000, "Test"); G.Find<Renovation>().DoAll(); yield return 10;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı"); // dolu kulüp: rulet ve slotların arasında
            Check(G.Find<ItemShop>().Gift(Catalog.Get(PlinkoBoard.Key)), "dolu kulüpte duvar bulunamadı"); yield return 20; var low = Boards.Last();
            Debug.Log($"PLINKO dolu kulüpte bulduğu yer {low.data.x:0.0},{low.data.z:0.0} yön {low.data.rot}, boyu {low.transform.localScale.y}"); IsoCamera.I.target = low.transform.position; IsoCamera.I.size = 3.4f; yield return 30; Shot("plinko_low");
            W.Remove(low.data.id); // arka duvarda yer açılır, müşteri tahtaların çevresinde toplanır
            foreach (var i in W.items.Values.Where(i => i.def.wall ? i.data.host == -1 : HouseEdge.Of(i.data.type) != null && (i.data.rot == 0 && i.data.z > 4 || new Vector2(i.data.x + 6, i.data.z - 3).magnitude > 4.2f)).ToList()) W.Remove(i.data.id);
            Put(-8, 6, 4, 3); Put(-5.6f, 6, 4, 4); foreach (var p in Boards) Check(p.data.rot == 0 && p.transform.localScale.y == 1, "arka duvara konmadı"); if (Boards.Count == 0) yield break;
            yield return 20;
            foreach (var p in Boards) Debug.Log($"PLINKO yeri {p.data.x:0.0},{p.data.z:0.0} yön {p.data.rot}");
            G.Set(Stat.Reputation, 80, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Set(Stat.Heat, 0, "Test"); yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 20;
            bool filmed = false; int drops = 0, watched = 0, most = 0, left = 0, stuck = 0; float high = 0; var grips = new Dictionary<PlinkoRound, float>(); var players = new Dictionary<PlacedItem, (PlinkoRound round, Agent who)>();
            var crowd = (PlinkoCrowd)typeof(Machines).GetField("crowd", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(G.Find<Machines>());
            void Look()
            {
                if (crowd.Drops != drops) { drops = crowd.Drops; watched += crowd.Watching.Count; most = Mathf.Max(most, crowd.Watching.Count); }
                foreach (var p in Boards)
                {
                    if (p.Screen.Round is not PlinkoRound now) continue; var user = p.seats[0].user && p.seats[0].user.Using ? p.seats[0].user : null;
                    if (!players.TryGetValue(p, out var was) || was.round != now) players[p] = (now, user);
                    else if (was.who && p.Screen.Age < PlinkoBoard.End(now) && user != was.who) { left++; players[p] = (now, null); }
                    if (p.Screen.Age is > .8f and < 1.6f && user && user.TryGetComponent(out HandReach late)) { stuck = Mathf.Max(stuck, late.Reaching ? 1 : 0); high = Mathf.Max(high, late.Palm.y); if (late.Palm.y > 1.15f) Debug.Log($"PLINKO el havada: {late.Palm.y:0.00}, uzanıyor {late.Reaching}, iş {user.body.act}"); }
                    if (p.Screen.Age is > .2f and < PlinkoBoard.Grip && user && user.TryGetComponent(out HandReach h)) grips[now] = Mathf.Min(grips.GetValueOrDefault(now, 9), Vector3.Distance(h.Palm, p.transform.TransformPoint(PlinkoBoard.KnobAt(p.Screen.Age))));
                }
            }
            while (G.Phase == Phase.Night && G.Clock < 66)
            {
                Look();
                if (!filmed && G.Clock > 8 && crowd.Last is { } p && p.Screen.Round is PlinkoRound && p.Screen.Age < .1f && (crowd.Watching.Count > 1 || G.Clock > 30))
                {
                    filmed = true; IsoCamera.I.target = p.transform.position; IsoCamera.I.size = 3.4f;
                    for (var e = MotionFilm.Take("plinko_film", () => p.transform.position + p.transform.forward * -.5f + Vector3.up * .35f, 11, 1.85f, 0); e.MoveNext();) { Look(); yield return e.Current; }
                    Shot("plinko_night");
                }
                yield return 1;
            }
            var near = grips.Values.OrderBy(x => x).ToList(); float mid = near.Count == 0 ? 9 : near[near.Count / 2];
            Debug.Log($"PLINKO gece: {drops} top, {watched} bakış, bir topta en çok {most}, topu beklemeden giden {left}; elin topuza uzaklığı ortanca {mid:0.000}, en kötü {(near.Count == 0 ? 9 : near[^1]):0.000} m ({near.Count} top)");
            Check(stuck == 0, "el kolda takılı kaldı"); Debug.Log($"PLINKO bıraktıktan sonra elin en yükseği {high:0.00} m"); Check(left == 0, $"{left} oyuncu topu düşerken gitti"); Check(drops > 0, $"yalnız {drops} top düştü"); Check(watched > 0 || drops < 5, "kimse dönüp bakmadı"); Check(filmed, "film çekilemedi"); Check(mid < .06f, $"el kola uzak: {mid:0.00} m");
            G.SkipNight(); yield return 20; Shot("plinko_report");
        }
    }
}
