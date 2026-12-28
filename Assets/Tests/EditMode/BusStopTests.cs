using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// 1. mekânın durağı (#925): otobüs ve taksi gelir, müşteri iner; çıkan bekler, biner, araç gider. Gece bitince personel de gider, sabah yerindedir.
    public class BusStopTests
    {
        World world, previous; Crowd crowd, oldCrowd; GameObject root; Site site; StreetLife life;

        [SetUp] public void Up()
        {
            (previous, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
        }
        [TearDown] public void Down()
        {
            StaffFloor.Morning(); Game.Close(); if (root) Object.DestroyImmediate(root);
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); (World.I, Crowd.I) = (previous, oldCrowd);
        }

        void Build(District d = District.Harbor, bool deeper = false)
        {
            if (root) Object.DestroyImmediate(root);
            world.data = VenueDefs.All.First(v => v.district == d).hall(); if (deeper) world.data.room.d += 4;
            site = new Site(world.data.room); SurroundingShapes.Build(d, site);
            root = new GameObject("Around"); var m = Resources.Load<Material>("Mats/Backdrop");
            life = StreetLife.Of(root, site, m, m, Resources.Load<Material>("Mats/Glow"), new Transform[4]);
        }
        void Run(float seconds, Action each = null) { for (float t = 0; t < seconds; t += .05f) { life.Step(.05f); each?.Invoke(); } }
        IEnumerable<Transform> Vehicles => root.transform.Cast<Transform>().Where(t => t.name is "Bus" or "Taxi");
        Bounds Box(Transform t) { var b = t.Find("Body").GetComponent<MeshRenderer>().bounds; return b; }

        [Test] public void Only_the_first_venue_has_a_stop()
        {
            Build(); Assert.IsNotNull(site.stop); Assert.Greater(site.stop.curb, site.stop.lane);
            foreach (var d in new[] { District.Market, District.Coast }) { Build(d); Assert.IsNull(site.stop); Assert.IsFalse(life.Call(true, 0)); }
        }

        [Test] public void The_one_who_leaves_waits_gets_in_and_is_driven_away([Values(1, 5)] int people)
        {
            Build(); var all = new List<(List<Vector2> way, Func<int, bool> wait, Action sit)>();
            for (int i = 0; i < people; i++) { Assert.IsTrue(life.GetIn(site.stop.curb + .5f, out var way, out var wait, out var sit)); all.Add((way, wait, sit)); }
            Assert.AreEqual(people, all.Select(x => x.way[1]).Distinct().Count(), "herkesin ayrı yeri var");
            Assert.IsTrue(all.All(x => x.wait(1)), "araç gelmeden binilmez"); Assert.IsFalse(all[0].wait(0));
            int boarded = 0; float t = 0, gap = 9, last = -9; string kind = null;
            Run(30, () =>
            {
                t += .05f; if (Vehicles.FirstOrDefault() is { } v) kind = v.name;
                foreach (var x in all.ToArray()) if (!x.wait(1)) { Assert.IsTrue(life.AtStop); all.Remove(x); x.sit(); boarded++; if (last > 0) gap = Mathf.Min(gap, t - last); last = t; }
            });
            Assert.AreEqual(people, boarded); Assert.AreEqual(people, life.Boarded); Assert.AreEqual(1, life.Departed); Assert.AreEqual(0, life.Callers, "yolun sonunda gider"); Assert.AreEqual(0, life.InLine);
            Assert.AreEqual(people > StreetLife.TaxiSeats ? "Bus" : "Taxi", kind); Assert.Greater(gap, .3f, "teker teker binerler");
        }

        [Test] public void A_full_stop_sends_the_rest_along_the_pavement()
        {
            Build(); for (int i = 0; i < StreetLife.StopLine; i++) Assert.IsTrue(life.GetIn(0, out _, out _, out _));
            Assert.IsFalse(life.GetIn(0, out _, out _, out _)); Assert.AreEqual(StreetLife.StopLine, life.InLine);
        }

        [Test] public void The_vehicle_waits_for_the_one_on_the_step()
        {
            Build(); life.GetIn(0, out _, out var wait, out var sit); bool on = false; Run(12, () => on |= !on && !wait(1)); Assert.IsTrue(on);
            Run(10); Assert.AreEqual(0, life.Departed); sit(); Run(3); Assert.AreEqual(1, life.Departed);
        }

        [Test] public void Guests_step_out_one_by_one_and_an_empty_bus_does_not_stay()
        {
            Build(); Assert.IsFalse(life.GetOut(out _, out _)); Assert.IsTrue(life.Call(true, 3)); Assert.IsFalse(life.Call(false, 0), "aynı anda iki araç çağrılmaz"); Assert.IsFalse(life.GetOut(out _, out _), "yoldayken inilmez");
            for (int i = 0; i < 400 && !life.AtStop; i++) life.Step(.05f);
            Assert.IsTrue(life.AtStop); Run(.6f);
            Assert.IsTrue(life.GetOut(out var at, out var way)); Assert.Less(at.x, site.stop.curb); Assert.Less(way[0].x, way[^1].x); Assert.Less(Mathf.Abs(way[^1].y), 1.2f, "kapının hizasına yürür"); Assert.IsFalse(life.GetOut(out _, out _), "arkasındaki bekler");
            Run(.6f); Assert.IsTrue(life.GetOut(out _, out _)); Run(20); Assert.AreEqual(1, life.Departed, "içinde kalan için beklemez");
        }

        /// Durakta duran ve geçen araç kaldırıma çıkmaz, uzak şeritteki devriyeye değmez, rıhtımdan taşmaz.
        [Test] public void Vehicles_keep_to_the_near_lane([Values] bool bus, [Values] bool deeper)
        {
            Build(deeper: deeper); life.Call(bus, 0); float patrol = site.harborRoad - .76f + .54f; int seen = 0;
            Run(30, () => { foreach (var v in Vehicles) { seen++; var b = Box(v); Assert.Less(b.max.x, site.stop.curb); Assert.Greater(b.min.x, patrol); Assert.Greater(b.min.z, SurroundingShapes.HarborEdge(world.data)); } });
            Assert.Greater(seen, 50); Assert.AreEqual(1, life.Departed); Assert.AreEqual(0, life.Callers);
        }

        [Test] public void Nothing_comes_by_day_and_the_dice_do_not_move()
        {
            Build(); var was = UnityEngine.Random.state; Run(30); Assert.AreEqual(0, life.Callers); Assert.AreEqual(was, UnityEngine.Random.state);
        }

        [Test] public void The_night_brings_people_until_the_last_guest_is_in()
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(925); g.MoveIn(VenueDefs.Of(1).Make(), 0); Build(); g.Find<Events>().Data.waiting.Clear();
            g.Set(Stat.Cash, 90000, "test"); var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table); var staff = g.Find<Staff>(); staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); int got = 0; var kinds = new HashSet<string>();
            Run(70, () => { if (life.GetOut(out _, out _)) got++; foreach (var v in Vehicles) kinds.Add(v.name); });
            Assert.Greater(got, 8); CollectionAssert.AreEquivalent(new[] { "Bus", "Taxi" }, kinds);
        }

        /// Personelin eve gidişi yalnız bedenleridir: kadro aynı kalır, sabah herkes yerindedir. Rapor onları beklemez.
        [Test] public void Staff_leave_after_the_night_and_are_back_in_the_morning([Values(1, 2)] int tier)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(925); g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Find<Events>().Data.waiting.Clear();
            world.data = g.Venue.hall; world.nav.Rebuild(world.data.room, Enumerable.Empty<Obb>());
            var around = root = new GameObject("Around"); var s = around.AddComponent<Surroundings>(); Surroundings.I = s;
            var staff = g.Find<Staff>(); staff.ForceHire(Role.Guard); StaffFloor.Sync(true); int people = staff.All.Count(); Assert.AreEqual(people, crowd.all.Count);
            Assert.IsTrue(g.SkipNight()); Assert.AreEqual(Phase.Report, g.Phase);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; StaffFloor.GoHome(true); StaffFloor.Sync(); Assert.AreEqual(tier == 1, StaffFloor.WentHome);
            Assert.AreEqual(people, crowd.all.Count, "yerlerine yenisi gelmez"); Assert.IsTrue(crowd.all.All(a => a.wantsOut == (tier == 1))); Assert.AreEqual(people, staff.All.Count());
            if (tier == 1) { for (int i = 0; i < 600; i++) foreach (var a in crowd.all.ToArray()) a.Step(.05f); Assert.AreEqual(0, crowd.all.Count, "hepsi çıktı"); StaffFloor.Sync(); Assert.AreEqual(0, crowd.all.Count); }
            StaffFloor.Morning(); Assert.IsFalse(StaffFloor.WentHome); Assert.AreEqual(people, crowd.all.Count); Assert.IsTrue(crowd.all.All(a => !a.wantsOut)); Surroundings.I = null;
        }
    }
}
