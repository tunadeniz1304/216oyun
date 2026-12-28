using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Rakibin krupiyesi ve onu ayartan 8.8 kartı (#939).
    public class StarDealerTests
    {
        Game g; Events events; Staff staff; Rivals rivals;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static readonly District[] all = (District[])Enum.GetValues(typeof(District));
        static District Home => VenueDefs.Of(Game.I.Venue.tier).district;

        void Open(int tier = 2, int seed = 939, bool table = true)
        {
            Game.Close();
            events = new Events(new StarDealerEvent(), new PoachEvent()); staff = new Staff(); rivals = new Rivals();
            g = Make.Map(staff, events, rivals); g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0); g.Set(Stat.Cash, 20000, "test");
            if (table) Put();
        }
        ItemData Put() { var d = Catalog.Get("roulette").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        void Show(string id = "8.8") => Assert.IsNull(events.Try(id), id);
        Choice Choice(string key) => events.Card.choices.Find(c => c.key == key);
        Worker Find(string name) => staff.All.SingleOrDefault(w => w.name == name);

        [Test] public void Every_rival_has_a_named_dealer_and_the_names_are_their_own()
        {
            Open(); var stars = all.Select(d => rivals.StarOf(d)).ToList();
            CollectionAssert.AllItemsAreUnique(stars.Select(s => s.dealer));
            foreach (var s in stars) { CollectionAssert.DoesNotContain(StaffTuning.Names, s.dealer); Assert.That(s.skill, Is.InRange(RivalNumbers.StarSkill, StaffTuning.MaxLevel)); }
            CollectionAssert.IsEmpty(Rivals.StarNames.Intersect(StaffTuning.Names));
            Assert.AreEqual(stars[1].dealer, rivals.StarOf(District.Market).dealer, "aynı kişi kalır");
        }

        [TestCase(2)] [TestCase(3)] public void A_big_wage_always_brings_them(int tier)
        {
            Open(tier); var star = rivals.StarOf(Home); var (name, face, skill) = (star.dealer, star.face, star.skill);
            float reputation = star.reputation, appeal = star.appeal; int cash = g.Cash, normal = StaffTuning.Wage(Role.Dealer, skill, tier);
            Show(); StringAssert.Contains(name, events.Card.line); StringAssert.Contains($"skill {skill}", Choice("wage").note); Assert.IsNull(Choice("wage").chance);
            events.Pick("wage"); StringAssert.Contains(name, events.Card.result, "giden anlatılır, yerine gelen değil");
            var w = Find(name); Assert.IsNotNull(w); Assert.AreEqual((Role.Dealer, skill, face, RivalNumbers.StarLoyalty), (w.Role, w.skill, w.look, w.loyalty));
            Assert.Greater(w.wage, normal); Assert.AreEqual(w.wage, Staff.WageFor(w, w.skill, tier), "zam taşınınca da kalır"); Assert.AreEqual(cash - RivalNumbers.StarSign[tier - 1], g.Cash);
            Assert.AreEqual(reputation + RivalNumbers.StarReputation, star.reputation, .001f); Assert.AreEqual(appeal + RivalNumbers.StarAppeal, star.appeal, .001f); Assert.AreEqual(Feeling.Hostile, star.Feeling);
            Assert.AreNotEqual(name, star.dealer); Assert.AreEqual(RivalNumbers.StarNext, star.skill, "yerine gelen daha acemi");
        }

        [Test] public void They_sit_at_an_empty_table_or_wait()
        {
            foreach (bool empty in new[] { true, false })
            {
                Open(table: false); foreach (var x in staff.All.Where(x => x.table == 0).ToList()) x.table = -1;
                var d = empty ? Put() : null; string name = rivals.StarOf(Home).dealer;
                Show(); events.Pick("wage"); Assert.AreEqual(d?.id ?? 0, Find(name).table);
            }
        }

        [Test] public void A_quiet_offer_may_fail_and_then_the_money_comes_back()
        {
            bool won = false, lost = false;
            for (int seed = 1; seed < 60 && !(won && lost); seed++)
            {
                Open(seed: seed); var star = rivals.StarOf(Home); string name = star.dealer; float reputation = star.reputation, appeal = star.appeal; int cash = g.Cash;
                Show(); Assert.AreEqual(RivalNumbers.StarChance, Choice("quiet").chance); events.Pick("quiet"); Assert.AreEqual(Feeling.Hostile, star.Feeling, "iki durumda da");
                if (Find(name) is { } w)
                {
                    won = true; Assert.AreEqual(cash - RivalNumbers.StarQuiet[1], g.Cash); Assert.AreEqual(RivalNumbers.StarQuietLoyalty, w.loyalty);
                    Assert.AreEqual(StaffTuning.Wage(Role.Dealer, w.skill, 2), w.wage);
                }
                else { lost = true; Assert.AreEqual((cash, name, reputation, appeal), (g.Cash, star.dealer, star.reputation, star.appeal)); }
            }
            Assert.IsTrue(won && lost);
        }

        [Test] public void Leaving_them_changes_nothing()
        {
            Open(); var star = rivals.StarOf(Home); string before = JsonUtility.ToJson(star); int cash = g.Cash, people = staff.All.Count;
            Show(); events.Pick("leave"); Assert.AreEqual(before, JsonUtility.ToJson(star)); Assert.AreEqual((cash, people), (g.Cash, staff.All.Count)); Assert.AreEqual(Feeling.Cold, star.Feeling);
        }

        [Test] public void A_rival_who_is_gone_has_nobody_to_lose()
        {
            Open(); rivals.Of(Home).gone = true; Assert.IsNull(rivals.StarOf(Home)); Assert.IsFalse(events.Find("8.8").CanHappen()); Assert.AreEqual("This cannot happen now", events.Try("8.8"));
            Assert.AreEqual(2, events.Find("8.8").MinTier);
        }

        [Test] public void The_rival_may_ask_for_them_back()
        {
            Open(); foreach (var w in staff.All) staff.AddSkill(w, 1 - w.skill);
            string name = rivals.StarOf(Home).dealer; Show(); events.Pick("wage"); events.Continue();
            Show("8.3"); StringAssert.Contains(name, events.Card.line); events.Pick("let");
            Assert.IsNull(Find(name)); Assert.AreEqual(name, rivals.DealersAt(Home).Single().name); Assert.AreNotEqual(name, rivals.StarOf(Home).dealer);
        }

        [Test] public void The_save_keeps_them_and_an_old_save_gets_one()
        {
            Open(); var star = rivals.StarOf(Home); string name = star.dealer; var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            void Load() { Game.Close(); events = new Events(new StarDealerEvent()); staff = new Staff(); rivals = new Rivals(); g = Game.Open(staff, events, rivals); g.Load(file); }
            Load(); Assert.AreEqual((name, star.face, star.skill), (rivals.Of(Home).dealer, rivals.Of(Home).face, rivals.Of(Home).skill));
            foreach (var r in rivals.Data.list) (r.dealer, r.skill) = (null, 0);
            file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); Load(); Assert.IsNotEmpty(rivals.StarOf(Home).dealer); Assert.GreaterOrEqual(rivals.StarOf(Home).skill, RivalNumbers.StarSkill);
        }
    }
}
