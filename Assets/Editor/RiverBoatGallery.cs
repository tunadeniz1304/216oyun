using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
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

        /// Açılan kart en sakin seçenekle kapanır.
        static void Clear()
        {
            var events = G.Find<Events>();
            while (events.Card != null)
            {
                var open = events.Card.result == null ? events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) events.Pick(open.key);
                events.Continue();
            }
        }

        [MenuItem("Casino/Gemi Günü Galerisi")]
        public static void Cruise() => PlayGallery.Run("GEMI GUNU", CruiseDay);

        /// Gemi günü (#940): F1'in yolundan çağrılır; turistler salona girer, raporda tek satır yazar, ertesi gece gelmez. Resimler Builds/cruise_*.png.
        static IEnumerator CruiseDay()
        {
            GameRunner.I.StartNew(); yield return 10;
            foreach (int tier in new[] { 2, 3 })
            {
                Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi"); yield return 5; IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Set(Stat.Cash, 200000, "Test"); yield return 5;
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                G.Core.night = tier == 2 ? 8 : 15; yield return 20; // iki gece de geminin kendi günü değil
                for (int night = 0; night < 2; night++)
                {
                    Clear(); if (night == 0) Check(G.Find<BoatNight>().Call(), "gemi çağrılamadı");
                    int due = G.Find<BoatNight>().Visitors; Check(night == 0 ? due is >= BoatNumbers.Least and <= BoatNumbers.Most : due == 0, $"{tier}: {night + 1}. gece {due} turist bekleniyor");
                    Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Check(!G.OnBoat, "gemiye binildi");
                    var sim = G.Find<NightShift>().Sim; var floor = G.Find<NightFloor>(); int seen = 0;
                    for (int i = 0; i < 900 && G.Phase == Phase.Night; i++) { Clear(); seen = Mathf.Max(seen, sim.Inside.Count(g => g.cruise && floor.BodyOf(g))); yield return 1; }
                    Check(seen == due, $"{tier}: salonda {seen} gemi turisti göründü, {due} gelecekti");
                    if (night == 0) Shot($"cruise_{tier}_hall");
                    for (int i = 0; i < 6000 && G.Phase is Phase.Night or Phase.Closing; i++) { Clear(); G.Tick(.05f); if (i % 40 == 0) yield return 1; }
                    yield return 40; Clear();
                    int lines = G.Report.good.Count(l => l.StartsWith("Cruise visitors"));
                    Check(lines == (night == 0 ? 1 : 0), $"{tier}: raporda {lines} gemi satırı"); Check(G.Report.lines.Exists(l => l.why == Costs.Rent && l.amount < 0), "kira ödenmedi");
                    if (night == 0)
                    {
                        Click(Root.Q(className: "rp-more-btn")); yield return 30; Shot($"cruise_{tier}_report");
                        Check(Root.Query<Label>().ToList().Count(l => l.text == $"Cruise visitors +{due}") == 1, "satır ekranda bir kez yazmıyor");
                    }
                    Debug.Log($"GEMI GUNU {tier}. mekân, {night + 1}. gece: {due} turist, müşteri {sim.Guests.Count}, kazanç {G.Report.Profit}");
                    Click(Root.Q(className: "rp-next")); yield return 20;
                }
            }
        }

        [MenuItem("Casino/Gemi Yanaşması Galerisi")]
        public static void Landing() => PlayGallery.Run("YANASMA", Dock);

        static bool Boat => GameObject.Find("BoatLanding");

        static IEnumerator Dock()
        {
            GameRunner.I.StartNew(); yield return 10;
            Check(G.Find<Moving>().Jump(3) == null, "Move failed"); yield return 5;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Set(Stat.Cash, 200000, "Test"); yield return 5;
            CasinoVenue.Furnish(G); G.Core.night = 15; yield return 20;
            Clear();
            var pier = Surroundings.I.pier;
            var cam = IsoCamera.I;
            bool close = Settings.CloseUps;
            int speed = Sim.Speed;
            try
            {
                Settings.CloseUps = false;
                Check(G.Find<BoatNight>().Call(), "Call failed");
                Check(G.OpenNight(), G.WhyClosed() ?? "Open failed");
                int shot = 0;
                foreach (float time in new[] { .5f, 1.5f, 3, 4.5f, 5.5f, 7, 9, 12, 20 })
                {
                    Sim.Speed = 1;
                    while (G.Clock < time && G.Phase == Phase.Night) { Clear(); yield return 1; }
                    Sim.Speed = 0;
                    var at = pier.berth + BoatLanding.Pose(time, 0).offset;
                    if (time >= 4) at.z = Mathf.Lerp(pier.tip.y, 0, Mathf.Clamp01((time - 6) / 10));
                    cam.closer = 1;
                    cam.close = new CloseView { at = at, yaw = 35, pitch = 36, size = time < 4 ? 12 : 8 };
                    yield return 3;
                    Shot($"landing_{++shot:00}");
                }
                for (int i = 0; i < 4; i++)
                {
                    cam.Turn(1);
                    cam.close = new CloseView { at = pier.berth + Vector3.forward * 5, yaw = cam.Yaw, pitch = 35, size = 14 };
                    yield return 5; Shot($"landing_turn{i}");
                }
                cam.close = new CloseView { at = pier.berth + Vector3.up * .5f, yaw = cam.Yaw, pitch = 52, size = 5.6f };
                yield return 4; Shot("landing_hall");

                // oyuncunun kendi kamerası (#1239): dört yönden iskeleye kadar kayar, geminin ortası ekrandadır
                cam.closer = 0;
                for (int i = 0; i < 4; i++)
                {
                    cam.Turn(1); cam.Frame(); cam.target = new Vector3(pier.berth.x, 0, -99); yield return 60; Shot($"landing_player{i}");
                    var on = cam.cam.WorldToViewportPoint(pier.berth); Check(Mathf.Abs(on.x - .5f) < .1f && Mathf.Abs(on.y - .5f) < .1f, $"Boat off screen at turn {i}: {on}");
                }

                // gece atlanır: sabah gemi yoktur, kimse iskelede kalmaz
                cam.closer = 0; Sim.Speed = 1; cam.Frame();
                Skip(); yield return 20;
                Check(!OnPier(), "Someone stayed on the pier"); G.NextDay(); yield return 10; Clear();
                Check(!Boat, "The boat stayed by day");
                // gemi günü kayıttan sürer; 3x hızda da herkes içeri girer
                Check(G.Find<BoatNight>().Call() && G.Save(), "Save failed");
                int due = G.Find<BoatNight>().Visitors; GameRunner.I.Continue(); yield return 20; Clear();
                Check(G.Find<BoatNight>().Docked && G.Find<BoatNight>().Visitors == due, "The save forgot the boat");
                Check(G.OpenNight(), G.WhyClosed() ?? "Open failed"); Sim.Speed = 3; int most = 0;
                while (G.Clock < 28 && G.Phase == Phase.Night) { Clear(); if (G.Clock > 5) most = Mathf.Max(most, Crowd.I.all.Count(a => a.Pos.y < Surroundings.I.pier.walk.y)); yield return 1; }
                Check(Boat && most > 0, "Nobody landed after loading"); Check(!OnPier(), "Someone stayed on the pier at 3x");
                // yolcular iskeledeyken atlanır
                Skip(); yield return 10; G.NextDay(); yield return 10; Clear();
                Check(G.Find<BoatNight>().Call() && G.OpenNight(), "Third night failed"); Sim.Speed = 1;
                while (G.Clock < 6.5f && G.Phase == Phase.Night) { Clear(); yield return 1; }
                Check(OnPier(), "Nobody on the pier at 6.5"); Skip(); yield return 20; Check(!OnPier(), "Skipping left someone on the pier");
            }
            finally { cam.closer = 0; Settings.CloseUps = close; Sim.Speed = speed; }

            static bool OnPier() => Crowd.I.all.Any(a => a.Pos.y < Surroundings.I.pier.walk.y);
            static void Skip() { for (int i = 0; i < 50 && !G.SkipNight(); i++) Clear(); }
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
