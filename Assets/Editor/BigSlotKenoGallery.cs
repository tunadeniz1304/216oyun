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
    /// Dev slot ve Keno (#973): modeller yakından, oyunun açısından, gece iki kişinin çektiği kol, seyirciler, çekiliş ve bardan oynayanlar.
    /// Resimler Builds/bigslot_*.png, film kareleri bigslot_film_*.jpg ve keno_film_*.jpg. Komut satırından -quit olmadan çalıştırılır.
    public static class BigSlotKenoGallery
    {
        [MenuItem("Casino/Dev Slot ve Keno Galerisi")]
        public static void Run() => PlayGallery.Run("BIGSLOT", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static List<PlacedItem> All(string key) => W.items.Values.Where(p => p.data.type == key).ToList();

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

        static IEnumerator Casino()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 90000, "Test");
            G.Find<Renovation>().DoAll();
            yield return 10;
        }

        static IEnumerator Walk()
        {
            for (var e = Casino(); e.MoveNext();) yield return e.Current;

            // ---------- modeller ----------
            var slot = Put(GiantSlotPack.Id, -3, 3);
            var keno = Put(KenoPack.Id, 1, 5);
            yield return 60;
            if (!slot || !keno) yield break;
            BuildController.I.Select(null);
            Close("bigslot_front", slot, 1.45f, 8, 0);
            Close("bigslot_side", slot, 1.5f, 16, 32);
            slot.transform.rotation = Quaternion.Euler(0, 155, 0);
            yield return 2;
            Close("bigslot_back", slot, 1.6f, 20, -155);
            slot.transform.rotation = Quaternion.identity;
            Close("keno_front", keno, 1.4f, 6, 0);
            Close("keno_side", keno, 1.5f, 16, 32);
            Close("keno_near", keno, .62f, 10, 0, 1.6f);
            slot.Screen.Play(Machines.Sample(slot.data, true, new System.Random(7)));
            keno.Screen.Play(Machines.Sample(keno.data, true, new System.Random(7)));
            yield return 22;
            Close("bigslot_spin", slot, 1.45f, 8, 0);
            while (slot.Screen.Round != null && !slot.Screen.Told) yield return 1;
            yield return 12;
            Close("bigslot_win", slot, 1.45f, 8, 0);
            IsoCamera.I.target = new Vector3(-1, 0, 3);
            IsoCamera.I.size = 4;
            yield return 40;
            Shot("bigslot_hall");
            BuildController.I.Select(slot);
            yield return 20;
            Shot("bigslot_panel");
            BuildController.I.Select(keno);
            yield return 20;
            Shot("keno_panel");
            BuildController.I.Select(null);

            // ---------- gece ----------
            for (var e = Casino(); e.MoveNext();) yield return e.Current;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 20;
            var hall = W.data.room;
            // arka duvarın ortasında yer açılır
            var room = new[] { new Vector2(0, hall.d / 2 - 4.4f), new Vector2(0, hall.d / 2) };
            foreach (var i in W.items.Values.Where(i => i.def.wall ? i.data.host == -1 && Mathf.Abs(i.transform.position.x) < 2.2f : room.Any(at => (at - i.Footprint.c).magnitude < 2.8f)).ToList()) W.Remove(i.data.id);
            yield return 5;
            slot = Put(GiantSlotPack.Id, room[0].x, room[0].y);
            keno = Put(KenoPack.Id, room[1].x, room[1].y);
            yield return 20;
            if (!slot || !keno || All("bar").FirstOrDefault() is not { } bar) { Problems.Add("dolu kumarhanede yer yok"); yield break; }
            yield return 5;
            G.Set(Stat.Reputation, 90, "Test");
            G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Heat, 0, "Test");
            yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 20;
            var sim = G.Find<NightShift>().Sim;
            Debug.Log($"BIGSLOT müşteri {sim.Plan.guests}+{sim.Plan.vips}, tabure {sim.Plan.stools}, masa {sim.Plan.tables.Count}");
            // müşteri sayısı salona göre gelir; birkaç masa dışında yer verilmez ki bekleyen bara otursun
            foreach (var t in sim.Plan.tables.Where(t => t.id != slot.data.id && t.id != keno.data.id).OrderBy(t => t.seats).Skip(8)) t.seats = 0;
            foreach (var p in sim.Plan.pastimes) p.places = 0;
            int tickets = 0, atStool = 0, crowd = 0, spins = 0, pairs = 0;
            float grip = 9, leftGrip = 9;
            MachineRound last = null;
            sim.Played += (g, t, gain) =>
            {
                if (t.type != KenoPack.Id || g.table == t) return;
                tickets++;
                if (G.Find<NightFloor>().BodyOf(g) is { Using: true } b && b.seat.spec.kind == SeatKind.Bar) atStool++;
            };
            void Look()
            {
                crowd = Mathf.Max(crowd, Crowd.I.all.Count(a => a && a.WatchingTable));
                if (slot.Screen.Round is not { } now) return;
                if (now != last) { last = now; spins++; if (slot.seats.All(s => s.user && s.user.Using)) pairs++; }
                if (slot.Screen.Age is > .2f and < .5f && slot.seats[1].user is { } u && u && u.Using && u.TryGetComponent(out HandReach h))
                {
                    var knob = slot.transform.TransformPoint(GiantReels.KnobAt(slot.Screen.Age));
                    grip = Mathf.Min(grip, Vector3.Distance(h.Palm, knob));
                    var left = u.transform.Find("Rig/Hips/Torso/ShL/ElL").TransformPoint(new Vector3(0, -.16f, 0));
                    leftGrip = Mathf.Min(leftGrip, Vector3.Distance(left, knob));
                }
            }
            bool filmed = false, drawn = false, barShot = false;
            while (G.Phase == Phase.Night && G.Clock < 70)
            {
                Look();
                if (!filmed && G.Clock > 16 && slot.Screen.Round != null && slot.Screen.Age < .1f && slot.seats.All(s => s.user && s.user.Using) && (crowd > 1 || G.Clock > 40))
                {
                    filmed = true;
                    IsoCamera.I.target = slot.transform.position;
                    IsoCamera.I.size = 3.2f;
                    for (var e = MotionFilm.Take("bigslot_film", () => slot.transform.position + slot.transform.forward * -.4f + Vector3.up * .5f, 12, 1.9f, 0); e.MoveNext();) { Look(); yield return e.Current; }
                    Shot("bigslot_night");
                }
                else if (!drawn && filmed && keno.Screen.Round != null && keno.Screen.Age < .1f && keno.seats.Any(s => s.user && s.user.Using))
                {
                    drawn = true;
                    for (var e = MotionFilm.Take("keno_film", () => keno.transform.position + Vector3.up * .8f, 12, 1.9f, 0); e.MoveNext();) { Look(); yield return e.Current; }
                }
                else if (!barShot && atStool > 2)
                {
                    barShot = true;
                    IsoCamera.I.target = bar.transform.position;
                    IsoCamera.I.size = 3;
                    yield return 20;
                    Shot("keno_bar");
                }
                yield return 1;
            }
            Debug.Log($"BIGSLOT gece: {spins} dönüş, {pairs} tanesinde iki kişi, seyirci en çok {crowd}; bardan {tickets} el, {atStool} tanesi taburede; sağ el topuza {grip:0.000}, sol el {leftGrip:0.000} m");
            Check(spins > 0, "dev slot dönmedi");
            Check(pairs > 0, "iki kişi birlikte oynamadı");
            Check(crowd > 1, "seyirci toplanmadı");
            Check(tickets > 0, "bardan kimse oynamadı");
            Check(grip < .12f && leftGrip < .2f, "eller kola yetişmedi");
            G.SkipNight();
            yield return 30;
            Shot("bigslot_report");
            Check(G.Report.lines.Exists(l => l.why == "Giant slot") && G.Report.lines.Exists(l => l.why == "Keno"), "raporda adları yok");
        }
    }
}
