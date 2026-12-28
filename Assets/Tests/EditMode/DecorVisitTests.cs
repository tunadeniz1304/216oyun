using System.Linq;
using System.Text;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Müşteriler koyulan süslerin yanına gider (#914).
    public class DecorVisitTests
    {
        static NightPlan Plan(int seed, params string[] decor)
        {
            var p = new NightPlan { seed = seed, guests = 14, tier = 1, trust = 50 };
            p.tables.Add(new GameTable { id = 1, type = "hilo", edge = .05f, seats = 4 });
            for (int i = 0; i < decor.Length; i++) p.decor.Add(new PlacedDecor { id = 10 + i, type = decor[i] });
            return p;
        }
        static NightSim Play(NightPlan p, float dt = .25f, System.Action<NightSim> setup = null)
        {
            var s = new NightSim(p);
            setup?.Invoke(s);
            for (float t = 0; t < 80; t += dt) s.Run(dt);
            s.Close();
            return s;
        }
        static string Money(NightPlan p)
        {
            var b = new StringBuilder();
            Play(p, .25f, s => { s.Played += (g, t, gain) => b.Append($"{g.no}:{gain} "); s.Left += g => b.Append($"[{g.no} {g.why}] "); });
            return b.ToString();
        }

        [Test] public void A_few_guests_enjoy_the_jukebox_once_each()
        {
            int visits = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                int now = 0;
                var s = Play(Plan(seed, "jukebox"), .25f, x => x.Enjoyed += (g, id) => { now++; Assert.AreEqual(10, id); Assert.AreEqual("jukebox", g.decor); });
                Assert.AreEqual(now, s.Guests.Count(g => g.decor != null), "kimse iki kez uğramaz");
                Assert.AreEqual(now, s.DecorVisits);
                Assert.LessOrEqual(now, NightNumbers.VisitsPerDecor);
                visits += now;
            }
            Assert.Greater(visits, 45, "gecede ortalama en az bir buçuk kişi");
        }

        [Test] public void The_night_has_a_limit_however_many_you_buy()
        {
            for (int seed = 0; seed < 20; seed++)
                Assert.LessOrEqual(Play(Plan(seed, Enumerable.Repeat("painting", 12).ToArray())).Guests.Count(g => g.decor != null), NightNumbers.DecorVisits);
        }

        [Test] public void Decor_changes_only_the_mood_not_the_money()
        {
            for (int seed = 0; seed < 10; seed++) Assert.AreEqual(Money(Plan(seed)), Money(Plan(seed, "jukebox", "painting")));
            float with = 0, without = 0;
            for (int seed = 0; seed < 30; seed++) { with += Play(Plan(seed, "jukebox")).Mood; without += Play(Plan(seed)).Mood; }
            Assert.Greater(with, without);
            Assert.Less(with - without, 30 * NightNumbers.ShowMood, "etkisi küçüktür");
        }

        [Test] public void Speed_does_not_change_who_goes()
        {
            string Who(float dt) => string.Join(" ", Play(Plan(5, "jukebox", "tv"), dt).Guests.Select(g => $"{g.no}{g.decor}{g.mood:0.00}"));
            Assert.AreEqual(Who(.05f), Who(.31f));
        }

        [Test] public void Nobody_goes_to_a_closed_one()
        {
            var p = Plan(3, "jukebox");
            p.decor[0].open = false;
            Assert.IsTrue(Play(p).Guests.All(g => g.decor == null && g.decorMood == 0));
        }

        [Test] public void Those_who_fear_noise_and_corner_sitters_stay_away()
        {
            for (int seed = 0; seed < 30; seed++)
                foreach (var g in Play(Plan(seed, "jukebox", "radio")).Guests.Where(g => g.decor != null))
                {
                    Assert.AreNotEqual(Fear.Noise, g.nature.fear);
                    Assert.AreNotEqual(Habit.Corner, g.nature.habit);
                }
        }

        [Test] public void In_a_roomy_hall_a_player_gets_up_for_it()
        {
            int visits = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var p = Plan(seed, "jukebox");
                p.guests = 8;
                p.tables[0].seats = 20;
                visits += Play(p).Guests.Count(g => g.decor != null);
            }
            Assert.Greater(visits, 20);
        }

        [Test] public void The_card_says_what_they_enjoyed_and_still_has_two_reasons()
        {
            var table = new GameTable { type = "hilo", near = 7 };
            var g = new Guest { kind = GuestType.Local, table = table, mood = 90, edgeMood = 8, decor = "jukebox", decorMood = 3 };
            var top = GuestMind.Top(g, 30, 2);
            Assert.AreEqual(2, top.Count);
            Assert.AreEqual("Listened to the jukebox", top[1].text);
            Assert.AreEqual(3, top[1].points);
            // keyfi kaçanda sorun yazar, süs onun önüne geçmez
            (g.mood, g.edgeMood, g.queued) = (30, -40, 6);
            Assert.IsTrue(GuestMind.Top(g, 30, 2).All(r => r.points < 0));
            // süs keyfi kavga sanılmaz
            Assert.IsFalse(GuestMind.Of(g, 30).Any(r => r.text == "Upset by a fight" && r.points < -40));
        }

        [Test] public void Every_listed_item_exists_and_gives_a_little()
        {
            foreach (var type in new[] { "jukebox", "radio", "transistorradio", "tv", "crttv", "painting", "sunsetpainting", "vinylwall" })
            {
                Assert.IsNotNull(ItemStats.Of(type), type);
                Assert.That(ItemStats.EnjoyMood(type), Is.InRange(GuestMind.Least, 3), type);
            }
            Assert.IsNull(ItemStats.Enjoyed("plant"));
            Assert.AreEqual(0, ItemStats.EnjoyMood("plant"));
            Assert.AreEqual(0, ItemStats.EnjoyMood(null));
        }

        // ---------- salonda ----------
        World oldWorld, world; Crowd oldCrowd, crowd; Game g;
        class Broken : GameSystem { public string type; public override string OutOfUse(ItemData d) => d.type == type ? "Broken" : null; }

        void Open(Broken broken = null)
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(new Shop(), new Staff(), new ItemShop(), new NightShift(), new NightFloor(), new RoomVisits(), broken ?? new Broken());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            world.Apply(g.Venue.hall, false);
        }
        [TearDown] public void Down()
        {
            if (!world) return;
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }
        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            (d.x, d.z) = (x, z);
            return world.Add(d);
        }
        PlacedDecor Planned(PlacedItem p) => g.Find<NightShift>().Plan().decor.Find(d => d.id == p.data.id);

        [Test] public void Only_a_working_item_you_can_stand_before_counts()
        {
            var broken = new Broken();
            Open(broken);
            var box = Put("jukebox", 0, 0);
            Assert.IsTrue(Planned(box).open);
            StringAssert.StartsWith("Some guests", Zones.Note(g, box.data));
            var spot = RoomVisits.Before(box).Value;
            Assert.Less(spot.y, box.transform.position.z, "önünde durur");
            Assert.IsTrue(world.nav.IsFree(spot));

            broken.type = "jukebox";
            Assert.IsFalse(Planned(box).open);
            broken.type = null;

            // önü dolu
            for (float x = -1.5f; x <= 1.5f; x += .5f) for (float z = -.75f; z >= -2.25f; z -= .5f) Put("crate", x, z);
            Assert.IsNull(RoomVisits.Before(box));
            Assert.IsFalse(Planned(box).open);
            Assert.IsTrue(Zones.Wasted(g, box.data));
            StringAssert.StartsWith("Guests cannot", Zones.Note(g, box.data));
        }
    }
}
