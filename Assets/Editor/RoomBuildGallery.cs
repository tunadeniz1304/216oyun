using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Odanın yapıldığı gece: kira, bildirim, yönlendirmeler (#1163). Düğmelere gerçekten basar. Resimler Builds/roombuild_*.png.
    public static class RoomBuildGallery
    {
        [MenuItem("Casino/Oda Yapım Galerisi")]
        public static void Run() => PlayGallery.Run("YAPIM", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("roombuild_" + name);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part) && l.resolvedStyle.display != DisplayStyle.None);
        static VisualElement Card(RoomKind kind) => Root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(kind).name);
        static IEnumerator Buy(RoomKind kind)
        {
            for (int i = 0; i < 2; i++) { Click(Card(kind).Q(className: "rooms-buy")); yield return 10; } // ikinci tık onaylar
            Check(Rooms.Has(kind), kind + " alınamadı");
        }

        static IEnumerator Walk()
        {
            CheckText = true;
            Size(1920, 1080); yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            G.SkipNight(); G.NextDay(); yield return 30;
            G.Set(Stat.Cash, 9000, "test"); yield return 5;

            // su tesisatı yok: engele basınca Venue açılır
            TycoonHud.I.Press("Rooms"); yield return 20;
            Check(Says(Rooms.SidesLegend), "kenar açıklaması yok"); Shot("1_locked"); yield return 5;
            Click(Card(RoomKind.Toilet).Q(className: "rooms-link")); yield return 20;
            Check(Root.Q(className: "rooms-window") == null && Says("Plumbing"), "engel Venue penceresini açmadı"); Shot("2_venue"); yield return 5;
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)); yield return 5;

            // ilk oda hemen açılır, eşyaları gösterir
            TycoonHud.I.Press("Rooms"); yield return 20;
            for (var e = Buy(RoomKind.Toilet); e.MoveNext();) yield return e.Current;
            Check(Says("Open Items and place a sink"), "ilk oda nereye gidileceğini söylemiyor"); Shot("3_first"); yield return 5;
            int rent = Rooms.Rent;

            // ikincisi yapılır: kira o gece artmaz
            for (var e = Buy(RoomKind.Bar); e.MoveNext();) yield return e.Current;
            Check(Says("being built and opens tomorrow morning") && Rooms.Rent == rent, "yapılan oda bildirimi ya da kirası yanlış"); Shot("4_building"); yield return 5;
            Click(Card(RoomKind.Toilet).Q("open-items")); yield return 20;
            Check(!TycoonHud.I.WindowOpen, "Open Items pencereyi kapatmadı"); Check(Root.Q<Label>(className: "tray-title").text == "Equipment" && Root.Query(className: "card").ToList().Exists(c => (string)c.userData == "wc" && c.worldBound.xMax <= Root.worldBound.xMax), "Open Items lavabonun sekmesini açmadı (#1238)"); Shot("5_items"); yield return 5;

            G.SkipNight(); yield return 20; G.NextDay(); yield return 30;
            Check(Rooms.Ready(RoomKind.Bar) && Rooms.Rent > rent, "sabah oda açılmadı ya da kiraya girmedi");
            TycoonHud.I.Press("Rooms"); yield return 20; Shot("6_morning"); yield return 5;
            TycoonHud.I.CloseWindow();

            // 3. mekânda hedef satırı
            Check(G.Find<Moving>().Jump(3) == null, "3. mekâna geçilemedi"); yield return 20;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); yield return 40; Shot("7_goal"); yield return 5;
        }
    }
}
