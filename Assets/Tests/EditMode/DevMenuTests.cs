using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class DevMenuTests
    {
        DevMenu menu;
        VisualElement root;
        VisualElement Panel => root.Q(className: "he-dev");
        World oldWorld;
        Crowd oldCrowd;
        StoryUI oldStory;
        bool demo, oldMenu;
        UnityEngine.Random.State random;
        (string hint, string solved, string missed) robbery;

        static EventText Robbery => EventTexts.Get("4.3");

        [SetUp]
        public void SetUp()
        {
            (oldWorld, oldCrowd, oldStory) = (World.I, Crowd.I, StoryUI.I);
            World.I = null;
            Crowd.I = null;
            StoryUI.I = null;
            (demo, oldMenu, random) = (Demo.On, GameMode.OldMenu, UnityEngine.Random.state);
            Demo.On = GameMode.OldMenu = false;
            robbery = (Robbery.hint, Robbery.solved, Robbery.missed);
            menu = new GameObject("F1").AddComponent<DevMenu>();
            root = new VisualElement();
            menu.Attach(root);
            Make.Day();
            menu.Toggle();
        }

        [TearDown]
        public void TearDown()
        {
            Game.Close();
            (Robbery.hint, Robbery.solved, Robbery.missed) = robbery; // açılan soygun ortak yazıyı doldurur
            Sim.Hold = false;
            Object.DestroyImmediate(menu.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldStory);
            (Demo.On, GameMode.OldMenu, UnityEngine.Random.state) = (demo, oldMenu, random);
        }

        void Press(string text, VisualElement parent = null)
        {
            var b = (parent ?? Panel).Query(className: "btn").ToList().FirstOrDefault(x => x.Q<Label>()?.text == text);
            Assert.That(b?.userData, Is.InstanceOf<Action>(), text);
            ((Action)b.userData)();
        }

        [Test]
        public void Toggle_remembers_tab_and_limits_title_screen()
        {
            Press("Live Triggers");
            menu.Toggle();
            Assert.IsNull(Panel);
            menu.Toggle();
            Assert.AreEqual("Live", Panel.Q(className: "dev-on").name);
            menu.Toggle();
            Game.Close();
            menu.Toggle();
            Assert.AreEqual(1, Panel.Query(className: "dev-tab").ToList().Count);
            Assert.AreEqual("Systems", Panel.Q(className: "dev-on").name);
        }

        [Test]
        public void Rows_follow_registries_and_filter_by_title_or_id()
        {
            Press("Venues & Nights");
            Assert.AreEqual(VenueDefs.All.Length, Panel.Query(className: "dev-venue").ToList().Count);
            Press("Stats & Money");
            Assert.AreEqual(Catalog.All.Count, Panel.Query(className: "dev-item").ToList().Count);
            Press("Events & Rooms");
            Assert.AreEqual(RoomDefs.All.Count(r => r.kind != RoomKind.Hall), Panel.Query(className: "dev-room").ToList().Count);
            var rows = Panel.Query(className: "dev-event").ToList();
            CollectionAssert.AreEqual(EventTexts.All.Select(t => $"{t.id} {t.title}"), rows.Select(r => r.Q<Label>().text));
            foreach (var q in new[] { "5.1", "HAYDAR", "" })
            {
                menu.Filter(q);
                foreach (var row in rows)
                    Assert.AreEqual(row.Q<Label>().text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0,
                        row.style.display.value != DisplayStyle.None);
            }
        }

        [Test]
        public void Cash_and_night_presets_work_in_both_directions()
        {
            Press("Stats & Money");
            menu.Toggle();
            var g = Make.Day(new CareerBook(), new Probe());
            menu.Toggle();
            Press("Set $0");
            Assert.AreEqual(0, g.Cash);
            Press("+$1K"); Press("+$10K"); Press("+$50K");
            Assert.AreEqual(61000, g.Cash);
            Press("Set -$500");
            Assert.AreEqual(-500, g.Cash);
            Press("Venues & Nights");
            Press("Last Call");
            Assert.IsTrue(g.Find<CareerBook>().LastNight);
            foreach (int n in new[] { 1, 15, 30, 59, 60, 1 })
            {
                Press($"Night {n}");
                Assert.AreEqual(n, g.Night);
                Assert.AreEqual(n, g.Core.today.night);
                Assert.AreEqual(n, g.Core.startedDay);
                Assert.IsFalse(g.Find<CareerBook>().LastNight);
            }
            Assert.AreEqual(1, g.Find<Probe>().Data.days);
            Assert.AreEqual(0, g.Find<Probe>().Data.nights);
        }

        [Test]
        public void Closing_a_finished_room_keeps_its_equipment_in_storage()
        {
            Press("Events & Rooms");
            menu.Toggle();
            var g = Make.Day(new Rooms(), new Wear());
            menu.Toggle();
            VisualElement Toilet() => Panel.Query(className: "dev-room").ToList()
                .Single(r => r.Q<Label>().text == Rooms.Def(RoomKind.Toilet).name);
            Press("Open", Toilet());
            var hall = g.Venue.hall;
            hall.rooms.Single().opens = g.Night + 1;
            var wc = Catalog.Get("wc").NewData();
            var center = Rooms.Area(RoomKind.Toilet).Value.center;
            (wc.x, wc.z, wc.id) = (center.x, center.y, hall.nextId++);
            hall.items.Add(wc);
            Assert.IsTrue(Rooms.Unfinished(RoomKind.Toilet));
            Press("Stats & Money");
            Press("Finish building");
            Assert.IsTrue(Rooms.Ready(RoomKind.Toilet));
            Press("Break all");
            Assert.IsTrue(Wear.IsBroken(wc));
            Press("Repair all");
            Assert.IsFalse(Wear.IsBroken(wc));
            Press("Events & Rooms");
            Assert.IsFalse(g.Find<Rooms>().Sell(RoomKind.Toilet));
            Press("Close", Toilet());
            Assert.IsFalse(Rooms.Has(RoomKind.Toilet));
            Assert.Contains(wc, hall.box);
            Assert.IsEmpty(hall.items);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Ready_furnishes_and_staffs_the_selected_venue(int tier)
        {
            Press("Venues & Nights");
            menu.Toggle();
            var world = World.I = menu.gameObject.AddComponent<World>();
            Crowd.I = menu.gameObject.AddComponent<Crowd>();
            StoryUI.I = menu.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            var g = Game.Open(Game.FindSystems());
            g.NewGame(338);
            g.PhaseChanged += () =>
            {
                if (g.Phase == Phase.Day && world.data != g.Venue.hall)
                {
                    world.Apply(g.Venue.hall, false);
                    world.ClearUndo();
                }
            };
            world.Changed += () => { if (g.Venue?.hall == world.data) g.Find<Shop>().Settle(); };
            menu.Toggle();
            Press("Ready", Panel.Query(className: "dev-venue").ToList().Single(r => r.Q<Label>().text == VenueDefs.Of(tier).name));
            Assert.AreEqual(tier, g.Venue.tier);
            Assert.IsTrue(Rooms.Ready(RoomKind.Toilet));
            var staff = g.Find<Staff>();
            Assert.IsTrue(staff.Has(Role.Guard));
            Assert.IsTrue(staff.Has(Role.Dealer));
            Assert.IsTrue(world.data.items.Exists(d => HouseEdge.NeedsDealer(d.type) && staff.HasDealers(d)));
            if (tier != 3) return;
            World.I = null;
            Crowd.I = null;
            Press("Live Triggers");
            Press("Call whale");
            Assert.IsNotNull(g.Find<Whales>().Here, g.WhyClosed());
        }

        // ---------- Esc ve personel (#1242) ----------
        [Test]
        public void Escape_leaves_the_search_first_and_then_closes()
        {
            Assert.IsTrue(DevMenu.On);
            menu.Escape(true);
            Assert.IsNotNull(Panel);
            menu.Escape(false);
            Assert.IsNull(Panel);
            Assert.IsFalse(DevMenu.On);
        }

        VisualElement Venue(int tier) => Panel.Query(className: "dev-venue").ToList().Single(r => r.Q<Label>().text == VenueDefs.Of(tier).name);
        /// Kulüpte, üç kişilik kadroyla ve bir masayla.
        Game InTheClub()
        {
            Press("Venues & Nights");
            menu.Toggle();
            var g = Game.Open(Game.FindSystems());
            g.NewGame(1242);
            menu.Toggle();
            Press("Empty", Venue(1));
            Press("Empty", Venue(2));
            Assert.AreEqual(2, g.Venue.tier);
            var staff = g.Find<Staff>();
            staff.ForceHire(Role.Dealer); staff.ForceHire(Role.Guard);
            var d = Catalog.Get("hilo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            return g;
        }

        [Test]
        public void Going_back_to_a_smaller_venue_keeps_the_staff()
        {
            var g = InTheClub();
            var names = g.Find<Staff>().All.Select(w => w.name).ToList();
            Press("Empty", Venue(1));
            Assert.AreEqual(1, g.Venue.tier);
            CollectionAssert.IsSubsetOf(names, g.Find<Staff>().All.Select(w => w.name).ToList());
            Assert.IsFalse(g.Core.past.Exists(v => v.tier == 1));
        }

        [Test]
        public void The_venue_you_are_in_stays_until_you_reset_it()
        {
            var g = InTheClub();
            var hall = g.Venue.hall; int people = g.Find<Staff>().All.Count, items = hall.items.Count;
            Press("Empty", Venue(2));
            Assert.AreSame(hall, g.Venue.hall);
            Assert.AreEqual((people, items), (g.Find<Staff>().All.Count, hall.items.Count));
            Press("Reset this venue");
            Assert.AreEqual(2, g.Venue.tier);
            Assert.AreNotSame(hall, g.Venue.hall);
            Assert.IsFalse(g.Find<Staff>().Has(Role.Guard));
            Assert.IsFalse(g.Core.past.Exists(v => v.tier == 2));
        }

        [Test]
        public void Live_and_selected_events_take_effect()
        {
            Press("Live Triggers");
            menu.Toggle();
            var events = new Events(new RaidEvent(), new RobberyEvent(), new CommissionerEvent());
            var g = Make.Day(events, new Police());
            menu.Toggle();
            Press("Robbery now");
            Assert.IsTrue(events.Lives.Any(e => e.what is RobberyEvent));
            menu.Toggle();
            Press("Events & Rooms");
            var card = EventTexts.All.Single(e => e.id == "5.1");
            Press($"{card.id} {card.title}");
            Assert.IsInstanceOf<CommissionerEvent>(events.Card.what);
            events.Pick("refuse");
            events.Continue();
            menu.Toggle();
            Press("Live Triggers");
            Press("Raid now");
            Assert.IsTrue(g.Find<Police>().Raiding);
            Assert.IsInstanceOf<RaidEvent>(events.Card.what);
        }
    }
}
