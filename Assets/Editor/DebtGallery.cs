using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Borcu, hacizi ve yeraltı kartlarını oyunun içinde gezer; resimleri Builds/debt_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class DebtGallery
    {
        [MenuItem("Casino/Borç Galerisi")]
        public static void Run() => PlayGallery.Run("BORC", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Debt Debt => G.Find<Debt>();
        static Staff Staff => G.Find<Staff>();
        static void Shot(string name) => PlayGallery.Shot("debt_" + name);
        static VisualElement Window => Root.Q(className: "he-window");
        static VisualElement Panel => Root.Q(className: "debt");
        static VisualElement Book => Root.Q(className: "rp");

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7; // her koşuda aynı zar: aynı kartlar, aynı eller
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            Clear();
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            G.SkipNight();
            yield return Quiet;
            Click(Book?.Q(className: "rp-next"));
            yield return 5;
            Clear();

            // ---------- borçsuz pencere ----------
            G.Set(Stat.Cash, 3000, "Test");
            Put("jukebox", 3.4f, 1.6f);
            Put("plant", -3f, -1f);
            Put("jukebox", 3.4f, -.6f);
            Put("chair", -3.4f, -2.4f);
            Put("safe", 3.6f, -2.4f);
            G.Set(Stat.Cash, 1500, "Test");
            yield return 5;
            Click(MenuButton("Loans"));
            yield return Quiet;
            Shot("1_loans_empty");
            Fits(Window, "1_loans_empty");
            Check(Columns().Length == 2 && Offers(0).Length == 4 && Offers(1).Length == 4, "iki sütun ve dörder tutar yok");
            Check(Window.Q<Label>(className: "loan-rule")?.text == "Miss 3 payments in a row and they take your items.", "haciz cümlesi yok");

            // ---------- ikinci tık, faizsiz dakika, duraklatma ----------
            Click(Offers(1)[0]);
            yield return 5;
            Check(G.Cash == 1500 && Debt.Data.shark.left == 0 && Offers(1)[0].Q<Label>(className: "loan-amount")?.text == "Sure? You pay back $650", "tefeci ilk tıkta sormadı");
            Shot("1b_sure");
            Fits(Window, "1b_sure");
            Click(Offers(1)[0]);
            yield return 5;
            Check(G.Cash == 2000 && Debt.Data.shark.free is > 50 and < 60, $"borç alınmadı ya da süre işlemiyor: {G.Cash}, {Debt.Data.shark.free}");
            Check(Window.Q<Label>(className: "loan-free")?.text.StartsWith("No interest if you pay it all") == true, "faizsiz süre yazmıyor");
            Shot("1c_free");
            Fits(Window, "1c_free");
            PauseMenu.I.Open();
            yield return 2;
            float left = Debt.Data.shark.free;
            yield return Quiet;
            Check(Debt.Data.shark.free == left, "duraklatınca süre işledi");
            PauseMenu.I.Close();
            yield return 5;
            Click(Offers(1)[0]);
            yield return 5;
            Check(G.Cash == 2000 && Debt.Data.shark.left > 0 && Asked(1) == "Sure? Pay $500", "kapatmak ilk tıkta sormadı: " + Asked(1));
            Click(Offers(1)[0]);
            yield return 5;
            Check(G.Cash == 1500 && Debt.Data.shark.left == 0, $"hemen kapatınca kasa {G.Cash}");
            string first = Offers(0)[0].Q<Label>(className: "loan-amount").text;
            Click(Offers(0)[0]);
            yield return 5;
            Check(G.Cash == 1500 && Debt.Data.bank.left == 0 && Asked(0) == "Sure? " + first, "banka ilk tıkta sormadı: " + Asked(0));
            Shot("1d_bank_sure");
            Fits(Window, "1d_bank_sure");
            Click(Offers(0)[0]);
            yield return 5;
            Check(Debt.Data.bank.left == 7, "ikinci tıkta banka borcu alınmadı");
            Click(Offers(0)[0]);
            yield return 5;
            Check(Asked(0)?.StartsWith("Sure? Pay ") == true, "banka borcunu kapatmak sormadı");
            Shot("1e_pay_sure");
            Fits(Window, "1e_pay_sure");
            Debt.Wait(60);
            yield return 5;
            Check(Window.Q(className: "loan-free") == null && G.Cash - Debt.Data.bank.Due < 1500, "dakika bitti, faiz yazmıyor");
            Check(Asked(0) == null, "tutar değişti, soru eski tutarla kaldı");
            Click(Offers(0)[0]);
            yield return 5;
            Click(Offers(0)[0]);
            yield return 5;
            Check(G.Cash < 1500 && Debt.Data.bank.left == 0, $"dakikadan sonra faiz kesilmedi: {G.Cash}");
            G.Set(Stat.Cash, 1500, "Test");
            Click(Window.Q(className: "x"));
            yield return 5;

            // ---------- eksi kasadan borç alıp geceyi açmak ----------
            G.Set(Stat.Cash, -300, "Test");
            yield return Quiet * 2;
            var borrow = Root.Q(className: "short-borrow");
            Check(borrow != null, "eksi kasa penceresinde Borrow money yok");
            Shot("2_short");
            Fits(Window, "2_short");
            Click(borrow);
            yield return Quiet;
            Check(Columns().Length == 2, "Loans penceresi açılmadı");
            Click(Offers(1).FirstOrDefault());
            yield return 5;
            Click(Offers(1).FirstOrDefault());
            yield return Quiet;
            Check(G.Cash == 200 && Debt.Data.shark.owed == 650, $"tefeciden alınmadı: kasa {G.Cash}");
            Check(Root.Q(className: "short") == null, "eksi kasa kutusu kalkmadı");
            Click(Offers(0).ElementAtOrDefault(1));
            yield return 5;
            Click(Offers(0).ElementAtOrDefault(1));
            yield return Quiet;
            Check(Debt.Data.bank.left == 7, "bankadan alınmadı");
            Shot("3_loans_both");
            Fits(Window, "3_loans_both");
            Click(Window.Q(className: "x"));
            yield return Quiet;
            Shot("4_panel");
            Fits(Panel, "4_panel");
            // faizsiz süre pencere kapalıyken de kutuda sayar, bitince tutar faizli olur (#687)
            string Due(int i) => Panel.Query<Label>(className: "debt-due").ToList().ElementAtOrDefault(i)?.text ?? "yok";
            string before = Due(0);
            Check(before.Contains("no interest for") && Due(1).Contains("no interest for"), "kutuda faizsiz süre yok: " + before);
            float wait = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < wait) yield return 1;
            Check(Due(0) != before, "kutudaki süre ilerlemedi: " + before);
            Debt.Wait(60);
            yield return 5;
            Check(Due(0) == "Pay it all: " + Lang.Money(Debt.Data.bank.owed), "süre bitti, tutar güncellenmedi: " + Due(0));
            Shot("4b_panel_interest");
            Fits(Panel, "4b_panel_interest");
            Click(Root.Q(className: "open"));
            yield return 5;
            Check(G.Phase == Phase.Night, "borç alınca kapılar açılmadı: " + G.WhyClosed());

            // ---------- bankaya yeten, Rıza'ya yetmeyen gece ----------
            ToClosing();
            G.Set(Stat.Cash, Debt.Data.bank.Instalment + 90, "Test"); // eller bitti, taksitten önce kasa belli
            G.SkipNight();
            yield return Quiet;
            Shot("5_report_missed");
            Fits(Book, "5_report_missed");
            Check(Rows("Rıza’s loan") != null && Rows("Bank loan") != null && Rows("Loan interest") != null, "raporda borç satırları yok");
            Check(G.Report.notes.Any(n => n.StartsWith(Debt.MissedNote)) && Debt.Data.shark.misses == 1, "kaçan taksit yazılmadı: " + string.Join(" / ", G.Report.notes));
            Check(G.Report.good.Contains($"Bank paid on time. Credit score {Debt.Data.score} of 100."), "ödenen taksitin notu raporda yok");

            // ---------- sabah Rıza'nın adamları ----------
            Click(Book.Q(className: "rp-next"));
            yield return Quiet;
            CloseWindow(); // kasa eksideyse önce onun penceresi açılır, kart arkasında bekler
            yield return Quiet;
            // o sabah başka bir kart da gelmiş olabilir: sıra Rıza'nınkine gelene kadar geçilir
            for (int i = 0; i < 4 && Events.Card != null && Events.Card.what.Id != "7.2"; i++)
            {
                Answer();
                yield return Quiet;
            }
            Check(Events.Card?.what.Id == "7.2", "Rıza'nın adamları gelmedi: " + Events.Card?.what.Id);
            Shot("6_card_riza");
            Fits(Root.Q(className: "ev-card"), "6_card_riza");
            Click(Choice("Ask for more time"));
            yield return 10;
            Click(Root.Q(className: "ev-next"));
            yield return 5;
            Clear();
            Check(Debt.Data.shark.grace && Debt.Data.shark.misses == 1, "süre istenmedi");

            // ---------- ek süre gecesi, sonra iki kaçan daha ----------
            // banka borcu "Pay it all" ile kapanır: hacze yalnız Rıza gelsin
            G.Set(Stat.Cash, 2000, "Test");
            Click(MenuButton("Loans"));
            yield return 10;
            Shot("6b_loans_owing");
            Fits(Window, "6b_loans_owing");
            Click(Offers(0).FirstOrDefault());
            yield return 5;
            Click(Offers(0).FirstOrDefault());
            yield return 10;
            Check(Debt.Data.bank.left == 0, "banka borcu kapanmadı");
            CloseWindow();
            yield return 5;
            G.SkipNight();
            yield return 5;
            G.NextDay();
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 6 && (Debt.Data.shark.misses < 2 || Debt.Data.shark.grace); i++) // ikinci kaçanda da süre istenir
            {
                Starve();
                G.NextDay();
                for (var e = Morning(); e.MoveNext();) yield return e.Current;
            }
            CloseWindow();
            yield return 5;
            Shot("7_panel_late");
            Check(Panel.Q(className: "late") != null, "iki kaçanda kutu kızarmadı");
            Check(Panel.Q<Label>(className: "debt-warn")?.text == "Miss one more and they take your items.", "ikinci kaçanda uyarı yok");
            Fits(Panel, "7_panel_late");

            // ---------- rapordayken kapatıp açınca haciz bir kere ----------
            int items = W.data.items.Count;
            Check(Debt.Data.shark.misses == 2 && !Debt.Data.shark.grace, $"haciz öncesi: {Debt.Data.shark.misses} kaçan, ek süre {Debt.Data.shark.grace}");
            Starve();
            yield return 5;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Report && W.data.items.Count == items, "haciz sabahtan önce oldu");
            int till = G.Cash;
            G.NextDay();
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
            Check(G.Cash == till, $"haciz kasayı değiştirdi: {till} → {G.Cash}");
            Check(W.data.items.Count < items && W.items.Count == W.data.items.Count && !W.CanUndo, $"eşya gitmedi ya da geri alınabiliyor: {items} → {W.data.items.Count}");
            Check(Root.Q(className: "seized-window") != null, "haciz penceresi açılmadı");
            Shot("8_seized");
            Fits(Window, "8_seized");
            Click(Window?.Q(className: "loan-offer"));
            yield return Quiet;
            Check(Root.Q(className: "seized-window") == null && Panel == null, "pencere kapanmadı ya da borç kutusu kaldı");
            CloseWindow();
            yield return 10;
            Check(Root.Q(className: "seized-window") == null, "haciz penceresi ikinci kez açıldı");

            // ---------- öteki iki kart ----------
            G.Set(Stat.Cash, 2000, "Test");
            foreach (var (id, shot, key) in new[] { ("7.1", "9_card_gang", "Bargain"), ("7.3", "10_card_dirty", "Refuse") })
            {
                Clear();
                CloseWindow();
                Check(Events.Try(id) == null, id + " açılmadı");
                yield return Quiet;
                Shot(shot);
                Fits(Root.Q(className: "ev-card"), shot);
                Click(Choice(key));
                yield return 10;
                Clear();
                yield return 5;
            }

            // ---------- F1 düğmeleri ve son ekran ----------
            var dev = Object.FindFirstObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            Click(Dev("Borrow from Rıza"));
            Click(Dev("Miss a payment"));
            Check(Debt.Data.shark.left == 5 && Debt.Data.shark.misses == 1, "F1: borç ya da kaçan taksit olmadı");
            dev.Toggle();
            yield return 5;
            // tek masayla bile kapanmayacak kadar borç
            Debt.Data.shark.owed = 50000;
            dev.Toggle();
            yield return 5;
            Click(Dev("Seizure now"));
            yield return Quiet;
            dev.Toggle();
            yield return Quiet;
            Check(G.Phase == Phase.Over && G.Ending == Debt.Ending, $"oyun bitmedi: {G.Phase} {G.Ending}");
            Shot("11_over");
            Fits(Root.Q(className: "career"), "11_over");
        }

        // ---------- yardımcılar ----------
        /// Sütunda onay bekleyen düğmenin yazısı. null: soru yok.
        static string Asked(int column) => Offers(column).FirstOrDefault(b => b.ClassListContains("sure"))?.Q<Label>()?.text;
        static VisualElement[] Columns() => Root.Query(className: "loan-col").ToList().ToArray();
        static VisualElement[] Offers(int column) => Columns().ElementAtOrDefault(column)?.Query(className: "loan-offer").ToList().ToArray() ?? new VisualElement[0];
        static VisualElement Choice(string text) => Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text)); // düğmede şans da yazabilir
        static VisualElement Dev(string text) => Root.parent == null ? null : Root.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == text);
        static string Rows(string name) => Book.Query(className: "rp-row").ToList().Find(r => r.Q<Label>(className: "rp-name").text == name)?.Q<Label>(className: "rp-num").text;
        static void CloseWindow() { if (Window != null) Click(Window.Q(className: "x")); }

        /// Sabahın bekleyen kartları birer birer cevaplanır; her biri bir iki kare sonra açılır.
        static IEnumerator Morning()
        {
            yield return Quiet;
            for (int i = 0; i < 6 && (Events.Card != null || Events.Data.waiting.Count > 0); i++)
            {
                Clear();
                yield return Quiet;
            }
        }

        /// Geceyi kapanışa kadar oynatır: bundan sonra yalnız gece sonu hesabı kalır.
        static void ToClosing()
        {
            for (int i = 0; i < 2000 && G.Phase == Phase.Night; i++)
            {
                Clear();
                G.Tick(.1f);
            }
        }

        /// Kasası boş bir gece: taksit kaçar, rapor açık kalır.
        static void Starve()
        {
            G.OpenNight();
            ToClosing();
            G.Set(Stat.Cash, -3000, "Test");
            G.SkipNight();
        }

        /// Kutu ekranda, içindeki yazılar da kutunun içinde mi? Kayan listenin içi sayılmaz.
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
            }
        }

        static void Clear()
        {
            while (Events.Card != null) Answer();
        }

        static void Answer()
        {
            var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
            if (open != null) Events.Pick(open.key);
            Events.Continue();
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }
    }
}
