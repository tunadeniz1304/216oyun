using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Baskın söylentisini, vergi müfettişini ve sivil polis rozetini (#335) F1 yolundan gezer, resimleri Builds/inspect_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class InspectionGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static HiddenGuests Hidden => G.Find<HiddenGuests>();
        static NightSim Night => G.Find<NightShift>().Sim;
        static float Heat => G.Get(Stat.Heat);
        static float Line(string why) => G.Core.today.lines.Where(l => l.stat == Stat.Heat && l.why == why).Sum(l => l.amount);
        static Agent BodyOf(Guest g) => G.Find<NightFloor>().BodyOf(g);
        static Live Badge => Events.Lives.FirstOrDefault(l => l.what is OfficerEvent);
        static VisualElement EventCard => Root.Q(className: "ev-card");

        [MenuItem("Casino/Müfettiş Galerisi")]
        public static void Run() => PlayGallery.Run("MUFETTIS", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null && G.Venue.tier == 2, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 335; // hep aynı kartlar gelsin
            G.Set(Stat.Cash, 60000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 70, "Test");
            yield return Quiet;

            // ---------- söylenti: erken kapat ----------
            NightWithRoll(10, 0, .18f); // söylentisiz de baskın gelecek gece
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            int raids = G.CountOf(Police.Counter);
            for (var e = Card("5.3 Raid rumour"); e.MoveNext();) yield return e.Current;
            Look("1_rumour", EventCard);
            Click(Choice("Close early"));
            yield return 5;
            Check(G.Phase == Phase.Closing && Events.Card?.result != null, $"erken kapanmadı: {G.Phase}");
            Look("2_closing", EventCard);
            Events.Continue();
            KeepCard = false;
            for (var e = Until(() => G.Phase == Phase.Report, 30); e.MoveNext();) yield return e.Current;
            yield return Quiet;
            Check(G.Phase == Phase.Report && !Crowd.I.all.Any(a => a.role == Role.Guest), $"salon boşalmadı: {G.Phase}");
            Check(G.CountOf(Police.Counter) == raids && Events.Card == null, "kapanan gecede baskın ya da kart geldi");
            if (G.Phase == Phase.Report)
            {
                var sheet = new ReportSheet(G.Report);
                Check(Mathf.RoundToInt(G.Report.end[0] - G.Report.start[0]) == sheet.total, "rapor kasayla tutmuyor");
                Check(G.Report.lines.Count(l => l.why == Costs.Rent) == 1, "kira bir kereden fazla");
                Look("3_report_closed", Root.Q(className: "rp"));
                G.NextDay();
            }
            yield return Quiet;

            // ---------- söylenti: öde ----------
            NightWithRoll(G.Night, .05f, .18f);
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            for (var e = Card("5.3 Raid rumour"); e.MoveNext();) yield return e.Current;
            float heat = Heat;
            int cash = G.Cash, price = Events.Card?.choices.Find(c => c.key == "pay")?.cost ?? 0;
            Click(Choice("Pay Haydar"));
            yield return 10;
            Check(price > 0 && G.Cash <= cash - price + 1000 && Heat < heat, $"ödeme tutmadı: kasa {cash} → {G.Cash}, ısı {heat} → {Heat}");
            Look("4_paid", EventCard);
            Events.Continue();
            KeepCard = false;
            G.SkipNight();
            yield return 5;
            G.NextDay();
            yield return Quiet;

            // ---------- söylenti: riske at, baskın gelir ----------
            NightWithRoll(G.Night, .18f, .35f); // yalnız söylenti yüzünden gelecek gece
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            raids = G.CountOf(Police.Counter);
            for (var e = Card("5.3 Raid rumour"); e.MoveNext();) yield return e.Current;
            Click(Choice("Take the risk"));
            yield return 10;
            Look("5_risk", EventCard);
            Events.Continue();
            for (var e = Until(RaidOnly, 60); e.MoveNext();) yield return e.Current;
            Check(Events.Card?.what is RaidEvent && G.CountOf(Police.Counter) == raids + 1, "riske atılan gecede baskın gelmedi");
            yield return Quiet;
            Look("6_raid_after_risk", EventCard);
            Events.Pick("lawyer");
            Events.Continue();
            KeepCard = false;
            G.SkipNight();
            yield return 5;
            G.NextDay();
            yield return Quiet;

            // ---------- vergi müfettişi: muhasebecisiz ----------
            foreach (var w in G.Find<Staff>().All.Where(w => w.Role == Role.Accountant).ToList()) G.Find<Staff>().Fire(w); // kasa odalı kulüp muhasebeciyle döşenir (#332)
            Events.Data.waiting.Clear();
            for (var e = Card("5.5 Tax inspector"); e.MoveNext();) yield return e.Current;
            var books = Events.Card?.choices.Find(c => c.key == "books");
            Check(books?.why == "You need an accountant for this.", "muhasebecisiz seçenek kapalı değil: " + books?.why);
            Look("7_tax_no_accountant", EventCard);
            Size(1920, 1080);
            yield return Quiet;
            Look("7_tax_1080", EventCard);
            Size(1024, 768);
            yield return Quiet;
            Look("7_tax_4x3", EventCard);
            Size(1280, 720);
            yield return Quiet;
            cash = G.Cash;
            Click(Choice("Pay the fine"));
            yield return 10;
            Check(G.Cash == cash - PoliceNumbers.TaxFine[1], $"ceza {cash - G.Cash}");
            Look("8_fine", EventCard);
            Events.Continue();

            // ---------- boş kasa: ceza yine kesilir (#402), tutan ve tutmayan rüşvet (#418) ----------
            G.Set(Stat.Cash, 0, "Test");
            for (var e = Card("5.5 Tax inspector"); e.MoveNext();) yield return e.Current;
            Check(Events.Card?.stuck == false, "parasız oyuncu cezadan bedava kaçıyor");
            Look("8_tax_no_cash", EventCard);
            Click(Choice("Pay the fine"));
            yield return 10;
            Check(G.Cash == -PoliceNumbers.TaxFine[1], $"ceza eksiye düşürmedi: {G.Cash}");
            Events.Continue();
            G.Set(Stat.Cash, 9000, "Test");
            bool took = false, refused = false;
            int seedWas = G.Core.seed;
            for (int seed = 0; seed < 40 && !(took && refused); seed++)
            {
                G.Core.seed = seed; // zar gecede bir kere atılır: başka tohum, başka sonuç
                Check(Events.Try("5.5") == null, "vergi kartı açılmadı");
                Events.Pick("bribe");
                bool ok = Events.Card.result == Events.Card.what.Text.Option("bribe").result;
                if (ok ? !took : !refused) { yield return Quiet; Look(ok ? "8_bribe_took" : "8_bribe_refused", EventCard); }
                if (ok) took = true; else refused = true;
                Events.Continue();
            }
            G.Core.seed = seedWas;
            Check(took && refused, $"iki sonuç da görülmedi: tutan {took}, tutmayan {refused}");
            G.Set(Stat.Cash, 9000, "Test");

            // ---------- vergi müfettişi: muhasebecili ----------
            G.Find<Staff>().ForceHire(Role.Accountant);
            for (var e = Card("5.5 Tax inspector"); e.MoveNext();) yield return e.Current;
            Check(Events.Card?.choices.Find(c => c.key == "books")?.why == null, "muhasebeciyle defterler kapalı");
            Look("9_tax_accountant", EventCard);
            cash = G.Cash;
            Click(Choice("Tidy up the books"));
            yield return 10;
            Check(G.Cash == cash, "defterler para aldı");
            Events.Continue();
            KeepCard = false;

            // ---------- rozet ----------
            G.Set(Stat.Heat, 0, "Test");
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            Dev("5.2 Plain-clothes police");
            yield return 6;
            var badge = Badge;
            Check(badge != null, "rozet yok");
            if (badge == null) yield break;
            var pin = Root.Q(className: "ev-officer");
            Check(pin != null && Mathf.Abs(pin.layout.width - 26) < 1, "küçük rozet yok");
            var hint = pin?.parent.Q<Label>(className: "ev-hint");
            hint?.AddToClassList("show");
            yield return Quiet;
            Look("10_badge", hint);
            hint?.RemoveFromClassList("show");

            Click(pin);
            yield return 6;
            var cop = badge.guest;
            Check(Badge == badge && cop.why == Leave.None, "rozete tıklayınca polis gitti");
            if (BodyOf(cop) is { } body)
            {
                G.Click(body);
                yield return 6;
                var guest = Root.Q(className: "guest-card");
                Check(guest?.Q<Label>(className: "side-title")?.text == "Undercover officer", "polisin kartı açılmadı");
                Look("11_guest_card", guest);
                G.Click(body);
                yield return 3;
            }
            else Problems.Add("polisin bedeni yok");

            // rozetlinin süresi görmeden dolabilir: masalarda iki polis daha olsun
            foreach (var g in Night.Inside.Where(g => g != cop && g.table != null && g.hands > 0 && g.kind != GuestType.Cheat).OrderBy(g => g.hands).Take(2).ToList()) g.kind = GuestType.Undercover;
            Guest saw = null;
            void Mark(Guest g) => saw = g;
            G.Find<HiddenGuests>().Saw += Mark;
            Check(Events.Try("1.2") == null, "kavga başlamadı");
            for (var e = Until(() => Line("Undercover officer") > 0, 30); e.MoveNext();) yield return e.Current;
            Check(Mathf.Abs(Line("Undercover officer") - HiddenNumbers.SeenHeat) < .01f, $"polis ısısı {Line("Undercover officer")}");
            yield return 20;
            G.Find<HiddenGuests>().Saw -= Mark;
            Check(saw != null && saw.why == Leave.SentAway && Badge?.guest != saw, "gören polis gitmedi ya da rozeti kaldı");
            Look("12_cop_saw", Root.Q(className: "toast"));
        }

        /// Baskın kartı açık mı? Önüne geçen rastgele kart bırakılır, oyun durup kalmasın.
        static bool RaidOnly()
        {
            if (Events.Card is { } card && card.what is not RaidEvent)
            {
                if (card.result == null && card.choices.FindLast(c => c.why == null) is { } last) Events.Pick(last.key);
                Events.Continue();
            }
            return Events.Card?.what is RaidEvent;
        }

        /// Baskın zarı [from, to) aralığında olan ilk geceye geçer; ısı 90 (söylentisiz şans .18).
        static void NightWithRoll(int start, float from, float to)
        {
            G.Set(Stat.Heat, 90, "Test");
            G.Core.night = Mathf.Max(start, PoliceNumbers.SafeNights + 1);
            for (int i = 0; i < 500; i++, G.Core.night++)
            {
                double roll = G.Dice("raid").NextDouble();
                if (roll >= from && roll < to) return;
            }
            Problems.Add($"zarı {from}-{to} olan gece yok");
        }

        /// Kapıları açar, masalarda oynayanlar birikene kadar bekler.
        static IEnumerator Open()
        {
            Events.Data.waiting.Clear();
            KeepCard = false;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Until(() => Night.Inside.Count(g => g.table != null && g.hands > 0) >= 4, 40); e.MoveNext();) yield return e.Current;
        }

        /// F1'deki olay düğmesiyle kartı açar; kart gezintiye kalır.
        static IEnumerator Card(string button)
        {
            while (Events.Card != null) yield return 1; // rastgele kart varsa kendiliğinden cevaplanır
            KeepCard = true;
            Dev(button);
            yield return Quiet;
            Check(Events.Card != null && button.StartsWith(Events.Card.what.Id), button + ": kart gelmedi");
        }

        static void Dev(string button)
        {
            var dev = Object.FindAnyObjectByType<DevMenu>();
            if (Root.Q(className: "he-dev") == null) dev.Toggle();
            Click(Root.Q(className: "he-dev").Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == button));
            if (Root.Q(className: "he-dev") != null) dev.Toggle();
        }

        /// Koşul tutana ya da süre (gerçek saniye) dolana kadar, oyun 3x hızda.
        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            Hud.I.SetSpeed(3);
            for (float end = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < end;) yield return 1;
            Hud.I.SetSpeed(1);
        }

        static VisualElement Choice(string text) =>
            Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text == text);

        static VisualElement Pin(Live live) => Root.Query(className: "ev-anchor").ToList()
            .FirstOrDefault(a => a.Q<Label>(className: "ev-hint")?.text == live.what.Text.hint)?.Q(className: "ev-pin");

        /// Resmi çeker; kutu ekranın içinde mi, yazıları kesiliyor mu?
        static void Look(string name, VisualElement box)
        {
            Shot("inspect_" + name);
            if (box == null) { Problems.Add($"{name}: kutu yok"); return; }
            Rect b = box.worldBound, screen = Root.worldBound;
            if (b.xMin < screen.xMin - 1 || b.yMin < screen.yMin - 1 || b.xMax > screen.xMax + 1 || b.yMax > screen.yMax + 1) Problems.Add($"{name}: ekrandan taşıyor {b}");
            foreach (var l in box.Query<Label>().ToList())
            {
                if (l.worldBound.width < 1) continue;
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var need = l.MeasureTextSize(l.text, wraps ? l.contentRect.width : 0, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (wraps ? need.y > l.contentRect.height + 1 : need.x > l.contentRect.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > b.xMax + 1) Problems.Add($"{name}: '{l.text}' kutudan taşıyor");
            }
        }
    }
}
