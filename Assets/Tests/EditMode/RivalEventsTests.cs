using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rakip kartları (OLAYLAR.md 8. grup) ve haftanın iddiası.
    public class RivalEventsTests
    {
        Game g; Events events; Staff staff; Rivals rivals; int earn;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static Events Cards() => new(new PriceCutEvent(), new CheatRumourEvent(), new PoachEvent(), new WeekBetEvent(), new FreeTeaEvent(), new RivalRaidEvent(), new RivalShowEvent());

        void Open(int tier = 2, int cash = 5000)
        {
            earn = 0;
            events = Cards();
            staff = new Staff();
            rivals = new Rivals();
            g = Make.Map(new Probe { onEnd = _ => g.Add(Stat.Cash, earn, "Drinks") }, staff, events, rivals);
            g.Core.seed = 1234;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Reputation, 40, "test");
        }

        void Show(string id) => Assert.IsNull(events.Try(id), id);
        void Answer(string key) { events.Pick(key); events.Continue(); }
        Choice Choice(string key) => events.Card.choices.Find(c => c.key == key);
        void Night() { g.SkipNight(); g.NextDay(); }
        RivalState Of(District d) => rivals.Of(d);
        ModLine Line(string why) => g.Explain(Mod.Demand).SingleOrDefault(l => l.why == why);

        // ---------- 8.1 fiyat kırma ----------
        [Test] public void Cutting_prices_brings_guests_for_one_night_and_keeps_less_of_each_bet()
        {
            Open();
            float demand = g.Value(Mod.Demand), appeal = Of(District.Market).appeal;
            Show("8.1");
            Answer("cut");
            Assert.AreEqual(5000 - RivalNumbers.Cut[1], g.Cash);
            Assert.AreEqual(demand * 1.1f, g.Value(Mod.Demand), .001f);
            Assert.AreEqual(.95f, g.Value(Rivals.EdgeTimes), .001f);
            Assert.AreEqual(appeal, Of(District.Market).appeal);
            Night();
            Assert.IsNull(Line("Lower prices"));
            Assert.AreEqual(1, g.Value(Rivals.EdgeTimes));
        }

        /// Gecenin gerçek planı: daha çok müşteri, daha düşük kasa payı.
        [Test] public void The_night_after_a_price_cut_has_more_guests()
        {
            events = Cards();
            rivals = new Rivals();
            var shift = new NightShift();
            g = Make.Map(events, rivals, shift);
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 5000, "test");
            g.Set(Stat.Reputation, 60, "test");
            for (int i = 0; i < 12; i++) { var d = Catalog.Get("roulette").NewData(); d.id = 100 + i; g.Venue.hall.items.Add(d); }
            var before = shift.Plan();
            Show("8.1");
            Answer("cut");
            var after = shift.Plan();
            Assert.AreEqual(before.guests * 1.1f, after.guests, 1.01f);
            Assert.Greater(after.guests, before.guests);
            for (int i = 0; i < 12; i++) Assert.AreEqual(before.tables[i].edge * .95f, after.tables[i].edge, .0001f);
        }

        [Test] public void Adverts_last_three_nights()
        {
            Open();
            float appeal = Of(District.Market).appeal;
            Show("8.1");
            Answer("advertise");
            Assert.AreEqual(5000 - RivalNumbers.Advertise[1], g.Cash);
            Assert.AreEqual(appeal - 2, Of(District.Market).appeal, .001f);
            for (int night = 0; night < 3; night++)
            {
                Assert.AreEqual(1.15f, Line("Adverts")?.times ?? 1, .001f, $"gece {night + 1}");
                Night();
            }
            Assert.IsNull(Line("Adverts"));
        }

        [Test] public void Sabotage_is_free_and_hot()
        {
            Open();
            float heat = g.Get(Stat.Heat), reputation = Of(District.Market).reputation, appeal = Of(District.Market).appeal;
            Show("8.1");
            Answer("sabotage");
            Assert.AreEqual(5000, g.Cash);
            Assert.AreEqual(heat + 10, g.Get(Stat.Heat));
            Assert.Less(Of(District.Market).reputation, reputation);
            Assert.Less(Of(District.Market).appeal, appeal);
        }

        // ---------- 8.2 "orası hileli" ----------
        [Test] public void A_notice_in_the_paper_wins_trust_back()
        {
            Open();
            float trust = g.Get(Stat.Trust);
            Show("8.2");
            Answer("notice");
            Assert.AreEqual(5000 - RivalNumbers.Notice[1], g.Cash);
            Assert.AreEqual(trust + 2, g.Get(Stat.Trust));
        }

        [Test] public void A_rumour_back_hurts_both()
        {
            Open();
            float trust = g.Get(Stat.Trust), reputation = Of(District.Market).reputation, ours = g.Get(Stat.Reputation);
            Show("8.2");
            Answer("rumour");
            Assert.AreEqual(trust - 2, g.Get(Stat.Trust));
            Assert.AreEqual(ours - 4, g.Get(Stat.Reputation));
            Assert.AreEqual(reputation - 6, Of(District.Market).reputation, .001f);
        }

        [Test] public void Ignoring_the_story_costs_only_trust()
        {
            Open();
            float trust = g.Get(Stat.Trust), reputation = g.Get(Stat.Reputation);
            Show("8.2");
            Answer("ignore");
            Assert.AreEqual(trust - 5, g.Get(Stat.Trust));
            Assert.AreEqual(reputation, g.Get(Stat.Reputation));
        }

        // ---------- 8.3 krupiye ayartma ----------
        Worker Dealer(int skill)
        {
            var w = staff.ForceHire(Role.Dealer);
            staff.AddSkill(w, skill - w.skill);
            return w;
        }

        [Test] public void No_dealer_worth_stealing_no_offer()
        {
            Open();
            var apprentice = staff.All.Single(w => w.apprentice);
            staff.AddSkill(apprentice, 4);
            Dealer(1);
            Assert.IsFalse(events.Find("8.3").CanHappen());
            Assert.AreEqual("This cannot happen now", events.Try("8.3"));
        }

        [Test] public void The_best_dealer_stays_for_a_raise()
        {
            Open();
            Dealer(2);
            var best = Dealer(4);
            int wage = best.wage, loyalty = best.loyalty, raise = Mathf.RoundToInt(wage * .2f);
            Show("8.3");
            StringAssert.Contains(best.name, events.Card.line);
            Assert.AreEqual($"+{Lang.Money(raise)} a night", Choice("counter").note);
            events.Pick("counter");
            StringAssert.Contains(best.name, events.Card.result);
            Assert.AreEqual(wage + raise, best.wage);
            Assert.AreEqual(Mathf.Min(5, loyalty + 1), best.loyalty);
            Assert.AreEqual(5000, g.Cash);
        }

        [Test] public void The_dealer_can_leave_for_the_rival()
        {
            Open();
            var best = Dealer(4);
            float appeal = Of(District.Market).appeal;
            Show("8.3");
            Answer("let");
            Assert.IsFalse(staff.Holds(best));
            Assert.Greater(Of(District.Market).appeal, appeal);
        }

        [Test] public void Threats_keep_the_dealer_and_raise_heat()
        {
            Open();
            var best = Dealer(3);
            float heat = g.Get(Stat.Heat);
            Show("8.3");
            Answer("threaten");
            Assert.IsTrue(staff.Holds(best));
            Assert.AreEqual(heat + 8, g.Get(Stat.Heat));
        }

        [Test] public void Rival_events_wait_for_the_second_venue()
        {
            var all = Cards();
            foreach (var id in new[] { "8.1", "8.2", "8.3", "8.6" }) Assert.AreEqual(2, all.Find(id).MinTier, id);
            foreach (var id in new[] { "8.4", "8.5" }) Assert.AreEqual(1, all.Find(id).MinTier, id);
            foreach (var id in new[] { "8.1", "8.2", "8.3", "8.5", "8.6" }) Assert.IsTrue(((CardEvent)all.Find(id)).Morning, id);
        }

        [Test] public void A_bigger_week_than_the_neighbour_draws_envy()
        {
            Open();
            var cut = (CardEvent)events.Find("8.1");
            var poach = (CardEvent)events.Find("8.3");
            Assert.AreEqual(1, cut.Weight);
            earn = 100000;
            Night();
            Assert.AreEqual(1.5f, cut.Weight);
            Assert.AreEqual(1.5f, poach.Weight);
        }

        // ---------- 8.4 haftanın iddiası ----------
        /// İddia 7. gecede takvimden gelir ve kabul edilir; o gece sonuna kadar oynanır.
        void BetOnNightSeven(int tier = 1)
        {
            Open(tier);
            for (int i = 0; i < 6; i++) Night();
            events.Data.waiting.Clear(); // o sabahın rastgele kartı kapıyı tutmasın
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 400 && events.Card == null; i++) g.Tick(.05f);
            Assert.AreEqual("8.4", events.Card?.what.Id);
            StringAssert.Contains(Lang.Money(RivalNumbers.Stake[tier - 1]), Choice("accept").note);
            int cash = g.Cash;
            events.Pick("accept");
            Assert.IsNull(events.Card);
            Assert.AreEqual(cash, g.Cash, "kabulde para düşmez");
            g.SkipNight();
            g.NextDay();
        }

        void Settle(int perNight, bool won)
        {
            BetOnNightSeven();
            earn = perNight;
            for (int night = 8; night < 13; night++) Night();
            Assert.IsTrue(rivals.Betting);
            Assert.AreEqual(1, rivals.BetNightsLeft);
            int cash = g.Cash;
            float reputation = g.Get(Stat.Reputation);
            g.SkipNight(); // 13. gece
            Assert.IsFalse(rivals.Betting);
            var bet = rivals.Data.bet;
            Assert.AreEqual(won, bet.won);
            Assert.IsTrue(bet.news);
            Assert.AreEqual(rivals.OurWeek, bet.ours, "bahis parası yarışan kâra sayılmaz");
            int stake = RivalNumbers.Stake[0];
            Assert.AreEqual(won ? stake : -stake, g.Cash - cash - perNight);
            Assert.AreEqual(won ? reputation + 4 : reputation - 3, g.Get(Stat.Reputation));
            var rows = new ReportSheet(g.Report).events;
            Assert.AreEqual(won ? stake : -stake, rows.Single(r => r.name == "Bet of the week").amount);
            var option = EventTexts.Get("8.4").Option("accept");
            StringAssert.Contains("{rival}", won ? option.result : option.fail);
        }

        [Test] public void A_bet_can_be_won() => Settle(5000, true);
        [Test] public void A_bet_can_be_lost() => Settle(0, false);

        [Test] public void The_bet_survives_saving_and_ends_once()
        {
            BetOnNightSeven();
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var again = new Rivals();
            var loaded = Game.Open(Cards(), again);
            loaded.Load(file);
            Assert.IsTrue(again.Betting);
            Assert.AreEqual(13, again.Data.bet.last);
            for (int night = 8; night <= 13; night++) { loaded.SkipNight(); loaded.NextDay(); }
            Assert.IsTrue(again.Data.bet.over);
            again.Data.bet.news = false;
            int cash = loaded.Cash;
            loaded.SkipNight();
            Assert.AreEqual(cash, loaded.Cash);
            Assert.IsFalse(again.Data.bet.news);
        }

        [Test] public void The_bet_is_against_the_closest_rival()
        {
            Open(1);
            Show("8.4");
            Assert.AreEqual(EventTexts.Name(Speaker.HarbourBoss), events.Card.what.SpeakerName, "başta en küçüğüyle");
            Answer("pass");
            Assert.IsFalse(rivals.Betting);
            rivals.Data.ourDays.Clear();
            rivals.Data.ourDays.Add(Of(District.Market).Week + 100);
            Show("8.4");
            Assert.AreEqual(EventTexts.Name(Speaker.VelvetBoss), events.Card.what.SpeakerName);
            Answer("accept");
            Assert.AreEqual("market", rivals.Data.bet.rival);
        }

        [Test] public void No_cash_no_bet()
        {
            Open(1, RivalNumbers.Stake[0] - 1);
            Show("8.4");
            Assert.AreEqual("Not enough cash", Choice("accept").why);
            Assert.IsNull(Choice("pass").why);
        }

        // ---------- 8.5 bedava çay ----------
        [Test] public void Offering_treats_keeps_the_guests()
        {
            Open(1);
            Show("8.5");
            Answer("treat");
            Assert.AreEqual(5000 - RivalNumbers.Treat[0], g.Cash);
            Assert.IsNull(Line("Free tea next door"));
        }

        [Test] public void Free_tea_lasts_one_night()
        {
            Open(1);
            Show("8.5");
            Answer("ignore");
            Assert.AreEqual(.75f, Line("Free tea next door").times, .001f);
            Night();
            Assert.IsNull(Line("Free tea next door"));
        }

        // ---------- 8.7 gösteri gecesi ----------
        [Test] public void The_casino_gets_a_show_night_instead_of_tea()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                Open(tier);
                Assert.AreEqual(tier <= 2, events.Find("8.5").CanHappen(), $"çay, {tier}. mekân");
                Assert.AreEqual(tier == 3, events.Find("8.7").CanHappen(), $"gösteri, {tier}. mekân");
                Assert.AreEqual(tier <= 2 ? "This cannot happen now" : null, events.Try("8.7"));
                Game.Close();
            }
        }

        [Test] public void A_show_night_takes_guests_once_unless_you_answer_it()
        {
            Open(3);
            Show("8.7");
            Assert.AreEqual(EventTexts.Name(Speaker.PalaceBoss), events.Card.what.SpeakerName);
            Answer("show");
            Assert.AreEqual(5000 - RivalNumbers.ShowCost, g.Cash);
            Assert.IsNull(Line("Show at the rival"));
            Show("8.7");
            Answer("ignore");
            Assert.AreEqual(.8f, Line("Show at the rival").times, .001f);
            Night();
            Assert.IsNull(Line("Show at the rival"));
        }

        /// Gecenin gerçek planı: karşılık veren müşterisini korur, görmezden gelen kaybeder. Kayıp düğmede yazar.
        [TestCase(1, "8.5", "treat", RivalNumbers.TeaDemand, "25%")]
        [TestCase(2, "8.5", "treat", RivalNumbers.TeaDemand, "25%")]
        [TestCase(3, "8.7", "show", RivalNumbers.ShowDemand, "20%")]
        public void Paying_to_answer_the_rival_keeps_our_guests(int tier, string id, string answer, float left, string loss)
        {
            int Guests(string key)
            {
                events = Cards();
                var shift = new NightShift();
                g = Make.Map(events, new Rivals(), shift);
                g.MoveIn(Make.Room(tier), 0);
                g.Set(Stat.Cash, 5000, "test");
                g.Set(Stat.Reputation, 60, "test");
                for (int i = 0; i < 12; i++) { var d = Catalog.Get("roulette").NewData(); d.id = 100 + i; g.Venue.hall.items.Add(d); }
                if (key != null)
                {
                    Show(id);
                    int before = shift.Plan().guests;
                    string forecast = Choice("ignore").note;
                    Answer(key);
                    if (key == "ignore")
                    {
                        Assert.AreEqual($"About {shift.Plan().guests} guests tonight instead of {before}", forecast);
                        Assert.AreEqual(loss, $"{(1 - left) * 100:0}%");
                    }
                }
                int guests = shift.Plan().guests;
                Game.Close();
                return guests;
            }
            int usual = Guests(null);
            Assert.AreEqual(usual, Guests(answer));
            Assert.AreEqual(usual * left, Guests("ignore"), 1.01f);
            Assert.Less(Guests("ignore"), usual);
        }

        // ---------- 8.6 rakibe baskın ----------
        /// Tek kart budur: 40 gecede 1. mekânda hiç gelmez, 2. mekânda gelir.
        [TestCase(1, false)] [TestCase(2, true)]
        public void The_police_never_raid_a_rival_while_we_are_in_the_back_room(int tier, bool comes)
        {
            events = new Events(new RivalRaidEvent());
            rivals = new Rivals();
            g = Make.Map(events, rivals);
            g.MoveIn(Make.Room(tier), 0);
            bool came = false;
            for (int i = 0; i < 40; i++)
            {
                came |= events.Data.waiting.Contains("8.6") || events.Card != null;
                while (events.Card != null) { if (events.Card.result == null) events.Pick("quiet"); events.Continue(); }
                g.SkipNight(); g.NextDay();
                came |= events.Data.waiting.Contains("8.6") || events.Card != null;
            }
            Assert.AreEqual(comes, came);
        }

        [Test] public void The_raided_rival_is_the_one_closest_to_us()
        {
            foreach (var d in new[] { District.Harbor, District.Market, District.Coast })
            {
                Open(2);
                rivals.Data.ourDays.Clear();
                rivals.Data.ourDays.Add(Of(d).Week);
                Show("8.6");
                Assert.AreEqual(d, Rivals.DistrictOf(rivals.Data.raided));
                Game.Close();
            }
        }

        RivalState Raid(string answer)
        {
            Open(2);
            var before = new[] { Of(District.Harbor), Of(District.Market), Of(District.Coast) }.ToDictionary(r => r.key, r => r.reputation);
            Show("8.6");
            var raided = Of(Rivals.DistrictOf(rivals.Data.raided));
            Assert.AreEqual(before[raided.key] - 8, raided.reputation, .001f);
            StringAssert.Contains(rivals.NameOf(raided.key), events.Card.line);
            Answer(answer);
            return raided;
        }

        [Test] public void Opening_the_doors_brings_the_crowd_and_the_police()
        {
            var raided = Raid("open");
            Assert.AreEqual(1.4f, Line("Police at the rival").times, .001f);
            Assert.AreEqual(Tuning.StartHeat + 10, g.Get(Stat.Heat), .001f);
            int usual = raided.guests;
            g.SkipNight();
            Assert.LessOrEqual(raided.guests, usual * .6f, "o gece müşterisi yarıya iner");
            g.NextDay();
            Assert.IsNull(Line("Police at the rival"));
        }

        [Test] public void Keeping_quiet_changes_nothing_for_us()
        {
            Raid("quiet");
            Assert.IsNull(Line("Police at the rival"));
            Assert.AreEqual(Tuning.StartHeat, g.Get(Stat.Heat), .001f);
        }

        [Test] public void Moving_ends_the_card_effects()
        {
            Open(2);
            Show("8.1");
            Answer("advertise");
            Show("8.5");
            Answer("ignore");
            Show("8.6");
            Answer("open");
            Show("8.4");
            Answer("accept");
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            Assert.IsEmpty(g.Explain(Mod.Demand).Where(l => l.why != "Rivals"));
            Assert.IsTrue(rivals.Betting, "iddia sürer");
        }

        [Test] public void Card_money_shows_under_its_own_name()
        {
            Open();
            Show("8.1");
            Answer("cut");
            g.SkipNight();
            var sheet = new ReportSheet(g.Report);
            Assert.AreEqual(-RivalNumbers.Cut[1], sheet.events.Single(r => r.name == "Rival price cut").amount);
        }
    }
}
