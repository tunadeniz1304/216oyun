using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kumarhaneye özel 3. mekân Poker masası (#611): katalog, komisyon kuralları, krupiye, misafir tercihleri, VIP/balina ve F1 denemesi.
    public class PokerTableTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            if (world || crowd) { World.I = oldWorld; Crowd.I = oldCrowd; world = null; crowd = null; }
        }

        void SetupWorld()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
        }

        Game OpenCasino(bool withWorld = false)
        {
            if (withWorld) SetupWorld();
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Core.seed = 611;
            g.Set(Stat.Cash, 60000, "test");
            if (withWorld)
            {
                world.Apply(g.Venue.hall, false);
                world.ClearUndo();
                world.Changed += () => { if (Game.I == g) { g.Venue.hall = world.data; g.Find<Shop>().Settle(); } };
            }
            return g;
        }

        static ItemData Poker(int? rule = null)
        {
            var d = Catalog.Get("poker").NewData();
            if (rule is { } r) HouseEdge.SetRule(d, r);
            return d;
        }

        // ---------- katalog ve 3. mekân kilidi ----------
        [Test] public void Poker_opens_at_the_casino_with_its_price_and_map_listing()
        {
            var def = Catalog.Get("poker");
            Assert.IsNotNull(def);

            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsTrue(GameMode.Locked(def), "1. mekânda kilitli");

            Assert.IsNull(g.Find<Moving>().Jump(2));
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsTrue(GameMode.Locked(def), "2. mekânda kilitli");

            Assert.IsNull(g.Find<Moving>().Jump(3));
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def), "3. mekânda açık");

            var d = def.NewData();
            Assert.AreEqual(4000, ItemStats.Price(d));
            Assert.AreEqual(4000, Economy.Price(d));
            Assert.AreEqual(0, ItemStats.Nightly(d));
            Assert.IsFalse(ItemStats.Breaks("poker"));
            Assert.AreEqual(7, ItemStats.Value(d, Mod.Appeal));
            CollectionAssert.Contains(VenueDefs.Of(3).games, "poker");
        }

        [Test] public void Old_modes_keep_the_old_poker_table_price_seats_and_rules()
        {
            GameMode.OldMenu = true;
            Assert.IsFalse(GameMode.HouseEdge);
            var def = Catalog.Get("poker");
            var d = def.NewData();
            Assert.AreEqual(600, Economy.Price(d));
            Assert.AreEqual(-1, d.seats);
            Assert.IsTrue(Economy.IsGame(d));
            Assert.AreEqual(-9f, Economy.Play("poker", 100f, .09f), 1e-4f);
            Assert.AreEqual(3, Economy.Chapter(def));
            Lang.English = false;
            Assert.AreEqual("Poker Masası", Lang.T(def.name));
        }

        // ---------- komisyon kuralları ve EdgePanel ----------
        [Test] public void Rake_rules_are_editable_in_EdgePanel_and_saved()
        {
            OpenCasino();
            var info = HouseEdge.Of("poker");
            Assert.IsNotNull(info);
            Assert.IsFalse(info.machine);
            Assert.AreEqual("Poker", info.name);
            Assert.AreEqual(3, info.rules.Length);
            Assert.AreEqual(("Low rake", .03f), (info.rules[0].name, info.rules[0].edge));
            Assert.AreEqual(("Standard rake", .05f), (info.rules[1].name, info.rules[1].edge));
            Assert.AreEqual(("High rake", .08f), (info.rules[2].name, info.rules[2].edge));

            var d = Poker();
            Assert.AreEqual(1, HouseEdge.RuleOf(d), "varsayılan kural Standard rake");
            Assert.AreEqual(.05f, HouseEdge.Edge(d), 1e-5f);
            StringAssert.Contains("Everyone is fine with this", EdgePanel.Say(Poker(0), 3));
            StringAssert.Contains("Too much for tourists.", EdgePanel.Say(Poker(1), 3));
            StringAssert.Contains("Too much for shopkeepers, tourists and night shift.", EdgePanel.Say(Poker(2), 3));

            var panel = new VisualElement();
            g.Find<EdgePanel>().ItemPanel(d, panel);
            var buttons = panel.Query(className: "edge-rule").ToList();
            Assert.AreEqual(3, buttons.Count);
            Assert.IsTrue(buttons[1].ClassListContains("on"));

            HouseEdge.SetRule(d, 2);
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
            var loaded = g.Venue.hall.items.Single(i => i.type == "poker");
            Assert.AreEqual(2, HouseEdge.RuleOf(loaded));
            Assert.AreEqual(.08f, HouseEdge.Edge(loaded), 1e-5f);
        }

        // ---------- krupiye ataması ve gece geliri ----------
        [Test] public void Poker_needs_a_dealer_and_earns_revenue_in_night_report()
        {
            OpenCasino();
            var staff = g.Find<Staff>();
            var d = Poker(1);
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);

            Assert.IsTrue(HouseEdge.NeedsDealer("poker"));
            Assert.IsTrue(Staff.NeedsDealer(d));
            Assert.AreEqual("No dealer", g.OutOfUse(d));

            var dealer = staff.All.FirstOrDefault(w => w.Role == Role.Dealer) ?? staff.ForceHire(Role.Dealer);
            dealer.skill = 5;
            staff.Assign(dealer, d.id);
            Assert.IsNull(g.OutOfUse(d));
            Assert.AreEqual(5, g.DealerSkill(d));

            g.SkipNight();
            var table = g.Find<NightShift>().Sim.Plan.tables.Single(t => t.id == d.id);
            Assert.Greater(table.hands, 0);
            var sheet = new ReportSheet(g.Report);
            Assert.IsTrue(sheet.income.Any(r => r.name == "Poker" && r.amount != 0), "raporda Poker gelir satırı");

            // yetenekli krupiye daha fazla el ve kazanç üretir
            (float take, float hands) Run(int skill)
            {
                int take = 0, hands = 0;
                for (int seed = 0; seed < 400; seed++)
                {
                    var t = new GameTable { id = 1, type = "poker", edge = .05f, seats = 6, skill = skill };
                    var sim = new NightSim(new NightPlan { seed = seed, guests = 10, tier = 3, trust = 60, tables = new List<GameTable> { t } });
                    for (float time = 0; time < 80; time += 1) sim.Run(1);
                    sim.Close();
                    take += t.take;
                    hands += t.hands;
                }
                return (take / 400f, hands / 400f);
            }
            var low = Run(1);
            var best = Run(5);
            Assert.Greater(best.hands, low.hands * 1.08f);
            Assert.Greater(best.take, low.take);
        }

        // ---------- misafir tercihleri, VIP ve balina ----------
        [Test] public void Guest_preferences_and_whales_react_to_poker_rake()
        {
            float TouristMood(float edge)
            {
                float sum = 0;
                int count = 0;
                for (int seed = 0; seed < 30; seed++)
                {
                    var t = new GameTable { id = 1, type = "poker", edge = edge, seats = 8, skill = 3 };
                    var sim = new NightSim(new NightPlan { seed = seed, guests = 10, tier = 3, trust = 60, tables = new List<GameTable> { t } });
                    for (float time = 0; time < 80; time += .5f) sim.Run(.5f);
                    sim.Close();
                    foreach (var guest in sim.Guests)
                        if (guest.kind == GuestType.Tourist) { sum += guest.mood; count++; }
                }
                return sum / count;
            }
            Assert.Greater(TouristMood(.03f), TouristMood(.08f) + 6f, "yüksek komisyon turist keyfini düşürür");

            OpenCasino();
            var rooms = g.Find<Rooms>();
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Vip)));
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.SlotHall)));
            Assert.IsNull(Rooms.WhyNotHere("poker", Rooms.Area(RoomKind.Vip).Value.center), "VIP odaya konur");
            Assert.AreEqual("Only machines go in the slot hall", Rooms.WhyNotHere("poker", Rooms.Area(RoomKind.SlotHall).Value.center));

            Assert.IsTrue(Whales.Likes(new GameTable { type = "poker", vip = true, edge = .03f }));
            Assert.IsFalse(Whales.Likes(new GameTable { type = "poker", vip = true, edge = .05f }), "balina yalnız Low rake'e oturur (#641)");
            Assert.IsFalse(Whales.Likes(new GameTable { type = "poker", vip = true, edge = .08f }));
        }

        // ---------- gerçek salon, koltuklar ve F1 denemesi ----------
        [Test] public void Poker_table_places_in_world_with_reachable_seats_and_dev_menu_helper()
        {
            OpenCasino(withWorld: true);
            Assert.IsNull(g.Find<ItemShop>().TryPoker());

            var placed = world.items.Values.Single(p => p.data.type == "poker");
            Assert.AreEqual((2, 3), (placed.data.colA, placed.data.colB), "kumarhane renginde gelir");
            Assert.AreEqual(FixedSize.AllSeats, placed.data.seats);
            Assert.AreEqual(placed.built.maxSeats, placed.seats.Count(s => s.spec.kind == SeatKind.Table));
            Assert.AreEqual(1, placed.seats.Count(s => s.spec.kind == SeatKind.Dealer));
            foreach (var s in placed.seats) Assert.IsTrue(Agent.Reachable(s), $"{s.spec.kind} ulaşılır");
            Assert.IsNotNull(g.Find<Staff>().DealerOf(placed.data.id));
            Assert.IsNull(g.WhyClosed());
        }
    }
}
