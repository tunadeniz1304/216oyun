using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kısa efektleri, sabır halkasını, sıcak masayı, blackjack'in 21'ini ve Fewer effects ayarını oyunun içinde gezer (#694). Resimler Builds/effects_*.png.
    public static class EffectsGallery
    {
        static Game G => Game.I;
        static World W => World.I;
        static NightFloor Floor => G.Find<NightFloor>();
        static NightSim Sim => G.Find<NightShift>().Sim;
        static Effects Effects => G.Find<Effects>();

        [MenuItem("Casino/Efekt Galerisi")]
        public static void Run() => PlayGallery.Run("EFEKT", Walk);
        static void Shot(string name) => PlayGallery.Shot("effects_" + name);

        static IEnumerator Walk()
        {
            bool was = Tycoon.Effects.Fewer;
            Tycoon.Effects.Fewer = false;
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "2. mekâna geçilemedi");
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 90000, "Test");
            foreach (var type in new[] { "blackjack", "roulette", "slot", "sofa" })
            {
                var d = Catalog.Get(type).NewData();
                Check(ItemShop.FindSpot(W, d), type + ": yer yok");
                W.Add(d);
            }
            yield return 5;
            var staff = G.Find<Staff>();
            foreach (var d in W.data.items.Where(d => HouseEdge.NeedsDealer(d.type)).ToList()) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            yield return 60;
            Look(0, 0, 2.6f);
            yield return 300; // hedef kutusu çekilsin

            // ---------- gündüz: çeşitler yan yana ----------
            WinSpark.HideAll();
            Hud.I.SetSpeed(1);
            int i = 0;
            foreach (Spark k in new[] { Spark.Clean, Spark.Repair, Spark.Buy, Spark.Level, Spark.Room, Spark.Win })
            {
                WinSpark.HideAll();
                WinSpark.Show(k, new Vector3(0, .8f, 0));
                Check(WinSpark.Flying is > 0 and <= WinSpark.Most, $"{k}: {WinSpark.Flying} parça");
                yield return 18;
                Shot($"1_{i++}_{k}");
            }
            WinSpark.HideAll();

            // ---------- eşya almak ----------
            var plant = Catalog.Get("plant").NewData();
            if (ItemShop.FindSpot(W, plant)) { W.Add(plant); Check(WinSpark.Running(Spark.Buy) > 0, "alınan eşyada efekt yok"); }

            // ---------- gece ----------
            G.Set(Stat.Reputation, 100, "Test");
            G.Find<Events>().Data.waiting.Clear();
            yield return 30;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Look(0, 0, 7.5f);
            Sim.Bring(GuestType.Local, 16, gap: .2f); // sandalyeden çok misafir
            int naturals = 0, most = 0, small = 0;
            bool ring = false, hot = false;
            Sim.Played += (_, t, gain) => { if (t.type == "blackjack" && gain < 0 && HouseEdge.Big(t.type, -gain * 3 / 4, gain)) naturals++; };
            Hud.I.SetSpeed(2);
            while (G.Phase == Phase.Night && G.Clock < 60 && !(ring && hot && G.Clock > 40))
            {
                most = Mathf.Max(most, WinSpark.Flying);
                foreach (var a in Crowd.I.all) if (a && a.body.Doing is Gesture.Win or Gesture.Lose && a.seat?.item is { } p && p && p.data.type is "blackjack" or "roulette") small++;
                if (!ring && Effects.Waiting > 0 && Sim.Inside.FirstOrDefault(g => Sim.Used(g) > .6f && Floor.BodyOf(g)) is { } g0)
                {
                    Hud.I.SetSpeed(0);
                    ring = true;
                    Look(Floor.BodyOf(g0).Pos2.x, Floor.BodyOf(g0).Pos2.y, 3);
                    yield return 40;
                    Shot("2_patience");
                    Look(0, 0, 7.5f);
                    Hud.I.SetSpeed(2);
                }
                if (!hot && Effects.HotTable != 0)
                {
                    Hud.I.SetSpeed(0);
                    hot = true;
                    var on = W.items[Effects.HotTable].Footprint.c;
                    Look(on.x, on.y, 3);
                    yield return 40;
                    Shot("3_hot_table");
                    Look(0, 0, 7.5f);
                    Hud.I.SetSpeed(2);
                }
                yield return 1;
            }
            Debug.Log($"EFEKT halka {ring}, sıcak masa {hot}, en çok {most} parça, blackjack ve rulette tepkili kare {small}, büyük kazanç {Floor.Cheer.Wins}");
            Check(ring, "bekleyen misafirde halka çıkmadı");
            Check(hot, "sıcak masa seçilmedi");
            Check(small > 0, "blackjack ve rulette kimse tepki vermedi");
            Check(most <= WinSpark.Most, $"aynı anda {most} parça");

            // ---------- ayar ----------
            Hud.I.SetSpeed(1);
            PauseMenu.I.Open();
            yield return 3;
            PauseMenu.I.Close();
            PauseMenu.I.OpenSettings();
            yield return 10;
            Click(PauseMenu.I.GetComponent<UIDocument>().rootVisualElement.Query<Label>(className: "tab").ToList().Find(t => t.text == "Screen"));
            yield return 5;
            var row = Rows().FirstOrDefault(r => r.Q<Label>(className: "he-name")?.text == "Fewer effects");
            Check(row != null, "ayarlarda Fewer effects yok");
            Click(row?.Query(className: "ps-choice").Last());
            yield return 5;
            Check(Tycoon.Effects.Fewer && WinSpark.Limit == WinSpark.Few, "ayar açılmadı");
            Shot("4_settings");
            PauseMenu.I.Close();
            yield return 5;
            Check(!W.GetComponentsInChildren<Transform>().Any(t => t.name == "HotTable"), "az efektte sıcak masa hâlâ yanıyor");
            G.SkipNight();
            yield return 5;
            Check(WinSpark.Flying == 0, "gece bitti, parça kaldı");
            Tycoon.Effects.Fewer = was;
        }
        static System.Collections.Generic.List<VisualElement> Rows() => PauseMenu.I.GetComponent<UIDocument>().rootVisualElement.Query(className: "ps-row").ToList();
        static void Look(float x, float z, float size) { IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; }
    }
}
