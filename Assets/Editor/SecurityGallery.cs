using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hileci ve sivil polisi (#334) oyunun içinde gezer, resimleri Builds/security_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class SecurityGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static HiddenGuests Hidden => G.Find<HiddenGuests>();
        static NightSim Night => G.Find<NightShift>().Sim;
        static string Theft => EventTexts.Get("4.1").title;
        static float Line(Stat stat, string why) => G.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);
        static Agent BodyOf(Guest g) => G.Find<NightFloor>().BodyOf(g);
        static Live CheatLive => Events.Lives.FirstOrDefault(l => l.what is CheatEvent);
        static VisualElement Card => Root.Q(className: "guest-card");
        static void Shot(string name) => PlayGallery.Shot("security_" + name);

        [MenuItem("Casino/Güvenlik Galerisi")]
        public static void Run() => PlayGallery.Run("GUVENLIK", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null && G.Venue.tier == 2, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 60000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 70, "Test");
            yield return Quiet;
            foreach (var c in W.data.items.Where(i => i.type == "camera").ToArray()) W.Remove(c.id); // hazır düzen kamerasıyla gelir (#555), ilk gece kamerasız
            Check(!W.data.items.Exists(i => i.type == "camera"), "salonda kamera var");

            // ---------- kamerasız gece: fark edilmez, para eksilir ----------
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            var cheat = MakeCheat();
            if (cheat == null) yield break;
            for (var e = Until(() => Hidden.StolenBy(cheat) > 0, 30); e.MoveNext();) yield return e.Current;
            int cash = Hidden.StolenBy(cheat);
            Check(cash > 0 && Line(Stat.Cash, Theft) <= -cash, $"hileci çalmadı: {cash}, {Line(Stat.Cash, Theft)}");
            for (var e = Wait(HiddenNumbers.DoormanSeconds + 2); e.MoveNext();) yield return e.Current;
            Check(Hidden.Flagged.Count == 0 && CheatLive == null, "kamerasız hileci fark edildi");
            Shot("1_no_camera");

            // gerçek tıklama yolu: müşterinin kartı ne olduğunu söylemez
            if (cheat.why == Leave.None && BodyOf(cheat) is { } shown)
            {
                G.Click(shown);
                yield return 6;
                Check(Card?.Q<Label>(className: "side-title")?.text == "Guest", "kart gizli tipi yazıyor");
                Look("2_card", Card);
                Size(1920, 1080);
                yield return Quiet;
                Look("2_card_1080", Card);
                Size(1024, 768);
                yield return Quiet;
                Look("2_card_4x3", Card);
                Size(1280, 720);
                yield return Quiet;
                G.Click(shown); // kart kapanır
                yield return 3;
            }
            else Problems.Add("hilecinin bedeni yok");

            G.SkipNight();
            yield return Quiet;
            Look("3_report_stolen", Root.Q(className: "rp"));
            G.NextDay();
            yield return 6;

            // ---------- kameralı gece: göz ikonu, tıkla, yakala ----------
            var camera = Catalog.Get("camera").NewData();
            string no = null;
            for (float u = -6; u <= 6; u += .5f)
            {
                (camera.host, camera.u, camera.h) = (-1, u, Catalog.Get("camera").hDef);
                if (W.CanPlace(camera, out no)) break;
            }
            Check(W.CanPlace(camera, out no), "kamera konamadı: " + no);
            W.Add(camera);
            yield return 3;
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            // kamera yalnız gördüğü masayı korur (#447): hileci o masalardan birinde otursun
            Guest InSight() => Night.Inside.FirstOrDefault(g => g.table != null && !g.vip && g.kind is not (GuestType.Cheat or GuestType.Undercover) && Zones.Sees(G, g.table.id));
            for (var e = Until(() => InSight() != null, 20); e.MoveNext();) yield return e.Current;
            cheat = InSight();
            Check(cheat != null, "kameranın gördüğü masada kimse yok");
            if (cheat == null) yield break;
            (cheat.kind, cheat.wallet, cheat.mood) = (GuestType.Cheat, 100000, 100);
            for (var e = Until(() => CheatLive != null, 40); e.MoveNext();) yield return e.Current;
            var live = CheatLive;
            Check(live != null, "kamera işaretlemedi");
            if (live == null) yield break;
            yield return 6;
            var pin = Pin(live);
            Check(pin != null, "göz ikonu yok");
            var hint = pin?.parent.Q<Label>(className: "ev-hint");
            hint?.AddToClassList("show");
            yield return Quiet;
            Shot("4_eye");
            hint?.RemoveFromClassList("show");
            var who = live.guest;
            int taken = Hidden.StolenBy(who);
            cash = G.Cash;
            Check(taken > 0, "yakalamadan önce çalınan yok");
            Click(pin);
            Check(Hidden.StolenBy(who) == 0 && who.why == Leave.SentAway && G.Cash == cash + taken, $"yakalanmadı: çalınan {taken}, kasa {cash} → {G.Cash}, {who.why}");
            yield return 20;
            Shot("5_caught");
            for (var e = Settle(); e.MoveNext();) yield return e.Current;

            // ---------- yanlış kişi ----------
            var honest = Night.Inside.FirstOrDefault(g => g.table != null && g.hands > 0 && g.kind is not (GuestType.Cheat or GuestType.Undercover) && BodyOf(g));
            Check(honest != null, "dürüst müşteri yok");
            if (honest != null)
            {
                G.Click(BodyOf(honest));
                yield return 6;
                var button = Card?.Q(className: "guest-out");
                Check(button != null, "Throw out düğmesi yok");
                const string wrong = "Threw out the wrong guest"; // yalnız bu satır: aynı anda başka şey de değişebilir
                float trust = Line(Stat.Trust, wrong), reputation = Line(Stat.Reputation, wrong);
                Click(button);
                yield return 6;
                Check(honest.why == Leave.None && button.ClassListContains("ask"), "ilk basış sormadan attı");
                Look("6_throw_ask", Card);
                Click(button);
                yield return 20;
                Check(Card == null && honest.why == Leave.SentAway, "yanlış kişi çıkarılmadı");
                Check(Mathf.Abs(Line(Stat.Trust, wrong) - trust + HiddenNumbers.WrongTrust) < .01f && Mathf.Abs(Line(Stat.Reputation, wrong) - reputation + HiddenNumbers.WrongReputation) < .01f, "yanlış kişinin bedeli");
                Look("6_wrong_guest", Root.Q(className: "toast"));
            }
            for (var e = Settle(); e.MoveNext();) yield return e.Current;

            // ---------- sivil polis içerideyken kavga ----------
            Check(Events.Try("1.2") == null, "kavga başlamadı");
            F1("Make a guest a cop");
            Check(Hidden.Cop != null, "sivil polis yok");
            for (var e = Until(() => Line(Stat.Heat, "Undercover officer") > 0, 20); e.MoveNext();) yield return e.Current;
            Check(Mathf.Abs(Line(Stat.Heat, "Undercover officer") - HiddenNumbers.SeenHeat) < .01f, $"polis ısısı {Line(Stat.Heat, "Undercover officer")}");
            yield return 20;
            Look("7_cop_saw", Root.Q(className: "toast"));

            G.SkipNight();
            yield return Quiet;
            Look("8_report", Root.Q(className: "rp"));
        }

        /// Kapıları açar, masalarda oynayanlar birikene kadar bekler.
        static IEnumerator Open()
        {
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Until(() => Night.Inside.Count(g => g.table != null && g.hands > 0) >= 4, 40); e.MoveNext();) yield return e.Current;
        }

        /// F1'deki düğmeyle oturan biri hileci olur.
        static Guest MakeCheat()
        {
            var before = Night.Inside.Where(g => g.kind == GuestType.Cheat).ToList();
            F1("Make a guest a cheat");
            var cheat = Night.Inside.FirstOrDefault(g => g.kind == GuestType.Cheat && !before.Contains(g));
            Check(cheat != null, "F1 hileci yapmadı");
            if (cheat != null) (cheat.wallet, cheat.mood) = (100000, 100); // bakılana kadar kalksın istemeyiz
            return cheat;
        }

        /// Süren olaylar kapansın, tıklamayı başkası almasın.
        static IEnumerator Settle()
        {
            foreach (var l in Events.Lives.ToArray()) Events.Attend(l);
            for (var e = Until(() => Events.Lives.Count == 0, 20); e.MoveNext();) yield return e.Current;
        }

        static VisualElement Pin(Live live) => Root.Query(className: "ev-anchor").ToList()
            .FirstOrDefault(a => a.Q<Label>(className: "ev-hint")?.text == live.what.Text.hint)?.Q(className: "ev-pin");

        static void F1(string button)
        {
            var dev = Object.FindAnyObjectByType<DevMenu>();
            if (Root.Q(className: "he-dev") == null) dev.Toggle();
            Click(Root.Q(className: "he-dev").Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == button));
            dev.Toggle();
        }

        static IEnumerator Wait(float night)
        {
            float until = G.Clock + night;
            for (var e = Until(() => G.Clock >= until, 30); e.MoveNext();) yield return e.Current;
        }

        /// Koşul tutana ya da süre (gerçek saniye) dolana kadar, oyun 3x hızda.
        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            Hud.I.SetSpeed(3);
            for (float end = Time.realtimeSinceStartup + seconds; !done() && G.Phase == Phase.Night && Time.realtimeSinceStartup < end;) yield return 1;
            Hud.I.SetSpeed(1);
        }

        /// Resmi çeker; kutu ekranın içinde mi, yazıları kesiliyor mu?
        static void Look(string name, VisualElement box)
        {
            Shot(name);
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
