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
                "Higher %63 x1.67", "Lower %37 x3.35", "Cash out $30", "Roll dice", "Call it"
            };
            for (int i = 0; i < labels.Length; i++)
            {
                Color bg = StreetMiniTableView.ActionButtonBackground(labels[i]);
                Color fg = StreetMiniTableView.ActionButtonForeground(labels[i]);
                AssertContrast(fg, bg, 4.5f, labels[i]);
            }

            // VP8-17 / BUG-R9-04: Higher yeşil üzerine koyu mürekkep (beyaz değil).
            Assert.AreEqual(UiTheme.Green500, StreetMiniTableView.ActionButtonBackground("Higher %63 x1.67"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Higher %63 x1.67"));
            Assert.Less(UiTheme.ContrastRatio(Color.white, UiTheme.Green500), 4.5f,
                "beyaz/yeşil 2.7:1 kabul edilemez");

            Assert.AreEqual(UiTheme.Red600, StreetMiniTableView.ActionButtonBackground("Lower %37 x3.35"));
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.ActionButtonForeground("Lower %37 x3.35"));
            Assert.AreEqual(UiTheme.Gold400, StreetMiniTableView.ActionButtonBackground("Cash out $30"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Cash out $30"));
            Assert.AreEqual(UiTheme.Green500, StreetMiniTableView.ActionButtonBackground("Roll dice"));
            Assert.AreEqual(UiTheme.Ink900, StreetMiniTableView.ActionButtonForeground("Roll dice"));
            Assert.AreEqual(UiTheme.Navy700, StreetMiniTableView.ActionButtonBackground("Call it"));
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.ActionButtonForeground("Call it"));

            // START HAND kilitliyken de koyu metin yeşil üzerinde okunur kalır.
            Color disabledGreen = new Color(
                UiTheme.Green500.r * StreetMiniTableView.DisabledGreenTint.r,
                UiTheme.Green500.g * StreetMiniTableView.DisabledGreenTint.g,
                UiTheme.Green500.b * StreetMiniTableView.DisabledGreenTint.b, 1f);
            AssertContrast(UiTheme.Ink900, disabledGreen, 4.5f, "START HAND disabled");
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
            for (int i = 0; i < StreetMiniTableLayout.ChipCount; i++)
            {
                UiLayoutRect chip = StreetMiniTableLayout.ChipRect(i);
                Assert.IsTrue(chip.Inside(safe), "fiş " + i + " güvenli içerikte");
                Assert.GreaterOrEqual(chip.Width, 88f);
                Assert.GreaterOrEqual(chip.Height, 52f);
                if (i > 0)
                    Assert.IsFalse(chip.Intersects(StreetMiniTableLayout.ChipRect(i - 1)), "fiş " + i + " çakışmaz");
            }
            Assert.Greater(StreetMiniTableLayout.ChipRect(0).X, StreetMiniTableLayout.BetPlusButton.Right);
            Assert.Less(StreetMiniTableLayout.ChipRect(3).Right, StreetMiniTableLayout.StartHandButton.X - 40f);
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
            UiLayoutRect close = StreetMiniTableLayout.CloseButton;
            Assert.GreaterOrEqual(band.Y, StreetLayout.TableFrameBorder);
            Assert.IsTrue(title.Inside(band), "başlık bant içinde");
            Assert.GreaterOrEqual(title.Y, StreetLayout.TableFrameBorder, "başlık altın çerçevenin altında");
            Assert.IsTrue(close.Inside(band), "kapatma düğmesi bant içinde");
            Assert.IsFalse(title.Intersects(close), "başlık x kapatma");
            Assert.GreaterOrEqual(title.Height, StreetMiniTableLayout.TitleFontSize * 1.3f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.TitleFontSize, 22f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.InfoText.Y, band.Bottom + 4f);
            Assert.IsTrue(band.Inside(StreetMiniTableLayout.SafeContent));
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
                StreetLayout.PlayBalloonFontSize, StreetLayout.HintFontSize
            };
            for (int i = 0; i < sizes.Length; i++)
                Assert.GreaterOrEqual(sizes[i], 16f, "metin boyutu " + i);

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
    }
}
