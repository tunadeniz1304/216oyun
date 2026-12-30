using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Araba çekilişi (#987): bir kez sorulur, stand kutuya gelir, salonda durduğu yedi gece müşteri çeker, sonra araba gider.
    public class CarRaffleTests
    {
        Game g; CarRaffle raffle; Events events;
        bool hold;
        [SetUp] public void Hold() { hold = Sim.Hold; Sim.Hold = false; }
        [TearDown] public void Close() { Game.Close(); Sim.Hold = hold; }

        void Find() { raffle = g.Find<CarRaffle>(); events = g.Find<Events>(); }
        void Open(int tier = 3)
        {
            g = Game.Open(Game.FindSystems().ToArray()); g.NewGame(987); Find(); // sabit tohum: masaların şanslı ya da şanssız gecesi sonucu değiştirmesin
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Find<HouseWay>().Skip(); events.Data.waiting.Clear(); g.Find<FirstNight>().Again(false);
            g.Set(Stat.Cash, 100000, "test"); g.Set(Stat.Reputation, 60, "test");
        }
        LayoutData Hall => g.Venue.hall;
        static bool IsStand(ItemData d) => d.type == CarStand.Type;
        ItemData Boxed => Hall.box.SingleOrDefault(IsStand);
        ItemData Shown => Hall.items.SingleOrDefault(IsStand);
        void Place() { var d = Boxed; Hall.box.Remove(d); Hall.items.Add(d); }
        void Answer(string key) { Assert.IsTrue(events.Open(CarRaffle.Card)); events.Pick(key); events.Continue(); }
        /// Çekilişten başka kart sorulmasın, gece boş masayla da oynansın.
        void Night()
        {
            Begin();
            for (int i = 0; i < 8000 && g.Phase is Phase.Night or Phase.Closing; i++) Step();
            Assert.AreEqual(Phase.Report, g.Phase);
        }
        void Begin() { events.Data.waiting.Clear(); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); }
        /// Gece gelen başka kartlar beklemeden cevaplanır.
        void Step()
        {
            for (int i = 0; events.Card != null && i < 9; i++) { if (events.Card.result == null && !events.Card.stuck) events.Pick(events.TimeoutChoice.key); if (events.Card != null) events.Continue(); }
            g.Tick(.05f);
        }
        void NextDay() { g.Set(Stat.Heat, 0, "test"); g.NextDay(); Assert.AreEqual(Phase.Day, g.Phase); }
        void Tables(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var d = Catalog.Get("roulette").NewData(); d.id = Hall.nextId++; Hall.items.Add(d);
                g.Find<Staff>().Assign(g.Find<Staff>().ForceHire(Role.Dealer), d.id);
            }
        }
        float Demand => g.Value(Mod.Demand);

        [Test] public void The_car_draws_people_even_when_every_seat_is_taken()
        {
            Open(); Tables(1); g.Set(Stat.Reputation, 100, "test"); var shift = g.Find<NightShift>();
            var full = shift.Plan(); Assert.AreEqual(full.capacity, full.guests, "salon dolu olmalıydı");
            Answer("city"); Assert.AreEqual(full.guests, shift.Plan().guests, "araba kutudayken kimse artmaz");
            Place(); Assert.Greater(shift.Plan().guests, full.guests);
        }

        // ---------- kart ----------
        [Test] public void Only_the_casino_is_asked_and_only_once()
        {
            foreach (int tier in new[] { 1, 2 }) { Open(tier); Assert.IsFalse(events.Open(CarRaffle.Card)); Game.Close(); }
            Open(); raffle.DayStart(); CollectionAssert.DoesNotContain(events.Data.waiting, CarRaffle.Card, "ilk sabah evin tarzı sorulur");
            g.Core.night++; raffle.DayStart(); CollectionAssert.Contains(events.Data.waiting, CarRaffle.Card);
            events.Step(); Assert.AreEqual(CarRaffle.Card, events.Card.what.Id);
            CollectionAssert.AreEqual(new[] { "city", "classic", "sport", "no" }, events.Card.choices.Select(c => c.key));
            events.Pick("no"); events.Continue();
            Assert.IsFalse(raffle.Running); Assert.IsNull(Boxed); Assert.IsFalse(events.Open(CarRaffle.Card));
            g.Core.night++; events.Data.waiting.Clear(); raffle.DayStart(); Assert.IsEmpty(events.Data.waiting);
        }

        [Test] public void The_card_waits_for_the_money_and_for_a_whole_week()
        {
            Open(); g.Core.night = g.Venue.moved + 1;
            g.Set(Stat.Cash, RaffleNumbers.Ready - 1, "test"); raffle.DayStart(); Assert.IsEmpty(events.Data.waiting);
            g.Set(Stat.Cash, RaffleNumbers.Ready, "test"); g.Core.night = Tuning.Nights - RaffleNumbers.Nights + 2; raffle.DayStart(); Assert.IsEmpty(events.Data.waiting);
            g.Core.night--; raffle.DayStart(); CollectionAssert.AreEqual(new[] { CarRaffle.Card }, events.Data.waiting);
        }

        [Test] public void The_card_never_shares_a_morning()
        {
            Open(); g.Core.night++; events.Data.waiting.Add("9.6"); raffle.DayStart(); CollectionAssert.AreEqual(new[] { "9.6" }, events.Data.waiting);
        }

        [Test] public void The_card_shows_the_price_and_the_odds()
        {
            Open(); events.Open(CarRaffle.Card);
            foreach (var r in RaffleNumbers.All)
            {
                var c = events.Card.choices.Single(x => x.key == r.key);
                Assert.AreEqual(r.price, c.cost); Assert.AreEqual(RaffleNumbers.Say(r, true), c.note);
                StringAssert.Contains($"+{Mathf.RoundToInt((r.Average - 1) * 100)}%", c.note, "beklenen artış yazar (#1235)");
                if (r.chance < 1) { Assert.AreEqual(r.chance, c.chance); Assert.AreEqual(RaffleNumbers.Say(r, false), c.failNote); } else { Assert.IsNull(c.chance); Assert.IsNull(c.failNote); }
                StringAssert.DoesNotContain("$", EventView.ChoiceTip(c, false), "bedel yalnız düğmede yazar (#1167)");
            }
            Assert.AreEqual("no", events.TimeoutChoice.key, "süre dolarsa para gitmez");
            StringAssert.Contains("7 nights", events.Card.choices[0].note);
        }

        [Test] public void Dearer_cars_promise_more_and_keep_it_less_often()
        {
            for (int i = 1; i < RaffleNumbers.All.Length; i++)
            {
                var (a, b) = (RaffleNumbers.All[i - 1], RaffleNumbers.All[i]);
                Assert.Greater(b.price, a.price); Assert.Greater(b.good, a.good); Assert.Less(b.chance, a.chance); Assert.Greater(b.robbery, a.robbery);
            }
            // hiçbiri ötekilerden ucuza müşteri getirmez (#1235): beklenen her 10 puanın bedeli birbirine yakındır
            var each = RaffleNumbers.All.Select(r => r.price / ((r.Average - 1) * 10)).ToArray();
            Assert.Less(each.Max() / each.Min(), 1.1f, string.Join(", ", each));
            Assert.AreEqual(1, RaffleNumbers.All[0].chance);
        }

        // ---------- stand ----------
        [Test] public void Guests_come_only_while_the_car_stands_in_the_hall([Values("city", "classic", "sport")] string key)
        {
            Open(); float before = Demand; int cash = g.Cash; Answer(key);
            var row = RaffleNumbers.Of(key);
            Assert.AreEqual(cash - row.price, g.Cash); Assert.AreEqual((int)row.car, Boxed.variant); Assert.IsNull(Shown);
            Assert.AreEqual(before, Demand, .0001f, "kutudaki araba müşteri çekmez");
            Place(); Assert.AreEqual(before * (raffle.Data.hit ? row.good : row.poor), Demand, .0001f);
            Hall.items.Remove(Shown); Assert.AreEqual(before, Demand, .0001f);
        }

        // ---------- hırsızlar (#994) ----------
        [Test] public void The_car_draws_thieves_and_a_manned_security_room_halves_it([Values("city", "classic", "sport")] string key)
        {
            Open(); g.Core.night = 10; float extra = RaffleNumbers.Of(key).robbery;
            float Times() => g.Value(Press.RobberyTimes);
            float before = Times(), risk = RobberyEvent.Risk(g); Assert.Greater(risk, 0);
            Answer(key); Assert.AreEqual(before, Times(), .0001f, "kutudaki araba hırsız çekmez");
            g.Set(Stat.Cash, 100000, "test"); risk = RobberyEvent.Risk(g); Place();
            Assert.AreEqual(before * (1 + extra), Times(), .0001f); Assert.AreEqual(risk * (1 + extra), RobberyEvent.Risk(g), .0001f);

            var security = g.Find<SecurityRoom>();
            if (SecurityRoom.Missing(g) == SecurityRoom.NoRoom) Assert.IsNull(security.NextStep());
            if (SecurityRoom.DeskOf(g) == null) { var desk = Catalog.Get(SecurityRoom.Desk).NewData(); desk.id = Hall.nextId++; var at = Rooms.Area(RoomKind.Security).Value.center; (desk.x, desk.z) = (at.x, at.y); Hall.items.Add(desk); }
            foreach (var w in g.Find<Staff>().All.Where(w => w.Role == Role.Guard).ToArray()) g.Find<Staff>().Assign(w, 0);
            float room = Times() / (1 + extra);
            Assert.IsFalse(SecurityRoom.Manned(g), "boş oda hırsızı caydırmaz");
            Assert.IsNull(security.NextStep()); Assert.IsTrue(SecurityRoom.Manned(g));
            Assert.AreEqual(room * (1 + extra / 2), Times(), .0001f);
            Hall.items.Remove(Shown); Assert.AreEqual(room, Times(), .0001f, "araba gidince ek de biter");
        }

        [Test] public void The_card_warns_about_thieves()
        {
            Open(); events.Open(CarRaffle.Card);
            foreach (var c in events.Card.choices) Assert.AreEqual(c.key switch { "classic" => "Draws thieves", "sport" => "Draws many thieves", _ => null }, c.note?.Split(". ").Skip(1).SingleOrDefault(), c.key);
        }

        [Test] public void Nights_in_the_box_are_not_counted()
        {
            Open(); Answer("city"); Night(); Assert.AreEqual(0, raffle.Data.nights); NextDay();
            Place(); Night(); Assert.AreEqual(1, raffle.Data.nights);
        }

        [Test] public void A_thrown_away_stand_comes_back_to_the_box_with_its_car()
        {
            Open(); Answer("classic"); Place(); Hall.items.Remove(Shown); raffle.DayStart();
            Assert.AreEqual((int)RaffleCar.Classic, Boxed.variant); raffle.DayStart(); Assert.IsNotNull(Boxed, "ikinci stand gelmez");
        }

        [Test] public void The_stand_is_not_sold_and_costs_nothing()
        {
            Assert.AreEqual(0, new CarStand().Venue); var d = Catalog.Get(CarStand.Type).NewData();
            Assert.AreEqual(0, d.variant); Assert.AreEqual(0, ItemStats.Price(d)); Assert.IsNull(Catalog.Get(CarStand.Type).variants);
            foreach (RaffleCar car in System.Enum.GetValues(typeof(RaffleCar)))
            {
                d.variant = (int)car; var b = Catalog.Build(d);
                Assert.LessOrEqual(b.footS.x, 3.4f); Assert.LessOrEqual(b.footS.y, 1.9f); Assert.AreEqual(0, b.seats.Count);
            }
        }

        // ---------- hafta ----------
        [Test] public void After_seven_nights_the_car_is_gone_and_the_empty_stand_is_in_the_box([Values("city", "classic", "sport")] string key)
        {
            Open(); Answer(key); Place(); Tables(2);
            for (int i = 1; i <= RaffleNumbers.Nights; i++)
            {
                Assert.IsTrue(raffle.OnShow, "gece " + i);
                if (i == 4) // haftanın ortasında kaydet, aç, sürdür
                {
                    string json = JsonUtility.ToJson(g.ToSave()); bool hit = raffle.Data.hit;
                    Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(JsonUtility.FromJson<SaveFile>(json)); Find();
                    Assert.AreEqual(3, raffle.Data.nights); Assert.AreEqual(hit, raffle.Data.hit); Assert.AreEqual(RaffleNumbers.Of(key).car, raffle.Data.car); Assert.IsNotNull(Shown);
                }
                Night();
                if (i < RaffleNumbers.Nights) NextDay();
            }
            Assert.IsFalse(raffle.Running); Assert.AreEqual(0, Shown.variant, "araba raporda artık yok"); float after = Demand;
            string saved = JsonUtility.ToJson(g.ToSave());
            NextDay(); Assert.IsNull(Shown); Assert.AreEqual(0, Boxed.variant);
            Assert.IsFalse(events.Open(CarRaffle.Card)); Place(); raffle.DayStart(); Assert.IsNotNull(Shown, "boş stand süs olarak kalabilir");
            StringAssert.Contains(CarStand.Type, saved);
        }

        [Test] public void The_report_says_what_the_car_brought_in()
        {
            Open(); Answer("sport"); raffle.Data.hit = true; Place(); Tables(10); g.Set(Stat.Reputation, 20, "test"); Night();
            var line = g.Report.good.Where(x => x.StartsWith("The car brought in")).ToArray();
            Assert.LessOrEqual(line.Length, 1);
            Assert.Greater(g.Report.FromGuests, 0); { Assert.AreEqual(1, line.Length, string.Join("|", g.Report.good)); Assert.Less(raffle.Tonight.Value, g.Report.FromGuests); StringAssert.EndsWith(Lang.Money(raffle.Tonight.Value) + ".", line[0]); }
            NextDay(); Hall.items.Remove(Shown); Night(); Assert.IsFalse(g.Report.good.Exists(x => x.Contains("The car")), "araba salonda değilse satır yok");
        }

        [Test] public void Old_saves_and_other_venues_are_not_disturbed()
        {
            Open(); var old = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); old.systems.RemoveAll(s => s.id == raffle.Id);
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(old); Find();
            Assert.IsFalse(raffle.Running); Assert.IsTrue(raffle.CanAsk); Night(); Assert.AreEqual(0, raffle.Data.nights);
        }

        [Test] public void The_hall_goes_dark_only_for_the_short_moment()
        {
            Open(); Answer("city"); Place(); raffle.Data.nights = RaffleNumbers.Nights - 1; Begin();
            float dark = 0, first = -1; bool gone = false;
            for (int i = 0; i < 4000 && g.Phase == Phase.Night; i++)
            {
                Step();
                if (CarRaffle.Dim <= 0) continue;
                if (first < 0) first = g.Clock; dark += .05f; gone |= Shown.variant == 0;
            }
            Assert.GreaterOrEqual(first, RaffleNumbers.DrawAt); Assert.That(dark, Is.InRange(3, 6)); Assert.IsTrue(gone, "araba karanlıkta gider"); Assert.AreEqual(0, CarRaffle.Dim);
        }
    }
}
