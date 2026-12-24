using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    public class PersonLookTests
    {
        static readonly Role[] NewStaff = { Role.Janitor, Role.Technician, Role.Doorman, Role.Accountant, Role.Manager };
        static readonly GuestType[] Types = Enum.GetValues(typeof(GuestType)).Cast<GuestType>().Where(t => t != GuestType.None).ToArray();

        [Test]
        public void StaffAndStoryAreSeparate()
        {
            var roles = (Role[])Enum.GetValues(typeof(Role));
            foreach (var r in roles) Assert.AreEqual(1, new[] { r.IsStaff(), r.IsStory(), r == Role.Guest }.Count(x => x), r.ToString());
            Assert.AreEqual(12, roles.Count(r => r.IsStaff()));
        }

        [Test]
        public void NewStaffSurviveMorning()
        {
            foreach (var r in NewStaff)
            {
                Assert.IsTrue(!(r is Role.Guest or >= Role.Inspector), r.ToString());
                Assert.IsTrue(r > Role.Singer, r.ToString());
            }
        }

        [Test]
        public void EachStaffRoleKeepsItsRole()
        {
            foreach (var r in NewStaff) Assert.AreEqual(r, Look.For(r).role);
        }

        [Test]
        public void GuestTypesStayGuests()
        {
            Assert.AreEqual(6, Types.Length);
            foreach (var t in Types)
            {
                var l = Look.For(t);
                Assert.AreEqual(Role.Guest, l.role, t.ToString());
                Assert.AreEqual(t, l.guest);
            }
        }

        /// Salon tek renk olmasın (#423): her ton gelir, hiçbiri ağır basmaz; tipin işareti değişmez.
        [Test]
        public void GamblersAndLocalsComeInSeveralColours()
        {
            Assert.AreEqual(5, Look.GamblerJackets.Distinct().Count());
            foreach (var (type, tones) in new[] { (GuestType.Gambler, Look.GamblerJackets), (GuestType.Local, Look.LocalVests) })
            {
                Random.InitState(423);
                var seen = new Dictionary<Pal, int>();
                for (int i = 0; i < 1000; i++)
                {
                    var l = Look.For(type);
                    seen[l.top] = seen.GetValueOrDefault(l.top) + 1;
                    if (type == GuestType.Gambler ? !l.jacket || l.gear != Gear.Chain || l.bottom != Pal.Black : l.jacket || l.gear != Gear.Vest || l.hat != Hat.Cap) Assert.Fail($"{type} işaretini kaybetti: {l.Key}");
                }
                CollectionAssert.AreEquivalent(tones, seen.Keys);
                Assert.Less(seen.Values.Max(), 1000 * 1.4f / tones.Length, type.ToString());
            }
        }

        [Test]
        public void RichGuestsStillWearASuit()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Random.InitState(seed);
                var l = Casino.Tycoon.VipRoom.Dress();
                Assert.IsTrue(l.top is Pal.Black or Pal.Navy && l.bottom == l.top && l.Has(Gear.Tie), l.Key);
            }
        }

        [Test]
        public void AStrangerOnACardAlwaysLooksTheSame()
        {
            var first = Casino.Tycoon.EventFaces.Of(Casino.Tycoon.Speaker.Stranger);
            for (int i = 0; i < 20; i++) { Random.InitState(i); Assert.AreEqual(first, Casino.Tycoon.EventFaces.Of(Casino.Tycoon.Speaker.Stranger)); }
        }

        /// Portre çekildikten sonra salonun ışığı olduğu gibi kalır.
        [Test]
        public void ThePortraitLightLeavesTheHallAsItWas()
        {
            var old = (UnityEngine.RenderSettings.sun, UnityEngine.RenderSettings.ambientMode, UnityEngine.RenderSettings.ambientSkyColor, UnityEngine.RenderSettings.ambientEquatorColor, UnityEngine.RenderSettings.ambientGroundColor);
            var key = new UnityEngine.GameObject("TestKey").AddComponent<UnityEngine.Light>();
            try
            {
                key.type = UnityEngine.LightType.Directional;
                foreach (bool on in new[] { true, false })
                {
                    key.enabled = on; UnityEngine.RenderSettings.sun = key; UnityEngine.RenderSettings.ambientSkyColor = UnityEngine.Color.magenta;
                    int lights = UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Light>().Length;
                    using (new Casino.Tycoon.Portraits.Studio()) { Assert.IsFalse(key.enabled); Assert.AreNotEqual(UnityEngine.Color.magenta, UnityEngine.RenderSettings.ambientSkyColor); }
                    Assert.AreEqual(on, key.enabled); Assert.AreEqual(UnityEngine.Color.magenta, UnityEngine.RenderSettings.ambientSkyColor);
                    Assert.AreEqual(lights, UnityEngine.Resources.FindObjectsOfTypeAll<UnityEngine.Light>().Length, "ışık geride kaldı");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(key.gameObject);
                (UnityEngine.RenderSettings.sun, UnityEngine.RenderSettings.ambientMode, UnityEngine.RenderSettings.ambientSkyColor, UnityEngine.RenderSettings.ambientEquatorColor, UnityEngine.RenderSettings.ambientGroundColor) = old;
            }
        }

        [Test]
        public void HiddenGuestsLookOrdinary()
        {
            foreach (var (type, gear) in new[] { (GuestType.Cheat, Gear.SleeveCard), (GuestType.Undercover, Gear.Earpiece) })
                for (int seed = 0; seed < 50; seed++)
                {
                    Random.InitState(seed); var plain = Look.For(Role.Guest); int next = Random.Range(0, 1000000);
                    Random.InitState(seed); var hidden = Look.For(type);
                    Assert.AreEqual(next, Random.Range(0, 1000000));
                    Assert.AreEqual(type, hidden.guest);
                    Assert.AreEqual(gear, hidden.gear);
                    hidden.guest = plain.guest; hidden.gear = plain.gear;
                    Assert.AreEqual(plain, hidden);
                }
        }

        [Test]
        public void FacesAreDistinct()
        {
            var looks = new List<Look>();
            foreach (Face f in Enum.GetValues(typeof(Face))) looks.Add(Look.Of(f));
            foreach (Who w in Enum.GetValues(typeof(Who))) looks.Add(Look.Of(w));
            Assert.AreEqual(17, looks.Count);
            Assert.AreEqual(looks.Count, looks.Distinct().Count());
        }

        static IEnumerable<Look> AllNewAndStaff()
        {
            foreach (Role r in Enum.GetValues(typeof(Role))) if (r.IsStaff()) yield return Look.For(r);
            foreach (var t in Types) yield return Look.For(t);
            foreach (Face f in Enum.GetValues(typeof(Face))) yield return Look.Of(f);
        }

        [Test]
        public void EveryLookBuildsMeshes()
        {
            var parts = new Action<MeshKit, Look>[] { PersonMesh.Head, PersonMesh.Torso, PersonMesh.UpperArm, PersonMesh.Forearm, PersonMesh.Thigh, PersonMesh.Shin };
            Random.InitState(5);
            int count = 0;
            foreach (var look in AllNewAndStaff())
            {
                count++;
                for (int i = 0; i < parts.Length; i++)
                {
                    var kit = new MeshKit(); parts[i](kit, look);
                    CheckMesh(kit, $"{look.Key} parça {i}", i == 1 ? .35f : float.MaxValue);
                }
            }
            Assert.AreEqual(26, count);
            foreach (var make in new Action<MeshKit>[] { PersonMesh.Broom, PersonMesh.Wrench, PersonMesh.Ledger, PersonMesh.SleeveCard })
            {
                var kit = new MeshKit(); make(kit);
                CheckMesh(kit, make.Method.Name, float.MaxValue);
            }
        }

        static void CheckMesh(MeshKit kit, string what, float maxX)
        {
            Assert.IsFalse(kit.Empty, what);
            var mesh = kit.ToMesh("test", out _);
            foreach (var v in mesh.vertices)
            {
                Assert.IsTrue(float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z), what);
                Assert.LessOrEqual(Math.Abs(v.x), maxX, what);
            }
            UnityEngine.Object.DestroyImmediate(mesh);
        }

        [Test]
        public void NewActsMove()
        {
            var old = World.I;
            var world = new UnityEngine.GameObject("TestWorld");
            World.I = world.AddComponent<World>();
            try
            {
                foreach (var (role, act) in new[] { (Role.Technician, Act.Fix), (Role.Janitor, Act.Sweep), (Role.Doorman, Act.Post) })
                    for (int seed = 0; seed < 20; seed++)
                    {
                        Random.InitState(seed);
                        var go = new UnityEngine.GameObject("TestBody");
                        var body = go.AddComponent<PersonBody>();
                        body.Init(Look.For(role)); body.act = act;
                        var joints = go.GetComponentsInChildren<UnityEngine.Transform>();
                        body.PoseAt(0);
                        var before = joints.Select(j => j.localRotation).ToArray();
                        body.PoseAt(.6f);
                        float most = 0;
                        for (int i = 0; i < joints.Length; i++)
                        {
                            var q = joints[i].localRotation; var p = joints[i].localPosition;
                            Assert.IsTrue(float.IsFinite(q.x + q.y + q.z + q.w) && float.IsFinite(p.x + p.y + p.z), $"{act} {joints[i].name}");
                            most = Math.Max(most, UnityEngine.Quaternion.Angle(before[i], q));
                        }
                        UnityEngine.Object.DestroyImmediate(go);
                        Assert.Greater(most, 2f, $"{act} tohum {seed}");
                    }
            }
            finally
            {
                World.I = old;
                UnityEngine.Object.DestroyImmediate(world);
            }
        }

        [Test]
        public void KeySeparatesLooks()
        {
            var plain = Look.For(Role.Guest);
            var marked = plain; marked.gear = Gear.Chain;
            Assert.AreNotEqual(plain.Key, marked.Key);
        }
    }
}
