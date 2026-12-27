using System;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class PersonFigureTests
    {
        [Test]
        public void Everyone_in_the_cast_has_a_model_that_fits_the_skeleton()
        {
            foreach (var who in PersonCast.Everyone)
            {
                var p = PersonFigure.Get(who);
                Assert.IsNotNull(p, who);
                Assert.AreEqual(PersonFigure.Bones.Length, p.joints.Length, who);
                foreach (MoodFace f in Enum.GetValues(typeof(MoodFace))) Assert.Greater(p.Face(f).triangles.Length, 3000, who + f);
                var m = p.Face(MoodFace.Neutral);
                Assert.That(m.bounds.min.y, Is.EqualTo(0).Within(.01f), who + ": ayaklar yerde değil");
                Assert.That(m.bounds.size.y, Is.InRange(.9f, 1.6f), who + ": boy");
                foreach (var w in m.boneWeights) Assert.That(w.weight0 + w.weight1 + w.weight2 + w.weight3, Is.EqualTo(1).Within(.01f), who);
            }
        }

        [Test]
        public void Every_look_finds_someone_and_keeps_them()
        {
            foreach (Role r in Enum.GetValues(typeof(Role))) for (int i = 0; i < 20; i++) { UnityEngine.Random.InitState(i); var l = Look.For(r); Assert.AreEqual(PersonCast.Of(l), PersonCast.Of(l)); CollectionAssert.Contains(PersonCast.Everyone, PersonCast.Of(l)); }
            foreach (GuestType t in Enum.GetValues(typeof(GuestType))) CollectionAssert.Contains(PersonCast.Everyone, PersonCast.Of(Look.For(t)), t.ToString());
            foreach (Who w in Enum.GetValues(typeof(Who))) CollectionAssert.Contains(PersonCast.Known, Look.Of(w).figure);
            foreach (Face f in Enum.GetValues(typeof(Face))) CollectionAssert.Contains(PersonCast.Known, Look.Of(f).figure);
        }
    }
}
