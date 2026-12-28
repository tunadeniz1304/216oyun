using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Işıklı cadde (#928): ıslak yolda tabela, far ve afiş izleri; reklam gecesi sokaktaki afişler.
    public class WetLightsTests
    {
        World world, previous; GameObject root; Site site; StreetLife life; Rain rain; StreetAdverts adverts; Game g; bool less;

        [SetUp] public void Up() { less = Settings.LessRain; Settings.LessRain = false; Rain.Force = null; previous = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); }
        [TearDown] public void Down()
        {
            Rain.Force = null; Settings.LessRain = less; Game.Close(); if (root) Object.DestroyImmediate(root); Object.DestroyImmediate(world.gameObject); World.I = previous;
        }

        void Open(int tier)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(928); g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Find<Events>().Data.waiting.Clear(); g.Set(Stat.Cash, 90000, "test");
            world.data = g.Venue.hall; site = new Site(world.data.room); SurroundingShapes.Build(VenueDefs.Of(tier).district, site);
            root = new GameObject("Around"); var m = Resources.Load<Material>("Mats/Backdrop"); var walls = new Transform[4]; for (int i = 0; i < 4; i++) { walls[i] = new GameObject("Tall").transform; walls[i].SetParent(root.transform); }
            life = StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), walls);
            adverts = StreetAdverts.Of(root, site, walls, r => life.Dress(r)); rain = Rain.Of(root, site); rain.Follow(site, life, adverts);
        }
        void Night()
        {
            var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table); var staff = g.Find<Staff>(); staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }
        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) { life.Step(.05f); rain.Step(.05f); } }
        Mesh Trail(string name) => root.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;

        [Test] public void A_wet_night_shows_the_sign_and_the_headlights([Values(1, 2, 3)] int tier)
        {
            Open(tier); Night(); Rain.Force = Sky.Clear; Run(8); if (tier == 1) life.Call(true, 0); Run(2);
            Assert.AreEqual(0, rain.SignTrails + rain.CarTrails + rain.AdvertTrails, "kuru gecede yeni iz yok");
            Rain.Force = Sky.Rain; int most = 0; for (int i = 0; i < 12; i++) { Run(1); most = Mathf.Max(most, rain.CarTrails); }
            Assert.Greater(rain.SignTrails, 4); Assert.GreaterOrEqual(most, 4, "iki far, iki stop"); Assert.AreEqual(0, rain.AdvertTrails, "afiş yokken izi de yok");
            Settings.LessRain = true; rain.Step(.05f); Assert.That(rain.SignTrails, Is.InRange(1, 4), "Less rain izleri azaltır");
            Rain.Force = Sky.Snow; Run(4); Assert.AreEqual(0, rain.SignTrails + rain.CarTrails, "karda ıslak iz yok");
        }

        [Test] public void Trails_lie_on_the_ground_in_front_of_the_house([Values(1, 2, 3)] int tier)
        {
            Open(tier); Night(); Rain.Force = Sky.Rain; if (tier == 1) life.Call(false, 0);
            float quay = site.road?.z0 ?? site.stop.z0;
            for (int i = 0; i < 30; i++)
            {
                Run(.5f);
                foreach (var p in Trail("SignTrail").vertices) { Assert.Less(p.x, HallPlan.DoorX(world.data) + 1, "iz salona girmez"); Assert.That(p.y, Is.InRange(-.16f, 0)); }
                foreach (var name in new[] { "HeadlightTrail", "TaillightTrail" }) foreach (var p in Trail(name).vertices) { Assert.Greater(p.z, quay - .5f, "yolun ucunu aşmaz"); Assert.That(p.y, Is.InRange(-.16f, 0)); }
            }
        }

        [Test] public void Adverts_hang_on_the_night_they_are_bought_and_are_gone_the_next_day([Values(1, 2, 3)] int tier)
        {
            Open(tier); adverts.Sync(); Assert.AreEqual(0, adverts.Count); Assert.GreaterOrEqual(site.posts.Count, 2); Assert.IsNotEmpty(site.adverts);
            float cash = g.Get(Stat.Cash), heat = g.Get(Stat.Heat); var dice = Random.state;
            g.Find<Rivals>().Data.campaignNight = g.Night; adverts.Sync(); // F1'deki "Adverts tonight, free"
            Assert.AreEqual(site.posts.Count + site.adverts.Count, adverts.Count); Assert.AreEqual(site.posts.Count, adverts.Spots.Count);
            Assert.AreEqual(cash, g.Get(Stat.Cash)); Assert.AreEqual(heat, g.Get(Stat.Heat)); Assert.AreEqual(dice, Random.state); Assert.IsEmpty(adverts.GetComponentsInChildren<Collider>(true));
            Night(); Rain.Force = Sky.Rain; Run(3); Assert.AreEqual(site.posts.Count * 2, rain.AdvertTrails);
            g.Core.night++; adverts.Sync(); Assert.AreEqual(0, adverts.Count); rain.Step(.05f); Assert.AreEqual(0, rain.AdvertTrails);
        }

        [Test] public void The_advert_carries_the_players_own_name()
        {
            Open(2); Assert.AreEqual("CLUB", StreetAdverts.Name(g.Venue)); g.Venue.style.sign = "Lucky Ace"; Assert.AreEqual("Lucky Ace", StreetAdverts.Name(g.Venue));
            g.Find<Rivals>().Data.campaignNight = g.Night; adverts.Sync(); var old = root.GetComponentsInChildren<Transform>().Where(t => t.name == "Advert").ToArray();
            adverts.Sync(); Assert.IsTrue(old.All(o => o), "her karede yeniden kurulmaz"); g.Venue.style.emblem = 3; adverts.Sync(); Assert.IsTrue(old.All(o => !o)); Assert.AreEqual(old.Length, adverts.Count);
        }
    }
}
