using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Kasa eksiyken gündüzün ekranı: sağ üstte ne kadar eksik olduğu, ortada satılabilecek eşyalar. Pencere her sabah bir kere kendisi açılır.
    /// Para bulmanın öteki yolu aynı penceredeki düğmedir: borç (LoanView).
    public class ShortView : MonoBehaviour
    {
        const string Title = "Your cash is below zero";

        Costs costs;
        Game game;
        TycoonHud hud;
        VisualElement panel, body;
        Label owed;
        int told, shown;

        public static void Attach(TycoonHud hud, Costs costs, Game game)
        {
            var v = new GameObject("ShortView").AddComponent<ShortView>();
            v.hud = hud;
            v.costs = costs;
            v.game = game;
        }

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (!costs.Short)
            {
                if (panel == null) return;
                hud.Drop(panel);
                panel = null;
                return;
            }
            if (panel == null) Build();
            if (shown != game.Cash) owed.text = Lang.Money(shown = game.Cash);
            if (told == game.Night || hud.Blocks || game.Find<Events>()?.Card != null || game.Find<Debt>()?.News == true) return;
            told = game.Night;
            Open();
        }

        void Build()
        {
            panel = hud.Panel("Short", Slot.Right, When.Day, "Report");
            panel.AddToClassList("short");
            panel.Add(Hud.Text(Title, "short-name"));
            panel.Add(owed = Hud.Text(Lang.Money(shown = game.Cash), "short-owed"));
            panel.Add(Hud.Btn(Ico.Coin, "Sell something", Open));
        }

        void Open() => hud.Window(Title, p =>
        {
            p.AddToClassList("short-window");
            body = TycoonHud.Box("short-body", p);
            Fill();
        }, "Report");

        void Fill()
        {
            body.Clear();
            var items = costs.ForSale;
            body.Add(Hud.Text(items.Count > 0
                ? $"You are {Lang.Money(-game.Cash)} short. Sell something or borrow to open the doors tonight."
                : "There is nothing left to sell. Open the doors and earn it back.", "short-line"));
            if (game.Find<Debt>() is { } debt) body.Add(Hud.Btn(Ico.Coin, "Borrow money", debt.OpenWindow, null, "short-borrow"));
            if (items.Count == 0) return;

            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("short-list");
            body.Add(scroll);
            foreach (var d in items)
            {
                var row = TycoonHud.Box("he-row", scroll.contentContainer);
                row.Add(Hud.Text(Lang.T(Catalog.Get(d.type).name) + (costs.InBox(d) ? ", in the box" : ""), "he-name"));
                row.Add(SellButton(d, scroll.contentContainer, () => Sell(d)));
            }
        }

        public static VisualElement SellButton(ItemData d, VisualElement list, System.Action sell) =>
            OldVenuesView.Twice("Sell for " + Lang.Money(Costs.SalePrice(d)), "short-sell", sell, group: list);

        void Sell(ItemData d)
        {
            if (!costs.Sell(d)) { Sfx.Play("no"); return; }
            Sfx.Play("chip");
            if (costs.Short) Fill(); else hud.CloseWindow();
            Hud.I.Toast($"Sold the {ItemNames.InText(d)} for {Lang.Money(Costs.SalePrice(d))}", true);
        }
    }
}
