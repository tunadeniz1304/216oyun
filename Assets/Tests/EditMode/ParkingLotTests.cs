using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Otopark (#922): 2. ve 3. mekânda yolun karşısında. Araba girer, müşteri iner; çıkan biner, araba gider.
    public class ParkingLotTests
    {
        World world, previous;
        GameObject root;
        Site site;
        StreetLife life;

        [SetUp] public void Up() { previous = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); }
        [TearDown] public void Down() { if (root) Object.DestroyImmediate(root); Object.DestroyImmediate(world.gameObject); World.I = previous; Game.Close(); }

        void Build(District d)
        {
            if (root) Object.DestroyImmediate(root);
            world.data = VenueDefs.All.First(v => v.district == d).hall();
            site = new Site(world.data.room); SurroundingShapes.Build(d, site);
            root = new GameObject("Around"); var m = Resources.Load<Material>("Mats/Backdrop");
            life = StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), new Transform[4]);
        }
        void Run(float seconds, Action each = null) { for (float t = 0; t < seconds; t += .05f) { life.Step(.05f); each?.Invoke(); } }
        IEnumerable<Transform> Cars => root.transform.Cast<Transform>().Where(t => t.name is "Car" or "ParkedCar");
        static float HalfPavement => -1.6f;

        [Test] public void Only_the_club_and_the_casino_have_one()
        {
            Build(District.Harbor); Assert.IsNull(site.park); Assert.AreEqual(0, life.Bays); Assert.IsFalse(life.GetIn(0, out _, out _, out _)); Assert.IsFalse(life.GetOut(out _, out _));
            foreach (var d in new[] { District.Market, District.Coast })
            {
                Build(d); Assert.AreEqual(8, life.Bays, d.ToString()); Assert.AreEqual(StreetLife.ByDay, life.Parked, "gündüz de boş durmaz");
                Assert.IsTrue(root.transform.Find("Valet"), "vale"); Assert.IsNull(root.GetComponentInChildren<Agent>(), "vale çalışan ya da müşteri değildir");
                Assert.IsTrue(site.park.bays.TrueForAll(z => Mathf.Abs(z) > SurroundingShapes.BayFirst + .5f), "geçidin önü açık");
            }
        }

        [Test] public void Friends_get_in_and_the_car_drives_away([Values(District.Market, District.Coast)] District d)
        {
            Build(d); var dice = UnityEngine.Random.state; int before = life.Parked;
            Assert.IsTrue(life.GetIn(site.left + HalfPavement, out var way, out var wait, out var sit)); Assert.IsTrue(life.GetIn(site.left + HalfPavement, out var way2, out _, out var sit2));
            Assert.AreEqual(way[^1], way2[^1], "arkadaşlar aynı arabaya yürür");
            Assert.Greater(way[1].x, site.park.edge); Assert.Less(way[2].x, site.park.edge); Assert.Less(Mathf.Abs(way[1].y), 1.2f, "karşıya yaya geçidinden geçer"); Assert.Less(Mathf.Abs(way[2].y), 1.2f);
            Run(8); Assert.AreEqual(before, life.Parked, "binecek olanı bekler");
            sit(); Run(8); Assert.AreEqual(0, life.Left, "ikinci arkadaşını da bekler");
            sit2(); bool overlap = false;
            Run(40, () => overlap |= Touching());
            Assert.AreEqual(1, life.Left); Assert.IsFalse(overlap, "arabalar iç içe geçti");
            Assert.IsNotNull(wait); UnityEngine.Random.state = dice;
        }
        bool Touching()
        {
            var at = Cars.Where(c => c.localScale.x > .99f).ToArray();
            for (int i = 0; i < at.Length; i++) for (int j = i + 1; j < at.Length; j++)
            {
                var (a, b) = (Corners(at[i]), Corners(at[j])); // ayıran eksen var mı?
                if (!new[] { at[i].right, at[i].forward, at[j].right, at[j].forward }.Any(x => a.Max(p => Vector3.Dot(p, x)) < b.Min(p => Vector3.Dot(p, x)) || b.Max(p => Vector3.Dot(p, x)) < a.Min(p => Vector3.Dot(p, x)))) return true;
            }
            return false;
        }
        static Vector3[] Corners(Transform c)
        {
            var e = c.Find("Body").GetComponent<MeshFilter>().sharedMesh.bounds.extents - new Vector3(.03f, 0, .03f);
            return new[] { new Vector3(e.x, 0, e.z), new(-e.x, 0, e.z), new(e.x, 0, -e.z), new(-e.x, 0, -e.z) }.Select(p => Vector3.Scale(c.TransformPoint(p), new Vector3(1, 0, 1))).ToArray();
        }

        /// Gece boyunca müşteri gelip gider: arabalar gelir, park eder, döner; hiçbiri ötekinin içinden geçmez, bordürden bina tarafına taşmaz.
        [Test] public void A_whole_night_flows([Values(District.Market, District.Coast)] District d)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(922); g.MoveIn(VenueDefs.Of(d == District.Market ? 2 : 3).Make(), 0);
            Build(d); g.Set(Stat.Cash, 90000, "test"); g.Find<Events>().Data.waiting.Clear();
            var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table); var staff = g.Find<Staff>(); staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.AreEqual(Phase.Night, g.Phase);
            int got = 0, full = 0; float t = 0; bool overlap = false; var due = new List<(float at, Action sit)>();
            for (; t < 70; t += .05f)
            {
                life.Step(.05f); overlap |= Touching(); full = Mathf.Max(full, life.Parked);
                foreach (var c in Cars) Assert.Less(c.position.x, site.park.curb, "kaldırıma çıktı");
                if (Mathf.Repeat(t, 1.5f) < .05f && life.GetOut(out _, out var way)) { got++; Assert.Less(Mathf.Abs(way[^1].y), 1.2f); }
                if (t > 25 && Mathf.Repeat(t, 1.2f) < .05f && life.GetIn(site.left - 2, out _, out _, out var sit)) due.Add((t + 8, sit));
                foreach (var x in due.Where(x => x.at <= t).ToArray()) { x.sit(); due.Remove(x); }
            }
            Assert.IsFalse(overlap, "arabalar iç içe geçti");
            Assert.Greater(got, 5, "arabadan inen"); Assert.Greater(life.Left, 4, "giden araba"); Assert.GreaterOrEqual(full, 5, "dolan yer");
        }

        [Test] public void Cars_stop_for_people_on_the_crossing()
        {
            Build(District.Market); var walker = new GameObject("Someone").transform; walker.SetParent(root.transform); walker.localPosition = new Vector3(site.road.x, 0, 0); life.Watch(walker);
            // gelen araba geçidin önünde durur; yürüyen yokken durmaz
            Run(25, () => { foreach (var c in Cars.Where(c => c.name == "Car" && Mathf.Abs(c.position.x - site.road.x) < 1.2f)) Assert.Greater(Mathf.Abs(c.position.z), 1.2f + 1.05f, "yürüyenin üstüne sürdü"); });
            Object.DestroyImmediate(walker.gameObject); bool passed = false;
            Run(12, () => passed |= Cars.Any(c => c.name == "Car" && Mathf.Abs(c.position.z) < 1)); Assert.IsTrue(passed);
        }

        /// Hangi yoldan gelirse gelsin hesap aynıdır: otopark yalnız bedeni yürütür.
        [Test] public void The_way_home_never_waits_for_the_night()
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(922); g.MoveIn(VenueDefs.Of(2).Make(), 0); var was = UnityEngine.Random.state;
            Build(District.Market); for (int i = 0; i < 200; i++) life.Step(.05f);
            Assert.AreEqual(was, UnityEngine.Random.state, "oyunun zarı kaymaz");
        }
    }
}
