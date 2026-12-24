using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Odanın boyunu ve yerini seçme (#444): pencereden küçük ve büyük oda alır, oklarla yer değiştirir, eşyanın odasıyla taşındığına bakar.
    /// Resimler Builds/order_*.png.
    public static class RoomOrderGallery
    {
        const int Quiet = 70;
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Oda Sırası Galerisi")]
        public static void Run() => PlayGallery.Run("ODA SIRASI", Walk);
        static void Shot(string name) => PlayGallery.Shot("order_" + name);
        static string Toast => Root.Q<Label>(className: "toast-in").text;

        static VisualElement Card(RoomKind kind) => Root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(kind).name);
        static VisualElement Buy(RoomKind kind, int size) => Card(kind)?.Query(className: "rooms-buy").ToList().ElementAtOrDefault(size);
        static void Over(VisualElement e) { using var move = PointerEnterEvent.GetPooled(); move.target = e; e.SendEvent(move); }
        static string Order => string.Join(" ", RoomOrder.Sorted(W.data).Select(z => z.room));

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 1, 2, 3 })
            {
                if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
                yield return 2;
                if (IntroStage.I) IntroStage.I.End();
                G.Find<FirstNight>().Again(false);
                G.Find<Renovation>().DoAll();
                G.Set(Stat.Cash, 90000, "Test");
                yield return 20;
                Click(MenuButton("Rooms")); yield return 20;
                Look($"{tier}_empty");
                var kinds = tier == 1 ? new[] { (RoomKind.Bar, 1), (RoomKind.Toilet, 0), (RoomKind.Front, 0) }
                    : tier == 2 ? new[] { (RoomKind.Vip, 1), (RoomKind.Bar, 0), (RoomKind.Toilet, 0), (RoomKind.SlotHall, 0) }
                    : new[] { (RoomKind.Stage, 1), (RoomKind.Bar, 0), (RoomKind.Vip, 0), (RoomKind.Toilet, 0) };
                foreach (var (kind, size) in kinds)
                {
                    float width = Rooms.Sizes(kind)[size];
                    int cash = G.Cash, price = Rooms.PriceOf(Rooms.Def(kind), width);
                    Over(Card(kind)); Over(Buy(kind, size)); yield return 5;
                    if (kind == kinds[1].Item1) Look($"{tier}_preview");
                    var place = Rooms.Preview(kind, width);
                    Click(Buy(kind, size)); yield return 5;
                    Check(!Rooms.Has(kind), $"{kind}: tek tıkla alındı");
                    if (kind == kinds[0].Item1) Look($"{tier}_ask");
                    Click(Buy(kind, size)); yield return 8;
                    Check(Rooms.Has(kind) && G.Cash == cash - price && Rooms.Area(kind) is { } at && place is { } shown && Mathf.Abs(at.xMin - shown.xMin) + Mathf.Abs(at.width - shown.width) < .01f, $"{tier}: {kind} {width} alınamadı ya da gösterilen yere açılmadı: {G.Cash} {Rooms.Area(kind)} {place}");
                }
                Look($"{tier}_some");

                // bara bir bitki, sonra oklarla yer değiştirme
                var bar = Rooms.Area(RoomKind.Bar).Value;
                var d = Catalog.Get("plant").NewData(); (d.x, d.z) = (bar.xMin + .4f, bar.yMin + .5f);
                Check(W.CanPlace(d, out var bad), "bitki konamadı: " + bad);
                var plant = W.Add(d); yield return 5;
                float inside = plant.transform.position.x - bar.xMin;
                string was = Order;
                foreach (string arrow in new[] { "swap-right", "swap-left" })
                {
                    if (Card(RoomKind.Bar).Q(arrow) is not { } a || a.ClassListContains("off")) continue;
                    Click(a); yield return 8;
                    break;
                }
                Check(Order != was && Toast.EndsWith("changed places"), $"{tier}: yer değişmedi: {was} → {Order}, {Toast}");
                var now = Rooms.Area(RoomKind.Bar).Value;
                Check(Mathf.Abs(W.items[plant.data.id].transform.position.x - now.xMin - inside) < .01f, $"{tier}: bitki odasıyla gelmedi");
                Check(W.CanUndo, "yer değişince geri alma listesi silindi");
                foreach (var r in Rooms.Owned) if (Rooms.Area(r.kind) is { } area) Check(W.nav.Nearest(area.center, 2, out var spot) && W.nav.Region(spot) == W.nav.Region(Crowd.I.DoorInside), $"{tier}: {r.name} yürünmüyor");
                Look($"{tier}_swapped");
                Size(1920, 1080); yield return 20; Look($"{tier}_swapped_1080"); Size(1280, 720); yield return 10;
                Click(MenuButton("Rooms")); yield return 5;
                IsoCamera.I.Frame(); yield return Quiet;
                Shot($"{tier}_hall");

                string hall = JsonUtility.ToJson(W.data);
                GameRunner.I.ToMenu(); yield return 5;
                GameRunner.I.Continue(); yield return 30;
                Check(JsonUtility.ToJson(W.data) == hall, $"{tier}: kayıttan sonra plan değişti");
            }
        }

        static void Look(string name) { Shot(name); LangGallery.Look(name); }
    }
}
