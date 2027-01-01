using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Hileci müşteri ve sivil polis (#334).
    public class HiddenGuestsTests
    {
        class Brawl : BrawlEvent { public override float Chance => 0; }
        class Drunk : DrunkEvent { public override float Chance => 0; }
        /// 4.1 yalnız onu deneyen testlerde dinler.
        bool catching;

        Game g; HiddenGuests hidden; Staff staff; NightShift shift; Events events;
        /// Sistemler eklenmeden önce ayarlanır: karışımı bozmak için.
        float cheats = 1, cops = 1;

        [SetUp] public void Up() { cheats = cops = 1; catching = false; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        NightSim Night => shift.Sim;
        static string Theft => EventTexts.Get("4.1").title;

        /// Slotlu bir salon, kapılar henüz kapalı. 2. mekân.
        void Hall(int tier = 2, int seed = 1, bool camera = false, bool bar = false, int slots = 12, bool withHidden = true)
        {
            hidden = new HiddenGuests();
            staff = new Staff();
            shift = new NightShift();
            events = catching ? new Events(new CheatEvent(), new Drunk(), new Brawl(), new BrawlCard()) : new Events(new Drunk(), new Brawl(), new BrawlCard());
            var mix = new Probe { mods = m => { m.Times(Guests.PullOf(GuestType.Cheat), cheats, "test"); m.Times(Guests.PullOf(GuestType.Undercover), cops, "test"); } };
            g = withHidden ? Make.Map(staff, new Wear(), shift, hidden, events, mix) : Make.Map(staff, new Wear(), shift, events, mix);
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            for (int i = 0; i < slots; i++) Add("slot");
            if (bar) { Add("bar"); staff.ForceHire(Role.Bartender); }
            if (camera) Add("camera").host = -1; // arka duvarın ortası, slotları görür
            g.Set(Stat.Cash, 50000, "test");
        }

        ItemData Add(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }

        void Doorman(int skill) => staff.ForceHire(Role.Doorman).skill = skill;
        void Open() => Assert.IsTrue(g.OpenNight(), g.WhyClosed());

        void Run(float seconds, System.Action each = null)
        {
            for (float t = 0; t < seconds && g.Phase == Phase.Night; t += .05f)
            {
                g.Tick(.05f);
                each?.Invoke();
            }
        }

        /// Masalarda birkaç kişi otursun, hiçbirinin parası ve keyfi bitmesin.
        void Fill(float seconds = 30)
        {
            Run(seconds);
            foreach (var x in Night.Inside) Keep(x);
        }
        static void Keep(Guest x) { x.wallet = 100000; x.mood = 100; }

        /// İçeride en az bir el oynamış müşteri.
        Guest[] Players() => Night.Inside.Where(x => x.table != null && x.hands > 0).ToArray();
        int Count(GuestType kind) => Night.Guests.Count(x => x.kind == kind);
        float Line(Stat stat, string why) => g.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);

        /// Hilecisi bol bir gecede ilk çalınan para.
        Guest Thief()
        {
            Guest thief = null;
            for (float t = 0; t < 40 && thief == null; t += .05f)
            {
                g.Tick(.05f);
                thief = Night.Inside.FirstOrDefault(x => hidden.StolenBy(x) > 0);
            }
            Assert.IsNotNull(thief, "kimse çalmadı");
            return thief;
        }

        // ---------- karışım ----------
        [Test] public void The_first_venue_has_none()
        {
            cheats = cops = 1000;
            for (int seed = 0; seed < 10; seed++)
            {
                Hall(tier: 1, seed: seed);
                Open();
                Run(60);
                Assert.Greater(Night.Guests.Count, 0);
                Assert.AreEqual(0, Count(GuestType.Cheat) + Count(GuestType.Undercover));
            }
        }

        [Test] public void The_first_venue_night_is_unchanged()
        {
            string Diary(bool withHidden)
            {
                Hall(tier: 1, seed: 7, withHidden: withHidden);
                Open();
                var diary = new StringBuilder();
                Night.Played += (x, _, gain) => diary.Append($"{x.no}:{x.kind}:{x.budget}:{gain} ");
                Run(80);
                diary.Append(g.Cash);
                return diary.ToString();
            }
            Assert.AreEqual(Diary(false), Diary(true));
        }

        [Test] public void Low_trust_brings_more_cheats()
        {
            int With(float trust)
            {
                int n = 0;
                for (int seed = 0; seed < 40; seed++)
                {
                    Hall(seed: seed);
                    g.Set(Stat.Trust, trust, "test");
                    var sim = new NightSim(shift.Plan());
                    for (int t = 0; t < 320; t++) sim.Run(.25f);
                    n += sim.Guests.Count(x => x.kind == GuestType.Cheat);
                }
                return n;
            }
            Assert.Greater(With(10), With(90) * 2);
        }

        // ---------- çalma ----------
        [Test] public void A_cheat_takes_money_from_the_till()
        {
            cheats = 20;
            Hall();
            Open();
            var thief = Thief();
            Assert.AreEqual(GuestType.Cheat, thief.kind);
            Run(30);
            Assert.AreEqual(-Night.Guests.Sum(x => hidden.StolenBy(x)), Line(Stat.Cash, Theft));
        }

        [Test] public void The_till_never_goes_below_zero_by_theft()
        {
            cheats = 1000;
            Hall();
            g.Set(Stat.Cash, 0, "test");
            Open();
            Run(70, () => Assert.GreaterOrEqual(g.Cash, 0));
            Assert.Less(Line(Stat.Cash, Theft), 0);
        }

        // ---------- işaret ----------
        /// Gece boyunca işaretlenen farklı kişi sayısı.
        int Flags()
        {
            var seen = new System.Collections.Generic.HashSet<Guest>();
            Run(70, () => seen.UnionWith(hidden.Flagged));
            Assert.IsTrue(seen.All(x => x.kind == GuestType.Cheat));
            return seen.Count;
        }

        [Test] public void Without_a_camera_nobody_is_flagged()
        {
            cheats = 20;
            Hall();
            Open();
            Assert.AreEqual(0, Flags());
            Assert.Less(Line(Stat.Cash, Theft), 0);
        }

        [Test] public void A_camera_flags_the_cheat()
        {
            cheats = 20;
            Hall(camera: true);
            Open();
            var thief = Thief();
            Keep(thief);
            Run(HiddenNumbers.CameraSeconds - .5f);
            CollectionAssert.DoesNotContain(hidden.Flagged.ToList(), thief);
            Run(1);
            CollectionAssert.Contains(hidden.Flagged.ToList(), thief);
        }

        /// Kamera yalnız gördüğü masayı korur (#447).
        [Test] public void A_camera_that_does_not_see_the_table_does_not()
        {
            cheats = 20;
            Hall(camera: true);
            foreach (var d in g.Venue.hall.items) if (d.type == "slot") (d.x, d.z) = (0, -5.5f); // arka duvardaki kameraya 7 metreden uzak
            Open();
            var thief = Thief();
            Keep(thief);
            Run(HiddenNumbers.CameraSeconds + 5);
            Assert.Greater(hidden.StolenBy(thief), 0);
            CollectionAssert.DoesNotContain(hidden.Flagged.ToList(), thief);
        }

        [Test] public void A_broken_camera_does_not()
        {
            cheats = 20;
            Hall();
            var dead = Add("camera"); dead.host = -1; dead.broken = true;
            Open();
            Assert.AreEqual(0, Flags());
        }

        [Test] public void A_doorman_can_flag_without_a_camera()
        {
            cheats = 20;
            Hall();
            Doorman(5);
            Open();
            Assert.Greater(Flags(), 0);
        }

        [Test] public void A_skilled_doorman_turns_more_away()
        {
            cheats = cops = 20;
            int Turned(int skill)
            {
                int n = 0;
                for (int seed = 0; seed < 10; seed++)
                {
                    Hall(seed: seed);
                    Doorman(skill);
                    Open();
                    Run(60);
                    var away = Night.Guests.Where(x => x.why == Leave.SentAway).ToList();
                    Assert.IsTrue(away.All(x => x.kind is GuestType.Cheat or GuestType.Undercover));
                    Assert.IsTrue(away.All(x => x.hands == 0 && hidden.StolenBy(x) == 0));
                    n += away.Count;
                }
                return n;
            }
            int few = Turned(1), many = Turned(5);
            Assert.Greater(few, 0);
            Assert.Greater(many, few * 2);
        }

        // ---------- yakalama ----------
        [Test] public void Catching_returns_exactly_what_was_stolen()
        {
            cheats = 20;
            Hall();
            Open();
            var thief = Thief();
            Run(5);
            int taken = hidden.StolenBy(thief), cash = g.Cash, wallet = thief.wallet;
            hidden.Catch(thief);
            Assert.AreEqual(cash + taken, g.Cash);
            Assert.AreEqual(Mathf.Max(1, wallet - taken), thief.wallet);
            Assert.AreEqual(0, hidden.StolenBy(thief));
            hidden.Catch(thief);
            Assert.AreEqual(cash + taken, g.Cash);
            Run(20);
            Assert.AreEqual(0, hidden.StolenBy(thief));
            CollectionAssert.DoesNotContain(hidden.Flagged.ToList(), thief);
        }

        /// Çaldığını masada kaybeden hilecinin cebinde olmayan para kasaya yazılmaz (#1234).
        [TestCase(0)] [TestCase(1)] [TestCase(6)] public void Only_what_is_left_in_the_pocket_comes_back(int pocket)
        {
            cheats = 20;
            Hall();
            Open();
            var thief = Thief();
            Run(5);
            Assert.Greater(hidden.StolenBy(thief), 5);
            int cash = g.Cash, back = Mathf.Max(0, pocket - 1);
            thief.wallet = pocket;
            hidden.Catch(thief);
            Assert.AreEqual(cash + back, g.Cash);
            Assert.AreEqual(pocket - back, thief.wallet);
            Assert.AreEqual(0, hidden.StolenBy(thief));
            CollectionAssert.DoesNotContain(hidden.Flagged.ToList(), thief);
        }

        [Test] public void The_wrong_guest_costs_a_little()
        {
            cheats = 20;
            Hall();
            Open();
            var thief = Thief();
            Fill(5);
            var honest = Players().First(x => x.kind is not (GuestType.Cheat or GuestType.Undercover));
            float trust = g.Get(Stat.Trust), reputation = g.Get(Stat.Reputation);
            Assert.IsFalse(hidden.ThrowOut(honest));
            Assert.AreEqual(Leave.SentAway, honest.why);
            Assert.AreEqual(trust - HiddenNumbers.WrongTrust, g.Get(Stat.Trust), .001f);
            Assert.AreEqual(reputation - HiddenNumbers.WrongReputation, g.Get(Stat.Reputation), .001f);
            Assert.IsFalse(hidden.ThrowOut(honest), "giden bir daha çıkarılamaz");
            Assert.AreEqual(trust - HiddenNumbers.WrongTrust, g.Get(Stat.Trust), .001f);

            int taken = hidden.StolenBy(thief), cash = g.Cash;
            Assert.IsTrue(hidden.ThrowOut(thief));
            Assert.AreEqual(Leave.SentAway, thief.why);
            Assert.AreEqual(cash + taken, g.Cash);
        }

        // ---------- sivil polis ----------
        /// Masalar dolu bir gece; son oturanlardan biri sivil polis olur. Kavga ilk oturanlardan çıkar.
        Guest Cop()
        {
            var cop = Players().Last();
            cop.kind = GuestType.Undercover;
            Assert.AreSame(cop, hidden.Cop);
            return cop;
        }

        float Heat => Line(Stat.Heat, "Undercover officer");

        [Test] public void A_cop_sees_a_long_fight()
        {
            Hall();
            Open();
            Fill();
            var cop = Cop();
            Guest saw = null;
            hidden.Saw += x => saw = x;
            Assert.IsNotNull(events.Start("1.2"));
            Run(HiddenNumbers.SeeSeconds - .5f);
            Assert.AreEqual(0, Heat);
            Run(1);
            Assert.AreEqual(HiddenNumbers.SeenHeat, Heat);
            Assert.AreSame(cop, saw);
            Assert.AreEqual(Leave.SentAway, cop.why);
            Assert.IsNull(hidden.Cop);
        }

        [Test] public void A_quick_answer_hides_it()
        {
            Hall();
            Open();
            Fill();
            Cop();
            var fight = events.Start("1.2");
            Run(3);
            events.Attend(fight);
            Run(10);
            Assert.AreEqual(0, Heat);
        }

        [Test] public void Drunks_count_too()
        {
            Hall(bar: true);
            Open();
            Fill();
            var drunk = events.Start("1.1");
            Assert.IsNotNull(drunk);
            Players().Last(x => x != drunk.guest).kind = GuestType.Undercover;
            Run(HiddenNumbers.SeeSeconds + .5f);
            Assert.AreEqual(HiddenNumbers.SeenHeat, Heat);
        }

        [Test] public void The_officer_never_gets_drunk()
        {
            Hall(bar: true);
            Open();
            Fill();
            foreach (var x in Night.Inside) x.kind = GuestType.Undercover;
            Assert.IsNull(events.Start("1.1"));
        }

        [Test] public void Only_once_a_night()
        {
            Hall();
            Open();
            Fill();
            Cop();
            var fight = events.Start("1.2");
            Run(HiddenNumbers.SeeSeconds + .5f);
            events.Attend(fight);
            Cop();
            events.Start("1.2");
            Run(HiddenNumbers.SeeSeconds + 2);
            Assert.AreEqual(HiddenNumbers.SeenHeat, Heat);
        }

        [Test] public void A_cop_who_left_sees_nothing()
        {
            Hall();
            Open();
            Fill();
            var cop = Cop();
            Night.SendAway(cop);
            events.Start("1.2");
            Run(HiddenNumbers.SeeSeconds + 2);
            Assert.AreEqual(0, Heat);
        }

        // ---------- 4.1 ----------
        Live Cheat() => events.Lives.FirstOrDefault(l => l.what is CheatEvent);

        /// Kameralı, hilecisi bol gecede ilk işaretin olayı.
        Live Flagged(int seed = 1)
        {
            cheats = 20;
            catching = true;
            Hall(seed: seed, camera: true);
            Open();
            for (float t = 0; t < 45 && Cheat() == null; t += .05f) g.Tick(.05f);
            var live = Cheat();
            Assert.IsNotNull(live, "olay başlamadı");
            foreach (var x in Night.Inside) Keep(x);
            return live;
        }

        [Test] public void The_flag_starts_the_event()
        {
            var live = Flagged();
            Assert.AreEqual(GuestType.Cheat, live.guest.kind);
            Assert.Greater(hidden.StolenBy(live.guest), 0);
            CollectionAssert.DoesNotContain(hidden.Flagged.ToList(), live.guest);
        }

        [Test] public void A_click_catches_the_cheat()
        {
            var live = Flagged();
            int taken = hidden.StolenBy(live.guest), cash = g.Cash;
            events.Attend(live);
            Assert.AreEqual(cash + taken, g.Cash);
            Assert.AreEqual(Leave.SentAway, live.guest.why);
            Assert.AreEqual(0, hidden.StolenBy(live.guest));
        }

        [Test] public void Ignoring_it_keeps_the_losses()
        {
            var live = Flagged();
            var who = live.guest;
            int taken = hidden.StolenBy(who);
            bool again = false;
            Run(HiddenNumbers.CatchSeconds + 10, () => again |= hidden.Flagged.Contains(who) || Cheat()?.guest == who && Cheat() != live);
            Assert.IsFalse(events.Lives.Contains(live));
            Assert.Greater(hidden.StolenBy(who), taken);
            Assert.IsFalse(again, "aynı kişi ikinci kez işaretlendi");
        }

        [Test] public void One_flag_at_a_time()
        {
            Flagged();
            int most = 0;
            Run(30, () => most = Mathf.Max(most, events.Lives.Count(l => l.what is CheatEvent)));
            Assert.AreEqual(1, most);
        }

        [Test] public void A_caught_cheat_may_start_a_fight()
        {
            int fights = 0, quiet = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var live = Flagged(seed);
                events.Attend(live);
                Assert.AreEqual(Leave.SentAway, live.guest.why);
                if (events.Lives.Any(l => l.what is BrawlEvent)) fights++;
                else quiet++;
            }
            Assert.Greater(fights, 0);
            Assert.Greater(quiet, fights);
        }

        [Test] public void A_guard_keeps_the_catch_quiet()
        {
            var guard = new GameObject("guard").AddComponent<Agent>();
            for (int seed = 0; seed < 30; seed++)
            {
                var live = Flagged(seed);
                live.helper = guard;
                ((InstantEvent)events.Find("4.1")).Solved(live);
                Assert.AreEqual(Leave.SentAway, live.guest.why);
                Assert.IsFalse(events.Lives.Any(l => l.what is BrawlEvent));
            }
            Object.DestroyImmediate(guard.gameObject);
        }

        [Test] public void Leaving_ends_the_event_quietly()
        {
            var live = Flagged();
            int cash = g.Cash, taken = hidden.StolenBy(live.guest);
            float trust = g.Get(Stat.Trust), heat = g.Get(Stat.Heat);
            Night.SendAway(live.guest);
            g.Tick(.05f);
            Assert.IsFalse(events.Lives.Contains(live));
            Assert.AreEqual(trust, g.Get(Stat.Trust));
            Assert.AreEqual(heat, g.Get(Stat.Heat));
            Assert.AreEqual(taken, hidden.StolenBy(live.guest));
        }

        [Test] public void Calling_it_by_hand_makes_a_cheat()
        {
            catching = true;
            Hall();
            Open();
            Fill();
            Assert.IsNull(events.Try("4.1"));
            Assert.AreEqual(GuestType.Cheat, Cheat().guest.kind);
        }

        [Test] public void Throw_out_opens_at_venue_two()
        {
            Assert.IsFalse(GuestPanel.CanThrowOut(1));
            Assert.IsTrue(GuestPanel.CanThrowOut(2));
            Assert.IsTrue(GuestPanel.CanThrowOut(3));
        }

        [Test] public void Throwing_out_a_guest_asks_first_and_names_the_cost()
        {
            int outs = 0;
            var card = new VisualElement();
            var button = GuestPanel.OutButton(card, false, () => outs++);
            ((System.Action)button.userData)();
            Assert.AreEqual((0, "Sure? Throw out"), (outs, button.Q<Label>().text), "ilk basış yalnız sorar");
            string cost = card.Q<Label>(className: "guest-warn").text;
            StringAssert.Contains($"trust −{HiddenNumbers.WrongTrust}", cost); StringAssert.Contains($"reputation −{HiddenNumbers.WrongReputation}", cost);
            ((System.Action)button.userData)();
            Assert.AreEqual(1, outs);
            ((System.Action)GuestPanel.OutButton(card, true, () => outs++).userData)();
            Assert.AreEqual(2, outs, "tanınan polis sorulmadan uğurlanır");
        }

        // ---------- rapor ve ekran ----------
        [Test] public void The_report_still_adds_up()
        {
            cheats = 20;
            Hall(camera: true);
            Open();
            Run(120, () => { foreach (var x in hidden.Flagged.ToArray()) hidden.ThrowOut(x); });
            Run(1);
            Assert.AreEqual(Phase.Report, g.Phase);
            var sheet = new ReportSheet(g.Report);
            Assert.AreEqual(g.Report.end[0] - g.Report.start[0], sheet.total);
            Assert.AreEqual(sheet.total, sheet.income.Concat(sheet.costs).Concat(sheet.events).Sum(r => r.amount) + sheet.shopping);
        }

        [Test] public void The_edge_panel_never_names_them()
        {
            foreach (int tier in new[] { 2, 3 })
                foreach (float edge in new[] { .01f, .07f, .1f, .5f })
                {
                    var say = EdgePanel.WhoMinds(edge, tier).ToLowerInvariant();
                    StringAssert.DoesNotContain("cheat", say);
                    StringAssert.DoesNotContain("cop", say);
                }
            Assert.AreEqual("Too much for everyone", EdgePanel.WhoMinds(.5f, 2));
        }
    }
}
