using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kutu seçimi, toplu taşıma, ızgara ve ısı haritası (#681). Fare ve H tuşu gerçekten oynatılır. Resimler Builds/tools_*.png.
    public static class BuildToolsGallery
    {
        [MenuItem("Casino/İnşa Araçları Galerisi")]
        public static void Run() => PlayGallery.Run("ARACLAR", Walk);

        static Game G => Game.I;
        static BuildController B => BuildController.I;
        static void Shot(string name) => PlayGallery.Shot("tools_" + name);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part) && l.resolvedStyle.display != DisplayStyle.None);

        static void Aim(Vector2 at, bool down) => InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = at }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down));
        static Vector2 On(Vector3 world) => IsoCamera.I.cam.WorldToScreenPoint(world);
        static IEnumerator Drag(Vector2 a, Vector2 b, string shot)
        {
            Aim(a, false); yield return 3; Aim(a, true); yield return 3;
            for (int i = 1; i <= 6; i++) { Aim(Vector2.Lerp(a, b, i / 6f), true); yield return 2; }
            yield return 4; Shot(shot); yield return 4;
            Aim(b, false); yield return 5;
        }

        static IEnumerator Walk()
        {
            // komut satırında cihaz bağlı olmayabilir
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            CheckText = true;
            Size(1920, 1080); yield return 5; // fare oyun penceresinin boyunda ölçülür
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            G.Set(Stat.Cash, 9000, "test");
            foreach (var (type, x, z) in new[] { ("hilo", -1.5f, 0f), ("barbut", 1.5f, 0f), ("plant", 0f, -2f) }) { var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); World.I.Add(d); yield return 3; }
            G.Find<Staff>().FillTables(); Hud.I.SetSpeed(1); yield return 60;
            // açık çekmece masaların önünü kapatır, fare "Open the doors" düğmesine denk gelirdi
            if (Says("Hi-Lo table")) Click(Root.Query(className: "btn").ToList().First(b => b.Q<Label>()?.text == "Items")); yield return 30; IsoCamera.I.Frame(); yield return 60;

            var ids = World.I.items.Values.Where(p => p.data.type is "hilo" or "barbut" or "plant" && Mathf.Abs(p.data.x) < 2 && p.data.z is 0 or -2).ToList();
            var points = ids.Select(p => On(p.transform.position)).ToList();
            var lo = new Vector2(points.Min(p => p.x), points.Min(p => p.y)) - Vector2.one * 45; var hi = new Vector2(points.Max(p => p.x), points.Max(p => p.y)) + Vector2.one * 45;
            for (var e = Drag(lo, hi, "1_box"); e.MoveNext();) yield return e.Current;
            Check(B.GroupCount >= 3, $"kutu {B.GroupCount} eşya seçti");
            Check(B.WallLeft == Says(BuildController.WallAlone), "duvar eşyası ipucu yanlış");
            yield return 10; Shot("2_group"); yield return 5;

            var table = ids.Find(p => p.data.type == "hilo"); if (B.GroupCount < 3) B.SelectGroup(ids);
            var from = ids.Select(p => new Vector2(p.data.x, p.data.z)).ToList();
            var grab = table.transform.position + Vector3.up * .5f;
            for (var e = Drag(On(grab), On(grab + new Vector3(.5f, 0, .5f)), "3_drag"); e.MoveNext();) yield return e.Current;
            var step = new Vector2(table.data.x, table.data.z) - from[ids.IndexOf(table)];
            Check(step.magnitude > .1f, "grup taşınmadı");
            Check(ids.Select((p, i) => new Vector2(p.data.x, p.data.z) - from[i]).All(v => (v - step).magnitude < .02f), "grup dağıldı");
            int cash = G.Cash, count = World.I.items.Count;
            B.SelectGroup(ids.Where(p => p != table)); yield return 3;
            B.Delete(); yield return 10; Check(G.Cash == cash && World.I.items.Count == count && Says("Press Delete again"), "satış sormadı"); Shot("4_ask"); yield return 5;
            int worth = Costs.SalePrice(table.data);
            B.Select(table); yield return 3; B.Delete(); yield return 10;
            Check(World.I.items.Count == count && Says("Press Delete again"), "tek eşya sormadan satıldı"); Shot("4_ask_one"); yield return 5;
            B.Delete(); yield return 10; Check(World.I.items.Count == count - 1 && G.Cash == cash + worth && Says("Undo: Ctrl+Z"), "ikinci basış satmadı"); Shot("4_sold"); yield return 5;
            World.I.Undo(); yield return 5; Check(World.I.items.Count == count && G.Cash == cash, "satış geri alınmadı");

            table = World.I.items[table.data.id]; ids = ids.Select(p => World.I.items[p.data.id]).ToList();
            B.SelectGroup(ids.Where(p => p.data.type != "barbut")); yield return 3; int picked = B.GroupCount; B.Duplicate(); yield return 15;
            Check(B.CopyAsked && G.Cash == cash && World.I.items.Count == count && Says("Copy " + picked + " items for"), "kopya bedelini sormadı"); Shot("4_copy_ask"); yield return 5;
            B.Duplicate(); yield return 15;
            Check(World.I.items.Count == count + picked && B.GroupCount == picked && G.Cash < cash, "grup kopyalanmadı"); Shot("4_copy"); yield return 5;
            World.I.Undo(); yield return 5; Check(World.I.items.Count == count && G.Cash == cash, "kopya geri alınmadı");
            ids = ids.Select(p => World.I.items[p.data.id]).ToList();
            B.SelectGroup(ids); yield return 15; Shot("4_group_box"); yield return 5;
            Click(Root.Query(className: "box").ToList().First(b => b.parent.resolvedStyle.display != DisplayStyle.None && b.resolvedStyle.width > 0)); yield return 15;
            int boxed = World.I.data.box.Count; Check(boxed >= 2 && G.Cash == cash && Says("in the box"), $"grup kutuya girmedi ({boxed})"); Shot("4_boxed"); yield return 5;
            Click(Root.Q("storage")); yield return 20; Check(Says("Select all"), "kutuda Select all yok"); Shot("4_box_window"); yield return 5;
            Click(Root.Query(className: "st-all").First()); Aim(On(new Vector3(2.2f, 0, -.5f)), false); yield return 15;
            Check(B.BoxLeft == boxed - 1 && Says("more in the box"), "art arda yerleştirme başlamadı"); Shot("4_box_place"); yield return 5;
            B.Cancel(); World.I.Undo(); yield return 5; Check(World.I.data.box.Count == 0 && World.I.items.Count == count, "kutulama geri alınmadı");
            B.Select(null); yield return 5;

            foreach (float x in new[] { -3f, -2f, -1f, 0f, 1f, 2f, 3f })
            {
                var d = Catalog.Get("jukebox").NewData(); (d.x, d.z) = (x, 2);
                if (World.I.data.items.Count(i => i.type == "jukebox") < 2 && World.I.CanPlace(d, out _)) { World.I.Add(d); yield return 3; }
            }
            var worn = World.I.data.items.Where(d => ItemStats.Breaks(d.type)).Take(2).ToList();
            foreach (var d in worn) d.wear = 60;
            if (worn.Count == 2)
            {
                B.Select(World.I.items[worn[0].id]); yield return 10; Check(Says("Repair all"), "panelde toplu tamir yok"); Shot("4_repair_all"); yield return 5;
                foreach (var d in worn) d.wear = 0;
            }
            else Check(false, "yıpranan iki eşya yok");
            B.Select(null); yield return 5;

            var book = G.Find<TableBook>();
            foreach (var p in ids) if (HouseEdge.Of(p.data.type) != null) book.Data.books.Add(new TableBook.Book { id = p.data.id, type = p.data.type, nights = { new TableBook.Entry { night = 1, take = p == table ? 420 : -180, occupancy = 60, mood = p == table ? 72 : 48 } } });
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.H)); yield return 3; InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return 20;
            Check(Says("Heat map"), "H ısı haritasını açmadı");
            Aim(On(table.transform.position + Vector3.up * .7f), false); yield return 25;
            Check(Says("+$420"), "üstüne gelince sayı çıkmadı"); Shot("5_heat"); yield return 5;
            G.OpenNight(); Hud.I.SetSpeed(3); yield return 400; Shot("6_heat_night"); yield return 5;
        }
    }
}
