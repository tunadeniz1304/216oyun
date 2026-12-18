using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 dalga 1 — Sanat/UI rötuşları (retest12 S2/S3): olay kartı madalyonu
    /// (ART18-12/B3), rapor güvenli alanı (ART18-04), gazete overlay yuvaları
    /// (ART18-05), karar kartı kâğıt dili (ART18-09), ayar bağlam etiketleri
    /// (HCI18-03), boş autosave etiketi (HCI18-33) ve küçük kopya düzeltmeleri.
    /// </summary>
    [TestFixture]
    public class Fix18Wave1UiPolishTests
    {
        private static string GeneratedDir
        {
            get
            {
                return Path.Combine(EventsTestHelpers.FindRepoRoot(), "Assets", "_Project", "Art", "Generated");
            }
        }

        [Test]
        public void InstantEventCard_IconMapping_UsesExistingGeneratedArt()
        {
            Array incidents = Enum.GetValues(typeof(IncidentKind));
            for (int i = 0; i < incidents.Length; i++)
            {
                IncidentKind kind = (IncidentKind)incidents.GetValue(i);
                var def = new ExtendedEventDefinitionData { Id = "instant_test", Incident = kind };
                string key = InstantEventCard.IconKeyFor(def, null);
                Assert.IsFalse(string.IsNullOrEmpty(key), kind + " ikon anahtarı boş");
                CollectionAssert.Contains(InstantEventCard.ArtSpriteKeys, key);
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, key + ".png")),
                    kind + " ikonu Generated'da yok: " + key);
            }

            var typoDef = new ExtendedEventDefinitionData { Id = "instant_fight", IconId = "fist" };
            Assert.AreEqual("icon_ai_event_glove_a", InstantEventCard.IconKeyFor(typoDef, null),
                "tanımdaki IconId mevcut IconSpriteNameFor eşlemesini kullanır");
            Assert.AreEqual(InstantEventCard.DefaultIconKey,
                InstantEventCard.IconKeyFor(null, null), "bilinmeyen olay alarm ikonuna düşer");
        }

        [Test]
        public void InstantEventCard_ViewCarriesIcon_AndLayoutFitsCard()
        {
            var def = new ExtendedEventDefinitionData
            {
                Id = "instant_power_outage",
                TitleEn = "Power Outage",
                DescriptionEn = "The lights die.",
                ActionLabelEn = "Light candles",
                Kind = EventKind.Instant,
                Incident = IncidentKind.ElectricOutage
            };
            var instance = new EventInstanceState
            {
                InstanceId = "i1",
                EventDefinitionId = def.Id,
                Kind = EventKind.Instant,
                Incident = IncidentKind.ElectricOutage
            };
            InstantEventCardView preview = InstantEventCard.BuildPreview(instance, def);
            Assert.AreEqual("icon_ai_event_power_a", preview.IconKey);
            var result = new EventsResolutionResult { Success = true, Kind = EventsResolutionKind.Action };
            InstantEventCardView resolved = InstantEventCard.BuildResolved(instance, def, result, false);
            Assert.AreEqual("icon_ai_event_power_a", resolved.IconKey);

            Assert.LessOrEqual(InstantEventCard.MedallionLeft + InstantEventCard.MedallionSize,
                InstantEventCard.ContentLeft, "madalyon içerik sütununa binmez");
            Assert.GreaterOrEqual(InstantEventCard.EffectsCardTop,
                InstantEventCard.MedallionTop + InstantEventCard.MedallionSize + 24f);
            Assert.LessOrEqual(InstantEventCard.EffectsCardTop + InstantEventCard.EffectsCardHeight,
                InstantEventCard.CardHeight - 100f, "efekt kartı CTA ile çakışmaz");
            Assert.GreaterOrEqual(InstantEventCard.CloseSize, 44f);
            Assert.GreaterOrEqual(InstantEventCard.CardWidth - 80f - 40f, 300f,
                "efekt kartı iç metin genişliği pozitif kalır");
        }

        [Test]
        public void InstantEventCard_AttributeEffect_UsesCoolName()
        {
            var bundle = new EventEffectBundleData
            {
                AttributeEffects = new EventAttributeEffectData
                {
                    HasComposureDelta = true,
                    ComposureDelta = 1
                }
            };
            List<string> lines = InstantEventCard.FormatEffects(bundle);
            CollectionAssert.Contains(lines, "Cool +1", "COPY18-05: Composure yerine Cool");
        }

        [Test]
        public void NightReport_SafeBackdrop_CoversAllContentColumnsWithMargin()
        {
            float safeLeft = NightReportPanel.SafeBackdropLeft;
            float safeTop = NightReportPanel.SafeBackdropTop;
            float safeRight = safeLeft + NightReportPanel.SafeBackdropWidth;
            float safeBottom = safeTop + NightReportPanel.SafeBackdropHeight;

            Assert.GreaterOrEqual(safeLeft, 24f, "sol güvenli pay 24-32 px");
            Assert.LessOrEqual(safeLeft, 32f);
            Assert.GreaterOrEqual(NightReportPanel.ReportPanelWidth - safeRight, 24f, "sağ güvenli pay");
            Assert.LessOrEqual(NightReportPanel.ReportPanelWidth - safeRight, 32f);
            Assert.GreaterOrEqual(780f - safeBottom, 24f, "alt güvenli pay");
            Assert.GreaterOrEqual(safeTop, 80f, "başlık şeridinin altında başlar");

            // Sol/orta/sağ içerik kartları ve alt şerit güvenli plak içinde.
            Assert.GreaterOrEqual(28f, safeLeft);
            Assert.LessOrEqual(384f, safeRight);   // INCOME
            Assert.LessOrEqual(752f, safeRight);   // EXPENSES
            Assert.GreaterOrEqual(88f, safeTop);
            Assert.LessOrEqual(676f, safeBottom);
            Assert.GreaterOrEqual(760f, safeLeft);
            Assert.LessOrEqual(1160f, safeRight);
            Assert.LessOrEqual(NightReportPanel.TotalCashTop + NightReportPanel.TotalCashHeight, safeBottom);
            Assert.LessOrEqual(NightReportPanel.TotalCashTop + NightReportPanel.TotalCashHeight,
                NightReportPanel.FooterButtonTop + NightReportPanel.FooterButtonHeight,
                "Total Cash alt şerit hizasında kalır");
            Assert.GreaterOrEqual(NightReportPanel.TotalCashTop - safeTop, 8f);
            Assert.GreaterOrEqual(NightReportPanel.NotesColumn.Bottom, safeTop + 8f);
            Assert.LessOrEqual(NightReportPanel.NotesColumn.Bottom, safeBottom - 8f);
        }

        [Test]
        public void PauseSettings_ContextLabels_RemoveDuplicateEscResume()
        {
            Assert.AreEqual("ESC \u00B7 CLOSE", PauseSettingsPanel.HeaderKickerFor(false));
            Assert.AreEqual("CLOSE", PauseSettingsPanel.PrimaryLabelFor(false));
            Assert.AreEqual("", PauseSettingsPanel.HeaderKickerFor(true),
                "oyun içinde üst ipucu gizlenir, çift RESUME olmaz");
            Assert.AreEqual("RESUME", PauseSettingsPanel.PrimaryLabelFor(true));
            Assert.AreNotEqual(PauseSettingsPanel.HeaderKickerFor(true), PauseSettingsPanel.MenuHeaderKicker);
        }

        [Test]
        public void SaveSlots_EmptyAutosaveRow_CarriesAutosaveTag()
        {
            SaveSlotSummary emptyAutosave = SaveSlotSummary.Empty(SaveSlots.Autosave);
            Assert.AreEqual("AUTOSAVE", SaveSlotsPanel.FormatSlotTagForCard(emptyAutosave),
                "23b/HCI18-33: ilk boş satır etiketsiz kalmaz");
            var savedAutosave = new SaveSlotSummary
            {
                SlotId = SaveSlots.Autosave,
                Exists = true,
                SlotLabel = "Autosave"
            };
            Assert.AreEqual("", SaveSlotsPanel.FormatSlotTagForCard(savedAutosave),
                "dolu autosave kurdeleyi kullanır, çip tekrar etmez");
            var manual = new SaveSlotSummary { SlotId = 1, SlotLabel = "Slot 1" };
            Assert.AreEqual("SLOT 1", SaveSlotsPanel.FormatSlotTagForCard(manual));
        }

        [Test]
        public void Wardrobe_PrestigeHelp_IsShortReadableAndClearsFooter()
        {
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeHelpFontSize, 15f);
            string[] lines = WardrobeShopPanel.PrestigeHelpText.Split('\n');
            Assert.LessOrEqual(lines.Length, 4, "açıklama 4 satırı geçmez");
            StringAssert.Contains("hire quality", WardrobeShopPanel.PrestigeHelpText);
            Assert.LessOrEqual(WardrobeShopPanel.ScrollHintTop + 24f, WardrobeShopPanel.PanelHeight - 12f);
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonIconX, 16f, "Buy ikonu sol yaydan içeride");
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonIconSize, 20f);
        }

        [Test]
        public void DecisionCard_PaperTextureBackdropOnly_KeepsTextContrast()
        {
            Assert.IsFalse(DecisionEventCard.PaperTextureOnChoiceRows);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Light100, DecisionEventCard.PaperBackdropTint), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Gold400, DecisionEventCard.PaperBackdropTint), 4.5f);
            Assert.Less(DecisionEventCard.PaperBackdropTint.r,
                DecisionEventCard.ChoicePaperUsableTint.r + 0.2f, "tint açıldı (kâğıt dokusu görünür)");
            Assert.GreaterOrEqual(DecisionEventCard.ContentRightGap,
                DecisionEventCard.PaperCornerSafeMargin - 0.01f);
        }
    }
}
