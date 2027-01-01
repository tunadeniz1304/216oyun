using System.Collections.Generic;
using System.IO;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class PerfCpuTests
    {
        string dir;

        [SetUp]
        public void Up()
        {
            dir = Path.Combine(Path.GetTempPath(), "HouseEdgePerfTest_" + System.Guid.NewGuid().ToString("N"));
            Saves.Dir = dir;
        }

        [TearDown]
        public void Down()
        {
            Game.Close();
            Saves.Dir = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void Game_find_returns_cached_system_and_null_when_missing()
        {
            var staff = new Staff();
            var g = Game.Open(staff);
            Assert.AreSame(staff, g.Find<Staff>());
            Assert.AreSame(staff, g.Find<Staff>());
            Assert.IsNull(g.Find<Rooms>());
        }

        [Test]
        public void Amend_evening_updates_saved_evening_in_place()
        {
            var p = new Probe();
            var g = Game.Open(p);
            g.OnSave = f => Saves.Write(f);
            g.NewGame();
            g.MoveIn(Make.Room(), 1500);
            p.Data.note = "initial";
            g.OpenNight();

            Assert.IsTrue(g.AmendEvening(p.Id, json => json.Replace("initial", "updated")));
            Assert.IsTrue(g.AmendEvening(p.Id, json => json.Replace("updated", "twice")));

            var f = Saves.Read(out var problem);
            Assert.IsNull(problem);
            var q = new Probe();
            var h = Game.Open(q);
            h.Load(f);
            Assert.AreEqual("twice", q.Data.note);
        }

        [Test]
        public void Saves_inspect_cache_invalidates_on_write_and_delete()
        {
            var g = Game.Open();
            g.OnSave = f => Saves.Write(f);
            g.NewGame();
            g.MoveIn(Make.Room(), 1500);

            var first = Saves.Inspect(1);
            var second = Saves.Inspect(1);
            Assert.AreSame(first, second);
            Assert.AreEqual(1, first.night);

            g.OpenNight();
            g.SkipNight();
            g.NextDay();
            var third = Saves.Inspect(1);
            Assert.AreNotSame(first, third);
            Assert.AreEqual(2, third.night);

            Assert.IsTrue(Saves.DeleteSlot(1, out _));
            var afterDelete = Saves.Inspect(1);
            Assert.IsFalse(afterDelete.HasSave);
        }

        [Test]
        public void MeshKit_to_mesh_deduplicates_shared_vertices()
        {
            var kit = new MeshKit();
            kit.Box(Vector3.zero, new Vector3(1, 1, 1), Pal.Gold, .02f);
            var mesh = kit.ToMesh("TestBox", out var subs);
            try
            {
                Assert.Greater(subs.Length, 0);
                int triIndices = 0;
                for (int i = 0; i < mesh.subMeshCount; i++) triIndices += mesh.GetTriangles(i).Length;
                Assert.Greater(triIndices, 0);
                Assert.Less(mesh.vertexCount, triIndices);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void Mats_materials_enable_gpu_instancing()
        {
            var mat = Mats.Of(Sub.Palette);
            Assert.IsNotNull(mat);
            Assert.IsTrue(mat.enableInstancing);
        }

        [Test]
        public void EventStrip_pick_into_reuses_list_without_changing_result()
        {
            var list = new List<Live>();
            int overflow = EventStrip.PickInto(list, new List<Live>());
            Assert.AreEqual(0, overflow);
        }

        [Test]
        public void Agent_StateName_returns_cached_string_without_allocation()
        {
            var go = new UnityEngine.GameObject("TestAgent");
            try
            {
                var agent = go.AddComponent<Agent>();
                string a = agent.StateName;
                string b = agent.StateName;
                Assert.IsTrue(object.ReferenceEquals(a, b));
                Assert.AreEqual("Enter", a);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Game_OutOfUse_returns_null_for_valid_item()
        {
            var g = Make.Day();
            try
            {
                Assert.IsNull(g.OutOfUse(new ItemData { type = "slot" }));
            }
            finally
            {
                Game.Close();
            }
        }
    }
}
