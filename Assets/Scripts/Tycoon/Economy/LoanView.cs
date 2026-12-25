using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Borcun ekranı: sol menüdeki "Loans" penceresi, sağ üstteki borç kutusu ve haciz sabahı penceresi.
    /// Kural yazmaz, yalnız Debt'i gösterir.
    public class LoanView : MonoBehaviour
    {
        const string Title = "Loans";
        static readonly Lender[] lenders = { Lender.Bank, Lender.Shark };

        Debt debt;
        Game game;
        TycoonHud hud;
        VisualElement panel, body;
        string shown;
        /// İkinci tıkı beklenen iş: kimin borcu, almak mı kapatmak mı, kaça. null: yok.
        (Lender l, bool pay, int amount)? asked;
        readonly Dictionary<Lender, Label> clocks = new(), dues = new();

        public static void Attach(TycoonHud hud, Debt debt, Game game)
        {
            var v = new GameObject("LoanView").AddComponent<LoanView>();
            v.hud = hud;
            v.debt = debt;
            v.game = game;
            debt.view = v;
            hud.MenuButton(Ico.Coin, Title, v.Open);
        }

        static string Name(Lender l) => l == Lender.Bank ? "Bank" : "Rıza";

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (!PauseMenu.On && !Sim.Paused && Sim.Speed > 0) debt.Wait(Mathf.Min(Time.unscaledDeltaTime, .25f));
            Panel();
            Clocks();
            if (!debt.News || game.Phase != Phase.Day || hud.Blocks || Narrator.SceneDue || game.Find<Events>()?.Card != null) return;
            debt.News = false;
            Seized();
        }

        // ---------- sağdaki kutu ----------
        /// Borç varken hep görünür; yalnız bir şey değişince yeniden kurulur.
        void Panel()
        {
            string now = "";
            foreach (var l in lenders)
            {
                var loan = debt.Of(l);
                if (loan.left > 0) now += $"{l} {loan.Instalment} {loan.left} {loan.misses} {loan.grace} {ByDay} {loan.Due};";
            }
            if (now == shown) { Dues(); return; }
            shown = now;
            if (now == "")
            {
                if (panel != null) hud.Drop(panel);
                panel = null;
                return;
            }
            if (panel == null)
            {
                panel = hud.Panel("Debt", Slot.Right, When.Always, "Debt");
                panel.AddToClassList("debt");
            }
            panel.Clear();
            dues.Clear();
            panel.Add(Hud.Text("You owe", "debt-title"));
            foreach (var l in lenders)
            {
                var loan = debt.Of(l);
                if (loan.left == 0) continue;
                var box = TycoonHud.Box("debt-loan" + (loan.misses >= DebtNumbers.Misses - 1 ? " late" : ""), panel);
                box.Add(Hud.Text($"{Name(l)}  {Next(loan)}", "debt-next"));
                box.Add(Hud.Text($"{loan.left} left, missed {loan.misses} of {DebtNumbers.Misses}", "debt-left"));
                if (ByDay) box.Add(dues[l] = Hud.Text(DueText(loan), "debt-left debt-due"));
                if (loan.misses == DebtNumbers.Misses - 1) box.Add(Hud.Text("Miss one more and they take your items.", "debt-warn"));
            }
        }

        /// Borç yalnız gündüz kapatılır: gece kutuda kapatma tutarı ve faizsiz süre yazmaz.
        bool ByDay => game.Phase == Phase.Day;

        /// Kutudaki satır: şimdi kapatmanın bedeli ve faizsiz süre. Süre pencere kapalıyken de akar, o yüzden burada da görünür (#687).
        public static string DueText(Loan loan) => $"Pay it all: {Lang.Money(loan.Due)}" + (loan.free > 0 ? $", no interest for {Mathf.CeilToInt(loan.free)} s" : "");

        void Dues()
        {
            foreach (var (l, text) in dues)
            {
                string now = DueText(debt.Of(l));
                if (text.text != now) text.text = now;
            }
        }

        static string Next(Loan loan) => loan.grace ? "nothing tonight" : $"{Lang.Money(loan.Instalment)} tonight";

        // ---------- pencere ----------
        public void Open() => hud.Window(Title, p =>
        {
            p.AddToClassList("loan-window");
            asked = null;
            body = TycoonHud.Box("loan-cols", p);
            p.Add(Hud.Text($"Miss {DebtNumbers.Misses} payments in a row and they take your items.", "loan-rule"));
            Fill();
        }, "Debt");

        void Fill()
        {
            body.Clear();
            clocks.Clear();
            foreach (var l in lenders)
            {
                var col = TycoonHud.Box("loan-col", body);
                col.Add(Hud.Text(Name(l), "loan-name"));
                if (debt.Of(l).left > 0) Owing(col, l);
                else Terms(col, l);
            }
        }

        /// Borç yokken: koşullar ve hazır tutarlar.
        void Terms(VisualElement col, Lender l)
        {
            col.Add(Hud.Text($"{Debt.Rate(l) * 100:0}% interest, paid back over {Debt.Nights(l)} nights.", "loan-line"));
            col.Add(Hud.Text(l == Lender.Bank ? $"Your limit is {Lang.Money(debt.BankLimit)}. Credit score {debt.Data.score} of 100." : "No questions asked.", "loan-line"));
            if (l == Lender.Bank) col.Add(Hud.Text(ScoreText, "loan-line"));
            var offers = debt.Offers(l);
            if (debt.WhyNot(l, offers.Length > 0 ? offers[0] : 0) is { } why) col.Add(Hud.Text(why, "loan-why"));
            foreach (var offer in offers)
            {
                int amount = offer;
                var button = Hud.Btn(null, null, () => Borrow(l, amount), null, "loan-offer");
                if (asked == (l, false, amount))
                {
                    button.AddToClassList("sure");
                    button.Add(Hud.Text(l == Lender.Bank ? $"Sure? Borrow {Lang.Money(amount)}" : $"Sure? You pay back {Lang.Money(Debt.Total(l, amount))}", "loan-amount"));
                }
                else
                {
                    button.Add(Hud.Text($"Borrow {Lang.Money(amount)}", "loan-amount"));
                    button.Add(Hud.Text($"{Lang.Money(Debt.PerNight(l, amount))} a night", "loan-night"));
                }
                button.EnableInClassList("off", debt.WhyNot(l, amount) != null);
                col.Add(button);
            }
        }

        /// Borç varken: ne kadar kaldı, sırada ne var.
        void Owing(VisualElement col, Lender l)
        {
            var loan = debt.Of(l);
            Row(col, "Left to pay", Lang.Money(loan.owed));
            Row(col, "Payments left", loan.left.ToString());
            Row(col, "Next payment", loan.grace ? "Not tonight" : Lang.Money(loan.Instalment));
            Row(col, "Missed", $"{loan.misses} of {DebtNumbers.Misses}");
            if (l == Lender.Bank) Row(col, "Credit score", $"{debt.Data.score} of 100");
            bool sure = asked == (l, true, loan.Due);
            var button = Hud.Btn(null, $"{(sure ? "Sure? Pay" : "Pay it all,")} {Lang.Money(loan.Due)}", () => PayOff(l), null, "loan-offer solo" + (sure ? " sure" : ""));
            button.EnableInClassList("off", game.Cash < loan.Due);
            col.Add(button);
            if (game.Cash < loan.Due) col.Add(Hud.Text($"{Lang.Money(loan.Due - game.Cash)} short", "loan-why"));
            if (l == Lender.Bank) col.Add(Hud.Text(ScoreText, "loan-line"));
            if (loan.free <= 0) return;
            col.Add(clocks[l] = Hud.Text(FreeText(loan), "loan-free"));
        }

        /// Kredi notunu ne değiştirir, ne işe yarar (#591).
        public static string ScoreText => $"Each payment on time: score +{DebtNumbers.OnTime}. Each one you miss: {DebtNumbers.Missed}. A higher score raises your limit.";

        static string FreeText(Loan loan) => $"No interest if you pay it all in the next {Mathf.CeilToInt(loan.free)} seconds.";

        /// Açık penceredeki faizsiz süre: her kare yazılır, bitince pencere yeniden dolar.
        void Clocks()
        {
            if (clocks.Count == 0 || body?.panel == null) return;
            foreach (var l in lenders)
            {
                if (!clocks.TryGetValue(l, out var text)) continue;
                var loan = debt.Of(l);
                if (loan.left == 0 || loan.free <= 0) { Fill(); return; }
                text.text = FreeText(loan);
            }
        }

        static void Row(VisualElement col, string name, string value)
        {
            var row = TycoonHud.Box("he-row", col);
            row.Add(Hud.Text(name, "he-name"));
            row.Add(Hud.Text(value, "he-value"));
        }

        void Borrow(Lender l, int amount)
        {
            if (debt.WhyNot(l, amount) == null && Ask((l, false, amount))) return;
            if (!debt.Borrow(l, amount)) { Sfx.Play("no"); return; }
            Sfx.Play("chip");
            Fill();
        }

        /// İlk tık sorar, ikincisi yapar. true: şimdi soruldu. Tutar değiştiyse (faizsiz süre bitti) yeniden sorulur.
        bool Ask((Lender, bool, int) what)
        {
            if (asked == what) { asked = null; return false; }
            Sfx.Play("click");
            asked = what;
            Fill();
            return true;
        }

        void PayOff(Lender l)
        {
            if (game.Cash >= debt.Of(l).Due && Ask((l, true, debt.Of(l).Due))) return;
            if (!debt.PayOff(l)) { Sfx.Play("no"); return; }
            Sfx.Play("chip");
            Fill();
        }

        // ---------- haciz sabahı ----------
        void Seized() => hud.Window("They took your things", p =>
        {
            p.AddToClassList("seized-window");
            var who = new List<string>();
            foreach (var l in debt.CameToday) who.Add(l == Lender.Bank ? "the bank" : "Rıza’s men");
            string came = string.Join(" and ", who);
            p.Add(Hud.Text($"{char.ToUpper(came[0])}{came.Substring(1)} came this morning for what you owe.", "loan-line"));
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("seized-list");
            p.Add(scroll);
            foreach (var item in debt.TakenToday) scroll.Add(Hud.Text(item, "seized-item"));
            p.Add(Hud.Text("The debt is closed.", "loan-line"));
            p.Add(Hud.Btn(null, "Continue", hud.CloseWindow, null, "loan-offer solo"));
        }, "Debt");
    }
}
