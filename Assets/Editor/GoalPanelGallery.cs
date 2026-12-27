using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hedef sütunu, gala ve olay simgesinin önündeki kart (#737).
    public static class GoalPanelGallery
    {
        [MenuItem("Casino/Hedef Paneli Galerisi")]
        public static void Run() => PlayGallery.Run("HEDEFPANEL", Walk);

        static bool Shown(VisualElement e)
        {
            if (e == null || !e.visible || !(e.worldBound.width > 1 && e.worldBound.height > 1)) return false;
            for (; e != null; e = e.parent)
                if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f) return false;
            return true;
        }

        static VisualElement Layer(VisualElement e)
        {
            while (e.parent != Root) e = e.parent;
            return e;
        }

        static IEnumerator Walk()
        {
            CheckText = true;
            var before = Settings.Text;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor);
            yield return 10;
            var g = Game.I;
            g.Set(Stat.Cash, 90000, "Test");
            Check(g.MoveIn(VenueDefs.Of(3).Make(), 0), "kumarhane açılmadı");
            yield return 10;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            g.Find<FirstNight>().Again(false);
            g.Find<FirstNight>().EndTour();
            var table = World.I.Add(Catalog.Get("hilo").NewData()).data;
            yield return 6;
            var staff = g.Find<Staff>();
            staff.FillTables();
            if (staff.DealerOf(table.id) == null) staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            yield return 8;
            g.SkipNight();
            g.NextDay();
            yield return 20;
            while (g.Find<Events>().Card != null) yield return 4;
            g.Core.night = LateGoalNumbers.OpenNight;
            var order = g.Find<DailyOrder>();
            order.DayStart();
            Check(order.Visible, "günlük istek yok");
            var debt = g.Find<Debt>();
            Check(debt.Borrow(Lender.Bank, debt.Offers(Lender.Bank)[0]), "borç alınamadı");
            if (Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));

            bool scrolled = false;
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080), (1024, 768) })
            {
                Settings.Text = size;
                Size(w, h);
                yield return 30;
                string name = $"goalpanel_{w}x{h}_{size}";
                var panel = Root.Q("Goals");
                var actions = TycoonHud.I.DoorActions;
                var pane = panel.Q<ScrollView>();
                Check(Shown(panel) && Shown(Root.Q("Debt")), name + " hedef veya borç kutusu yok");
                Check(Shown(actions.Q(className: "he-last-btn")) && Shown(actions.Q(className: "open")) &&
                    actions.Query<Label>().ToList().Any(l => Shown(l) && l.text.StartsWith("Poster:")), name + " kapı düğmeleri eksik");
                Check(!panel.worldBound.Overlaps(actions.worldBound), $"{name} üst üste {panel.worldBound} / {actions.worldBound}");
                Check(Shown(pane) && Shown(pane?.Q(className: "goals-buy")), name + " gala listesi yok");
                if (!Shown(pane)) continue;
                Check(panel.Query(className: "goals-answer").ToList().Count(b => Shown(b) && !pane.Contains(b)) == 2, name + " cevaplar yok");
                pane.scrollOffset = Vector2.zero;
                yield return 5;
                PlayGallery.Shot(name);
                var last = pane.contentContainer.Children().Last();
                pane.scrollOffset = new Vector2(0, pane.verticalScroller.highValue);
                yield return 8;
                var view = pane.contentViewport.worldBound;
                scrolled |= pane.scrollOffset.y > 0;
                Check(Shown(last) && last.worldBound.yMax <= view.yMax + 2 && last.worldBound.yMax > view.yMin &&
                    (pane.contentContainer.layout.height <= view.height + 2 || pane.scrollOffset.y > 0), name + " son satıra inilemiyor");
                PlayGallery.Shot(name + "_end");
            }

            Check(scrolled, "uzun liste hiç kaymadı");
            Settings.Text = TextSize.Normal;
            Size(1280, 720);
            yield return 15;
            Check(g.OpenNight(), "kapı açılmadı: " + g.WhyClosed());
            yield return 15;
            var events = g.Find<Events>();
            while (events.Card != null) yield return 4;
            events.Try("1.5");
            g.Find<Goals>().Force(Goals.EveryRoom);
            var card = Root.Q(className: "goal-card");
            for (int i = 0; i < 120 && !Shown(card); i++) yield return 1;
            yield return 12;
            var pin = Root.Query(className: "ev-pin").ToList().FirstOrDefault(Shown);
            Check(Shown(card) && pin != null, "kart veya olay simgesi yok");
            if (pin != null && Shown(card))
            {
                // Gerçek simgeyi kartın kenarına kaydır, yarısı altında kalsın.
                var delta = new Vector2(card.worldBound.xMin, card.worldBound.center.y) - pin.worldBound.center;
                pin.parent.style.translate = new Translate(delta.x, delta.y);
                yield return 5;
                Check(pin.worldBound.Overlaps(card.worldBound) && Root.IndexOf(Layer(card)) > Root.IndexOf(Layer(pin)), "kart simgenin önünde değil");
                Check(card.pickingMode == PickingMode.Ignore && Layer(card).pickingMode == PickingMode.Ignore, "kart tıklamayı kesiyor");
                PlayGallery.Shot("goalpanel_card");
            }
            Settings.Text = before;
        }
    }
}
