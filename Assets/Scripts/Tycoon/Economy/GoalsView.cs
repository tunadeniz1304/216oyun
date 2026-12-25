using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Sağ üst köşe: sıradaki mekâna ne kadar kaldı ve açık hedefler. Hedef bitince üst ortada birkaç saniye kutlama kartı durur.
    /// Kural yazmaz: şartları haritaya (CityMap.CanBuy), hedefleri Goals'a sorar.
    public class GoalsView : MonoBehaviour
    {
        public static GoalsView I;

        /// Kutlama kartının ekranda kaldığı süre ve sıradakinden önceki boşluk.
        const float Shows = 4.5f, Gap = .4f;

        Goals goals;
        Game game;
        TycoonHud hud;
        VisualElement panel, layer, card;
        Label what, gift;
        readonly Queue<Goal> waiting = new();
        float remaining, nextLook, nextGuess;
        string drawn, guess;

        /// Kutlama kartı ekranda mı?
        public bool Celebrating => card.ClassListContains("show");

        public static void Attach(TycoonHud hud, Goals goals, Game game)
        {
            var v = new GameObject("GoalsView").AddComponent<GoalsView>();
            v.goals = goals;
            v.game = game;
            v.hud = hud;
            v.Build();
            I = v;
        }

        void Build()
        {
            panel = hud.Panel("Goals", Slot.Right, When.Always, "Goals");
            panel.AddToClassList("goals");

            // kutlama kendi katında: açık pencerenin perdesi üstünü örtmesin
            layer = TycoonHud.Box("root", hud.GetComponent<UIDocument>().rootVisualElement);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Goals"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            card = TycoonHud.Box("panel goal-card", layer);
            TycoonHud.Box("goal-star", card).Add(new Icon(Ico.Star, 30));
            var words = TycoonHud.Box("goal-words", card);
            words.Add(Hud.Text("GOAL DONE", "goal-head"));
            words.Add(what = Hud.Text("", "goal-name"));
            words.Add(gift = Hud.Text("", "goal-gift"));

            pane = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            pane.AddToClassList("goals-list");

            goals.Reached += waiting.Enqueue;
        }

        void OnDestroy() { if (I == this) I = null; }

        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            panel.EnableInClassList("slim", Hud.I.SideOpen); // yanda eşya paneli varken yalnız ad ve damgalar kalır
            if (!Hud.I.SideOpen) Shorten();
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + .1f;
                Draw();
            }
            Celebrate();
        }

        // ---------- köşe paneli ----------
        (int count, DailyOrder.Choice? choice) shown = (-1, null);
        ScrollView pane; // büyük yazıda hedef listesi: sığmayınca gizlenmez, kayar (#670)
        float whole; // hedef listesi açıkken panelin boyu
        /// Borç gibi başka kutular da varken sütun dükkâna değecekse hedef listesi çekilir, yer açılınca geri gelir.
        void Shorten()
        {
            bool brief = panel.ClassListContains("brief");
            if (!brief) whole = panel.layout.height;
            float rest = panel.parent.layout.height - panel.layout.height;
            if (pane.parent == panel)
            {
                float others = panel.layout.height - (brief ? 0 : pane.layout.height) + rest, room = Hud.I.DockTop - panel.parent.layout.yMin - others - 8;
                if (float.IsNaN(room)) return; // henüz ölçülmedi
                pane.style.maxHeight = Mathf.Max(room, 0);
                panel.EnableInClassList("brief", room < (brief ? 140 : 90));
                return;
            }
            panel.EnableInClassList("brief", panel.parent.layout.yMin + whole + rest > Hud.I.DockTop);
        }

        /// Yalnız yazan bir şey değişince yeniden çizer, düğme tıklanırken yerinde kalsın.
        void Draw()
        {
            var next = game.Venue == null ? null : VenueDefs.Of(game.Venue.tier + 1);
            var map = game.Find<CityMap>();
            var check = next == null ? null : map.CanBuy(next);
            var open = goals.Open;
            var late = game.Find<LateGoals>();
            bool nothingLeft = LateGoals.NothingLeftToBuy(game);
            var lateGoal = late?.Current;
            var finalGoal = late?.FinalGoal;
            int galaFee = late?.GalaFee ?? LateGoalNumbers.GalaFee;
            bool canAffordGala = game.Cash >= galaFee;

            string now = $"{Settings.Text}|{goals.Title}|{game.Phase}|{game.Night}|{nothingLeft}|{lateGoal?.key}|{finalGoal?.key}|{late?.Earned}|{late?.FinalProgress}|{late?.CanShowGala}|{late?.GalaBooked}|{late?.GalaWait}|{galaFee}|{late?.IsClub}|{canAffordGala}|{late?.SellsGrand}|{late?.GalaAsked()}|{late?.GalaAsked(true)}|{Guess(late)}";
            if (check != null) foreach (var t in check.terms) now += $"|{t.need} {t.now} {t.done}";
            foreach (var g in open) now += $"|{g.key} {goals.Progress(g.key)}";
            if (check?.demo == true) now += "|demo";
            var order = game.Find<DailyOrder>();
            bool today = order?.Visible == true;
            if (today) now += $"|{order.Sentence}|{order.Data.choice}|{order.Progress}";
            if (now == drawn || game.Venue == null) return;
            drawn = now;
            int count = open.Count + (lateGoal != null ? 1 : 0) + (finalGoal != null ? 1 : 0);
            DailyOrder.Choice? choice = today ? order.Data.choice : null;
            if (shown != (count, choice)) { shown = (count, choice); panel.RemoveFromClassList("brief"); } // boyu değişti, yeniden ölçülsün

            panel.Clear();
            panel.EnableInClassList("ready", check?.Ok == true);
            if (next == null) panel.Add(Hud.Text("YOUR TITLE", "goals-head"));
            var row = TycoonHud.Box("goals-row", panel);
            row.Add(Hud.Text(next?.name ?? goals.Title, "goals-name"));
            if (check != null) foreach (var t in check.terms) Stamp(row, t);
            if (today) Today(order);
            if (check != null && (check.Ok || check.DemoEnds)) Ready(map, check.DemoEnds);
            if (next == null && nothingLeft) panel.Add(Hud.Text("Nothing left to buy.", "goals-reward"));

            bool showGala = late != null && late.CanShowGala;
            if (open.Count == 0 && lateGoal == null && finalGoal == null && !showGala)
            {
                if (next == null) panel.Add(Hud.Text("Every goal is done.", "goals-reward"));
                return;
            }
            pane.Clear();
            if (Settings.Text == TextSize.Large) panel.Add(pane);
            var list = pane.parent == panel ? pane.contentContainer : TycoonHud.Box("goals-list", panel);
            if (open.Count > 0)
            {
                list.Add(Hud.Text("GOALS", "goals-head"));
                foreach (var g in open) Row(list, g, lateGoal == null && finalGoal == null);
            }
            if (lateGoal != null || finalGoal != null)
            {
                var head = Hud.Text("NEXT GOAL", "goals-head");
                if (open.Count > 0) head.style.marginTop = 8;
                list.Add(head);
                if (lateGoal != null) LateRow(list, lateGoal, late);
                if (finalGoal != null) FinalRow(list, finalGoal, late);
            }
            else if (open.Count == 0 && next == null)
            {
                list.Add(Hud.Text("Every goal is done.", "goals-reward"));
            }
            if (showGala) Gala(list, late);
        }

        /// Galanın tahmini ve neden tutulamadığı. Bütün salona bakar, o yüzden saniyede bir.
        string Guess(LateGoals late)
        {
            if (late == null || !late.CanShowGala || late.GalaBooked || late.GalaWait > 0 || game.Phase != Phase.Day) return guess = null;
            if (guess != null && Time.unscaledTime < nextGuess) return guess;
            nextGuess = Time.unscaledTime + 1;
            return guess = $"{late.WhyNotGala()} {late.GalaGuess()} {(late.SellsGrand ? late.WhyNotGala(true) + late.GalaGuess(true) : "")}";
        }

        static string Reward(Goal g) => "Reward: " + g.reward;

        public static void Stamp(VisualElement row, BuyTerm t)
        {
            var stamp = TycoonHud.Box("goals-stamp", row, true);
            stamp.EnableInClassList("done", t.done);
            stamp.tooltip = $"{t.need} {t.now}";
            TycoonHud.Box("goals-fill", stamp).style.height = Length.Percent(t.progress * 100);
            stamp.Add(new Icon(t.need switch { Need.Goals => Ico.Check, Need.Reputation => Ico.Star, _ => Ico.Coin }, 18));
        }

        void Today(DailyOrder order)
        {
            var box = TycoonHud.Box("goals-today", panel);
            var head = TycoonHud.Box("goals-row", box);
            head.Add(Hud.Text("TODAY", "goals-head"));
            bool ask = order.Data.choice == DailyOrder.Choice.Pending;
            head.Add(Hud.Text(ask ? "Reward: " + order.Reward : order.Progress, "goals-now"));
            box.Add(Hud.Text(order.Sentence, "goals-text"));
            if (!ask) return;
            var buttons = TycoonHud.Box("goals-row", box);
            buttons.Add(Hud.Btn(null, "Accept", () => order.Answer(true), null, "goals-answer"));
            buttons.Add(Hud.Btn(null, "No thanks", () => order.Answer(false), null, "goals-answer"));
        }

        void Ready(CityMap map, bool demoEnds)
        {
            if (demoEnds) panel.Add(Hud.Text(Demo.EndTitle, "goals-ready"));
            if (demoEnds && game.Phase != Phase.Day) return;
            if (game.Phase != Phase.Day) { panel.Add(Hud.Text("Ready. Buy it in the morning.", "goals-ready")); return; }
            panel.Add(Hud.Btn(Ico.Door, demoEnds ? "See the map" : "Buy it on the map", () => { if (!map.Open()) Sfx.Play("no"); }, null, "goals-buy"));
        }

        /// gift: ödülü de yazılsın mı? Geç hedefle birlikte sütun uzamasın diye yazılmaz.
        void Row(VisualElement list, Goal g, bool gift = true)
        {
            var box = TycoonHud.Box("goals-goal", list);
            box.Add(new Icon(Ico.Star, 19));
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            if (goals.Progress(g.key) is { } now) row.Add(Hud.Text(now, "goals-now"));
            if (gift) words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void LateRow(VisualElement list, Goal g, LateGoals late)
        {
            var box = TycoonHud.Box("goals-goal", list);
            box.Add(new Icon(Ico.Star, 19));
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            row.Add(Hud.Text($"{late.Percent}%", "goals-now"));
            words.Add(Hud.Text($"{Lang.Money(late.Earned)} of {Lang.Money(late.Target)}", "goals-reward"));
            words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void FinalRow(VisualElement list, Goal g, LateGoals late)
        {
            var box = TycoonHud.Box("goals-goal", list);
            box.Add(new Icon(Ico.Star, 19));
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            row.Add(Hud.Text(late.FinalProgress, "goals-now"));
            words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void Gala(VisualElement list, LateGoals late)
        {
            if (late.GalaBooked)
            {
                list.Add(Hud.Text(late.IsClub ? "Club gala tonight." : "Gala night tonight.", "goals-ready"));
                if (game.Phase == Phase.Day)
                    list.Add(Hud.Btn(Ico.Close, late.IsClub ? "Cancel club gala" : "Cancel gala", () =>
                    {
                        if (late.CancelGala()) { Sfx.Play("click"); Hud.I.Toast(late.IsClub ? "Club gala cancelled, cash is back" : "Gala cancelled, cash is back", true); drawn = null; Draw(); }
                        else Sfx.Play("no");
                    }, null, "goals-buy"));
            }
            else if (game.Phase == Phase.Day)
            {
                if (late.GalaWait > 0)
                {
                    string label = late.IsClub ? "Club gala" : "Gala";
                    list.Add(Hud.Text(late.GalaWait == 1 ? $"{label} ready tomorrow." : $"{label} ready in {late.GalaWait} nights.", "goals-reward"));
                }
                else
                {
                    Host(list, late, false);
                    // bir gala veren getirisini biliyor: büyük galayla birlikte sütun ekrana sığsın
                    if (!late.SellsGrand) list.Add(Hud.Text(late.GalaAboutText, "goals-reward"));
                    else
                    {
                        Host(list, late, true);
                        if (late.WhyNotGala(true) == null) list.Add(Hud.Text(LateGoals.GrandAbout, "goals-reward"));
                    }
                }
            }
        }

        /// Gala düğmesi (#650): ilk basış sorar, ikincisi öder. Altında beklenen kapı parası ya da eksik olan yazar.
        void Host(VisualElement list, LateGoals late, bool grand)
        {
            string name = grand ? "grand gala" : late.IsClub ? "club gala" : "gala", fee = Lang.Money(late.FeeOf(grand));
            string why = late.WhyNotGala(grand);
            bool ask = late.GalaAsked(grand);
            var btn = Hud.Btn(ask ? null : Ico.Star, ask ? $"Sure? Host {name} {fee}" : $"Host {name} ({fee})", () =>
            {
                if (late.WhyNotGala(grand) is { } w) { Sfx.Play("no"); Hud.I.Toast(w); }
                else if (late.PressGala(grand)) { Sfx.Play("cash"); Hud.I.Toast($"{late.GalaTitle} booked", true); }
                else Sfx.Play("click");
                drawn = null;
                Draw();
            }, null, "goals-buy");
            btn.EnableInClassList("off", why != null);
            btn.EnableInClassList("ask", ask);
            list.Add(btn);
            list.Add(Hud.Text(why ?? late.GalaGuess(grand), "goals-guess"));
        }

        // ---------- kutlama ----------
        public static bool AdvanceCard(bool help, bool paused, bool busy, float dt, ref float left)
        {
            if (help || paused || busy) return false;
            left = Mathf.Max(0, left - dt);
            return true;
        }

        /// Oyuncu salona bakabiliyorken gösterir: açılış sahnesi, olay kartı, açık pencere, harita ve rapor bitene kadar sırada bekler.
        void Celebrate()
        {
            bool busy = GameMode.FullScreen || TycoonHud.I.WindowOpen || VenueIntro.Playing || Narrator.Busy || game.Find<Events>()?.Card != null;
            bool free = AdvanceCard(Hud.I.HelpOpen, PauseMenu.On, busy, Time.unscaledDeltaTime, ref remaining);
            layer.style.display = free ? DisplayStyle.Flex : DisplayStyle.None;
            if (!free) return;
            Trophies.Hang(game);
            Place();
            if (Celebrating) { if (remaining <= 0) { card.RemoveFromClassList("show"); remaining = Gap; } return; }
            if (waiting.Count == 0 || remaining > 0) return;

            var g = waiting.Dequeue();
            what.text = g.text;
            gift.text = Reward(g);
            card.AddToClassList("show");
            remaining = Shows;
            Sfx.Play("win");
        }

        /// Üst ortada, uyarı yazısının (.toast) altında. Sağ sütunda borç ve kasa kutularını örtüyordu (#543).
        void Place()
        {
            float wide = card.layout.width;
            if (!(wide > 1)) return;
            card.style.left = Mathf.Round((layer.layout.width - wide) / 2);
            // seçili eşyanın düğmeleri oradaysa onların altına iner
            float top = CardTop, tall = card.layout.height;
            var shop = layer.parent.Q(className: "drawer");
            float floor = shop != null && shop.resolvedStyle.display != DisplayStyle.None ? layer.WorldToLocal(shop.worldBound).yMin : float.MaxValue; // dükkânın üst kenarı
            var tools = layer.parent.Q(className: "float");
            if (tools != null && tools.resolvedStyle.display != DisplayStyle.None)
            {
                var at = layer.WorldToLocal(tools.worldBound);
                if (at.Overlaps(new Rect(card.style.left.value.value, CardTop - CardGap, wide, card.layout.height + 2 * CardGap)))
                {
                    top = at.yMax + CardGap;
                    // büyük yazıda altta dükkân vardır: kart ona binecekse düğmelerin üstüne, orada tuş ipuçları varsa soluna geçer (#670)
                    if (top + tall > floor)
                    {
                        float above = at.yMin - CardGap - tall, beside = at.xMin - CardGap - wide;
                        var hint = layer.parent.Q(className: "hint-in");
                        float least = hint != null && hint.resolvedStyle.display != DisplayStyle.None && hint.layout.height > 1 ? layer.WorldToLocal(hint.worldBound).yMax + CardGap : LeastTop;
                        if (above < least && beside >= LeastLeft)
                        {
                            top = least;
                            card.style.left = Mathf.Round(beside);
                        }
                        else if (above >= LeastTop) top = above;
                    }
                }
            }
            if (top + tall > floor) top = Mathf.Max(LeastTop, floor - CardGap - tall); // çok geniş ekranda dükkân yükselir
            card.style.top = top;
            // büyük yazıda kapı düğmesi ortaya yaklaşır: kart ona binecekse sola kayar (#670)
            var door = Settings.Text == TextSize.Large ? layer.parent.Q(className: "he-actions") : null;
            if (door == null || !(door.layout.width > 1) || door.resolvedStyle.display == DisplayStyle.None) return;
            var doorAt = layer.WorldToLocal(door.worldBound);
            if (doorAt.Overlaps(new Rect(card.style.left.value.value, top, wide + CardGap, card.layout.height))) card.style.left = Mathf.Max(CardGap, Mathf.Round(doorAt.xMin - CardGap - wide));
        }
        const float CardTop = 206, CardGap = 10, LeastTop = 104, LeastLeft = 200;
    }
}
