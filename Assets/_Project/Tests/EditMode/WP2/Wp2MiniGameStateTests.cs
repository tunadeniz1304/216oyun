using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Tests.WP3;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP2
{
    /// <summary>
    /// Görsel denetim P0 / WP-2 regresyon testleri:
    /// V16 (Hi-Lo kural/çarpan), V56 (slot bahis-ödeme tek kaynak), V57 (rulet Avrupa
    /// çarkı/işaretçi/kazanan hücre), V58 (blackjack anında bitiş + sonuç bandı),
    /// V62 (imkânsız Hi-Lo tarafı ve yakalanma cezası).
    /// </summary>
    [TestFixture]
    public class Wp2MiniGameStateTests
    {
        private static readonly string[] ExpectedEuropeanOrder =
        {
            "0", "32", "15", "19", "4", "21", "2", "25", "17", "34", "6", "27", "13",
            "36", "11", "30", "8", "23", "10", "5", "24", "16", "33", "1", "20", "14",
            "31", "9", "22", "18", "29", "7", "28", "12", "35", "3", "26"
        };

        // ------------------------------------------------------------ V57 Rulet çarkı

        [Test]
        public void Roulette_WheelOrder_IsEuropean_37Pockets_ZeroOnTop()
        {
            Assert.AreEqual(37, MiniGameVisualPlanner.EuropeanWheelOrder.Length);
            CollectionAssert.AreEqual(ExpectedEuropeanOrder, MiniGameVisualPlanner.EuropeanWheelOrder);

            var seen = new HashSet<string>();
            for (int i = 0; i < MiniGameVisualPlanner.EuropeanWheelOrder.Length; i++)
            {
                string pocket = MiniGameVisualPlanner.EuropeanWheelOrder[i];
                Assert.IsTrue(seen.Add(pocket), "Tekrarlı cep: " + pocket);
                Assert.AreEqual(i, MiniGameVisualPlanner.RouletteWheelIndex(pocket));
            }
            for (int n = 0; n <= 36; n++)
                Assert.IsTrue(seen.Contains(n.ToString()), "Eksik cep: " + n);

            Assert.AreEqual(0f, MiniGameVisualPlanner.RouletteWheelAngleDegrees("0"), 0.001f);
            Assert.AreEqual(360f / 37f, MiniGameVisualPlanner.RouletteWheelAngleDegrees("32"), 0.001f);
            Assert.AreEqual(13f * 360f / 37f, MiniGameVisualPlanner.RouletteWheelAngleDegrees("36"), 0.001f);
            Assert.AreEqual(36f * 360f / 37f, MiniGameVisualPlanner.RouletteWheelAngleDegrees("26"), 0.001f);
            // Bilinmeyen/boş cep NaN üretmeden güvenli 0 döner.
            Assert.AreEqual(0f, MiniGameVisualPlanner.RouletteWheelAngleDegrees(""), 0.001f);
            Assert.AreEqual(0f, MiniGameVisualPlanner.RouletteWheelAngleDegrees("xyz"), 0.001f);
        }

        [Test]
        public void Roulette_WinningCellCode_MapsPocketToStraightCell()
        {
            Assert.AreEqual("straight:0", MiniGameVisualPlanner.RouletteWinningCellCode("0"));
            Assert.AreEqual("straight:4", MiniGameVisualPlanner.RouletteWinningCellCode("4"));
            Assert.AreEqual("straight:32", MiniGameVisualPlanner.RouletteWinningCellCode(" 32 "));
            Assert.AreEqual("straight:36", MiniGameVisualPlanner.RouletteWinningCellCode("36"));
            Assert.AreEqual("straight:00", MiniGameVisualPlanner.RouletteWinningCellCode("00"));
            Assert.AreEqual("", MiniGameVisualPlanner.RouletteWinningCellCode(""));
            Assert.AreEqual("", MiniGameVisualPlanner.RouletteWinningCellCode("xyz"));
        }

        // ------------------------------------------------------------ V56 Slot bahis / sonuç tek kaynak

        [Test]
        public void Slot_WinResult_PanelAndResultLineUseSameBet()
        {
            var definition = MiniGameDefaults.Slot();
            float baseRtp = SlotMath.BaseRtp(definition.SlotSymbols);

            // $10 bahis + üç kiraz (8x) = payout $80, net +$70.
            var ten = new SlotSession(definition);
            ten.StartRound(10, "", baseRtp, new ScriptedRandom(floats: new[] { 0.10f, 0.10f, 0.10f }));
            MiniGameRoundResult tenResult = ten.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.AreEqual(MiniGameOutcome.Won, tenResult.Outcome);
            Assert.AreEqual(10, tenResult.Bet);
            Assert.AreEqual(80, tenResult.GrossPayout);
            Assert.AreEqual(70, tenResult.NetProfit);
            string tenLine = MiniGameHostState.ResultLine(tenResult);
            StringAssert.Contains("BET $10", tenLine);
            StringAssert.Contains("PAYOUT $80", tenLine);
            StringAssert.Contains("NET +$70", tenLine);
            // Çözülmüş elde panelin bahsi elin gerçek bahsidir; bayat seçili $25 yansımaz.
            Assert.AreEqual(10, MiniGameHostState.EffectiveDisplayedBet(25, tenResult.Bet, true));

            // $25 bahis + üç kiraz = payout $200, net +$175 (önceki kareyle aynı formül).
            var twentyFive = new SlotSession(definition);
            twentyFive.StartRound(25, "", baseRtp, new ScriptedRandom(floats: new[] { 0.10f, 0.10f, 0.10f }));
            MiniGameRoundResult tfResult = twentyFive.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.AreEqual(25, tfResult.Bet);
            Assert.AreEqual(200, tfResult.GrossPayout);
            Assert.AreEqual(175, tfResult.NetProfit);
            string tfLine = MiniGameHostState.ResultLine(tfResult);
            StringAssert.Contains("BET $25", tfLine);
            StringAssert.Contains("PAYOUT $200", tfLine);
            StringAssert.Contains("NET +$175", tfLine);
        }

        [Test]
        public void BetChange_AfterResolvedHand_ResetsStaleResultAndUsesSelectedBet()
        {
            Assert.IsTrue(MiniGameHostState.ShouldResetResolvedSessionOnBetChange(
                true, MiniGameSessionState.Resolved));
            Assert.IsFalse(MiniGameHostState.ShouldResetResolvedSessionOnBetChange(
                true, MiniGameSessionState.AwaitingAction));
            Assert.IsFalse(MiniGameHostState.ShouldResetResolvedSessionOnBetChange(
                false, MiniGameSessionState.Resolved));
            Assert.AreEqual(25, MiniGameHostState.EffectiveDisplayedBet(25, 10, false));
        }

        // ------------------------------------------------------------ V58 Blackjack bitişi

        [Test]
        public void Blackjack_DealerNatural_ResolvesAtDeal_AndProducesResultLine()
        {
            // Sıra: oyuncu, krupiye, oyuncu, krupiye. Oyuncu 3+5=8; krupiye 10+A=21 (doğal).
            var shoe = new List<CardState>
            {
                new CardState(3, Suit.Clubs), new CardState(10, Suit.Diamonds),
                new CardState(5, Suit.Hearts), new CardState(1, Suit.Spades)
            };
            var session = new BlackjackSession(riggedShoe: shoe);
            session.StartRound(10, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));

            Assert.AreEqual(MiniGameSessionState.Resolved, session.State, "Krupiye doğal blackjack anında çözülür");
            Assert.IsNotNull(session.Result);
            Assert.AreEqual(MiniGameOutcome.Lost, session.Result.Outcome);
            Assert.AreEqual(MiniGameEndReasonCodes.DealerBlackjack, session.Result.EndReasonCode);
            Assert.AreEqual(0, session.Result.GrossPayout);
            Assert.AreEqual(-10, session.Result.NetProfit);
            Assert.AreEqual("DEALER BLACKJACK — YOU LOSE", MiniGameHostState.ResultHeadline(session.Result));
            string line = MiniGameHostState.ResultLine(session.Result);
            StringAssert.Contains("BET $10", line);
            StringAssert.Contains("PAYOUT $0", line);
            StringAssert.Contains("NET -$10", line);
        }

        [Test]
        public void Blackjack_PlayerNatural_ResolvesAtDeal_WithBlackjackHeadline()
        {
            // Oyuncu A+K=21; krupiye 9+7=16.
            var shoe = new List<CardState>
            {
                new CardState(1, Suit.Spades), new CardState(9, Suit.Clubs),
                new CardState(13, Suit.Hearts), new CardState(7, Suit.Diamonds)
            };
            var session = new BlackjackSession(riggedShoe: shoe);
            session.StartRound(10, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));

            Assert.AreEqual(MiniGameSessionState.Resolved, session.State);
            Assert.AreEqual(MiniGameOutcome.Won, session.Result.Outcome);
            Assert.AreEqual(MiniGameEndReasonCodes.PlayerBlackjack, session.Result.EndReasonCode);
            Assert.AreEqual(25, session.Result.GrossPayout);
            Assert.AreEqual(15, session.Result.NetProfit);
            Assert.AreEqual("BLACKJACK!", MiniGameHostState.ResultHeadline(session.Result));
            string line = MiniGameHostState.ResultLine(session.Result);
            StringAssert.Contains("PAYOUT $25", line);
            StringAssert.Contains("NET +$15", line);
        }

        [Test]
        public void Blackjack_ResolvedHint_IsNotStaleActionPrompt()
        {
            string active = MiniGameHostState.ResultHint(GameKind.Blackjack, true);
            string resolved = MiniGameHostState.ResultHintFor(GameKind.Blackjack, true, true);
            Assert.AreEqual("Choose HIT, STAND or DOUBLE DOWN", active);
            Assert.AreEqual(MiniGameHostState.ResolvedResultHint, resolved);
            StringAssert.DoesNotContain("Choose HIT", resolved);
            Assert.AreEqual(MiniGameHostState.ResultHint(GameKind.Blackjack, true),
                MiniGameHostState.ResultHintFor(GameKind.Blackjack, true, false));
        }

        // ------------------------------------------------------------ V62 Hi-Lo imkânsız taraf / yakalanma

        [Test]
        public void HiLo_ImpossibleSide_IsDisabled_NoPercentZeroButton()
        {
            var aceSession = new HiLoSession(riggedDrawOrder: new List<CardState>
            {
                new CardState(1, Suit.Spades), new CardState(2, Suit.Hearts)
            });
            aceSession.StartRound(10, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            IReadOnlyList<MiniGameActionDefinition> actions = aceSession.AvailableActions;
            bool sawLow = false;
            bool sawHigh = false;
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].ActionId == MiniGameActionIds.GuessLow)
                {
                    sawLow = true;
                    Assert.IsFalse(actions[i].Enabled, "A üstünde LOWER imkânsız: buton oluşmamalı");
                }
                if (actions[i].ActionId == MiniGameActionIds.GuessHigh)
                {
                    sawHigh = true;
                    Assert.IsTrue(actions[i].Enabled);
                }
            }
            Assert.IsTrue(sawLow && sawHigh);
            Assert.Throws<InvalidOperationException>(() =>
                aceSession.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessLow }));

            var kingSession = new HiLoSession(riggedDrawOrder: new List<CardState>
            {
                new CardState(13, Suit.Spades), new CardState(12, Suit.Hearts)
            });
            kingSession.StartRound(10, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            IReadOnlyList<MiniGameActionDefinition> kingActions = kingSession.AvailableActions;
            for (int i = 0; i < kingActions.Count; i++)
            {
                if (kingActions[i].ActionId == MiniGameActionIds.GuessHigh)
                    Assert.IsFalse(kingActions[i].Enabled, "K üstünde HIGHER imkânsız: buton oluşmamalı");
                if (kingActions[i].ActionId == MiniGameActionIds.GuessLow)
                    Assert.IsTrue(kingActions[i].Enabled);
            }
        }

        [Test]
        public void HiLo_RulesText_ExplainsOddsMultiplier_NotDouble()
        {
            // V16: kural metni "double" demez; çarpanı kart olasılığının belirlediğini söyler.
            string rules = MiniGameVisualLayout.HiLoRulesText;
            StringAssert.DoesNotContain("double your pot", rules.ToLowerInvariant());
            StringAssert.Contains("next-card odds", rules);
            StringAssert.Contains("multiply the pot", rules);
        }

        [Test]
        public void StreetCaught_Message_ShowsPenaltyAndClosure()
        {
            string withPenalty = StreetPlayPanel.CaughtMessage("Hi-Lo", 25);
            StringAssert.Contains("Caught cheating!", withPenalty);
            StringAssert.Contains("Penalty $25", withPenalty);
            StringAssert.Contains("closed tonight", withPenalty);
            string noPenalty = StreetPlayPanel.CaughtMessage("Hi-Lo", 0);
            StringAssert.Contains("Caught cheating!", noPenalty);
            StringAssert.Contains("Hi-Lo", noPenalty);
            StringAssert.DoesNotContain("Higher", noPenalty);
        }
    }
}
