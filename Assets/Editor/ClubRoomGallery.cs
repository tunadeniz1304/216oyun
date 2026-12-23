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
    /// Kulübün odaları (#332): hepsini pencereden alır, döşer, dolu gecede kimin nereye girdiğini sayar, baskında tünelden kaçırır.
    /// Resimler Builds/clubroom_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class ClubRoomGallery
    {
        class MoreVips : GameSystem { public override void Mods(ModSheet m) => m.Add(VipRoom.Guests, 6, "Gallery"); }

        const int Quiet = 70;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static NightSim Sim => G.Find<NightShift>().Sim;
        static readonly RoomKind[] Six = { RoomKind.Toilet, RoomKind.Bar, RoomKind.SlotHall, RoomKind.Vault, RoomKind.Vip, RoomKind.SecretEntrance };
        static void Shot(string name) => PlayGallery.Shot("clubroom_" + name);

        [MenuItem("Casino/Kulüp Odaları Galerisi")]
        public static void Run() => PlayGallery.Run("KULUPODA", Walk);
        /// Yalnız odaların görünüşü: şekil çizerken kısa tur.
        public static void Looks() => PlayGallery.Run("KULUPODA", LooksOnly);

        static IEnumerator LooksOnly()
        {
            for (var e = ToTheClub(); e.MoveNext();) yield return e.Current;
            G.Find<Rooms>().OpenAll();
            G.Find<Renovation>().DoAll();
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("look_all");
            for (var e = Near("look"); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator ToTheClub()
        {
            GameRunner.I.StartNew();
            yield return 3;
            G.Find<Moving>().Jump(2);
            IntroStage.I.End();
            G.Core.seed = 332;
            G.Set(Stat.Cash, 30000, "Test");
            yield return 5;
        }

        /// Her oda ve kapının önü yakından.
        static IEnumerator Near(string name)
        {
            foreach (var kind in Six)
            {
                var r = Rooms.Area(kind).Value;
                yield return At(new Vector3(r.center.x, 0, r.center.y + .3f), 2.7f);
                Shot($"{name}_{kind.ToString().ToLowerInvariant()}");
            }
            yield return At(new Vector3(-10, 0, 0), 3);
            Shot($"{name}_front");
            IsoCamera.I.Frame();
        }
        static int At(Vector3 at, float size) { IsoCamera.I.target = at; IsoCamera.I.size = size; return Quiet; }

        static IEnumerator Walk()
        {
            for (var e = ToTheClub(); e.MoveNext();) yield return e.Current;

            // ---------- pencere ----------
            Shot("0_before");
            G.Set(Stat.Cash, 2300, "Test");
            Click(MenuButton("Rooms"));
            for (var e = Panel("1_panel_poor"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 30000, "Test");
            for (var e = Panel("1_panel_rich"); e.MoveNext();) yield return e.Current;
            Check(G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), "tesisat alınamadı");
            yield return 4;

            // ---------- tek tek alma, göstergedeki etkisi ----------
            float Total(string name) => G.Find<VenueStats>().Total(VenueStats.Five.First(v => v.name == name));
            var gains = new Dictionary<RoomKind, (string value, float by)> { [RoomKind.SlotHall] = ("Appeal", 3), [RoomKind.Vault] = ("Security", 5), [RoomKind.SecretEntrance] = ("Privacy", 8), [RoomKind.Front] = ("Privacy", 10), [RoomKind.Toilet] = ("Comfort", 4) };
            foreach (var kind in Six.Append(RoomKind.Front))
            {
                int cash = G.Cash;
                float was = gains.TryGetValue(kind, out var g) ? Total(g.value) : 0;
                bool plain = Rooms.Def(kind).outside || Rooms.Sizes(kind).Length == 1; // iki boylu odayı tablodaki ölçüyle alır: eşyaları ona göre (seçim: RoomOrderGallery)
                if (!plain) G.Find<Rooms>().Buy(Rooms.Def(kind));
                else Click(BuyButton(kind));
                yield return 4;
                if (plain) Click(BuyButton(kind)); // ikinci tık onaylar
                yield return 6;
                Check(Rooms.Has(kind) && G.Cash == cash - Rooms.Def(kind).price, $"{kind} alınamadı: {G.Cash}");
                if (g.value != null) Check(Total(g.value) == was + g.by, $"{kind}: {g.value} {was} -> {Total(g.value)}");
                if (kind == RoomKind.Vault) { yield return Quiet; Shot("1_panel_some"); }
            }
            for (var e = Panel("1_panel_all"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("Rooms"));
            yield return 4;
            Click(MenuButton("Venue"));
            yield return Quiet;
            Shot("2_values");
            Click(MenuButton("Venue"));
            Check(G.Find<Staff>().WhyLocked(Role.Accountant) == null, "kasa odası varken muhasebeci alınamıyor");

            // ---------- boş ve tadilatsız, sonra yenilenmiş ----------
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("3_empty_old");
            G.Find<Renovation>().DoAll();
            for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1;
            Shot("3_empty_day");
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return Quiet; if (i < 3) Shot($"3_empty_turn{i + 1}"); }

            // ---------- döşenmiş ----------
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return Quiet;
            Shot("4_day");
            Size(1920, 1080);
            yield return Quiet;
            Shot("4_day_1080");
            Size(1280, 720);
            for (var e = Near("4_day"); e.MoveNext();) yield return e.Current;
            BuildController.I.Select(W.items.Values.First(p => p.data.type == "blackjack" && VipRoom.Holds(p.data)));
            yield return Quiet;
            Shot("4_vip_table_panel");
            BuildController.I.Select(null);

            // ---------- kayıt ----------
            string venue = JsonUtility.ToJson(G.Venue);
            GameRunner.I.ToMenu();
            yield return 10;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(JsonUtility.ToJson(G.Venue) == venue && Rooms.Owned.Count == 6 && Rooms.Has(RoomKind.Front), "kayıttan sonra odalar değişti");

            // ---------- dolu gece ----------
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Systems.Add(new MoreVips()); // VIP oda bir ara dolu görünsün
            G.Set(Stat.Reputation, 90, "Test");
            G.Set(Stat.Cash, 40000, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            var floor = G.Find<NightFloor>();
            var seen = new Dictionary<RoomKind, HashSet<Agent>>();
            var vips = new HashSet<Agent>(); // hesabı bitip bara uğramak için kalkan VIP de tanınsın
            int wrong = 0, planned = 0, sat = 0;
            bool nearDone = false;
            int full = 0; // VIP oda dolunca kamera oraya döner; bu kadar kare sonra resim
            IEnumerator near = null;
            while (G.Phase == Phase.Night && !(nearDone && G.Clock > 45))
            {
                if (Events.Lives.FirstOrDefault(e => e.what.Id == "2.5") is { } burst) Events.Attend(burst); // su basan odaya kimse giremez
                foreach (var a in Crowd.I.all)
                {
                    if (a.worker != null || Rooms.At(a.Pos2) is not { } at) continue;
                    if (!seen.TryGetValue(at, out var who)) seen[at] = who = new HashSet<Agent>();
                    who.Add(a);
                    if (floor.GuestOf(a) is { vip: true }) vips.Add(a);
                    if (!RoomDefs.Of(at).shut || a.role != Role.Guest) continue;
                    if (floor.GuestOf(a) is { } g && VipRoom.MayEnter(g, a.Pos2) || floor.GuestOf(a) == null && (a.wantsOut || at == RoomKind.Vip && vips.Contains(a))) continue;
                    if (wrong++ < 3) Problems.Add($"{at} odasında işi olmayan biri: {a.role} {a.StateName}");
                }
                int now = Crowd.I.all.Count(a => a.role == Role.Guest && a.Using && a.seat != null && VipRoom.Holds(a.seat.item.data)); // duvar dibindeki koltuk da sayılsın
                sat = Mathf.Max(sat, now);
                planned = Mathf.Max(planned, Sim.Inside.Count(x => x.vip && x.table is { vip: true }));
                if (full == 0 && near == null && now >= 4) { var r = Rooms.Area(RoomKind.Vip).Value; At(new Vector3(r.center.x, 0, r.center.y), 3.2f); full = Time.frameCount; }
                if (full > 0 && Time.frameCount > full + 40) { Shot("5_vip_full"); IsoCamera.I.Frame(); full = -1; }
                if (near == null && (full < 0 && G.Clock > 30 || full == 0 && G.Clock > 42)) { Shot("5_night"); near = Near("5_night"); }
                if (near != null && !nearDone) nearDone = !near.MoveNext();
                yield return near != null && !nearDone ? 6 : 1; // yakın çekimlerde kamera otururken de sayım sürsün
            }
            IsoCamera.I.Frame();
            yield return 30;
            Size(1920, 1080);
            yield return 20;
            Shot("5_night_1080");
            Size(1280, 720);
            yield return 5;
            Debug.Log($"KULUPODA gece: {Sim.Guests.Count} müşteri, VIP {Sim.Guests.Count(g => g.vip)}, aynı anda oturan en çok {sat} (hesapta {planned}). Odalara giren: {string.Join(", ", seen.Select(x => $"{x.Key} {x.Value.Count}"))}");
            Check(full == -1, "VIP oda dolmadı");
            Check(seen.TryGetValue(RoomKind.Vip, out var rich) && rich.Count > 0, "VIP odaya kimse gelmedi");
            Check(seen.TryGetValue(RoomKind.SlotHall, out var slots) && slots.Count > 3, "slot salonu boş");
            Check(Sim.Guests.All(g => g.vip || g.table is not { vip: true }), "sıradan müşteri VIP masasında");
            Check(Crowd.I.all.Any(a => a.worker?.Role == Role.Accountant && Rooms.At(a.Pos2) == RoomKind.Vault), "muhasebeci kasa odasında değil");

            // ---------- baskın: gizli çıkış ----------
            KeepCard = true;
            G.Set(Stat.Heat, 90, "Test");
            int inside = Sim.Inside.Count;
            Check(inside > 10, $"baskında içeride {inside} kişi");
            for (int i = 0; i < 40; i++)
            {
                if (Events.Card != null) { Events.Continue(); }
                Check(Events.Try("5.4") == null, "baskın çağrılamadı");
                if (i == 0) { yield return Quiet; Shot("6_raid_card"); }
                G.Set(Stat.Cash, 40000, "Test");
                inside = Sim.Inside.Count;
                Events.Pick("backdoor");
                if (Events.Card?.result != null) break;
                Events.Pick("lawyer");
                Events.Continue();
                yield return 1;
            }
            Check(Events.Card?.result != null && Sim.Inside.Count == 0, $"gizli çıkış tutmadı, içeride {Sim.Inside.Count}");
            yield return 20;
            Shot("6_raid_result");
            var exit = G.Find<SecretExit>();
            Check(exit.Running && exit.Escaped >= inside * .8f, $"kaçan {exit.Escaped}, içerideki {inside}");
            Events.Continue();
            float from = Time.unscaledTime;
            int left = Crowd.I.all.Count(a => a.role == Role.Guest);
            var at2 = new[] { .5f, 1.4f, 2.4f, 3.4f, 4.6f, 6 };
            int k = 0, most = 0;
            while (exit.Running && Time.unscaledTime < from + 20)
            {
                most = Mathf.Max(most, Crowd.I.all.Count(a => a.role == Role.Guest && Rooms.At(a.Pos2) == RoomKind.SecretEntrance));
                if (k < at2.Length && Time.unscaledTime - from > at2[k]) Shot($"7_escape_{++k}");
                yield return 1;
            }
            int still = Crowd.I.all.Count(a => a.role == Role.Guest);
            Debug.Log($"KULUPODA kaçış: {left} beden, görüntü {Time.unscaledTime - from:0.0} sn, gizli girişte aynı anda en çok {most}, kalan {still}: {string.Join(", ", Crowd.I.all.Where(a => a.role == Role.Guest).Select(a => $"{a.StateName} {Rooms.At(a.Pos2)} {a.body.look.guest} hesapta {G.Find<NightFloor>().GuestOf(a)?.why.ToString() ?? "yok"}, çıkıyor {a.wantsOut}"))}");
            Check(!exit.Running && most > 2, "kaçış görüntüsü bitmedi ya da gizli girişe kimse girmedi");
            Check(G.Phase == Phase.Night && !G.Find<Police>().Raiding, "baskından sonra gece sürmüyor");
            yield return 60;
            Shot("7_escape_after");
            for (float t = Time.unscaledTime + 6; Time.unscaledTime < t && G.Phase == Phase.Night;) yield return 1;
            Shot("7_escape_new_guests");
            KeepCard = false;
            G.SkipNight();
            yield return Quiet;
            Shot("8_report");
            G.NextDay();
            yield return 6;

            // ---------- F1 ----------
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            var list = Root.Q(className: "he-dev").Q<ScrollView>();
            list.ScrollTo(Root.Q(className: "he-dev").Query<Label>().ToList().Find(l => l.text == "VIP guests tonight"));
            yield return Quiet;
            Shot("9_f1");
            dev.Toggle();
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
