using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// INT-MODALS: P10/P11B/P12 rapor, personel ve karar kartı sanat entegrasyonu.
    /// Normalize edilmiş PNG boyut/oran/alfa/.meta kontrolleri, ikon eşlemeleri,
    /// 9-slice kâğıt dokusu, damga/madalya seçimi ve kontrast kuralları.
    /// </summary>
    public class IntModalsArtIntegrationTests
    {
        private static string SourceFilePath([CallerFilePath] string path = "")
        {
            return path;
        }

        private static string ResolveRepoRoot()
        {
            try
            {
                return EventsTestHelpers.FindRepoRoot();
            }
            catch (DirectoryNotFoundException)
            {
                // Net8 harness'ta ortam değişkeni yoksa derleme zamanı kaynak yolundan kökü bul.
            }
            DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(SourceFilePath()));
            for (int depth = 0; depth < 12 && dir != null; depth++)
            {
                if (File.Exists(Path.Combine(dir.FullName, "content", "events", "instant_events.json")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("House Edge repo kökü bulunamadı.");
        }

        private static string GeneratedDir
        {
            get { return Path.Combine(ResolveRepoRoot(), "Assets", "_Project", "Art", "Generated"); }
        }

        private struct PngInfo
        {
            public int Width;
            public int Height;
            public int ColorType;
        }

        private static PngInfo ReadPng(string path)
        {
            Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
            var info = new FileInfo(path);
            Assert.Greater(info.Length, 400, "PNG çok küçük: " + path);
            byte[] header = new byte[26];
            using (FileStream fs = File.OpenRead(path))
            {
                Assert.GreaterOrEqual(fs.Read(header, 0, header.Length), 26, "PNG başlığı eksik: " + path);
            }
            return new PngInfo
            {
                Width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19],
                Height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23],
                ColorType = header[25]
            };
        }

        private static void AssertAsset(string name, int width, int height, bool transparent)
        {
            string png = Path.Combine(GeneratedDir, name + ".png");
            PngInfo info = ReadPng(png);
            Assert.AreEqual(width, info.Width, name + " genişlik");
            Assert.AreEqual(height, info.Height, name + " yükseklik");
            Assert.AreEqual(transparent ? 6 : 2, info.ColorType,
                name + (transparent ? " RGBA şeffaf olmalı" : " RGB opak olmalı"));
            Assert.IsTrue(File.Exists(png + ".meta"), name + ".meta yok");
            string meta = File.ReadAllText(png + ".meta");
            StringAssert.Contains("width: " + width, meta, name + " meta genişlik");
            StringAssert.Contains("height: " + height, meta, name + " meta yükseklik");
            StringAssert.Contains(name + "_0", meta, name + " meta sprite adı");
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------------ asset'ler

        [Test]
        public void P10_P11B_ReportArt_AreAtTargetSizeWithMeta()
        {
            AssertAsset("report_decor_frame", 1344, 756, false);
            AssertAsset("report_stamp_loss", 256, 256, true);
            AssertAsset("report_stamp_profit", 256, 256, true);

            string[] icons = NightReportPanel.RowIconKeys;
            Assert.AreEqual(8, icons.Length);
            for (int i = 0; i < icons.Length; i++)
                AssertAsset(NightReportPanel.RowIconSpriteKey(icons[i]), 128, 128, true);

            for (int i = 0; i < NightReportPanel.MedalKeys.Length; i++)
                AssertAsset(NightReportPanel.MedalKeys[i], 128, 128, true);
            for (int i = 0; i < NightReportPanel.DecorKeys.Length; i++)
                AssertAsset(NightReportPanel.DecorKeys[i], 256, 256, true);
        }

        [Test]
        public void P12_StaffArt_SheetsAreSlicedIntoIndividualSprites()
        {
            Assert.AreEqual(10, StaffPanel.RoleIconKeys.Length, "5x2 rol sayfası = 10 rol");
            for (int i = 0; i < StaffPanel.RoleIconKeys.Length; i++)
                AssertAsset(StaffPanel.RoleIconKeys[i], 64, 64, true);

            Assert.AreEqual(6, StaffPanel.TraitIconKeys.Length, "3x2 trait sayfası = 6 trait");
            for (int i = 0; i < StaffPanel.TraitIconKeys.Length; i++)
                AssertAsset(StaffPanel.TraitIconKeys[i], 64, 64, true);

            Assert.AreEqual(4, StaffPanel.StatIconKeys.Length, "2x2 stat sayfası = 4 stat");
            for (int i = 0; i < StaffPanel.StatIconKeys.Length; i++)
                AssertAsset(StaffPanel.StatIconKeys[i], 64, 64, true);

            AssertAsset(StaffPanel.AssignmentCardKey, 1024, 640, true);
            string meta = File.ReadAllText(Path.Combine(GeneratedDir, StaffPanel.AssignmentCardKey + ".png.meta"));
            StringAssert.Contains("spriteBorder: {x: 0, y: 0, z: 0, w: 0}", meta,
                "atama kartı 16:10 düz doku olarak kullanılır (9-slice değil)");
        }

        [Test]
        public void P12_DecisionArt_PaperIs9Slice64_EffectIconsSliced()
        {
            AssertAsset(DecisionEventCard.PaperTextureKey, 512, 512, false);
            string meta = File.ReadAllText(Path.Combine(GeneratedDir, DecisionEventCard.PaperTextureKey + ".png.meta"));
            StringAssert.Contains("spriteBorder: {x: 64, y: 64, z: 64, w: 64}", meta,
                "karar kartı kâğıt dokusu 9-slice 64");

            Assert.AreEqual(6, DecisionEventCard.EffectIconKeys.Length, "3x2 etki ikonu sayfası = 6 ikon");
            for (int i = 0; i < DecisionEventCard.EffectIconKeys.Length; i++)
            {
                string key = DecisionEventCard.EffectIconKeys[i];
                AssertAsset(key, 64, 64, true);
                Assert.Contains(key, DecisionEventCard.ArtSpriteKeys, "etki ikonu ArtSpriteKeys'te olmalı: " + key);
            }
            Assert.Contains(DecisionEventCard.PaperTextureKey, DecisionEventCard.ArtSpriteKeys,
                "kâğıt dokusu ArtSpriteKeys'te olmalı");
            // P13 / ART-REV-01..03: Necmi duygu portreleri artik Generated'da
            // (rapor paneli duygu secimi); karar karti portre listesi degismez.
            string[] necmiEmotions = { "necmi_emotion_pleased", "necmi_emotion_neutral", "necmi_emotion_angry" };
            for (int i = 0; i < necmiEmotions.Length; i++)
            {
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, necmiEmotions[i] + ".png")),
                    "P13 Necmi duygu portresi yok: " + necmiEmotions[i]);
            }
        }

        // ------------------------------------------------------------ rapor

        [Test]
        public void NightReport_RowAndMetricIcons_MapToExistingSprites()
        {
            Assert.AreEqual("income", NightReportPanel.RowIconKey("Gaming revenue", false));
            Assert.AreEqual("income", NightReportPanel.RowIconKey("Hands won", false));
            Assert.AreEqual("income", NightReportPanel.RowIconKey("Loan from Kara Necmi", false));
            Assert.AreEqual("expense", NightReportPanel.RowIconKey("Maintenance", true));
            Assert.AreEqual("expense", NightReportPanel.RowIconKey("Hands lost", true));
            Assert.AreEqual("rent", NightReportPanel.RowIconKey("Rent", true));
            Assert.AreEqual("wages", NightReportPanel.RowIconKey("Wages", true));
            Assert.AreEqual("electric", NightReportPanel.RowIconKey("Electricity", true));

            Assert.AreEqual("reputation", NightReportPanel.MetricIconKey(0));
            Assert.AreEqual("heat", NightReportPanel.MetricIconKey(1));
            Assert.AreEqual("trust", NightReportPanel.MetricIconKey(2));

            for (int i = 0; i < 3; i++)
            {
                string spriteKey = NightReportPanel.RowIconSpriteKey(NightReportPanel.MetricIconKey(i));
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, spriteKey + ".png")),
                    "metrik ikonu yok: " + spriteKey);
            }
            for (int i = 0; i < NightReportPanel.RowIconKeys.Length; i++)
            {
                string key = NightReportPanel.RowIconSpriteKey(NightReportPanel.RowIconKeys[i]);
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, key + ".png")), "satır ikonu yok: " + key);
            }
        }

        [Test]
        public void NightReport_StampsMedalsAndLayout_KeepInsidePanel()
        {
            Assert.AreEqual(NightReportPanel.StampLossKey, NightReportPanel.StampKeyForAmount(-25));
            Assert.AreEqual(NightReportPanel.StampProfitKey, NightReportPanel.StampKeyForAmount(42));
            Assert.AreEqual("", NightReportPanel.StampKeyForAmount(0));

            Assert.AreEqual(NightReportPanel.MedalBronzeKey, NightReportPanel.MedalKeyForIndex(0));
            Assert.AreEqual(NightReportPanel.MedalSilverKey, NightReportPanel.MedalKeyForIndex(1));
            Assert.AreEqual(NightReportPanel.MedalGoldKey, NightReportPanel.MedalKeyForIndex(2));
            Assert.AreEqual(NightReportPanel.MedalStarKey, NightReportPanel.MedalKeyForIndex(3));

            Assert.GreaterOrEqual(NightReportPanel.StampLeft, 0f);
            Assert.GreaterOrEqual(NightReportPanel.StampTop, 0f);
            Assert.LessOrEqual(NightReportPanel.StampLeft + NightReportPanel.StampSize,
                NightReportPanel.ReportPanelWidth, "damga panel sağından taşmaz");
            Assert.LessOrEqual(NightReportPanel.StampTop + NightReportPanel.StampSize, 780f,
                "damga panel altından taşmaz");
            Assert.LessOrEqual(NightReportPanel.StampTop, 88f, "damga NET kartı üst hizasına yakın durur");

            // Milestone madalya geometrisi mevcut sıkı test sınırlarını korur.
            Assert.AreEqual(16f, NightReportPanel.MilestoneStarSize, 0.01f);
            Assert.AreEqual(18f, NightReportPanel.MilestoneStarGap, 0.01f);
            Assert.LessOrEqual(NightReportPanel.MilestoneTextInset, 40f);
            UiLayoutRect four = NightReportPanel.MilestoneTextRect(NightReportPanel.MaxMilestoneBadges,
                NightReportPanel.NotesColumn);
            Assert.GreaterOrEqual(four.Width, 320f);

            // HCI-R4-01 / ART18-04: sağ-alt dekor (banknot/altın) notları ve Total Cash'i
            // örtmesin; koyu güvenli zemin ikisini de en az 8 px payla içerir.
            UiLayoutRect safe = NightReportPanel.SafeBackdropRect;
            UiLayoutRect cash = NightReportPanel.TotalCashRect;
            UiLayoutRect notes = NightReportPanel.NotesColumn;
            Assert.IsTrue(safe.Inside(new UiLayoutRect(0f, 0f, NightReportPanel.ReportPanelWidth, 780f)),
                "güvenli zemin rapor paneli içinde");
            Assert.GreaterOrEqual(cash.X, safe.X + 8f, "Total Cash sol güvenli pay");
            Assert.GreaterOrEqual(safe.Right - cash.Right, 8f, "Total Cash sağ güvenli pay");
            Assert.GreaterOrEqual(cash.Y, safe.Y + 8f);
            Assert.GreaterOrEqual(safe.Bottom - cash.Bottom, 8f);
            Assert.GreaterOrEqual(notes.X, safe.X + 8f, "not sütunu sol güvenli pay");
            Assert.GreaterOrEqual(safe.Right - notes.Right, 8f, "not sütunu sağ güvenli pay");
            Assert.GreaterOrEqual(notes.Y, safe.Y + 8f);
            Assert.GreaterOrEqual(safe.Bottom - notes.Bottom, 8f);
            Assert.AreNotEqual(safe.Y, cash.Y, "dekor maskesi sabit güvenli zemin");
            Color backdrop = NightReportPanel.SafeBackdropColor;
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.Light100, backdrop), 4.5f,
                "not/Total Cash açık metni koyu güvenli zeminde okunur");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.ModalMuted, backdrop), 4.5f,
                "rapor not metni güvenli zeminde ≥4.5:1");
        }

        // ------------------------------------------------------------ personel

        [Test]
        public void StaffPanel_IconKeysMatchEnumsAndAssignmentCardFitsPanel()
        {
            Array roleValues = Enum.GetValues(typeof(StaffRoleKind));
            Assert.AreEqual(roleValues.Length, StaffPanel.RoleIconKeys.Length);
            for (int i = 0; i < roleValues.Length; i++)
            {
                StaffRoleKind kind = (StaffRoleKind)roleValues.GetValue(i);
                Assert.AreEqual(StaffPanel.RoleIconKeys[i], StaffPanel.RoleIconSpriteKey(kind));
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, StaffPanel.RoleIconKeys[i] + ".png")));
            }

            Array traitValues = Enum.GetValues(typeof(StaffTrait));
            Assert.AreEqual(traitValues.Length - 1, StaffPanel.TraitIconKeys.Length,
                "Unknown hariç 6 trait ikonu");
            for (int i = 0; i < traitValues.Length; i++)
            {
                StaffTrait trait = (StaffTrait)traitValues.GetValue(i);
                string key = StaffPanel.TraitIconSpriteKey(trait);
                if (trait == StaffTrait.Unknown)
                {
                    Assert.IsNull(key);
                    continue;
                }
                Assert.AreEqual(StaffPanel.TraitIconKeys[(int)trait - 1], key);
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, key + ".png")));
            }
            Assert.AreEqual(StaffPanel.StatIconKeys[0], StaffPanel.StatIconSpriteKey(StaffPanel.StatSkill));
            Assert.AreEqual(StaffPanel.StatIconKeys[1], StaffPanel.StatIconSpriteKey(StaffPanel.StatLoyalty));
            Assert.AreEqual(StaffPanel.StatIconKeys[2], StaffPanel.StatIconSpriteKey(StaffPanel.StatMorale));
            Assert.AreEqual(StaffPanel.StatIconKeys[3], StaffPanel.StatIconSpriteKey(StaffPanel.StatFatigue));

            // Atama kartı 16:10 ve personel paneli (1280x876) içine ortalanmış sığar.
            Assert.AreEqual(1.6f, StaffPanel.AssignmentCardWidth / StaffPanel.AssignmentCardHeight, 0.001f);
            Assert.Less(StaffPanel.AssignmentCardWidth, StaffPanel.PanelWidth);
            Assert.Less(StaffPanel.AssignmentCardHeight, StaffPanel.PanelHeight);
            Assert.LessOrEqual(StaffPanel.AssignmentCardMaxRows * (StaffPanel.AssignmentCardRowHeight
                + StaffPanel.AssignmentCardRowSpacing), StaffPanel.AssignmentCardHeight);
        }

        // ------------------------------------------------------------ karar kartı

        [Test]
        public void DecisionCard_EffectIconsMapAndColorsFollowSemantics()
        {
            Assert.AreEqual(DecisionEventCard.EffectCashKey, DecisionEventCard.EffectIconKeyFor(ResourceKind.Cash));
            Assert.AreEqual(DecisionEventCard.EffectReputationKey,
                DecisionEventCard.EffectIconKeyFor(ResourceKind.Reputation));
            Assert.AreEqual(DecisionEventCard.EffectHeatKey, DecisionEventCard.EffectIconKeyFor(ResourceKind.Heat));
            Assert.AreEqual(DecisionEventCard.EffectTrustKey,
                DecisionEventCard.EffectIconKeyFor(ResourceKind.CustomerTrust));
            Assert.AreEqual(DecisionEventCard.EffectTrustKey,
                DecisionEventCard.EffectIconKeyFor(ResourceKind.Satisfaction));
            Assert.AreEqual(DecisionEventCard.EffectCommissionerKey,
                DecisionEventCard.EffectIconKeyFor(ResourceKind.CommissionerRelation));
            Assert.AreEqual(DecisionEventCard.EffectRiskKey,
                DecisionEventCard.EffectIconKeyFor(ResourceKind.CreditScore));

            Color green = new Color32(0x7b, 0xe4, 0x95, 0xFF);
            Color red = new Color32(0xff, 0x8a, 0x7a, 0xFF);
            var heatUp = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.Heat, Label = "Heat", SignedText = "+5", Amount = 5f, IsPositive = true
            };
            var heatDown = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.Heat, Label = "Heat", SignedText = "-2", Amount = -2f, IsPositive = false
            };
            var trustUp = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.CustomerTrust, Label = "Trust", SignedText = "+4", Amount = 4f, IsPositive = true
            };
            var cashDown = new DecisionEffectPreviewEntry
            {
                Resource = ResourceKind.Cash, Label = "Cash", SignedText = "-$180", Amount = -180f, IsPositive = false
            };
            Assert.AreEqual(red, DecisionEventCard.EffectEntryColor(heatUp), "Heat artışı kırmızı (risk)");
            Assert.AreEqual(green, DecisionEventCard.EffectEntryColor(heatDown), "Heat azalışı yeşil");
            Assert.AreEqual(green, DecisionEventCard.EffectEntryColor(trustUp));
            Assert.AreEqual(red, DecisionEventCard.EffectEntryColor(cashDown));
            Assert.AreEqual("Cash -$180", DecisionEventCard.EffectEntryText(cashDown));
            Assert.AreEqual("Heat +5", DecisionEventCard.EffectEntryText(heatUp));
        }

        [Test]
        public void DecisionCard_PaperTintsKeepTextContrast_AndBackdropClearsPortrait()
        {
            AssertContrast(UiTheme.Light100, DecisionEventCard.ChoicePaperUsableTint, 4.5f,
                "kâğıt doku seçenek zemini");
            AssertContrast(UiTheme.Light100, DecisionEventCard.ChoicePaperDisabledTint, 4.5f,
                "kâğıt doku pasif seçenek zemini");
            AssertContrast(UiTheme.Light100, DecisionEventCard.PaperBackdropTint, 4.5f,
                "kâğıt arka plan");
            AssertContrast(UiTheme.Gold400, DecisionEventCard.PaperBackdropTint, 4.5f,
                "başlık altın / kâğıt arka plan");
            // ART18-09: kâğıt dokusu tüm panelde tek arka plan katmanıdır; köşe
            // süsleri sağdaki güvenli bantta kalır, seçenek satırlarına kopyalanmaz.
            Assert.AreEqual(0f, DecisionEventCard.PaperBackdropLeft, 0.01f, "kâğıt arka plan paneli kaplar");
            Assert.AreEqual(0f, DecisionEventCard.PaperBackdropTop, 0.01f);
            Assert.AreEqual(0f, DecisionEventCard.PaperBackdropRight, 0.01f);
            Assert.AreEqual(0f, DecisionEventCard.PaperBackdropBottom, 0.01f);
            Assert.IsFalse(DecisionEventCard.PaperTextureOnChoiceRows,
                "seçenek satırlarında kâğıt/köşe süsü tekrarı yok");
            Assert.GreaterOrEqual(DecisionEventCard.ContentRightGap,
                DecisionEventCard.PaperCornerSafeMargin - 0.01f,
                "içerik kâğıt köşe süslerinin solunda güvenli payla kalır");
            Assert.GreaterOrEqual(DecisionEventCard.EffectIconSize, 14f, "etki ikonu okunur boyut");
        }

        // ------------------------------------------------------------ SceneBuilder bağlantısı

        [Test]
        public void SceneBuilder_WiresModalArtIntoPrefabs()
        {
            string path = Path.Combine(ResolveRepoRoot(), "Assets", "_Project", "Scripts", "Editor",
                "SceneBuilder.Modals.cs");
            string source = File.ReadAllText(path);
            StringAssert.Contains("ReportDecorFrame", source);
            StringAssert.Contains("ReportSafeBackdrop", source);
            StringAssert.Contains("ResultStamp", source);
            StringAssert.Contains("stampProfitSprite", source);
            StringAssert.Contains("reportIconIncome", source);
            StringAssert.Contains("medalBronzeSprite", source);
            StringAssert.Contains("roleIconSprites", source);
            StringAssert.Contains("traitIconSprites", source);
            StringAssert.Contains("statIconSprites", source);
            StringAssert.Contains("assignmentCardSprite", source);
            StringAssert.Contains("PaperBackdrop", source);
        }
    }
}
