using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Parasının karşılığını veren üç kart (#600): 3.1'in bonusu konuyu kapatır, 9.3'ün dersi eğitim bedelinden gelir, 9.6'nın iki yolu da kimi gecede kazandırır.
    public class FairPricesTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g;
        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        // ---------- 3.1 ----------
        (Events events, Worker who) Asked(int loyalty = 2)
        {
            var events = new Events(new RaiseEvent());
            var staff = new Staff();
            g = Make.Day(staff, events);
            staff.Fire(staff.All[0]); // hediye çırak
            var who = staff.ForceHire(Role.Guard);
            who.loyalty = loyalty;
            g.Set(Stat.Cash, 5000, "test");
            Assert.IsTrue(events.Open("3.1"));
            return (events, who);
        }
        static string Label(Events e, string key) => e.Card.choices.Single(c => c.key == key).note;

        [Test] public void The_bonus_buys_quiet_nights()
        {
            var (events, who) = Asked();
            int cash = g.Cash, wage = who.wage;
            StringAssert.Contains("No new request for 6 nights", Label(events, "bonus"));
            events.Pick("bonus");
            Assert.AreEqual(2, who.loyalty, "sadakati zam artırır (#645)");
            Assert.AreEqual(wage, who.wage, "maaş aynı kalır");
            Assert.AreEqual(cash - wage * 2, g.Cash);
            StringAssert.EndsWith("No new request for 6 nights.", events.Card.result);
            events.Continue();
            for (int night = 1; night <= 6; night++)
            {
                Assert.IsFalse(events.Rested("3.1", 4), "gece +" + (night - 1));
                g.SkipNight(); g.NextDay();
            }
            Assert.IsTrue(events.Rested("3.1", 4), "yazan geceden sonra yeniden gelebilir");
        }

        [Test] public void Saying_no_waits_as_before()
        {
            var (events, _) = Asked();
            events.Pick("refuse");
            events.Continue();
            for (int i = 0; i < 4; i++) { Assert.IsFalse(events.Rested("3.1", 4)); g.SkipNight(); g.NextDay(); }
            Assert.IsTrue(events.Rested("3.1", 4));
        }

        [Test] public void The_quiet_nights_are_saved_and_end_with_the_next_request()
        {
            var (events, _) = Asked();
            events.Pick("bonus");
            events.Continue();
            var seen = JsonUtility.FromJson<Events.Save>(JsonUtility.ToJson(events.Data)).seen.Single(s => s.id == "3.1");
            Assert.AreEqual(RaiseEvent.BonusRest, seen.rest);
            Assert.IsTrue(events.Open("3.1"), "F1'den yine açılır");
            StringAssert.Contains("No new request for 10 nights", Label(events, "bonus"), "ikinci gelişte olağan bekleyiş de uzundur");
            events.Pick("refuse");
            Assert.AreEqual(0, events.Data.seen.Single(s => s.id == "3.1").rest);
        }

        [Test] public void A_fully_loyal_worker_is_not_promised_more()
        {
            var (events, who) = Asked(StaffTuning.MaxLevel);
            StringAssert.DoesNotContain("loyalty", Label(events, "bonus"));
            events.Pick("bonus");
            Assert.AreEqual(StaffTuning.MaxLevel, who.loyalty);
        }

        // ---------- 9.3 ----------
        [Test] public void A_lesson_costs_four_fifths_of_the_training_for_everyone([Values(1, 2, 3)] int tier)
        {
            var events = new Events(new LessonEvent());
            var staff = new Staff();
            g = Make.Map(staff, events, new Wear());
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 90000, "test");
            foreach (var role in new[] { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician })
                for (int skill = 1; skill < StaffTuning.MaxLevel; skill++)
                {
                    var w = staff.ForceHire(role);
                    w.skill = skill;
                    Assert.AreEqual(Staff.TrainPrice(w) * .8f, LessonEvent.Price(w), .51f, $"{role} {skill}");
                }
            Assert.IsNull(events.Try("9.3"));
            var all = staff.All.Select(LessonEvent.Price).ToList();
            StringAssert.Contains($"{Lang.Money(all.Min())} to {Lang.Money(all.Max())}", events.Card.line);
            Assert.AreEqual(all.Min(), events.Card.choices.Single(c => c.key == "pay").cost);
            events.Pick("pay");
            foreach (var w in staff.All) Assert.AreEqual(LessonEvent.Price(w), events.Card.choices.Single(c => c.key == w.id.ToString()).cost, w.name);
            var dear = staff.All.OrderBy(LessonEvent.Price).Last();
            int cash = g.Cash, price = LessonEvent.Price(dear);
            events.Pick(dear.id.ToString());
            Assert.AreEqual(cash - price, g.Cash);
        }

        [Test] public void Only_the_ones_you_can_pay_for_are_open()
        {
            var events = new Events(new LessonEvent());
            var staff = new Staff();
            g = Make.Map(staff, events, new Wear());
            g.MoveIn(Make.Room(1), 0);
            var dear = staff.ForceHire(Role.Guard);
            dear.skill = 4;
            var cheap = staff.All[0];
            Assert.Less(LessonEvent.Price(cheap), LessonEvent.Price(dear));
            g.Set(Stat.Cash, LessonEvent.Price(cheap), "test");
            Assert.IsNull(events.Try("9.3"));
            events.Pick("pay");
            Assert.IsNull(events.Card.choices.Single(c => c.key == cheap.id.ToString()).why);
            Assert.AreEqual("Not enough cash", events.Card.choices.Single(c => c.key == dear.id.ToString()).why);
        }

        // ---------- 9.6 ----------
        [Test] public void Both_hotel_deals_say_what_they_bring_and_take()
        {
            var events = new Events(new HotelEvent());
            g = Make.Map(events, new CityNights());
            g.MoveIn(Make.Room(3), 0);
            Assert.IsNull(events.Try("9.6"));
            StringAssert.Contains("Tourists +100%. Hotel takes 20% of tourist losses", Label(events, "deal"));
            StringAssert.Contains($"Tourists +80%. {Lang.Money(CityTuning.Shuttle)} a night and {Lang.Money(CityTuning.ShuttleSeat)} for each guest", Label(events, "shuttle"));
        }

        /// Hangi yol daha çok bırakır? Pay seçilmişken geceler oynanır; servis aynı turistlerin %90'ını getirir. Artıysa servis kazandırır.
        float ShuttleGain(int fame, float tables)
        {
            Game.Close();
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Set(Stat.Cash, 900000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); }; // GameRunner.HallChanged
            CasinoVenue.Furnish(g);
            var games = g.Venue.hall.items.Where(i => HouseEdge.Of(i.type) != null).ToList();
            foreach (var i in games.Skip((int)(games.Count * tables))) g.Venue.hall.items.Remove(i);
            g.Find<Shop>().Settle();
            g.Find<CityNights>().Data.hotel = CityNights.Deal;
            double loss = 0, cut = 0, fares = 0;
            const int nights = 150;
            for (int n = 0; n < nights; n++)
            {
                (g.Core.seed, g.Core.night) = (1000 + n, 20);
                g.Set(Stat.Reputation, fame, "test"); g.Set(Stat.Heat, 0, "test"); g.Set(Stat.Cash, 900000, "test");
                foreach (var w in g.Find<Staff>().All) w.loyalty = StaffTuning.MaxLevel;
                foreach (var i in g.Venue.hall.items) (i.wear, i.broken) = (0, false);
                g.SkipNight();
                int left = -g.Find<NightShift>().Sim.Guests.Where(x => x.kind == GuestType.Tourist).Sum(x => x.Net);
                loss += left;
                cut += Mathf.Max(0, left) * CityNights.CutOf;
                fares += CityNights.ShuttleBill(Mathf.RoundToInt(g.Find<NightShift>().Sim.Guests.Count(x => x.kind == GuestType.Tourist) * CityTuning.ShuttleTourists / CityTuning.DealTourists));
                g.NextDay();
            }
            float fewer = 1 - CityTuning.ShuttleTourists / CityTuning.DealTourists;
            float gain = (float)(cut - loss * fewer - fares) / nights;
            TestContext.Out.WriteLine($"ün {fame}, masaların {tables:0%}'i: turistler gecede {loss / nights:0} bırakıyor, pay {cut / nights:0}, servis {fares / nights:0}, servisin farkı {gain:0}");
            return gain;
        }

        [Test] public void Each_hotel_deal_is_better_for_some_casino()
        {
            // %40 dolu salon iki yolun tam sınırındaydı: fark dört ayrı 150 gecede -19 ile +3 arasında oynuyor. %30'da -34 ile -14 (#934).
            Assert.Less(ShuttleGain(60, .3f), 0, "küçük salonda pay kazandırır");
            Assert.Greater(ShuttleGain(100, 1), 0, "dolu ve ünlü salonda servis kazandırır");
        }
    }
}
