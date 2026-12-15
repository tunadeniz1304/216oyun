using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-26 (r11): Tier3 DECOR ikonlarinin 112 px görsel alanini tutarli
    /// doldurmasi, Tier3 varsayilan dekor onizlemelerinin sahipsiz kabuk
    /// odalarda da gorunmesi, yerlesitirme hayaletinin aydinlik sahnede okunur
    /// kalmasi ve siralama baslik/alt baslik/rozet metinlerinin tek durum
    /// kaynagindan (Night 1/6/7/8/12) tutarli uretilmesi.
    /// </summary>
    [TestFixture]
    public class Fix26R10VisualTests
    {
        private static readonly string[] DecorCardIds =
        {
            "chandelier", "neon_sign", "plant", "painting", "rug", "vip_lounge_table",
            "payphone", "jukebox", "stage_platform", "crt_tv", "cassette_radio"
        };

        // ------------------------------------------------------------
        // 1. Siralama basligi tek durum kaynagi (BUG-R11-08)
        // ------------------------------------------------------------

        [Test]
        public void RankingHeader_SingleSourceOfTruth_Nights1_6_7_8_12()
        {
            // Night 1: ilk tablo Night 7; kalan 6 gece; canli onizleme, yayin iddiasi yok.
            RankingPanel.RankingHeaderModel h1 = RankingPanel.BuildHeader(1, 7, 0, false);
            Assert.AreEqual("First ranking table opens on Night 7", h1.EmptyTitle);
            StringAssert.Contains("6 nights", h1.Subtitle);
            Assert.AreEqual("FIRST TABLE · NIGHT 7", h1.BadgeText);
            Assert.AreEqual("Live · night 1", h1.PostedLabel);
            Assert.AreEqual(RankingPanel.LiveTableTitleText, h1.TableTitle);
            Assert.IsFalse(h1.HasSnapshot);
            Assert.IsTrue(h1.BeforeFirstTable);
            StringAssert.DoesNotContain("Posted", h1.PostedLabel);
            StringAssert.DoesNotContain("Posts night", h1.PostedLabel);

            // Night 6: 1 gece kaldi.
            RankingPanel.RankingHeaderModel h6 = RankingPanel.BuildHeader(6, 7, 0, false);
            StringAssert.Contains("1 night", h6.Subtitle);
            Assert.AreEqual("FIRST TABLE · NIGHT 7", h6.BadgeText);
            Assert.AreEqual("Live · night 6", h6.PostedLabel);

            // Night 7 (snapshot yok): "opens on Night 7" ARTIK GORUNMEZ; canli Week 1.
            RankingPanel.RankingHeaderModel h7 = RankingPanel.BuildHeader(7, 7, 0, false);
            StringAssert.DoesNotContain("opens on Night 7", h7.EmptyTitle);
            StringAssert.Contains("Week 1 live standings", h7.EmptyTitle);
            StringAssert.Contains("weekly", h7.Subtitle);
            Assert.AreEqual("LIVE · WEEK 1", h7.BadgeText);
            Assert.AreEqual("Live · night 7", h7.PostedLabel);
            Assert.IsFalse(h7.BeforeFirstTable);

            // Night 7 snapshot yayinlandi: baslik/alt baslik/rozet/tablo ayni hafta ve gece.
            RankingPanel.RankingHeaderModel h7s = RankingPanel.BuildHeader(7, 7, 7, true);
            Assert.AreEqual("Week 1 standings · posted Night 7", h7s.EmptyTitle);
            Assert.AreEqual(h7s.EmptyTitle, h7s.ModalTitle);
            StringAssert.Contains("Posted Night 7", h7s.Subtitle);
            Assert.AreEqual("Posted night 7", h7s.PostedLabel);
            StringAssert.Contains("WEEK 1", h7s.BadgeText);
            StringAssert.Contains("NIGHT 7", h7s.BadgeText);
            Assert.AreEqual(RankingPanel.WeeklyTableTitleText, h7s.TableTitle);
            Assert.IsFalse(h7s.BeforeFirstTable);

            // Night 8 + snapshot night 7: Week 1 posted Night 7 (canli Week 2 denmez).
            RankingPanel.RankingHeaderModel h8s = RankingPanel.BuildHeader(8, 7, 7, true);
            Assert.AreEqual("Week 1 standings · posted Night 7", h8s.ModalTitle);
            Assert.AreEqual("Week 1 standings · posted Night 7", h8s.EmptyTitle);
            Assert.AreEqual("Posted night 7", h8s.PostedLabel);
            StringAssert.Contains("WEEK 1", h8s.BadgeText);
            StringAssert.DoesNotContain("opens", h8s.EmptyTitle);

            // Night 8 (snapshot yok): canli Week 2; gece 7ye dair yanlis metin yok.
            RankingPanel.RankingHeaderModel h8 = RankingPanel.BuildHeader(8, 7, 0, false);
            StringAssert.Contains("Week 2 live standings", h8.EmptyTitle);
            Assert.AreEqual("LIVE · WEEK 2", h8.BadgeText);
            Assert.AreEqual("Live · night 8", h8.PostedLabel);
            StringAssert.Contains("weekly", h8.Subtitle);
            StringAssert.DoesNotContain("NIGHT 7", h8.BadgeText);
            StringAssert.DoesNotContain("opens", h8.EmptyTitle);

            // Night 12: son snapshot hala night 7 ise Week 1 posted Night 7.
            RankingPanel.RankingHeaderModel h12s = RankingPanel.BuildHeader(12, 7, 7, true);
            Assert.AreEqual("Week 1 standings · posted Night 7", h12s.ModalTitle);
            Assert.AreEqual("Posted night 7", h12s.PostedLabel);
            StringAssert.Contains("WEEK 1", h12s.BadgeText);
            StringAssert.Contains("NIGHT 7", h12s.BadgeText);

            // Night 12 (snapshot yok): canli Week 2, night 7 metni yok.
            RankingPanel.RankingHeaderModel h12 = RankingPanel.BuildHeader(12, 7, 0, false);
            StringAssert.Contains("Week 2 live standings", h12.EmptyTitle);
            Assert.AreEqual("LIVE · WEEK 2", h12.BadgeText);
            Assert.AreEqual("Live · night 12", h12.PostedLabel);
            StringAssert.DoesNotContain("NIGHT 7", h12.BadgeText);
            StringAssert.DoesNotContain("opens", h12.EmptyTitle);

            // Legacy sarmalayicilar ayni modeli dondurur.
            Assert.AreEqual(h12.EmptyTitle, RankingPanel.EmptyTitleFor(12, 7, 0, false));
            Assert.AreEqual(h12.ModalTitle, RankingPanel.RankingTitleFor(12, 7, 0, false));
            Assert.AreEqual(h12.BadgeText, RankingPanel.BadgeTextFor(12, 7));
            Assert.AreEqual(h8s.BadgeText, RankingPanel.BadgeTextFor(8, 7, 7, true));
            Assert.AreEqual(h8s.TableTitle, RankingPanel.TableTitleFor(8, 7, 7, true));
        }

        [Test]
        public void RankingHeader_BeforeFirstTable_AllFieldsAgreeOnOpeningNight()
        {
            for (int night = 1; night < 7; night++)
            {
                RankingPanel.RankingHeaderModel h = RankingPanel.BuildHeader(night, 7, 0, false);
                Assert.AreEqual("First ranking table opens on Night 7", h.EmptyTitle);
                StringAssert.Contains("night 7", h.Subtitle);
                string expectedRemaining = (7 - night) == 1 ? "1 night" : (7 - night) + " nights";
                StringAssert.Contains(expectedRemaining, h.Subtitle);
                Assert.AreEqual("FIRST TABLE · NIGHT 7", h.BadgeText);
                Assert.AreEqual("Live · night " + night, h.PostedLabel);
                Assert.AreEqual(RankingPanel.LiveTableTitleText, h.TableTitle);
                Assert.IsFalse(h.PostedLabel.Contains("Posted"));
                Assert.IsFalse(h.PostedLabel.Contains("night 7"));
            }
        }

        // ------------------------------------------------------------
        // 2. Tier3 DECOR ikonlari 112 px görsel alani (BUG-R11-06)
        // ------------------------------------------------------------

        [Test]
        public void DecorCardIcons_HaveContentCropAndFill112pxAreaConsistently()
        {
            for (int i = 0; i < DecorCardIds.Length; i++)
            {
                string name = "ui_rp3_card_" + DecorCardIds[i];
                Rect crop;
                Assert.IsTrue(BuildCatalogRules.TryGetCardArtCrop(name, out crop), name + " crop tanimli");
                Assert.Greater(crop.width, 0.1f, name + " genislik");
                Assert.Greater(crop.height, 0.1f, name + " yukseklik");
                Assert.LessOrEqual(crop.xMax, 1.001f, name + " sag sinir");
                Assert.LessOrEqual(crop.yMax, 1.001f, name + " ust sinir");
                Vector2 fit = BuildCatalogRules.CardIconFitSize(crop.width, crop.height);
                Assert.AreEqual(BuildCatalogRules.CardIconVisibleHeight, fit.y, 0.01f,
                    name + " ikon yuksekligi 112 px görsel alanini doldurur");
                Assert.LessOrEqual(fit.x, BuildCatalogRules.CardIconMaxWidth + 0.01f, name + " max genislik");
                Assert.LessOrEqual(fit.x, UiLookup.CatalogCardWidth, name + " kart genisligine tasmaz");
                Assert.GreaterOrEqual(fit.x, 40f, name + " okunur genislik");
            }

            // Genis dekorlar (sahne, hali) yatayda da görsel alani doldurur.
            Rect stageCrop;
            Assert.IsTrue(BuildCatalogRules.TryGetCardArtCrop("ui_rp3_card_stage_platform", out stageCrop));
            Vector2 stageFit = BuildCatalogRules.CardIconFitSize(stageCrop.width, stageCrop.height);
            Assert.Greater(stageFit.x, 160f, "sahne platformu yatayda doldurur");
            Assert.AreEqual(112f, stageFit.y, 0.01f);
            Rect rugCrop;
            Assert.IsTrue(BuildCatalogRules.TryGetCardArtCrop("ui_rp3_card_rug", out rugCrop));
            Vector2 rugFit = BuildCatalogRules.CardIconFitSize(rugCrop.width, rugCrop.height);
            Assert.Greater(rugFit.x, 200f, "hali neredeyse tüm genisligi kaplar");
            Assert.LessOrEqual(rugFit.x, UiLookup.CatalogCardWidth);

            // Kaynak kart görseli olmayan DECOR esyasi itm_* sprite'indan kirpilir.
            Rect itmCrop;
            Assert.IsTrue(BuildCatalogRules.TryGetCardArtCrop("itm_chandelier_standard_a", out itmCrop));
            Vector2 itmFit = BuildCatalogRules.CardIconFitSize(itmCrop.width, itmCrop.height);
            Assert.AreEqual(112f, itmFit.y, 0.01f);
            Assert.Greater(itmFit.x, 60f);
            Rect unknownCrop;
            Assert.IsFalse(BuildCatalogRules.TryGetCardArtCrop("ui_rp3_card_unknown_item", out unknownCrop));
            Assert.IsFalse(BuildCatalogRules.TryGetCardArtCrop("", out unknownCrop));

            // Tema karti onizlemesi de görsel alani neredeyse tamamen doldurur.
            Assert.GreaterOrEqual(BuildCatalogRules.ThemePreviewIconHeight, 100f);
            Assert.GreaterOrEqual(BuildCatalogRules.ThemePreviewIconWidth, 200f);
            Assert.LessOrEqual(BuildCatalogRules.ThemePreviewIconWidth, UiLookup.CatalogCardWidth);
            Assert.LessOrEqual(BuildCatalogRules.ThemePreviewIconHeight, UiLookup.CatalogCardImageHeight);
        }

        // ------------------------------------------------------------
        // 3. Tier3 varsayilan dekor sahnede (VP10-09 / BUG-R11-06)
        // ------------------------------------------------------------

        [Test]
        public void Tier3DefaultDecor_ShowsInUnownedShellRoomsAndIsReadableSize()
        {
            // Taze Tier3 mekani yalnizca Main Hall sahibiyle acilir; Bar/Stage/VipRoom
            // kabuk olsa da dekor onizlemesi gorunur. Gercek yerlesim gelince gizlenir.
            Assert.IsTrue(Tier3DecorPreviewRules.ShouldShowDefaultDecor(false, 0), "sahipsiz kabuk oda");
            Assert.IsTrue(Tier3DecorPreviewRules.ShouldShowDefaultDecor(true, 0), "sahip olunan bos oda");
            Assert.IsFalse(Tier3DecorPreviewRules.ShouldShowDefaultDecor(true, 1), "yerlesim varken onizleme yok");
            Assert.IsFalse(Tier3DecorPreviewRules.ShouldShowDefaultDecor(false, 2));

            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Bar).Count, 3, "bar + 2 tabure");
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Stage).Count, 1, "sahne");
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.VipRoom).Count, 2, "VIP masa + avize");

            Tier3DecorSpec[] specs = VenueLayoutDefaults.Tier3DefaultDecor();
            bool sawBar = false, sawStage = false, sawChandelier = false, sawVip = false, sawStool = false;
            for (int i = 0; i < specs.Length; i++)
            {
                Tier3DecorSpec spec = specs[i];
                if (spec.SpriteKey == VenueLayoutDefaults.Tier3BarCounterSprite)
                {
                    sawBar = true;
                    Assert.GreaterOrEqual(spec.Scale, 1.9f, "bar tezgahi sahnede okunur boy");
                }
                else if (spec.SpriteKey == VenueLayoutDefaults.Tier3StageSprite)
                {
                    sawStage = true;
                    Assert.GreaterOrEqual(spec.Scale, 1.2f, "sahne platformu");
                }
                else if (spec.SpriteKey == VenueLayoutDefaults.Tier3ChandelierSprite)
                {
                    sawChandelier = true;
                    Assert.GreaterOrEqual(spec.Scale, 2.0f, "avize 512 tuvalde kucuk icerikli");
                }
                else if (spec.SpriteKey == VenueLayoutDefaults.Tier3VipTableSprite)
                {
                    sawVip = true;
                    Assert.GreaterOrEqual(spec.Scale, 2.2f, "VIP masa sahnede okunur boy");
                }
                else if (spec.SpriteKey == VenueLayoutDefaults.Tier3BarStoolSprite)
                {
                    sawStool = true;
                    Assert.GreaterOrEqual(spec.Scale, 1.5f, "tabure okunur boy");
                }
            }
            Assert.IsTrue(sawBar && sawStage && sawChandelier && sawVip && sawStool,
                "bar, sahne, avize, VIP masa ve tabure onizlemesi tanimli");
        }

        // ------------------------------------------------------------
        // 4. Yerlesitirme hayaleti aydinlik sahnede okunur
        // ------------------------------------------------------------

        [Test]
        public void PlacementGhost_ReadableInBrightSceneWithHintPill()
        {
            Assert.That(ItemPlacementView.GhostValidColor.a, Is.InRange(0.60f, 0.75f), "yesil hayalet yeterince opak");
            Assert.That(ItemPlacementView.GhostInvalidColor.a, Is.InRange(0.60f, 0.75f), "kirmizi hayalet yeterince opak");
            Assert.That(ItemPlacementView.GhostCellFillAlpha, Is.InRange(0.30f, 0.50f), "hucre dolgusu gorunur");
            Assert.That(ItemPlacementView.GhostFrameThickness, Is.InRange(0.06f, 0.10f), "cerceve kalinligi");
            Assert.GreaterOrEqual(ItemPlacementView.GhostFrameColor(true).a, 0.9f);
            Assert.GreaterOrEqual(ItemPlacementView.GhostFrameColor(false).a, 0.9f);

            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlacementGhostHintLayout.TextColor,
                PlacementGhostHintLayout.SurfaceColor), 4.5f, "ipucu pili metni okunur");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlacementGhostHintLayout.BorderColor,
                PlacementGhostHintLayout.SurfaceColor), 3f, "ipucu pili altin cercevesi okunur");
            Assert.AreEqual(PlacementGhostHintLayout.HintText, ItemPlacementView.GhostHintText);
            Rect hint = PlacementGhostHintLayout.ResolveRect(700f, 560f);
            Assert.AreEqual(PlacementGhostHintLayout.HintWidth, hint.width, 0.01f);
            Assert.AreEqual(PlacementGhostHintLayout.HintHeight, hint.height, 0.01f);
        }
    }
}
