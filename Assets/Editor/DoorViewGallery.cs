using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kapıdan görünen yer (#934): masa kartındaki satır, oda penceresindeki ipucu, oda yer değiştirince değişen satır, gece kartı.
    /// Resimler Builds/doorview_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class DoorViewGallery
    {
        [MenuItem("Casino/Kapıdan Görünen Yer Galerisi")]
        public static void Run() => PlayGallery.Run("DOORVIEW", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static bool Reads(string text) => Root.Query<Label>().ToList().Any(l => l.resolvedStyle.display != DisplayStyle.None && l.panel != null && l.text.StartsWith(text) && l.worldBound.width > 0);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 90000, "Test");
            G.Find<Renovation>().DoAll();
            yield return 10;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 20;
            var l = G.Venue.hall;
            var games = W.items.Values.Where(p => HouseEdge.Of(p.data.type) != null).ToList();
            foreach (var p in games) Debug.Log($"DOORVIEW {p.data.type} {p.data.x:0.0},{p.data.z:0.0}: {DoorView.Of(l, p.data)}");
            var way = games.Find(p => DoorView.Of(l, p.data) == DoorView.Place.OnTheWay);
            var corner = games.Find(p => DoorView.Of(l, p.data) == DoorView.Place.HiddenCorner);
            Check(way && corner, "yol üstünde ya da köşede masa yok");
            if (!way || !corner) yield break;

            BuildController.I.Select(way);
            yield return 25;
            Check(Reads("On the way"), "yol üstündeki masanın kartı yazmıyor");
            Shot("doorview_way");
            BuildController.I.Select(corner);
            yield return 25;
            Check(Reads("Hidden corner"), "köşedeki masanın kartı yazmıyor");
            Shot("doorview_corner");
            BuildController.I.Select(null);

            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
            {
                Size(w, h);
                yield return 5;
                Click(MenuButton("Rooms"));
                yield return 25;
                Check(Reads(DoorView.Hint), $"{w}: oda penceresinde ipucu yok");
                Shot($"doorview_rooms_{w}");
                TycoonHud.I.CloseWindow();
                yield return 5;
            }

            // çapa oda uca taşınınca aynı masanın satırı değişir
            var before = games.ToDictionary(p => p, p => DoorView.Of(l, p.data));
            var kind = System.Enum.Parse<RoomKind>(DoorView.Anchor(l).room);
            var order = RoomOrder.Sorted(l);
            var other = System.Enum.Parse<RoomKind>((order[0].room == kind.ToString() ? order[^1] : order[0]).room);
            Check(G.Find<Rooms>().Swap(kind, other), $"{kind} ile {other} yer değiştirmedi");
            yield return 10;
            var moved = games.Where(p => p && DoorView.Of(l, p.data) != before[p]).ToList();
            Debug.Log($"DOORVIEW {kind} ile {other} değişti, {moved.Count} masanın satırı değişti");
            Check(moved.Count > 0, "oda yer değiştirdi, satırlar aynı kaldı");
            if (moved.Find(p => DoorView.Of(l, p.data) != DoorView.Place.Plain) is { } changed)
            {
                BuildController.I.Select(changed);
                yield return 25;
                Check(Reads(DoorView.Of(l, changed.data) == DoorView.Place.OnTheWay ? "On the way" : "Hidden corner"), "kart yeni yeri yazmıyor");
                Shot("doorview_swapped");
                BuildController.I.Select(null);
            }

            G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Heat, 0, "Test");
            G.Set(Stat.Reputation, 80, "Test");
            yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 200;
            way = games.Find(p => p && DoorView.Of(l, p.data) == DoorView.Place.OnTheWay);
            if (way)
            {
                G.Find<EdgePanel>().Clicked(way);
                yield return 10;
                Check(Reads("On the way"), "gece kartında yok");
                Shot("doorview_night");
            }
            G.SkipNight();
            yield return 30;
            double Full(DoorView.Place place) => games.Where(p => p && DoorView.Of(l, p.data) == place && HouseEdge.NeedsDealer(p.data.type)).Select(p => (double)(G.Find<TableBook>().Of(p.data.id)?.nights.LastOrDefault()?.occupancy ?? 0)).DefaultIfEmpty(0).Average();
            Debug.Log($"DOORVIEW doluluk: yol üstü %{Full(DoorView.Place.OnTheWay):0}, olağan %{Full(DoorView.Place.Plain):0}, köşe %{Full(DoorView.Place.HiddenCorner):0}");
        }
    }
}
