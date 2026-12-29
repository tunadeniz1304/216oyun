using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Özel müşteriler (#336): 6.2 VIP kapıda, 6.3 jackpot, 6.4 kasa yetmiyor, 6.5 ünlü, 6.6 senet, 6.7 turist kafilesi.
    public class GuestEventsTests
    {
        Game g; Events events; SpecialGuests special; NightShift shift; Debt debt; Press press;
        World oldWorld; Crowd oldCrowd;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        /// Testin ortasında kendiliğinden olay gelmesin.
        class Vip : VipDoorEvent { public override float Chance => 0; }
        class Lucky : JackpotEvent { public override float Chance => 0; }

        NightSim Night => shift.Sim;
        int Amount => SpecialTuning.Jackpot[g.Venue.tier - 1];

        /// 2. mekânda slotlu bir gece. vip: VIP masasındaki yer sayısı.
        void Open(int cash = 5000, int vip = 0, int slots = 12, int seed = 7, bool night = true)
        {
            events = new Events(new Vip(), new Lucky(), new EmptySafeEvent(), new StarEvent(), new CreditEvent(), new CoachEvent(), new QueueEvent());
            (special, shift, debt, press) = (new SpecialGuests(), new NightShift(), new Debt(), new Press());
            g = Make.Map(shift, special, events, debt, press);
            g.Core.seed = seed;
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, cash, "test");
            for (int i = 0; i < slots; i++) Add("slot", i + 1);
            if (!night) return;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            if (vip == 0) return;
            Night.Plan.tables.Add(new GameTable { id = 500, type = "roulette", edge = .03f, seats = vip, vip = true });
            Add("roulette", 500); // eşyası olmayan masa kapanır
        }

        void Add(string type, int id)
        {
            var d = Catalog.Get(type).NewData();
            d.id = id;
            g.Venue.hall.items.Add(d);
        }

        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) g.Tick(.05f); }

        void Answer(string key)
        {
            events.Pick(key);
            events.Continue();
        }

        float Chance(string id) => ((InstantEvent)events.Find(id)).Chance;
        float Trust => g.Get(Stat.Trust);
        float Reputation => g.Get(Stat.Reputation);

        [Test] public void All_six_are_made()
        {
            var all = new Events();
            foreach (var id in new[] { "6.2", "6.3", "6.4", "6.5", "6.6", "6.7" })
            {
                Assert.IsNotNull(all.Find(id), id);
                Assert.AreEqual(2, all.Find(id).MinTier, id + ": 2. mekândan gelir");
            }
        }

        // ---------- hesap: gece ortasında gelenler ----------
        [Test] public void Guests_brought_by_an_event_do_not_change_who_was_coming()
        {
            NightPlan Plan() => new() { seed = 3, guests = 10, tier = 2, tables = { new GameTable { id = 1, type = "slot", edge = .1f, seats = 40 } } };
            var usual = new NightSim(Plan());
            var busy = new NightSim(Plan());
            busy.Run(5);
            var group = busy.Bring(GuestType.Tourist, 7);
            Assert.AreEqual(7, group.Count);
            Assert.IsTrue(group.All(x => x.kind == GuestType.Tourist && !x.vip && x.budget > 0 && x.wallet == x.budget));
            Assert.Contains(group[0], busy.Inside, "ilki hemen girer");
            usual.Run(200); busy.Run(200);
            CollectionAssert.AreEqual(usual.Guests.Select(x => (x.no, x.kind, x.budget)), busy.Guests.Except(group).Select(x => (x.no, x.kind, x.budget)));
            CollectionAssert.AllItemsAreUnique(busy.Guests.Select(x => x.no));
            Assert.AreEqual(17, busy.Guests.Count);
        }

        [Test] public void A_guest_kept_at_the_door_takes_no_seat()
        {
            var sim = new NightSim(new NightPlan { seed = 3, tier = 2, tables = { new GameTable { id = 1, type = "slot", edge = .1f, seats = 4 } } });
            var who = sim.Bring(GuestType.Gambler, 1)[0];
            sim.Keep(who, 25);
            sim.Run(24);
            Assert.IsNull(who.table);
            Assert.IsTrue(sim.Kept(who));
            Assert.AreEqual(Leave.None, who.why, "sabrı tükenmez");
            sim.Run(3);
            Assert.IsNotNull(who.table);
            Assert.IsFalse(sim.Kept(who));
        }

        // ---------- 6.2 VIP kapıda ----------
        [Test] public void Without_a_VIP_table_no_VIP_comes()
        {
            Open();
            Assert.IsFalse(events.Find("6.2").CanHappen());
            Assert.IsNull(events.Start("6.2"));
        }

        [Test] public void The_VIP_waits_at_the_door_and_the_welcome_is_worth_it()
        {
            Open(vip: 3);
            Run(1);
            var live = events.Start("6.2");
            var who = live.guest;
            Assert.IsTrue(who.vip);
            Run(8);
            Assert.IsNull(who.table, "karşılanana kadar bekler");
            float before = Reputation;
            events.Attend(live);
            Assert.AreEqual(before + SpecialTuning.WelcomeReputation, Reputation, .01f);
            Run(2);
            Assert.IsTrue(who.table.vip, "VIP odaya oturur");
        }

        [Test] public void A_VIP_nobody_greets_plays_like_anyone_else()
        {
            Open(vip: 3);
            Run(1);
            var live = events.Start("6.2");
            var who = live.guest;
            int rich = who.budget;
            float before = Reputation;
            Run(SpecialTuning.DoorSeconds + 2);
            Assert.IsEmpty(events.Lives);
            Assert.IsFalse(who.vip);
            Assert.AreEqual(rich / NightNumbers.VipPocket, who.budget, 1);
            Assert.AreEqual(before, Reputation, .01f, "bonus kaçtı");
            Assert.IsNotNull(who.table);
            Assert.IsFalse(who.table.vip);
        }

        [Test] public void The_waiting_VIP_is_not_in_the_queue()
        {
            Open(vip: 3);
            Night.Plan.bar = true;
            Run(1.5f);
            Assert.IsTrue(Night.Inside.All(x => x.table != null));
            Assert.IsNotNull(events.Start("6.2"));
            Assert.IsNull(events.Start("1.4"), "kapıda yalnız VIP bekliyor");
        }

        [Test] public void A_night_skipped_while_the_VIP_waits_goes_on()
        {
            Open(vip: 3);
            Run(1);
            var who = events.Start("6.2").guest;
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreNotEqual(Leave.None, who.why);
        }

        [Test] public void After_the_first_whale_VIPs_come_more_often()
        {
            events = new Events();
            var goals = new Goals();
            g = Make.Map(events, goals);
            g.MoveIn(Make.Room(3), 0);
            g.Set(Stat.Reputation, 50, "test");
            float before = Chance("6.2"), star = ((CardEvent)events.Find("6.5")).Weight;
            Assert.AreEqual(.3f, before, .001f);
            goals.Reach(Goals.FirstWhale);
            Assert.Greater(Chance("6.2"), before);
            Assert.Greater(((CardEvent)events.Find("6.5")).Weight, star);
        }

        // ---------- 6.3 jackpot ----------
        Live HitJackpot()
        {
            Run(14);
            var live = events.Start("6.3");
            Assert.IsNotNull(live);
            return live;
        }

        [Test] public void A_jackpot_needs_someone_at_the_slots()
        {
            Open();
            Assert.IsNull(events.Start("6.3"), "daha kimse oturmadı");
        }

        [Test] public void A_jackpot_pays_itself()
        {
            Open();
            var live = HitJackpot();
            Assert.IsFalse(live.what.CanAttend);
            Assert.AreEqual("slot", Night.Plan.tables.Find(x => x.id == live.item).type);
            float trust = Trust, reputation = Reputation;
            Run(SpecialTuning.LightSeconds + 1);
            Assert.IsEmpty(events.Lives);
            Assert.IsNull(events.Card);
            Assert.AreEqual(-Amount, g.Core.today.lines.Single(l => l.why == "Jackpot" && l.stat == Stat.Cash).amount);
            Assert.AreEqual(trust + SpecialTuning.PaidTrust, Trust, .01f);
            Assert.AreEqual(reputation + SpecialTuning.PaidReputation, Reputation, .01f);
            Assert.Greater(live.guest.Net, 0);
        }

        [Test] public void More_slots_more_jackpots_up_to_a_limit()
        {
            events = new Events();
            g = Make.Map(events, new NightShift());
            g.MoveIn(Make.Room(2), 0);
            Assert.AreEqual(0, Chance("6.3"));
            Add("slot", 1); // dükkândan üçlü sıra gelir, her makine sayılır (#549)
            Assert.AreEqual(3 * SpecialTuning.JackpotPerSlot, Chance("6.3"), .0001f);
            for (int i = 2; i < 20; i++) Add("slot", i);
            Assert.AreEqual(SpecialTuning.JackpotMost, Chance("6.3"), .0001f);
        }

        /// #336 "Bitti sayılması için".
        [Test] public void With_little_money_in_the_safe_the_card_opens()
        {
            Open();
            HitJackpot();
            g.Set(Stat.Cash, 400, "test");
            for (int i = 0; i < 100 && events.Card == null; i++) g.Tick(.05f);
            Assert.AreEqual("6.4", events.Card.what.Id);
            Assert.IsEmpty(events.Lives);
            Assert.IsFalse(g.Core.today.lines.Exists(l => l.why == "Jackpot"));
            StringAssert.Contains("$1,900", events.Card.line);
        }

        // ---------- 6.4 kasa yetmiyor ----------
        Guest EmptySafe()
        {
            Open();
            var winner = HitJackpot().guest;
            foreach (var x in Night.Inside) Night.Keep(x, 10); // kasa o arada değişmesin
            g.Set(Stat.Cash, 700, "test");
            for (int i = 0; i < 100 && events.Card == null; i++) g.Tick(.05f);
            return winner;
        }

        [Test] public void Borrowing_pays_the_winner_and_leaves_a_debt()
        {
            EmptySafe();
            float trust = Trust;
            int cash = g.Cash;
            Answer("borrow");
            Assert.AreEqual(cash, g.Cash, "gelen de giden de aynı para");
            var loan = debt.Of(Lender.Shark);
            Assert.AreEqual(Amount, loan.principal);
            Assert.AreEqual(Debt.Total(Lender.Shark, Amount), loan.owed);
            Assert.Greater(Trust, trust);
            g.CloseEarly();
            g.SkipNight();
            Assert.AreEqual(0, loan.misses, "ilk taksit yarın gece");
            Assert.AreEqual(DebtNumbers.SharkNights, loan.left);
            Assert.Less(g.Report.Profit, 0, "alınan borç kâr değildir");
        }

        [Test] public void Nobody_borrows_twice_from_Riza()
        {
            Open(night: false);
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            Assert.IsNull(events.Try("6.4"));
            Assert.IsNotNull(events.Card.choices.Find(c => c.key == "borrow").why);
            Assert.IsNull(events.Card.choices.Find(c => c.key == "broken").why);
        }

        [Test] public void Calling_the_machine_broken_costs_trust_and_reputation()
        {
            var winner = EmptySafe();
            float trust = Trust, reputation = Reputation;
            int cash = g.Cash;
            Answer("broken");
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(trust - SpecialTuning.BrokenTrust, Trust, .01f);
            Assert.AreEqual(reputation - SpecialTuning.BrokenReputation, Reputation, .01f);
            Assert.AreEqual(Leave.NotPaid, winner.why);
        }

        int Paid(string title) => -(int)g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == title).Sum(l => l.amount);

        [Test] public void Instalments_are_paid_night_by_night_and_survive_saving()
        {
            string title = EventTexts.Get("6.4").title;
            EmptySafe();
            int cash = g.Cash;
            Answer("instalments");
            Assert.AreEqual(cash - 547, g.Cash, "1.900 dolar %15 fazlasıyla dörtte bir (#688)");
            g.CloseEarly(); g.SkipNight();
            Assert.AreEqual(547, Paid(title), "bu gece yalnız ilk parça");
            g.NextDay();

            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            (special, shift, debt, press) = (new SpecialGuests(), new NightShift(), new Debt(), new Press());
            g = Game.Open(shift, special, debt, press);
            g.Load(file);

            for (int i = 0; i < 3; i++)
            {
                g.Set(Stat.Cash, 5000, "test");
                g.SkipNight();
                Assert.AreEqual(i < 2 ? 547 : 544, Paid(title), "gece " + i);
                g.NextDay();
            }
            Assert.IsEmpty(special.Data.owed);
            g.SkipNight();
            Assert.AreEqual(0, Paid(title));
        }

        [Test] public void A_missed_instalment_angers_the_winner_and_stays_owed()
        {
            Open(night: false, slots: 0);
            special.Data.owed.Add(new SpecialGuests.Payment { left = 750, part = 375, from = 1 });
            g.Set(Stat.Cash, 100, "test");
            float trust = Trust;
            g.SkipNight();
            Assert.AreEqual(100, g.Cash);
            Assert.AreEqual(750, special.Data.owed.Single().left);
            Assert.AreEqual(trust - SpecialTuning.LateTrust, Trust, .01f);
            Assert.AreEqual(1, g.Report.notes.Count);
        }

        // ---------- 6.5 ünlü ----------
        [Test] public void A_star_treated_well_brings_guests_for_three_nights()
        {
            Open(vip: 2);
            Run(1);
            Assert.IsNull(events.Try("6.5"));
            int cash = g.Cash, inside = Night.Inside.Count;
            Answer("vip");
            Assert.AreEqual(cash - SpecialTuning.Treat[1], g.Cash);
            Assert.AreEqual(inside + 1, Night.Inside.Count, "ünlü gerçekten girer");
            Assert.IsTrue(Night.Inside.Last().vip, "VIP odada ağırlanır");
            Assert.AreEqual(1, g.Value(Mod.Demand), .001f, "bu gece değil");
            var demand = new List<float>();
            for (int i = 0; i < 4; i++) { g.SkipNight(); g.NextDay(); demand.Add(g.Value(Mod.Demand)); }
            CollectionAssert.AreEqual(new[] { SpecialTuning.TreatDemand, SpecialTuning.TreatDemand, SpecialTuning.TreatDemand, 1 }, demand);
        }

        [Test] public void A_leaked_photo_brings_guests_and_police()
        {
            Open();
            Run(1);
            float heat = g.Get(Stat.Heat);
            events.Try("6.5");
            Answer("leak");
            Assert.AreEqual(heat + SpecialTuning.LeakHeat, g.Get(Stat.Heat), .01f);
            Assert.IsTrue(press.Data.heard.Exists(h => h.key == NewsTexts.Star));
            Assert.IsFalse(Night.Inside.Last().vip);
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(NewsTexts.Star, press.Fresh?.key);
            Assert.AreEqual(SpecialTuning.LeakDemand, g.Value(Mod.Demand), .001f);
            g.SkipNight(); g.NextDay(); g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, g.Value(Mod.Demand), .001f);
        }

        [Test] public void A_star_treated_like_anyone_changes_nothing()
        {
            Open();
            Run(1);
            int cash = g.Cash;
            float heat = g.Get(Stat.Heat), reputation = Reputation;
            events.Try("6.5");
            Answer("normal");
            Assert.AreEqual((cash, heat, reputation), (g.Cash, g.Get(Stat.Heat), Reputation));
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1, g.Value(Mod.Demand), .001f);
        }

        [Test] public void Fame_stays_behind_when_moving_but_debts_do_not()
        {
            Open(night: false);
            (special.Data.fameFrom, special.Data.fameUntil) = (1, 5);
            special.Data.owed.Add(new SpecialGuests.Payment { left = 10, part = 10, from = 9 });
            special.Data.notes.Add(new SpecialGuests.Note { amount = 10, due = 9 });
            Assert.AreNotEqual(1, g.Value(Mod.Demand));
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            Assert.AreEqual(1, g.Value(Mod.Demand), .001f);
            Assert.AreEqual((1, 1), (special.Data.owed.Count, special.Data.notes.Count));
        }

        // ---------- 6.6 senet ----------
        Guest AskForCredit()
        {
            Open();
            Run(14);
            Assert.IsNull(events.Try("6.6"));
            var seated = Night.Inside.Where(x => x.table != null).ToList();
            return seated.OrderBy(x => (float)x.wallet / x.budget).First();
        }

        [Test] public void The_one_with_the_emptiest_pocket_signs_and_plays_on()
        {
            var who = AskForCredit();
            int cash = g.Cash, wallet = who.wallet, loan = SpecialTuning.Loan[1];
            events.Pick("accept");
            Assert.IsNull(events.Card, "sonucu günler sonra belli olur");
            Assert.AreEqual(cash - loan, g.Cash);
            Assert.AreEqual(wallet + loan, who.wallet);
            Assert.AreEqual(Leave.None, who.why);
            var note = special.Data.notes.Single();
            Assert.AreEqual(Mathf.RoundToInt(loan * SpecialTuning.Interest), note.amount);
            Assert.That(note.due - g.Night, Is.InRange(SpecialTuning.DueSoonest, SpecialTuning.DueLatest));
        }

        /// Senet bedava para değildir (#1167): fişin %14'ü masada kasaya döner (120 senetlik ölçüm). Güven düşükken zarar, yüksekken kâr ettirir.
        [TestCase(0, false)] [TestCase(50, false)] [TestCase(80, true)] [TestCase(100, true)] public void A_note_pays_only_when_guests_trust_you(float trust, bool pays)
        {
            Open();
            g.Set(Stat.Trust, trust, "test");
            Assert.AreEqual(pays, .14f + special.PayBack * SpecialTuning.Interest > 1);
        }

        [Test] public void Refusing_sends_the_guest_home()
        {
            var who = AskForCredit();
            int cash = g.Cash;
            Answer("refuse");
            Assert.AreEqual(Leave.Broke, who.why);
            Assert.AreEqual(cash, g.Cash);
            Assert.IsEmpty(special.Data.notes);
        }

        [Test] public void Only_a_guest_running_out_of_money_asks()
        {
            Open();
            Run(14);
            var credit = (CardEvent)events.Find("6.6");
            foreach (var x in Night.Inside) x.wallet = x.budget;
            Assert.IsFalse(credit.CanHappen());
            Night.Inside.First(x => x.table != null).wallet = 5;
            Assert.IsTrue(credit.CanHappen());
        }

        [Test] public void By_day_nobody_signs()
        {
            Open(night: false);
            Assert.IsNotNull(events.Try("6.6"));
            Assert.IsNotNull(events.Try("6.7"));
        }

        /// Senet günü gelince ya ödenir ya kâğıt kalır; güven arttıkça daha çok ödenir.
        [TestCase(0, 50)] [TestCase(100, 95)]
        public void A_note_is_paid_or_lost_when_it_is_due(int trust, int percent)
        {
            var option = EventTexts.Get("6.6").Option("accept");
            int paid = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                Open(night: false, slots: 0, seed: seed);
                g.Set(Stat.Trust, trust, "test");
                special.Data.notes.Add(new SpecialGuests.Note { amount = 300, due = 2 });
                g.SkipNight();
                Assert.AreEqual((1, 0, 0), (special.Data.notes.Count, g.Report.notes.Count, g.Report.good.Count), "daha günü gelmedi");
                g.NextDay();
                int cash = g.Cash;
                g.SkipNight();
                Assert.IsEmpty(special.Data.notes);
                bool ok = g.Cash == cash + 300;
                if (!ok) Assert.AreEqual(cash, g.Cash);
                Assert.AreEqual(ok ? option.result : option.fail, (ok ? g.Report.good : g.Report.notes).Single());
                Assert.IsEmpty(ok ? g.Report.notes : g.Report.good);
                if (ok) paid++;
            }
            Assert.AreEqual(percent, paid, 12);
        }

        // ---------- 6.7 turist kafilesi ----------
        [TestCase("discount")] [TestCase("edge")]
        public void Six_to_eight_tourists_really_come_in_together(string key)
        {
            Open();
            Run(10);
            Assert.IsNull(events.Try("6.7"));
            var before = Night.Guests.ToList();
            Answer(key);
            Run(SpecialTuning.GroupMost * SpecialTuning.GroupGap + .5f);
            var group = Night.Guests.Except(before).Where(x => x.no > Night.Plan.guests).ToList();
            Assert.That(group.Count, Is.InRange(6, 8));
            Assert.IsTrue(group.All(x => x.kind == GuestType.Tourist));
        }

        [Test] public void A_group_discount_costs_money_and_earns_a_name()
        {
            Open();
            Run(10);
            events.Try("6.7");
            int cash = g.Cash;
            float reputation = Reputation;
            Answer("discount");
            Assert.AreEqual(cash - SpecialTuning.Discount[1], g.Cash);
            Assert.AreEqual(reputation + SpecialTuning.GroupReputation, Reputation, .01f);
            Assert.AreEqual(.1f, Night.Plan.tables[0].edge, .001f);
        }

        [Test] public void Raising_the_edge_lasts_tonight_and_hurts_afterwards()
        {
            Open();
            Run(10);
            events.Try("6.7");
            Answer("edge");
            Assert.IsTrue(Night.Plan.tables.All(x => Mathf.Abs(x.edge - .1f - SpecialTuning.EdgeUp) < .001f));
            g.SkipNight();
            Assert.AreEqual(-SpecialTuning.EdgeReputation, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "A coach of tourists").amount, .01f);
            g.NextDay();
            Assert.IsTrue(shift.Plan().tables.All(x => Mathf.Abs(x.edge - .1f) < .001f), "ertesi gece eski hâli");
            g.SkipNight();
            Assert.IsFalse(g.Report.lines.Exists(l => l.why == "A coach of tourists"));
        }
    }
}
