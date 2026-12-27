using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Balina büyük kazanınca masaya inen kamera (#832): iniş, bakış, çıkış, tuşla geçme, gecede bir kez, ayar; sonra her masaya dört yönden bakış. Resimler Builds/closeup_*.png.
    public static class CloseUpGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static Whales Whales => G.Find<Whales>();
        static NightFloor Floor => G.Find<NightFloor>();
        static IsoCamera Cam => IsoCamera.I;
        static void Shot(string name) => PlayGallery.Shot("closeup_" + name);

        [MenuItem("Casino/Masaya İnen Kamera Galerisi")]
        public static void Run() => PlayGallery.Run("YAKIN", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End(); G.Set(Stat.Cash, 300000, "Test"); yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Trust, 60, "Test"); yield return Quiet;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Guest who = null; Agent a = null;
            Hud.I.SetSpeed(3);
            for (int i = 0; i < 6000 && G.Phase == Phase.Night && !(a && a.Using && a.seat.spec.kind is SeatKind.Table or SeatKind.Slot && who.hands > 0); i++)
            {
                if (G.Clock > 4) who = Whales.Here ?? Whales.Enter() ?? who;
                a = who != null ? Floor.BodyOf(who) : null; yield return 1;
            }
            Hud.I.SetSpeed(1);
            if (!a || !a.Using) { Problems.Add("balina masaya oturmadı"); yield break; }

            // ---------- inmemesi gerekenler: ayar kapalı, kazanan balina değil ----------
            bool on = Settings.CloseUps; Settings.CloseUps = false;
            Floor.Cheer.Won(a, a.seat.item, G.Clock);
            for (float until = G.Clock + HallCheer.Latest + .5f; G.Clock < until && G.Phase == Phase.Night;) { if (TableLook.On) { Problems.Add("ayar kapalıyken indi"); break; } yield return 1; }
            Settings.CloseUps = true;
            var other = Crowd.I.all.Find(x => x != a && x.role == Role.Guest && x.Using && x.seat.spec.kind == SeatKind.Slot);
            if (other) { Floor.Cheer.Won(other, other.seat.item, G.Clock); for (float until = G.Clock + 3; G.Clock < until && G.Phase == Phase.Night;) { if (TableLook.On) { Problems.Add("başkasının kazancında indi"); break; } yield return 1; } }
            else Debug.Log("YAKIN makinede oynayan yok, başkasının kazancı denenmedi");
            Settings.CloseUps = on;
            for (int i = 0; i < 3000 && !(a && a.Using && a.seat.spec.kind is SeatKind.Table or SeatKind.Slot) && G.Phase == Phase.Night; i++) yield return 1;
            if (!a || !a.Using) { Problems.Add("balina kazanmadan kalktı"); yield break; }

            // ---------- gerçek kazanç ----------
            Check(!Whales.Looked && !TableLook.On, "kazanmadan indi"); Settings.CloseUps = true;
            var before = (Cam.target, Cam.size, Cam.quarter);
            Floor.Cheer.Won(a, a.seat.item, G.Clock);
            for (int i = 0; i < 3000 && !TableLook.On && G.Phase == Phase.Night; i++) yield return 1;
            Check(TableLook.On && Whales.Looked, "büyük kazançta kamera inmedi");
            float clock = G.Clock, start = Time.realtimeSinceStartup, jump = 0, close = Cam.closer; int shot = 0; bool landed = false;
            while (TableLook.On)
            {
                yield return 1;
                jump = Mathf.Max(jump, Mathf.Abs(Cam.closer - close)); close = Cam.closer; // bir karede en çok ne kadar yaklaştı
                float passed = Time.realtimeSinceStartup - start;
                if (shot < 9 && passed > shot * .55f) Shot("film_" + shot++);
                if (TableLook.Landed && !landed) { landed = true; Check(Cam.closer > .999f, "vardığında masada değil"); Check(WinGlow.On, "masada ışık yok"); }
            }
            Debug.Log($"YAKIN {Time.realtimeSinceStartup - start:0.0} sn sürdü, en hızlı {jump:0.000} pay/kare, masa {a.seat?.item.data.type}, bakış {Cam.close.pitch}° {Mathf.DeltaAngle(Cam.Yaw, Cam.close.yaw):0}°");
            Check(landed, "masaya varmadı"); Check(jump < .12f, $"kamera sıçradı: {jump:0.000}");
            Check(Mathf.Abs(G.Clock - clock) < .1f, "gece durmadı"); Check(!Sim.Scene, "gece yeniden başlamadı");
            yield return 5;
            Check(before == (Cam.target, Cam.size, Cam.quarter) && Mathf.Abs(Now().pitch - IsoCamera.Pitch) < .1f, "kamera eski yerine dönmedi");
            Shot("after");

            // ---------- gecede bir kez, ayar, geçme ----------
            for (int i = 0; i < 300 && !a.Using; i++) yield return 1;
            Floor.Cheer.Won(a, a.seat != null ? a.seat.item : null, G.Clock);
            for (int i = 0; i < 400; i++) { if (TableLook.On) { Problems.Add("aynı gece ikinci kez indi"); break; } yield return 1; }

            // ---------- her masa, dört yön ----------
            var tables = World.I.items.Values.Where(p => VipRoom.Holds(p.data)).ToList(); int seen = 0;
            Debug.Log("YAKIN masalar: " + string.Join(", ", tables.Select(t => t.data.type)));
            for (int q = 0; q < 4; q++)
            {
                Hud.I.SetSpeed(3);
                for (int i = 0; i < 2500 && G.Phase == Phase.Night && !tables.Exists(t => t.seats.Exists(Plays)); i++) { if (Whales.Here == null) Whales.Enter(); yield return 1; }
                Hud.I.SetSpeed(1); yield return Quiet;
                foreach (var t in tables)
                {
                    if (G.Phase != Phase.Night) break;
                    var seat = t.seats.Find(s => Plays(s) && s.user.body.look.guest == GuestType.Whale) ?? t.seats.Find(Plays); if (seat == null) continue;
                    var watch = System.Diagnostics.Stopwatch.StartNew(); bool went = TableLook.Go(seat.user); double main = watch.Elapsed.TotalMilliseconds; seen++;
                    if (!went) { Problems.Add($"{t.data.type}: inmedi"); continue; }
                    while (TableLook.On && Cam.closer <= 0) yield return 1;
                    double all = watch.Elapsed.TotalMilliseconds;
                    while (TableLook.On && !TableLook.Landed) yield return 1;
                    for (float until = Time.realtimeSinceStartup + .35f; Time.realtimeSinceStartup < until;) yield return 1;
                    Shot($"{t.data.type}_{t.data.id}_{q}");
                    Debug.Log($"YAKIN {t.data.type} {q}: {Cam.close.pitch}° {Mathf.DeltaAngle(Cam.Yaw, Cam.close.yaw):0}°, toplama {main:0} ms, iniş {all:0} ms sonra başladı");
                    Check(main < 60 && all < 500, $"açı hesabı uzun: {main:0} ve {all:0} ms");
                    TableLook.Pass(); float from = Time.realtimeSinceStartup; float near = Cam.closer; yield return 1;
                    Check(TableLook.On && Cam.closer > near - .4f, "geçince kamera sıçradı");
                    while (TableLook.On) yield return 1;
                    Check(Time.realtimeSinceStartup - from < TableLook.Fast + .5f, "geçiş uzun sürdü");
                }
                Cam.Turn(1); yield return Quiet;
            }
            // ---------- ayar satırı ----------
            PauseMenu.I.OpenSettings(); yield return 5;
            var menu = PauseMenu.I.GetComponent<UIDocument>().rootVisualElement;
            Click(menu.Query<Label>(className: "tab").ToList().Find(t => t.text == "Play")); yield return 5;
            Check(menu.Query<Label>().ToList().Any(l => l.text == "Whale win close-up"), "ayar satırı yok"); Shot("settings");
            PauseMenu.I.Close();
            Check(seen >= 4, $"VIP masalarına yalnız {seen} kez bakıldı");
        }
        static bool Plays(Seat s) => s.spec.kind is SeatKind.Table or SeatKind.Slot && s.user && s.user.Using;
        static (float pitch, float size) Now() => (Cam.transform.eulerAngles.x, Cam.cam.orthographicSize);
    }
}
