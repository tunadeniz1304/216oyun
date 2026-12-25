using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #638: tamir uyarısı, bakımlı eşyanın küçük arıza payı, 5.2 ipucu ve hızlı ayarların geri alınması.
    public class UpkeepTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; BuildController oldBuild, build; Game g; Wear wear; Events events;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
        }
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            foreach (var o in new Component[] { build, crowd, world }) if (o) Object.DestroyImmediate(o.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        void Open(params string[] types)
        {
            wear = new Wear(); events = new Events(new BreakdownEvent(), new DriftEvent());
            g = Game.Open(new ItemShop(), new Shop(), new TableWarnings(), wear, new Renovation(), new Staff(), events);
            g.NewGame();
            var l = new LayoutData();
            foreach (var t in types)
            {
                var d = Catalog.Get(t).NewData(); d.id = l.nextId++; (d.x, d.z) = (d.id * 3 - 8, 0); l.items.Add(d);
            }
            g.MoveIn(new VenueData { tier = 2, name = "Club", hall = l }, 0); g.Set(Stat.Cash, 5000, "test");
            world.Apply(g.Venue.hall, false); world.ClearUndo(); g.Venue.hall = world.data;
            world.Changed += () => { if (Game.I == g) g.Venue.hall = world.data; };
        }
        ItemData It(int id) => world.data.items.Find(i => i.id == id);
        /// Hud'daki renk düğmesinin yaptığı iş.
        void Paint(int color) => build.Edit(d => d.colA = color, "colA");

        // ---------- geri alma ----------
        [Test] public void Color_turn_color_goes_back_one_step_at_a_time()
        {
            Open("roulette"); build.Select(world.items[1]); int first = It(1).colA, a = first == 1 ? 2 : 1, b = first == 3 ? 4 : 3; float rot = It(1).rot;
            Paint(a); build.Rotate(1); float turned = It(1).rot; Assert.AreNotEqual(rot, turned); Paint(b);
            world.Undo(); Assert.AreEqual((a, turned), (It(1).colA, It(1).rot), "yalnız ikinci renk geri gider");
            world.Undo(); Assert.AreEqual((a, rot), (It(1).colA, It(1).rot), "sonra çevirme");
            world.Undo(); Assert.AreEqual((first, rot), (It(1).colA, It(1).rot), "en son ilk renk");
            Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Quick_colors_with_nothing_between_are_still_one_step()
        {
            Open("roulette"); build.Select(world.items[1]); int first = It(1).colA; int[] others = Enumerable.Range(0, 5).Where(c => c != first).Take(3).ToArray();
            foreach (int c in others) Paint(c);
            world.Undo(); Assert.AreEqual(first, It(1).colA); Assert.IsFalse(world.CanUndo);
        }

        [Test] public void Moving_deleting_and_adding_also_split_the_steps()
        {
            foreach (string move in new[] { "move", "delete", "add", "undo" })
            {
                Open("roulette", "sofa"); build.Select(world.items[1]); int first = It(1).colA, a = first == 1 ? 2 : 1, b = first == 3 ? 4 : 3;
                Paint(a);
                switch (move)
                {
                    case "move": var d = It(1).Clone(); d.z += 1; world.Replace(d); break;
                    case "delete": world.Remove(2); break;
                    case "add": var n = Catalog.Get("sofa").NewData(); n.z = 3; world.Add(n); break;
                    default: world.Undo(); break;
                }
                build.Select(world.items[1]); string between = JsonUtility.ToJson(world.data); Paint(b); world.Undo();
                Assert.AreEqual(between, JsonUtility.ToJson(world.data), move + ": yalnız son renk geri gider");
            }
        }

        // ---------- uyarı ----------
        static string[] Lines(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToArray();

        [Test] public void Repair_all_says_it_cannot_be_undone_only_when_it_asks()
        {
            Open("slot", "roulette"); It(1).wear = 40; It(2).wear = 20; var bar = new VisualElement();
            wear.RepairBar(bar); CollectionAssert.DoesNotContain(Lines(bar), "This cannot be undone");
            ((System.Action)bar.Q(className: "wear-repair-all").userData)(); CollectionAssert.Contains(Lines(bar), "This cannot be undone");
        }

        // ---------- küçük arıza payı ----------
        [Test] public void A_kept_wheel_slips_more_often_than_a_kept_machine_and_help_lowers_both()
        {
            Open("slot", "roulette"); g.Core.night = WearNumbers.SmallFromNight;
            Assert.AreEqual(WearNumbers.SmallChance, wear.Chance(It(1)), 1e-5f); Assert.AreEqual(WearNumbers.SmallWheelChance, wear.Chance(It(2)), 1e-5f);
            wear.SetFund(2); Assert.AreEqual(WearNumbers.SmallChance * .3f, wear.Chance(It(1)), 1e-5f);
            Assert.Less(WearNumbers.SmallWheelChance, WearNumbers.ChanceAtEdge, "eşiğin altı hep daha tehlikeli");
        }

        [Test] public void Kept_things_do_break_now_and_then()
        {
            World.I = null; Crowd.I = null; // olaylar ekransız oynanır
            int machines = 0, wheels = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                wear = new Wear(); events = new Events(new BreakdownEvent(), new DriftEvent()); g = Game.Open(wear, events); g.NewGame(); g.Core.seed = seed;
                var l = new LayoutData(); foreach (var t in new[] { "slot", "slot", "slot", "slot", "roulette", "roulette" }) { var d = Catalog.Get(t).NewData(); d.id = l.nextId++; l.items.Add(d); }
                g.MoveIn(new VenueData { tier = 2, name = "Club", hall = l }, 0); g.Core.night = 20; if (!g.OpenNight()) Assert.Fail(g.WhyClosed());
                bool machine = false, wheel = false;
                while (g.Phase == Phase.Night) { g.Tick(.5f); foreach (var e in events.Lives) if (e.what.Id == "2.1") machine = true; else wheel = true; }
                if (machine) machines++; if (wheel) wheels++; Game.Close();
            }
            Assert.That(machines, Is.InRange(1, 20), "300 gecede yaklaşık 7"); Assert.That(wheels, Is.InRange(3, 30), "300 gecede yaklaşık 12");
        }

        // ---------- 5.2 ----------
        [Test] public void The_officer_hint_says_the_doorman_found_them()
        {
            var officer = new OfficerEvent(); var staff = new Staff(); g = Game.Open(staff, new Events(officer)); g.NewGame();
            var none = officer.Hint(null); StringAssert.DoesNotContain("doorman", none);
            staff.ForceHire(Role.Doorman); StringAssert.Contains("Your doorman knows", officer.Hint(null)); StringAssert.Contains("Stop any trouble", officer.Hint(null));
        }
    }
}
