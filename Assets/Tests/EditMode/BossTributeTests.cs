using System;
using System.IO;
using System.Text.RegularExpressions;
using Casino;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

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
        public void Bluff_move_loses_when_boss_is_not_bluffing()
        {
            var hand = new BossHandGame(new Random(7), forceBluff: false);
            var res = hand.Play(BossMove.Bluff);
            Assert.AreEqual(BossDuelResult.Lost, res);
        }

        [Test]
        public void Call_move_compares_hand_scores_when_boss_is_not_bluffing()
        {
            var hand = new BossHandGame(new Random(7), forceBluff: false);
            var expected = hand.PlayerScore >= hand.BossScore ? BossDuelResult.Won : BossDuelResult.Lost;
            Assert.AreEqual(expected, hand.Play(BossMove.Call));
        }

        [Test]
        public void Winning_halves_tribute_for_current_venue_without_blocking_gang_event()
        {
            var bt = new BossTribute();
            var gang = new GangEvent();
            var events = new Events(gang);
            var g = Make.Day(bt, events);

            bt.ApplyResult(BossDuelResult.Won);

            Assert.IsTrue(BossTribute.IsWaived(g));
            Assert.AreEqual(0.5f, BossTribute.Factor(g), 0.001f);
            Assert.IsTrue(gang.CanHappen());
            Assert.IsTrue(events.Open("7.1"));
            Assert.AreEqual(DebtNumbers.Protection[0] / 2, events.Card.what.Cost("pay"));
        }

        [Test]
        public void DayStart_invites_from_night_five_and_manual_accept_starts_once()
        {
            var bt = new BossTribute();
            var g = Make.Day(bt);
            Assert.IsFalse(bt.CanAcceptDuel);

            g.Core.night = 5;
            bt.DayStart();
            Assert.IsTrue(bt.CanAcceptDuel);

            bt.DeclineDuelToday();
            Assert.IsFalse(bt.CanAcceptDuel);

            bt.DayStart();
            Assert.IsTrue(bt.CanAcceptDuel);
            Assert.IsTrue(bt.AcceptDuel());
            Assert.IsFalse(bt.CanAcceptDuel);
            Assert.IsFalse(bt.AcceptDuel());
        }

        [Test]
        public void Night_one_never_invites_and_accept_without_invite_fails()
        {
            var bt = new BossTribute();
            var g = Make.Day(bt);
            float cashBefore = g.Cash;

            Assert.AreEqual(1, g.Night);
            Assert.IsFalse(bt.CanAcceptDuel);
            Assert.IsFalse(bt.AcceptDuel());
            Assert.AreEqual(0, bt.Data.lastVenuePlayed);
            Assert.AreEqual(cashBefore, g.Cash);
        }

        [Test]
        public void ForceClose_and_Game_Close_are_safe_when_scene_is_inactive()
        {
            var bt = new BossTribute();
            Make.Day(bt);
            BossTributeScene.ForceClose();
            Assert.IsFalse(BossTributeScene.On);
            Game.Close();
            Assert.IsFalse(BossTributeScene.On);
        }

        [Test]
        public void Losing_duel_cuts_3x_tribute_once_without_tripling_venue_factor()
        {
            var bt = new BossTribute();
            var g = Make.Day(bt);
            float cashBefore = g.Cash;

            bt.ApplyResult(BossDuelResult.Lost);

            Assert.AreEqual(cashBefore - bt.BaseProtection * 3, g.Cash);
            Assert.IsFalse(BossTribute.IsTripled(g));
            Assert.AreEqual(1f, BossTribute.Factor(g));
        }

        [Test]
        public void BossTribute_buttons_are_at_least_32_pixels_at_720p_and_offer_is_out_of_right_flow()
        {
            string uss = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/UI/Tycoon/BossTribute.uss"));
            var btnMatch = Regex.Match(uss, @"\.bt-btn\s*\{[^}]*min-height:\s*(\d+)px");
            var offerBtnMatch = Regex.Match(uss, @"\.btn\.bt-offer-btn\s*\{[^}]*min-height:\s*(\d+)px");
            Assert.IsTrue(btnMatch.Success);
            Assert.IsTrue(offerBtnMatch.Success);
            Assert.GreaterOrEqual(int.Parse(btnMatch.Groups[1].Value) * 2 / 3, 32);
            Assert.GreaterOrEqual(int.Parse(offerBtnMatch.Groups[1].Value) * 2 / 3, 32);
            Assert.IsTrue(Regex.IsMatch(uss, @"\.bt-offer\s*\{[^}]*position:\s*absolute"));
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
            Assert.IsFalse(BossTribute.IsTripled(g));
            Assert.AreEqual(1, BossTribute.Multiplier(g));
            Assert.AreEqual(cashBefore - expectedPenalty, g.Cash);
            Assert.IsTrue(gang.CanHappen());
            Assert.IsTrue(events.Open("7.1"));
            Assert.AreEqual(DebtNumbers.Protection[0], events.Card.what.Cost("pay"));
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
            bt.ApplyResult(BossDuelResult.Won);
            var save = g.ToSave();
            Game.Close();

            var bt2 = new BossTribute();
            var g2 = Game.Open(bt2);
            g2.Load(save);

            Assert.IsTrue(BossTribute.IsWaived(g2));
            Assert.AreEqual(0.5f, BossTribute.Factor(g2), 0.001f);
        }

        [TestCase("boss_table")]
        [TestCase("boss_lamp")]
        [TestCase("boss_ledger")]
        [TestCase("boss_card")]
        [TestCase("boss_chips")]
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
