using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UIG3
{
    /// <summary>
    /// R15 / BUG-R15-02: toast satırı metni kesilmiyor (ellipsis yok). Kısa mesaj
    /// 1 satır, uzun mesaj 2 satıra sarılır; satır ve panel yüksekliği satır
    /// sayısına göre büyür, 3 satırlık kuyruk en kötü durumda (3 × 2 satır)
    /// güvenli 172 px dikdörtgenin içinde kalır ve OBJECTIVES / PLAN / yan
    /// düğmeler / EVENT LOG / öğretici balonuyla çakışmaz.
    /// Satır genişliği/gerçek TTF ölçümü ayrıca tools/qa/test_toast_text_fit.py
    /// (PIL + Barlow-SemiBold.ttf) ile doğrulanır.
    /// </summary>
    [TestFixture]
    public class R15ToastWrapTests
    {
        private static readonly string[] ItemNames =
        {
            "Hi-Lo Table", "Street Craps Table", "Slot Machine", "Wheel of Fortune",
            "Blackjack Table", "Video Poker Machine", "VIP Lounge Table", "Chandelier"
        };

        [Test]
        public void ToastTextArea_IsWideEnoughForTwoLinesAtEighteenPixels()
        {
            Assert.AreEqual(18f, HudLayout.ToastRowFontSize, 0.01f);
            Assert.AreEqual(22f, HudLayout.ToastRowLineHeight, 0.01f, "Barlow SemiBold 18 px satır adımı (108/90×18)");
            // 330 px panel: 2 px iç pay × 2 + 48 px metin solu + 6 px sağ pay = 272 px metin alanı.
            Assert.AreEqual(272f, HudLayout.ToastTextWidth(HudLayout.ToastLeftColumnWidth), 0.01f);
            Assert.AreEqual(193f, HudLayout.ToastTextWidth(HudLayout.ToastModalWidth), 0.01f);
            // 2 satırlık kartın iç yüksekliği iki satır adımına yeter (46 ≥ 43,2).
            float twoLineCard = HudLayout.ToastRowTwoLineHeight - 2f * HudLayout.ToastRowInset;
            Assert.GreaterOrEqual(twoLineCard, 2f * HudLayout.ToastRowLineHeight, "iki satır karta sığar");
            Assert.GreaterOrEqual(HudLayout.ToastRowOneLineHeight - 2f * HudLayout.ToastRowInset,
                HudLayout.ToastRowLineHeight + 6f, "tek satırlık kartta nefes var");
            // Satır içi: metin madalyonun sağında, sağ paydan önce biter; taşma yok.
            Assert.Greater(HudLayout.ToastTextLeft, HudLayout.ToastIconLeft + HudLayout.ToastIconSize);
            Assert.Less(HudLayout.ToastTextLeft + HudLayout.ToastTextWidth(330f) + HudLayout.ToastTextRightInset,
                HudLayout.ToastLeftColumnWidth);
        }

        [Test]
        public void ToastWrapLineCount_ShortIsOneLineLongWrapsToTwoAndNeverMore()
        {
            Assert.AreEqual(1, HudLayout.ToastWrapLineCount("Hired."));
            Assert.AreEqual(1, HudLayout.ToastWrapLineCount(""));
            Assert.AreEqual(1, HudLayout.ToastWrapLineCount(null));
            Assert.AreEqual(1, HudLayout.ToastWrapLineCount("Placed Hi-Lo Table (Standard)."));
            Assert.AreEqual(2, HudLayout.ToastWrapLineCount("Blocked by trash — clean it up first"));
            Assert.AreEqual(2, HudLayout.ToastWrapLineCount(PlacementFeedback.Occupied));
            Assert.AreEqual(2, HudLayout.ToastWrapLineCount("Outside the room — pick a spot inside"));
            // QA sürücüsünün uzun diag mesajı dahil hiçbir metin 2 satırı aşmaz (tavan 2).
            Assert.AreEqual(2, HudLayout.ToastWrapLineCount(
                "Cannot place here (overlap). Press R to rotate or Esc to cancel."));
            Assert.AreEqual(2, HudLayout.ToastWrapLineCount(new string('x', 300)));
            Assert.AreEqual(HudLayout.ToastMaxLines, HudLayout.ToastWrapLineCount(new string('x', 300)));
            // Hiçbir toast metni ellipsis karakteri taşımaz (kesme yok).
            Assert.IsFalse(PlacementFeedback.Occupied.Contains("…"));
            Assert.IsFalse(PlacementFeedback.BlockedByTrash.Contains("…"));
        }

        [Test]
        public void ToastRowHeights_GrowWithLineCount()
        {
            Assert.AreEqual(44f, HudLayout.ToastRowHeight(1), 0.01f);
            Assert.AreEqual(50f, HudLayout.ToastRowHeight(2), 0.01f);
            Assert.AreEqual(50f, HudLayout.ToastRowHeight(5), 0.01f, "tavan 2 satır");
            Assert.AreEqual(HudLayout.ToastRowHeight(1), HudLayout.ToastRowHeight(0), 0.01f);

            // Tek mesajlık (yerleştirme) kart: 1 satır 56, 2 satır 62 px.
            Assert.AreEqual(56f, HudLayout.SingleToastHeight("Hired."), 0.01f);
            Assert.AreEqual(62f, HudLayout.SingleToastHeight("Blocked by trash — clean it up first"), 0.01f);
            Assert.AreEqual(62f, HudLayout.SingleToastHeight(
                "Cannot place here (overlap). Press R to rotate or Esc to cancel."), 0.01f);
            Assert.AreEqual(1, HudLayout.SingleToastLineCount("Hired."));
            Assert.AreEqual(2, HudLayout.SingleToastLineCount(
                "Cannot place here (overlap). Press R to rotate or Esc to cancel."));

            // Kuyruk panelleri: 3 × 1 satır 152, karışık 164, 3 × 2 satır 170 px.
            Assert.AreEqual(152f, HudLayout.ToastPanelHeight(new[] { 1, 1, 1 }, 3), 0.01f);
            Assert.AreEqual(164f, HudLayout.ToastPanelHeight(new[] { 2, 1, 2 }, 3), 0.01f);
            Assert.AreEqual(170f, HudLayout.ToastPanelHeight(new[] { 2, 2, 2 }, 3), 0.01f);
            Assert.AreEqual(170f, HudLayout.ToastMaxPanelHeight(), 0.01f);
            Assert.LessOrEqual(HudLayout.ToastMaxPanelHeight(), HudLayout.ToastLeftColumnHeight,
                "en kötü durum panel yüksekliği güvenli 172 px dikdörtgene sığar");
            Assert.LessOrEqual(HudLayout.ToastMaxPanelHeight(),
                HudLayout.TutorialBubbleDefaultRect().y - HudLayout.ToastLeftColumnTop,
                "2 satırlık panel varsayılan öğretici balonunun üstünde kalır");
        }

        [Test]
        public void TwoLineToastPanel_AtWorstCase_OverlapsNoHudElement()
        {
            float maxHeight = HudLayout.ToastMaxPanelHeight();
            Rect leftBase = HudLayout.ToastRect(HudLayout.ToastPlacement.LeftColumn);
            Rect left = HudLayout.TopLeftRect(leftBase.x, leftBase.y, leftBase.width, maxHeight);
            Assert.IsTrue(HudLayout.IsOnScreen(left, 16f), "2 satırlık panel ekranda");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.ObjectivesCardRect()), "x OBJECTIVES");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.EventLogCardRect(HudLayout.EventLogVisibleRows)),
                "x EVENT LOG");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.PlanPanelRect()), "x PLAN paneli");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.BuildActionBarRect()), "x aksiyon çubuğu");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.SideChromeButtonRect(0)), "x Wardrobe");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.SideChromeButtonRect(1)), "x Staff");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMinHeight)),
                "x mekân öğretici balonu");
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.TutorialBubbleDefaultRect()),
                "x varsayılan öğretici balonu");
            Assert.Less(left.y + left.height, HudLayout.SideChromeButtonRect(0).y, "yan düğmelerin üstünde kalır");
            Assert.Less(left.y + left.height, HudLayout.TutorialBubbleDefaultRect().y, "balonun üstünde kalır");

            // Diğer güvenli konumlarda da 2 satırlık panel tanımlı dikdörtgenin içinde kalır.
            HudLayout.ToastPlacement[] placements =
            {
                HudLayout.ToastPlacement.TopRight, HudLayout.ToastPlacement.ModalColumn,
                HudLayout.ToastPlacement.CityMap
            };
            for (int i = 0; i < placements.Length; i++)
            {
                Rect baseRect = HudLayout.ToastRect(placements[i]);
                Assert.LessOrEqual(maxHeight, baseRect.height + 0.01f,
                    placements[i] + " panel yüksekliği güvenli dikdörtgene sığar");
                Rect grown = HudLayout.TopLeftRect(baseRect.x, baseRect.y, baseRect.width, maxHeight);
                Assert.IsTrue(HudLayout.IsOnScreen(grown, 16f), placements[i] + " ekranda");
            }
            Rect topRight = HudLayout.TopLeftRect(HudLayout.ToastTopRightLeft, HudLayout.ToastTopRightTop,
                HudLayout.ToastTopRightWidth, maxHeight);
            Assert.IsFalse(HudLayout.Overlaps(topRight, HudLayout.CapsuleGroupRect()));
            Assert.IsFalse(HudLayout.Overlaps(topRight, HudLayout.CityRankBadgeRect()));
            Assert.IsFalse(HudLayout.Overlaps(topRight, HudLayout.ObjectivesCardRect()));
        }

        [Test]
        public void PlacementFeedback_TextsStayShortEnoughForTwoLineToast()
        {
            string[] codes = { "blocked_by_trash", "overlap", "out_of_bounds", "tier_locked",
                "power_limit_exceeded", "insufficient_cash", "placement_not_found", "unknown_code", "" };
            var messages = new List<string>();
            for (int i = 0; i < codes.Length; i++)
            {
                messages.Add(PlacementFeedback.ForInvalidPlacement(codes[i], false));
                messages.Add(PlacementFeedback.ForInvalidPlacement(codes[i], true));
                for (int n = 0; n < ItemNames.Length; n++)
                {
                    messages.Add(PlacementFeedback.ForFailure(codes[i], ItemNames[n], false));
                    messages.Add(PlacementFeedback.ForFailure(codes[i], ItemNames[n], true));
                    messages.Add(PlacementFeedback.Placed(ItemNames[n], "Standard"));
                    messages.Add(PlacementFeedback.Placed(ItemNames[n], "Luxury"));
                    messages.Add(PlacementFeedback.Moved(ItemNames[n]));
                    messages.Add(PlacementFeedback.Rotated(ItemNames[n]));
                }
            }
            for (int i = 0; i < messages.Count; i++)
            {
                string text = messages[i];
                Assert.IsFalse(string.IsNullOrEmpty(text));
                Assert.IsFalse(text.Contains("_"), "ham anahtar yok: " + text);
                Assert.IsFalse(text.Contains("…"), "ellipsis yok: " + text);
                Assert.LessOrEqual(text.Length, 50, "mesaj kısa: " + text);
                Assert.LessOrEqual(HudLayout.ToastWrapLineCount(text), HudLayout.ToastMaxLines,
                    "en fazla 2 satır: " + text);
            }
            Assert.AreEqual("Blocked: overlap — rotate (R) or cancel (Esc)", PlacementFeedback.Occupied);
            Assert.AreEqual("Blocked by trash — clean it up first", PlacementFeedback.BlockedByTrash);
            Assert.AreEqual("Outside the room — pick a spot inside", PlacementFeedback.OutOfBounds);
            Assert.LessOrEqual(PlacementFeedback.Occupied.Length, 45);
        }
    }
}
