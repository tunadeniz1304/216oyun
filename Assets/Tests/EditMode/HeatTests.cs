using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gece sonunda ısı: mekân, mahalle, kâr, sakin gece, gizlilik.
    public class HeatTests
    {
        World oldWorld; Crowd oldCrowd;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        /// Bir gece geçirir, gecenin ısı satırlarını döndürür. night: gece sürerken olanlar.
        static float Rise(out Game g, int tier = 1, float heat = 50, System.Action<Game> night = null, System.Action<ModSheet> mods = null)
        {
            g = Make.Map(new Heat(), new Probe { mods = mods });
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Heat, heat, "test");
            g.OpenNight();
            g.Tick(1);
            night?.Invoke(g);
            g.SkipNight();
            return g.Get(Stat.Heat) - heat;
        }
        static float Line(Game g, string why) => g.Report.lines.Where(l => l.stat == Stat.Heat && l.why == why).Sum(l => l.amount);

        // mekân tabanı × mahalle (2 × 1,5, 4 × 1, 6 × 0,8), sakin gece −3
        [TestCase(1, 0f)] [TestCase(2, 1f)] [TestCase(3, 1.8f)]
        public void A_calm_night_adds_the_venue_and_takes_three_away(int tier, float expected) =>
            Assert.AreEqual(expected, Rise(out _, tier), .01f);

        /// Düğmede yazan kadar ısıtır (#696): sakin gecenin −3'ünü de götürseydi gerçek bedeli yazanın dört katı olurdu.
        [Test] public void Raising_the_limit_keeps_the_night_calm()
        {
            float rise = Rise(out var g, 2, night: x => x.Add(Stat.Heat, NightMoveNumbers.RaiseHeatOf(1), NightMoves.Raised));
            Assert.AreEqual(1 + NightMoveNumbers.RaiseHeatOf(1), rise, .01f);
            Assert.AreEqual(-PoliceNumbers.CalmNight, Line(g, "Calm night"), .01f);
        }

        [Test] public void A_fight_night_is_not_calm()
        {
            float rise = Rise(out var g, night: x => { x.Count("fights"); x.Add(Stat.Heat, 5, "Fight"); });
            Assert.AreEqual(5 + 3, rise, .01f);
            Assert.AreEqual(0, Line(g, "Calm night"));
        }
        [Test] public void Any_police_trouble_spoils_the_calm() => Assert.AreEqual(10 + 3, Rise(out _, night: x => x.Add(Stat.Heat, 10, "Police visit")), .01f);
        [Test] public void Trouble_by_day_does_not_spoil_the_night()
        {
            var g = Make.Day(new Heat());
            g.Add(Stat.Heat, 40, "Noise complaint");
            g.SkipNight();
            Assert.AreEqual(40, g.Get(Stat.Heat), .01f);
        }
        [Test] public void At_full_heat_a_fight_still_spoils_the_calm() => Assert.AreEqual(0, Rise(out _, heat: 100, night: x => { x.Count("fights"); x.Add(Stat.Heat, 5, "Fight"); }), .01f);
        [Test] public void A_fight_last_night_does_not_spoil_tonight()
        {
            Rise(out var g, night: x => { x.Count("fights"); x.Add(Stat.Heat, 5, "Fight"); });
            g.NextDay();
            float before = g.Get(Stat.Heat);
            g.SkipNight();
            Assert.AreEqual(before, g.Get(Stat.Heat), .01f);
        }

        [Test] public void Every_thousand_dollars_of_profit_is_one_more()
        {
            float rise = Rise(out var g, night: x => { x.Add(Stat.Cash, 3000, "Hi-Lo"); x.Add(Stat.Cash, -500, "Rent"); });
            Assert.AreEqual(2.5f, rise, .01f);
            Assert.AreEqual(2.5f, Line(g, "Big profit"), .01f);
        }
        [Test] public void A_loss_does_not_cool_things_down() => Assert.AreEqual(0, Rise(out _, night: x => x.Add(Stat.Cash, -3000, "Hi-Lo")), .01f);
        [Test] public void Costs_written_at_the_end_of_the_night_lower_the_profit()
        {
            var late = new LateProbe { onEnd = _ => Game.I.Add(Stat.Cash, -1000, "Rent") };
            var g = Make.Day(new Heat(), late);
            g.Set(Stat.Heat, 50, "test");
            g.OpenNight(); g.Add(Stat.Cash, 3000, "Hi-Lo"); g.SkipNight();
            Assert.AreEqual(52, g.Get(Stat.Heat), .01f);
        }

        // 10 puan: artış %20 azalır; en çok %50. Sakin gecenin −3'ü azalmaz.
        [TestCase(10, 3 * .8f - 3)] [TestCase(25, 1.5f - 3)] [TestCase(90, 1.5f - 3)]
        public void Privacy_slows_the_rise_by_half_at_most(int privacy, float expected) =>
            Assert.AreEqual(expected, Rise(out _, mods: m => m.Add(Mod.Privacy, privacy, "test")), .01f);
        [TestCase(1, .5f)] [TestCase(2, .4f)] [TestCase(3, .3f)]
        public void Bigger_venues_can_hide_more(int tier, float left) => Assert.AreEqual(left, PoliceNumbers.Unseen(tier, 90), .001f);
        [Test] public void The_secret_entrance_still_helps_a_casino_with_a_front()
        {
            float front = VenueNumbers.BuildingPrivacy[2] + VenueNumbers.FrontPrivacy[2], door = VenueNumbers.Rooms(3).First(r => r.room == RoomKind.SecretEntrance).amount;
            Assert.Less(PoliceNumbers.Unseen(3, front + door), PoliceNumbers.Unseen(3, front) - .1f);
            Assert.Less(PoliceNumbers.Unseen(3, front), .5f, "eski tavandan kötü olmasın");
        }

        // ---------- erken kapatma (#432) ----------
        [TestCase(1)] [TestCase(3)]
        public void Closing_early_adds_no_venue_heat_and_cools_down(int tier)
        {
            float rise = Rise(out var g, tier, night: x => x.CloseEarly());
            Assert.AreEqual(-PoliceNumbers.CalmNight, rise, .01f);
            Assert.AreEqual(0, Line(g, "Police interest"));
            Assert.AreEqual(-PoliceNumbers.CalmNight, Line(g, "Closed early"), .01f);
        }
        [Test] public void The_profit_of_a_short_night_still_counts() => Assert.AreEqual(2 - 3, Rise(out _, night: x => { x.Add(Stat.Cash, 2000, "Hi-Lo"); x.CloseEarly(); }), .01f);
        [Test] public void Closing_after_a_fight_still_cools_down() => Assert.AreEqual(5 - 3, Rise(out _, night: x => { x.Count("fights"); x.Add(Stat.Heat, 5, "Fight"); x.CloseEarly(); }), .01f);
        [Test] public void The_last_hour_is_not_early()
        {
            float rise = Rise(out var g, 3, night: x => { x.Tick(Tuning.EarlyUntil); x.CloseEarly(); });
            Assert.IsFalse(g.ClosedEarly); Assert.AreEqual(1.8f, rise, .01f);
        }
        [Test] public void The_next_night_is_normal_again()
        {
            Rise(out var g, 3, night: x => x.CloseEarly()); g.NextDay(); float before = g.Get(Stat.Heat); g.SkipNight();
            Assert.AreEqual(before + 1.8f, g.Get(Stat.Heat), .01f);
        }
        [Test] public void The_button_waits_for_the_second_night()
        {
            var early = new EarlyClose(); var g = Make.Day(new Heat(), early);
            Assert.IsFalse(early.Offered); g.OpenNight(); g.Tick(1); Assert.IsFalse(early.Offered); Assert.IsFalse(early.Close()); g.SkipNight(); g.NextDay();
            Assert.IsFalse(early.Offered, "gündüz yok"); g.OpenNight(); g.Tick(1); Assert.IsTrue(early.Offered); Assert.AreEqual("Too early to close", early.WhyNot()); Assert.IsFalse(early.Close());
            g.Tick(Tuning.EarlyFrom); Assert.IsNull(early.WhyNot()); Assert.IsTrue(early.Close()); Assert.AreEqual(Phase.Report, g.Phase);
        }
        [Test] public void It_is_shut_in_the_last_hour()
        {
            var early = new EarlyClose(); var g = Make.Day(early); g.SkipNight(); g.NextDay(); g.OpenNight(); g.Tick(Tuning.EarlyUntil); Assert.IsNotNull(early.WhyNot()); Assert.IsFalse(early.Close()); Assert.AreEqual(Phase.Night, g.Phase);
        }
        [Test] public void It_does_not_save_you_from_a_raid()
        {
            var early = new EarlyClose(); var police = new Police(); var events = new Events(); var g = Make.Day(early, police, events); g.SkipNight(); g.NextDay(); g.OpenNight(); g.Tick(1); events.Open("5.4"); Assert.IsTrue(police.Raiding);
            Assert.AreEqual("The police are here", early.WhyNot()); Assert.IsFalse(early.Close());
        }

        [Test] public void Other_systems_can_slow_the_rise() => Assert.AreEqual(1.5f - 3, Rise(out _, mods: m => m.Times(Mod.HeatGain, .5f, "test")), .01f);

        // ---------- şans tablosu ----------
        [TestCase(0, 0f)] [TestCase(29.9f, 0f)] [TestCase(30, .03f)] [TestCase(59, .03f)] [TestCase(60, .08f)] [TestCase(79, .08f)] [TestCase(80, .18f)] [TestCase(99.9f, .18f)] [TestCase(100, .35f)]
        public void Raid_chances_are_the_ones_the_team_chose(float heat, float chance) => Assert.AreEqual(chance, PoliceNumbers.RaidChance(heat));
        [TestCase(30, .9f)] [TestCase(60, .7f)] [TestCase(80, .5f)] [TestCase(100, .5f)] [TestCase(0, .9f)]
        public void Bribe_chances_are_the_ones_the_team_chose(float heat, float chance) => Assert.AreEqual(chance, PoliceNumbers.BribeChance(heat));
        [TestCase(0, false, false, .1f)] [TestCase(1, false, false, .35f)] [TestCase(1, true, false, .45f)] [TestCase(2, true, true, .8f)] [TestCase(3, false, false, .85f)] [TestCase(9, true, true, .85f)]
        public void Block_chances_are_the_ones_the_team_chose(int guards, bool camera, bool vault, float chance) =>
            Assert.AreEqual(chance, PoliceNumbers.BlockChance(guards, camera, vault), .001f);
    }
}
