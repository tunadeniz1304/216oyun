using System;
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
    /// Üç odayı pencereden sırayla alır, döşer, bir gece oynatır ve her adımı Builds/rooms_*.png olarak çeker.
    /// Müşterilerin odalara gerçekten girdiğini de sayar. Komut satırından -quit olmadan çalıştırılır.
    public static class RoomGallery
    {
        [MenuItem("Casino/Oda Galerisi")]
        public static void Run() => PlayGallery.Run("ODA", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static void Shot(string name) => PlayGallery.Shot("rooms_" + name);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            IntroStage.I.Skip();
            while (VenueIntro.Playing) yield return 1;
            yield return 60;
            Check(MenuButton("Rooms").ClassListContains("fn-later") && G.Find<Rooms>().WhyNot(RoomDefs.Of(RoomKind.Bar)) == FirstNight.Later, "ilk geceden önce oda satılıyor");
            Check(W.data.rooms.Count == 0, "arka oda odasız başlamalı");
            Put("hilo", -1.6f, 1.2f);
            Put("barbut", -.9f, -2.2f);
            G.SkipNight(); // ilk gece geçsin
            G.NextDay();
            yield return Quiet();
            Shot("0_before");

            // pencere: para azken ve yeterken
            G.Set(Stat.Cash, 900, "Test");
            Click(MenuButton("Rooms"));
            yield return 60;
            Shot("panel_poor");
            G.Set(Stat.Cash, 9000, "Test");
            yield return 60;
            Shot("panel_rich");
            Fits("panel_rich");
            // engele basınca Venue penceresi açılır (#1163)
            Check(Root.Query<Label>().ToList().Any(l => l.text == Rooms.SidesLegend), "kenar açıklaması yok");
            Click(Root.Q<Label>(className: "rooms-link")); yield return 20;
            Check(Root.Q(className: "rooms-window") == null && Root.Query<Label>().ToList().Any(l => l.text == "Plumbing"), "engel Venue penceresini açmadı"); Shot("plumbing");
            Click(MenuButton("Rooms")); yield return 20;
            Check(G.Find<Rooms>().WhyNot(RoomDefs.Of(RoomKind.Toilet)) == Rooms.NeedsPlumbing && G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), "tuvalet su tesisatı istemiyor");
            yield return 5;

            var before = W.data.items.ToDictionary(i => i.id, i => (W.items[i.id].transform.position, JsonUtility.ToJson(i)));
            var door = Crowd.I.DoorInside;
            float street = Street.RoadX;
            int n = 0;
            foreach (var kind in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front })
            {
                int cash = G.Cash;
                bool plain = Rooms.Def(kind).outside || Rooms.Sizes(kind).Length == 1; // iki boylu odayı tablodaki ölçüyle alır: eşyaları ona göre (seçim: RoomOrderGallery)
                if (!plain) G.Find<Rooms>().Buy(Rooms.Def(kind));
                else Click(BuyButton(kind));
                yield return 4;
                Check(!plain || !Rooms.Has(kind) && G.Cash == cash, $"{kind}: tek tıkla alındı");
                if (plain) Shot("panel_ask");
                if (plain) Click(BuyButton(kind)); // ikinci tık onaylar
                yield return 8;
                Check(Rooms.Has(kind) && G.Cash == cash - RoomDefs.Of(kind).price, $"{kind} alınamadı: {G.Cash}");
                if (kind == RoomKind.Toilet) Check(Root.Q("open-items") != null, "boş odada Open Items yok");
                if (kind != RoomKind.Front) { yield return 20; Shot("bought_" + kind); }
                if (kind == RoomKind.Bar) Shot("panel_two");
                Click(MenuButton("Rooms"));
                yield return Quiet();
                Shot($"{++n}_{kind.ToString().ToLowerInvariant()}_empty");
                foreach (var (id, was) in before) Check(W.items[id].transform.position == was.position && JsonUtility.ToJson(W.items[id].data) == was.Item2, $"{kind}: {W.items[id].data.type} yerinden oynadı");
                Check(Crowd.I.DoorInside == door && Street.RoadX == street, $"{kind}: kapı ya da sokak kaydı");
                Furnish(kind);
                yield return Quiet();
                Shot($"{n}_{kind.ToString().ToLowerInvariant()}");
                Click(MenuButton("Rooms"));
                yield return 6;
            }
            Shot("panel_all");
            Fits("panel_all");
            Click(MenuButton("Rooms"));
            yield return 5;

            // yakından ve öbür yönlerden
            foreach (var kind in new[] { RoomKind.Front, RoomKind.Toilet, RoomKind.Bar })
            {
                var r = Rooms.Area(kind).Value;
                yield return Look(new Vector3(r.center.x, 0, r.center.y + .4f), 2.9f);
                Shot("near_" + kind.ToString().ToLowerInvariant());
            }
            IsoCamera.I.Frame();
            for (int i = 1; i < 4; i++)
            {
                IsoCamera.I.Turn(1);
                yield return Quiet();
                Shot("turn" + i);
            }
            IsoCamera.I.Turn(1);
            yield return Quiet();

            // açılış sahnesi (F1) odalı salonda da oynar ve her şeyi yerine koyar
            IntroStage.I.Play(VenueDefs.Of(1));
            while (IntroStage.I.Clock < 3.4f) yield return 1;
            Shot("intro");
            while (VenueIntro.Playing) yield return 1;
            yield return Quiet();
            Check(W.items.Values.All(p => p.gameObject.activeSelf) && W.data.rooms.Count == 3, "açılış sahnesi odalı salonu bozdu");
            Shot("intro_after");

            // kaydet, menüye dön, sür
            string rooms = JsonUtility.ToJson(W.data);
            G.Set(Stat.Cash, 3400, "Test");
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return 5;
            Check(JsonUtility.ToJson(W.data) == rooms, "kayıttan açılan salon aynı değil");
            Check(HallPlan.All(W.data).yMin < -8, "kayıttan açılan bina odasız");

            // gece
            var staff = G.Find<Staff>();
            staff.ForceHire(Role.Bartender);
            staff.ForceHire(Role.Dealer);
            var tables = W.data.items.Where(Staff.NeedsDealer).ToList();
            for (int i = 0; i < tables.Count; i++) staff.Assign(staff.All.Where(w => w.Role == Role.Dealer).ElementAt(i), tables[i].id);
            G.Set(Stat.Reputation, 70, "Test");
            yield return 10;
            Check(G.WhyClosed() == null, "gece açılamıyor: " + G.WhyClosed());
            G.OpenNight();
            Hud.I.SetSpeed(1);
            var seen = new Dictionary<RoomKind, HashSet<Agent>>();
            int shots = 0;
            while (G.Phase == Phase.Night)
            {
                // bir odayı su basarsa (2.5) kimse giremez: tamirci hemen çağrılır, gezinti odaların kendisine baksın
                if (G.Find<Events>().Lives.FirstOrDefault(e => e.what.Id == "2.5") is { } burst) G.Find<Events>().Attend(burst);
                foreach (var a in Crowd.I.all)
                {
                    if (a.role != Role.Guest || Rooms.At(a.Pos2) is not { } at) continue;
                    if (!seen.TryGetValue(at, out var who)) seen[at] = who = new HashSet<Agent>();
                    who.Add(a);
                }
                bool inBar = Crowd.I.all.Any(a => a.role == Role.Guest && a.Using && a.seat.spec.kind == SeatKind.Bar), inToilet = Crowd.I.all.Any(a => a.role == Role.Guest && Rooms.At(a.Pos2) == RoomKind.Toilet && a.StateName is "Think" or "Use");
                if (shots == 0 && G.Clock > 24) { shots++; Shot("night_1"); }
                if (shots == 1 && inBar) { shots++; Shot("night_bar"); }
                if (shots == 2 && inToilet) { shots++; Shot("night_toilet"); }
                if (shots == 3 && inBar && inToilet) { shots++; Shot("night_both"); }
                yield return 1;
            }
            var visits = G.Find<RoomVisits>();
            Debug.Log($"ODA gece: {G.Find<NightShift>().Sim?.Guests.Count} müşteri. İçeri giren: " + string.Join(", ", seen.Select(x => $"{x.Key} {x.Value.Count}")) + $". Uğrama: bar {visits.Count(RoomKind.Bar)}, tuvalet {visits.Count(RoomKind.Toilet)}, kahvehane {visits.Count(RoomKind.Front)}. Çekilen {shots}/4");
            foreach (var kind in new[] { RoomKind.Bar, RoomKind.Toilet, RoomKind.Front }) Check(seen.ContainsKey(kind), $"{kind} odasına kimse girmedi");
            while (G.Phase == Phase.Closing) yield return 1;
            yield return 5;
            Check(G.Report.lines.Any(l => l.why == "Rent" && l.amount == -(65 + CostNumbers.Rent[0])), "raporda kira yok");
            Shot("report");
            G.NextDay();
            yield return Quiet();
            Shot("next_day");
            GameRunner.I.ToMenu();
            yield return 4;

            // eski modlar eskisi gibi
            GameRunner.I.OpenFree();
            yield return Quiet();
            Check(W.data.rooms.Count == 0, "Serbest Mod'da oda var");
            Shot("old_free");
            Story.I.NewGame(1);
            yield return Quiet();
            Shot("old_backroom");
        }

        /// Kamera ve gündüz ışığı yerine otursun.
        static int Quiet() => 70;
        static int Look(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; return Quiet(); }

        static void Furnish(RoomKind kind)
        {
            var r = Rooms.Area(kind).Value;
            if (kind == RoomKind.Toilet)
            {
                Put("wc", r.xMax - .38f, r.yMin + .5f, 90, d => d.variant = 1);
                Put("wc", r.xMax - .38f, r.yMin + 1.35f, 90, d => d.variant = 1);
                Put("wc", r.xMax - .3f, r.yMin + 2.5f, 90);
            }
            else if (kind == RoomKind.Bar)
            {
                Put("bar", r.xMax - 1.55f, r.yMin + 1.7f, 90, d => d.len = 2.8f);
                Put("barshelf", r.xMax - .17f, r.yMin + 1.7f, 90, d => d.len = 2.4f);
                Put("plant", r.xMin + .35f, r.yMin + .35f);
                Wall("neon", -2, 6.2f, d => { d.variant = 3; d.h = 2.45f; });
            }
            else
            {
                Put("round", r.xMin + .95f, r.yMin + 1f, 20, d => { d.variant = 1; d.seats = 3; });
                Put("tea", r.xMax - .35f, r.yMin + 2.8f, 90, d => d.len = 1.2f);
                Put("plant", r.xMin + .3f, r.yMin + 3.3f);
            }
        }

        static void Put(string type, float x, float z, float rot = 0, Action<ItemData> set = null)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z; d.rot = rot;
            set?.Invoke(d);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }
        static void Wall(string type, int host, float u, Action<ItemData> set) => Put(type, 0, 0, 0, d => { d.host = host; d.u = u; set(d); d.u = W.ClampU(d, d.u, World.WallHalf(d).x); });

        static VisualElement BuyButton(RoomKind kind) => Root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == RoomDefs.Of(kind).name)?.Q(className: "rooms-buy");

        /// Penceredeki her yazı sığıyor mu, pencere ekranda mı?
        static void Fits(string name)
        {
            var window = Root.Q(className: "he-window");
            if (window == null) { Problems.Add($"{name}: pencere yok"); return; }
            var screen = window.parent.worldBound;
            var box = window.worldBound;
            if (box.xMin < screen.xMin || box.yMin < screen.yMin || box.xMax > screen.xMax || box.yMax > screen.yMax) Problems.Add($"{name}: pencere ekrandan taşıyor {box}");
            foreach (var l in window.Query<Label>().ToList())
            {
                var r = l.contentRect;
                var need = l.MeasureTextSize(l.text, r.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if (wraps ? need.y > r.height + 1 : one.x > r.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > box.xMax || l.worldBound.yMax > box.yMax) Problems.Add($"{name}: '{l.text}' pencereden taşıyor");
            }
            Debug.Log($"ODA {name}: ekran {screen.width:0}x{screen.height:0}, pencere {box.width:0}x{box.height:0}");
        }
    }
}
