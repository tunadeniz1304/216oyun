using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Konfor eşyalarının bedeli, konfor sınırı ve çelik kasanın açıklaması (#545).
    public class ComfortTests
    {
        Game g; VenueStats stats;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier = 1, params GameSystem[] more)
        {
            stats = new VenueStats();
            g = Make.Map(more.Append(stats).ToArray());
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 10000, "test");
        }
        static ItemData D(string type) => Catalog.Get(type).NewData();
        ItemData Put(string type) { var d = D(type); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        static VenueValue Comfort => VenueStats.Five.Single(v => v.mod == Mod.Comfort);
        List<string> Panel(ItemData d) { var p = new VisualElement(); stats.ItemPanel(d, p); return p.Query<Label>().ToList().Select(l => l.text).ToList(); }

        // ---------- bedel ----------
        static float PerPoint(string type) => ItemStats.Price(D(type)) / (float)ItemStats.Value(D(type), Mod.Comfort);
        static bool OnlyComfort(ItemStat r) => r.comfort > 0 && r.appeal == 0 && r.security == 0 && r.privacy == 0;

        [TestCase("armchair")] [TestCase("round")] [TestCase("coffee")] [TestCase("tea")] [TestCase("soba")] [TestCase("wc")] [TestCase("drape")]
        public void A_point_of_comfort_costs_no_more_than_on_a_stool(string type)
        {
            Assert.LessOrEqual(PerPoint(type), PerPoint("stool"));
            Assert.GreaterOrEqual(PerPoint(type), PerPoint("stool") * .7f, "tabure de anlamsız kalmasın");
        }

        /// Yalnız konfor veren yeni bir eşya da aynı kurala uyar. Alanı olan (Zones) ve bar tezgâhı başka işler de görür.
        [Test] public void Nothing_that_only_gives_comfort_is_a_bad_buy()
        {
            var other = new[] { "aircon", "sofa" };
            foreach (var r in ItemStats.All.Where(r => OnlyComfort(r) && r.venue > 0 && !Bars.Is(r.key) && !other.Contains(r.key))) Assert.LessOrEqual(PerPoint(r.key), PerPoint("stool"), r.key);
        }

        /// Fiyatlar değişmedi: eski kayıtta kasa oynamaz, eşyanın satış değeri düşmez.
        [TestCase("armchair", 250)] [TestCase("round", 300)] [TestCase("coffee", 150)] [TestCase("tea", 250)] [TestCase("soba", 250)] [TestCase("wc", 350)] [TestCase("drape", 200)]
        public void The_prices_stay(string type, int price) => Assert.AreEqual(price, ItemStats.Price(D(type)));

        // ---------- sınır ----------
        [Test] public void The_limit_is_where_the_night_stops_counting()
        {
            foreach (var (tier, most) in new[] { (1, 32), (2, 48), (3, 72) })
            {
                float Felt(float comfort) => new NightPlan { tier = tier, comfort = comfort }.FeltComfort;
                Assert.AreEqual(most, NightNumbers.ComfortCeiling(tier));
                Assert.Less(Felt(most - 1), Felt(most));
                Assert.AreEqual(Felt(most), Felt(most + 30));
            }
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void The_venue_window_writes_the_limit(int tier)
        {
            Open(tier); int most = NightNumbers.ComfortCeiling(tier);
            Put("armchair");
            Assert.AreEqual($"3 / {most}", stats.Shown(Comfort));
            Assert.IsFalse(stats.Full(Comfort));
            for (int i = 1; i < most / 3; i++) Put("armchair");
            for (int i = 0; i < most % 3; i++) Put("stool");
            Assert.AreEqual(most, stats.Total(Comfort));
            Assert.AreEqual("Full", stats.Shown(Comfort));
            Assert.IsTrue(stats.Full(Comfort));
            Put("stool");
            Assert.AreEqual(most + 1, stats.Total(Comfort));
            Assert.AreEqual("Full", stats.Shown(Comfort));
            foreach (var v in VenueStats.Five.Where(v => v.mod != Mod.Comfort && v.mod != Mod.Appeal)) Assert.AreEqual(VenueStats.Number(stats.Total(v)), stats.Shown(v), v.name);
        }

        [Test] public void The_item_panel_warns_before_you_pay_for_nothing()
        {
            const string full = "Comfort is at its limit of 32. More adds nothing.";
            Open();
            CollectionAssert.DoesNotContain(Panel(D("armchair")), full);
            for (int i = 0; i < 16; i++) Put("armchair");
            CollectionAssert.Contains(Panel(D("stool")), full);
            CollectionAssert.DoesNotContain(Panel(D("plant")), full, "konfor vermeyen eşyada yazmaz");
        }

        // ---------- çelik kasa ----------
        [Test] public void The_steel_safe_says_what_it_does()
        {
            Open();
            Assert.AreEqual("Robbery loss −50%", VenueStats.Effects(D("safe")), "dükkân kartı");
            CollectionAssert.IsSubsetOf(new[] { "Robbery loss −50%", "Robbers who get away take less of your cash. One safe is enough." }, Panel(D("safe")));
        }

        /// Yazan oran soygunun kendisiyle aynı; ikinci kasa bir şey eklemez.
        [Test] public void The_robbery_keeps_that_promise()
        {
            int Lost(int safes)
            {
                Open(1, new Staff(), new Police(), new Events(new RobberyEvent())); g.Set(Stat.Cash, 6000, "test"); // üst sınırın (#742) altında
                Put("slot");
                for (int i = 0; i < safes; i++) Put("safe");
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                var events = g.Find<Events>();
                Assert.IsNotNull(events.Start("4.3"));
                int before = g.Cash;
                for (int i = 0; i < 2000 && events.Lives.Count > 0; i++) g.Tick(.05f);
                int lost = before - g.Cash;
                g.SkipNight(); // soygunun ortak yazısı gece bitince eski hâline döner
                Game.Close();
                return lost;
            }
            int plain = Lost(0);
            Assert.AreEqual(1800, plain, "kasanın %30'u");
            Assert.AreEqual(plain / 2, Lost(1));
            Assert.AreEqual(plain / 2, Lost(2));
        }

        [Test] public void Every_effect_line_is_short_English()
        {
            Open();
            foreach (var r in ItemStats.All.Where(r => r.venue > 0))
            {
                string text = VenueStats.Effects(D(r.key));
                Assert.LessOrEqual(text.Length, 24, $"{r.key}: {text}");
                Assert.IsFalse(LangCheck.IsTurkish(text), text);
            }
        }
    }
}
