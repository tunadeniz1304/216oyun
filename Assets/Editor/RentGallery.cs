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
    /// Ekranlarda yazan kirayı (#540) gezer: harita kartı, taşınma ekranı ve oda penceresi; olağan kirayla, ev sahibinin zammıyla,
    /// muhasebeciyle ve satın alınmış binada. Resimler Builds/rent_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class RentGallery
    {
        [MenuItem("Casino/Kira Galerisi")]
        public static void Run() => PlayGallery.Run("KIRA", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static Staff Staff => G.Find<Staff>();
        static Building Building => G.Find<Tycoon.Building>();
        static Costs Costs => G.Find<Costs>();
        static VisualElement MapCard => Root.Q(className: "map-card");
        static VisualElement MoveWindow => Root.Q(className: "move-window");
        static void Shot(string name) => PlayGallery.Shot("rent_" + name);
        static List<string> Texts(VisualElement e) => e?.Query<Label>().ToList().Select(l => l.text).ToList() ?? new List<string>();
        static void Has(VisualElement box, string text, string name) => Check(Texts(box).Contains(text), $"{name}: \"{text}\" yazmıyor: {string.Join(" | ", Texts(box))}");

        static IEnumerator Walk()
        {
            CheckText = true;
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            // ---------- ilk mekân ----------
            Click(Pin("Back room"));
            yield return Quiet;
            Has(MapCard, "$110 a night", "ilk mekân");
            Shot("1_map_first");
            Click(Root.Q(className: "map-buy"));
            yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 30000, "Test");
            yield return 3;
            G.Find<Rooms>().Buy(Rooms.Def(RoomKind.Bar));
            for (var e = Panel("2_rooms"); e.MoveNext();) yield return e.Current;
            Has(Root.Q(className: "rooms-body"), "+$40 rent a night", "oda kartı");
            Building.Raise();
            for (var e = Panel("2_rooms_raised"); e.MoveNext();) yield return e.Current;
            Has(Root.Q(className: "rooms-body"), "+$48 rent a night", "zamlı oda");
            var book = Staff.ForceHire(Role.Accountant);
            book.skill = 5;
            for (var e = Panel("2_rooms_accountant"); e.MoveNext();) yield return e.Current;
            Has(Root.Q(className: "rooms-body"), "+$41 rent a night", "muhasebecili oda");
            for (var e = Map("Back room", "3_map_own"); e.MoveNext();) yield return e.Current;
            Has(MapCard, $"{Lang.Money(Costs.RentDue)} a night", "kendi mekânı");
            Click(Root.Q(className: "map-back"));
            yield return 6;
            Building.BuyBuilding();
            for (var e = Panel("2_rooms_owned"); e.MoveNext();) yield return e.Current;
            Has(Root.Q(className: "rooms-body"), "$0 rent, owned", "satın alınmış bina");
            Check(!Texts(Root.Q(className: "rooms-body")).Any(t => t.StartsWith("+$")), "satın alınmış binada kira yazıyor");
            for (var e = Map("Back room", "3_map_owned"); e.MoveNext();) yield return e.Current;
            Has(MapCard, "$0, building owned", "satın alınmış bina, harita");
            Click(Root.Q(className: "map-back"));
            yield return 6;

            // ---------- taşınma ekranı ----------
            for (int tier = 2; tier <= 3; tier++)
            {
                var to = VenueDefs.Of(tier);
                foreach (var goal in to.goals) G.Find<Goals>().Force(goal.key);
                G.Set(Stat.Reputation, to.reputation + 2, "Test");
                G.Set(Stat.Cash, to.price + 10000, "Test");
                for (var e = Map(to.name, $"4_map_{tier}"); e.MoveNext();) yield return e.Current;
                Has(MapCard, $"{Lang.Money(CostNumbers.Rent[tier - 1])} a night", "sıradaki mekân");
                Click(Root.Q(className: "map-buy"));
                yield return Quiet;
                string was = Lang.Money(Costs.RentDue);
                Has(MoveWindow, $"{was}  →  {Lang.Money(MoveView.FirstRent(to, Staff.All))}", "muhasebeci geliyor");
                Shot($"5_move_{tier}");
                Click(Root.Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Nobody"));
                yield return 5;
                Has(MoveWindow, $"{was}  →  {Lang.Money(CostNumbers.Rent[tier - 1])}", "muhasebeci kalıyor");
                Shot($"5_move_{tier}_nobody");
                Click(Root.Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Everyone"));
                yield return 3;
                Click(Root.Query(className: "old-pick").Last()); yield return 3; // sat (#1140)
                Click(Root.Q(className: "move-go"));
                yield return 5;
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                G.Find<Events>().Data.waiting.Clear();
                G.Set(Stat.Cash, 200000, "Test");
                foreach (var r in Rooms.OnSale.Take(3)) G.Find<Rooms>().Buy(r, r.outside ? 0 : Rooms.Sizes(r.kind)[0]);
                for (var e = Panel($"6_rooms_{tier}"); e.MoveNext();) yield return e.Current;
                Building.BuyBuilding();
                for (var e = Panel($"6_rooms_{tier}_owned"); e.MoveNext();) yield return e.Current;
                Check(!Texts(Root.Q(className: "rooms-body")).Any(t => t.StartsWith("+$")), $"{tier}. mekânda satın alınmış bina kira yazıyor");
            }
        }

        /// Oda penceresini yeniden açar ve çeker; açık bırakır.
        static IEnumerator Panel(string name)
        {
            if (Root.Q(className: "rooms-body") != null) { Click(MenuButton("Rooms")); yield return 6; }
            Click(MenuButton("Rooms"));
            yield return Quiet;
            Check(Root.Q(className: "rooms-body") != null, name + ": oda penceresi açılmadı");
            Shot(name);
        }

        static IEnumerator Map(string pin, string name)
        {
            if (Root.Q(className: "rooms-body") != null) { Click(MenuButton("Rooms")); yield return 6; }
            G.Find<Events>().Data.waiting.Clear();
            Check(G.Find<CityMap>().Open(), name + ": harita açılmadı");
            yield return 6;
            Click(Pin(pin));
            yield return Quiet;
            Shot(name);
        }
    }
}
