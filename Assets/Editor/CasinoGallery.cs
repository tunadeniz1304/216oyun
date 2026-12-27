using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kumarhane (#338): boş ve döşenmiş salon, oda penceresi, dolu gece, odalar, ön yüz, üç mekân yan yana ve kayıt.
    /// Resimler Builds/casino_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class CasinoGallery
    {
        class MoreVips : GameSystem { public override void Mods(ModSheet m) => m.Add(VipRoom.Guests, 6, "Gallery"); }

        const int Quiet = 70;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static NightSim Sim => G.Find<NightShift>().Sim;
        static readonly RoomKind[] Seven = { RoomKind.Toilet, RoomKind.Vip, RoomKind.Bar, RoomKind.Stage, RoomKind.SlotHall, RoomKind.Vault, RoomKind.SecretEntrance };
        static void Shot(string name) => PlayGallery.Shot("casino_" + name);

        [MenuItem("Casino/Kumarhane Galerisi")]
        public static void Run() => PlayGallery.Run("KUMARHANE", Walk);
        /// Yalnız görünüş: şekil çizerken kısa tur.
        public static void Looks() => PlayGallery.Run("KUMARHANE", LooksOnly);

        static IEnumerator LooksOnly()
        {
            for (var e = ToTheCasino(); e.MoveNext();) yield return e.Current;
            G.Find<Renovation>().DoAll();
            G.Find<Rooms>().OpenAll();
            G.Set(Stat.Cash, 80000, "Test");
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("look_day");
            for (var e = Near("look_day"); e.MoveNext();) yield return e.Current;
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            Shot("look_night");
            for (var e = Near("look_night"); e.MoveNext();) yield return e.Current;
        }

        /// Kasa bankosu, kasiyerleri ve yan yana slot sıraları: önce kumarhane, sonra kulüp (#647).
        public static void Cage() => PlayGallery.Run("KUMARHANE KASA", CageOnly);

        static IEnumerator CageOnly()
        {
            for (var e = ToTheCasino(); e.MoveNext();) yield return e.Current;
            G.Find<Rooms>().OpenAll();
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            Root.style.display = DisplayStyle.None;
            var bank = W.items.Values.First(i => i.data.type == "cashier");
            // müşteri gece bankoya uğramadan çıkıyor (SendOut): resim için oturanlardan her gişeye biri konur
            var windows = bank.seats.Where(s => s.spec.kind == SeatKind.Stand).ToList();
            var guests = Crowd.I.all.Where(a => a.role == Role.Guest && a.Seated).Take(windows.Count).ToList();
            for (int i = 0; i < guests.Count; i++) { guests[i].seat.user = null; guests[i].StartAt(windows[i]); }
            yield return 30;
            Hud.I.SetSpeed(0);
            foreach (var w in windows) Check(bank.seats.Any(s => s.spec.kind == SeatKind.Cashier && s.user && s.user.Using && s.spec.pos.x == w.spec.pos.x), $"{w.spec.pos.x:0.0} gişesinde kasiyer yok");
            foreach (var s in bank.seats) Debug.Log($"KUMARHANE KASA koltuk {s.spec.kind} x {s.spec.pos.x:0.0}: {(s.user ? s.user.role + " " + s.user.StateName : "boş")}");
            for (int turn = 0; turn < 4; turn++)
            {
                yield return At(Ground(bank.transform.position + Vector3.up * .9f), 1.9f);
                Shot("cage_" + turn);
                IsoCamera.I.Turn(1);
            }
            yield return At(Ground(bank.transform.position + Vector3.up * .9f), 5.5f);
            Shot("cage_far");
            yield return At(Ground(new Vector3(-6.6f, .8f, 6.4f)), 3.3f);
            Shot("cage_slots");
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("cage_full");
            Hud.I.SetSpeed(1);

            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            Hud.I.SetSpeed(1);
            G.Set(Stat.Cash, 80000, "Test");
            yield return 5;
            Check(ClubVenue.Furnish(G) == 0, "kulüp sığmadı");
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            yield return At(Ground(new Vector3(-.3f, .8f, 5.4f)), 6);
            Shot("cage_club");
            foreach (float x in new[] { -7.2f, 6.7f }) { yield return At(Ground(new Vector3(x, .8f, 5.4f)), 2.4f); Shot("cage_club" + (x < 0 ? "_left" : "_right")); }
            Root.style.display = DisplayStyle.Flex;
        }
        /// Havadaki noktanın kamerada üstüne düştüğü zemin: kamera zemindeki bir noktaya bakar.
        static Vector3 Ground(Vector3 at) { var f = Quaternion.Euler(IsoCamera.Pitch, IsoCamera.I.Yaw, 0) * Vector3.forward; return at - f * (at.y / f.y); }

        /// Dolu gecenin kare süresi, baskın ve tünelden kaçış.
        public static void Raid() => PlayGallery.Run("KUMARHANE BASKIN", RaidOnly);

        static IEnumerator RaidOnly()
        {
            for (var e = ToTheCasino(); e.MoveNext();) yield return e.Current;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Find<CityNights>().Data.holiday = G.Night;
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Frame();
            while (G.Clock < 38 && G.Phase == Phase.Night) yield return 1;
            int frames = Time.frameCount;
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < 200; i++) yield return 1;
            Debug.Log($"KUMARHANE BASKIN kare: {(Time.realtimeSinceStartup - from) * 1000 / (Time.frameCount - frames):0.0} ms, {Crowd.I.all.Count} insan");

            KeepCard = true;
            G.Set(Stat.Heat, 90, "Test");
            int inside = 0;
            for (int i = 0; i < 40; i++)
            {
                if (Events.Card != null) Events.Continue();
                Check(Events.Try("5.4") == null, "baskın çağrılamadı");
                G.Set(Stat.Cash, 40000, "Test");
                inside = Sim.Inside.Count;
                Events.Pick("backdoor");
                if (Events.Card?.result != null) break;
                Events.Pick("lawyer");
                Events.Continue();
                yield return 1;
            }
            Check(inside > 40 && Events.Card?.result != null && Sim.Inside.Count == 0, $"gizli çıkış tutmadı, içeride {Sim.Inside.Count}");
            var exit = G.Find<SecretExit>();
            Check(exit.Running && exit.Escaped >= inside * .8f, $"kaçan {exit.Escaped}, içerideki {inside}");
            Events.Continue();
            from = Time.unscaledTime;
            var at = new[] { 1.4f, 3.4f, 6 };
            int k = 0, most = 0;
            while (exit.Running && Time.unscaledTime < from + 20)
            {
                most = Mathf.Max(most, Crowd.I.all.Count(a => a.role == Role.Guest && Rooms.At(a.Pos2) == RoomKind.SecretEntrance));
                if (k < at.Length && Time.unscaledTime - from > at[k]) Shot($"7_escape_{++k}");
                yield return 1;
            }
            Debug.Log($"KUMARHANE BASKIN kaçış: {exit.Escaped} kişi, {Time.unscaledTime - from:0.0} sn, gizli girişte aynı anda en çok {most}, kalan {Crowd.I.all.Count(a => a.role == Role.Guest)}");
            Check(!exit.Running && most > 2, "kaçış görüntüsü bitmedi ya da gizli girişe kimse girmedi");
            Check(G.Phase == Phase.Night && !G.Find<Police>().Raiding, "baskından sonra gece sürmüyor");
            KeepCard = false;
        }

        static IEnumerator ToTheCasino()
        {
            GameRunner.I.StartNew();
            yield return 3;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 338;
            G.Set(Stat.Cash, 80000, "Test");
            yield return 5;
        }

        static IEnumerator Night()
        {
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 90, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            while (G.Clock < 35 && G.Phase == Phase.Night) yield return 1;
        }

        /// Her oda, kapının önü ve salonun iki köşesi yakından.
        static IEnumerator Near(string name)
        {
            foreach (var kind in Seven)
            {
                var r = Rooms.Area(kind).Value;
                yield return At(new Vector3(r.center.x, 0, r.center.y + .3f), 2.9f);
                Shot($"{name}_{kind.ToString().ToLowerInvariant()}");
            }
            yield return At(new Vector3(-CasinoVenue.Width / 2, 0, 0), 3.2f);
            Shot($"{name}_front");
            yield return At(new Vector3(-7, 0, 4), 4.2f);
            Shot($"{name}_wall");
            yield return At(new Vector3(9, 0, 3), 4.2f);
            Shot($"{name}_corner");
            IsoCamera.I.Frame();
            yield return 20;
        }
        static int At(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; return Quiet; }

        static IEnumerator Sizes(string name)
        {
            yield return Quiet;
            Shot(name);
            Size(1920, 1080);
            yield return Quiet;
            Shot(name + "_1080");
            Size(1280, 720);
            yield return 20;
        }

        static IEnumerator Walk()
        {
            for (var e = ToTheCasino(); e.MoveNext();) yield return e.Current;

            // ---------- boş ve tadilatsız, sonra yenilenmiş ----------
            IsoCamera.I.Frame();
            for (var e = Sizes("0_empty_old"); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; if (i < 3) Shot($"0_empty_old_turn{i + 1}"); }

            // ---------- pencere ----------
            G.Set(Stat.Cash, 2300, "Test");
            Click(MenuButton("Rooms"));
            for (var e = Panel("1_panel_poor"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 80000, "Test");
            for (var e = Panel("1_panel_rich"); e.MoveNext();) yield return e.Current;
            Check(G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), "tesisat alınamadı");
            yield return 4;
            foreach (var kind in Seven.Append(RoomKind.Front))
            {
                int cash = G.Cash, price = Rooms.PriceOf(Rooms.Def(kind), 0); // fiyat mekâna göre değişir
                bool plain = Rooms.Def(kind).outside || Rooms.Sizes(kind).Length == 1; // iki boylu odayı tablodaki ölçüyle alır: eşyaları ona göre (seçim: RoomOrderGallery)
                if (!plain) G.Find<Rooms>().Buy(Rooms.Def(kind));
                else Click(BuyButton(kind));
                yield return 4;
                if (plain) Click(BuyButton(kind)); // ikinci tık onaylar
                yield return 6;
                Check(Rooms.Has(kind) && G.Cash == cash - price, $"{kind} alınamadı: {cash} - {price}, kalan {G.Cash}");
            }
            for (var e = Panel("1_panel_all"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Rooms"));
            yield return 4;

            G.Find<Renovation>().DoAll();
            for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1;
            IsoCamera.I.Frame();
            for (var e = Sizes("2_empty_day"); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; if (i < 3) Shot($"2_empty_turn{i + 1}"); }

            // ---------- döşenmiş ----------
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            IsoCamera.I.Frame();
            for (var e = Sizes("3_day"); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; if (i < 3) Shot($"3_day_turn{i + 1}"); }
            for (var e = Near("3_day"); e.MoveNext();) yield return e.Current;

            // ---------- kayıt ----------
            string venue = JsonUtility.ToJson(G.Venue);
            GameRunner.I.ToMenu();
            yield return 10;
            Check(Mood.I && !Mood.I.casino, "menüde kumarhane ışığı kaldı");
            GameRunner.I.Continue();
            yield return Quiet;
            Check(JsonUtility.ToJson(G.Venue) == venue && Rooms.Owned.Count == 7 && Rooms.Has(RoomKind.Front), "kayıttan sonra salon değişti");
            Check(W.data.room.look == CasinoVenue.Look, "kayıttan sonra görünüş");

            // ---------- dolu gece ----------
            G.Systems.Add(new MoreVips());
            G.Set(Stat.Cash, 80000, "Test");
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 90, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            var floor = G.Find<NightFloor>();
            var seen = Seven.ToDictionary(k => k, _ => new HashSet<Agent>());
            var vips = new HashSet<Agent>(); // hesabı bitip bara uğramak için kalkan VIP de tanınsın
            int wrong = 0;
            bool shot = false, nearDone = false;
            IEnumerator near = null;
            while (G.Phase == Phase.Night && !(nearDone && G.Clock > 50))
            {
                if (Events.Lives.FirstOrDefault(e => e.what.Id == "2.5") is { } burst) Events.Attend(burst);
                foreach (var a in Crowd.I.all)
                {
                    if (a.worker != null || Rooms.At(a.Pos2) is not { } at || at == RoomKind.Hall) continue;
                    if (seen.TryGetValue(at, out var who)) who.Add(a);
                    if (floor.GuestOf(a) is { vip: true }) vips.Add(a);
                    if (!RoomDefs.Of(at).shut || a.role != Role.Guest) continue;
                    if (floor.GuestOf(a) is { } g && VipRoom.MayEnter(g, a.Pos2) || floor.GuestOf(a) == null && (a.wantsOut || at == RoomKind.Vip && vips.Contains(a))) continue;
                    if (wrong++ < 3) Problems.Add($"{at} odasında işi olmayan biri: {a.role} {a.StateName}");
                }
                if (!shot && G.Clock > 30) { shot = true; Shot("4_night"); }
                if (shot && near == null && G.Clock > 32) near = Near("4_night");
                if (near != null && !nearDone) nearDone = !near.MoveNext();
                yield return near != null && !nearDone ? 6 : 1;
            }
            Check(nearDone, "gece yakın çekimlerden önce bitti");
            IsoCamera.I.Frame();
            yield return 30;
            Size(1920, 1080);
            yield return 30;
            Shot("4_night_full_1080");
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; if (i < 3) Shot($"4_night_turn{i + 1}"); }
            Size(1280, 720);
            yield return 5;
            Debug.Log($"KUMARHANE gece: {Sim.Guests.Count} müşteri, VIP {Sim.Guests.Count(g => g.vip)}. Odalara giren: {string.Join(", ", seen.Select(x => $"{x.Key} {x.Value.Count}"))}");
            foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.SlotHall, RoomKind.Vip, RoomKind.Stage }) Check(seen[k].Count > 0, $"{k} odasına kimse girmedi");
            Check(Sim.Guests.All(g => g.vip || g.table is not { vip: true }), "sıradan müşteri VIP masasında");
            Check(Sim.Plan.tables.Where(t => t.hands > 0).Select(t => t.type).Distinct().Count() == HouseEdge.Games.Length, "oynanan oyunlar: " + string.Join(", ", Sim.Plan.tables.Where(t => t.hands > 0).Select(t => t.type).Distinct()));
            Check(StageRoom.On && Crowd.I.all.Count(a => a.worker?.Role == Role.Singer && Rooms.At(a.Pos2) == RoomKind.Stage) == 2, "sanatçılar sahnede değil");
            Check(Crowd.I.all.Any(a => a.worker?.Role == Role.Accountant && Rooms.At(a.Pos2) == RoomKind.Vault), "muhasebeci kasa odasında değil");
            G.SkipNight();
            yield return Quiet;
            Shot("5_report");
            G.NextDay();
            yield return 6;

            // ---------- F1 ----------
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            var list = Root.Q(className: "he-dev").Q<ScrollView>();
            list.ScrollTo(Root.Q(className: "he-dev").Query<Label>().ToList().Find(l => l.text == "Frame"));
            yield return Quiet;
            Shot("6_f1");
            dev.Toggle();

            // ---------- üç mekân aynı turda, gece ----------
            GameRunner.I.StartNew();
            yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                Check(G.Find<Moving>().Jump(tier) == null && G.Venue.tier == tier, $"{tier}. mekâna geçilemedi");
                IntroStage.I.End();
                G.Core.seed = 338;
                G.Set(Stat.Cash, 80000, "Test");
                yield return 5;
                if (tier == 1)
                {
                    G.Find<Renovation>().DoAll();
                    var staff = G.Find<Staff>();
                    foreach (var (type, x, z) in new[] { ("hilo", -1.8f, 1.4f), ("barbut", 1.6f, -1.2f), ("jukebox", -3.4f, 3f), ("plant", 3.8f, 3f) })
                    {
                        var d = Catalog.Get(type).NewData();
                        (d.x, d.z) = (x, z);
                        W.ClampToRoom(d);
                        if (!W.CanPlace(d, out _)) continue;
                        W.Add(d);
                        if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), W.data.items[^1].id);
                    }
                }
                else if (tier == 2) Check(ClubVenue.Furnish(G) == 0, "kulüp sığmadı");
                else Check(CasinoVenue.Furnish(G) == 0, "kumarhane sığmadı");
                IsoCamera.I.Frame();
                yield return Quiet;
                for (var e = Night(); e.MoveNext();) yield return e.Current;
                yield return 20;
                Shot($"venue_{tier}");
                G.SkipNight();
                G.NextDay();
                yield return 10;
            }
            SideBySide("casino_venue_1", "casino_venue_2", "casino_venue_3", "casino_three");
        }

        /// Üç resmi yan yana tek resim yapar.
        static void SideBySide(string a, string b, string c, string to)
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            var parts = new[] { a, b, c }.Select(n => { var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(Path.Combine(dir, n + ".png"))); return t; }).ToArray();
            const int gap = 8;
            var all = new Texture2D(parts.Sum(p => p.width) + gap * 2, parts[0].height, TextureFormat.RGB24, false);
            all.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), all.width * all.height).ToArray());
            int x = 0;
            foreach (var p in parts) { all.SetPixels32(x, 0, p.width, p.height, p.GetPixels32()); x += p.width + gap; Object.DestroyImmediate(p); }
            File.WriteAllBytes(Path.Combine(dir, to + ".png"), all.EncodeToPNG());
            Object.DestroyImmediate(all);
        }

        static VisualElement BuyButton(RoomKind kind) => Root.Query(className: "rooms-card").ToList().Find(c => c.Q<Label>(className: "rooms-name").text == Rooms.Def(kind).name)?.Q(className: "rooms-buy");

        /// Oda penceresi üç ekran ölçüsünde: taşan ya da kesilen yazı var mı?
        static IEnumerator Panel(string name)
        {
            foreach (var (w, h, tail) in new[] { (1280, 720, ""), (1920, 1080, "_1080"), (1024, 768, "_4x3") })
            {
                Size(w, h);
                yield return Quiet;
                Shot(name + tail);
                Fits(name + tail);
            }
            Size(1280, 720);
            yield return 20;
        }

        static void Fits(string name)
        {
            var window = Root.Q(className: "he-window");
            if (window == null) { Problems.Add($"{name}: pencere yok"); return; }
            Rect screen = window.parent.worldBound, box = window.worldBound;
            if (box.xMin < screen.xMin || box.yMin < screen.yMin || box.xMax > screen.xMax || box.yMax > screen.yMax) Problems.Add($"{name}: pencere ekrandan taşıyor {box}");
            foreach (var l in window.Query<Label>().ToList())
            {
                var r = l.contentRect;
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var need = l.MeasureTextSize(l.text, wraps ? r.width : 0, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (wraps ? need.y > r.height + 1 : need.x > r.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > box.xMax || l.worldBound.yMax > box.yMax) Problems.Add($"{name}: '{l.text}' pencereden taşıyor");
            }
        }
    }
}
