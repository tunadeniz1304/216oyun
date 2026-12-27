using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Oyuncunun iki adımlı reklamı, taşınırken aynı gün iadesi, rakip kartlarının mahalleye uyması ve bedava çay yazısı (#595).
    public class RivalCampaignTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g;
        Rivals Rivals => g.Find<Rivals>();
        Events Events => g.Find<Events>();
        Staff Staff => g.Find<Staff>();

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        /// Bütün sistemlerle gerçek oyun: mekân, masalar, krupiyeler ve kasa.
        void OpenVenue(int tier, int tables, int cash, int reputation = 30, float heat = 0, int seed = 595)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(seed);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            var staff = g.Find<Staff>();
            for (int i = 0; i < tables; i++)
            {
                var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
                staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, cash, "test"); g.Set(Stat.Reputation, reputation, "test"); g.Set(Stat.Heat, heat, "test");
        }

        /// Yalnız rakip kartlarının gerektirdiği sistemlerle küçük oyun.
        void OpenCards(int tier, int cash, params GameSystem[] systems)
        {
            g = Make.Map(systems);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test"); g.Set(Stat.Reputation, 40, "test");
        }

        void Show(string id) => Assert.IsNull(Events.Try(id), id);
        void Answer(string key) { Events.Pick(key); Events.Continue(); }
        Choice Choice(string key) => Events.Card.choices.Find(c => c.key == key);

        void AnswerAll()
        {
            for (int i = 0; i < 20 && Events.Card != null; i++)
            {
                if (Events.Card.result == null && Events.Card.choices.Find(c => c.why == null) is { } c) Events.Pick(c.key);
                Events.Continue();
            }
        }
        void Night()
        {
            AnswerAll();
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) AnswerAll();
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        Worker Dealer(int skill)
        {
            var w = Staff.ForceHire(Role.Dealer);
            Staff.AddSkill(w, skill - w.skill);
            return w;
        }

        static void NoWords(string text, params string[] banned)
        {
            Assert.IsNotNull(text);
            string lower = text.ToLowerInvariant();
            foreach (string word in banned)
                Assert.IsFalse(lower.Contains(word.ToLowerInvariant()), $"\"{word}\" yazıda olmamalı: {text}");
        }

        // ---------- oyuncunun reklamı ----------
        [Test] public void Campaign_requires_two_clicks_to_confirm_and_resets_when_forgotten()
        {
            OpenVenue(2, tables: 6, cash: 10000);
            Assert.IsNull(Rivals.WhyNoCampaign());
            Assert.IsFalse(Rivals.CampaignAsked);

            int cash = g.Cash; float heat = g.Get(Stat.Heat);
            Assert.IsFalse(Rivals.PressCampaign());
            Assert.IsTrue(Rivals.CampaignAsked);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(heat, g.Get(Stat.Heat), .001f);
            Assert.IsFalse(Rivals.Advertised);

            Rivals.ForgetCampaign();
            Assert.IsFalse(Rivals.CampaignAsked);

            cash = g.Cash; heat = g.Get(Stat.Heat);
            Assert.IsFalse(Rivals.PressCampaign());
            Assert.IsTrue(Rivals.CampaignAsked);
            Assert.IsTrue(Rivals.PressCampaign());
            Assert.IsFalse(Rivals.CampaignAsked);
            Assert.IsTrue(Rivals.Advertised);
            Assert.AreEqual(cash - Rivals.CampaignCost, g.Cash);
            Assert.AreEqual(heat + RivalNumbers.CampaignHeat, g.Get(Stat.Heat), .001f);

            cash = g.Cash; heat = g.Get(Stat.Heat);
            Assert.IsFalse(Rivals.PressCampaign());
            Assert.IsFalse(Rivals.CampaignAsked);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(heat, g.Get(Stat.Heat), .001f);
        }

        [Test] public void Moving_on_the_same_day_refunds_campaign_cash_and_heat_before_heat_halving()
        {
            OpenVenue(1, tables: 3, cash: 20000, heat: 20);
            int sale = g.Find<OldVenues>().SalePrice(g.Venue);
            Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign());
            Assert.AreEqual(20000 - RivalNumbers.Campaign[0], g.Cash);
            Assert.AreEqual(20 + RivalNumbers.CampaignHeat, g.Get(Stat.Heat), .001f);

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 6000));
            Assert.AreEqual(20000 - 6000 + sale, g.Cash);
            Assert.AreEqual(MoveNumbers.HeatAfter(20), g.Get(Stat.Heat), .001f);
            Assert.IsFalse(Rivals.Advertised);
        }

        [Test] public void Same_day_campaign_refund_survives_save_and_reload_before_moving()
        {
            OpenVenue(1, tables: 3, cash: 20000, heat: 20);
            int sale = g.Find<OldVenues>().SalePrice(g.Venue);
            Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign());

            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(file);

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 6000));
            Assert.AreEqual(20000 - 6000 + sale, g.Cash);
            Assert.AreEqual(MoveNumbers.HeatAfter(20), g.Get(Stat.Heat), .001f);
        }

        [Test] public void Used_campaign_is_not_refunded_when_moving_the_next_day()
        {
            OpenVenue(1, tables: 3, cash: 20000, heat: 20);
            Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign());

            Night();
            g.NextDay();
            AnswerAll();
            int sale = g.Find<OldVenues>().SalePrice(g.Venue);
            int cashBefore = g.Cash; float heatBefore = g.Get(Stat.Heat);

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 6000));
            Assert.AreEqual(cashBefore - 6000 + sale, g.Cash);
            Assert.AreEqual(MoveNumbers.HeatAfter(heatBefore), g.Get(Stat.Heat), .001f);
            Assert.IsFalse(Rivals.Advertised);
        }

        [Test] public void Free_dev_adverts_do_not_create_refund_money_when_moving()
        {
            OpenVenue(1, tables: 3, cash: 20000, heat: 20);
            int sale = g.Find<OldVenues>().SalePrice(g.Venue);
            Rivals.Data.campaignNight = g.Night;

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 6000));
            Assert.AreEqual(20000 - 6000 + sale, g.Cash);
            Assert.AreEqual(MoveNumbers.HeatAfter(20), g.Get(Stat.Heat), .001f);
            Assert.IsFalse(Rivals.Advertised);
        }

        // ---------- reklam sayıları ve 8.1 yazısı ----------
        [Test] public void Campaign_and_price_cut_advert_prices_are_consistent_and_heat_exceeds_calm_night()
        {
            Assert.Greater((float)RivalNumbers.CampaignHeat, PoliceNumbers.CalmNight);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(RivalNumbers.Campaign[i] * 2, RivalNumbers.Advertise[i]);
                Assert.Less(RivalNumbers.Advertise[i], RivalNumbers.Campaign[i] * 3);
            }

            OpenCards(2, 10000, new Events(new PriceCutEvent()), new Rivals(), new Staff());
            Show("8.1");
            string label = Choice("advertise").note;
            StringAssert.Contains("3 nights", label);
            StringAssert.Contains("+15%", label);
            StringAssert.Contains("-2", label);
        }

        // ---------- 8.1 ve 8.3 mahalleye uyar ----------
        [TestCase(2, District.Market, Speaker.VelvetBoss, "Kadife Kulüp")]
        [TestCase(3, District.Coast, Speaker.PalaceBoss, "Altın Saray")]
        public void Price_cut_and_poach_match_local_district_in_market_and_coast(int tier, District expectedDistrict, Speaker expectedSpeaker, string expectedName)
        {
            OpenCards(tier, 20000, new Events(new PriceCutEvent(), new PoachEvent()), new Rivals(), new Staff());
            Dealer(4);
            var other = expectedDistrict == District.Market ? District.Coast : District.Market;

            Show("8.1");
            Assert.AreEqual(EventTexts.Name(expectedSpeaker), Events.Card.what.SpeakerName);
            StringAssert.Contains(expectedName, Events.Card.line);
            float expectedAppeal = Rivals.Of(expectedDistrict).appeal, otherAppeal = Rivals.Of(other).appeal;
            Answer("advertise");
            Assert.AreEqual(expectedAppeal - 2, Rivals.Of(expectedDistrict).appeal, .001f);
            Assert.AreEqual(otherAppeal, Rivals.Of(other).appeal, .001f);

            Show("8.1");
            float expectedRep = Rivals.Of(expectedDistrict).reputation, expectedAppeal2 = Rivals.Of(expectedDistrict).appeal;
            float otherRep = Rivals.Of(other).reputation, otherAppeal2 = Rivals.Of(other).appeal;
            Answer("sabotage");
            Assert.Less(Rivals.Of(expectedDistrict).reputation, expectedRep);
            Assert.Less(Rivals.Of(expectedDistrict).appeal, expectedAppeal2);
            Assert.AreEqual(otherRep, Rivals.Of(other).reputation, .001f);
            Assert.AreEqual(otherAppeal2, Rivals.Of(other).appeal, .001f);

            Show("8.3");
            Assert.AreEqual(EventTexts.Name(expectedSpeaker), Events.Card.what.SpeakerName);
            StringAssert.Contains(expectedName, Events.Card.line);
            expectedAppeal = Rivals.Of(expectedDistrict).appeal; otherAppeal = Rivals.Of(other).appeal;
            Answer("let");
            Assert.Greater(Rivals.Of(expectedDistrict).appeal, expectedAppeal);
            Assert.AreEqual(otherAppeal, Rivals.Of(other).appeal, .001f);

            Rivals.Data.ourDays.Clear();
            Rivals.Data.ourDays.Add(Rivals.Of(expectedDistrict).Week + 1);
            Assert.Greater(Rivals.OurWeek, Rivals.Of(expectedDistrict).Week);
            Assert.AreEqual(RivalNumbers.EnviedWeight, ((CardEvent)Events.Find("8.1")).Weight, .001f);
            Assert.AreEqual(RivalNumbers.EnviedWeight, ((CardEvent)Events.Find("8.3")).Weight, .001f);
        }

        // ---------- 8.2 mahalleye uyar (#643) ----------
        [TestCase(2, District.Market, Speaker.VelvetBoss)]
        [TestCase(3, District.Coast, Speaker.PalaceBoss)]
        public void The_cheat_rumour_comes_from_the_local_rival_and_hits_it_back(int tier, District local, Speaker boss)
        {
            OpenCards(tier, 20000, new Events(new CheatRumourEvent()), new Rivals());
            var all = new[] { District.Harbor, District.Market, District.Coast };
            var before = all.Select(d => Rivals.Of(d).reputation).ToArray();

            Show("8.2");
            Assert.AreEqual(EventTexts.Name(boss), Events.Card.what.SpeakerName);
            Assert.AreEqual(EventFaces.Of(boss).Key, Events.Card.what.MakeFace().Key);
            Answer("rumour");
            for (int i = 0; i < all.Length; i++)
                Assert.AreEqual(before[i] + (all[i] == local ? RivalNumbers.RumourReputation : 0), Rivals.Of(all[i]).reputation, .001f, all[i].ToString());
        }

        // ---------- 8.5 bedava çay yazısı ----------
        [Test] public void Free_tea_in_nightclub_avoids_next_door_wording()
        {
            NoWords(EventTexts.Get("8.5").title, "next door");

            OpenCards(2, 5000, new Events(new FreeTeaEvent()), new Rivals());
            Assert.IsTrue(Events.Find("8.5").CanHappen());
            for (int times = 0; times <= 2; times++)
                NoWords(((CardEvent)Events.Find("8.5")).Intro(times), "next door", "neighbour", "walk over");

            Show("8.5");
            Events.Pick("ignore");
            NoWords(Events.Card.result, "next door", "down the road");
            Events.Continue();
            Assert.AreEqual(RivalNumbers.TeaDemand, g.Explain(Mod.Demand).Single(l => l.why == "Free drinks at Liman").times, .001f);
        }
    }
}
