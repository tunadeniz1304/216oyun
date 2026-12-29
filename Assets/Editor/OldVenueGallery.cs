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
    /// Eski mekânı (#333) oyunun içinde gezer: taşınma ekranındaki seçim, müdürlü ve müdürsüz geçiş, iki eski mekân,
    /// rapor satırı, harita kartının üç hâli ve sabah sorusu. Resimler Builds/old_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class OldVenueGallery
    {
        [MenuItem("Casino/Eski Mekân Galerisi")]
        public static void Run() => PlayGallery.Run("ESKI", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static OldVenues Old => G.Find<OldVenues>();
        static Staff Staff => G.Find<Staff>();
        static VisualElement MoveWindow => Root.Q(className: "move-window");
        static VisualElement MapCard => Root.Q(className: "map-card");
        static VisualElement Window => Root.Q(className: "old-window");
        static void Shot(string name) => PlayGallery.Shot("old_" + name);
        static List<string> Texts(VisualElement e) => e?.Query<Label>().ToList().Select(l => l.text).ToList() ?? new List<string>();
        static string Line(VenueData v) => string.Join(", ", G.Report.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == v.name).Select(l => l.amount));

        static IEnumerator Walk()
        {
            // ---------- müdürsüz geçiş: önce seçilir (#1140) ----------
            for (var e = BackRoom(); e.MoveNext();) yield return e.Current;
            for (var e = ToMoveScreen(2); e.MoveNext();) yield return e.Current;
            Check(Root.Query(className: "old-pick").ToList().Count == 4, "üç aday ve satış yok");
            Check(Texts(MoveWindow).Any(t => t.Contains("starts empty")), "yeni mekânın boş başladığı yazmıyor");
            Check(Root.Query(className: "old-pick").ToList().All(p => !p.ClassListContains("on")) && Root.Q(className: "move-go").ClassListContains("off"), "seçilmeden taşınılabiliyor");
            Shot("1_move");
            Move("1_move");
            foreach (var (w, h) in new[] { (1024, 768), (1920, 1080) })
            {
                Size(w, h);
                yield return Quiet;
                Shot($"1_move_{w}x{h}");
                Move($"1_move_{w}x{h}");
            }
            Size(1280, 720);
            yield return Quiet;

            // geri dönmek hiçbir şeyi değiştirmez, aday seçimi unutulur
            string before = JsonUtility.ToJson(G.ToSave());
            Click(Root.Q(className: "old-pick"));
            yield return 3;
            Check(Old.Chosen != null, "aday seçilmedi");
            Shot("2_move_picked");
            Click(Root.Q(className: "move-back"));
            yield return 5;
            Check(MoveWindow == null && Old.Chosen == null && JsonUtility.ToJson(G.ToSave()) == before, "geri dönmek bir şeyi değiştirdi");

            Click(Root.Q(className: "map-buy"));
            yield return Quiet;
            int cash = G.Cash;
            Click(Root.Query(className: "old-pick").Last());
            yield return Quiet; // düğmenin rengi yerine otursun
            Shot("2_move_sell");
            Check(Texts(MoveWindow).Any(t => t.EndsWith($"→  {Lang.Money(cash - 6000 + 900)}")), "satış parası kasada sayılmıyor");
            Click(Root.Q(className: "move-go"));
            yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Check(G.Venue.tier == 2 && Moving.Past.Count == 0 && G.Cash == cash - 6000 + 900, $"satış: {G.Cash}, {Moving.Past.Count}");
            OpenMap();
            yield return 6;
            Click(Pin("Back room"));
            yield return Quiet;
            Check(Texts(MapCard).Contains("Sold"), "satılan mekânda Sold yazmıyor");
            Shot("3_map_sold");
            Fits(MapCard, "3_map_sold");

            // ---------- müdürle geçiş ----------
            for (var e = BackRoom(); e.MoveNext();) yield return e.Current;
            for (var e = ToMoveScreen(2); e.MoveNext();) yield return e.Current;
            var best = Old.Candidates.OrderByDescending(w => w.skill).First();
            Click(Root.Query(className: "old-pick").ToList()[Old.Candidates.ToList().IndexOf(best)]);
            yield return 3;
            Click(Root.Q(className: "move-go"));
            yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            var room = Moving.PastOf(1);
            Check(room != null && OldVenues.ManagerOf(room)?.name == best.name, "seçilen müdür arka odada değil");
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            Check(Line(room) != "", "raporda eski mekân satırı yok");
            var list = Root.Q(className: "rp-list") as ScrollView;
            var head = list?.Query<Label>().ToList().Find(l => l.text == "Old venues");
            Check(head != null, "raporda Old venues başlığı yok");
            if (head != null) list.verticalScroller.value = list.verticalScroller.highValue;
            yield return Quiet;
            Shot("4_report_one");
            for (var e = Morning(); e.MoveNext();) yield return e.Current;

            OpenMap();
            yield return 6;
            Click(Pin("Back room"));
            yield return Quiet;
            Check(Texts(MapCard).Contains("Runs without you") && Texts(MapCard).Contains("Last night"), "müdürlü kart");
            Shot("5_map_runs");
            Fits(MapCard, "5_map_runs");

            // satış iki tıklama: ilki yalnız sorar
            cash = G.Cash;
            Click(Root.Q(className: "old-sell"));
            yield return 3;
            Check(Moving.PastOf(1) != null && G.Cash == cash && Texts(MapCard).Contains("Sure? Sell for $900"), "ilk tıklama sormadı");
            Shot("5_map_sure");
            Fits(MapCard, "5_map_sure");

            // ---------- kapalı mekân ----------
            // müdürü bırakmak da iki tıklama; satışın sorusu kapanır
            Click(Root.Q(className: "old-dismiss"));
            yield return 3;
            Check(OldVenues.ManagerOf(room) != null && Texts(MapCard).Contains("Sure? Let the manager go") && Texts(MapCard).Contains("Sell for $900"), "müdür ilk tıklamada gitti ya da iki soru birden açık: " + string.Join(", ", Texts(MapCard)));
            Shot("5_map_sure_manager");
            Fits(MapCard, "5_map_sure_manager");
            Click(Root.Q(className: "old-dismiss"));
            yield return Quiet;
            Check(Texts(MapCard).Contains("Closed") && Root.Query(className: "old-hire").ToList().Count == 3, "müdürsüz kart: " + string.Join(", ", Texts(MapCard)));
            Shot("6_map_closed");
            Fits(MapCard, "6_map_closed");
            var mine = Staff.ForceHire(Role.Manager);
            Click(Pin("Back room"));
            yield return Quiet;
            Check(Texts(MapCard).Any(t => t.StartsWith($"Your {mine.name}, skill")), "kendi müdürümüz listede yok");
            Shot("6_map_closed_own");
            Fits(MapCard, "6_map_closed_own");
            // müdür tutmak da iki tıklama: kendi müdürümüz için nereden ayrılacağı, aday için maaşı sorulur (#640)
            Click(Root.Query(className: "old-hire").ToList().Last());
            yield return Quiet;
            Check(OldVenues.ManagerOf(room) == null && Texts(MapCard).Contains($"Sure? {mine.name} leaves the nightclub"), "kendi müdürümüz sorulmadı: " + string.Join(", ", Texts(MapCard)));
            Shot("6_map_sure_own");
            Fits(MapCard, "6_map_sure_own");
            Click(Root.Query(className: "old-hire").ToList()[0]);
            yield return Quiet;
            Check(OldVenues.ManagerOf(room) == null && Texts(MapCard).Any(t => t.StartsWith("Sure? Hire ")) && !Texts(MapCard).Any(t => t.StartsWith($"Sure? {mine.name}")), "aday sorulmadı");
            Shot("6_map_sure_hire");
            Fits(MapCard, "6_map_sure_hire");
            Click(Root.Query(className: "old-hire").ToList()[0]);
            yield return Quiet;
            Check(OldVenues.ManagerOf(room) != null && Texts(MapCard).Contains("Runs without you"), "müdür tutulamadı");
            Click(Root.Q(className: "map-back"));
            yield return 6;

            // ---------- 3. mekân: iki eski mekân, kendi müdürümüz kulüpte kalır ----------
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
            Put("hilo", -1.6f, 1.2f);
            Put("hilo", 1.6f, -1.2f);
            foreach (var d in G.Venue.hall.items.Where(Staff.NeedsDealer))
                Staff.Assign(Staff.ForceHire(Role.Dealer), d.id);
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
            for (var e = ToMoveScreen(3); e.MoveNext();) yield return e.Current;
            Check(Texts(MoveWindow).Contains($"If {mine.name} stays, you keep the nightclub and {mine.name} runs it."), "kendi müdürümüzün cümlesi yok");
            Shot("7_move_own");
            Move("7_move_own");
            // satış seçiliyken müdür kalır, ötekiler gelir: seçim kalkar, satış parası da sayılmaz (#1140)
            Click(Root.Query(className: "old-pick").Last());
            yield return 3;
            var row = Root.Query(className: "move-row").ToList().Find(r => r.Q<Label>(className: "staff-name").text == mine.name);
            Click(row);
            yield return Quiet;
            Check(Texts(MoveWindow).Contains($"{mine.name} stays and runs it. Nothing to pick.") && !Root.Q(className: "move-go").ClassListContains("off"), "müdür kalınca seçim hâlâ isteniyor");
            Check(Root.Query(className: "old-pick").ToList().All(p => !p.ClassListContains("on")), "müdür kalıyor ama satış seçili duruyor");
            Check(Texts(MoveWindow).Any(t => t.EndsWith($"→  {Lang.Money(G.Cash - 15000)}")), "müdür kalırken satış parası sayılıyor");
            Shot("7_move_own_stays");
            Move("7_move_own_stays");
            Click(Root.Q(className: "move-go"));
            yield return 5;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            var club = Moving.PastOf(2);
            Check(G.Venue.tier == 3 && Moving.Past.Count == 2 && club != null && OldVenues.ManagerOf(club)?.name == mine.name, "iki eski mekân");
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            Check(Line(room) != "" && Line(club) != "", "iki mekânın satırı yok");
            list = Root.Q(className: "rp-list") as ScrollView;
            if (list != null) list.verticalScroller.value = list.verticalScroller.highValue;
            yield return Quiet;
            Shot("8_report_two");
            Fits(Root.Q(className: "rp"), "8_report_two");

            // ---------- kayıt ----------
            string saved = JsonUtility.ToJson(Old.Data);
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(JsonUtility.ToJson(Old.Data) == saved && Moving.Past.Count == 2, "kayıttan sonra eski mekânlar değişti");
            (room, club) = (Moving.PastOf(1), Moving.PastOf(2));
            if (G.Phase == Phase.Report) G.NextDay();
            for (var e = Morning(); e.MoveNext();) yield return e.Current;

            // ---------- sabah sorusu ----------
            Old.Of(1).ask = true;
            Old.Of(1).losses = OldVenueNumbers.Losses;
            yield return Quiet;
            Check(Window != null && Texts(Window).Contains("3 losing nights in a row."), "zarar sorusu açılmadı");
            Shot("9_ask_losses");
            Fits(Window, "9_ask_losses");
            Click(Button(Window, "Keep it"));
            yield return Quiet;
            Check(Window == null && Old.Of(1).losses == 0, "Keep it sıfırlamadı");

            Old.Dismiss(club);
            Old.Of(2).ask = true;
            yield return Quiet;
            Check(Window != null && Button(Window, "Hire a manager") != null, "müdürsüz sorusu açılmadı");
            Shot("9_ask_closed");
            Fits(Window, "9_ask_closed");
            Click(Button(Window, "Hire a manager"));
            yield return Quiet;
            Check(G.Phase == Phase.Map && Texts(MapCard).Contains("Hire a manager") && Texts(MapCard).Contains("Nightclub"), "harita kulüpte açılmadı");
            Shot("9_ask_to_map");
            Fits(MapCard, "9_ask_to_map");
            Click(Root.Q(className: "map-back"));
            yield return Quiet;
            Check(Window == null, "soru ikinci kez açıldı");

            cash = G.Cash;
            Old.Of(1).ask = true;
            yield return Quiet;
            Click(Button(Window, "Sell for $900"));
            yield return Quiet;
            Check(Moving.PastOf(1) != null && G.Cash == cash && Button(Window, "Sure? Sell for $900") != null, "sabah sorusu tek tıkla sattı");
            Shot("9_ask_sure");
            Fits(Window, "9_ask_sure");
            Click(Button(Window, "Sure? Sell for $900"));
            yield return Quiet;
            Check(Moving.PastOf(1) == null && G.Cash == cash + 900, "sorudan satılamadı");
        }

        // ---------- yardımcılar ----------
        static VisualElement Button(VisualElement box, string text) => box?.Query(className: "old-btn").ToList().Find(b => b.Q<Label>().text == text);

        /// Yeni oyun, iki masalı arka oda, bir gece çalışmış.
        static IEnumerator BackRoom()
        {
            if (Game.I != null) { GameRunner.I.ToMenu(); yield return 5; }
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7; // her koşuda aynı zar
            Click(Root.Q(className: "map-buy"));
            yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 30000, "Test");
            Put("hilo", -1.6f, 1.2f);
            Put("hilo", 1.6f, -1.2f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            Staff.Assign(Staff.ForceHire(Role.Dealer), W.data.items.Last(i => i.type == "hilo").id);
            for (var e = Night(); e.MoveNext();) yield return e.Current;
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator ToMoveScreen(int tier)
        {
            var to = VenueDefs.Of(tier);
            foreach (var goal in to.goals) G.Find<Goals>().Force(goal.key);
            G.Set(Stat.Reputation, to.reputation + 2, "Test");
            G.Set(Stat.Cash, to.price + 10000, "Test");
            yield return 5;
            OpenMap();
            yield return 6;
            Click(Pin(to.name));
            yield return 4;
            Click(Root.Q(className: "map-buy"));
            yield return Quiet;
            Check(MoveWindow != null, "taşınma ekranı açılmadı");
        }

        static void OpenMap()
        {
            var events = G.Find<Events>();
            events.Data.waiting.Clear();
            Check(G.Find<CityMap>().Open(), "harita açılmadı");
        }

        static IEnumerator Night()
        {
            var events = G.Find<Events>();
            events.Data.waiting.Clear();
            Check(G.WhyClosed() == null, $"gece {G.Night} açılmadı: {G.WhyClosed()}");
            G.SkipNight();
            yield return 8;
            Check(G.Phase == Phase.Report, "rapor açılmadı: " + G.Phase);
        }

        /// Sabaha geçer; kartları ve açık pencereyi kapatır.
        static IEnumerator Morning()
        {
            G.Set(Stat.Heat, 0, "Test"); // baskın gezintiyi bozmasın
            if (G.Phase == Phase.Report) G.NextDay();
            var events = G.Find<Events>();
            yield return Quiet;
            for (int i = 0; i < 6 && (events.Card != null || events.Data.waiting.Count > 0); i++)
            {
                while (events.Card != null)
                {
                    var open = events.Card.result == null ? events.Card.choices.LastOrDefault(c => c.why == null) : null;
                    if (open != null) events.Pick(open.key);
                    events.Continue();
                }
                events.Data.waiting.Clear();
                yield return Quiet;
            }
            if (Root.Q(className: "he-window")?.Q(className: "x") is { } x) Click(x);
            yield return 3;
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }

        /// Kutu ekranda, içindeki yazılar da kutunun içinde mi?
        static void Fits(VisualElement box, string name)
        {
            if (box == null) { Problems.Add($"{name}: kutu yok"); return; }
            var screen = Root.worldBound;
            var b = box.worldBound;
            if (b.xMin < screen.xMin - 1 || b.yMin < screen.yMin - 1 || b.xMax > screen.xMax + 1 || b.yMax > screen.yMax + 1) Problems.Add($"{name}: ekrandan taşıyor {b}");
            foreach (var label in box.Query<Label>().ToList())
            {
                if (label.GetFirstAncestorOfType<ScrollView>() != null || string.IsNullOrEmpty(label.text) || label.resolvedStyle.display == DisplayStyle.None) continue;
                var l = label.worldBound;
                if (l.xMin < b.xMin - 1 || l.yMin < b.yMin - 1 || l.xMax > b.xMax + 1 || l.yMax > b.yMax + 1) Problems.Add($"{name}: yazı kutudan taşıyor \"{label.text}\" {l}");
                var p = label.parent.worldBound;
                if (l.xMax > p.xMax + 1 || l.yMax > p.yMax + 1) Problems.Add($"{name}: yazı satırından taşıyor \"{label.text}\" {l} {p}");
                var one = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (label.resolvedStyle.whiteSpace != WhiteSpace.Normal && one.x > label.contentRect.width + 1) Problems.Add($"{name}: yazı kesiliyor \"{label.text}\"");
            }
        }

        /// Taşınma ekranı: yazılar sığıyor mu, bölümler üst üste biniyor mu, ödeme düğmesi görünüyor mu?
        static void Move(string name)
        {
            Fits(MoveWindow, name);
            if (MoveWindow is not { } p) return;
            var parts = p.Children().Where(c => c.resolvedStyle.display != DisplayStyle.None).ToList();
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i].worldBound.yMax > p.worldBound.yMax + 1) Problems.Add($"{name}: bölüm pencereden taşıyor {parts[i].worldBound}");
                if (i > 0 && parts[i].worldBound.yMin < parts[i - 1].worldBound.yMax - 1) Problems.Add($"{name}: bölümler üst üste {parts[i - 1].worldBound} {parts[i].worldBound}");
            }
            var list = p.Q(className: "move-list");
            Check(list != null && list.worldBound.height >= 60, $"{name}: personel listesi ezildi {list?.worldBound.height}");
            var go = p.Q(className: "move-go");
            Check(go != null && go.worldBound.yMax <= Root.worldBound.yMax && go.worldBound.height > 30, $"{name}: ödeme düğmesi görünmüyor");
        }
    }
}
