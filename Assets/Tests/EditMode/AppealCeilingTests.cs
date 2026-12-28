using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Appeal mekân büyüdükçe daha çok sayılır, aynı süsün kopyası gittikçe az verir (#431).
    public class AppealCeilingTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData Put(Game g, string type, float len = 0) { var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        static float Appeal(Game g) => g.Value(Mod.Appeal);
        static int Demand(int tier, float appeal) => NightNumbers.Demand(tier, 50, appeal, 1, 999);
        static string Shown(Game g) => g.Find<VenueStats>().Shown(VenueStats.Five[0]);

        static Game Venue(int tier)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 5;
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.SkipNight(); g.NextDay(); g.Venue.hall.items.Clear(); g.Set(Stat.Cash, 200000, "test"); g.Set(Stat.Reputation, 50, "test");
            return g;
        }

        // ---------- tavan ----------
        [Test] public void Each_venue_uses_appeal_up_to_its_own_ceiling()
        {
            CollectionAssert.AreEqual(new[] { 13, 30, 50 }, new[] { 1, 2, 3 }.Select(NightNumbers.AppealCeiling));
            foreach (int tier in new[] { 1, 2, 3 })
            {
                int most = NightNumbers.AppealCeiling(tier);
                Assert.AreEqual(Demand(tier, most), Demand(tier, most + 40), $"{tier}. mekân tavandan sonra büyümez");
                Assert.Greater(Demand(tier, most), Demand(tier, most - 5), $"{tier}. mekân tavana kadar büyür");
            }
        }

        /// İlk 13 puan eskisi gibi; sonrası çok daha yavaş, yoksa dolu salon sınırsız büyür (docs/DENGE.md).
        [Test] public void Points_past_thirteen_count_for_much_less()
        {
            Assert.AreEqual(33, Demand(3, 10), "15 × (1 + 10 × 0,12)");
            Assert.AreEqual(43, Demand(3, 30), "15 × (1 + 13 × 0,12 + 17 × 0,02)");
            Assert.AreEqual(49, Demand(3, 50), "15 × (1 + 13 × 0,12 + 37 × 0,02)");
        }

        [Test] public void The_stage_room_brings_more_guests_to_the_casino()
        {
            var g = Venue(3);
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Electricity)));
            for (int i = 0; i < 12; i++) Put(g, "slot", 4);
            var night = g.Find<NightShift>();
            float appeal = Appeal(g); int before = night.Plan().guests;
            Assert.Greater(appeal, 13); Assert.Less(appeal, NightNumbers.AppealCeiling(3));

            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Stage)), g.Find<Rooms>().WhyNot(RoomDefs.Of(RoomKind.Stage)));

            Assert.Greater(night.Plan().guests, before);
        }

        // ---------- aynı süs ----------
        [Test] public void Every_extra_copy_adds_less_than_the_one_before()
        {
            var g = Venue(2);
            float Added() { float before = Appeal(g); Put(g, "neon"); return Appeal(g) - before; }
            float first = Added(), second = Added(), third = Added();
            Assert.AreEqual(ItemStats.Value(Catalog.Get("neon").NewData(), Mod.Appeal), first, 1e-4f, "ilki tam sayılır");
            Assert.Less(second, first); Assert.Less(third, second); Assert.Greater(third, 0);
        }

        [Test] public void Ten_mirrors_give_less_than_ten_different_decorations()
        {
            var g = Venue(2); float empty = Appeal(g);
            for (int i = 0; i < 10; i++) Put(g, "mirror");
            float mirrors = Appeal(g) - empty;

            g.Venue.hall.items.Clear();
            foreach (var type in new[] { "mirror", "plant", "painting", "rug", "poster", "tv", "radio", "neon", "jukebox", "payphone" }) Put(g, type);
            float different = Appeal(g) - empty;

            Assert.Less(mirrors, different / 2);
        }

        // ---------- panel ----------
        [Test] public void The_panel_says_how_much_appeal_the_venue_can_use()
        {
            var g = Venue(2); Put(g, "jukebox");
            Assert.AreEqual($"{VenueStats.Number(Appeal(g))} / 30", Shown(g));
            var comfort = VenueStats.Five[1];
            Assert.AreEqual($"{VenueStats.Number(g.Find<VenueStats>().Total(comfort))} / 48", g.Find<VenueStats>().Shown(comfort), "Comfort'un tavanı her mekânda aynı (#545)");
        }

        [Test] public void Full_appeal_keeps_renovations_compact_and_explains_the_limit_on_hover()
        {
            var g = Venue(1);
            foreach (var type in new[] { "neon", "painting", "rug", "mirror", "plant", "poster", "jukebox" }) Put(g, type);
            Assert.Greater(Appeal(g), NightNumbers.AppealCeiling(1));
            Assert.AreEqual("Full", Shown(g));

            var body = new VisualElement();
            typeof(VenueStats).GetMethod("Upgrades", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(g.Find<VenueStats>(), new object[] { body });
            Assert.IsFalse(body.Query<Label>().ToList().Any(l => l.text is "Details" or "Summary"));
            var appeal = body.Q(className: "vs-value");
            Assert.AreEqual("Full", appeal.Q<Label>(className: "vs-total").text);
            Assert.AreEqual("Guests cannot be drawn any further", appeal.Q<Label>(className: "vs-full").text);
            StringAssert.StartsWith($"Limit for normal guests: {NightNumbers.AppealCeiling(1)}, you have {VenueStats.Number(Appeal(g))}. New decor still raises Style.", appeal.tooltip);
            Assert.AreEqual(1, body.Query(className: "vs-full").ToList().Count, "dolmayan kart kısa kalır");
            var rows = body.Query(className: "vs-work").ToList();
            Assert.AreEqual(VenueNumbers.Renovations.Length, rows.Count);
            foreach (var r in VenueNumbers.Renovations)
            {
                var row = rows.Single(c => c.Q<Label>(className: "vs-name").text == r.name);
                Assert.IsTrue(row.ClassListContains("compact"));
                StringAssert.Contains(r.about, row.tooltip);
                Assert.IsFalse(row.Query<Label>().ToList().Any(l => l.text.Contains(r.about)));
                if (r.appeal > 0) Assert.AreEqual($"Appeal +{r.appeal}", row.Q<Label>(className: "vs-gain").text);
            }
        }

        [Test] public void The_item_panel_shows_what_one_more_copy_would_really_add()
        {
            var g = Venue(2); Put(g, "neon");
            string Line(ItemData d) { var panel = new VisualElement(); g.Find<VenueStats>().ItemPanel(d, panel); return panel.Q<Label>(className: "vs-adds").text; }
            int full = ItemStats.Value(Catalog.Get("neon").NewData(), Mod.Appeal);
            StringAssert.Contains($"Appeal +{VenueStats.Number(full / 2f)}", Line(Catalog.Get("neon").NewData()), "dükkânda: ikinci kopya");
            StringAssert.Contains($"Appeal +{full}", Line(g.Venue.hall.items[0]), "tek kopya tam sayılır");
        }
    }
}
