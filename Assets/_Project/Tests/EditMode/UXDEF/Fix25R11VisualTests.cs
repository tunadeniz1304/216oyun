using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-25 (r11) düzeltme testleri:
    /// - Personel paneli: varsayılan görünümde 3 personel + 3 aday tam, HUD ile
    ///   çakışmayan panel, kompakt satırlar, satır sınırına oturan scroll.
    /// - Toast: aynı normalize metin 3 kez gelse de tek satır + süre tazeleme.
    /// - Üç kâğıt: belirgin temas gölgesi ve modal altı bilgi şeridi.
    /// - Gardırop: sağ iç pay en az 24 px daha artırılmış (çip çizgi içinde).
    /// </summary>
    [TestFixture]
    public class Fix25R11VisualTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------------
        // 1. Personel (17_staff_panel / BUG-R11-05)
        // ------------------------------------------------------------

        [Test]
        public void Staff_DefaultView_ShowsThreeStaffAndThreeCandidatesFully()
        {
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(3, 3, 1, 8);
            float viewportHeight = StaffPanel.ChooseViewportHeight(layout);
            Assert.AreEqual(StaffPanel.ViewportHeight, viewportHeight, 0.01f,
                "tipik 3+3 kadro varsayilan viewport yuksekliginde tam gorunur");
            Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, 0f, viewportHeight, 0f),
                "ilk gorunumde yarim satir yok");
            Assert.LessOrEqual(layout.RosterList.yMax, viewportHeight + 0.01f, "3 personel tam gorunur");
            Assert.LessOrEqual(layout.CandidateList.yMax, viewportHeight + 0.01f, "3 aday tam gorunur");

            float rosterPitch = StaffPanel.RosterRowHeight + StaffPanel.RowSpacing;
            for (int i = 0; i < 3; i++)
            {
                float top = layout.RosterList.y + i * rosterPitch;
                Assert.LessOrEqual(top + StaffPanel.RosterRowHeight, viewportHeight + 0.01f,
                    "personel satiri " + i + " tam");
            }
            float candidatePitch = StaffPanel.CandidateRowHeight + StaffPanel.RowSpacing;
            for (int i = 0; i < 3; i++)
            {
                float top = layout.CandidateList.y + i * candidatePitch;
                Assert.LessOrEqual(top + StaffPanel.CandidateRowHeight, viewportHeight + 0.01f,
                    "aday satiri " + i + " tam");
            }

            // Row/snap: tum duruslar temiz, en yakin durus daima bir durusa oturur.
            float tail = StaffPanel.ComputeTailPadding(layout, viewportHeight);
            float[] stops = StaffPanel.BuildScrollStops(layout, viewportHeight, tail);
            float total = layout.ContentHeight + tail;
            float maxOffset = Mathf.Max(0f, total - viewportHeight);
            for (int i = 0; i < stops.Length; i++)
            {
                Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, stops[i], viewportHeight, tail),
                    "kaydirma durusu " + stops[i] + " yarim satir kesmez");
            }
            float snapped = StaffPanel.NearestScrollStop(maxOffset * 0.5f + 3f, stops);
            Assert.IsTrue(System.Array.IndexOf(stops, snapped) >= 0, "snap daima bir durusa oturur");
            Assert.That(maxOffset, Is.GreaterThan(0f), "kadro + atamalar kaydirilabilir");
        }

        [Test]
        public void Staff_PanelCompactRowsAndHudClearance()
        {
            Assert.That(StaffPanel.RosterRowHeight, Is.InRange(110, 116), "personel satiri 110-116 px");
            Assert.That(StaffPanel.CandidateRowHeight, Is.InRange(88, 92), "aday satiri 88-92 px");
            Assert.That(StaffPanel.PanelHeight, Is.InRange(860f, 900f));
            Rect panel = StaffPanel.PanelScreenRect();
            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect actionBar = HudLayout.BuildActionBarRect();
            Assert.GreaterOrEqual(panel.yMin, capsule.yMax + 2f, "ust HUD ile cakismaz");
            Assert.LessOrEqual(panel.yMax, actionBar.yMin - 8f, "alt aksiyon cubugu ile cakismaz");
            Assert.GreaterOrEqual(panel.xMin, 0f);
            Assert.LessOrEqual(panel.xMax, 1920f);

            // Portreler satir icinde (ust/alt nefes), butonlar govdeye binmez.
            Assert.LessOrEqual(9f + StaffPanel.PortraitSizeRoster, StaffPanel.RosterRowHeight - 9f + 0.01f,
                "personel portresi satira 9+9 sigar");
            Assert.LessOrEqual(7f + StaffPanel.PortraitSizeCandidate, StaffPanel.CandidateRowHeight - 7f + 0.01f,
                "aday portresi satira 7+7 sigar");
            // UI-G1: metre kolonu (moral/yorgunluk) ve eylem bandi yatayda ayrik.
            Assert.LessOrEqual(StaffPanel.CardTextLeft + StaffPanel.CardFatigueX + StaffPanel.MeterWidth,
                StaffPanel.CardActionLeft, "metre kolonu eylem bandina binmez");
            Assert.LessOrEqual(StaffPanel.CardActionLeft
                    + StaffPanel.ActionRowWidth("Leave", "Bonus $30", "Raise $66", "Table", "Fire"),
                StaffPanel.CardRightEdge + 0.01f, "bes eylem tek satirda karta sigar");
            Assert.LessOrEqual(StaffPanel.CardActionTop + StaffPanel.CardActionHeight,
                StaffPanel.RosterRowHeight - 4f, "eylem bandi kart alt kenarina tasmaz");

            // Ince scrollbar + "Scroll for more" ipucu viewport altinda, panel icinde.
            Assert.That(StaffPanel.ScrollbarWidth, Is.InRange(6f, 14f), "ince scrollbar");
            Assert.LessOrEqual(StaffPanel.ScrollbarX + StaffPanel.ScrollbarWidth, StaffPanel.PanelWidth - 16f);
            float hintTop = StaffPanel.ScrollHintTopFor(StaffPanel.ViewportHeight);
            Assert.GreaterOrEqual(hintTop, StaffPanel.ViewportTop + StaffPanel.ViewportHeight + 2f);
            Assert.LessOrEqual(hintTop + StaffPanel.ScrollHintHeight, StaffPanel.PanelHeight - 12f);
            StringAssert.Contains("Scroll for more",
                StaffPanel.FormatScrollHint(StaffPanel.ComputeLayout(3, 3, 1, 8).ContentHeight,
                    StaffPanel.ViewportHeight));
            StringAssert.Contains("↓", StaffPanel.FormatScrollHint(1000f, 705f));
            Assert.IsFalse(StaffPanel.FormatScrollHint(300f, 705f).Contains("Scroll"));
        }

        // ------------------------------------------------------------
        // 2. Toast tekrarı (BUG-R11-02)
        // ------------------------------------------------------------

        [Test]
        public void ToastQueue_SameMessageThreeTimesNormalized_SingleRowAndTimerRefreshed()
        {
            var queue = new ToastQueue();
            queue.Enqueue("Placed Hi-Lo Table (Standard).", ToastKind.Success, 0f);
            queue.Enqueue("  PLACED   hi-lo table (standard). ", ToastKind.Success, 1f);
            queue.Enqueue("placed hi-lo table (standard).", ToastKind.Success, 2f);
            Assert.AreEqual(1, queue.Count, "ayni normalize mesaj 3 kez enqueue -> 1 satir");
            Assert.AreEqual(1, queue.Visible(2.1f).Count);
            Assert.AreEqual(1, queue.Visible(5.4f).Count, "sure 2. çağrıdan itibaren tazelenir");
            Assert.AreEqual(0, queue.Visible(5.6f).Count, "sure bitince temizlenir");
            Assert.AreEqual("placed hi-lo table (standard).", ToastQueue.NormalizeKey("Placed  Hi-Lo\tTable (Standard)."));
        }

        [Test]
        public void ToastQueue_SingleReplacementSameMessageTwice_OneRowAndTimerRefreshed()
        {
            var queue = new ToastQueue();
            queue.EnqueueReplacement("Placed Chair.", ToastKind.Info, 0f, 3f);
            queue.EnqueueReplacement(" PLACED CHAIR. ", ToastKind.Info, 1f, 3f);
            queue.EnqueueReplacement("placed chair.", ToastKind.Info, 2f, 3f);
            Assert.AreEqual(1, queue.Count, "tek mesaj modunda ayni normalize mesaj cogalmaz");
            Assert.AreEqual(1, queue.Visible(4.9f).Count, "sure en son çağrıdan baslar");
            Assert.AreEqual(0, queue.Visible(5.1f).Count);
        }

        // ------------------------------------------------------------
        // 3. Üç kâğıt bilgi şeridi + gölge (BUG-R11-04)
        // ------------------------------------------------------------

        [Test]
        public void Shell_InfoStripFillsLowerBandAndStatesPayoutRules()
        {
            UiLayoutRect strip = StreetMiniTableLayout.ShellInfoStrip;
            UiLayoutRect safe = StreetMiniTableLayout.SafeContent;
            Assert.IsTrue(strip.Inside(safe), "bilgi seridi guvenli icerikte");
            Assert.GreaterOrEqual(strip.Y, StreetMiniTableLayout.CheatHintText.Bottom + 6f,
                "serit cheat ipucunun altinda");
            Assert.LessOrEqual(strip.Bottom, StreetMiniTableLayout.PanelHeight - 24f,
                "serit panel alt cercevesine degmez");
            Assert.GreaterOrEqual(strip.Height, 84f, "alt bos bandi doldurur");
            Assert.AreEqual(4, StreetMiniTableLayout.ShellInfoColumnCount);
            Assert.AreEqual(StreetMiniTableLayout.ShellInfoStrip.Width,
                StreetMiniTableLayout.ShellInfoCellWidth * StreetMiniTableLayout.ShellInfoColumnCount, 0.01f);
            for (int i = 0; i < StreetMiniTableLayout.ShellInfoColumnCount; i++)
            {
                UiLayoutRect cell = StreetMiniTableLayout.ShellInfoCellRect(i);
                Assert.IsTrue(cell.Inside(strip), "sutun " + i + " serit icinde");
                Assert.IsFalse(string.IsNullOrEmpty(StreetMiniTableLayout.ShellInfoValues[i]));
                Assert.IsFalse(string.IsNullOrEmpty(StreetMiniTableLayout.ShellInfoLabels[i]));
            }
            Assert.AreEqual("3.15×", StreetMiniTableLayout.ShellInfoValues[1], "dogru kupa 3.15x (mevcut sokak kurali)");
            Assert.AreEqual("0", StreetMiniTableLayout.ShellInfoValues[2], "yanlis kupa 0");
            StringAssert.Contains("Correct cup", StreetMiniTableLayout.ShellInfoLabels[1]);
            StringAssert.Contains("Wrong cup", StreetMiniTableLayout.ShellInfoLabels[2]);
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellInfoValueFontSize, 22f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellInfoLabelFontSize, 18f);
            AssertContrast(UiTheme.Gold400, UiTheme.Navy800, 4.5f, "bilgi seridi deger");
            AssertContrast(UiTheme.ModalBodyText, UiTheme.Navy800, 4.5f, "bilgi seridi etiket");
            Assert.LessOrEqual(StreetMiniTableLayout.EmptySpaceRatio(), 0.55f);
        }

        // ------------------------------------------------------------
        // 4. Gardırop sağ iç pay (BUG-R11-09)
        // ------------------------------------------------------------

        [Test]
        public void Wardrobe_QualityChipKeepsAtLeast48PxInsideVisibleFrame()
        {
            Rect panel = WardrobeShopPanel.PanelScreenRect();
            float frameLineX = panel.xMax - WardrobeShopPanel.VisibleFrameInset;
            Rect quality = WardrobeShopPanel.QualityTextScreenRect();
            Assert.GreaterOrEqual(WardrobeShopPanel.MinRightInnerPadding, 48f,
                "sag ic pay onceki 24 px'e gore en az 24 px artirildi");
            Assert.LessOrEqual(quality.xMax, frameLineX - WardrobeShopPanel.MinRightInnerPadding + 0.01f,
                "Quality cipi altin cerceve cizgisinin en az 48 px icinde");
            float actualPadding = frameLineX - quality.xMax;
            Assert.GreaterOrEqual(actualPadding, 51f, "eski ~27 px'e gore +24 px");
            Assert.AreEqual(quality.xMax, WardrobeShopPanel.CloseButtonScreenRect().xMax, 0.01f);
            Assert.AreEqual(quality.xMax, WardrobeShopPanel.DetailScreenRect().xMax, 0.01f);
            Assert.AreEqual(quality.xMax, WardrobeShopPanel.ActionButtonScreenRect(2).xMax, 0.01f);
            Assert.LessOrEqual(WardrobeShopPanel.ActionButtonScreenRect(2).xMax, panel.xMax - 48f);

            // "Quality: Standard / Boosted / Strong" en genis yazi dahil kutuya sigar.
            string[] labels =
            {
                WardrobeShopPanel.QualityLabelForPrestige(10),
                WardrobeShopPanel.QualityLabelForPrestige(100),
                WardrobeShopPanel.QualityLabelForPrestige(300)
            };
            for (int i = 0; i < labels.Length; i++)
            {
                float width = labels[i].Length * WardrobeShopPanel.QualityFontSize * 0.62f;
                Assert.LessOrEqual(width, WardrobeShopPanel.QualityWidth - 8f,
                    labels[i] + " kalite cipine sigar");
            }
            Assert.IsFalse(HudLayout.Overlaps(
                WardrobeShopPanel.PrestigeTextScreenRect(), quality), "Prestige ile Quality cakismaz");
        }
    }
}
