using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class RoomPlaceTests
    {
        Game g;
        LayoutData Hall => g.Venue.hall;
        Rooms Shop => g.Find<Rooms>();
        const RoomKind Bar = RoomKind.Bar, Toilet = RoomKind.Toilet, Vault = RoomKind.Vault;

        [TearDown] public void Close() => Game.Close();

        void Open(int tier)
        {
            g = Game.Open(new Rooms(), new Building(), new NightShift(), new VenueStats());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, 500000, "test");
            Hall.items.Clear();
        }

        void Buy(RoomKind k, float width = 0)
        {
            Assert.IsNull(Shop.WhyNot(Rooms.Def(k), width));
            Assert.IsTrue(Shop.Buy(Rooms.Def(k), width));
        }

        ItemData Put(string type, Vector2 p)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (Hall.nextId++, p.x, p.y);
            Hall.items.Add(d);
            return d;
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Bar_moves_away_from_the_table(int tier)
        {
            Open(tier);
            var h = HallPlan.Hall(Hall);
            var table = Put("hilo", tier == 1 ? new Vector2(1, -2) : h.min + new Vector2(2, 3));
            Assert.AreEqual("Close to the tables: drinks arrive faster", Rooms.PlaceHint(Bar, 3));
            Buy(Bar, 3);
            Assert.AreEqual(1, Rooms.DrinkInterval);
            var counter = Put("bar", Rooms.Area(Bar).Value.center);
            Assert.AreEqual(.94f, g.Find<NightShift>().Plan().drinkInterval, .0001f);
            counter.broken = true;
            Assert.AreEqual(1, Rooms.DrinkInterval);
            counter.broken = false;
            table.broken = true;
            Assert.IsNull(Rooms.PlaceHint(Bar, 3));
            table.broken = false;
            g.Find<Building>().Flood(Bar);
            Assert.AreEqual(1, Rooms.DrinkInterval);
            g.Find<Building>().Dry();
            var other = tier == 1 ? Toilet : Vault;
            Buy(other);
            Assert.IsTrue(Shop.Swap(Bar, other));
            Assert.IsNull(Rooms.PlaceHint(Bar, 3));
            Assert.AreEqual(1, g.Find<NightShift>().Plan().drinkInterval);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Toilet_adds_comfort_only_near_the_hall(int tier)
        {
            Open(tier);
            if (tier > 1)
            {
                Buy(RoomKind.Vip, Rooms.Sizes(RoomKind.Vip)[0]);
                Buy(Bar, Rooms.Sizes(Bar)[0]);
            }
            Assert.AreEqual("Close to the hall: happier guests", Rooms.PlaceHint(Toilet, 2));
            Buy(Toilet, 2);
            Assert.IsFalse(Rooms.PlaceActive(Toilet));
            var wc = Put("wc", Rooms.Area(Toilet).Value.center);
            Assert.IsTrue(Rooms.PlaceActive(Toilet));
            float comfort = g.Value(Mod.Comfort);
            wc.broken = true;
            Assert.IsFalse(Rooms.PlaceActive(Toilet));
            wc.broken = false;
            g.Find<Building>().Flood(Toilet);
            Assert.IsFalse(Rooms.PlaceActive(Toilet));
            g.Find<Building>().Dry();
            if (tier == 1) Buy(Bar);
            Assert.IsTrue(Shop.Swap(Toilet, tier == 1 ? Bar : RoomKind.Vip));
            Assert.IsNull(Rooms.PlaceHint(Toilet, 2));
            Assert.AreEqual(4 * tier * .06f, comfort - g.Value(Mod.Comfort), .001f);
        }

        [TestCase(2)] [TestCase(3)]
        public void Distant_vault_reduces_robbery_risk(int tier)
        {
            Open(tier);
            Buy(RoomKind.Vip, Rooms.Sizes(RoomKind.Vip)[1]);
            Buy(RoomKind.SlotHall, Rooms.Sizes(RoomKind.SlotHall)[1]);
            Buy(Bar, Rooms.Sizes(Bar)[0]);
            float width = Rooms.Sizes(Vault)[0];
            Assert.AreEqual("Far from the door: harder to rob", Rooms.PlaceHint(Vault, width));
            Buy(Vault, width);
            Assert.AreEqual(.94f, g.Value(Press.RobberyTimes), .0001f);
            g.Find<Building>().Flood(Vault);
            Assert.AreEqual(1, g.Value(Press.RobberyTimes));
            g.Find<Building>().Dry();
            Assert.IsTrue(Shop.Swap(Vault, RoomKind.Vip));
            Assert.IsNull(Rooms.PlaceHint(Vault, width));
            Assert.AreEqual(1, g.Value(Press.RobberyTimes));
        }

        [Test] public void Thresholds_include_the_boundary()
        {
            Open(2);
            Put("hilo", Vector2.zero);
            Rect At(float x) => new(x, -1, 2, 2);
            Assert.IsTrue(Zones.GoodPlace(g, Bar, At(4.5f)));
            Assert.IsFalse(Zones.GoodPlace(g, Bar, At(4.51f)));
            Assert.IsTrue(Zones.GoodPlace(g, Toilet, At(7.5f)));
            Assert.IsFalse(Zones.GoodPlace(g, Toilet, At(7.51f)));
            Assert.IsTrue(Zones.GoodPlace(g, Vault, At(3)));
            Assert.IsFalse(Zones.GoodPlace(g, Vault, At(2.99f)));
        }

        [Test] public void First_drink_arrives_sooner_without_a_waiter()
        {
            float First(float interval)
            {
                var sim = new NightSim(new NightPlan { tier = 2, seed = 9, late = 1, bar = true, drinkInterval = interval });
                float time = 0;
                sim.Drank += (_, _) => time = sim.Time;
                sim.Run(Tuning.NightLength);
                Assert.Greater(time, 0);
                return time;
            }
            Assert.Less(First(1 - Zones.PlaceBonus), First(1));
        }

        [Test] public void Empty_hall_has_no_bonus_or_vault_for_sale()
        {
            Open(1);
            Assert.IsEmpty(Rooms.Sizes(Vault));
            Assert.IsNull(Rooms.PlaceHint(Vault, 0));
            Assert.AreEqual(1, g.Find<NightShift>().Plan().drinkInterval);
            Assert.AreEqual(1, g.Value(Press.RobberyTimes));
            Assert.IsFalse(Rooms.PlaceActive(Toilet));
        }

        [Test] public void Old_front_bar_with_no_tables_keeps_its_original_interval()
        {
            Open(1);
            Hall.rooms.Add(new RoomZone { room = "Bar", x = 2.7f, z = -6.2f, w = 3.6f, d = 4, door = 2.7f });
            Put("bar", new Vector2(2.7f, -7));
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(new Rooms(), new NightShift(), new VenueStats());
            g.Load(file);
            Assert.IsNotNull(Shop.MovedNote);
            Assert.IsTrue(g.Find<NightShift>().Plan().bar);
            Assert.AreEqual(1, Rooms.DrinkInterval);
            Assert.IsNull(Rooms.PlaceHint(Bar, 0));
        }

        [Test, Explicit("Run 30 full games")]
        public void Balance_over_thirty_games()
        {
            int wins = 0, nights = 0, bar = 0, vault = 0, toilet = 0;
            long profit = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                var bot = new BotPlayer(BotPlayer.Style("balanced"), seed);
                bot.begin = game => game.PhaseChanged += () =>
                {
                    if (game.Phase != Casino.Tycoon.Phase.Night) return;
                    if (Rooms.PlaceActive(Bar)) bar++;
                    if (Rooms.PlaceActive(Vault)) vault++;
                    if (Rooms.PlaceActive(Toilet)) toilet++;
                };
                var r = bot.Play();
                Assert.IsNotEmpty(r.each);
                if (r.Finished) wins++;
                nights += r.each.Count;
                profit += r.Profit;
            }
            TestContext.WriteLine($"Finished {wins}/30, profit {profit}, nights {nights}, bar {bar}, vault {vault}, toilet {toilet}");
        }
    }
}
