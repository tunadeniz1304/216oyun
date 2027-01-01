using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class EventCardTests
    {
        Game g;
        Events events;
        NightShift shift;
        Staff staff;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        ItemData Put(string type)
        {
            var item = Catalog.Get(type).NewData();
            item.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(item);
            return item;
        }

        // Yalnız sınanan kart var. Diğer olaylar kişi ya da para seçimini değiştirmez.
        void Prepare(string id, int seed = 686, bool accountant = false, int cash = 100000)
        {
            Sim.Hold = false;
            var card = (CardEvent)new Events().Find(id);
            events = new Events(card);
            shift = new NightShift();
            staff = new Staff();
            g = Make.Map(events, shift, staff, new StaffTrouble(), new Building(), new Debt(), new Police(), new MafiaRetaliation(),
                new SpecialGuests(), new CityNights(), new CoffeeHouse(), new HasanMemory(), new Rivals(), new HouseWay(), new CarRaffle(), new ClubTable(), new SyndicateChain(), new StoryArcs());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(card is CoffeeHouseCard ? 1 : id is "7.1" or "8.7" or "9.6" or "9.9" or "11.1" or "11.2" or "11.3" ? 3 : 2), 0);
            if (id == "11.1") g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip), x = -2, z = -2, w = 4, d = 4 });
            g.RoomEmpty = () => false;
            staff.Fire(staff.All[0]);
            var table = Put("roulette");
            var dealer = staff.ForceHire(Role.Dealer);
            dealer.skill = 4;
            staff.Assign(dealer, table.id);
            Put("camera").host = -1;
            Put("slot");
            staff.ForceHire(Role.Guard);
            staff.ForceHire(Role.Technician);
            staff.ForceHire(Role.Janitor);
            if (accountant) staff.ForceHire(Role.Accountant);
            foreach (var w in staff.All) w.loyalty = 3;
            if (id == "7.2") { g.Find<Debt>().BorrowTonight(1000); g.Find<Debt>().Data.shark.grace = false; g.Find<Debt>().Data.shark.misses = 1; } // taksiti bu gece istensin, "hand" yalnız gecikmişte yazar
            g.Find<Police>().TestDoor = true;
            foreach (var stat in new[] { Stat.Trust, Stat.Satisfaction, Stat.Reputation }) g.Set(stat, 50, "test");
            g.Set(Stat.Heat, 70, "test");
            g.Set(Stat.Cash, cash, "test");
            if (id == "9.1") g.Set(Stat.Reputation, 0, "test"); // salon dolu olursa ekran satılmaz (#688)
            if (card.Morning) return;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var sim = shift.Sim;
            if (id == "6.5") sim.Plan.tables.Add(new GameTable { vip = true, seats = 2, type = "roulette" });
            if (id is "3.3" or "6.6")
            {
                var guest = sim.Bring(GuestType.Local, 1)[0];
                guest.table = sim.Plan.tables.First(t => t.id == table.id);
                guest.table.players.Add(guest);
            }
        }

        static IEnumerable<TestCaseData> Options()
        {
            foreach (var card in EventTexts.All.Where(t => !t.instant))
                foreach (var option in card.options) yield return new TestCaseData(card.id, option.key);
        }

        [TestCaseSource(nameof(Options))]
        public void Every_choice_declares_its_changes(string id, string key)
        {
            bool won = false, failed = false;
            for (int seed = 0; seed < 60; seed++)
            {
                Prepare(id, seed, key == "books");
                if (id == "9.1" && key is "book" or "watch") Put(RaceBookPack.Id); // bahis seçenekleri gişe varken gelir (#1008)
                if (id == "9.1" && key == "watch") Put("tv");
                Assert.IsTrue(events.Open(id), id);
                var open = events.Card;
                Assert.IsTrue(open.choices.Exists(x => x.key == open.what.Default));
                Assert.AreEqual(open.choices.First(x => x.key == open.what.Default).why == null ? open.what.Default :
                    open.choices.Where(x => x.why == null).OrderBy(x => x.cost).First().key, events.TimeoutChoice.key);
                Assert.IsNull(events.TimeoutChoice.why);
                var c = open.choices.Single(x => x.key == key);
                Assert.IsNull(c.why, id + " " + key);
                foreach (string text in new[] { c.label, c.note, c.failNote })
                    if (text != null) Assert.IsFalse(LangCheck.IsTurkish(text), text);
                events.Pick(key);
                if (open.asking != null)
                {
                    c = open.choices.First(x => x.key != Events.Back && x.why == null);
                    events.Pick(c.key);
                }
                Assert.IsTrue(open.result != null || open.outcome is Outcome.Again or Outcome.Later, id + " " + key);
                if (id is "10.1" or "10.2" or "10.3")
                {
                    Assert.AreEqual(key == "leave" ? null : "?", c.note);
                    Assert.IsEmpty(c.effects);
                    return;
                }

                bool fail = open.outcome is Outcome.Again or Outcome.Failed;
                var declared = new List<StatChange>(fail ? c.failEffects : c.effects);
                if (!fail && c.cost > 0) declared.Add(new StatChange { stat = Stat.Cash, amount = -c.cost });
                CollectionAssert.AreEquivalent(declared.Select(x => (x.Name, x.amount)),
                    open.changes.Select(x => (x.Name, x.amount)), $"{id} {key}, seed {seed}");
                // Senet ve bahis sonra sonuçlanır. Turistlerin itibar cezası kapanışta gelir.
                if (id is "6.6" or "8.4" && key == "accept") { Assert.AreEqual(Outcome.Later, open.outcome); return; }
                if (id == "6.7" && key == "edge") StringAssert.Contains("at closing", c.note);
                if (c.chance == null) return;
                won |= !fail;
                failed |= fail;
                if (won && failed) return;
            }
            Assert.Fail("İki sonuç da görülmedi");
        }

        void Seconds(int n) { for (int i = 0; i < n * 10; i++) events.Wait(.1f); }

        [Test] public void Timeout_records_the_same_answer_and_closes_the_result()
        {
            Prepare("5.1");
            int picks = 0;
            events.Picked += (_, key) => { Assert.AreEqual("refuse", key); picks++; };
            events.Open("5.1");
            events.Wait(300);
            Assert.AreEqual(44.9f, events.Remaining, .001f);
            Seconds(44);
            Assert.IsNull(events.Card.result);
            for (int i = 0; i < 9; i++) events.Wait(.1f);
            Assert.AreEqual(1, picks);
            Assert.AreEqual("refuse", events.Data.tonight.Single().key);
            Assert.AreEqual(20, events.Remaining);
            Seconds(20);
            Assert.IsNull(events.Card);
        }

        [Test] public void A_day_card_keeps_its_time_through_a_save()
        {
            Prepare("8.1"); events.Data.waiting.Add("8.1"); events.Step(); Seconds(30); Assert.AreEqual(15, events.Remaining, .01f);
            string Json() => events.SaveJson();
            string save = Json(); events.LoadJson(save); // aynı kayıt yeni oyunda açılır
            var old = events; Game.Close(); Sim.Hold = false; Prepare("8.1"); events.LoadJson(save); events.Step();
            Assert.AreNotSame(old, events); Assert.AreEqual(15, events.Remaining, .01f); Assert.AreEqual(1, events.TimesSeen("8.1"));
            events.Pick("sabotage"); events.Continue(); Assert.AreEqual("", events.Data.ask);
            events.Open("8.1"); Assert.AreEqual(Events.QuestionTime, events.Remaining, "cevaplanan kartın süresi unutulur");
            Prepare("8.1"); events.LoadJson(save); g.Core.night++; events.Open("8.1"); Assert.AreEqual(Events.QuestionTime, events.Remaining, "başka gün");
        }

        [Test] public void Picking_a_person_does_not_buy_more_time()
        {
            Prepare("9.3");
            events.Open("9.3");
            Seconds(42);
            events.Pick("pay");
            Assert.AreEqual(3, events.Remaining, .001f);
            Seconds(3);
            Assert.AreEqual(EventTexts.Get("9.3").Option("refuse").result, events.Card.result);
        }

        [Test] public void Raid_uses_an_open_escape_and_retries_before_losing()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                Prepare("5.4", seed);
                events.Open("5.4");
                Assert.AreEqual("backdoor", events.TimeoutChoice.key);
                Seconds(45);
                if (events.Card.result != null) continue;
                Assert.AreEqual(20, events.Remaining);
                Assert.AreEqual("bribe", events.TimeoutChoice.key);
                Seconds(20);
                if (events.Card.result == null)
                {
                    Assert.AreEqual("lawyer", events.TimeoutChoice.key);
                    Seconds(20);
                }
                Assert.IsFalse(g.Find<Police>().Raiding);
                return;
            }
            Assert.Fail("Gizli çıkış hiç başarısız olmadı");
        }

        [Test] public void A_closed_default_falls_back_to_free_then_cheapest()
        {
            Prepare("5.5");
            events.Open("5.5");
            Assert.AreEqual("bribe", events.TimeoutChoice.key);
            Prepare("7.1");
            staff.Fire(staff.All.Single(w => w.Role == Role.Guard));
            events.Open("7.1");
            Assert.AreEqual("haggle", events.TimeoutChoice.key);
        }

        [Test] public void A_stuck_card_and_a_risky_bargain()
        {
            Prepare("5.4", cash: 0);
            g.Find<Police>().TestDoor = false;
            events.Open("5.4");
            Assert.IsTrue(events.Card.stuck);
            Seconds(45);
            Assert.IsNull(events.Card);
            g.Tick(.1f);
            Assert.AreEqual(Phase.Over, g.Phase);

            Prepare("7.1", cash: 1300);
            events.Open("7.1");
            var bargain = events.Card.choices.Single(c => c.key == "haggle");
            Assert.AreEqual(-DebtNumbers.Protection[2] / 2, bargain.effects.Single().amount);
            StringAssert.Contains(Lang.Money(DebtNumbers.Protection[2] * 3 / 2), bargain.failNote);
            StringAssert.Contains("Your cash would go below zero", bargain.failNote);
        }

        [Test] public void A_choice_tip_keeps_the_details_that_left_the_button()
        {
            var c = new Choice
            {
                key = "k", label = "Take the deal", why = "Not enough cash",
                effects = new[] { new StatChange { stat = Stat.Reputation, amount = -4 }, new StatChange { stat = Stat.Heat, amount = 6 } },
                note = "No new request for 3 nights",
                failEffects = new[] { new StatChange { stat = Stat.Trust, amount = -2 } },
                failNote = "The price is $3,750."
            };
            Assert.AreEqual("If time runs out\nReputation −4\nHeat +6\nNo new request for 3 nights\nIf it fails:\nCustomer trust −2\nThe price is $3,750.",
                EventView.ChoiceTip(c, true));
            Assert.IsNull(EventView.ChoiceTip(new Choice { key = "k", label = "Run" }, false));
        }

        [Test] public void Real_choices_keep_their_failure_tip_and_leave_the_locked_reason_to_the_card()
        {
            Prepare("5.4", cash: 0);
            g.Find<Police>().TestDoor = false;
            Assert.IsTrue(events.Open("5.4"));
            foreach (var c in events.Card.choices)
            {
                Assert.IsNotNull(c.why, c.key);
                string tip = EventView.ChoiceTip(c, events.TimeoutChoice == c) ?? "";
                Assert.IsFalse(tip.Contains(c.why), "neden kartta yazar, ipucunda ikinci kez durmaz (#1142)");
                Assert.IsFalse(LangCheck.IsTurkish(tip) || LangCheck.IsTurkish(c.why), c.key);
            }

            Prepare("7.1", cash: 1300);
            Assert.IsTrue(events.Open("7.1"));
            var bargain = events.Card.choices.Single(c => c.key == "haggle");
            StringAssert.Contains("If it fails:", EventView.ChoiceTip(bargain, false));
            StringAssert.Contains(Lang.Money(DebtNumbers.Protection[2] * 3 / 2), EventView.ChoiceTip(bargain, false));
            StringAssert.Contains("If time runs out", EventView.ChoiceTip(events.TimeoutChoice, true));
        }

        [TestCase("5.1")] [TestCase("9.2")] [TestCase("2.6")]
        public void Empty_nights_only_block_random_picks(string id)
        {
            Prepare(id);
            var card = events.Find(id);
            Assert.IsFalse(card.CanHappen());
            Assert.IsTrue(card.Prepare());
            var guest = shift.Sim.Bring(GuestType.Local, 1)[0];
            Assert.IsTrue(card.CanHappen());
            shift.Sim.SendAway(guest);
            Assert.AreEqual(id != "2.6", card.CanHappen());
            shift.Sim.Plan.tables[0].hands++;
            Assert.IsTrue(card.CanHappen());
        }

        [TestCase("5.5")] [TestCase("8.2")]
        public void Morning_cards_look_at_last_night(string id)
        {
            Prepare(id);
            var card = events.Find(id);
            Assert.IsFalse(card.CanHappen());
            Assert.IsTrue(card.Prepare());
            g.Core.report = new NightReport { night = g.Night };
            g.Report.lines.Add(new ReportLine { stat = Stat.Cash, why = "Drinks", amount = 10 });
            Assert.AreEqual(id == "5.5", card.CanHappen());
            g.Report.lines.Add(new ReportLine { stat = Stat.Cash, why = HouseEdge.Of("roulette").name, amount = -50 });
            Assert.IsTrue(card.CanHappen());
            g.Venue.hall.items.Clear();
            Assert.AreEqual(id == "5.5", card.CanHappen());
        }

        [Test] public void Full_hall_is_not_promised_extra_guests()
        {
            Prepare("8.1");
            g.Venue.hall.items.RemoveAll(i => i.type != "slot");
            events.Open("8.1");
            StringAssert.StartsWith("Your room is full either way", events.Card.choices.Find(c => c.key == "cut").note);
        }

        [Test] public void Gala_text_uses_available_vip_seats_and_reputation()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Set(Stat.Cash, 60000, "test");
            StringAssert.Contains("VIPs need a VIP room", LateGoals.ClubGalaAbout);
            Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(RoomKind.Vip)));
            StringAssert.Contains("your VIP seats are full", LateGoals.ClubGalaAbout);
            var center = Rooms.Area(RoomKind.Vip).Value.center;
            var table = Put("blackjack");
            table.x = center.x;
            table.z = center.y;
            staff = g.Find<Staff>();
            staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            g.Set(Stat.Reputation, 75, "test");
            var plan = g.Find<NightShift>().Plan();
            int seats = plan.tables.Single(t => t.vip && t.open).seats;
            foreach (var (extra, text) in new[] { (LateGoalNumbers.ClubGalaVips, LateGoals.ClubGalaAbout),
                (LateGoalNumbers.GalaVips, LateGoals.GalaAbout), (LateGoalNumbers.GrandVips, LateGoals.GrandAbout) })
            {
                int more = NightNumbers.Vips(g.Value(VipRoom.Guests) + extra, 75, seats) - plan.vips;
                Assert.Greater(more, 0);
                StringAssert.Contains($"about {more} more VIPs", text);
            }
        }

        [TestCase("8.1", "cut")] [TestCase("8.1", "advertise")] [TestCase("8.5", "ignore")]
        [TestCase("8.6", "open")] [TestCase("8.7", "ignore")] [TestCase("9.1", "accept")]
        [TestCase("9.4", "pay")] [TestCase("9.6", "deal")]
        public void Forecast_matches_the_plan_and_leaves_the_save_alone(string id, string key)
        {
            Prepare(id);
            for (int i = 0; i < 12; i++) staff.Assign(staff.ForceHire(Role.Dealer), Put("roulette").id);
            int before = shift.Plan().guests;
            events.Open(id);
            string saved = JsonUtility.ToJson(g.ToSave());
            var card = events.Card;
            string note = card.what.Note(key);
            Assert.AreEqual(saved, JsonUtility.ToJson(g.ToSave()));
            events.Pick(key);
            int after = shift.Plan().guests;
            StringAssert.Contains(before == after ? "Your room is full either way" :
                $"About {after} guests tonight instead of {before}", note);
        }
    }
}
