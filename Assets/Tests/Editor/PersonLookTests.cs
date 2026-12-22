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
    }
}
