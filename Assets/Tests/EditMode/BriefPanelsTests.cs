using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Gece raporu özetle açılır, uzun açıklamalar ayrıntıda ya da ipucunda durur (#784).
    public class BriefPanelsTests
    {
        Game g; World oldWorld, world;
        // Necmi'nin portresi çizilirken gövde, dünyanın kişi ölçülerini okur
        [SetUp] public void Up() { oldWorld = World.I; World.I = world = new GameObject("World").AddComponent<World>(); world.data = new LayoutData(); }
        [TearDown] public void Down() { Game.Close(); World.I = oldWorld; Object.DestroyImmediate(world.gameObject); }

        VisualElement Page()
        {
            g = Game.Open(new Costs(), new Shop(), new ItemShop(), new Wear(), new Renovation(), new Rooms(), new ReportScreen());
            g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            g.Add(Stat.Cash, -120, "Sofa"); g.SkipNight();
            g.Report.lines.Add(new ReportLine { stat = Stat.Cash, why = HouseEdge.Of("hilo").name, amount = 300, times = 1 }); g.Report.end[0] += 300;
            g.Report.heard.Clear(); foreach (var (t, n) in new[] { ("Too hot", 5), ("Too loud", 3), ("No seats", 1) }) g.Report.heard.Add(new HeardLine { text = t, count = n });
            var page = new VisualElement();
            Assert.IsTrue(g.Find<ReportScreen>().DrawPage(Phase.Report, page));
            return page;
        }

        static bool Hidden(VisualElement e) { for (; e != null; e = e.parent) if (e.ClassListContains("rp-fold") && !e.ClassListContains("rp-open")) return true; return false; }
        static string[] Seen(VisualElement page) => page.Query<Label>().ToList().Where(l => !Hidden(l)).Select(l => l.text).ToArray();

        [Test] public void The_report_opens_as_a_summary()
        {
            var page = Page(); var seen = Seen(page); var all = page.Query<Label>().ToList().Select(l => l.text).ToArray();
            foreach (var part in new[] { "Income", "Costs", "Heard at the door", "Reputation" }) CollectionAssert.Contains(seen, part);
            foreach (var row in new[] { HouseEdge.Of("hilo").name, "Rent", "“Too loud”" }) { CollectionAssert.DoesNotContain(seen, row); CollectionAssert.Contains(all, row, "ayrıntıda durmalı"); }
            CollectionAssert.Contains(seen, "“Too hot”", "en çok duyulan şikâyet özette de yazar");
            Assert.IsFalse(page.Query<Label>(className: "rp-why").ToList().Any(l => !Hidden(l)), "özette açıklama satırı yok");
        }

        /// Üçten fazla şikâyet sessizce kesilmez (#1166).
        [Test] public void Five_complaints_say_how_many_are_left()
        {
            bool Says(VisualElement p, string t) => p.Query<Label>().ToList().Any(l => l.text == t);
            Assert.IsFalse(Says(Page(), "and 2 more"));
            foreach (var t in new[] { "Too dark", "Too dear" }) g.Report.heard.Add(new HeardLine { text = t, count = 1 });
            var page = new VisualElement(); Assert.IsTrue(g.Find<ReportScreen>().DrawPage(Phase.Report, page)); Assert.IsTrue(Says(page, "and 2 more"));
        }

        /// Özet satırlarının toplamı defterin büyük sayısıdır.
        [Test] public void The_summary_rows_add_up_to_the_big_number()
        {
            var page = Page(); var s = new ReportSheet(g.Report);
            int Row(string name) => page.Query(className: "rp-part-row").ToList().Where(r => r.Q<Label>(className: "rp-name").text == name)
                .Select(r => r.Q<Label>(className: "rp-num").text).Where(t => t != "–").Select(t => int.Parse(t.Replace("$", "").Replace(",", "").Replace(".", "").Replace("+", ""))).FirstOrDefault();
            Assert.AreEqual(s.Tonight, Row("Income") + Row("Costs") + Row("Events") + Row("Old venues"));
            Assert.AreNotEqual(0, Row("Costs"));
        }

        [Test] public void A_gauge_keeps_its_reasons_in_the_hint()
        {
            foreach (var row in Page().Query(className: "rp-gauge").ToList()) Assert.IsNotEmpty(row.tooltip);
        }

        /// Sağlam eşyada yazı kalkar, tehlikedeki eşyanın uyarısı yerinde durur.
        [Test] public void Only_a_worn_item_talks()
        {
            g = Game.Open(new Costs(), new Shop(), new ItemShop(), new Wear(), new Renovation(), new Rooms()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            VisualElement Panel(int wear) { var d = Catalog.Get("jukebox").NewData(); d.id = g.Venue.hall.nextId++; d.wear = wear; g.Venue.hall.items.Add(d); var p = new VisualElement(); g.Find<Wear>().ItemPanel(d, p); return p; }
            var fine = Panel(10); Assert.IsNull(fine.Q(className: "wear-say")); StringAssert.Contains("every night", fine.Q(className: "wear").tooltip);
            StringAssert.Contains("Can break down tonight", Panel(80).Q<Label>(className: "wear-say").text);
        }
    }
}
