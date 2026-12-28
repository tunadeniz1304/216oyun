using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kulübün kiralık masası (#938): kart, üç gece, gelir satırları, kapalı kural, eski hâline dönüş.
    public class ClubTableTests
    {
        Game g; Events events; Staff staff; ClubTable club;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            if (HouseEdge.NeedsDealer(type)) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            return d;
        }

        void Open(int tier = 2, bool bar = true, bool others = true, int seed = 938)
        {
            events = new Events(new ClubEvent()); staff = new Staff(); club = new ClubTable();
            g = Make.Map(events, staff, club, new NightShift(), new TableBook(), new EdgePanel(), new Heat());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 20000, "test"); g.Set(Stat.Heat, 20, "test"); g.Set(Stat.Reputation, 50, "test");
            Put("roulette");
            if (others) { Put("slot"); Put("slot"); Put("slot"); }
            if (bar) { Put("bar"); staff.ForceHire(Role.Bartender); }
        }
        void Accept(string key = "lease") { Assert.IsNull(events.Try(ClubTable.Card)); events.Pick(key); events.Continue(); }
        ItemData Table => g.Venue.hall.items.Find(d => d.type == "roulette");
        static float Sum(NightReport r, Stat stat, string why) => r.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);
        void Night() { g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase); }

        [Test] public void The_table_is_theirs_for_three_nights_and_then_ours_again()
        {
            Open(); Accept();
            for (int i = 0; i < ClubNumbers.Nights; i++)
            {
                Assert.IsTrue(club.Holds(Table), "gece " + g.Night);
                Assert.AreEqual(ClubTable.Leased, g.OutOfUse(Table));
                Assert.AreEqual(ClubNumbers.Nights - i, club.NightsLeft);
                Night();
                Assert.AreEqual(ClubNumbers.Lease(2), Sum(g.Report, Stat.Cash, ClubTable.Lease));
                Assert.Greater(Sum(g.Report, Stat.Cash, ClubTable.Bar), 0);
                Assert.AreEqual(0, Sum(g.Report, Stat.Cash, "Roulette"), "masanın parası kasaya girmez");
                var income = new ReportSheet(g.Report).income.Select(r => r.name).ToList();
                CollectionAssert.IsSubsetOf(new[] { ClubTable.Lease, ClubTable.Bar }, income);
                g.NextDay();
            }
            Assert.IsFalse(club.Active);
            Assert.IsNull(g.OutOfUse(Table));
            Night();
            Assert.AreEqual(0, Sum(g.Report, Stat.Cash, ClubTable.Lease));
        }

        [Test] public void Not_now_changes_nothing()
        {
            Open();
            string before = JsonUtility.ToJson(g.Venue); int cash = g.Cash;
            Accept("no");
            Assert.AreEqual(before, JsonUtility.ToJson(g.Venue)); Assert.AreEqual(cash, g.Cash); Assert.IsFalse(club.Active); Assert.IsNull(g.OutOfUse(Table));
        }

        [Test] public void Their_table_is_outside_our_edge_and_the_rule_raise()
        {
            Open(); HouseEdge.SetRule(Table, 1); Accept();
            Assert.IsTrue(g.OpenNight());
            for (int i = 0; i < 200; i++) g.Tick(.25f);
            var t = g.Find<NightShift>().Sim.Plan.tables.Find(x => x.id == Table.id);
            Assert.IsFalse(t.open); Assert.AreEqual(0, t.hands, "haksız oyun ortalamasına girecek eli yok");
            Assert.AreEqual("Table closed", g.Find<EdgePanel>().RaiseText(t, out bool available)); Assert.IsFalse(available);
        }

        [Test] public void The_lease_does_not_draw_the_police()
        {
            Open(bar: false); Accept();
            g.Venue.hall.items.RemoveAll(d => d.type == "slot"); // gecenin tek geliri kira
            Night();
            Assert.AreEqual(ClubNumbers.Lease(2), g.Report.Profit);
            Assert.AreEqual(0, Sum(g.Report, Stat.Heat, "Big profit"));
        }

        [Test] public void They_argue_at_most_once_in_a_lease()
        {
            int rows = 0;
            for (int seed = 0; seed < 25; seed++)
            {
                Open(seed: seed); Accept();
                float heat = 0, name = 0;
                for (int i = 0; i < ClubNumbers.Nights; i++) { Night(); heat += Sum(g.Report, Stat.Heat, ClubTable.Row); name += Sum(g.Report, Stat.Reputation, ClubTable.Row); g.NextDay(); }
                Assert.That(heat, Is.EqualTo(0).Or.EqualTo(ClubNumbers.RowHeat)); Assert.AreEqual(-heat, name);
                if (heat > 0) rows++;
                Game.Close();
            }
            Assert.That(rows, Is.InRange(5, 24), "bazen olur, her zaman değil");
        }

        [Test] public void Closing_early_or_losing_the_table_pays_nothing()
        {
            Open(); Accept();
            Assert.IsTrue(g.OpenNight());
            for (int i = 0; i < 40; i++) g.Tick(.25f);
            g.CloseEarly();
            for (int i = 0; i < 400 && g.Phase != Phase.Report; i++) g.Tick(.25f);
            Assert.IsTrue(g.ClosedEarly); Assert.AreEqual(0, club.Income);
            g.NextDay();
            g.Venue.hall.items.Remove(Table);
            Night();
            Assert.AreEqual(0, club.Income);
        }

        [Test] public void Without_a_bar_only_the_rent_comes()
        {
            Open(bar: false); Assert.IsFalse(events.Find(ClubTable.Card).CanHappen(), "bar yokken kart kendiliğinden gelmez");
            Accept(); Night();
            Assert.AreEqual(ClubNumbers.Lease(2), club.Income);
        }

        [Test] public void The_card_waits_for_the_second_venue_and_leaves_us_a_game()
        {
            Open(tier: 1); Assert.IsNotNull(events.Try(ClubTable.Card)); Game.Close();
            Open(others: false); Assert.IsNotNull(events.Try(ClubTable.Card), "tek oyun verilmez"); Game.Close();
            Open(); Assert.IsTrue(events.Find(ClubTable.Card).CanHappen());
            Accept(); Assert.IsFalse(events.Find(ClubTable.Card).CanHappen(), "kira sürerken yeniden gelmez");
        }

        [Test] public void A_lease_survives_a_save_but_not_a_move()
        {
            Open(); Accept();
            int id = Table.id;
            Night(); g.NextDay();
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close();
            club = new ClubTable();
            g = Game.Open(new Events(new ClubEvent()), new Staff(), club, new NightShift()); g.Load(file);
            Assert.AreEqual(id, club.Data.table); Assert.AreEqual(2, club.NightsLeft);
            g.OpenMap(); Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            Assert.IsFalse(club.Active);
        }

        [Test] public void The_card_says_which_table_and_what_it_pays()
        {
            Open(); Night(); g.NextDay(); // masanın bir gecelik geçmişi olsun
            Assert.IsNull(events.Try(ClubTable.Card));
            string note = events.Card.choices.Single(c => c.key == "lease").note;
            StringAssert.Contains("Roulette", note); StringAssert.Contains(Lang.Money(ClubNumbers.Lease(2)), note); StringAssert.Contains("It made about", note);
            // kapalı geçen gece ortalamaya girmez
            var nights = g.Find<TableBook>().Of(Table.id).nights; nights.Clear();
            nights.Add(new TableBook.Entry { take = 400 }); nights.Add(new TableBook.Entry { closed = ClubTable.Leased });
            StringAssert.Contains($"It made about {Lang.Money(400)} a night", events.Card.what.Note("lease"));
        }
    }
}
