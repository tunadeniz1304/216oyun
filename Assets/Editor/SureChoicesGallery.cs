using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Tek doğru cevabı kalmayan kartlar (#1167): 5.1, 5.5, 6.6, 9.1, 9.9 ve 9.10, değişen seçeneğin ipucusuyla. Resimler Builds/sure_*.png.
    public static class SureChoicesGallery
    {
        [MenuItem("Casino/Kesin Cevap Kalmasın Galerisi")]
        public static void Run() => PlayGallery.Run("KESIN", Walk);

        static Game G => Game.I;
        static Events E => G.Find<Events>();

        static IEnumerator Walk()
        {
            KeepCard = true;
            GameRunner.I.StartNew(); yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0); yield return 2; IntroStage.I.End();
            G.Find<HouseWay>().Skip(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            CasinoVenue.Furnish(G); yield return 10;
            var staff = G.Find<Staff>(); staff.FillTables();
            if (!staff.Has(Role.Accountant)) staff.ForceHire(Role.Accountant);
            staff.All.First(w => w.Role == Role.Accountant).skill = 3;
            G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Heat, 0, "Test"); yield return 10;

            for (var e = Card("5.1", "pay", "sure_5.1_cold", "No Heat to lower"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Heat, 6, "Test");
            for (var e = Card("5.1", "pay", "sure_5.1", null); e.MoveNext();) yield return e.Current;
            for (var e = Card("5.5", "books", "sure_5.5", null, "If it fails:"); e.MoveNext();) yield return e.Current;
            for (var e = Card("9.9", "sport", "sure_9.9", null, "If it fails:"); e.MoveNext();) yield return e.Current;
            for (var e = Card("9.10", "lease", "sure_9.10", null, "chance of one argument"); e.MoveNext();) yield return e.Current;
            var desk = Catalog.Get(RaceBookPack.Id).NewData(); (desk.id, desk.x, desk.z) = (G.Venue.hall.nextId++, 0, 0); G.Venue.hall.items.Add(desk); // yalnız kart için
            for (var e = Card("9.1", "book", "sure_9.1", null, "match bets"); e.MoveNext();) yield return e.Current;
            G.Venue.hall.items.Remove(desk);
            E.Data.waiting.Clear(); Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            float limit = Time.realtimeSinceStartup + 60; Sim.Speed = 2;
            while (!G.Find<NightShift>().Sim.Inside.Any(g => g.table != null) && Time.realtimeSinceStartup < limit) yield return 1;
            yield return 60;
            for (var e = Card("6.6", "accept", "sure_6.6", null, "back in"); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator Card(string id, string key, string shot, string why, string tip = null)
        {
            Clear(); yield return 3;
            if (!E.Open(id)) { Check(false, id + " açılmadı"); yield break; }
            yield return 12;
            var c = E.Card.choices.Find(x => x.key == key);
            Check(c?.why == why, $"{id} {key}: {c?.why}");
            var button = Root.Query(className: "ev-choice").ToList().FirstOrDefault(b => b.Q<Label>(className: "ev-choice-text")?.text == c?.label);
            Check(button != null, $"{id} {key} düğmesi yok");
            if (button != null && why == null) { HoverStep.On(button); yield return 10; }
            string says = EventView.ChoiceTip(c, false) ?? "";
            Debug.Log($"KESIN {id}: {says.Replace("\n", " | ")}");
            Check(tip == null || says.Contains(tip), $"{id} ipucu: {says}");
            Shot(shot); yield return 2; HoverStep.Off();
            Clear(); yield return 3;
        }
        static void Clear() { while (E.Card != null) { if (E.Card.result == null && !E.Card.stuck) E.Card.result = "x"; E.Continue(); } }
    }
}
