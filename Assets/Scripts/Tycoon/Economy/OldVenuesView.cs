using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Eski mekânın ekranları: taşınma ekranındaki seçim, haritadaki kart ve sabah sorusu.
    /// Kural yazmaz, yalnız OldVenues'u gösterir.
    public class OldVenuesView : MonoBehaviour
    {
        OldVenues old;
        Game game;
        TycoonHud hud;

        public static void Attach(TycoonHud hud, OldVenues old, Game game)
        {
            var v = new GameObject("OldVenuesView").AddComponent<OldVenuesView>();
            v.hud = hud;
            v.old = old;
            v.game = game;
        }

        static StyleSheet Style => Resources.Load<StyleSheet>("UI/Tycoon/OldVenues");
        static string Signed(int v) => (v > 0 ? "+" : "") + Lang.Money(v);
        static string Lower(VenueData v) => v.name.ToLowerInvariant();
        /// Kapalıyken kira işliyor mu? Binası bizimse işlemez.
        static bool RentDue(OldVenues old, VenueData v) => old.CostOf(v, null) > 0;
        static string SellText(OldVenues old, VenueData v) => $"Sell for {Lang.Money(old.SalePrice(v))}";

        // ---------- sabah sorusu ----------
        /// Sabahın kartı, haciz ya da başka bir pencere varken sıra beklenir.
        bool Free =>
            game.Phase == Phase.Day && !hud.Blocks && !VenueIntro.Playing && game.Find<Debt>()?.News != true &&
            game.Find<Events>() is not { Card: not null } && game.Find<Events>() is not { Data: { waiting: { Count: > 0 } } };

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (!Free || old.Asking is not { } v) return;
            Ask(v);
        }

        void Ask(VenueData v)
        {
            var record = old.Of(v.tier);
            var manager = OldVenues.ManagerOf(v);
            hud.Window(v.name, p =>
            {
                p.styleSheets.Add(Style);
                p.AddToClassList("old-window");
                p.Add(Hud.Text(manager == null ? "Nobody runs it. It stays closed" + (RentDue(old, v) ? " and the rent still runs." : ", but no rent is due.") :
                    record.losses >= OldVenueNumbers.Losses ? $"{record.losses} losing nights in a row." :
                    $"{manager.name} runs it without you. Keep it or sell it?", "old-say"));
                p.Add(Twice(SellText(old, v), "old-sell", () => { old.Sell(v); hud.CloseWindow(); }));
                if (manager == null) p.Add(Hud.Btn(null, "Hire a manager", () => ToMap(v.tier), null, "old-btn"));
                p.Add(Hud.Btn(null, "Keep it", () => { old.Keep(v); hud.CloseWindow(); }, null, "old-btn"));
            }, "OldVenues");
            record.ask = false; // gösterildi
            game.Save();
        }

        void ToMap(int tier)
        {
            hud.CloseWindow();
            var map = game.Find<CityMap>();
            if (map != null && map.Open()) map.Select(VenueDefs.Of(tier).place);
        }

        // ---------- taşınma ekranı ----------
        /// Bırakılan mekân ne olacak? Baştan seçili gelmez (#1140).
        public static void MovePanel(OldVenues old, Game g, VisualElement panel)
        {
            old.Unpick();
            var v = g.Venue;
            var box = TycoonHud.Box("old-move", panel, true);
            box.styleSheets.Add(Style);
            // ekran ödemeden kapanırsa seçim unutulur
            box.RegisterCallback<DetachFromPanelEvent>(_ => old.Unpick());
            box.Add(Hud.Text($"What happens to the {Lower(v)}?", "old-title"));
            var row = TycoonHud.Box("old-picks", box);

            // satışta eşyalar ve kalan personel de gider: oyuncu bunu ödemeden önce okur
            const string ask = "Pick a manager to keep it, or sell it.";
            var fate = Hud.Text(ask, "old-own");
            var picks = new List<VisualElement>();
            void Pick(Worker w, params string[] lines)
            {
                var pick = TycoonHud.Box("old-pick", row, true);
                picks.Add(pick);
                pick.Add(Hud.Text(lines[0], "old-pick-name"));
                for (int i = 1; i < lines.Length; i++) pick.Add(Hud.Text(lines[i], "old-pick-line"));
                pick.RegisterCallback<ClickEvent>(_ =>
                {
                    Sfx.Play("click");
                    old.Pick(w);
                    fate.text = Fate(w);
                    foreach (var other in picks) other.EnableInClassList("on", other == pick);
                });
            }
            foreach (var w in old.Candidates)
                Pick(w, w.name, $"Skill {w.skill}, loyalty {w.loyalty}", $"Wage {Lang.Money(OldVenues.WageAt(v, w))} a night",
                    $"About {Signed(old.EarnedBy(v, w) - old.CostOf(v, w))} a night");
            // boşaltılan salon müdürle daha az kazanır (#985); satış fiyatı değişmez
            if (Mathf.RoundToInt((1 - old.LeftIn(v.hall)) * 100) is > 0 and var less)
                box.Add(Hud.Text($"You took items out of the hall. With a manager it earns {(less > 99 ? "nothing" : less + "% less")}.", "old-own"));
            Pick(null, "Sell it", $"+{Lang.Money(old.SalePrice(v))}");
            box.Add(fate);
            // kendi müdürünüz kalıyorsa seçilecek bir şey yoktur: önceki seçim de kalkar (#1140)
            box.userData = (Action<Worker>)(mine =>
            {
                if (mine != null)
                {
                    old.Unpick();
                    foreach (var pick in picks) pick.RemoveFromClassList("on");
                }
                row.SetEnabled(mine == null);
                fate.text = mine != null ? $"{mine.name} stays and runs it. Nothing to pick." : old.Picked ? Fate(old.Chosen) : ask;
            });

            if (g.Find<Staff>()?.All is { } people)
                foreach (var w in people)
                    if (w.Role == Role.Manager) { box.Add(Hud.Text($"If {w.name} stays, you keep the {Lower(v)} and {w.name} runs it.", "old-own")); break; }
        }

        /// Taşınma ekranı: mekânda kalan kendi müdürünüz. null: kalmıyor, seçim istenir.
        public static void Stays(VisualElement panel, Worker mine) => (panel.Q(className: "old-move")?.userData as Action<Worker>)?.Invoke(mine);

        static string Fate(Worker manager) => manager == null
            ? "Its items, its rooms and anyone who stays go with it."
            : $"{manager.name} runs it with its items and anyone who stays.";

        // ---------- haritadaki kart ----------
        /// Eski mekânın kartı. false: burada eski mekân yok, harita kendi kartını çizer.
        public static bool Card(OldVenues old, Game g, VisualElement card, int tier)
        {
            if (Moving.PastOf(tier) is not { } v) return false;
            card.styleSheets.Add(Style);
            var manager = OldVenues.ManagerOf(v);
            var record = old.Of(tier);

            card.Add(Hud.Text(manager != null ? $"{manager.name} runs it, skill {manager.skill}." : RentDue(old, v) ? "No manager. Only the rent runs." : "No manager. No rent is due.", "map-say"));
            if (manager != null) Row(card, "Loyalty", $"{manager.loyalty} of {StaffTuning.MaxLevel}");
            Row(card, "Left there", $"{Count(v.hall.items.Count, "item", "items")}, {Count(v.people.Count, "person", "people")}");
            if (record is { night: > 0 })
            {
                card.Add(Hud.Text("Last night", "map-group"));
                Row(card, "Earned", Lang.Money(record.earned));
                Row(card, "Cost", Lang.Money(record.cost));
                Row(card, "Net", Signed(record.earned - record.cost));
            }

            if (manager != null)
                card.Add(Twice("Let the manager go", "old-dismiss", () => old.Dismiss(v)));
            else Managers(old, g, card, v, old.EarnedBy, old.CostOf);

            card.Add(Twice(SellText(old, v), "old-sell", () => old.Sell(v)));
            return true;
        }

        /// Rakibin binası (#848): satılıkken bedeli ve düğmesi, bizimken müdürü ve son gecesi. false: rakip oyunda, harita kendi kartını çizer.
        public static bool RivalBuilding(OldVenues old, Game g, VisualElement card, District d)
        {
            card.styleSheets.Add(Style);
            if (old.Bought(d) is not { } v)
            {
                if (g.Find<Rivals>()?.ForSale(d) != true) return false;
                int price = OldVenues.PriceOf(d);
                card.Add(Hud.Text("The owner gives up. Hire a manager and it earns for you every night. Its guests do not move to your place.", "map-say"));
                Row(card, "Price", Lang.Money(price));
                var why = old.WhyNotBuilding(d);
                if (why != null) card.Add(Hud.Text(why, "map-say map-warn"));
                else card.Add(Twice($"Buy for {Lang.Money(price)}", "old-hire", () => old.BuyBuilding(d)));
                return true;
            }
            var manager = OldVenues.ManagerOf(v);
            card.Add(Hud.Text(manager != null ? $"{manager.name} runs it, skill {manager.skill}." : "It is yours, but closed. Hire a manager to open it.", "map-say"));
            if (manager == null)
            {
                Managers(old, g, card, v, OldVenues.BuildingEarns, OldVenues.WageAt);
                return true;
            }
            Row(card, "Loyalty", $"{manager.loyalty} of {StaffTuning.MaxLevel}");
            if (old.NightOf(v) is { night: > 0 } r)
            {
                card.Add(Hud.Text("Last night", "map-group"));
                Row(card, "Earned", Lang.Money(r.earned));
                Row(card, "Cost", Lang.Money(r.cost));
                Row(card, "Net", Signed(r.earned - r.cost));
            }
            card.Add(Twice("Let the manager go", "old-dismiss", () => old.Dismiss(v)));
            return true;
        }

        /// Müdür adayları ve oturulan mekândaki müdürümüz. cost: o müdürle gecelik gider.
        static void Managers(OldVenues old, Game g, VisualElement card, VenueData v, Func<VenueData, Worker, int> earns, Func<VenueData, Worker, int> cost)
        {
            card.Add(Hud.Text("Hire a manager", "map-group"));
            void Hire(Worker w, string who, string sure) =>
                card.Add(Twice($"{who}, skill {w.skill}, {Lang.Money(OldVenues.WageAt(v, w))}: {Signed(earns(v, w) - cost(v, w))}", "old-hire", () => old.Hire(v, w), sure));
            foreach (var w in old.Candidates) Hire(w, w.name, $"Hire {w.name} for {Lang.Money(OldVenues.WageAt(v, w))} a night");
            if (g.Find<Staff>()?.All is { } people)
                foreach (var w in new List<Worker>(people))
                    if (w.Role == Role.Manager) Hire(w, $"Your {w.name}", $"{w.name} leaves the {Lower(g.Venue)}");
        }

        static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

        static void Row(VisualElement card, string name, string value)
        {
            var row = TycoonHud.Box("map-row line old-line", card);
            row.Add(Hud.Text(name, "map-key"));
            row.Add(Hud.Text(value, "map-value"));
        }

        // ---------- geri alınamayan düğmeler ----------
        const string Sure = "Sure? ";

        /// Satışın, müdür tutmanın ve bırakmanın geri dönüşü yok: ilk tıklama sorar, ikincisi yapar. sure: sorunun yazısı, yoksa düğmeninki.
        internal static VisualElement Twice(string text, string cls, Action act, string sure = null, VisualElement group = null)
        {
            VisualElement b = null;
            b = Hud.Btn(null, text, () => Press(b, act, group), null, "old-btn " + cls);
            b.userData = (text, Sure + (sure ?? text));
            return b;
        }

        /// Yanındaki düğme sorulmuşsa o eski yazısına döner: aynı anda tek soru açık kalır.
        public static void Press(VisualElement button, Action act, VisualElement group = null)
        {
            if (button.ClassListContains("ask")) { act(); return; }
            (group ?? button.parent)?.Query(className: "ask").ForEach(other => Ask(other, false));
            Ask(button, true);
        }

        static void Ask(VisualElement button, bool on)
        {
            if (button.userData is (string plain, string sure)) button.Q<Label>().text = on ? sure : plain;
            button.EnableInClassList("ask", on);
        }
    }
}
