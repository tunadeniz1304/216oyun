using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Lokanta, mutfak, VIP basamağı ve kulübün gizli girişi (#1164): oda kartlarında yazanlar ve bir gecenin raporu. Resimler Builds/restaurant_*.png.
    public static class RestaurantGallery
    {
        [MenuItem("Casino/Lokanta Galerisi")]
        public static void Run() => PlayGallery.Run("LOKANTA", Walk);

        static Game G => Game.I;
        static Rooms Shop => G.Find<Rooms>();
        static VisualElement Card(RoomKind kind) => Root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(kind).name);
        static IEnumerator Shot(RoomKind kind, string name, string says)
        {
            TycoonHud.I.CloseWindow(); yield return 5; TycoonHud.I.Press("Rooms"); yield return 20;
            var card = Card(kind);
            Check(card != null, kind + " kartı yok"); if (card == null) yield break;
            card.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(card); yield return 10;
            Check(card.Query<Label>().ToList().Any(l => l.text.Contains(says)), $"{kind} kartında yazmıyor: {says}");
            PlayGallery.Shot("restaurant_" + name); yield return 5;
        }
        static IEnumerator Jump(int tier)
        {
            TycoonHud.I.CloseWindow();
            Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi"); yield return 20;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); yield return 20;
            G.Set(Stat.Cash, 90000, "test"); G.Set(Stat.Reputation, 60, "test"); G.Set(Stat.Trust, 70, "test");
        }

        static IEnumerator Walk()
        {
            CheckText = true;
            Size(1920, 1080); yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;

            // 2. mekân: arka kapı yokken balina gelmez, açılınca seyrek gelir
            for (var e = Jump(2); e.MoveNext();) yield return e.Current;
            var whales = G.Find<Whales>();
            Check(whales.Chance == 0, "kulübe ön kapıdan balina geliyor");
            for (var e = Shot(RoomKind.SecretEntrance, "1_club", "less often in the nightclub"); e.MoveNext();) yield return e.Current;
            if (!Rooms.Has(RoomKind.SecretEntrance)) Shop.OpenFree(RoomKind.SecretEntrance);
            if (!Rooms.Has(RoomKind.Office)) Shop.OpenOffice();
            foreach (var z in G.Venue.hall.rooms) z.opens = 0;
            if (!G.Find<Staff>().Has(Role.Manager)) G.Find<Staff>().ForceHire(Role.Manager);
            Check(whales.BackDoor && whales.Chance > 0, "kulübün arka kapısı balina getirmiyor");
            Debug.Log($"LOKANTA kulüp balina şansı %{whales.Chance * 100:0}");

            // 3. mekân: VIP oda ve masası
            for (var e = Jump(3); e.MoveNext();) yield return e.Current;
            Debug.Log($"LOKANTA kumarhane balina şansı %{G.Find<Whales>().Chance * 100:0}");
            CasinoVenue.Furnish(G); G.Set(Stat.Cash, 90000, "test"); foreach (var z in G.Venue.hall.rooms) z.opens = 0;
            yield return 20;
            for (var e = Shot(RoomKind.Restaurant, "2_no_kitchen", Rooms.Ready(RoomKind.Kitchen) ? "reputation a night" : "Closed without a kitchen."); e.MoveNext();) yield return e.Current;
            if (!Rooms.Has(RoomKind.Kitchen)) Check(Shop.OpenFree(RoomKind.Kitchen), "mutfağa yer yok");
            foreach (var z in G.Venue.hall.rooms) z.opens = 0;
            for (var e = Shot(RoomKind.Restaurant, "3_kitchen", "reputation a night"); e.MoveNext();) yield return e.Current;
            if (!Rooms.Has(RoomKind.Restaurant)) Shop.OpenRestaurant();
            for (var e = Shot(RoomKind.Vip, "4_vip_step", "VIP"); e.MoveNext();) yield return e.Current;
            TycoonHud.I.CloseWindow();

            G.Find<Events>().Data.waiting.Clear(); G.SkipNight(); yield return 40;
            foreach (var l in G.Report.lines.Where(l => !l.day && l.why == Rooms.Def(RoomKind.Restaurant).name)) Debug.Log($"LOKANTA rapor: {l.stat} {l.amount}");
            Check(G.Report.good.Contains(Restaurant.FullNight), "lokanta gecesi rapora yazılmadı");
            PlayGallery.Shot("restaurant_5_report"); yield return 5;
        }
    }
}
