using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// 5.3 kartının erken kapatması soygunu silemez; otel bodrumunda 2.8 ve 7.2 sokaktan söz etmez, 2.6'nın misafiri komşuya benzemez (#642).
    public class HotelCardsTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police;

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        // ---------- 5.3 ve soygun ----------
        const int Cash = 90000;
        void Night(int tier = 3)
        {
            events = new Events(new RumourEvent(), new RaidEvent(), new RobberyEvent()); police = new Police();
            g = Make.Map(events, police, new Staff(), new EarlyClose()); g.Core.seed = 7; g.MoveIn(Make.Room(tier), 0); g.Core.night = 10;
            g.Set(Stat.Cash, Cash, "test"); g.Set(Stat.Heat, 60, "test"); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1);
        }
        Choice Close => events.Card.choices.Single(c => c.key == "close");
        int Robbed => -(int)g.Core.today.lines.Where(l => l.stat == Stat.Cash && l.why == "Robbery").Sum(l => l.amount);
        /// Soyguncuya kimse yetişmez.
        void LetHimGo() { for (int i = 0; i < 400 && events.Lives.Count > 0 && g.Phase == Phase.Night; i++) g.Tick(.1f); }

        [Test] public void A_robbery_shuts_close_early_on_the_rumour_card([Values] bool cardFirst)
        {
            Night();
            if (cardFirst) { Assert.IsNull(events.Try("5.3")); Assert.IsNull(Close.why); Assert.IsNull(events.Try("4.3")); }
            else { Assert.IsNull(events.Try("4.3")); Assert.IsNull(events.Try("5.3")); }
            Assert.AreEqual("Stop the robber first", Close.why); Assert.AreEqual(g.Find<EarlyClose>().WhyNot(), Close.why);
            Assert.IsNull(events.Card.choices.Single(c => c.key == "pay").why); Assert.IsNull(events.Card.choices.Single(c => c.key == "risk").why); Assert.IsFalse(events.Card.stuck);

            events.Pick("close");
            Assert.AreEqual(Phase.Night, g.Phase); Assert.IsNull(events.Card.result); Assert.AreEqual(1, events.Lives.Count);
            events.Pick("risk"); events.Continue(); police.Rumour(0); LetHimGo();
            Assert.AreEqual((int)(Cash * PoliceNumbers.RobberyShare), Robbed); Assert.AreEqual(Cash - Robbed, g.Cash);
        }

        [Test] public void Without_trouble_the_card_still_closes()
        {
            Night(); Assert.IsNull(events.Try("5.3")); Assert.IsNull(Close.why); events.Pick("close");
            Assert.AreEqual(Phase.Report, g.Phase); Assert.IsTrue(g.ClosedEarly); Assert.AreEqual(Cash, g.Cash);
        }

        [Test] public void After_the_robbery_it_opens_again()
        {
            Night(); Assert.IsNull(events.Try("4.3")); LetHimGo(); Assert.Greater(Robbed, 0);
            Assert.IsNull(events.Try("5.3")); Assert.IsNull(Close.why);
        }

        /// Kart açılınca açık olan düğme, seçildiği an kapalıysa geceyi kapatmaz ve nedenini söyler.
        [Test] public void Choosing_asks_again()
        {
            Night(); police.Rumour(0); Assert.IsNull(events.Try("5.3")); police.Rumour(0); Assert.IsNull(Close.why);
            while (g.Clock < Tuning.EarlyUntil) g.Tick(.5f);
            Assert.IsNull(Close.why, "düğme eski hâlinde"); events.Pick("close");
            Assert.AreEqual(Phase.Night, g.Phase); Assert.IsNull(events.Card.result); Assert.AreEqual("The doors stay open. Too late for tonight.", events.Card.line);
            Assert.IsNotNull(Close.why); events.Pick("risk"); Assert.AreEqual(EventTexts.Get("5.3").Option("risk").result, events.Card.result);
        }

        // ---------- otel bodrumu ----------
        static readonly string[] Outside = { "street", "pavement", "sidewalk", "window", "walk past", "outside", "upstairs", "{" };
        static void Indoors(string text) { foreach (var word in Outside) StringAssert.DoesNotContain(word, text.ToLowerInvariant(), text); }

        void Building(int tier, int seed, GameEvent card)
        {
            Game.Close(); Sim.Hold = false; events = new Events(card); g = Make.Map(events, new Building(), new Renovation(), new Staff(), new Debt()); g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0); g.Core.night = 10; g.Set(Stat.Cash, 200000, "test"); g.Set(Stat.Reputation, 50, "test");
        }

        [Test] public void The_landlord_speaks_from_inside_the_hotel([Values("accept", "haggle", "buy")] string answer)
        {
            var results = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 20; seed++)
                for (int times = 0; times < 3; times++)
                {
                    Building(3, seed, new RentEvent()); events.Data.seen.Add(new Events.Seen { id = "2.8", times = times });
                    Assert.IsNull(events.Try("2.8")); Indoors(events.Card.line); StringAssert.EndsWith("I want 20% more.", events.Card.line);
                    foreach (var c in events.Card.choices) Indoors(c.label);
                    events.Pick(answer); Indoors(events.Card.result); results.Add(events.Card.result);
                }
            Assert.AreEqual(answer == "accept" ? 1 : 2, results.Count, "tutan ve tutmayan cevap");
        }

        [Test] public void Rizas_men_fight_inside_the_hotel([Values("pay", "wait", "bouncer")] string answer)
        {
            for (int times = 0; times < 3; times++)
            {
                Building(3, 7, new RizaEvent()); g.Find<Staff>().ForceHire(Role.Guard); Assert.IsTrue(g.Find<Debt>().Borrow(Lender.Shark, 1000));
                events.Data.seen.Add(new Events.Seen { id = "7.2", times = times }); g.Find<Debt>().Data.shark.grace = false;
                Assert.IsNull(events.Try("7.2")); Indoors(events.Card.line); foreach (var c in events.Card.choices) Indoors(c.label);
                events.Pick(answer); Indoors(events.Card.result);
            }
        }

        /// 1. ve 2. mekânın sözleri değişmedi.
        [Test] public void Other_venues_keep_their_street()
        {
            Building(2, 7, new RentEvent()); Assert.IsNull(events.Try("2.8")); StringAssert.StartsWith(EventTexts.Get("2.8").intros[0], events.Card.line);
            Building(2, 7, new RizaEvent()); g.Find<Staff>().ForceHire(Role.Guard); g.Find<Debt>().Borrow(Lender.Shark, 1000); g.Find<Debt>().Data.shark.grace = false;
            Assert.IsNull(events.Try("7.2")); events.Pick("bouncer"); StringAssert.Contains("pavement", events.Card.result);
        }

        [Test] public void The_hotel_guest_has_a_face_of_their_own()
        {
            Look Face(int tier) { var noise = new NoiseEvent(); Building(tier, 7, noise); return noise.MakeFace(); }
            Look one = Face(1), two = Face(2), hotel = Face(3);
            Assert.AreEqual(EventFaces.Of(Speaker.Neighbour).Key, one.Key); Assert.AreEqual(one.Key, two.Key); Assert.AreEqual(hotel.Key, Face(3).Key, "hep aynı yüz");
            Assert.AreNotEqual(one.hair, hotel.hair); Assert.AreNotEqual(one.style, hotel.style); Assert.AreNotEqual(one.top, hotel.top); Assert.AreNotEqual(one.bottom, hotel.bottom); Assert.AreNotEqual(one.glasses, hotel.glasses);
            Assert.AreEqual(Build.None, hotel.build);
            foreach (Speaker s in System.Enum.GetValues(typeof(Speaker))) Assert.AreNotEqual(EventFaces.Of(s).Key, hotel.Key, s.ToString());
        }
    }
}
