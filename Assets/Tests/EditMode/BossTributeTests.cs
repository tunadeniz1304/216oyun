using System;
using Casino;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class BossTributeTests
    {
        [TearDown]
        public void Down() => Game.Close();

        [Test]
        public void Bluff_tell_matches_boss_bluffing_state()
        {
            var bluff = new BossHandGame(new Random(42), forceBluff: true);
            Assert.IsTrue(bluff.BossIsBluffing);
            Assert.AreEqual(BossTell.RingTwist, bluff.Tell);

            var strong = new BossHandGame(new Random(42), forceBluff: false);
            Assert.IsFalse(strong.BossIsBluffing);
            Assert.AreEqual(BossTell.Steady, strong.Tell);
        }

        [Test]
        public void Bluff_move_wins_when_boss_is_bluffing()
        {
            var hand = new BossHandGame(new Random(7), forceBluff: true);
            var res = hand.Play(BossMove.Bluff);
            Assert.AreEqual(BossDuelResult.Won, res);
        }

        [Test]
        public void Winning_waives_tribute_for_current_venue_and_blocks_gang_event()
        {
            var bt = new BossTribute();
            var gang = new GangEvent();
            var events = new Events(gang);
            var g = Make.Day(bt, events);

            bt.ApplyResult(BossDuelResult.Won);

            Assert.IsTrue(BossTribute.IsWaived(g));
            Assert.AreEqual(0, BossTribute.Multiplier(g));
            Assert.IsFalse(gang.CanHappen());
        }

        [Test]
        public void Losing_triples_tribute_for_current_venue_and_charges_3x()
        {
            var bt = new BossTribute();
            var gang = new GangEvent();
            var events = new Events(gang);
            var g = Make.Day(bt, events);
            float cashBefore = g.Cash;

            bt.ApplyResult(BossDuelResult.Lost);

            int expectedPenalty = DebtNumbers.Protection[0] * 3;
            Assert.IsTrue(BossTribute.IsTripled(g));
            Assert.AreEqual(3, BossTribute.Multiplier(g));
            Assert.AreEqual(cashBefore - expectedPenalty, g.Cash);
            Assert.IsTrue(gang.CanHappen());
            Assert.IsTrue(events.Open("7.1"));
            Assert.AreEqual(expectedPenalty, events.Card.what.Cost("pay"));
        }

        [Test]
        public void Moving_to_next_venue_resets_period_tribute_status()
        {
            var bt = new BossTribute();
            var g = Make.Day(bt);
            bt.ApplyResult(BossDuelResult.Won);
            Assert.IsTrue(BossTribute.IsWaived(g));

            g.OpenMap();
            Assert.IsTrue(g.MoveIn(Make.Room(2), 0));
            Assert.IsFalse(BossTribute.IsWaived(g));
            Assert.IsFalse(BossTribute.IsTripled(g));
            Assert.AreEqual(1, BossTribute.Multiplier(g));
        }

        [Test]
        public void Save_and_load_preserves_tribute_status()
        {
            var bt = new BossTribute();
            var g = Make.Day(bt);
            bt.ApplyResult(BossDuelResult.Lost);
            var save = g.ToSave();
            Game.Close();

            var bt2 = new BossTribute();
            var g2 = Game.Open(bt2);
            g2.Load(save);

            Assert.IsTrue(BossTribute.IsTripled(g2));
            Assert.AreEqual(3, BossTribute.Multiplier(g2));
        }

        [TestCase("boss_table")]
        [TestCase("boss_lamp")]
        [TestCase("boss_ledger")]
        [TestCase("boss_card")]
        [TestCase("boss_figure")]
        [TestCase("boss_hand")]
        [TestCase("boss_ring")]
        public void Blender_models_load_valid_HEM1(string modelName)
        {
            var mf = ModelFile.Get(modelName);
            Assert.IsNotNull(mf, $"Model missing: {modelName}");
            Assert.Greater(mf.points.Length, 10);
            Assert.Greater(mf.corners.Length, 30);
        }
    }
}
