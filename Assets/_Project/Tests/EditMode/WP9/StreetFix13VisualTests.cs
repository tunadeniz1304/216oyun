using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.WP9
{
    /// <summary>
    /// FIX-13 (r9) sokak mini masası + etiket/fiş görsel rötuş doğrulaması:
    /// aksiyon düğmesi kontrastı (Higher/Lower/Cash out/Roll), hover/seçili altın
    /// çerçeve, $10 placeholder fişi için renkli yedek politikası, kompakt sokak
    /// etiketleri + altın PLAY balonu, OBJECTIVES altı ipucu, gece paneli/hız
    /// düğmeleri ayrımı, başlık bandı ve üç kâğıt ipucu/kupe çakışmazlığı.
    /// Tüm değerler üretim koduyla aynı sabitlerden gelir (1920×1080 referans).
    /// </summary>
    public class StreetFix13VisualTests
    {
        private static readonly GameKind[] Kinds =
        {
            GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard
        };

        private static void AssertContrast(Color a, Color b, float min, string what)
        {
            float ratio = UiTheme.ContrastRatio(a, b);
            Assert.GreaterOrEqual(ratio, min,
                what + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------- düğmeler

        [Test]
        public void ActionButtons_AllLabelsReach45Contrast_DarkTextOnGreen()
        {
            string[] labels =
            {
                "Higher %63 ×1.67", "Lower %37 ×3.35", "Cash out $30", "Roll dice", "Call it"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                Color bg = StreetMiniTableView.ActionButtonBackground(labels[i]);
                Color fg = StreetMiniTableView.ActionButtonForeground(labels[i]);
                AssertContrast(fg, bg, 4.5f, labels[i]);
            }

            // VP8-17 / BUG-R9-04: Higher yeşil üzerine koyu mürekkep (beyaz değil).
            Assert.AreEqual(UiTheme.Green500, StreetMiniTableView.ActionButtonBackground("Higher %63 ×1.67"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Higher %63 ×1.67"));
            Assert.Less(UiTheme.ContrastRatio(Color.white, UiTheme.Green500), 4.5f,
                "beyaz/yeşil 2.7:1 kabul edilemez");

            Assert.AreEqual(UiTheme.Red600, StreetMiniTableView.ActionButtonBackground("Lower %37 ×3.35"));
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.ActionButtonForeground("Lower %37 ×3.35"));
            Assert.AreEqual(UiTheme.Gold400, StreetMiniTableView.ActionButtonBackground("Cash out $30"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Cash out $30"));
            Assert.AreEqual(UiTheme.Green500, StreetMiniTableView.ActionButtonBackground("Roll dice"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Roll dice"));
            Assert.AreEqual(UiTheme.Navy700, StreetMiniTableView.ActionButtonBackground("Call it"));
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.ActionButtonForeground("Call it"));

            // HCI18-11 / A11Y18-04: START HAND aktifken krem etiket gerçek gloss
            // gövdesinde ≥4.5:1; pasifken desatüre koyu yeşil-gri zemin + açık
            // etiket ile parlak yeşilden belirgin ayrışır (tıklanamaz).
            Color disabledBg = new Color(
                UiTheme.Green500.r * StreetMiniTableView.DisabledGreenTint.r,
                UiTheme.Green500.g * StreetMiniTableView.DisabledGreenTint.g,
                UiTheme.Green500.b * StreetMiniTableView.DisabledGreenTint.b, 1f);
            AssertContrast(UiTheme.Cream100, StreetMiniTableView.StartHandActiveBodyColor, 4.5f,
                "START HAND aktif (ölçülen gloss gövdesi)");
            AssertContrast(StreetMiniTableView.DisabledActionForeground, disabledBg, 4.5f,
                "START HAND pasif etiketi");
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.StartHandActiveForeground);
            Assert.Less(Mathf.Abs(disabledBg.g - disabledBg.b), 0.03f, "pasif zemin yeşil değil, nötr koyu ton");
            Assert.Greater(UiTheme.Green500.g - UiTheme.Green500.b, 0.2f, "aktif yeşil belirgin");
            Assert.Less(disabledBg.g, UiTheme.Green500.g * 0.6f, "pasif yeşil kanalı belirgin sönük");
        }

        [Test]
        public void ActionButtons_HoverAndSelectionUseGoldFrame()
        {
            Assert.AreEqual(UiTheme.Amber300, StreetMiniTableView.ActionHighlightBorderColor);
            Assert.Greater(StreetMiniTableView.ActionHighlightBorderWidth,
                StreetMiniTableView.ActionIdleBorderWidth);
            AssertContrast(StreetMiniTableView.ActionHighlightBorderColor, UiTheme.Navy900, 4.5f,
                "altın çerçeve / lacivert zemin");
        }

        // ------------------------------------------------------- $10 fişi

        [Test]
        public void Chip10PlaceholderPolicy_UsesColoredFallbackUntilRealAssetArrives()
        {
            // Birincil gerçek asset varsa placeholder değilse doğrudan kullanılır.
            Assert.IsFalse(StreetMiniTableView.UseChipFallback(true, false));
            // P7/P8 öncesi chip_stack_10_a placeholder (9 KB): renkli yedek.
            Assert.IsTrue(StreetMiniTableView.UseChipFallback(true, true));
            // Hiç sprite yoksa da yedek.
            Assert.IsTrue(StreetMiniTableView.UseChipFallback(false, false));

            Assert.AreEqual("#4A6FA5", UiTheme.ToHex(StreetMiniTableView.ChipFallbackBodyColor).ToUpperInvariant());
            AssertContrast(StreetMiniTableView.ChipFallbackBodyColor,
                StreetMiniTableView.ChipFallbackEdgeColor, 4.5f, "mavi gövde / beyaz kenar blokları");
            AssertContrast(UiTheme.Ink900, UiTheme.Cream100, 4.5f, "$10 değer etiketi");

            Assert.GreaterOrEqual(StreetMiniTableLayout.ChipLabelFontSize, 16f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.ChipLabelFontSizeMin, 16f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.ChipIconSize, 32f);
            Assert.LessOrEqual(StreetMiniTableLayout.ChipIconSize, 44f);

            UiLayoutRect safe = StreetMiniTableLayout.SafeContent;
            Assert.AreEqual(5, StreetMiniTableLayout.ChipCount, "5 gerçek kumar fişi");
            Assert.AreEqual(5, MiniTableTheme.BetChipCount);
            Assert.AreEqual(5, MiniTableTheme.BetChipValues.Length);
            Assert.AreEqual(5, MiniTableTheme.BetChipLabels.Length);
            int[] expectedValues = { 10, 25, 50, 100, 500 };
            string[] expectedLabels = { "$10", "$25", "$50", "$100", "$500" };
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
            {
                UiLayoutRect chip = StreetMiniTableLayout.ChipRect(i);
                Assert.IsTrue(chip.Inside(safe), "fiş " + i + " güvenli içerikte");
                Assert.GreaterOrEqual(chip.Width, 76f, "fiş dokunma kutusu geniş");
                Assert.GreaterOrEqual(chip.Height, 52f, "fiş dokunma kutusu yüksek");
                Assert.GreaterOrEqual(chip.Width, 44f, "dokunma hedefi ≥44");
                Assert.AreEqual(expectedValues[i], MiniTableTheme.BetChipValues[i]);
                Assert.AreEqual(expectedLabels[i], MiniTableTheme.BetChipLabels[i]);
                if (i > 0)
                    Assert.IsFalse(chip.Intersects(StreetMiniTableLayout.ChipRect(i - 1)), "fiş " + i + " çakışmaz");

                // Yuvarlak fiş yüzü 54–58 px, seçim halkası fişi sarar, etiket 16 px.
                Assert.That(MiniTableTheme.BetChipSize, Is.InRange(54f, 58f), "fiş yüzü 54–58 px");
                Assert.AreEqual(56f, MiniTableTheme.BetChipSize, 0.01f);
                Assert.Greater(MiniTableTheme.BetChipRingSize, MiniTableTheme.BetChipSize, "altın halka fişi sarar");
                Assert.That(MiniTableTheme.BetChipLift, Is.InRange(3f, 5f), "seçili fiş ~4 px kalkar");
                Assert.GreaterOrEqual(MiniTableTheme.BetChipLabelFontSize, 16f, "fiş değeri 16 px");
                UiLayoutRect face = MiniTableTheme.BetChipVisualRect(i);
                Assert.IsTrue(new UiLayoutRect(chip.X, chip.Y, chip.Width, chip.Height + MiniTableTheme.BetChipLift)
                    .Inside(new UiLayoutRect(safe.X, safe.Y, safe.Width, safe.Height + 8f)));
                Assert.AreEqual(face.X, MiniTableTheme.BetChipVisualRect(i).X, 0.01f);
                Assert.GreaterOrEqual(face.Width, 54f);
                Assert.LessOrEqual(face.Height, 58f);

                // Fiş değerleri (krem/koyu) fiş gövdesiyle ≥4.5:1.
                AssertContrast(MiniTableTheme.BetChipTextColor(i), MiniTableTheme.BetChipColor(i), 4.5f,
                    "fiş " + i + " değer kontrastı");
            }
            Assert.Greater(StreetMiniTableLayout.ChipRect(0).X, StreetMiniTableLayout.BetPlusButton.Right);
            Assert.Less(StreetMiniTableLayout.ChipRect(4).Right, StreetMiniTableLayout.StartHandButton.X - 40f,
                "$500 fişi START HAND'a binmez");

            // Seçili fiş eşlemesi: tam eşleşme ya da en büyük ≤ bahis; 500 artık rayın parçası.
            Assert.AreEqual(0, MiniTableTheme.SelectedBetChipIndex(10));
            Assert.AreEqual(1, MiniTableTheme.SelectedBetChipIndex(25));
            Assert.AreEqual(2, MiniTableTheme.SelectedBetChipIndex(50));
            Assert.AreEqual(3, MiniTableTheme.SelectedBetChipIndex(100));
            Assert.AreEqual(4, MiniTableTheme.SelectedBetChipIndex(500));
            Assert.AreEqual(3, MiniTableTheme.SelectedBetChipIndex(250), "250 -> en büyük ≤250 fiş (100)");
            Assert.AreEqual(0, MiniTableTheme.SelectedBetChipIndex(5), "min altı -> $10");
        }

        [Test]
        public void FizzledCheat_IsShownAsBadNews()
        {
            // Başarısız hile yeşil "iyi" renkle yazılmaz; Hi-Lo'da kazanan kart parlaması da tetiklenmez.
            Assert.IsFalse(StreetPlayPanel.CheatResultFavourable(false));
            Assert.IsTrue(StreetPlayPanel.CheatResultFavourable(true));
            Assert.AreNotEqual(StreetMiniTableView.ResultForeground(true), StreetMiniTableView.ResultForeground(false));
        }

        [Test]
        public void ShellReveal_NamesThePearl_LikeTheTableHeader()
        {
            StringAssert.Contains("PEARL", MiniTableTheme.SubtitleFor(GameKind.ShellGame));
            Assert.AreEqual("Pearl under cup 2", StreetMiniTableView.ShellRevealPrompt(1));
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.ShellRevealPrompt(2),
                StreetMiniTableLayout.ShellPromptFontSize), StreetMiniTableLayout.ShellPrompt.Width - 16f);
        }

        [Test]
        public void CrapsGuessButtons_OnlyTheCurrentPickStaysGold()
        {
            // Under seçilip sonra Over seçilince Under kendi krem sprite'ına dönmeli;
            // eskiden altında kalıyor, iki tahmin birden seçili görünüyordu.
            var tex = new Texture2D(4, 4);
            Sprite cream = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            Sprite gold = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f);
            var under = new GameObject("UnderButton", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var over = new GameObject("OverButton", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            try
            {
                var underImage = under.GetComponent<UnityEngine.UI.Image>();
                var overImage = over.GetComponent<UnityEngine.UI.Image>();
                underImage.sprite = cream;
                overImage.sprite = cream;
                var underSkin = StreetMiniTableView.GuessButtonSkin.Capture(underImage);
                var overSkin = StreetMiniTableView.GuessButtonSkin.Capture(overImage);

                StreetMiniTableView.ApplyGuessSkin(underImage, true, gold, underSkin);
                StreetMiniTableView.ApplyGuessSkin(overImage, false, gold, overSkin);
                Assert.AreSame(gold, underImage.sprite, "Under seçili: altın");

                StreetMiniTableView.ApplyGuessSkin(underImage, false, gold, underSkin);
                StreetMiniTableView.ApplyGuessSkin(overImage, true, gold, overSkin);
                Assert.AreSame(cream, underImage.sprite, "Under artık seçili değil: krem sprite'a döner");
                Assert.AreSame(gold, overImage.sprite, "Over seçili: altın");
                Assert.AreEqual(StreetMiniTableView.GuessBackground(false), underImage.color);
            }
            finally
            {
                Object.DestroyImmediate(under);
                Object.DestroyImmediate(over);
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void CrapsPrompt_IdleTableStatesTheRuleAndNextStep()
        {
            // Boştaki masa kuralı söyler; kural sokak varsayılanıyla (D-28: yedide tam iade) tutarlı.
            string idle = StreetPlayPanel.CrapsPrompt("", false);
            StringAssert.Contains("2×", idle);
            StringAssert.Contains("7 refunds", idle);
            Assert.AreEqual(HouseEdge.MiniGames.MiniGameVariantIds.CrapsSevenFullRefund,
                HouseEdge.Simulation.StreetGameRules.GetDefaultVariantId(GameKind.StreetCraps));

            // El açılmadan yapılan seçim kabul edilir ve sıradaki adım START HAND'dir.
            StringAssert.Contains("START HAND",
                StreetPlayPanel.CrapsPrompt(HouseEdge.MiniGames.StreetCrapsSession.GuessUnder, false));
            string handPrompt = StreetPlayPanel.CrapsPrompt(
                HouseEdge.MiniGames.StreetCrapsSession.GuessOver, true);
            StringAssert.Contains("roll", handPrompt.ToLowerInvariant());
            StringAssert.Contains("2×", handPrompt);
            StringAssert.Contains("7 refunds", handPrompt);

            string[] prompts =
            {
                idle,
                StreetPlayPanel.CrapsPrompt(HouseEdge.MiniGames.StreetCrapsSession.GuessUnder, false),
                StreetPlayPanel.CrapsPrompt("", true),
            };
            foreach (string prompt in prompts)
                Assert.LessOrEqual(EstimateWidth(prompt, 24f), 560f - 16f, prompt);
        }

        [Test]
        public void HandResultLine_ShowsReadableOutcome_NotEnumName()
        {
            Assert.AreEqual("Cashed out", StreetPlayPanel.OutcomeLabel(MiniGameOutcome.CashedOut));
            Assert.AreEqual("Push", StreetPlayPanel.OutcomeLabel(MiniGameOutcome.Pushed));
            foreach (MiniGameOutcome outcome in System.Enum.GetValues(typeof(MiniGameOutcome)))
            {
                string label = StreetPlayPanel.OutcomeLabel(outcome);
                Assert.IsFalse(string.IsNullOrEmpty(label), outcome.ToString());
                Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(label, "[a-z][A-Z]"),
                    outcome + " -> '" + label + "' birleşik enum adı gibi görünüyor");
            }
        }

        [Test]
        public void CrapsCashFloat_StartsBesideDiceTray_NotOverRollText()
        {
            UiLayoutRect root = StreetMiniTableLayout.VisualRoot;
            Vector2 p = MiniTableTheme.CashFloatPoint(GameKind.StreetCraps, -1);
            float trayRight = root.X + MiniTableTheme.DiceTrayRect.Right;
            Assert.Greater(p.x, trayRight + 60f, "etiket zar tepsisinin sağındaki boş çuhada başlar");
            Assert.Less(p.x + 90f, root.X + root.Width, "etiket çuhadan taşmaz");
            // "Rolled 5" tepsi ile Under/Over arasında; etiket bu bandın üstünde başlar.
            Assert.Less(p.y, root.Y + StreetMiniTableLayout.UnderButton.Y - 40f);
            // Üç kâğıt tıklanan kupanın üstünde, diğerleri çuha ortasında kalır.
            Assert.AreEqual(590f + MiniTableTheme.CupCenterX[0], MiniTableTheme.CashFloatPoint(GameKind.ShellGame, 0).x, 0.01f);
            Assert.AreEqual(590f, MiniTableTheme.CashFloatPoint(GameKind.HiLo, -1).x, 0.01f);
        }

        [Test]
        public void BetChips_OverTheLimitOrMidHand_AreUnavailableAndDimmed()
        {
            // Maks $22 (nakit $148): $10 eklenemez çünkü 22+10 > 22; bahis $10 iken eklenir.
            Assert.IsTrue(MiniTableTheme.IsBetChipAvailable(10, 10, 22, true));
            Assert.IsFalse(MiniTableTheme.IsBetChipAvailable(22, 10, 22, true), "sınırı aşan fiş kapalı");
            Assert.IsFalse(MiniTableTheme.IsBetChipAvailable(10, 25, 22, true));
            Assert.IsTrue(MiniTableTheme.IsBetChipAvailable(0, 500, 500, true), "tam sınır açık");
            Assert.IsFalse(MiniTableTheme.IsBetChipAvailable(10, 10, 500, false), "el sürerken fiş kapalı");
            // Kapalı fiş ayırt edilir ama değeri hâlâ seçilir.
            Assert.That(MiniTableTheme.BetControlDisabledAlpha, Is.InRange(0.3f, 0.5f));
        }

        // ------------------------------------------------------- sokak etiketleri

        [Test]
        public void StreetLabels_AreCompactAndReadable()
        {
            Assert.GreaterOrEqual(StreetLayout.SpotLabelFontSize, 16f);
            Assert.LessOrEqual(StreetLayout.SpotLabelFontSize, 18f);
            Assert.GreaterOrEqual(StreetLayout.SpotLabelMinWidth, 150f);
            Assert.LessOrEqual(StreetLayout.SpotLabelMaxWidth, 190f);

            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout spot = StreetLayout.For(Kinds[i]);
                Rect label = spot.LabelRect;
                Assert.GreaterOrEqual(label.width, StreetLayout.SpotLabelMinWidth - 0.01f, Kinds[i] + " etiket genişlik min");
                Assert.LessOrEqual(label.width, StreetLayout.SpotLabelMaxWidth + 0.01f, Kinds[i] + " etiket genişlik max");
                Assert.GreaterOrEqual(label.height, 36f, Kinds[i] + " etiket yükseklik min");
                Assert.LessOrEqual(label.height, 40f, Kinds[i] + " etiket yükseklik max");
                Assert.IsTrue(HudLayout.IsOnScreen(label, 16f), Kinds[i] + " etiket ekranda");
                Assert.IsFalse(HudLayout.Overlaps(label, spot.PropVisibleRect), Kinds[i] + " etiket kendi prop'una binmez");
                Assert.IsFalse(HudLayout.Overlaps(label, spot.NpcVisibleRect), Kinds[i] + " etiket kendi NPC'sine binmez");
            }
            Rect necmiLabel = StreetLayout.NecmiLabelRect;
            Assert.GreaterOrEqual(necmiLabel.width, StreetLayout.SpotLabelMinWidth - 0.01f);
            Assert.LessOrEqual(necmiLabel.width, StreetLayout.SpotLabelMaxWidth + 0.01f);
            Assert.GreaterOrEqual(necmiLabel.height, 36f);
            Assert.LessOrEqual(necmiLabel.height, 40f);
            Assert.IsFalse(HudLayout.Overlaps(necmiLabel, StreetLayout.NecmiNpcVisibleRect));
        }

        [Test]
        public void PlayBalloon_IsModestGoldAndNeverCollides()
        {
            Assert.GreaterOrEqual(StreetLayout.PlayBalloonFontSize, 16f);
            AssertContrast(UiTheme.Ink900, UiTheme.Gold400, 4.5f, "PLAY balonu altın/koyu mürekkep");

            var staticRects = new List<KeyValuePair<string, Rect>>
            {
                new KeyValuePair<string, Rect>("HUD.Licensed", HudLayout.LicensedBadgeRect()),
                new KeyValuePair<string, Rect>("HUD.Capsule", HudLayout.CapsuleGroupRect()),
                new KeyValuePair<string, Rect>("HUD.CityRank", HudLayout.CityRankBadgeRect()),
                new KeyValuePair<string, Rect>("HUD.Objectives", HudLayout.ObjectivesCardRect()),
                new KeyValuePair<string, Rect>("HUD.Toolbar", HudLayout.ToolbarRect()),
                new KeyValuePair<string, Rect>("HUD.Speed", HudLayout.SpeedBarRect()),
                new KeyValuePair<string, Rect>("HUD.Paused", HudLayout.PausedBadgeTopLeftRect()),
                new KeyValuePair<string, Rect>("Street.NightPanel", StreetLayout.NightPanelRect),
                new KeyValuePair<string, Rect>("Street.Hint", StreetLayout.HintRect),
                new KeyValuePair<string, Rect>("Street.Bubble", StreetLayout.BubbleRect),
                new KeyValuePair<string, Rect>("Necmi.Label", StreetLayout.NecmiLabelRect),
                new KeyValuePair<string, Rect>("Necmi.Npc", StreetLayout.NecmiNpcVisibleRect)
            };

            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout spot = StreetLayout.For(Kinds[i]);
                Rect balloon = spot.PlayBalloonRect;
                Assert.GreaterOrEqual(balloon.width, 70f, Kinds[i] + " balon genişlik");
                Assert.LessOrEqual(balloon.width, 110f, Kinds[i] + " balon genişlik");
                Assert.GreaterOrEqual(balloon.height, 26f, Kinds[i] + " balon yükseklik");
                Assert.LessOrEqual(balloon.height, 34f, Kinds[i] + " balon yükseklik");
                Assert.AreEqual(spot.LabelRect.center.x, balloon.center.x, 0.05f, Kinds[i] + " balon etiketle hizalı");
                float gap = spot.LabelRect.y - balloon.yMax;
                Assert.GreaterOrEqual(gap, 2f, Kinds[i] + " balon etiket üstünde");
                Assert.LessOrEqual(gap, 8f, Kinds[i] + " balon etikete yakın");
                Assert.IsTrue(HudLayout.IsOnScreen(balloon, 16f), Kinds[i] + " balon ekranda");

                for (int s = 0; s < staticRects.Count; s++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(balloon, staticRects[s].Value),
                        Kinds[i] + " balon x " + staticRects[s].Key);
                }
                for (int j = 0; j < Kinds.Length; j++)
                {
                    StreetSpotLayout other = StreetLayout.For(Kinds[j]);
                    Assert.IsFalse(HudLayout.Overlaps(balloon, other.LabelRect),
                        Kinds[i] + " balon x " + Kinds[j] + ".Label");
                    Assert.IsFalse(HudLayout.Overlaps(balloon, other.TooltipRect),
                        Kinds[i] + " balon x " + Kinds[j] + ".Tooltip");
                    if (j != i)
                        Assert.IsFalse(HudLayout.Overlaps(balloon, other.PlayBalloonRect),
                            Kinds[i] + " balon x " + Kinds[j] + ".Balloon");
                }
            }
        }

        [Test]
        public void HintPill_SitsFlushUnderObjectives_AndClearsStreetElements()
        {
            Rect hint = StreetLayout.HintRect;
            Rect objectives = HudLayout.ObjectivesCardRect();
            Assert.GreaterOrEqual(StreetLayout.HintFontSize, 18f);
            Assert.AreEqual(objectives.x, hint.x, 0.01f);
            Assert.AreEqual(objectives.width, hint.width, 0.01f);
            Assert.AreEqual(objectives.yMax + 8f, hint.y, 0.01f);
            Assert.LessOrEqual(hint.height, 42f);
            Assert.IsTrue(HudLayout.IsOnScreen(hint, 16f));
            Assert.IsFalse(HudLayout.Overlaps(hint, objectives));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.CapsuleGroupRect()));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.LicensedBadgeRect()));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.CityRankBadgeRect()));
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                Assert.IsFalse(HudLayout.Overlaps(hint, s.LabelRect), "ipucu x " + Kinds[i] + ".Label");
                Assert.IsFalse(HudLayout.Overlaps(hint, s.TooltipRect), "ipucu x " + Kinds[i] + ".Tooltip");
                Assert.IsFalse(HudLayout.Overlaps(hint, s.PlayBalloonRect), "ipucu x " + Kinds[i] + ".Balloon");
                Assert.IsFalse(HudLayout.Overlaps(hint, s.PropVisibleRect), "ipucu x " + Kinds[i] + ".Prop");
                Assert.IsFalse(HudLayout.Overlaps(hint, s.NpcVisibleRect), "ipucu x " + Kinds[i] + ".Npc");
            }
        }

        [Test]
        public void NightPanel_ClearsSpeedBarAndPausedBadge()
        {
            Rect night = StreetLayout.NightPanelRect;
            Rect speed = HudLayout.SpeedBarRect();
            Rect paused = HudLayout.PausedBadgeTopLeftRect();
            Assert.AreEqual(StreetLayout.NightPanelWidth, night.width, 0.01f);
            Assert.AreEqual(StreetLayout.NightPanelHeight, night.height, 0.01f);
            Assert.IsTrue(HudLayout.IsOnScreen(night, 16f));
            Assert.IsFalse(HudLayout.Overlaps(night, speed), "gece paneli hız düğmelerini örtmez");
            Assert.IsFalse(HudLayout.Overlaps(night, paused), "gece paneli PAUSED rozetini örtmez");
            Assert.GreaterOrEqual(speed.y - night.yMax, 8f, "gece paneli ile hız kapsülü arası nefes");
            Assert.GreaterOrEqual(paused.y - night.yMax, 8f, "gece paneli ile PAUSED rozeti arası nefes");
            Assert.IsFalse(HudLayout.Overlaps(night, HudLayout.CityRankBadgeRect()));
            Assert.IsFalse(HudLayout.Overlaps(night, StreetLayout.BubbleRect));
            Assert.IsFalse(HudLayout.Overlaps(night, StreetLayout.HintRect));
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                Assert.IsFalse(HudLayout.Overlaps(night, s.LabelRect), "gece paneli x " + Kinds[i] + ".Label");
                Assert.IsFalse(HudLayout.Overlaps(night, s.PlayBalloonRect), "gece paneli x " + Kinds[i] + ".Balloon");
            }
        }

        // ------------------------------------------------------- mini masa

        [Test]
        public void MiniTableTitleSitsOnBandBelowGoldFrame()
        {
            UiLayoutRect band = StreetMiniTableLayout.HeaderBand;
            UiLayoutRect title = StreetMiniTableLayout.Title;
            UiLayoutRect subtitle = StreetMiniTableLayout.Subtitle;
            UiLayoutRect close = StreetMiniTableLayout.CloseButton;
            Assert.GreaterOrEqual(band.Y, StreetLayout.TableFrameBorder);
            Assert.IsTrue(title.Inside(band), "başlık bant içinde");
            Assert.GreaterOrEqual(title.Y, StreetLayout.TableFrameBorder, "başlık altın çerçevenin altında");
            Assert.IsTrue(subtitle.Inside(band), "alt başlık bant içinde");
            Assert.IsTrue(close.Inside(band), "kapatma düğmesi bant içinde");
            Assert.IsFalse(title.Intersects(close), "başlık x kapatma");
            Assert.IsFalse(title.Intersects(subtitle), "başlık x alt başlık");
            Assert.IsFalse(subtitle.Intersects(close), "alt başlık x kapatma");
            Assert.GreaterOrEqual(title.Height, StreetMiniTableLayout.TitleFontSize * 1.4f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.TitleFontSize, 22f);
            Assert.GreaterOrEqual(subtitle.Y, title.Bottom - 0.01f, "alt başlık başlığın hemen altında");
            Assert.GreaterOrEqual(StreetMiniTableLayout.SubtitleFontSize, 14f, "alt başlık okunur");
            Assert.GreaterOrEqual(StreetMiniTableLayout.InfoText.Y, band.Bottom + 4f);
            Assert.IsTrue(band.Inside(StreetMiniTableLayout.SafeContent));
            Assert.IsTrue(close.Inside(StreetMiniTableLayout.SafeContent));
            // 36-44 px yuvarlak koyu X kapsülü (dokunma hedefi ≥44).
            Assert.That(close.Width, Is.InRange(44f, 46f), "kapatma kapsülü ≥44 px hedef");
            Assert.That(close.Height, Is.InRange(44f, 46f));
            AssertContrast(MiniTableTheme.GoldBright, MiniTableTheme.PanelNavy, 4.5f, "X glifi / koyu kapsül");
        }

        [Test]
        public void ShellPrompt_StaysClearOfCupSprites_WithReadableContrast()
        {
            UiLayoutRect visual = StreetMiniTableLayout.VisualRoot;
            UiLayoutRect prompt = new UiLayoutRect(
                visual.X + StreetMiniTableLayout.ShellPrompt.X, visual.Y + StreetMiniTableLayout.ShellPrompt.Y,
                StreetMiniTableLayout.ShellPrompt.Width, StreetMiniTableLayout.ShellPrompt.Height);
            UiLayoutRect cups = new UiLayoutRect(
                visual.X + StreetMiniTableLayout.ShellCupsBand.X, visual.Y + StreetMiniTableLayout.ShellCupsBand.Y,
                StreetMiniTableLayout.ShellCupsBand.Width, StreetMiniTableLayout.ShellCupsBand.Height);
            Assert.IsTrue(prompt.Inside(visual), "üç kâğıt ipucu çuha içinde");
            Assert.IsFalse(prompt.Intersects(cups), "üç kâğıt ipucu kupa sprite'larına binmez");
            Assert.GreaterOrEqual(cups.Y - prompt.Bottom, 8f, "ipucu ile kupalar arası nefes");
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellPromptFontSize, 18f);
            Assert.AreEqual(visual.X + visual.Width * 0.5f, prompt.X + prompt.Width * 0.5f, 0.05f);
            AssertContrast(UiTheme.Light100, UiTheme.Felt700, 4.5f, "üç kâğıt ipucu / çuha");
        }

        [Test]
        public void MiniTableAllTextSizesAtLeast16_AndWithin1920x1080()
        {
            float[] sizes =
            {
                StreetMiniTableLayout.TitleFontSize, StreetMiniTableLayout.TitleFontSizeMin,
                StreetMiniTableLayout.CloseFontSize, StreetMiniTableLayout.InfoFontSize,
                StreetMiniTableLayout.InfoFontSizeMin, StreetMiniTableLayout.ResultFontSize,
                StreetMiniTableLayout.ResultFontSizeMin, StreetMiniTableLayout.BetFontSize,
                StreetMiniTableLayout.MaxBetFontSize, StreetMiniTableLayout.MaxBetFontSizeMin,
                StreetMiniTableLayout.CheatFontSize, StreetMiniTableLayout.CheatHintFontSize,
                StreetMiniTableLayout.CheatHintFontSizeMin, StreetMiniTableLayout.GuessFontSize,
                StreetMiniTableLayout.GuessFontSizeMin, StreetMiniTableLayout.ActionFontSize,
                StreetMiniTableLayout.ActionFontSizeRoll, StreetMiniTableLayout.ActionFontSizeMin,
                StreetMiniTableLayout.CardLabelFontSize, StreetMiniTableLayout.ChipLabelFontSize,
                StreetMiniTableLayout.ChipLabelFontSizeMin, StreetMiniTableLayout.ShellPromptFontSize,
                StreetMiniTableLayout.ShellPromptFontSizeMin, StreetLayout.SpotLabelFontSize,
                StreetLayout.PlayBalloonFontSize, StreetLayout.HintFontSize,
                StreetMiniTableLayout.ShellInfoValueFontSize, StreetMiniTableLayout.ShellInfoLabelFontSize,
                MiniTableTheme.InfoCardValueFontSize, MiniTableTheme.InfoCardLabelFontSize,
                MiniTableTheme.BetChipLabelFontSize, MiniTableTheme.BetChipLabelFontSizeMin
            };
            for (int i = 0; i < sizes.Length; i++)
                Assert.GreaterOrEqual(sizes[i], 16f, "metin boyutu " + i);
            Assert.GreaterOrEqual(StreetMiniTableLayout.SubtitleFontSize, 14f, "alt başlık ≥14");

            UiLayoutRect screen = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.ScreenWidth,
                StreetMiniTableLayout.ScreenHeight);
            Assert.IsTrue(StreetMiniTableLayout.PanelScreen.Inside(screen));
            Assert.IsTrue(StreetMiniTableLayout.HeaderBand.Inside(StreetMiniTableLayout.SafeContent));
            Assert.IsTrue(StreetMiniTableLayout.ActionsRoot.Inside(StreetMiniTableLayout.SafeContent));
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
                Assert.IsTrue(StreetMiniTableLayout.ChipRect(i).Inside(StreetMiniTableLayout.SafeContent));
            for (int i = 0; i < Kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(Kinds[i]);
                Assert.IsTrue(HudLayout.IsOnScreen(s.LabelRect, 16f));
                Assert.IsTrue(HudLayout.IsOnScreen(s.PlayBalloonRect, 16f));
                Assert.IsTrue(HudLayout.IsOnScreen(s.TooltipRect, 16f));
                Assert.IsTrue(HudLayout.IsOnScreen(s.ClickRect, 8f));
            }
        }

        // ------------------------------------------------------- GAMEART-1 tema

        [Test]
        public void GameArt1_ThemeComposition_WoodTableFeltSpotInsidePanel()
        {
            UiLayoutRect panel = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.PanelWidth,
                StreetMiniTableLayout.PanelHeight);
            UiLayoutRect wood = MiniTableTheme.TableWood;
            UiLayoutRect felt = MiniTableTheme.FeltPanel;
            UiLayoutRect spot = MiniTableTheme.Spotlight;
            UiLayoutRect visual = StreetMiniTableLayout.VisualRoot;
            UiLayoutRect ribbon = MiniTableTheme.HeaderRibbon;
            UiLayoutRect rail = MiniTableTheme.BetRailBand;

            Assert.IsTrue(wood.Inside(panel), "ahşap masa panel içinde");
            Assert.IsTrue(felt.Inside(wood), "çuha iç panel ahşabın içinde (ahşap çerçeve görünür)");
            Assert.IsTrue(visual.Inside(felt), "görsel kök çuha içinde");
            Assert.IsTrue(spot.Inside(felt), "sıcak spot çuha içinde");
            Assert.IsTrue(felt.Width > visual.Width && felt.Height > visual.Height, "ahşap/çuha çerçevesi görsel kökü sarar");
            Assert.LessOrEqual(wood.Bottom, StreetMiniTableLayout.ResultBar.Y, "ahşap masa sonuç plaketine binmez");
            Assert.IsTrue(ribbon.Inside(panel), "altın kurdele panel içinde");
            Assert.IsFalse(ribbon.Intersects(StreetMiniTableLayout.InfoText), "kurdele bilgi satırına binmez");
            Assert.IsFalse(ribbon.Intersects(visual), "kurdele görsel köke binmez");
            Assert.GreaterOrEqual(wood.Y, StreetMiniTableLayout.InfoText.Bottom, "ahşap masa bilgi satırına binmez");
            Assert.IsTrue(rail.Inside(panel), "bahis rayı bandı panel içinde");
            Assert.IsFalse(rail.Intersects(StreetMiniTableLayout.ResultBar), "bahis bandı sonuç plaketine binmez");
            Assert.IsFalse(rail.Intersects(StreetMiniTableLayout.ShellInfoStrip), "bahis bandı bilgi kartlarına binmez");
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
                Assert.IsTrue(StreetMiniTableLayout.ChipRect(i).Inside(rail), "fiş " + i + " ahşap bant üzerinde");
            Assert.IsTrue(StreetMiniTableLayout.BetMinusButton.Inside(rail));
            Assert.IsTrue(StreetMiniTableLayout.BetPlusButton.Inside(rail));
            Assert.IsTrue(StreetMiniTableLayout.StartHandButton.Inside(rail));
            Assert.IsTrue(StreetMiniTableLayout.CheatButton.Inside(rail));
            Assert.IsTrue(MiniTableTheme.MaxBetChip.Inside(rail), "maks/min/cash çipi bant üzerinde");
            Assert.IsTrue(StreetMiniTableLayout.MaxBetText.Inside(MiniTableTheme.MaxBetChip),
                "maks/min/cash metni krem çipin içinde");

            // 1920×1080 ekran sınır kutusu: panel ve tüm tema katmanları ekranda.
            UiLayoutRect screen = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.ScreenWidth,
                StreetMiniTableLayout.ScreenHeight);
            Assert.IsTrue(StreetMiniTableLayout.ToScreen(wood).Inside(screen), "ahşap masa 1920x1080 içinde");
            Assert.IsTrue(StreetMiniTableLayout.ToScreen(felt).Inside(screen), "çuha panel 1920x1080 içinde");
            Assert.IsTrue(StreetMiniTableLayout.ToScreen(ribbon).Inside(screen), "kurdele 1920x1080 içinde");
            Assert.IsTrue(StreetMiniTableLayout.ToScreen(rail).Inside(screen), "bahis bandı 1920x1080 içinde");
            Assert.GreaterOrEqual(StreetMiniTableLayout.ToScreen(wood).X, 16f);
            Assert.LessOrEqual(StreetMiniTableLayout.ToScreen(wood).Right, StreetMiniTableLayout.ScreenWidth - 16f);
            Assert.IsTrue(MiniTableTheme.TableWood.X < MiniTableTheme.FeltPanel.X
                && MiniTableTheme.TableWood.Y < MiniTableTheme.FeltPanel.Y
                && MiniTableTheme.TableWood.Right > MiniTableTheme.FeltPanel.Right
                && MiniTableTheme.TableWood.Bottom > MiniTableTheme.FeltPanel.Bottom,
                "ahşap masa çuhayı dört yandan çerçeveler");
        }

        [Test]
        public void GameArt1_ShellInfoCards_ThreeCreamCardsAndGoldCheatHint()
        {
            UiLayoutRect strip = StreetMiniTableLayout.ShellInfoStrip;
            Assert.AreEqual(4, StreetMiniTableLayout.ShellInfoColumnCount);
            Color cardCream = new Color32(0xF5, 0xEA, 0xD2, 0xFF);
            Color hintBg = UiTheme.Navy900;
            AssertContrast(MiniTableTheme.InfoCardInk, cardCream, 7f, "kart değeri / krem kart");
            AssertContrast(MiniTableTheme.InfoCardLabelInk, cardCream, 4.5f, "kart etiketi / krem kart");
            AssertContrast(UiTheme.Green700, cardCream, 4.5f, "3.15× yeşil / krem kart");
            AssertContrast(UiTheme.Red700, cardCream, 4.5f, "0 kırmızı / krem kart");
            AssertContrast(UiTheme.Gold400, hintBg, 4.5f, "CHEAT altın / koyu");
            AssertContrast(UiTheme.Light100, hintBg, 4.5f, "ipucu krem / koyu");
            AssertContrast(ShellIconGlyph(0), ShellIconColor(0), 4.5f, "ikon 0 glif");
            AssertContrast(ShellIconGlyph(1), ShellIconColor(1), 4.5f, "ikon 1 glif");
            AssertContrast(ShellIconGlyph(2), ShellIconColor(2), 4.5f, "ikon 2 glif");
            AssertContrast(ShellIconGlyph(3), ShellIconColor(3), 4.5f, "ikon 3 glif");
            Assert.That(MiniTableTheme.InfoCardIconSize, Is.InRange(28f, 32f), "ikon 28–32 px");
            Assert.AreEqual(StreetMiniTableLayout.ShellInfoIconSize, MiniTableTheme.InfoCardIconSize,
                "rozet boyutu tek kaynak");

            UiLayoutRect[] cards = new UiLayoutRect[4];
            for (int i = 0; i < 4; i++)
            {
                UiLayoutRect card = MiniTableTheme.InfoCardRect(i);
                cards[i] = card;
                Assert.IsTrue(card.Inside(strip), "bilgi kartı " + i + " şerit içinde");
                Assert.GreaterOrEqual(card.Height, 72f, "kart okunur yükseklik");
                Assert.IsTrue(card.Width >= 240f);
                float textX = card.X + (i == 3 ? 48f : MiniTableTheme.InfoCardTextLeft);
                float textWidth = card.Width - (i == 3 ? 54f : MiniTableTheme.InfoCardTextLeft + 6f);
                Assert.LessOrEqual(EstimateWidth(StreetMiniTableLayout.ShellInfoValues[i],
                    StreetMiniTableLayout.ShellInfoValueFontSize), textWidth, "değer " + i + " sığar");
                Assert.LessOrEqual(EstimateWidth(StreetMiniTableLayout.ShellInfoLabels[i],
                    StreetMiniTableLayout.ShellInfoLabelFontSize), textWidth, "etiket " + i + " sığar");
                if (i > 0)
                {
                    Assert.IsFalse(card.Intersects(cards[i - 1]), "kart " + i + " öncekiyle çakışmaz");
                    Assert.GreaterOrEqual(card.X - cards[i - 1].Right, 12f, "kartlar arası ≥12 px");
                }
            }
            Assert.AreEqual("3 CUPS", StreetMiniTableLayout.ShellInfoValues[0]);
            Assert.AreEqual("Pays 3.15×", StreetMiniTableLayout.ShellInfoValues[1]);
            Assert.AreEqual("Pays 0×", StreetMiniTableLayout.ShellInfoValues[2]);
            Assert.AreEqual("CHEAT", StreetMiniTableLayout.ShellInfoValues[3]);
        }

        [Test]
        public void GameArt1_CrapsDice_64pxInWoodenTray_BigGoldSum()
        {
            Assert.That(MiniTableTheme.DieSize, Is.InRange(56f, 64f), "zarlar 56–64 px");
            Assert.AreEqual(64f, MiniTableTheme.DieSize, 0.01f);
            UiLayoutRect visual = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.VisualRoot.Width,
                StreetMiniTableLayout.VisualRoot.Height);
            UiLayoutRect feltInner = new UiLayoutRect(10f, 10f,
                StreetMiniTableLayout.VisualRoot.Width - 20f, StreetMiniTableLayout.VisualRoot.Height - 20f);
            UiLayoutRect tray = MiniTableTheme.DiceTrayRect;
            UiLayoutRect die1 = MiniTableTheme.Dice1Rect;
            UiLayoutRect die2 = MiniTableTheme.Dice2Rect;
            Assert.IsTrue(tray.Inside(feltInner), "ahşap zar tepsisi çuha içinde");
            Assert.IsTrue(die1.Inside(tray), "1. zar tepside");
            Assert.IsTrue(die2.Inside(tray), "2. zar tepside");
            Assert.IsFalse(die1.Intersects(die2), "zarlar çakışmaz");
            Assert.AreEqual(die1.Width, MiniTableTheme.DieSize, 0.01f);
            Assert.AreEqual(die2.Height, MiniTableTheme.DieSize, 0.01f);
            Assert.Less(die1.X + die1.Width * 0.5f, die2.X + die2.Width * 0.5f, "zarlar yan yana");
            Assert.AreEqual(560f, die1.X + die1.Width * 0.5f + 44f, 0.05f);
            // Sonuç toplamı: merkezde büyük altın (38 px), UNDER/OVER kapsüllerinin üstünde.
            float sumCenterY = 150f + 52f;
            UiLayoutRect sumRect = new UiLayoutRect(560f - 280f, sumCenterY - 25f, 560f, 50f);
            UiLayoutRect under = new UiLayoutRect(StreetMiniTableLayout.UnderButton.X,
                StreetMiniTableLayout.UnderButton.Y, StreetMiniTableLayout.UnderButton.Width,
                StreetMiniTableLayout.UnderButton.Height);
            UiLayoutRect over = new UiLayoutRect(StreetMiniTableLayout.OverButton.X,
                StreetMiniTableLayout.OverButton.Y, StreetMiniTableLayout.OverButton.Width,
                StreetMiniTableLayout.OverButton.Height);
            Assert.IsTrue(sumRect.Inside(visual), "toplam görsel kökte");
            Assert.IsFalse(sumRect.Intersects(under), "toplam UNDER kapsülüne binmez");
            Assert.IsFalse(sumRect.Intersects(over), "toplam OVER kapsülüne binmez");
            Assert.GreaterOrEqual(under.Y - sumRect.Bottom, 4f, "toplam ile kapsüller arası nefes");
            Assert.AreEqual(MiniTableTheme.DiceResultFontSize, 38f, 0.01f, "sonuç zarı büyük altın 38 px");
            Assert.GreaterOrEqual(MiniTableTheme.DiceResultFontSize, 28f);
            AssertContrast(MiniTableTheme.GoldBright, MiniTableTheme.FeltDeep, 4.5f, "altın toplam / koyu çuha");
        }

        [Test]
        public void GameArt1_AllButtonsAccessible_Within1920x1080_NoOverlap()
        {
            UiLayoutRect safe = StreetMiniTableLayout.SafeContent;
            var buttons = new List<KeyValuePair<string, UiLayoutRect>>
            {
                new KeyValuePair<string, UiLayoutRect>("Close", StreetMiniTableLayout.CloseButton),
                new KeyValuePair<string, UiLayoutRect>("BetMinus", StreetMiniTableLayout.BetMinusButton),
                new KeyValuePair<string, UiLayoutRect>("BetPlus", StreetMiniTableLayout.BetPlusButton),
                new KeyValuePair<string, UiLayoutRect>("StartHand", StreetMiniTableLayout.StartHandButton),
                new KeyValuePair<string, UiLayoutRect>("Cheat", StreetMiniTableLayout.CheatButton)
            };
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
                buttons.Add(new KeyValuePair<string, UiLayoutRect>("Chip" + i, StreetMiniTableLayout.ChipRect(i)));
            UiLayoutRect visual = StreetMiniTableLayout.VisualRoot;
            buttons.Add(new KeyValuePair<string, UiLayoutRect>("Under",
                new UiLayoutRect(visual.X + StreetMiniTableLayout.UnderButton.X,
                    visual.Y + StreetMiniTableLayout.UnderButton.Y,
                    StreetMiniTableLayout.UnderButton.Width, StreetMiniTableLayout.UnderButton.Height)));
            buttons.Add(new KeyValuePair<string, UiLayoutRect>("Over",
                new UiLayoutRect(visual.X + StreetMiniTableLayout.OverButton.X,
                    visual.Y + StreetMiniTableLayout.OverButton.Y,
                    StreetMiniTableLayout.OverButton.Width, StreetMiniTableLayout.OverButton.Height)));
            UiLayoutRect actions = StreetMiniTableLayout.ActionsRoot;
            for (int count = 1; count <= 3; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    UiLayoutRect local = StreetMiniTableLayout.ActionButtonRect(i, count, false);
                    UiLayoutRect r = new UiLayoutRect(actions.X + local.X, actions.Y + local.Y, local.Width, local.Height);
                    Assert.IsTrue(r.Inside(safe), "aksiyon düğmesi " + count + "/" + i + " güvenli içerikte");
                    Assert.GreaterOrEqual(r.Width, 44f);
                    Assert.GreaterOrEqual(r.Height, 44f);
                }
            }
            UiLayoutRect roll = StreetMiniTableLayout.ActionButtonRect(0, 1, true);
            Assert.GreaterOrEqual(roll.Width, 240f, "Roll büyük yeşil kapsül");
            Assert.GreaterOrEqual(roll.Height, 52f);

            UiLayoutRect screen = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.ScreenWidth,
                StreetMiniTableLayout.ScreenHeight);
            for (int i = 0; i < buttons.Count; i++)
            {
                UiLayoutRect r = buttons[i].Value;
                Assert.GreaterOrEqual(r.Width, 44f, buttons[i].Key + " dokunma genişliği ≥44");
                Assert.GreaterOrEqual(r.Height, 44f, buttons[i].Key + " dokunma yüksekliği ≥44");
                Assert.IsTrue(StreetMiniTableLayout.ToScreen(r).Inside(screen), buttons[i].Key + " 1920x1080 içinde");
                if (buttons[i].Key == "Under" || buttons[i].Key == "Over" || buttons[i].Key == "Close") continue;
                Assert.IsTrue(r.Inside(safe), buttons[i].Key + " güvenli içerikte");
                for (int j = i + 1; j < buttons.Count; j++)
                {
                    if (buttons[j].Key == "Under" || buttons[j].Key == "Over") continue;
                    Assert.IsFalse(r.Intersects(buttons[j].Value),
                        buttons[i].Key + " x " + buttons[j].Key + " çakışmaz");
                }
            }
            // Bet yazısı ve maks/min/cash çipi komşu düğmelere binmez.
            Assert.IsFalse(StreetMiniTableLayout.BetText.Intersects(StreetMiniTableLayout.BetMinusButton));
            Assert.IsFalse(StreetMiniTableLayout.BetText.Intersects(StreetMiniTableLayout.BetPlusButton));
            Assert.IsFalse(StreetMiniTableLayout.MaxBetText.Intersects(StreetMiniTableLayout.ChipRect(0)));
            Assert.IsFalse(StreetMiniTableLayout.MaxBetText.Intersects(StreetMiniTableLayout.BetMinusButton));
        }

        [Test]
        public void GameArt1_TextFits_NoTruncation_AllLabels()
        {
            // Başlık / alt başlık / bilgi satırı / bahis / düğmeler / kartlar.
            Assert.LessOrEqual(EstimateWidth("SHELL GAME", StreetMiniTableLayout.TitleFontSize, 3f),
                StreetMiniTableLayout.Title.Width - 16f);
            Assert.LessOrEqual(EstimateWidth("3 CUPS · ONE PEARL", StreetMiniTableLayout.SubtitleFontSize, 2.2f),
                StreetMiniTableLayout.Subtitle.Width - 12f);
            Assert.LessOrEqual(EstimateWidth("Shell box · bet $10–$500 · catch risk Medium (~12%)",
                StreetMiniTableLayout.InfoFontSize), StreetMiniTableLayout.InfoText.Width - 16f);
            Assert.LessOrEqual(EstimateWidth("BET $500", StreetMiniTableLayout.BetFontSize, 1f),
                StreetMiniTableLayout.BetText.Width - 6f);
            Assert.LessOrEqual(EstimateWidth("Max $125 · min $10 · cash $12,500",
                StreetMiniTableLayout.MaxBetFontSize), StreetMiniTableLayout.MaxBetText.Width - 8f);
            Assert.LessOrEqual(EstimateWidth("START HAND", 24f),
                StreetMiniTableLayout.StartHandButton.Width - 42f - 12f);
            Assert.LessOrEqual(EstimateWidth("CHEAT (KEYBOARD)", 21f),
                StreetMiniTableLayout.CheatButton.Width - 42f - 10f);
            for (int i = 0; i < MiniTableTheme.BetChipLabels.Length; i++)
                Assert.LessOrEqual(EstimateWidth(MiniTableTheme.BetChipLabels[i], MiniTableTheme.BetChipLabelFontSize),
                    MiniTableTheme.BetChipSize - 8f, "fiş değeri " + MiniTableTheme.BetChipLabels[i] + " sığar");
            Assert.LessOrEqual(EstimateWidth("Pick a cup to lift.", StreetMiniTableLayout.ShellPromptFontSize),
                StreetMiniTableLayout.ShellPrompt.Width - 16f);
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.CrapsUnderLabel, StreetMiniTableLayout.GuessFontSize),
                StreetMiniTableLayout.UnderButton.Width - 40f - 10f);
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.CrapsOverLabel, StreetMiniTableLayout.GuessFontSize),
                StreetMiniTableLayout.OverButton.Width - 40f - 10f);
            Assert.LessOrEqual(EstimateWidth("Result: Lose · payout $0 · net -$500", StreetMiniTableLayout.ResultFontSize),
                StreetMiniTableLayout.ResultText.Width - 8f);
            for (int i = 0; i < StreetMiniTableLayout.ShellInfoColumnCount; i++)
            {
                UiLayoutRect card = MiniTableTheme.InfoCardRect(i);
                float textWidth = card.Width - (i == 3 ? 54f : MiniTableTheme.InfoCardTextLeft + 6f);
                Assert.LessOrEqual(EstimateWidth(StreetMiniTableLayout.ShellInfoValues[i],
                    StreetMiniTableLayout.ShellInfoValueFontSize), textWidth);
                Assert.LessOrEqual(EstimateWidth(StreetMiniTableLayout.ShellInfoLabels[i],
                    StreetMiniTableLayout.ShellInfoLabelFontSize), textWidth);
            }
        }

        private static Color ShellIconColor(int index)
        {
            switch (index)
            {
                case 1: return UiTheme.Green500;
                case 2: return UiTheme.Red600;
                default: return UiTheme.Gold400;
            }
        }

        private static Color ShellIconGlyph(int index)
        {
            return index == 2 ? UiTheme.Cream100 : UiTheme.Ink900;
        }

        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '·' || c == '—' || c == '×' || c == '–') width += 0.60f;
                else if (c == '(' || c == ')' || c == '$' || c == '%') width += 0.52f;
                else if (char.IsUpper(c)) width += 0.68f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.54f;
            }
            return width * fontSize + Mathf.Max(0, text.Length - 1) * spacing;
        }
    }
}
