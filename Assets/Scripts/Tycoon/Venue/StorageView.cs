using System.Linq;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Karton kutunun ekranı: göstergelerin yanındaki simge ve açılan küçük liste. Karta basınca eşya ele gelir.
    public static class StorageView
    {
        public const string Name = "Box";

        public static void Attach(TycoonHud hud, Game g)
        {
            int Count() => g.Venue?.hall.box.Count ?? 0;
            var icon = hud.TopButton(Ico.Carton, "storage", () => Tip(Count(), g.Phase == Phase.Day), () =>
            {
                if (g.Phase != Phase.Day || Count() == 0) { Sfx.Play("no"); return; }
                Sfx.Play("click");
                hud.Window(Name, p => Fill(hud, g, p), "Storage");
            });
            void Look() => icon.EnableInClassList("off", Count() == 0 || g.Phase != Phase.Day);
            Look();
            icon.schedule.Execute(Look).Every(200);
        }

        public static string Tip(int count, bool day) =>
            count == 0 ? "Box: empty. Select an item to put it in." :
            (count == 1 ? "Box: 1 item." : $"Box: {count} items.") + (day ? " Click to take one out." : " Opens by day.");

        public const string Comes = "These come with you";

        /// Taşınma ekranında kutudakiler (#985): aynı eşya tek kartta, sayısı adının yanında. Kutu boşsa satır çıkmaz.
        public static void MovePanel(Game g, VisualElement panel)
        {
            var box = g.Venue?.hall.box;
            if (box == null || box.Count == 0) return;
            var row = TycoonHud.Box("move-box", panel);
            row.Add(Hud.Text($"{Comes}. Carrying them costs {Lang.Money(MoveNumbers.CarryCost(g))}.", "move-box-title"));
            var strip = new ScrollView(ScrollViewMode.Horizontal) { verticalScrollerVisibility = ScrollerVisibility.Hidden };
            strip.AddToClassList("move-box-list");
            row.Add(strip);
            foreach (var same in box.GroupBy(d => d.type))
            {
                var card = TycoonHud.Box("move-box-card", strip.contentContainer);
                var pic = TycoonHud.Box("move-box-pic", card);
                if (ThumbStudio.Pics.TryGetValue(same.Key, out var tex)) pic.style.backgroundImage = tex; else ThumbStudio.Prioritize(same.Key);
                card.Add(Hud.Text(Lang.T(Catalog.Get(same.Key).name) + (same.Count() > 1 ? $" ×{same.Count()}" : ""), "move-box-name"));
            }
        }

        static void Fill(TycoonHud hud, Game g, VisualElement panel)
        {
            panel.AddToClassList("st-window");
            if (g.Venue.hall.box.Count > 1)
            {
                var all = Hud.Btn(null, "Select all", () => { hud.CloseWindow(); BuildController.I.TakeAllFromBox(); }, null, "st-all");
                all.tooltip = "Place them one after another";
                panel.Add(all);
            }
            var list = TycoonHud.Box("st-list", TycoonHud.Scroll("st-scroll", panel));
            foreach (var d in g.Venue.hall.box)
            {
                int id = d.id;
                var def = Catalog.Get(d.type);
                var card = TycoonHud.Box("st-card", list, true);
                var pic = TycoonHud.Box("st-pic", card);
                if (ThumbStudio.Pics.TryGetValue(d.type, out var tex)) pic.style.backgroundImage = tex; else ThumbStudio.Prioritize(d.type);
                card.Add(Hud.Text(def.name, "st-name"));
                if (ItemStats.Breaks(d.type)) card.Add(Hud.Text(Wear.IsBroken(d) ? "Broken" : $"Durability {Wear.Durability(d)}", "st-note"));
                card.RegisterCallback<ClickEvent>(_ =>
                {
                    Sfx.Play("click");
                    hud.CloseWindow();
                    BuildController.I.TakeFromBox(id);
                });
            }
        }
    }
}
