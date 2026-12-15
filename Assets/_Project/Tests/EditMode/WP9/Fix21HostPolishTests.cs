using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FIX-21 (r10): host alt bantları (sonuç/aksiyon ipuçları), seçili fiş
    /// vurgusu için saf eşleme ve Hi-Lo önceki kart ölçüsü/yerleşimi.
    /// </summary>
    [TestFixture]
    public class Fix21HostPolishTests
    {
        private static readonly GameKind[] HostKinds =
        {
            GameKind.HiLo, GameKind.Roulette, GameKind.Slot, GameKind.Blackjack
        };

        [Test]
        public void HostBands_AlwaysHaveNonEmptyContextHint()
        {
            for (int i = 0; i < HostKinds.Length; i++)
            {
                GameKind kind = HostKinds[i];
                string noSessionResult = MiniGameHostState.ResultHint(kind, false);
                string activeResult = MiniGameHostState.ResultHint(kind, true);
                string noSessionAction = MiniGameHostState.ActionHint(kind, false, false);
                string activeAction = MiniGameHostState.ActionHint(kind, true, false);
                string resolvedAction = MiniGameHostState.ActionHint(kind, true, true);
                Assert.IsFalse(string.IsNullOrWhiteSpace(noSessionResult), kind + " sonuç ipucu (el yok)");
                Assert.IsFalse(string.IsNullOrWhiteSpace(activeResult), kind + " sonuç ipucu (aktif el)");
                Assert.IsFalse(string.IsNullOrWhiteSpace(noSessionAction), kind + " aksiyon ipucu (el yok)");
                Assert.IsFalse(string.IsNullOrWhiteSpace(activeAction), kind + " aksiyon ipucu (aktif el)");
                Assert.IsFalse(string.IsNullOrWhiteSpace(resolvedAction), kind + " aksiyon ipucu (çözülmüş)");
                Assert.AreNotEqual(noSessionResult, activeResult, kind + " el durumuna göre ipucu değişmeli");
            }
            Assert.AreEqual("Choose a bet and press SPIN", MiniGameHostState.ResultHint(GameKind.Slot, true));
            Assert.AreEqual("Choose HIT, STAND or DOUBLE DOWN", MiniGameHostState.ResultHint(GameKind.Blackjack, true));
            Assert.AreEqual("Pick a bet on the felt, then press SPIN", MiniGameHostState.ResultHint(GameKind.Roulette, true));
            Assert.AreEqual("Pick HIGHER or LOWER to continue", MiniGameHostState.ResultHint(GameKind.HiLo, true));
        }

        [Test]
        public void SelectedBetChip_MatchesExactDenominationOnly()
        {
            Assert.AreEqual(10, MiniGameVisualPlanner.SelectedBetChip(10));
            Assert.AreEqual(25, MiniGameVisualPlanner.SelectedBetChip(25));
            Assert.AreEqual(50, MiniGameVisualPlanner.SelectedBetChip(50));
            Assert.AreEqual(100, MiniGameVisualPlanner.SelectedBetChip(100));
            Assert.AreEqual(500, MiniGameVisualPlanner.SelectedBetChip(500));
            // Birden fazla fiş toplamı ya da adım sonucu tek fişe eşit değilse halka yok.
            Assert.AreEqual(0, MiniGameVisualPlanner.SelectedBetChip(35));
            Assert.AreEqual(0, MiniGameVisualPlanner.SelectedBetChip(0));
            Assert.AreEqual(0, MiniGameVisualPlanner.SelectedBetChip(75));
        }

        [Test]
        public void HiLoPreviousCards_Are72x100_AndFitInsideFeltWithoutOverlap()
        {
            Assert.GreaterOrEqual(MiniGameVisualLayout.HiLoMiniCardWidth, 72f);
            Assert.GreaterOrEqual(MiniGameVisualLayout.HiLoMiniCardHeight, 100f);
            UiLayoutRect felt = MiniGameVisualLayout.FeltRect;
            UiLayoutRect label = MiniGameVisualLayout.HiLoPrevLabel;
            UiLayoutRect divider = MiniGameVisualLayout.HiLoDivider;
            UiLayoutRect rules = MiniGameVisualLayout.HiLoRules;
            Assert.IsFalse(label.Intersects(rules), "Önceki kartlar etiketi kural kartıyla çakışmamalı");
            Assert.IsFalse(divider.Intersects(rules), "Ayırıcı kural kartıyla çakışmamalı");
            Assert.LessOrEqual(divider.Y, label.Y, "Ayırıcı etiketin üstünde");
            for (int i = 0; i < MiniGameVisualLayout.HiLoHistoryCount; i++)
            {
                UiLayoutRect slot = MiniGameVisualLayout.HiLoPrevCard(i);
                Assert.IsTrue(slot.Inside(felt), "PrevCard" + i + " çuha içinde olmalı: " + slot.Y + ".." + slot.Bottom);
                Assert.IsFalse(slot.Intersects(label), "PrevCard" + i + " etiketle çakışmamalı");
                if (i > 0)
                    Assert.IsFalse(slot.Intersects(MiniGameVisualLayout.HiLoPrevCard(i - 1)),
                        "PrevCard" + i + " önceki kartla çakışmamalı");
            }
        }
    }
}
