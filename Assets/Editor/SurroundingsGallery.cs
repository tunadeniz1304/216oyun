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
    /// Üç mekânın çevresi (#419): gündüz, gece, dört yönden ve uzaktan. Resimler Builds/around_*.png.
    /// Speed: dolu kumarhanede çevre kapalı ve açıkken kare süresi.
    public static class SurroundingsGallery
    {
        const int Quiet = 70;
        static Game G => Game.I;

        [MenuItem("Casino/Çevre Galerisi")]
        public static void Run() => PlayGallery.Run("CEVRE", () => Walk(1, 2, 3));
        /// Komut satırında üçü aynı anda, ayrı kopyalarda koşulabilir.
        public static void Harbor() => PlayGallery.Run("CEVRE", () => Walk(1));
        public static void Market() => PlayGallery.Run("CEVRE", () => Walk(2));
        public static void Coast() => PlayGallery.Run("CEVRE", () => Walk(3));

        static void Shot(string name) => PlayGallery.Shot("around_" + name);

        static IEnumerator Walk(params int[] tiers)
        {
            foreach (int tier in tiers)
            {
                for (var e = Enter(tier); e.MoveNext();) yield return e.Current;
                Click(Root.Q(className: "bl").Q(className: "btn")); // dükkânı kapat
                for (var e = Day($"{tier}_day"); e.MoveNext();) yield return e.Current;
                Click(Root.Q(className: "bl").Q(className: "btn"));
                yield return Quiet;
                Shot($"{tier}_day_shop");
                Check(GameObject.Find("Surroundings"), $"{tier}: çevre kurulmadı");
                Check(!GameObject.Find("Surroundings").GetComponentInChildren<Collider>(), $"{tier}: çevre tıklanıyor");

                G.Set(Stat.Reputation, 90, "Test");
                G.Find<Events>().Data.waiting.Clear();
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                float far = 0;
                var seen = new HashSet<Agent>();
                while (G.Clock < 24 && G.Phase == Phase.Night)
                {
                    // gelen müşteri kaldırımdan başlar
                    foreach (var a in Crowd.I.all) if (a.role == Role.Guest && seen.Add(a)) far = Mathf.Max(far, Mathf.Abs(a.Pos.y));
                    yield return 1;
                }
                Check(seen.Count > 0 && far > 3, $"{tier}: müşteri kapının önünde belirdi ({seen.Count} kişi, en uzak {far:0.0} m)");
                IsoCamera.I.Frame();
                yield return Quiet;
                Shot($"{tier}_night");
                for (int i = 0; i < 4; i++) { IsoCamera.I.Frame(); IsoCamera.I.Zoom(1.7f); yield return Quiet; Shot($"{tier}_night_turn{i}_wide"); IsoCamera.I.Turn(1); }
                float w = World.I.data.room.w;
                IsoCamera.I.target = new Vector3(-w / 2 - 2, 0, 0);
                IsoCamera.I.size = 5;
                int passed = 0;
                for (int i = 0; i < 400 && G.Phase == Phase.Night; i++) { passed = Mathf.Max(passed, Object.FindObjectsByType<Passer>(FindObjectsSortMode.None).Length); if (i == 90) Shot($"{tier}_night_door"); yield return 1; }
                Debug.Log($"CEVRE {tier}: kapıdan çıkıp uzaklaşan en çok {passed}");
                IsoCamera.I.Frame();
                GameRunner.I.ToMenu();
                yield return 5;
            }
        }

        static IEnumerator Enter(int tier)
        {
            GameRunner.I.StartNew();
            yield return 5;
            if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
            yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Core.seed = 419;
            G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 80000, "Test");
            if (tier == 2) Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            else if (tier == 3) Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            else
            {
                var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f;
                World.I.Add(d);
                var staff = G.Find<Staff>();
                staff.Assign(staff.All[0], World.I.data.items[^1].id);
            }
            yield return 30;
        }

        static IEnumerator Day(string name)
        {
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot(name);
            for (int i = 1; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; Shot($"{name}_turn{i}"); IsoCamera.I.Zoom(1.7f); yield return Quiet; Shot($"{name}_turn{i}_wide"); IsoCamera.I.Frame(); }
            IsoCamera.I.Turn(1);
            IsoCamera.I.Zoom(1.7f);
            yield return Quiet;
            Shot(name + "_wide");
            IsoCamera.I.Frame();
            yield return Quiet;
        }

        // ---------- hız ----------
        public static void Speed() => PlayGallery.Run("CEVRE HIZ", () => Measure(3));
        public static void SpeedMarket() => PlayGallery.Run("CEVRE HIZ", () => Measure(2));

        /// Aynı dolu gecede çevre sırayla kapanıp açılır: fark yalnız çevrenin bedelidir.
        static IEnumerator Measure(int tier)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            for (var e = Enter(tier); e.MoveNext();) yield return e.Current;
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 100, "Test");
            G.Find<Events>().Data.waiting.Clear();
            Size(1920, 1080);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3;
            while (G.Clock < 34 && G.Phase == Phase.Night) yield return 1;
            Sim.Speed = 0; // salon donuk: iki ölçümde aynı sahne
            for (int i = 0; i < 6; i++)
            {
                Surroundings.Off = i % 2 == 0;
                for (var e = ClubGallery.Sample($"{(Surroundings.Off ? "çevresiz" : "çevreli")} kumarhane, {Crowd.I.all.Count} insan"); e.MoveNext();) yield return e.Current;
            }
            Surroundings.Off = false;
        }
    }
}
