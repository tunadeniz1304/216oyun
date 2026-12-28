using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Slotta koşan ampuller ve çarkın duruşu (#1001): küçük ve büyük kazanç, ayarlar kapalı ve açık. Resimler Builds/run_*.png.
    public static class SlotRunGallery
    {
        [MenuItem("Casino/Koşan Ampuller Galerisi")]
        public static void Run() => PlayGallery.Run("KOSU", Walk);

        static Game G => Game.I;

        /// Kamera yere bakar: yüksekteki nokta ekranın ortasına gelsin diye hedef, bakış çizgisinin yere değdiği yerdir.
        static void Look(Vector3 at, float size) { var way = IsoCamera.I.transform.forward; IsoCamera.I.target = at - way * (at.y / way.y); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            var (flashes, effects) = (Settings.FewerFlashes, Effects.Fewer); Settings.FewerFlashes = Effects.Fewer = false;
            GameRunner.I.StartNew(); yield return 5;
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 30;
            foreach (var (type, x) in new[] { ("slot", -2f), ("fortune", 3f) })
            {
                var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, 0); World.I.ClampToRoom(d);
                Check(World.I.CanPlace(d, out var why), type + " konamadı: " + why); World.I.Add(d);
            }
            G.Find<Staff>().FillTables();
            var bank = World.I.items.Values.First(i => i.data.type == "slot"); var wheel = World.I.items.Values.First(i => i.data.type == "fortune");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; yield return 140; // açılış kamerası bitsin
            foreach (var (name, pays, calm) in new[] { ("small", 3f, false), ("big", 9f, false), ("calm", 9f, true) })
            {
                Settings.FewerFlashes = calm; Look(bank.transform.position + Vector3.up * 1.2f, 1); yield return 25;
                var middle = bank.Screens[bank.Screens.Count / 2]; while (middle.Round != null || bank.Screens.Any(s => s.Running)) yield return 1;
                Machines.SlotWin(pays);
                float until = Time.realtimeSinceStartup + 6; int most = 0, shot = 0; var steps = new System.Collections.Generic.HashSet<int>();
                // yandaki müşteri de kazanabilir: kendi eli kazanan makine yanar, kazanmayan yanmaz
                var won = new System.Collections.Generic.HashSet<MachineScreen>(); int odd = 0;
                while (Time.realtimeSinceStartup < until && (most == 0 || bank.Screens.Any(s => s.Running)))
                {
                    foreach (var s in bank.Screens) if (s.Round is { Won: true }) won.Add(s);
                    odd = Mathf.Max(odd, bank.Screens.Count(s => s.Running && !won.Contains(s)));
                    int now = bank.Screens.Count(s => s.Running); most = Mathf.Max(most, now);
                    foreach (var s in bank.Screens) if (s.Running && (s == middle || pays > 4 && !calm) && steps.Add(s.RunStep) && now >= (pays > 4 && !calm ? bank.Screens.Count : 1) && shot < 2) PlayGallery.Shot($"run_{name}_{shot++}");
                    yield return 1;
                }
                Debug.Log($"KOSU {name}: {most}/{bank.Screens.Count} makine, kendi eli kazanan {won.Count}, kazanmadan yanan {odd}, adımlar {string.Join(" ", steps)}");
                Check(pays > 4 && !calm ? most == bank.Screens.Count : most > 0 && odd == 0, $"{name}: {most} makine yandı, {odd} tanesi kazanmadan"); Check(steps.Count == (calm ? 1 : 3), name + ": ışık koşmadı");
            }
            foreach (bool calm in new[] { false, true })
            {
                Settings.FewerFlashes = calm; Look(wheel.transform.position + new Vector3(0, 1.6f, .4f), 1.2f); Check(G.Phase == Phase.Night, "gece erken bitti"); yield return 25;
                wheel.Bets.Preview(); var w = wheel.Bets.Wheel; float until = Time.realtimeSinceStartup + 8; bool early = false;
                while (Time.realtimeSinceStartup < until && !w.Landed) { early |= w.Lit; yield return 1; }
                yield return 3; Check(w.Lit && !early, "kazanan dilim durunca yanmadı"); PlayGallery.Shot("run_wheel_" + (calm ? "calm" : "on")); yield return 60;
            }
            Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex; (Settings.FewerFlashes, Effects.Fewer) = (flashes, effects);
        }
    }
}
