using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Gece kartlarının kendi yuvası, şartları ve olayların dünyayla tutarlılığı (#1365).
    public class EventSlotsTests
    {
        Game g;
        Events events;
        [TearDown] public void Down() { Rain.Force = null; Game.Close(); Sim.Hold = false; }

        void Open(int tier, int night = 20, int cash = 100000)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(5);
            if (tier == 1) g.MoveIn(VenueDefs.Of(1).Make(), 0); else Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Core.night = night;
            g.Set(Stat.Cash, cash, "test");
            events = g.Find<Events>();
        }
        ItemData Put(string type, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (g.Venue.hall.nextId++, x, z);
            g.Venue.hall.items.Add(d);
            if (Staff.NeedsDealer(d)) g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), d.id);
            return d;
        }
        CardEvent Card(string id) => (CardEvent)events.Find(id);

        // ---------- yuva ----------
        static readonly Type[] always = { typeof(CommissionerEvent), typeof(ReporterEvent) };
        /// Tek kart o olsa da gecenin yuvası açılır. Eskiden gündüz "müşteri yok" denip hiç ayrılmıyordu.
        [Test] public void A_night_card_opens_its_own_slot([ValueSource(nameof(always))] Type type)
        {
            int slots = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var card = (CardEvent)Activator.CreateInstance(type);
                events = new Events(card);
                g = Make.Map(events);
                g.MoveIn(Make.Room(2), 0);
                g.Core.seed = seed;
                g.Core.night = 10;
                Assert.IsFalse(card.CanHappen(), "gündüz salonda müşteri yok");
                events.DayStart();
                slots += events.Data.nightCards;
                Assert.IsEmpty(events.Data.waiting);
                Game.Close();
            }
            Assert.Greater(slots, 0);
        }

        [Test] public void By_day_a_night_card_asks_only_what_is_already_known()
        {
            Open(2);
            g.Find<Staff>().Data.workers.Clear();
            Assert.IsFalse(Card("3.4").MayHappen(), "fedai yok");
            g.Find<Staff>().ForceHire(Role.Guard);
            Assert.IsTrue(Card("3.4").MayHappen());
            Assert.IsTrue(Card("2.6").MayHappen());
            Assert.IsTrue(Card("6.8").MayHappen());
            Assert.IsFalse(Card("13.3").MayHappen(), "kasa dolu");
            g.Set(Stat.Cash, 100, "test");
            Assert.IsTrue(Card("13.3").MayHappen());
            Assert.IsFalse(Card("6.8").MayHappen(), "karşılığı yok");
            foreach (var id in new[] { "2.6", "3.4", "5.1", "6.8", "9.2", "13.3" }) Assert.IsFalse(Card(id).CanHappen(), id + " gündüz açılmaz");
        }

        // ---------- ikili ikilemler ----------
        [Test] public void Two_crises_need_a_vip_table_and_the_thief_a_cash_desk()
        {
            Open(2);
            g.Venue.hall.items.RemoveAll(d => d.type == "cashier");
            Assert.IsFalse(Card("12.1").MayHappen(), "VIP odası yok");
            Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(RoomKind.Vip)));
            Assert.IsFalse(Card("12.1").MayHappen(), "odada masa yok");
            var c = Rooms.Area(RoomKind.Vip).Value.center;
            Put("blackjack", c.x, c.y);
            Assert.IsTrue(Card("12.1").MayHappen());

            Assert.IsFalse(Card("12.2").MayHappen(), "kasa bankosu yok");
            Put("cashier");
            Assert.IsTrue(Card("12.2").MayHappen());
            Assert.IsFalse(Card("12.1").CanHappen() || Card("12.2").CanHappen(), "gündüz gelmez");
        }

        // ---------- denizci ----------
        [Test] public void The_sailor_may_come_on_later_rainy_nights_while_his_help_still_fits()
        {
            Open(1);
            Rain.Force = Sky.Rain;
            foreach (int night in new[] { 4, 15, 30, StoryArcTuning.SailorLastNight }) { g.Core.night = night; Assert.IsTrue(Card("13.1").MayHappen(), night + ". gece"); }
            g.Core.night = StoryArcTuning.SailorLastNight + 1;
            Assert.IsFalse(Card("13.1").MayHappen());
            Assert.Less(StoryArcTuning.SailorLastNight + StoryArcTuning.SailorDelayNights, Tuning.Nights, "iyiliği oyun bitmeden döner");
            g.Core.night = 15;
            Rain.Force = Sky.Clear;
            Assert.IsFalse(Card("13.1").MayHappen(), "yağmur yok");
        }

        // ---------- rakipler ----------
        [Test] public void A_boss_who_lost_his_building_does_not_speak_for_the_pact()
        {
            Open(3);
            var rivals = g.Find<Rivals>();
            string palace = EventTexts.Name(Speaker.PalaceBoss);
            Assert.IsNull(events.Try("8.9"));
            Assert.AreEqual(palace, events.Card.what.SpeakerName, "en çok kazanan o");
            events.Pick("weather"); events.Continue();

            rivals.Of(District.Coast).gone = true;
            Assert.IsNull(events.Try("8.9"));
            Assert.AreNotEqual(palace, events.Card.what.SpeakerName);
            Assert.IsFalse(rivals.Gone(Rivals.DistrictOf(rivals.Active.OrderByDescending(r => r.Week).First().key)));
            events.Pick("weather"); events.Continue();

            rivals.Of(District.Market).gone = true;
            Assert.IsNotNull(events.Try("8.9"), "tek rakip ortaklık kuramaz");
        }

        // ---------- alınacak oda ----------
        [Test] public void An_optional_room_on_sale_is_still_something_to_buy()
        {
            Open(3, cash: 500000);
            var rooms = g.Find<Rooms>();
            g.Find<Renovation>().DoAll();
            rooms.OpenAll();
            Assert.IsTrue(rooms.BuyWider());
            Assert.IsTrue(rooms.Buy(Parcel.Deeper)); Assert.IsTrue(rooms.Buy(Parcel.Yard));
            rooms.OpenAll();
            while (rooms.RaiseAll()) { }
            Assert.IsTrue(LateGoals.NothingLeftToBuy(g));
            Assert.IsTrue(g.Venue.hall.works.Remove(nameof(RoomKind.Restaurant)), "lokanta üst kattadır, kaydı works içinde");
            Assert.AreEqual(0, Rooms.Left, "hedefe girmez");
            Assert.IsTrue(Rooms.AnyForSale);
            Assert.IsFalse(LateGoals.NothingLeftToBuy(g));
        }

        // ---------- ilk misafir ----------
        [Test] public void The_first_guest_of_the_game_is_remembered_by_the_real_name([Values(1, 7, 42, 942)] int seed)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(seed);
            g.MoveIn(VenueDefs.Of(1).Make(), 0);
            Put("hilo");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var guests = g.Find<Guests>();
            g.Tick(5);
            string name = guests.NameOf(1);
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreEqual(name, guests.FirstNightName(1));
            g.NextDay();
            Assert.AreEqual(name, guests.FirstNightName(1));
        }
    }
}
