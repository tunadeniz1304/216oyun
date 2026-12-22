using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Casino.Tests
{
    /// #309: yeni personel eski döngülere takılmaz; her tipin modeli kurulur ve işareti üstündedir.
    public class PersonLookTests
    {
        static readonly Role[] Hired = { Role.Cleaner, Role.Technician, Role.Doorman, Role.Accountant, Role.Manager };

        static void Builds(Look l, string who)
        {
            foreach (var make in new Action<MeshKit>[] { k => PersonMesh.Head(k, l), k => PersonMesh.Torso(k, l), k => PersonMesh.UpperArm(k, l), k => PersonMesh.Forearm(k, l), k => PersonMesh.Thigh(k, l), k => PersonMesh.Shin(k, l) })
            {
                var kit = new MeshKit(); Assert.DoesNotThrow(() => make(kit), who); Assert.IsFalse(kit.Empty, who);
            }
        }

        [Test]
        public void YeniPersonelSabahSilinmezVeSayimaGirmez()
        {
            foreach (var r in Hired)
            {
                Assert.IsTrue(r.IsStaff(), r.ToString()); Assert.IsFalse(r.IsStory(), r.ToString());
                Assert.IsFalse(r is Role.Guest or >= Role.Inspector, r + ": Story sabah bunu siler");
                Assert.IsFalse(r is >= Role.Guest and <= Role.Singer, r + ": Crowd bunu fazla sayıp gönderir");
            }
        }

        [Test]
        public void EskiRollerinGrubuDegismedi()
        {
            foreach (var r in new[] { Role.Dealer, Role.Waiter, Role.Guard, Role.Cashier, Role.Bartender, Role.Pianist, Role.Singer }) Assert.IsTrue(r.IsStaff() && !r.IsStory(), r.ToString());
            foreach (var r in new[] { Role.Inspector, Role.Baron, Role.Rich, Role.Brawler, Role.Visitor }) Assert.IsTrue(r.IsStory() && !r.IsStaff(), r.ToString());
            Assert.IsFalse(Role.Guest.IsStaff() || Role.Guest.IsStory());
        }

        [Test]
        public void HerTipinModeliKurulur()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                UnityEngine.Random.InitState(seed);
                foreach (Role r in Enum.GetValues(typeof(Role))) { Builds(Look.For(r), r.ToString()); if (r.IsStaff()) Builds(Look.Staff(r), "Staff " + r); }
                foreach (GuestKind g in Enum.GetValues(typeof(GuestKind))) { var l = Look.For(g); Assert.AreEqual(Role.Guest, l.role, g.ToString()); Builds(l, g.ToString()); }
            }
            foreach (Face f in Enum.GetValues(typeof(Face))) Builds(Look.Of(f), f.ToString());
        }

        [Test]
        public void HerMusterininTekIsaretiHepUstunde()
        {
            var sign = new Dictionary<GuestKind, Func<Look, bool>>
            {
                [GuestKind.Tradesman] = l => l.hat == Hat.Work, [GuestKind.Tourist] = l => l.Has(Wear.Camera), [GuestKind.Gambler] = l => l.Has(Wear.Visor),
                [GuestKind.Cheat] = l => l.Has(Wear.Card), [GuestKind.Undercover] = l => l.Has(Wear.Badge), [GuestKind.Whale] = l => l.Has(Wear.Cigar),
            };
            for (int seed = 0; seed < 60; seed++)
            {
                UnityEngine.Random.InitState(seed);
                foreach (GuestKind g in Enum.GetValues(typeof(GuestKind))) { var l = Look.For(g); CollectionAssert.AreEqual(new[] { g }, sign.Where(s => s.Value(l)).Select(s => s.Key), g + " " + seed); }
            }
        }
    }
}
