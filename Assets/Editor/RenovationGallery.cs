using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Beş tadilatı pencereden sırayla alır; her birinin öncesini ve sonrasını Builds/reno_*.png olarak çeker, hepsini Builds/reno_sheet.png'de yan yana koyar.
    /// Elektriksiz makineyi, panelleri, kayıttan sürmeyi ve eski modları da gezer. Komut satırından -quit olmadan çalıştırılır.
    public static class RenovationGallery
    {
        [MenuItem("Casino/Tadilat Galerisi")]
        public static void Run() => PlayGallery.Run("TADILAT", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static Renovation Works => G.Find<Renovation>();
        static VenueStats Stats => G.Find<VenueStats>();
        static void Shot(string name) => PlayGallery.Shot("reno_" + name);
        static string Toast => Root.Q<Label>(className: "toast-in").text;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing && IntroStage.I.Clock < 1.25f) yield return 1;
            Shot("intro_before");
            while (VenueIntro.Playing && IntroStage.I.Clock < 7) yield return 1;
            Shot("intro_after");
            while (VenueIntro.Playing) yield return 1;
            yield return Quiet;
            Shot("first_morning");

            // ilk geceden önce kapalı
            Click(MenuButton("Venue"));
            yield return 3;
            Check(Root.Q("window") == null && Toast == FirstNight.Later, "Venue penceresi ilk geceden önce açıldı");
            foreach (var r in VenueNumbers.Renovations) Check(Works.WhyNot(r) == FirstNight.Later && !Works.Buy(r), $"{r.name} ilk geceden önce alındı");
            Put("hilo", -1.6f, 1.2f);
            G.SkipNight();
            G.NextDay();
            foreach (var d in W.data.items.Where(i => i.type == "hilo").ToArray()) W.Remove(d.id); // duvar ve zemin görünsün
            yield return Quiet;
            Hud.I.ClosePanels();
            Click(Root.Q(className: "bl").Q(className: "btn")); // dükkânı kapat
            yield return Quiet;

            // ---------- panel ----------
            G.Set(Stat.Cash, 250, "Test");
            Click(MenuButton("Venue"));
            yield return 40;
            Shot("panel_poor");
            Fits("panel_poor");
            G.Set(Stat.Cash, 9000, "Test");
            yield return 40;
            Shot("panel_before");
            Fits("panel_before");
            Click(MenuButton("Venue"));
            yield return 5;

            // ---------- her tadilatın öncesi ve sonrası ----------
            foreach (var r in VenueNumbers.Renovations)
            {
                string name = r.kind.ToString().ToLowerInvariant();
                yield return Look(r.kind);
                Shot(name + "_1_before");
                int cash = G.Cash, price = Works.Price(r); // ilkinden sonraki yarı fiyatına (Goals)
                Click(MenuButton("Venue"));
                yield return 5;
                Click(BuyButton(r));
                yield return 5;
                if (r.kind != RenovationKind.Electricity) { Check(!Renovation.Has(r.kind) && G.Cash == cash, $"{r.name} tek basışta alındı"); Click(BuyButton(r)); yield return 5; } // ilk basış sorar
                if (r.kind == RenovationKind.Electricity) // makine satılmayan ilk mekânda alınmaz (#417); izine bakmak için elle yapılır
                {
                    Check(!Renovation.Has(r.kind) && G.Cash == cash && Toast == "Useful from venue 2", $"ilk mekânda elektrik satıldı: {Toast}");
                    Shot("panel_wiring_shut");
                    W.data.works.Add(r.kind.ToString()); W.Rebuild(); G.Set(Stat.Cash, cash - price, "Test");
                }
                Check(Renovation.Has(r.kind) && G.Cash == cash - price, $"{r.name} alınamadı: {G.Cash}");
                if (r.kind == RenovationKind.Walls) { yield return 30; Shot("panel_bought"); }
                Click(MenuButton("Venue"));
                yield return Look(r.kind);
                yield return 150; // uyarı yazısı kaybolsun
                Shot(name + "_half");
                Works.DayStart(); // sabah olur, işçiler gider (#962)
                yield return Quiet;
                Shot(name + "_2_after");
            }
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("all_done");
            Click(MenuButton("Venue"));
            yield return 40;
            Shot("panel_after");
            Fits("panel_after");
            Click(MenuButton("Venue"));
            yield return 5;
            for (int i = 1; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; Shot("done_turn" + i); }
            IsoCamera.I.Turn(1);

            // tek tek de alınabilir: yalnız kendi izi kaybolur
            foreach (var only in new[] { RenovationKind.Walls, RenovationKind.Paint, RenovationKind.Floor })
            {
                W.data.works.Clear();
                W.data.room.floor = only == RenovationKind.Floor ? 4 : 7;
                W.data.works.Add(only.ToString());
                W.Rebuild();
                yield return Quiet;
                Shot("only_" + only.ToString().ToLowerInvariant());
            }

            // odalarla, dolu salon
            W.data.works.Clear();
            W.data.room.floor = 7;
            W.Rebuild();
            Check(G.Find<Rooms>().WhyNot(RoomDefs.Of(RoomKind.Toilet)) == "Needs plumbing first", "susuz tuvalet satılıyor");
            Works.Buy(Renovation.Of(RenovationKind.Water));
            foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front }) { G.Set(Stat.Cash, 9000, "Test"); Check(G.Find<Rooms>().Buy(RoomDefs.Of(k)), $"{k} alınamadı"); }
            Put("hilo", -1.6f, 1.2f);
            Put("barbut", -.9f, -2.2f);
            Put("jukebox", 3.6f, .8f, 90);
            Put("rug", .2f, -.2f);
            Put("neon", 0, 0, 0, d => { d.host = -2; d.u = -2.4f; d.h = 1.9f; });
            yield return Quiet;
            Shot("rooms_1_before");
            Click(MenuButton("Venue"));
            yield return 40;
            Shot("panel_mixed");
            Fits("panel_mixed");
            Click(MenuButton("Venue"));
            foreach (var r in VenueNumbers.Renovations) { G.Set(Stat.Cash, 9000, "Test"); if (!Works.Buy(r) && !Renovation.Has(r.kind)) W.data.works.Add(r.kind.ToString()); }
            W.Rebuild();
            yield return Quiet;
            yield return 100;
            Shot("rooms_2_after");
            string saved = JsonUtility.ToJson(W.data);
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(JsonUtility.ToJson(W.data) == saved && Renovation.Done == 5, "kayıttan açılan salon aynı değil");
            Shot("loaded");

            // panelde yazan, gecenin kullandığı
            var staff = G.Find<Staff>();
            staff.ForceHire(Role.Dealer);
            staff.ForceHire(Role.Janitor);
            staff.ForceHire(Role.Guard);
            foreach (var (t, w) in W.data.items.Where(Staff.NeedsDealer).Zip(staff.All.Where(w => w.Role == Role.Dealer), (t, w) => (t, w)).ToArray()) staff.Assign(w, t.id);
            var total = VenueStats.Five.ToDictionary(v => v.name, v => Stats.Total(v));
            G.OpenNight();
            var plan = G.Find<NightShift>().Sim.Plan;
            Check(plan.comfort == total["Comfort"] && plan.tables.Where(t => t.open).Sum(t => t.seats) == total["Capacity"], $"panel {total["Comfort"]}/{total["Capacity"]}, hesap {plan.comfort}");
            while (G.Phase == Phase.Night && G.Clock < 20) yield return 1;
            // açık kart saati durdurur; ortak gezinti onu kendisi cevaplar, yoksa gece hiç bitmezdi
            float stop = G.Clock;
            G.Find<Events>().Open("1.3");
            Check(G.Find<Events>().Card != null && Sim.Hold && Sim.Dt == 0, "kart geceyi durdurmadı");
            yield return 10;
            Check(G.Find<Events>().Card == null && !Sim.Hold, "gezinti kartı cevaplamadı");
            yield return 20;
            Check(G.Clock > stop, "karttan sonra saat yürümüyor");
            Shot("night");
            G.SkipNight();
            yield return 5;

            // ---------- ikinci mekân: elektriksiz makineler ----------
            G.NextDay();
            G.OpenMap();
            yield return 5;
            G.Set(Stat.Cash, 60000, "Test");
            G.MoveIn(VenueDefs.Of(2).Make(), 6000);
            Check(Renovation.Done == 0, "yeni mekân tadilatlı geldi");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return Quiet;
            Shot("club_1_before");
            Put("fortune", -4, 3);
            yield return 5;
            Check(Renovation.PowerNote() == null, "tek çark elektriksiz: " + Renovation.PowerNote());
            Put("slot", 1, 5, 0, d => d.len = 3);
            yield return 20;
            Check(Toast.StartsWith("No power") && Root.Q(className: "bubble") != null, "elektriksiz sıra söylenmedi: " + Toast);
            Shot("no_power_toast");
            BuildController.I.Select(W.items[W.data.items[^1].id]);
            yield return 100;
            Shot("no_power_item");
            BuildController.I.BeginPlace(Catalog.Get("neon")); // alınmadan önce ne katacağı
            yield return 30;
            Shot("neon_offer");
            BuildController.I.Cancel();
            BuildController.I.Select(null);
            Click(MenuButton("Venue"));
            yield return 40;
            Shot("panel_no_power");
            Fits("panel_no_power");
            Click(MenuButton("Venue"));

            // çark ve roket çalışır; sıra sığmaz, mayın üçüncü kalır: ekranı gündüz de gece de karanlık
            Put("rocket", 4.2f, 5);
            Put("mines", 5.6f, 5);
            var on = W.items[W.data.items[^2].id];
            var dark = W.items[W.data.items[^1].id];
            yield return 200;
            Check(on.Screen.On && !dark.Screen.On && G.OutOfUse(dark.data) == "No power", "gündüz ekranlar yanlış");
            IsoCamera.I.target = new Vector3(5.6f, 0, 5.6f);
            IsoCamera.I.size = 3.4f;
            yield return Quiet;
            Shot("no_power_day");
            G.Set(Stat.Reputation, 90, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Phase == Phase.Night && G.Clock < 26) yield return 1;
            G.Click(dark);
            yield return 20;
            Check(on.Screen.On && !dark.Screen.On && G.Find<NightShift>().Sim.Plan.tables.Find(t => t.id == dark.data.id).hands == 0, "gece ekranlar yanlış");
            Shot("no_power_night");
            G.SkipNight();
            yield return 5;
            G.NextDay();
            G.Set(Stat.Cash, 60000, "Test");
            IsoCamera.I.Frame();
            yield return Quiet;
            foreach (var r in VenueNumbers.Renovations)
            {
                Works.Buy(r);
                yield return Quiet;
                if (r.kind is RenovationKind.Walls or RenovationKind.Floor) Shot("club_" + r.kind.ToString().ToLowerInvariant());
            }
            Check(W.data.items.All(d => G.OutOfUse(d) == null), "elektrik geldi, makine çalışmıyor");
            yield return 100;
            Shot("club_2_after");
            GameRunner.I.ToMenu();
            yield return 4;

            // eski modlar eskisi gibi
            GameRunner.I.OpenFree();
            yield return Quiet;
            Shot("old_free");
            Story.I.NewGame(1);
            yield return Quiet;
            Shot("old_backroom");
            Sheet();
        }

        /// Yarım kalan tadilat (#962): üç mekânda ilk gün, gece ve ertesi sabah. Resimler Builds/reno_half_*.png.
        [MenuItem("Casino/Yarım Tadilat Galerisi")]
        public static void RunHalf() => PlayGallery.Run("YARIM", HalfWalk);

        static IEnumerator HalfWalk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            foreach (int tier in new[] { 1, 2, 3 })
            {
                G.Find<Moving>().Jump(tier);
                yield return 5;
                IntroStage.I.End();
                G.Find<FirstNight>().Again(false);
                G.Find<Tycoon.Events>().Data.waiting.Clear();
                G.Set(Stat.Cash, 90000, "Test");
                Hud.I.ClosePanels();
                yield return Quiet;
                Shot($"half_{tier}_0_before");
                foreach (var r in VenueNumbers.Renovations)
                {
                    if (tier == 1 && r.kind == RenovationKind.Electricity) continue;
                    Check(Works.Buy(r), $"{tier}: {r.name} alınamadı: {Works.WhyNot(r)}");
                    if (r.kind != RenovationKind.Walls) continue;
                    yield return Quiet;
                    Shot($"half_{tier}_1_walls");
                }
                TycoonHud.I.CloseWindow();
                yield return 200;
                Shot($"half_{tier}_2_all");
                Check(GameObject.Find("WorkTools") && Works.ToolSpots.Count > 3, $"{tier}: takımlar yok, {Works.ToolSpots.Count} yer");
                if (tier == 2)
                {
                    GameRunner.I.ToMenu();
                    yield return 5;
                    GameRunner.I.Continue();
                    SaveUI.CloseOverlay();
                    yield return Quiet;
                    Check(GameObject.Find("WorkTools") && Renovation.Half(RenovationKind.Walls), "kayıttan sonra yarım iş yok");
                    Shot("half_2_3_loaded");
                }
                G.Find<Rooms>().OpenAll();
                if (tier == 2) ClubVenue.Furnish(G);
                if (tier == 3) CasinoVenue.Furnish(G);
                if (tier == 1) { Put("hilo", -1.6f, 1.2f); }
                Works.HalfAll();
                yield return Quiet;
                Shot($"half_{tier}_4_full");
                G.SkipNight();
                yield return 5;
                G.NextDay();
                yield return Quiet;
                TycoonHud.I.CloseWindow();
                yield return 5;
                Check(!GameObject.Find("WorkTools") && !Renovation.Half(RenovationKind.Walls), $"{tier}: sabah yarım iş kalkmadı");
                Shot($"half_{tier}_5_morning");
            }
        }

        const int Quiet = 70;

        /// Tadilatın kendi izine yakından bakar.
        static int Look(RenovationKind kind)
        {
            var (at, size) = kind switch
            {
                RenovationKind.Walls => (new Vector3(2.6f, 1.5f, 2.6f), 3.6f),
                RenovationKind.Floor => (new Vector3(-.2f, 0, -.4f), 4),
                RenovationKind.Electricity => (new Vector3(2.5f, 2.3f, 4), 2.9f),
                RenovationKind.Water => (new Vector3(4.5f, 1.9f, 1), 2.6f),
                _ => (new Vector3(-1.2f, 1.2f, .7f), 5.6f),
            };
            // kamera yere bakar: yüksekteki nokta ekranın ortasına gelsin diye hedef arkaya kayar
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + new Vector3(1, 0, 1).normalized * (at.y / Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad));
            IsoCamera.I.size = size;
            return Quiet;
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

        static VisualElement BuyButton(RenovationDef r) => Root.Query(className: "vs-work").ToList().Find(c => c.Q<Label>(className: "vs-name").text == r.name)?.Q(className: "vs-buy");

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
                var need = l.MeasureTextSize(l.text, r.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if (wraps ? need.y > r.height + 1 : one.x > r.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > box.xMax || l.worldBound.yMax > box.yMax - 8) Problems.Add($"{name}: '{l.text}' pencereden taşıyor");
            }
            Debug.Log($"TADILAT {name}: ekran {screen.width:0}x{screen.height:0}, pencere {box.width:0}x{box.height:0}");
        }

        // ---------- PR'daki tek resim ----------
        /// Beş tadilat alt alta: solda önce, sağda sonra.
        static void Sheet()
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            const int w = 640, h = 330, gap = 8;
            var all = VenueNumbers.Renovations;
            var sheet = new Texture2D(w * 2 + gap, (h + gap) * all.Length - gap, TextureFormat.RGB24, false);
            sheet.SetPixels32(Enumerable.Repeat(new Color32(20, 28, 38, 255), sheet.width * sheet.height).ToArray());
            for (int i = 0; i < all.Length; i++)
                for (int side = 0; side < 2; side++)
                {
                    var t = new Texture2D(2, 2);
                    t.LoadImage(File.ReadAllBytes(Path.Combine(dir, $"reno_{all[i].kind.ToString().ToLowerInvariant()}_{(side == 0 ? "1_before" : "2_after")}.png")));
                    int x0 = (t.width - w) / 2, y0 = (t.height - h) / 2 + 20; // ekranın ortası, arayüzsüz
                    sheet.SetPixels(side * (w + gap), (all.Length - 1 - i) * (h + gap), w, h, t.GetPixels(x0, y0, w, h));
                    Object.DestroyImmediate(t);
                }
            File.WriteAllBytes(Path.Combine(dir, "reno_sheet.png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
