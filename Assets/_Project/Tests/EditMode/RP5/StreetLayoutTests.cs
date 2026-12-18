using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// BUG-R7-06/10/11 ve VP7-07/08/09/10/11 doğrulaması: sokak yerleşiminin
    /// 1920x1080 sınır kutuları çakışmaz, etiket/tooltip/balon/HUD bantları
    /// ayrıdır, karakterler ayak çizgisiyle zemine basar ve arka plan kamerayı
    /// tamamen kaplar. Tüm değerler üretimde kullanılan StreetLayout'tan gelir.
    /// </summary>
    public class StreetLayoutTests
    {
        private struct NamedRect
        {
            public string Name;
            public Rect Rect;
        }

        private static NamedRect N(string name, Rect rect)
        {
            return new NamedRect { Name = name, Rect = rect };
        }

        private static List<NamedRect> CollectVisibleRects()
        {
            var list = new List<NamedRect>
            {
                N("HUD.Licensed", HudLayout.LicensedBadgeRect()),
                N("HUD.Capsule", HudLayout.CapsuleGroupRect()),
                N("HUD.CityRank", HudLayout.CityRankBadgeRect()),
                N("HUD.Objectives", HudLayout.ObjectivesCardRect()),
                N("HUD.Toolbar", HudLayout.ToolbarRect()),
                N("HUD.Speed", HudLayout.SpeedBarRect()),
                N("HUD.Paused", HudLayout.PausedBadgeTopLeftRect()),
                N("Street.NightPanel", StreetLayout.NightPanelRect),
                N("Street.Hint", StreetLayout.HintRect),
                N("Street.Bubble", StreetLayout.BubbleRect),
                N("Necmi.Label", StreetLayout.NecmiLabelRect),
                N("Necmi.Npc", StreetLayout.NecmiNpcVisibleRect)
            };
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout spot = StreetLayout.For(kinds[i]);
                string prefix = kinds[i].ToString();
                list.Add(N(prefix + ".Prop", spot.PropVisibleRect));
                list.Add(N(prefix + ".Npc", spot.NpcVisibleRect));
                list.Add(N(prefix + ".Label", spot.LabelRect));
                list.Add(N(prefix + ".Tooltip", spot.TooltipRect));
            }
            return list;
        }

        [Test]
        public void VisibleLabelsTooltipsBubbleAndHudNeverOverlap()
        {
            List<NamedRect> rects = CollectVisibleRects();
            for (int i = 0; i < rects.Count; i++)
            {
                for (int j = i + 1; j < rects.Count; j++)
                {
                    // Tooltip'ler hover'a ozeldir; ayni anda yalniz biri gorunur
                    // (StreetSpotView digerlerini gizli tutar), bu yuzden iki
                    // tooltip'in ayni anda cakismamasi beklenmez.
                    if (rects[i].Name.EndsWith(".Tooltip") && rects[j].Name.EndsWith(".Tooltip")) continue;
                    Assert.IsFalse(HudLayout.Overlaps(rects[i].Rect, rects[j].Rect),
                        rects[i].Name + " overlaps " + rects[j].Name + " (" + rects[i].Rect + " x " + rects[j].Rect + ")");
                }
            }
        }

        [Test]
        public void VisibleElementsStayInsideSafeScreenMargins()
        {
            List<NamedRect> rects = CollectVisibleRects();
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.IsTrue(HudLayout.IsOnScreen(rects[i].Rect, 8f),
                    rects[i].Name + " off screen: " + rects[i].Rect);
            }
            Rect[] own =
            {
                StreetLayout.HintRect, StreetLayout.BubbleRect, StreetLayout.NightPanelRect,
                StreetLayout.NecmiLabelRect, StreetLayout.NecmiNpcVisibleRect
            };
            for (int i = 0; i < own.Length; i++)
                Assert.IsTrue(HudLayout.IsOnScreen(own[i], 16f), "own rect margin " + own[i]);
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.IsTrue(HudLayout.IsOnScreen(s.LabelRect, 16f), kinds[i] + " label margin");
                Assert.IsTrue(HudLayout.IsOnScreen(s.TooltipRect, 16f), kinds[i] + " tooltip margin");
            }
        }

        [Test]
        public void TooltipsUseVp7SizeAndNeverSitOnLabelsSpritesOrBubble()
        {
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.AreEqual(360f, s.TooltipRect.width, 0.01f, kinds[i] + " tooltip width");
                Assert.AreEqual(132f, s.TooltipRect.height, 0.01f, kinds[i] + " tooltip height");
                Assert.AreEqual(360f, StreetLayout.TooltipWidth, 0.01f);
                Assert.AreEqual(132f, StreetLayout.TooltipHeight, 0.01f);
                Assert.IsFalse(HudLayout.Overlaps(s.TooltipRect, s.LabelRect), kinds[i] + " tooltip x own label");
                Assert.IsFalse(HudLayout.Overlaps(s.TooltipRect, StreetLayout.NecmiLabelRect), kinds[i] + " tooltip x Necmi label");
                Assert.IsFalse(HudLayout.Overlaps(s.TooltipRect, StreetLayout.BubbleRect), kinds[i] + " tooltip x bubble");
                Assert.IsFalse(HudLayout.Overlaps(s.TooltipRect, s.NpcVisibleRect), kinds[i] + " tooltip x own npc");
                Assert.IsFalse(HudLayout.Overlaps(s.TooltipRect, s.PropVisibleRect), kinds[i] + " tooltip x own prop");
            }
        }

        [Test]
        public void CharactersAndPropsAreAnchoredOnTheGroundWithContactShadows()
        {
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.AreEqual(0f, s.NpcVisibleRect.yMax - s.NpcGround.y, 0.05f, kinds[i] + " npc feet on ground");
                Assert.AreEqual(0f, s.PropVisibleRect.yMax - s.PropGround.y, 0.05f, kinds[i] + " prop base on ground");
                Assert.GreaterOrEqual(s.NpcShadowRect.yMax, s.NpcGround.y - 0.01f, kinds[i] + " npc shadow under feet");
                Assert.LessOrEqual(s.NpcShadowRect.yMin, s.NpcGround.y, kinds[i] + " npc shadow under feet");
                Assert.AreEqual(s.NpcGround.x, s.NpcShadowRect.center.x, 0.05f, kinds[i] + " npc shadow centered");
                Assert.GreaterOrEqual(s.PropShadowRect.yMax, s.PropGround.y - 0.01f, kinds[i] + " prop shadow");
                Assert.AreEqual(s.PropGround.x, s.PropShadowRect.center.x, 0.05f, kinds[i] + " prop shadow centered");
                Assert.IsTrue(Contains(s.PropRect, s.PropVisibleRect), kinds[i] + " prop visible within sprite rect");
                Assert.IsTrue(Contains(s.NpcRect, s.NpcVisibleRect), kinds[i] + " npc visible within sprite rect");
            }
            Assert.AreEqual(0f, StreetLayout.NecmiNpcVisibleRect.yMax - 690f, 0.05f, "Necmi feet on ground");
            Assert.GreaterOrEqual(StreetLayout.NecmiShadowRect.yMax, 689.99f, "Necmi shadow under feet");
            Assert.AreEqual(1011f, StreetLayout.NecmiShadowRect.center.x, 0.05f);
            Assert.AreEqual(128f, StreetLayout.NecmiNpcRect.height, 0.01f);
        }

        [Test]
        public void CharacterHeightsAndScalesStayInsideVisualGateBand()
        {
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.GreaterOrEqual(s.NpcVisibleRect.height, 82f, kinds[i] + " chibi height min");
                Assert.LessOrEqual(s.NpcVisibleRect.height, 110.5f, kinds[i] + " chibi height max");
                Assert.AreEqual(96f, s.NpcRect.width, 0.01f);
                Assert.AreEqual(128f, s.NpcRect.height, 0.01f);
                Assert.Less(s.NpcVisibleRect.width, s.NpcVisibleRect.height, kinds[i] + " chibi proportions");
            }
            Assert.GreaterOrEqual(StreetLayout.NecmiNpcVisibleRect.height, 82f);
            Assert.LessOrEqual(StreetLayout.NecmiNpcVisibleRect.height, 110.5f);
            Assert.AreEqual(0.75f, StreetLayout.CharacterDisplayWidth / StreetLayout.CharacterDisplayHeight, 0.001f);
        }

        [Test]
        public void ClickRectsAreDisjointContainTheirSpotAndStayOnScreen()
        {
            var clicks = new List<NamedRect>();
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.IsTrue(HudLayout.IsOnScreen(s.ClickRect, 8f), kinds[i] + " click on screen");
                Assert.IsTrue(Contains(s.ClickRect, s.PropVisibleRect), kinds[i] + " click contains prop");
                Assert.IsTrue(Contains(s.ClickRect, s.NpcVisibleRect), kinds[i] + " click contains npc");
                Assert.IsTrue(Contains(s.ClickRect, s.LabelRect), kinds[i] + " click contains label");
                clicks.Add(N(kinds[i].ToString(), s.ClickRect));
            }
            for (int i = 0; i < clicks.Count; i++)
            {
                for (int j = i + 1; j < clicks.Count; j++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(clicks[i].Rect, clicks[j].Rect),
                        clicks[i].Name + " click overlaps " + clicks[j].Name + " click");
                }
            }
            // Bir noktanın tıklama alanı diğer noktanın etiketine/chibi'sine binmez.
            var visible = CollectVisibleRects();
            for (int i = 0; i < kinds.Length; i++)
            {
                Rect click = StreetLayout.For(kinds[i]).ClickRect;
                for (int v = 0; v < visible.Count; v++)
                {
                    string n = visible[v].Name;
                    bool own = n.StartsWith(kinds[i].ToString() + ".");
                    if (own || n.EndsWith(".Tooltip") || n.StartsWith("HUD.") || n == "Street.Hint"
                        || n == "Street.Bubble" || n == "Necmi.Label" || n == "Necmi.Npc") continue;
                    Assert.IsFalse(HudLayout.Overlaps(click, visible[v].Rect),
                        kinds[i] + " click covers " + n);
                }
            }
        }

        [Test]
        public void BubbleMatchesSafeStreetSlotAndStaysClearOfLabelsAndHud()
        {
            Rect bubble = StreetLayout.BubbleRect;
            Rect tutorialDefault = HudLayout.TutorialBubbleDefaultRect();
            Assert.AreEqual(tutorialDefault.x, bubble.x, 0.01f);
            Assert.AreEqual(tutorialDefault.y, bubble.y, 0.01f);
            Assert.AreEqual(tutorialDefault.width, bubble.width, 0.01f);
            Assert.AreEqual(tutorialDefault.height, bubble.height, 0.01f);
            Assert.LessOrEqual(bubble.width, 860.01f);
            Assert.LessOrEqual(bubble.height, 226.01f);
            Assert.IsFalse(HudLayout.Overlaps(bubble, HudLayout.ToolbarRect()));
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.NightPanelRect));
            Assert.IsFalse(HudLayout.Overlaps(bubble, HudLayout.ObjectivesCardRect()));
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.HintRect));
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame, GameKind.HighCard };
            for (int i = 0; i < kinds.Length; i++)
            {
                StreetSpotLayout s = StreetLayout.For(kinds[i]);
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.LabelRect), kinds[i] + " bubble x label");
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.TooltipRect), kinds[i] + " bubble x tooltip");
                Assert.IsFalse(HudLayout.Overlaps(bubble, s.NpcVisibleRect), kinds[i] + " bubble x npc");
            }
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.NecmiLabelRect));
            Assert.IsFalse(HudLayout.Overlaps(bubble, StreetLayout.NecmiNpcVisibleRect));
        }

        [Test]
        public void HintPillIsSlimAndSitsUnderObjectives()
        {
            Rect hint = StreetLayout.HintRect;
            Rect objectives = HudLayout.ObjectivesCardRect();
            Assert.IsFalse(HudLayout.Overlaps(hint, objectives));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.CapsuleGroupRect()));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.LicensedBadgeRect()));
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.CityRankBadgeRect()));
            Assert.LessOrEqual(hint.width, 360f);
            Assert.LessOrEqual(hint.height, 42f);
            // FIX-13: OBJECTIVES kartıyla aynı sol hizada ve 8 px nefesle hemen altında.
            Assert.AreEqual(objectives.x, hint.x, 0.01f);
            Assert.AreEqual(objectives.width, hint.width, 0.01f);
            Assert.AreEqual(objectives.yMax + StreetLayout.HintGapFromObjectives, hint.y, 0.01f);
            Assert.GreaterOrEqual(hint.y - objectives.yMax, 4f);
            Assert.LessOrEqual(hint.y - objectives.yMax, 12f);
        }

        [Test]
        public void TableTitleStaysBelowNineSliceFrame()
        {
            Assert.GreaterOrEqual(StreetLayout.TableFrameBorder, 36f);
            Assert.GreaterOrEqual(StreetLayout.TableTitleTop, 24f);
            Assert.GreaterOrEqual(StreetLayout.TableTitleTop + 10f, StreetLayout.TableFrameBorder);
            Assert.Greater(StreetLayout.TableInfoTop, StreetLayout.TableTitleTop + 24f);
            Assert.LessOrEqual(StreetLayout.TableInfoTop + StreetLayout.TableInfoHeight, 106f);
        }

        [Test]
        public void StreetBackgroundCoversCameraWithoutLetterbox()
        {
            Assert.AreEqual(1f, StreetLayout.CoverScale(1920f, 1080f, 1920f, 1080f), 0.0001f);
            Assert.AreEqual(2560f / 1920f, StreetLayout.CoverScale(1920f, 1080f, 2560f, 1080f), 0.0001f);
            Assert.AreEqual(1200f / 1080f, StreetLayout.CoverScale(1920f, 1080f, 1920f, 1200f), 0.0001f);
            Assert.AreEqual(33f / 255f, StreetLayout.BackgroundClearColor.r, 0.002f);
            Assert.AreEqual(42f / 255f, StreetLayout.BackgroundClearColor.g, 0.002f);
            Assert.AreEqual(54f / 255f, StreetLayout.BackgroundClearColor.b, 0.002f);
            Assert.AreEqual(1f, StreetLayout.BackgroundClearColor.a, 0.001f);
        }

        [Test]
        public void StreetHintPillPolicy_HidesWhileTutorialActiveOrComplete_FallbackOnlyWhenTipsDisabled()
        {
            // HCI18-09: statik "Pick a corner to play." kapsülü balon görünürken,
            // tutorial tamamlanmışken veya normal oyunda tekrar etmez; yalnız
            // Ayarlar'da ipuçları kapatıldığında yedek ipucu olarak görünür.
            Assert.IsFalse(TutorialController.ShouldShowStreetHintPill(true, false, true),
                "tutorial balonu açıkken statik kapsül gizli");
            Assert.IsFalse(TutorialController.ShouldShowStreetHintPill(true, false, false),
                "tutorial tamamlanınca/aktifken kapsül gizli (Night 7 dahil)");
            Assert.IsTrue(TutorialController.ShouldShowStreetHintPill(true, true, false),
                "ipuçları ayarlardan kapatılınca yedek ipucu görünür");
            Assert.IsFalse(TutorialController.ShouldShowStreetHintPill(false, true, false),
                "diğer sahnelerde sokak kapsülü yok");
            Assert.IsFalse(TutorialController.ShouldShowStreetHintPill(true, true, true));
            Assert.AreEqual("Pick a corner to play.", TutorialController.StreetHintPillText);
        }

        [Test]
        public void TutorialHintColor_ReachesContrastOnCream()
        {
            float ratio = HouseEdge.UI.Theme.UiTheme.ContrastRatio(
                TutorialController.TutorialHintColor, HouseEdge.UI.Theme.UiTheme.Cream100);
            Assert.GreaterOrEqual(ratio, 7f, "A11Y18-05: tutorial yardımcı satırı kremde ≥7:1 (ölçülen ~8:1)");
            Assert.AreNotEqual(HouseEdge.UI.Theme.UiTheme.Ink600, TutorialController.TutorialHintColor,
                "eski düşük kontrastlı Ink600 kullanılmaz");
        }

        [Test]
        public void TutorialBubblePolicyHidesDuringAnyBlockingOverlay()
        {
            Assert.IsTrue(TutorialController.ShouldShowBubble(true, true, false, false, true, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(false, true, false, false, true, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, false, false, false, true, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, true, false, true, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, false, true, true, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, false, false, false, false));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, false, false, true, true));
        }

        private static bool Contains(Rect outer, Rect inner)
        {
            const float eps = 0.05f;
            return inner.xMin >= outer.xMin - eps && inner.xMax <= outer.xMax + eps
                && inner.yMin >= outer.yMin - eps && inner.yMax <= outer.yMax + eps;
        }
    }
}
