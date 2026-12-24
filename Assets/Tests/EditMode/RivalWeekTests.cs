using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Haftalık kâr gala ve geç hedef parasını sayar, oyuncu bir gecelik reklam verebilir, 8.6 bu geceden söz eder (#548).
    public class RivalWeekTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g;
        Rivals Rivals => g.Find<Rivals>();
        LateGoals Late => g.Find<LateGoals>();
        Events Events => g.Find<Events>();

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        void Open(int tier = 3, int tables = 6, int seed = 548)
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
            g.Set(Stat.Cash, 300000, "test"); g.Set(Stat.Reputation, 30, "test");
        }
        void Answer() { for (int i = 0; i < 20 && Events.Card != null; i++) { if (Events.Card.result == null && Events.Card.choices.Find(c => c.why == null) is { } c) Events.Pick(c.key); Events.Continue(); } }
        void Night()
        {
            Answer();
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer();
            Assert.AreEqual(Phase.Report, g.Phase);
        }
        float Line(string why) => g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == why).Sum(l => l.amount);

        // ---------- haftalık kâr ----------
        [Test] public void Gala_entry_and_late_rewards_count_in_our_week()
        {
            Open(); g.Core.night = LateGoalNumbers.OpenNight;
            Late.Data.earned = Late.Target - 1; // bu gece ödül de gelsin
            Assert.IsTrue(Late.BookGala(), Late.WhyNotGala());
            Night();
            Assert.Greater(Line(LateGoals.GalaCoverName), 0); Assert.AreEqual(1, Late.Step, "ödül gelmedi");
            Assert.AreEqual(g.Report.Profit, Rivals.Data.ourDays.Last());
            Assert.AreEqual(g.Core.week.Last(), Rivals.Data.ourDays.Last(), "kariyerle aynı kâr");
        }

        [Test] public void The_weekly_bet_counts_the_gala_night()
        {
            Open(); g.Core.night = LateGoalNumbers.OpenNight;
            Assert.IsTrue(Late.BookGala(), Late.WhyNotGala());
            Rivals.TakeBet(District.Coast, 1500); Rivals.Data.bet.last = g.Night;
            Night();
            Assert.IsTrue(Rivals.Data.bet.over);
            float bet = Line(EventTexts.Get("8.4").title);
            Assert.AreEqual(1500, Mathf.Abs(bet));
            Assert.Greater(Line(LateGoals.GalaCoverName), 0);
            Assert.AreEqual(g.Report.Profit - bet, Rivals.Data.bet.ours, "gala girişi iddiada, iddianın kendi parası değil");
        }

        // ---------- reklam ----------
        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void Adverts_bring_the_promised_guests_for_one_night(int tier)
        {
            Open(tier, tier == 1 ? 3 : 6); g.Set(Stat.Cash, 5000, "test");
            float heat = g.Get(Stat.Heat); var shift = g.Find<NightShift>();
            var (now, then) = Rivals.CampaignGuests();
            Assert.Greater(then, now); Assert.AreEqual(now, shift.Plan().guests, "bakmak bir şey değiştirmez"); Assert.IsFalse(Rivals.Advertised);
            Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign());
            Assert.AreEqual(5000 - RivalNumbers.Campaign[tier - 1], g.Cash); Assert.AreEqual(heat + RivalNumbers.CampaignHeat, g.Get(Stat.Heat));
            Assert.AreEqual(then, shift.Plan().guests);
            Assert.IsFalse(Rivals.Campaign(), "gecede bir kez"); Assert.AreEqual(5000 - RivalNumbers.Campaign[tier - 1], g.Cash);
            Night(); g.NextDay();
            Assert.IsFalse(Rivals.Advertised);
        }

        [Test] public void Adverts_are_not_sold_when_they_cannot_help()
        {
            Open(); g.Set(Stat.Cash, RivalNumbers.Campaign[2] - 1, "test");
            Assert.AreEqual("Not enough cash", Rivals.WhyNoCampaign());
            g.Set(Stat.Cash, 5000, "test"); Assert.IsNull(Rivals.WhyNoCampaign());
            Rivals.Data.advertsUntil = g.Night + 1; // 8.1 kartının reklamı sürüyor
            Assert.AreEqual("Your adverts are out tonight", Rivals.WhyNoCampaign());
            Assert.AreEqual(1, g.Explain(Mod.Demand).Count(l => l.why == "Adverts"));
            Rivals.Data.advertsUntil = 0;
            g.Venue.hall.items.RemoveAll(d => d.type == "roulette");
            Assert.AreEqual("No free seats for more guests", Rivals.WhyNoCampaign());
            Assert.IsFalse(Rivals.Campaign()); Assert.AreEqual(5000, g.Cash);
        }

        [Test] public void Tonights_adverts_survive_a_reload()
        {
            Open(2); Assert.IsTrue(Rivals.Campaign(), Rivals.WhyNoCampaign());
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(f);
            Assert.IsTrue(Rivals.Advertised);
        }

        // ---------- 8.6 ----------
        /// Kart gündüz gelir, kalabalık gece: yazı şimdi olmuş gibi konuşmaz.
        [Test] public void The_raid_card_speaks_about_tonight()
        {
            var card = EventTexts.Get("8.6");
            Assert.IsTrue(new RivalRaidEvent().Morning);
            foreach (var line in card.intros) StringAssert.Contains("tonight", line);
            foreach (var option in card.options) StringAssert.Contains("tonight", option.result.ToLowerInvariant());
        }

        [Test, Explicit] public void OLCUM()
        {
            foreach (int tier in new[] { 1, 2, 3 }) foreach (int rep in new[] { 30, 60 })
            {
                double[] gain = new double[2]; int[] guests = new int[2]; const int n = 12;
                for (int seed = 0; seed < n; seed++) for (int ad = 0; ad < 2; ad++)
                {
                    Open(tier, tier == 1 ? 3 : tier == 2 ? 7 : 14, 900 + seed); g.Set(Stat.Reputation, rep, "test");
                    if (ad == 1) Rivals.Data.campaignNight = g.Night;
                    guests[ad] += g.Find<NightShift>().Plan().guests; Night(); gain[ad] += g.Report.Profit; Game.Close(); Sim.Hold = false;
                }
                Debug.Log($"OLCUM m{tier} itibar {rep}: müşteri {guests[0] / (float)n:0.0} -> {guests[1] / (float)n:0.0}, kâr {gain[0] / n:0} -> {gain[1] / n:0}, fark {(gain[1] - gain[0]) / n:0}, bedel {RivalNumbers.Campaign[tier - 1]}");
            }
        }
    }
}
