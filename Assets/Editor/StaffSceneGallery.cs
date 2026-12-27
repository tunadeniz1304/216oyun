using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Personelin sahnedeki işi (#609), oyunun kendi kamera açısından: muhasebeci, garson, barmen, fedai ve müdür. Şeritler: Builds/staff_*.png
    public static class StaffSceneGallery
    {
        static Game G => Game.I;
        const int W = 400, H = 400;
        static readonly List<Color32[]> frames = new();

        [MenuItem("Casino/Personel Sahnesi Galerisi")]
        public static void Run() => PlayGallery.Run("PERSONEL", Walk);

        static void Shot(Vector3 at, float size = 1.35f)
        {
            var cam = new GameObject("StaffCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.orthographicSize = size; cam.rect = new Rect(0, 0, 1, 1);
            cam.transform.rotation = Quaternion.Euler(IsoCamera.Pitch, 45, 0); cam.transform.position = at + Vector3.up * .7f - cam.transform.forward * IsoCamera.Dist;
            var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); frames.Add(tex.GetPixels32()); RenderTexture.active = old;
            cam.targetTexture = null; UnityEngine.Object.Destroy(cam.gameObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
        }
        static void Strip(string name)
        {
            if (frames.Count == 0) return;
            var tex = new Texture2D(W * frames.Count, H, TextureFormat.RGB24, false);
            for (int i = 0; i < frames.Count; i++) tex.SetPixels32(i * W, 0, W, H, frames[i]);
            System.IO.File.WriteAllBytes($"Builds/staff_{name}.png", tex.EncodeToPNG()); UnityEngine.Object.Destroy(tex); frames.Clear();
        }
        /// count kare, aralarında gap saniye; her karede at'e bakar.
        static IEnumerator Film(string name, Func<Vector3> at, int count, float gap)
        {
            float from = G.Clock;
            for (int i = 0; i < count; i++) { while (G.Clock < from + i * gap && G.Phase == Phase.Night) yield return 1; Shot(at()); }
            Strip(name);
        }
        static IEnumerator Wait(float seconds, Func<bool> done)
        {
            float until = G.Clock + seconds; Hud.I.SetSpeed(1);
            while (G.Phase == Phase.Night && G.Clock < until && !done()) yield return 1;
        }
        /// Garsonun bardak uzattığı müşteri.
        static Agent Taker(Agent waiter) => Crowd.I.all.Find(a => a.body.Doing == Gesture.Take && (a.Pos2 - waiter.Pos).magnitude < 1.6f);
        static Agent Of(Role r) => Crowd.I.all.Find(a => a.role == r && a.worker != null);

        /// Muhasebecinin ve müdürün seçebileceği yerlerin hepsi kameradan görünür mü?
        static void Spots()
        {
            var boxes = RoomFixtures.Boxes(World.I.data.rooms.Find(z => z.Is(RoomKind.Vault))); var boss = Of(Role.Manager); int hidden = 0, none = 0; var seen = new HashSet<Vector2>();
            for (int i = 0; i < 200; i++)
            {
                var p = StaffFloor.CountingSpot(boxes); World.I.nav.Nearest(p, 2.5f, out var at); seen.Add(p); if (StaffFloor.Hidden(at) > 0) hidden++;
                if (StaffFloor.Desk(boss) is { } desk) { World.I.nav.Nearest(desk, 2.5f, out at); if (StaffFloor.Hidden(at) > 0) hidden++; } else none++;
            }
            Debug.Log($"PERSONEL yerler: sayım {seen.Count} ayrı yer ({string.Join(" ", seen.Select(p => (p.y - boxes.yMin).ToString("0.0")).OrderBy(x => x))}), kapalı {hidden}, müdüre yer yok {none}");
            Check(hidden == 0, $"400 yerin {hidden} tanesi eşyanın arkasında"); Check(none == 0, "müdüre yer bulunamadı");
        }

        /// Bardağın elden ele geçişi boş yerde, yandan: garson solda, müşteri sağda.
        static void Handover()
        {
            var far = new Vector3(300, 0, 300); UnityEngine.Random.InitState(3);
            PersonBody Make(Role r, Vector3 at, float yaw) { var b = new GameObject("Pose").AddComponent<PersonBody>(); b.transform.SetPositionAndRotation(far + at, Quaternion.Euler(0, yaw, 0)); b.Init(Casino.Look.For(r)); b.enabled = false; return b; }
            var waiter = Make(Role.Waiter, new Vector3(-.4f, 0, .4f), 135); var guest = Make(Role.Guest, new Vector3(.4f, 0, -.4f), 315); guest.act = Act.Look;
            waiter.LiftGlass(StaffFloor.GiveSeconds); guest.TakeFrom(waiter, StaffFloor.GiveSeconds); bool handed = false; int shots = 0;
            for (float t = 0; t < 1.5f; t += .02f)
            {
                if (!handed && t >= StaffFloor.GiveSeconds * PersonBody.MeetAt) { waiter.HandTo(guest); handed = true; }
                waiter.Advance(.02f); guest.Advance(.02f); waiter.PoseAt(t); guest.PoseAt(t);
                if (t >= .3f + shots * .15f && shots < 8) { Shot(far); shots++; }
            }
            Strip("handover"); UnityEngine.Object.DestroyImmediate(waiter.gameObject); UnityEngine.Object.DestroyImmediate(guest.gameObject);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Waiter, Role.Accountant, Role.Bartender, Role.Manager, Role.Guard }) if (staff.All.All(w => w.Role != r)) Check(staff.ForceHire(r) != null, r + " işe alınamadı");
            G.Set(Stat.Reputation, 45, "Test"); G.Find<Events>().Data.waiting.Clear(); G.Find<CityNights>().Data.holiday = G.Night; yield return 20;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3); while (G.Clock < 9 && G.Phase == Phase.Night) yield return 1; Hud.I.SetSpeed(1);

            Handover(); Spots();

            // fedai
            var live = G.Find<Events>().Start("1.2"); Check(live != null, "kavga çıkmadı");
            if (live != null)
            {
                Agent guard = null; for (var e = Wait(8, () => live.helper || !G.Find<Events>().Lives.Contains(live)); e.MoveNext();) yield return e.Current;
                if (!live.helper) G.Find<Events>().Attend(live);
                for (var e = Wait(60, () => (guard = live.helper) && guard.body.Doing == Gesture.Part); e.MoveNext();) yield return e.Current;
                Debug.Log($"PERSONEL kavga: {live.spot}, fedai {(guard ? $"{guard.Pos} {guard.StateName} {guard.body.act}" : "yok")}, süren {G.Find<Events>().Lives.Contains(live)}, kalan {live.left:0}, bekçi sayısı {Crowd.I.all.Count(a => a.role == Role.Guard)}, evre {G.Phase} {G.Clock:0}");
                Check(guard && guard.body.Doing == Gesture.Part, "fedai ayırmadı");
                if (guard) for (var e = Film("guard", () => guard.transform.position, 7, .3f); e.MoveNext();) yield return e.Current;
                Check(!G.Find<Events>().Lives.Contains(live), "kavga bitmedi");
            }

            // garson: bardağın karelerdeki en büyük sıçraması da ölçülür
            float tight = G.Clock + 8; Agent waiter = null; for (var e = Wait(60, () => waiter = Crowd.I.all.Find(a => a.role == Role.Waiter && a.body.Doing == Gesture.Give && Taker(a) && Crowd.I.all.Count(b => (b.Pos2 - a.Pos).sqrMagnitude < 1) < (G.Clock < tight ? 4 : 99))); e.MoveNext();) yield return e.Current;
            Check(waiter, "garson bardak uzatmadı");
            if (waiter)
            {
                var guest = Taker(waiter);
                if (guest)
                {
                    float from = G.Clock, jump = 0, next = 0; int gone = 0; Vector3? last = null;
                    while (G.Clock < from + 1.7f)
                    {
                        var holder = waiter.body.GlassShown || waiter.body.GlassWaits ? waiter.body : guest.body.GlassShown ? guest.body : null;
                        if (!holder) gone++; else { if (last is { } l) jump = Mathf.Max(jump, (holder.GlassAt - l).magnitude); last = holder.GlassAt; }
                        if (G.Clock >= from + next) { Shot((waiter.transform.position + guest.transform.position) / 2); next += .2f; }
                        yield return 1;
                    }
                    Strip("waiter"); Debug.Log($"PERSONEL bardak: uzaklık {(guest.Pos2 - waiter.Pos).magnitude:0.00} m, en büyük sıçrama {jump:0.00} m, bardaksız kare {gone}");
                    Check(gone <= 2, $"bardak {gone} kare kayboldu"); Check(jump < .3f, $"bardak {jump:0.00} m sıçradı");
                }
            }

            // barmen: boştayken, sonra sipariş
            Agent bar = null; for (var e = Wait(30, () => (bar = StaffFloor.Barman()) && !bar.body.Mixing); e.MoveNext();) yield return e.Current;
            Check(bar, "barmen tezgâhta değil");
            if (bar)
            {
                Check(bar.body.ShakerShown, "shaker yok"); int poured = 0; Check(bar.body.Mix(1, () => poured++), "barmen hazırlamadı");
                for (var e = Film("barman", () => bar.transform.position, 8, .42f); e.MoveNext();) yield return e.Current;
                Check(poured == 1, "içki uzatılmadı"); Check(bar.body.GlassShown, "bardak tezgâhta kalmadı");
            }
            // barda oturan
            var stool = World.I.items.Values.Where(p => p.data.type == "bar").SelectMany(p => p.seats).FirstOrDefault(s => s.spec.kind == SeatKind.Bar && s.user && s.user.Using);
            Debug.Log("PERSONEL barda oturan: " + (stool != null));
            if (bar && stool != null)
            {
                for (var e = Wait(5, () => !bar.body.Mixing); e.MoveNext();) yield return e.Current;
                var who = stool.user; if (who) { who.Stay(20); bar.body.Mix(0, () => { if (who) bar.body.SlideTo(who.body); }); float from = G.Clock; while (G.Clock < from + 2.3f) yield return 1;
                for (var e = Film("barguest", () => who ? (bar.transform.position + who.transform.position) / 2 : bar.transform.position, 7, .16f); e.MoveNext();) yield return e.Current; }
            }

            // muhasebeci ve müdür
            foreach (var (role, name) in new[] { (Role.Manager, "manager"), (Role.Accountant, "accountant") })
            {
                Agent a = null; for (var e = Wait(40, () => (a = Of(role)) && a.body.act == Act.Note && a.StateName == "Think"); e.MoveNext();) yield return e.Current;
                Check(a && a.body.act == Act.Note, name + " işine başlamadı"); if (!a) continue;
                Debug.Log($"PERSONEL {name}: {a.Pos}, önündeki eşya {StaffFloor.Hidden(a.Pos):0.00}");
                Check(StaffFloor.Hidden(a.Pos) <= 0, name + " eşyanın arkasında");
                for (var e = Film(name, () => a.transform.position, 6, 1.1f); e.MoveNext();) yield return e.Current;
            }
            G.SkipNight(); yield return 5;
        }
    }
}
