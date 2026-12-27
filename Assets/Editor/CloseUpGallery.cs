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
            bool real = Settings.CloseUps; GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End(); G.Set(Stat.Cash, 300000, "Test"); yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Trust, 60, "Test"); yield return Quiet;
            for (var e = Seated(); e.MoveNext();) yield return e.Current;
            if (!who) yield break;

            // ---------- inmemesi gerekenler: ayar kapalı, kazanan balina değil ----------
            Settings.CloseUps = false;
            Floor.Cheer.Won(who, who.seat.item, G.Clock);
            for (float until = G.Clock + HallCheer.Latest + .5f; G.Clock < until && G.Phase == Phase.Night;) { if (TableLook.On) { Problems.Add("ayar kapalıyken indi"); break; } yield return 1; }
            Settings.CloseUps = true;
            for (int i = 0; i < 1500 && G.Phase == Phase.Night && !Crowd.I.all.Exists(x => x != who && x.role == Role.Guest && Plays(x.seat) && x.Using); i++) yield return 1;
            var other = Crowd.I.all.Find(x => x != who && x.role == Role.Guest && x.Using && Plays(x.seat));
            if (other) { Floor.Cheer.Won(other, other.seat.item, G.Clock); for (float until = G.Clock + HallCheer.Latest + .5f; G.Clock < until && G.Phase == Phase.Night;) { if (TableLook.On) { Problems.Add("başkasının kazancında indi"); break; } yield return 1; } }
            else Debug.Log("YAKIN başka oynayan yok, başkasının kazancı denenmedi");
            for (var e = Seated(); e.MoveNext();) yield return e.Current;
            if (!who) yield break;

            // ---------- gerçek kazanç ----------
            Check(!Whales.Looked && !TableLook.On, "kazanmadan indi"); Settings.CloseUps = true;
            var before = (Cam.target, Cam.size, Cam.quarter);
            Floor.Cheer.Won(who, who.seat.item, G.Clock);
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
            Debug.Log($"YAKIN {Time.realtimeSinceStartup - start:0.0} sn sürdü, en hızlı {jump:0.000} pay/kare, masa {who.seat?.item.data.type}, bakış {Cam.close.pitch}° {Mathf.DeltaAngle(Cam.Yaw, Cam.close.yaw):0}°");
            Check(landed, "masaya varmadı"); Check(jump < .12f, $"kamera sıçradı: {jump:0.000}");
            Check(Mathf.Abs(G.Clock - clock) < .1f, "gece durmadı"); Check(!Sim.Scene, "gece yeniden başlamadı");
            yield return 5;
            Check(before == (Cam.target, Cam.size, Cam.quarter) && Mathf.Abs(Now().pitch - IsoCamera.Pitch) < .1f, "kamera eski yerine dönmedi");
            Shot("after");

            // ---------- gecede bir kez, ayar, geçme ----------
            int night = G.Night;
            for (int i = 0; i < 300 && who && !who.Using; i++) yield return 1;
            if (who && who.Using) Floor.Cheer.Won(who, who.seat.item, G.Clock); else Debug.Log("YAKIN balina kalktı, ikinci kazanç denenmedi");
            for (int i = 0; i < 400 && G.Night == night; i++) { if (TableLook.On) { Problems.Add("aynı gece ikinci kez indi"); break; } yield return 1; }

            // ---------- her masa, dört yön ----------
            var tables = World.I.items.Values.Where(p => VipRoom.Holds(p.data)).ToList(); int seen = 0;
            Debug.Log("YAKIN masalar: " + string.Join(", ", tables.Select(t => t.data.type)));
            for (int q = 0; q < 4; q++)
            {
                for (var e = Seated(); e.MoveNext();) yield return e.Current;
                foreach (var t in tables)
                {
                    if (G.Phase != Phase.Night) break;
                    var seat = t.seats.Find(s => Plays(s) && s.user && s.user.body.look.guest == GuestType.Whale) ?? t.seats.Find(Plays) ?? t.seats.Find(s => s.user && s.user.Using) /* boş masada krupiyeden bakılır */; if (seat == null) continue;
                    var watch = System.Diagnostics.Stopwatch.StartNew(); bool went = TableLook.Go(seat.user); double main = watch.Elapsed.TotalMilliseconds; seen++;
                    if (!went) { Problems.Add($"{t.data.type}: inmedi"); continue; }
                    while (TableLook.On && Cam.closer <= 0) yield return 1;
                    double all = watch.Elapsed.TotalMilliseconds;
                    while (TableLook.On && !TableLook.Landed) yield return 1;
                    for (float until = Time.realtimeSinceStartup + .35f; Time.realtimeSinceStartup < until;) yield return 1;
                    Shot($"{t.data.type}_{t.data.id}_{q}");
                    Debug.Log($"YAKIN {t.data.type} {q}: {Cam.close.pitch}° {Mathf.DeltaAngle(Cam.Yaw, Cam.close.yaw):0}°, toplama {main:0} ms, iniş {all:0} ms sonra başladı");
                    Check(main < 120 && all < 500, $"açı hesabı uzun: {main:0} ve {all:0} ms");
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
            PauseMenu.I.Close(); Settings.CloseUps = real;
            Check(seen >= 4, $"VIP masalarına yalnız {seen} kez bakıldı");
        }
        static Agent who;
        /// Balina masada oynayana kadar: gece bittiyse sıradaki geceyi açar, balina gittiyse yenisini çağırır.
        static IEnumerator Seated()
        {
            bool on = Settings.CloseUps; Settings.CloseUps = false; who = null;
            for (float until = Time.realtimeSinceStartup + 90; Time.realtimeSinceStartup < until; )
            {
                if (G.Phase == Phase.Report) G.NextDay();
                else if (G.Phase == Phase.Day) { G.Set(Stat.Cash, 300000, "Test"); G.Set(Stat.Trust, 60, "Test"); G.Set(Stat.Heat, 0, "Test"); Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); }
                else if (G.Phase == Phase.Night)
                {
                    if (Sim.Speed != 3) Hud.I.SetSpeed(3);
                    if (G.Clock > 4 && G.Clock < 45 && Whales.Here == null) Whales.Enter();
                    if (Whales.Here is { hands: > 0 } g && Floor.BodyOf(g) is { } b && Plays(b.seat) && b.Using) { who = b; break; }
                }
                yield return 1;
            }
            Hud.I.SetSpeed(1); Settings.CloseUps = on;
            if (!who) Problems.Add($"balina masaya oturmadı: {G.Phase} {G.Clock:0}. saniye"); else yield return 5;
        }
        static bool Plays(Seat s) => s != null && s.spec.kind is SeatKind.Table or SeatKind.Slot && s.user && s.user.Using;
        static (float pitch, float size) Now() => (Cam.transform.eulerAngles.x, Cam.cam.orthographicSize);
    }
}
