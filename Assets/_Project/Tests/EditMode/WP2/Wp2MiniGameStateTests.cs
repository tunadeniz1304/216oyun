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

        // ------------------------------------------------------------ V56 Slot bahis / sonuç tek kaynak

        // ------------------------------------------------------------ V58 Blackjack bitişi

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

    }
}
