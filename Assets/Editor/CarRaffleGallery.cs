using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Araba çekilişi (#987): kart, kutudaki stand, salonda üç araba, son gecenin kısa anı ve rapor satırı. Resimler Builds/car_*.png.
    public static class CarRaffleGallery
    {
        static Game G => Game.I;
        static CarRaffle Raffle => G.Find<CarRaffle>();
        static void Shot(string name) => PlayGallery.Shot("car_" + name);
        static PlacedItem Stand => World.I.items.Values.FirstOrDefault(i => i.data.type == CarStand.Type);
        static ItemData Boxed => G.Venue.hall.box.Find(d => d.type == CarStand.Type);

        [MenuItem("Casino/Araba Çekilişi Galerisi")]
        public static void Run() => PlayGallery.Run("ARABA", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.Core.seed = 7;
            G.Set(Stat.Cash, 500000, "Test");
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 60;
            IntroStage.I.End(); G.Find<HouseWay>().Skip();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Find<Renovation>().DoAll(); G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Cash, 60000, "Test");
            var events = G.Find<Events>(); events.Data.waiting.Clear(); Hud.I.ClosePanels(); yield return 60;

            // ---------- kart ----------
            KeepCard = true;
            Check(events.Open(CarRaffle.Card), "kart açılmadı"); yield return 90;
            Shot("kart"); yield return 2;
            foreach (var b in Root.Query(className: "ev-choice").ToList()) Debug.Log("ARABA seçenek: " + string.Join(" | ", b.Query<Label>().ToList().Select(l => l.text)) + " / " + b.tooltip?.Replace("\n", "; "));
            if (Root.Query(className: "ev-choice").ToList().ElementAtOrDefault(2) is { } sport) { HoverStep.On(sport); yield return 20; Shot("ipucu"); yield return 2; HoverStep.Off(); }
            events.Pick("sport"); yield return 60;
            Shot("sonuc");
            events.Continue(); KeepCard = false; yield return 30;
            Check(Boxed is { variant: (int)RaffleCar.Sport }, "stand kutuda değil");
            float without = G.Value(Mod.Demand);

            // ---------- salonda ----------
            var d = Boxed.Clone();
            Check(ItemShop.FindSpot(World.I, d), "standa yer yok");
            World.I.TakeFromBox(d); yield return 60;
            Check(Stand, "stand salonda görünmüyor"); Check(G.Value(Mod.Demand) > without, "salondaki araba müşteri çekmiyor");
            BuildController.I.Select(Stand); yield return 40; Shot("panel"); BuildController.I.Select(null);
            foreach (RaffleCar car in System.Enum.GetValues(typeof(RaffleCar)))
            {
                var look = Stand.data.Clone(); look.variant = (int)car; World.I.Replace(look, false);
                Root.style.display = DisplayStyle.None;
                (IsoCamera.I.target, IsoCamera.I.size) = (Stand.transform.position + Vector3.up * .5f, 1.9f); yield return 60;
                Shot("yakin_" + car); IsoCamera.I.Turn(1); yield return 60; Shot("yan_" + car); IsoCamera.I.Turn(-1);
                Root.style.display = DisplayStyle.Flex;
            }
            var back = Stand.data.Clone(); back.variant = (int)RaffleCar.Sport; World.I.Replace(back, false);

            // ---------- son gece ----------
            for (int i = 0; i < 6; i++)
            {
                var t = Catalog.Get(i % 2 == 0 ? "roulette" : "blackjack").NewData();
                if (ItemShop.FindSpot(World.I, t)) World.I.Add(t);
            }
            G.Find<Staff>().FillTables(); Raffle.Data.nights = RaffleNumbers.Nights - 1; yield return 30;
            Check(G.OpenNight(), "kapılar açılmadı: " + G.WhyClosed()); yield return 5;
            Hud.I.SetSpeed(3);
            bool dark = false, read = false, gone = false; float back1 = -1;
            for (int i = 0; i < 9000 && G.Phase == Phase.Night; i++)
            {
                if (events.Card is { } card) { if (card.result == null) events.Pick(events.TimeoutChoice.key); if (events.Card != null) events.Continue(); }
                if (G.Clock > RaffleNumbers.DrawAt - 2 && !dark) { Hud.I.SetSpeed(1); (IsoCamera.I.target, IsoCamera.I.size) = (Stand.transform.position + Vector3.up * .5f, 4.5f); }
                yield return 1;
                if (!dark && CarRaffle.Dim > 0) { dark = true; Shot("gece_1"); }
                if (!read && Root.Q<Label>(className: "toast-in").text.EndsWith("wins the car!")) { read = true; yield return 25; Shot("gece_2"); }
                if (!gone && Stand.data.variant == 0) { gone = true; yield return 8; Shot("gece_3"); }
                if (gone && back1 < 0 && CarRaffle.Dim == 0) { back1 = G.Clock; yield return 50; Shot("gece_4"); break; }
            }
            Check(dark, "ışık kısılmadı"); Check(read, "numara okunmadı"); Check(gone, "araba gitmedi"); Check(back1 > 0, "ışık geri gelmedi");
            Debug.Log($"ARABA ışık {back1:0.0}. saniyede geri geldi");
            G.SkipNight(); yield return 90;
            string line = G.Report.good.Find(x => x.StartsWith("The car brought in"));
            Check(line != null, "raporda satır yok"); Debug.Log("ARABA " + line);
            Shot("rapor");
            G.NextDay(); yield return 60;
            Check(Stand == null && Boxed is { variant: 0 }, "boş stand kutuya dönmedi"); Check(!Raffle.Running, "çekiliş bitmedi");
            Hud.I.ClosePanels(); Shot("sabah");
        }
    }
}
