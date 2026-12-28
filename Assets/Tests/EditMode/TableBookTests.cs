using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    public class TableBookTests
    {
        Game g;
        TableBook Book => g.Find<TableBook>();
        [TearDown] public void Down() => Game.Close();

        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            g.Find<Shop>()?.Settle();
            return d;
        }

        string Panel(ItemData d)
        {
            var panel = new VisualElement();
            ItemCard.Gain(panel, d);
            g.Find<EdgePanel>().ItemPanel(d, panel);
            return string.Join(" ", panel.Query<Label>().ToList().Select(l => l.text));
        }

        [Test] public void Two_roulettes_keep_their_own_results_and_the_reason_from_that_night()
        {
            var staff = new Staff();
            g = Make.Day(staff, new NightShift(), new TableBook(), new EdgePanel());
            var a = Put("roulette"); var b = Put("roulette");
            staff.Assign(staff.All[0], a.id);
            g.Core.seed = 677;
            g.SkipNight(); g.NextDay();
            var table = g.Find<NightShift>().Sim.Plan.tables.Single(t => t.id == a.id);
            var played = Book.Of(a.id).nights.Single();
            Assert.AreEqual(("roulette", 1, table.take), (Book.Of(a.id).type, played.night, played.take));
            Assert.That(played.occupancy, Is.InRange(1, 100));
            Assert.AreEqual(table.Occupancy, played.occupancy);
            var shut = Book.Of(b.id).nights.Single();
            Assert.AreEqual((0, 0, "No dealer"), (shut.take, shut.occupancy, shut.closed));
            staff.Assign(staff.All[0], b.id);
            Assert.IsNull(g.OutOfUse(b));
            StringAssert.Contains("No dealer", Panel(b));
            StringAssert.DoesNotContain("Few guests", Panel(b));
        }

        [Test] public void The_average_includes_empty_steps_and_survives_closing()
        {
            var table = new GameTable { type = "roulette", seats = 2 };
            var sim = new NightSim(new NightPlan { guests = 1, tables = { table } });
            sim.Run(1.25f); // İlk üç adım boş, sonraki ikisinde bir kişi var.
            sim.Close();
            Assert.AreEqual(20, table.Occupancy);
        }

        [Test] public void The_same_seed_gives_the_same_hands_with_or_without_the_book()
        {
            (int, int, int, int, float) Play(bool record)
            {
                var shift = new NightShift();
                g = record ? Make.Day(shift, new TableBook()) : Make.Day(shift);
                g.Core.seed = 677;
                Put("slot");
                if (record) g.SkipNight(); else Make.PlayNight(g);
                var t = shift.Sim.Plan.tables.Single();
                Assert.Greater(t.hands, 0);
                if (record) Assert.AreEqual(t.Occupancy, Book.Of(t.id).nights.Single().occupancy);
                return (g.Cash, t.hands, t.bets, t.take, shift.Sim.Mood);
            }
            Assert.AreEqual(Play(false), Play(true));
        }

        [Test] public void Old_save_starts_empty_and_only_the_latest_seven_nights_survive_reload()
        {
            g = Make.Day();
            var d = Put("slot");
            var old = g.ToSave();
            g = Game.Open(new NightShift(), new TableBook(), new EdgePanel());
            g.Load(old);
            StringAssert.Contains("No nights played yet.", Panel(d));
            for (int i = 0; i < 9; i++) { g.SkipNight(); g.NextDay(); }
            g.Load(g.ToSave());
            CollectionAssert.AreEqual(Enumerable.Range(3, 7), Book.Of(d.id).nights.Select(n => n.night));
            StringAssert.Contains("Last 7 nights", Panel(d));
        }

        [Test] public void The_sale_question_moves_between_rows_and_only_the_confirmed_book_is_dropped()
        {
            var costs = new Costs();
            g = Make.Day(costs, new Shop(), new ItemShop(), new NightShift(), new TableBook());
            g.Set(Stat.Cash, 90000, "test");
            var a = Put("hilo"); var b = Put("barbut");
            g.SkipNight(); g.NextDay();
            g.Set(Stat.Cash, -1, "test");
            var list = new VisualElement();
            VisualElement Row(ItemData d)
            {
                var row = TycoonHud.Box("he-row", list);
                var button = ShortView.SellButton(d, list, () => costs.Sell(d));
                row.Add(button);
                return button;
            }
            var first = Row(a); var second = Row(b);
            void Press(VisualElement button, ItemData d) => OldVenuesView.Press(button, () => costs.Sell(d), list);
            Press(first, a);
            Assert.AreEqual($"Sure? Sell for {Lang.Money(Costs.SalePrice(a))}", first.Q<Label>().text);
            Press(second, b);
            Assert.IsFalse(first.ClassListContains("ask"));
            StringAssert.StartsWith("Sell for ", first.Q<Label>().text);
            Assert.IsTrue(second.ClassListContains("ask"));
            Assert.AreEqual(-1, g.Cash);
            Assert.AreEqual(2, Book.Data.books.Count);
            Press(second, b);
            Assert.Greater(g.Cash, 0);
            Assert.IsNull(Book.Of(b.id));
            g.Load(g.ToSave());
            Assert.AreEqual(a.id, Book.Data.books.Single().id);
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.IsEmpty(Book.Data.books);
        }

        [Test] public void A_sale_that_is_undone_brings_its_history_back()
        {
            g = Make.Day(new NightShift(), new TableBook());
            var d = Put("slot");
            g.SkipNight(); g.NextDay();
            g.Venue.hall.items.Remove(d);
            Assert.IsNull(Book.Of(d.id));
            g.ToSave();
            g.Venue.hall.items.Add(d);
            Assert.AreEqual(1, Book.Of(d.id).nights.Count);
        }

        [TestCase(85, 320, "Often full. Add a table.")]
        [TestCase(24, 320, "Few guests chose it.")]
        [TestCase(64, -320, "Lucky guests won here.")]
        [TestCase(64, 320, "")]
        public void The_panel_sums_known_nights_and_explains_the_last_one(int seats, int take, string reason)
        {
            g = Make.Day(new TableBook(), new EdgePanel());
            var d = Put("roulette");
            var book = new TableBook.Book { id = d.id, type = d.type };
            Book.Data.books.Add(book);
            book.nights.Add(new TableBook.Entry { night = 1, take = 800 });
            book.nights.Add(new TableBook.Entry { night = 2, take = 790 });
            book.nights.Add(new TableBook.Entry { night = 3, take = take, occupancy = seats });
            string text = Panel(d);
            StringAssert.Contains(take > 0 ? "Last night +$320" : "Last night -$320", text);
            StringAssert.Contains(take > 0 ? "Last 3 nights +$1,910" : "Last 3 nights +$1,270", text);
            StringAssert.Contains($"Seats taken {seats}%", text);
            if (reason.Length > 0) StringAssert.Contains(reason, text);
            else { StringAssert.DoesNotContain("Often full", text); StringAssert.DoesNotContain("Few guests", text); StringAssert.DoesNotContain("Lucky guests", text); }
        }

        [Test] public void The_gain_block_sits_right_under_the_title()
        {
            g = Make.Day(new TableBook(), new EdgePanel());
            var d = Put("roulette");
            var card = new VisualElement();
            card.Add(Hud.Text(Catalog.Get("roulette").name, "side-title"));
            ItemCard.Gain(card, d);
            g.Find<EdgePanel>().ItemPanel(d, card);
            var labels = card.Query<Label>().ToList();
            int title = labels.FindIndex(l => l.ClassListContains("side-title"));
            int gain = labels.FindIndex(l => l.text == "No nights played yet.");
            int keep = labels.FindIndex(l => ItemCard.Full(l).StartsWith("House keeps"));
            Assert.Greater(gain, title);
            Assert.Less(gain, keep);
            Assert.AreEqual(1, card.Children().ToList().IndexOf(card.Q(className: "he-gain")), "kazanç bloğu başlığın hemen altında değil");
            card.Clear(); var plant = new VisualElement(); ItemCard.Gain(plant, Put("plant"));
            Assert.IsNull(plant.Q(className: "he-gain"), "oyun olmayan eşyada kazanç bloğu yok");
        }

        [TestCase(-1)] [TestCase(0)] [TestCase(1)]
        public void The_door_shows_the_bill_and_asks_before_opening(int cash)
        {
            var costs = new Costs();
            g = Make.Day(costs);
            Put("slot");
            g.Set(Stat.Cash, cash, "test");
            string why = cash <= 0 ? "You have no cash to pay winners" : $"Only $1 for winners, keep {Lang.Money(costs.BiggestBet)}";
            string line = $"{why}. Costs {Lang.Money(costs.Tonight)}";
            Assert.AreEqual(why, g.AskFirst());
            Assert.AreEqual((line, TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            Assert.IsFalse(g.PressOpen());
            Assert.AreEqual((line + ". Click again", TycoonHud.DoorLook.Ask), TycoonHud.DoorLine(g));
            Assert.LessOrEqual(TycoonHud.DoorLine(g).text.Length, 62);
            Assert.IsTrue(g.PressOpen());
        }

        [Test] public void Enough_for_the_bet_but_not_the_big_win_warns_once()
        {
            var costs = new Costs();
            g = Make.Day(costs);
            Put("slot");
            g.Set(Stat.Cash, costs.BiggestBet, "test");
            string line = $"Low cash: biggest win {Lang.Money(costs.BiggestWin)}, you have {Lang.Money(g.Cash)}. Costs {Lang.Money(costs.Tonight)}";
            Assert.AreEqual((line, TycoonHud.DoorLook.Warn), TycoonHud.DoorLine(g));
            Assert.LessOrEqual(line.Length, 62);
            Assert.IsTrue(g.PressOpen());
        }
    }
}
