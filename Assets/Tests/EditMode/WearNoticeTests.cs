using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Tamir önce sorar, dayanıklılık raporda görünür, bakım fonu yeni eşyada da işe yarar (#541).
    public class WearNoticeTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Wear wear;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            (World.I, Crowd.I) = (null, null);
            wear = new Wear();
            g = Make.Map(wear);
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 5000, "test");
        }
        [TearDown] public void Down() { Game.Close(); (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        ItemData Put(string type, int left)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.wear) = (g.Venue.hall.nextId++, 100 - left);
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Pass(int nights) { for (int i = 0; i < nights; i++) { g.SkipNight(); g.NextDay(); } }

        // ---------- tamir ----------
        [Test] public void The_first_press_asks_and_the_second_pays()
        {
            var d = Put("roulette", 96);
            Assert.IsFalse(wear.Press(d)); Assert.IsTrue(wear.Asked(d)); Assert.AreEqual((5000, 96), (g.Cash, Wear.Durability(d)));
            Assert.IsTrue(wear.Press(d)); Assert.IsFalse(wear.Asked(d)); Assert.AreEqual((4976, 100), (g.Cash, Wear.Durability(d)));
        }

        [Test] public void The_question_belongs_to_one_item_and_one_price()
        {
            var a = Put("roulette", 96); var b = Put("aircon", 50);
            wear.Press(a); Assert.IsFalse(wear.Press(b)); Assert.IsFalse(wear.Asked(a)); Assert.IsTrue(wear.Asked(b));
            b.broken = true; Assert.IsFalse(wear.Press(b), "bedel arttı, yeniden sorar"); Assert.AreEqual(5000, g.Cash);
            wear.ItemPanel(b, new VisualElement()); Assert.IsFalse(wear.Asked(b), "panel yeniden çizilince soru unutulur");
        }

        [Test] public void What_cannot_be_repaired_is_not_asked()
        {
            var d = Put("aircon", 50); d.broken = true;
            g.Set(Stat.Cash, 10, "test"); Assert.IsFalse(wear.Press(d)); Assert.IsFalse(wear.Asked(d));
            var fine = Put("aircon", 100); Assert.IsFalse(wear.Press(fine)); Assert.IsFalse(wear.Asked(fine));
        }

        // ---------- görünen yıpranma ----------
        [Test] public void The_report_says_how_much_is_left()
        {
            Put("aircon", 80); Put("jukebox", 60); Put("sofa", 100);
            g.SkipNight();
            Assert.AreEqual("Durability -4% tonight. Most worn: jukebox, 56%", wear.ReportLine(g.Report));
            Assert.IsEmpty(g.Report.notes);
            var h = Game.Open(new Wear()); h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.AreEqual("Durability -4% tonight. Most worn: jukebox, 56%", h.Find<Wear>().ReportLine(h.Report), "kayıttan sonra da aynı");
        }

        [Test] public void Nothing_that_wears_means_no_line()
        {
            Put("sofa", 100); g.SkipNight(); Assert.IsNull(wear.ReportLine(g.Report));
        }

        [Test] public void The_night_something_wears_out_is_told_once()
        {
            Put("jukebox", 32); g.SkipNight();
            Assert.AreEqual("The jukebox is worn out and can break down. Repair it by day.", g.Report.notes.Single());
            g.NextDay(); g.SkipNight(); Assert.IsEmpty(g.Report.notes, "her gece tekrarlamaz"); g.NextDay();
            Put("aircon", 31); Put("neon", 30); g.SkipNight();
            Assert.AreEqual("2 things are worn out and can break down. Repair them by day.", g.Report.notes.Single());
        }

        // ---------- bakım fonu ----------
        [TestCase(0, 60)] [TestCase(1, 70)] [TestCase(2, 80)]
        public void The_fund_slows_the_wear_of_new_things(int level, int left)
        {
            var d = Put("jukebox", 100);
            Assert.IsNull(wear.SetFund(level));
            Pass(10);
            Assert.AreEqual(left, Wear.Durability(d));
        }

        /// On gecede ödenen fon, tamirden tasarruf edilenin en çok bir buçuk katıdır; kalanı arıza ihtimalinin düşmesidir.
        [TestCase(1)] [TestCase(2)]
        public void The_fund_gives_back_most_of_its_price(int level)
        {
            var d = Put("roulette", 100);
            Pass(10); int without = Wear.RepairPrice(d);
            d.wear = 0; wear.SetFund(level); int paid = wear.FundTonight * 10;
            Pass(10); Assert.LessOrEqual(paid, 1.5f * (without - Wear.RepairPrice(d)));
        }
    }
}
