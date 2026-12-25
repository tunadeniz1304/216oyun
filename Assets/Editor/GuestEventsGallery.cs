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
    /// Özel müşteri olaylarını (#336) kulüpte gezer: VIP, jackpot, boş kasa, ünlü, senet, turist kafilesi. Resimleri Builds/special_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class GuestEventsGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static SpecialGuests Special => G.Find<SpecialGuests>();
        static NightSim Night => G.Find<NightShift>().Sim;
        static Agent BodyOf(Guest g) => G.Find<NightFloor>().BodyOf(g);
        static float Line(Stat stat, string why) => G.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);
        static void Shot(string name) => PlayGallery.Shot("special_" + name);

        [MenuItem("Casino/Özel Müşteriler Galerisi")]
        public static void Run() => PlayGallery.Run("OZEL", Walk);

        /// Taksit ve senet kutusu, balinanın 6.4'ü ve 6.7 iki yazı boyunda (#644). Resimleri Builds/special_9_*.png.
        [MenuItem("Casino/Taksit ve Senet Galerisi")]
        public static void Debts()
        {
            var text = Settings.Text; // oyuncunun ayarı
            EditorApplication.quitting += () => Settings.Text = text;
            TextFit.Forget();
            PlayGallery.Run("TAKSIT", DebtWalk);
        }

        static IEnumerator DebtWalk()
        {
            KeepCard = KeepStory = true;
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 300000, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Trust, 60, "Test");
            yield return Quiet;
            Check(NotesBox() == null, "borç yokken kutu var");

            // ---------- yalnız taksit, sonra senetlerle ve borçlarla ----------
            Special.PayLater(null, 5000, 1250);
            for (var e = Sizes("9_owed"); e.MoveNext();) yield return e.Current;
            Check(Boxed("Big win owed") && !Boxed("Signed notes") && Boxed("$1,250 on night 2") && Boxed("$3,750 left, until night 4"), "taksit kutuda yok");
            Special.Sign(375);
            Special.Sign(1200);
            for (var e = Sizes("9_owed_notes"); e.MoveNext();) yield return e.Current;
            Check(Boxed("Big win owed") && Boxed("Signed notes") && Boxed("$375 on night"), "ikisi birlikte görünmüyor");
            Special.PayLater(null, 23000, 5750);
            Check(G.Find<Debt>().Borrow(Lender.Bank, G.Find<Debt>().Offers(Lender.Bank)[0]) && G.Find<Debt>().Borrow(Lender.Shark, G.Find<Debt>().Offers(Lender.Shark)[0]), "borç alınamadı");
            for (var e = Sizes("9_all_day"); e.MoveNext();) yield return e.Current;

            // ---------- balinanın 6.4'ü ve 6.7 ----------
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            for (var e = Sizes("9_all_night"); e.MoveNext();) yield return e.Current;
            var whale = G.Find<Whales>().Here ?? G.Find<Whales>().Enter();
            Clear();
            Check(whale != null && ((EmptySafeEvent)Events.Find("6.4")).Ask(whale, 14000), "balinanın kartı açılmadı");
            for (var e = Sizes("9_table"); e.MoveNext();) yield return e.Current;
            Check(Choice("Say the dealer miscounted") != null, "masada krupiye denmiyor");
            Events.Pick("instalments");
            for (var e = Sizes("9_table_result"); e.MoveNext();) yield return e.Current;
            Events.Continue();
            Clear();
            Check(Events.Try("6.7") == null, "6.7 açılmadı");
            for (var e = Sizes("9_coach"); e.MoveNext();) yield return e.Current;
            Events.Pick("edge");
            for (var e = Sizes("9_coach_result"); e.MoveNext();) yield return e.Current;
            Events.Continue();

            // ---------- rapor: ödenen ve ödenemeyen taksit ----------
            for (var e = End(); e.MoveNext();) yield return e.Current;
            G.NextDay();
            yield return Quiet;
            if (PaperView.I) PaperView.I.Close();
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            Special.Data.owed.Add(new SpecialGuests.Payment { left = 3000000, part = 1000000, from = G.Night }); // kasa buna yetmez
            for (var e = End(); e.MoveNext();) yield return e.Current;
            yield return Quiet * 2;
            Check(G.Report.good.Any(x => x.StartsWith("The big winner got $")) && G.Report.notes.Any(x => x.StartsWith("You could not pay the big winner")), "ödenen ve ödenemeyen taksit raporda yok");
            for (var e = Sizes("9_report"); e.MoveNext();) yield return e.Current;
        }

        static bool Boxed(string text) => NotesBox()?.Query<Label>().ToList().Any(l => l.text.StartsWith(text)) == true;

        /// Aynı ekran iki yazı boyunda çekilir; taşan yazıya, karta ve kutulara bakılır.
        static IEnumerator Sizes(string name)
        {
            foreach (var (size, tail) in new[] { (TextSize.Large, "_large"), (TextSize.Normal, "") })
            {
                Settings.Text = size;
                yield return Quiet;
                Fits(name + tail);
                if (Events.Card != null) Card(name + tail);
                TextFit.Look(Root, name + tail);
                Shot(name + tail);
            }
        }

        static IEnumerator Walk()
        {
            KeepCard = KeepStory = true;
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null && G.Venue.tier == 2, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 60000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 60, "Test");
            yield return Quiet;
            for (var e = Open(); e.MoveNext();) yield return e.Current;

            // ---------- 6.2 VIP kapıda ----------
            Check(Events.Try("6.2") == null, "VIP gelmedi");
            var live = Events.Lives.First(l => l.what is VipDoorEvent);
            var vip = live.guest;
            for (var e = Until(() => BodyOf(vip)?.StateName == "Use" || BodyOf(vip)?.StateName == "Think" && live.left < 14, 10); e.MoveNext();) yield return e.Current;
            Check(vip.table == null && Events.Lives.Contains(live), "VIP beklemedi");
            Shot("1_vip_wide");
            LookAt(BodyOf(vip));
            yield return Quiet;
            Shot("1_vip_door");
            float reputation = G.Get(Stat.Reputation);
            Click(Root.Query(className: "ev-pin").ToList().FirstOrDefault(p => p.Q<Icon>()?.Kind == Ico.Star));
            for (var e = Until(() => !Events.Lives.Contains(live), 15); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(G.Get(Stat.Reputation), reputation + SpecialTuning.WelcomeReputation) || Line(Stat.Reputation, "VIP at the door") > 0, "karşılama itibar vermedi");
            for (var e = Until(() => vip.hands > 0, 15); e.MoveNext();) yield return e.Current;
            Check(vip.vip && vip.table?.vip == true, "karşılanan VIP, VIP masasına oturmadı");
            if (BodyOf(vip) is { } sat) LookAt(sat);
            yield return Quiet;
            Shot("1_vip_seated");
            IsoCamera.I.Frame();

            for (var e = Until(() => Night.Plan.tables.Any(t => t.vip && t.HasSeat), 25); e.MoveNext();) yield return e.Current; // masa doluyken VIP gelmez
            Check(Events.Try("6.2") == null, "ikinci VIP gelmedi");
            live = Events.Lives.First(l => l.what is VipDoorEvent);
            for (var e = Until(() => !Events.Lives.Contains(live), 20); e.MoveNext();) yield return e.Current;
            yield return 5;
            Check(!live.guest.vip, "karşılanmayan VIP hâlâ VIP");
            Shot("1_vip_missed");

            // ---------- 6.3 jackpot ----------
            for (var e = Again(); e.MoveNext();) yield return e.Current;
            Check(Events.Try("6.3") == null, "jackpot olmadı");
            live = Events.Lives.First(l => l.what is JackpotEvent);
            LookAt(BodyOf(live.guest), 2);
            yield return 40;
            Shot("2_jackpot");
            for (var e = Until(() => Line(Stat.Cash, "Jackpot") < 0, 10); e.MoveNext();) yield return e.Current;
            Check(Line(Stat.Cash, "Jackpot") == -SpecialTuning.Jackpot[1], $"jackpot ödenmedi: {Line(Stat.Cash, "Jackpot")}");
            yield return 5;
            Shot("2_jackpot_paid");
            for (var e = Until(() => Events.Lives.Count(l => l.what is JackpotEvent) == 0, 10); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Frame();

            for (var e = NextNight(); e.MoveNext();) yield return e.Current;

            // ---------- 6.4 kasa yetmiyor ----------
            int before = G.Cash;
            G.Set(Stat.Cash, 200, "Test");
            Check(Events.Try("6.3") == null, "ikinci jackpot olmadı");
            for (var e = Until(() => Events.Card?.what is EmptySafeEvent, 10, "6.4"); e.MoveNext();) yield return e.Current;
            Check(Events.Card?.what is EmptySafeEvent, "kasa boşken kart açılmadı");
            yield return Quiet;
            Card("3_empty_safe");
            Shot("3_empty_safe");
            int cash = G.Cash;
            Click(Choice("Borrow from Rıza and pay"));
            yield return 20;
            Check(G.Cash == cash && G.Find<Debt>().Of(Lender.Shark).principal == SpecialTuning.Jackpot[1], "borç alınıp ödenmedi");
            Card("3_borrowed");
            Shot("3_borrowed");
            Events.Continue();
            G.Set(Stat.Cash, before, "Test");
            for (var e = Ask("6.4", "3_owes_already"); e.MoveNext();) yield return e.Current;
            Click(Choice("Pay in instalments"));
            yield return 20;
            Check(Special.Data.owed.Count == 1 && Special.Data.owed[0].left == SpecialTuning.InParts(SpecialTuning.Jackpot[1]) - Special.Data.owed[0].part, "taksit yazılmadı");
            Shot("3_instalments");
            Events.Continue();

            // ---------- 6.6 senet ----------
            for (var e = Ask("6.6", "4_note"); e.MoveNext();) yield return e.Current;
            Click(Choice("Take the signed note"));
            yield return 5;
            Check(Events.Card == null && Special.Data.notes.Count == 1, "senet yazılmadı");
            yield return Quiet;
            Check(NotesBox() != null, "bekleyen senet sağda görünmüyor");
            Fits("4_note_waiting");
            Shot("4_note_waiting");

            // ---------- 6.5 ünlü: fotoğraf sızar ----------
            for (var e = Ask("6.5", "5_star"); e.MoveNext();) yield return e.Current;
            var inside = Night.Guests.ToList();
            Click(Choice("Leak a photo to the paper"));
            yield return 20;
            Shot("5_star_leaked");
            Events.Continue();
            var star = Night.Guests.Except(inside).FirstOrDefault(x => x.no > Night.Plan.guests + Night.Plan.vips);
            Check(star != null && BodyOf(star)?.body.look.Key == EventFaces.Of(Speaker.Celebrity).Key, "ünlü kendi yüzüyle girmedi");
            for (var e = Until(() => PressPhoto.Has(NewsTexts.Star) || star == null || star.why != Leave.None, 20); e.MoveNext();) yield return e.Current;
            Check(PressPhoto.Has(NewsTexts.Star), "gazete için fotoğraf çekilmedi");
            if (star != null && BodyOf(star) is { } famous) LookAt(famous);
            yield return Quiet;
            Shot("5_star_playing");
            IsoCamera.I.Frame();
            yield return Quiet;

            // ---------- gece raporu ve gazete ----------
            for (int i = 0; i < 5; i++) Special.Data.notes.Add(new SpecialGuests.Note { amount = 300 }); // ödenen de kalan da görünsün
            foreach (var n in Special.Data.notes) n.due = G.Night;
            for (var e = End(); e.MoveNext();) yield return e.Current;
            yield return Quiet * 2;
            Check(G.Report.notes.Count + G.Report.good.Count >= 1, "senedin sonucu raporda yok");
            Check(!Boxed("Signed notes") && Boxed("Big win owed"), "günü gelen senet kutuda kaldı ya da taksit kutudan düştü");
            Shot("6_report");
            G.NextDay();
            yield return Quiet * 6;
            Check(G.Find<Press>().Data.page.key == NewsTexts.Star, "ünlünün haberi basılmadı: " + G.Find<Press>().Data.page.key);
            Shot("6_paper");
            if (PaperView.I) PaperView.I.Close();
            Check(Mathf.Approximately(G.Explain(Mod.Demand).Find(l => l.why == "Star in the paper")?.times ?? 1, SpecialTuning.LeakDemand), "haber müşteri getirmedi");

            // ---------- 6.7 turist kafilesi ----------
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            for (var e = Ask("6.7", "7_coach"); e.MoveNext();) yield return e.Current;
            inside = Night.Guests.ToList();
            Click(Choice("Give a group discount"));
            yield return 20;
            Shot("7_coach_discount");
            Events.Continue();
            List<Guest> Group() => Night.Guests.Except(inside).Where(x => x.no > Night.Plan.guests + Night.Plan.vips).ToList();
            for (var e = Until(() => Group().Count >= 6, 12); e.MoveNext();) yield return e.Current;
            Check(Group().Count is >= 6 and <= 8 && Group().All(x => x.kind == GuestType.Tourist && BodyOf(x)), $"kafile {Group().Count} kişi");
            Shot("7_coach_wide");
            if (Group().Count > 0 && BodyOf(Group()[^1]) is { } last) LookAt(last);
            yield return Quiet / 2;
            Shot("7_coach_close");
            IsoCamera.I.Frame();
            for (var e = Until(() => Group().All(x => x.hands > 0 || x.why != Leave.None), 25); e.MoveNext();) yield return e.Current;
            Check(Group().Count(x => x.hands > 0) >= 4, $"kafileden {Group().Count(x => x.hands > 0)} kişi oynadı");
            Shot("7_coach_playing");
            for (var e = Again(); e.MoveNext();) yield return e.Current;
            for (var e = Ask("6.7", "7_coach_again"); e.MoveNext();) yield return e.Current;
            var table = Night.Plan.tables[0];
            float edge = table.edge;
            Events.Pick("edge");
            Check(Mathf.Approximately(table.edge, edge + SpecialTuning.EdgeUp), "kasa payı yükselmedi");
            Events.Continue();
            for (var e = End(); e.MoveNext();) yield return e.Current;
            Check(G.Report.lines.Exists(l => l.stat == Stat.Reputation && l.why == "A coach of tourists"), "itibar düşmedi");
            G.NextDay();
            yield return Quiet;
            if (PaperView.I) PaperView.I.Close();

            // ---------- kayıttan sürer ----------
            int left = Special.Data.owed.Sum(p => p.left);
            Check(left == SpecialTuning.InParts(SpecialTuning.Jackpot[1]) - 2 * Special.Data.owed[0].part, "taksitler gece gece ödenmedi, kalan " + left);
            Clear();
            Special.Sign(375);
            Special.Sign(1200);
            yield return Quiet * 8; // bildirim kalksın
            Fits("8_notes_by_day");
            Shot("8_notes_by_day");
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(Special.Data.owed.Sum(p => p.left) == left, "taksit kayıttan gelmedi");
            Check(NotesBox() != null, "senet kutusu kayıttan gelmedi");
        }

        static VisualElement NotesBox() => Root.Q("Notes");

        /// Sağdaki kutular ekranda mı, üst üste biniyor mu?
        static void Fits(string name)
        {
            if (NotesBox() is not { } box) return;
            var all = box.parent.Children().Where(c => c.resolvedStyle.display != DisplayStyle.None && c.worldBound.height > 1).ToList();
            foreach (var c in all) if (c.worldBound.yMax > Root.worldBound.yMax + 1) Problems.Add($"{name}: {c.name} ekrandan taşıyor {c.worldBound}");
            for (int i = 1; i < all.Count; i++) if (all[i].worldBound.yMin < all[i - 1].worldBound.yMax - 1) Problems.Add($"{name}: {all[i - 1].name} ve {all[i].name} üst üste");
        }

        static IEnumerator Open()
        {
            Clear();
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Again(); e.MoveNext();) yield return e.Current;
        }

        /// Geceyi bitirir, sabahı geçer, kapıları yeniden açar.
        static IEnumerator NextNight()
        {
            for (var e = End(); e.MoveNext();) yield return e.Current;
            G.NextDay();
            yield return Quiet;
            if (PaperView.I) PaperView.I.Close();
            for (var e = Open(); e.MoveNext();) yield return e.Current;
        }

        /// Salonda oynayanlar olana kadar bekler.
        static IEnumerator Again() => Until(() => Night.Inside.Count(g => g.table is { vip: false } && g.hands > 0) >= 4 && Night.Inside.Any(g => g.table?.type == "slot" && g.hands > 0), 30);

        static IEnumerator End()
        {
            Clear();
            G.SkipNight();
            for (int i = 0; i < 600 && G.Phase != Phase.Report; i++) yield return 1;
            Check(G.Phase == Phase.Report, "gece bitmedi: " + G.Phase);
        }

        /// Koşul tutana ya da süre (gerçek saniye) dolana kadar, oyun 3x hızda. expect dışındaki kartlar cevaplanır.
        static IEnumerator Until(System.Func<bool> done, float seconds, string expect = null)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !done() && G.Phase == Phase.Night && Time.realtimeSinceStartup < end;)
            {
                if (Events.Card != null && Events.Card.what.Id != expect) Clear();
                if (Sim.Speed != 3) Hud.I.SetSpeed(3);
                yield return 1;
            }
            Hud.I.SetSpeed(1);
        }

        /// Açık kalmış kartları kapatır.
        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        /// Kartı F1'in yolundan açar ve resmini çeker.
        static IEnumerator Ask(string id, string name)
        {
            Clear();
            var why = Events.Try(id);
            Check(why == null, $"{id} açılmadı: {why}");
            yield return Quiet;
            Card(name);
            Shot(name);
        }

        static VisualElement Choice(string text) =>
            Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text)); // düğmede bedel de yazabilir

        /// Kart ekranın içinde mi, düğmelerin yazısı düğmeye sığıyor mu?
        static void Card(string name)
        {
            var card = Root.Q(className: "ev-card");
            if (card == null) { Problems.Add($"{name}: kart yok"); return; }
            Rect b = card.worldBound, screen = Root.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: kart ekrandan taşıyor {b}");
            foreach (var l in card.Query<Label>().ToList())
                if (l.worldBound.xMax > b.xMax + 1) Problems.Add($"{name}: '{l.text}' karttan taşıyor");
        }

        /// up: kişi ekranın bu kadar altında kalsın, başının üstü görünsün.
        static void LookAt(Agent a, float up = 0)
        {
            if (!a) { Problems.Add("bakılacak kişi yok"); return; }
            var at = a.transform.position;
            IsoCamera.I.target = new Vector3(at.x + up / 2, 0, at.z + up / 2);
            IsoCamera.I.size = 3f;
        }
    }
}
