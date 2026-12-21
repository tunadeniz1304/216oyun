using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix dalga C5: reviewer P1'leri ve R11 minor'lari.
    /// REV-05 ESC/Pause cakismasi, REV-06 BAL18-05 Barbut katalog varsayilani,
    /// HCI-R11-01 telefon ESC ipucu, R11-02 Sell items kapsulu, R11-03 gardirop
    /// aciklamasi, R11-04 High Card As yuksek ipucu, HCI18-07/08 sokak tooltip
    /// capasi ve Necmi plaketi ayrimi.
    /// </summary>
    [TestFixture]
    public class Fix18C5ReviewTests
    {
        private const string PhonePrefabPath = "Assets/_Project/Prefabs/UI/PhoneCallPanel.prefab";
        private const string NewspaperPrefabPath = "Assets/_Project/Prefabs/UI/NewspaperPanel.prefab";
        private const string PausePrefabPath = "Assets/_Project/Prefabs/UI/PauseSettingsPanel.prefab";
        private const string WardrobePrefabPath = "Assets/_Project/Prefabs/UI/WardrobeShopPanel.prefab";
        private const string CityMapPrefabPath = "Assets/_Project/Prefabs/UI/CityMapPanel.prefab";

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f
                && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        private static void AssertInside(Rect inner, Rect outer, string label)
        {
            const float eps = 0.01f;
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - eps, label + " sol");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - eps, label + " ust");
            Assert.LessOrEqual(inner.xMax, outer.xMax + eps, label + " sag");
            Assert.LessOrEqual(inner.yMax, outer.yMax + eps, label + " alt");
        }

        private static Rect TopLeftRect(Transform root, string name)
        {
            Transform t = UiLookup.FindChild(root, name);
            Assert.IsNotNull(t, name + " bulunmali");
            var r = t as RectTransform;
            Assert.IsNotNull(r, name + " RectTransform");
            Assert.AreEqual(new Vector2(0f, 1f), r.anchorMin, name + " anchorMin");
            Assert.AreEqual(new Vector2(0f, 1f), r.anchorMax, name + " anchorMax");
            Assert.AreEqual(new Vector2(0f, 1f), r.pivot, name + " pivot");
            return new Rect(r.anchoredPosition.x, -r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y);
        }

        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '(' || c == ')' || c == '$' || c == '%' || c == ',') width += 0.52f;
                else if (char.IsUpper(c)) width += 0.68f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.54f;
            }
            return width * fontSize + Mathf.Max(0, text.Length - 1) * spacing;
        }

        private static void InvokeAwake(MonoBehaviour component)
        {
            MethodInfo awake = component.GetType().GetMethod("Awake",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(awake, component.GetType().Name + ".Awake");
            awake.Invoke(component, null);
        }

        [SetUp]
        public void SetUp()
        {
            ModalEscapeGuard.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            ModalEscapeGuard.Reset();
        }

        // ------------------------------------------------------------ REV-05 ESC/Pause

        [Test]
        public void PauseEscapeDecision_BlocksForOpenModalOrConsumedEscape_AllowsCleanOpen()
        {
            Assert.IsTrue(PauseSettingsPanel.ShouldOpenOnEscape(false, false, false, false),
                "modal yokken ESC Pause acar");
            Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(false, false, true, false),
                "baska modal acikken Pause acilmaz");
            Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(false, false, false, true),
                "ayni karede ESC'yi modal tukettiyse Pause acilmaz");
            Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(false, true, false, false),
                "kayit slotlari acikken Pause acilmaz");
            Assert.IsFalse(PauseSettingsPanel.ShouldOpenOnEscape(true, false, false, false),
                "Pause acikken ESC acmaz (kapatma yolu)");

            ModalEscapeGuard.Consume();
            Assert.IsTrue(ModalEscapeGuard.ConsumedThisFrame);
            ModalEscapeGuard.Reset();
            Assert.IsFalse(ModalEscapeGuard.ConsumedThisFrame);
        }

        [Test]
        public void PhoneOpen_EscapeClosesOnlyPhone_AndPauseDoesNotOpen()
        {
            GameObject root = new GameObject("C5EscapePhoneRoot");
            GameObject phoneObj = null;
            GameObject pauseObj = null;
            try
            {
                GameObject phonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PhonePrefabPath);
                GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
                Assert.IsNotNull(phonePrefab, PhonePrefabPath);
                Assert.IsNotNull(pausePrefab, PausePrefabPath);

                phoneObj = Object.Instantiate(phonePrefab, root.transform);
                pauseObj = Object.Instantiate(pausePrefab, root.transform);
                var phone = phoneObj.GetComponent<PhoneCallPanel>();
                var pause = pauseObj.GetComponent<PauseSettingsPanel>();
                Assert.IsNotNull(phone);
                Assert.IsNotNull(pause);
                InvokeAwake(pause);

                phone.Show(new PhoneCallEntry
                {
                    Id = "necmi_street",
                    CallerEn = "Kara Necmi",
                    PortraitId = "kara_necmi",
                    LineEn = "Line.",
                    SubLineEn = "Sub."
                });
                Assert.IsTrue(phone.IsOpen);
                Assert.IsFalse(pause.IsOpen);

                // Pause dinleyicisi ayni karede once calissa bile acik modal guard'i engeller.
                Assert.IsFalse(pause.HandleEscapePressed(), "telefon acikken Pause ESC'yi acmamali");
                Assert.IsFalse(pause.IsOpen, "telefon acikken Pause kapali kalmali");

                // Telefon ESC'yi tuketir ve kapanir.
                Assert.IsTrue(phone.HandleDismissInput(true));
                Assert.IsFalse(phone.IsOpen);
                Assert.IsTrue(ModalEscapeGuard.ConsumedThisFrame, "telefon ESC'yi tuketmeli");

                // Pause ayni karede sonra calissa da tuketilmis ESC ile acilmaz.
                Assert.IsFalse(pause.HandleEscapePressed(), "tuketilmis ESC ikinci kez Pause acmamali");
                Assert.IsFalse(pause.IsOpen);

                // Hic modal yokken ve yeni karede (tuketim sifir) ESC Pause acar.
                ModalEscapeGuard.Reset();
                Assert.IsTrue(pause.HandleEscapePressed(), "modal yokken ESC Pause acmali");
                Assert.IsTrue(pause.IsOpen);
                Assert.IsTrue(pause.HandleEscapePressed(), "Pause acikken ESC kapatmali");
                Assert.IsFalse(pause.IsOpen);
            }
            finally
            {
                if (pauseObj != null) Object.DestroyImmediate(pauseObj);
                if (phoneObj != null) Object.DestroyImmediate(phoneObj);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void NewspaperOpen_EscapeClosesOnlyNewspaper_AndPauseDoesNotOpen()
        {
            GameObject root = new GameObject("C5EscapeNewsRoot");
            GameObject newsObj = null;
            GameObject pauseObj = null;
            try
            {
                GameObject newsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NewspaperPrefabPath);
                GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PausePrefabPath);
                Assert.IsNotNull(newsPrefab, NewspaperPrefabPath);
                Assert.IsNotNull(pausePrefab, PausePrefabPath);

                newsObj = Object.Instantiate(newsPrefab, root.transform);
                pauseObj = Object.Instantiate(pausePrefab, root.transform);
                var news = newsObj.GetComponent<NewspaperPanel>();
                var pause = pauseObj.GetComponent<PauseSettingsPanel>();
                Assert.IsNotNull(news);
                Assert.IsNotNull(pause);
                InvokeAwake(pause);

                news.Show(new NewspaperEntry
                {
                    Id = "first_venue",
                    HeadlineEn = "Headline",
                    SubheadlineEn = "Sub",
                    BodyEn = "Body"
                });
                Assert.IsTrue(news.IsOpen);

                Assert.IsFalse(pause.HandleEscapePressed(), "gazete acikken Pause ESC'yi acmamali");
                Assert.IsFalse(pause.IsOpen, "gazete acikken Pause kapali kalmali");

                Assert.IsTrue(news.HandleDismissInput(true, false));
                Assert.IsFalse(news.IsOpen);
                Assert.IsTrue(ModalEscapeGuard.ConsumedThisFrame, "gazete ESC'yi tuketmeli");

                Assert.IsFalse(pause.HandleEscapePressed(), "tuketilmis ESC Pause acmamali");
                Assert.IsFalse(pause.IsOpen);

                ModalEscapeGuard.Reset();
                Assert.IsTrue(pause.HandleEscapePressed(), "modal yokken ESC Pause acmali");
                Assert.IsTrue(pause.IsOpen);
            }
            finally
            {
                if (pauseObj != null) Object.DestroyImmediate(pauseObj);
                if (newsObj != null) Object.DestroyImmediate(newsObj);
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------ REV-06 BAL18-05 Barbut katalog

        // ------------------------------------------------------------ HCI-R11-01 telefon ESC ipucu

        [Test]
        public void PhoneEscHint_SitsInsideSafeArea_AboveGoldFrame_WithoutOverlappingButton()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PhonePrefabPath);
            Assert.IsNotNull(prefab, PhonePrefabPath);
            Transform sheet = UiLookup.FindChild(prefab.transform, "PhoneSheet");
            Assert.IsNotNull(sheet);
            Rect sheetRect = new Rect(0f, 0f, 1120f, 680f);
            Rect hint = TopLeftRect(sheet, "EscHintText");
            Rect button = TopLeftRect(sheet, "CloseButton");

            AssertInside(hint, sheetRect, "ESC ipucu telefon yapragi icinde");
            Assert.IsFalse(Overlaps(hint, button), "ESC ipucu GOT IT butonuna binmez");
            Assert.GreaterOrEqual(button.yMin - hint.yMax, 8f, "ipucu ile buton arasi nefes");
            const float frameInset = 29f;
            Assert.GreaterOrEqual(hint.xMin, frameInset + 8f, "altin cerceveden sol ic pay");
            Assert.LessOrEqual(hint.xMax, sheetRect.width - frameInset - 8f, "altin cerceveden sag ic pay");
            Assert.GreaterOrEqual(hint.yMin, frameInset + 8f, "altin cerceveden ust ic pay");
            Assert.LessOrEqual(hint.yMax, sheetRect.height - frameInset - 8f,
                "ipucu altin alt cerceve cizgisinin ustunde (>=8 px)");

            TextMeshProUGUI tmp = UiLookup.FindText(sheet, "EscHintText");
            Assert.IsNotNull(tmp);
            Assert.AreEqual(PhoneCallPanel.EscHintText, tmp.text);
            Assert.GreaterOrEqual(PhoneCallPanel.EscHintFontSize, 14f);
            Assert.AreEqual(PhoneCallPanel.EscHintTop, hint.y, 0.01f);
            Assert.AreEqual(PhoneCallPanel.EscHintX, hint.x, 0.01f);
        }

        // ------------------------------------------------------------ HCI-R11-02 Sell items kapsulu

        [Test]
        public void RelocateSwitchPill_FitsAllLabelsWithPadding_AndStaysInRow()
        {
            Assert.GreaterOrEqual(CityMapPanel.ConfirmSwitchPillWidth, 104f,
                "Sell items kapsulu 86 px'ten genis olmali");
            float rightEdge = CityMapPanel.ConfirmSwitchPillX + CityMapPanel.ConfirmSwitchPillWidth;
            float rowRight = CityMapPanel.ConfirmRowX + CityMapPanel.ConfirmRowWidth;
            Assert.LessOrEqual(rightEdge, rowRight, "kapsul satir icinde");
            Assert.Greater(CityMapPanel.ConfirmSwitchTextInsetX, 0f, "metin yatay nefes payi");
            float textWidth = CityMapPanel.ConfirmSwitchPillWidth - 2f * CityMapPanel.ConfirmSwitchTextInsetX;
            string[] labels =
            {
                CityMapPanel.ItemsToggleSellLabel, CityMapPanel.ItemsToggleMoveLabel,
                CityMapPanel.OldVenueToggleSellLabel, CityMapPanel.OldVenueToggleKeepLabel
            };
            for (int i = 0; i < labels.Length; i++)
            {
                float need = EstimateWidth(labels[i], 16f, 1f);
                Assert.LessOrEqual(need, textWidth, labels[i] + " kapsule nefes payiyla sigar");
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CityMapPrefabPath);
            Assert.IsNotNull(prefab, CityMapPrefabPath);
            RectTransform pill = UiLookup.FindChild(prefab.transform,
                "RelocationConfirmPanel/SummaryCard/ItemsModeButton/SwitchPill") as RectTransform;
            Assert.IsNotNull(pill, "Items SwitchPill prefab'ta");
            Assert.AreEqual(CityMapPanel.ConfirmSwitchPillWidth, pill.sizeDelta.x, 0.01f,
                "prefab kapsul genisligi guncel");
            Assert.AreEqual(CityMapPanel.ConfirmSwitchPillX, pill.anchoredPosition.x, 0.01f);
        }

        // ------------------------------------------------------------ HCI-R11-03 gardirop aciklamasi

        [Test]
        public void WardrobePrestigeHelp_IsReadableSize_WithEnoughRoom_NoOverlap()
        {
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeHelpFontSize, 14f);
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeHelpFontSizeMin, 13f);
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeHelpHeight, 80f,
                "aciklama 5 satiri tasmadan alir");
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect help = WardrobeShopPanel.DetailPrestigeHelpScreenRect();
            Rect listHint = WardrobeShopPanel.DetailListHintScreenRect();
            AssertInside(help, detail, "prestige aciklamasi");
            Assert.IsFalse(Overlaps(help, listHint), "aciklama mini etiketle cakismaz");
            Assert.LessOrEqual(detail.yMax,
                WardrobeShopPanel.PanelScreenY + WardrobeShopPanel.ButtonTop - 8f,
                "detay karti buton bandina tasmaz");
            Assert.GreaterOrEqual(help.yMax, listHint.yMax + 70f);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WardrobePrefabPath);
            Assert.IsNotNull(prefab, WardrobePrefabPath);
            RectTransform card = UiLookup.FindChild(prefab.transform, "DetailCard") as RectTransform;
            Assert.IsNotNull(card, "DetailCard prefab'ta");
            Assert.AreEqual(WardrobeShopPanel.DetailHeight, card.sizeDelta.y, 0.01f,
                "detay karti prefab boyu guncel");
        }

        // ------------------------------------------------------------ BAL18-05/06/07/08

        [Test]
        public void PlanPanelPrefab_ItemUpkeepLabelIsExplicit()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/PlanPanel.prefab");
            Assert.IsNotNull(prefab, "PlanPanel.prefab");
            bool foundLabel = false;
            TextMeshProUGUI[] texts = prefab.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                StringAssert.DoesNotContain("NIGHTLY UPKEEP", texts[i].text ?? "");
                if (texts[i].text == PlanPanelController.ItemUpkeepLabel) foundLabel = true;
            }
            Assert.IsTrue(foundLabel, "PlanPanel prefab 'ITEM UPKEEP ONLY' etiketini tasimali");
        }

        [Test]
        public void Catalog_HasVenueCrapsTable_AsKindDefault_WithHalfRefundRtp()
        {
            ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(
                "Assets/_Project/ScriptableObjects/ContentCatalog.asset");
            Assert.IsNotNull(catalog, "ContentCatalog.asset");

            GameDefinitionData venue;
            Assert.IsTrue(catalog.TryGetGame("craps_table", out venue), "craps_table kaydi olmali");
            Assert.AreEqual(GameKind.StreetCraps, venue.Kind);
            Assert.IsTrue(venue.RequiresDealer);
            Assert.AreEqual(11f / 12f, venue.DefaultRtp, 1e-5f, "mekan varsayilan RTP 11/12 (~%91,67)");
            Assert.GreaterOrEqual(venue.RuleVariants.Count, 2);
            Assert.AreEqual(MiniGameVariantIds.CrapsSevenHalfRefund, venue.RuleVariants[0].Id,
                "mekan varsayilan varyanti seven_half_refund");
            Assert.AreEqual(1f / 12f, venue.RuleVariants[0].HouseEdge, 1e-5f);
            Assert.IsTrue(venue.RuleVariants.Exists(v => v.Id == MiniGameVariantIds.CrapsSevenHouseWins),
                "seven_house_wins secilebilir varyant olarak kalmali");

            GameDefinitionData byKind;
            Assert.IsTrue(catalog.TryGetGameByKind(GameKind.StreetCraps, out byKind));
            Assert.AreEqual("craps_table", byKind.Id, "Kind lookup mekan varsayilanini donmeli");
            Assert.AreEqual(MiniGameVariantIds.CrapsSevenHalfRefund, byKind.RuleVariants[0].Id);
            Assert.AreEqual(11f / 12f, 1f - byKind.RuleVariants[0].HouseEdge, 1e-5f);

            GameDefinitionData street;
            Assert.IsFalse(catalog.TryGetGame("street_craps", out street), "D-29: sokak barbut tanimi silindi");

            CatalogValidationResult validation = ContentCatalogValidator.Validate(catalog);
            Assert.IsTrue(validation.IsValid, string.Join("; ", validation.Errors));
        }

        [Test]
        public void Catalog_BlackjackDefaultsTo6To5_AndDefaultAssignmentPersists()
        {
            ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(
                "Assets/_Project/ScriptableObjects/ContentCatalog.asset");
            Assert.IsNotNull(catalog);
            GameDefinitionData bj;
            Assert.IsTrue(catalog.TryGetGame("blackjack", out bj), "blackjack kaydi olmali");
            Assert.AreEqual(MiniGameVariantIds.Blackjack65, bj.RuleVariants[0].Id,
                "BAL18-05: mekan varsayilan varyanti 6:5 (ilk sirada)");
            Assert.AreEqual(1f - BlackjackMath.ExpectedRtp65StandSoft17, bj.RuleVariants[0].HouseEdge, 1e-4f);
            Assert.AreEqual(BlackjackMath.ExpectedRtp65StandSoft17, bj.DefaultRtp, 1e-4f);
            Assert.IsTrue(bj.RuleVariants.Exists(v => v.Id == MiniGameVariantIds.Blackjack32),
                "3:2 durust masa acik secim olarak kalmali");

            // Masa atamasi bos ise ilk varyant (6:5) mekan varsayilanidir.
            string variantId = bj.RuleVariants[0].Id;
            float targetRtp = 1f - bj.RuleVariants[0].HouseEdge;
            Assert.AreEqual(MiniGameVariantIds.Blackjack65, variantId);
            Assert.AreEqual(BlackjackMath.ExpectedRtp65StandSoft17, targetRtp, 1e-4f);

            var defaultSession = new BlackjackSession(bj);
            defaultSession.StartRound(100, variantId, targetRtp, new SeededTestRandom(7));
            Assert.AreEqual(BlackjackMath.ExpectedRtp65StandSoft17, defaultSession.TargetRtp, 1e-4f,
                "bos/atanmis varyantla acilan mekan masasi 6:5 RTP tasir");

            var emptyVariantSession = new BlackjackSession(bj);
            emptyVariantSession.StartRound(100, "", 0f, new SeededTestRandom(7));
            Assert.AreEqual(BlackjackMath.ExpectedRtp65StandSoft17, emptyVariantSession.TargetRtp, 1e-4f);

            var explicit32 = new BlackjackSession(bj);
            explicit32.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new SeededTestRandom(7));
            Assert.AreEqual(BlackjackMath.ExpectedRtp32StandSoft17, explicit32.TargetRtp, 1e-4f);

            GameType blackjackAsset = AssetDatabase.LoadAssetAtPath<GameType>(
                "Assets/_Project/ScriptableObjects/Games/blackjack.asset");
            Assert.IsNotNull(blackjackAsset, "blackjack.asset");
            Assert.AreEqual(MiniGameVariantIds.Blackjack65, blackjackAsset.RuleVariants[0].Id);
            Assert.AreEqual(BlackjackMath.ExpectedRtp65StandSoft17, blackjackAsset.DefaultRtp, 1e-4f);

            GameType hiLoAsset = AssetDatabase.LoadAssetAtPath<GameType>(
                "Assets/_Project/ScriptableObjects/Games/hi_lo.asset");
            Assert.IsNotNull(hiLoAsset, "hi_lo.asset");
            Assert.IsNull(hiLoAsset.RuleVariants.Find(v => v.Id == "street_standard"),
                "D-29: hi_lo.asset sokak varyanti silindi");
        }

        [Test]
        public void Catalog_Bal18Tuning_MatchesGeneratorAndBalanceDefaults()
        {
            ContentCatalog catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(
                "Assets/_Project/ScriptableObjects/ContentCatalog.asset");
            Assert.IsNotNull(catalog);
            BalanceConfig balanceAsset = AssetDatabase.LoadAssetAtPath<BalanceConfig>(
                "Assets/_Project/ScriptableObjects/BalanceConfig.asset");
            Assert.IsNotNull(balanceAsset, "BalanceConfig.asset");
            Assert.AreEqual(18f, catalog.Balance.BarGrossSpendPerCustomer, 1e-4f);
            Assert.AreEqual(18f, balanceAsset.Data.BarGrossSpendPerCustomer, 1e-4f);
            Assert.AreEqual(1.25f, catalog.Balance.WaiterBarMultiplier, 1e-4f);
            Assert.AreEqual(1.25f, balanceAsset.Data.WaiterBarMultiplier, 1e-4f);

            var expected = new Dictionary<string, int[]>
            {
                // HE-41 (D-30 C): slot, wheel, roulette, blackjack MinTier 2 (ItemCatalogDefaults).
                // SO'lar #218 (HE-46) Unity turunda yeniden üretilene kadar 1 kalır; bu satırlar
                // için 1 ya da 2 kabul edilir (aşağıda d30Items). Barbut BALANCE §4'te 1.
                { "street_craps_table", new[] { 1200, 0, 1 } },
                { "slot_machine", new[] { 1000, 45, 1 } },
                { "wheel_of_fortune", new[] { 2200, 5, 1 } },
                { "crash_machine", new[] { 900, 20, 2 } },
                { "mines_machine", new[] { 800, 15, 2 } },
                { "hilo_table", new[] { 400, 0, 1 } },
                { "bar_counter", new[] { 900, 5, 1 } },
                { "roulette_table", new[] { 3000, 0, 1 } },
                { "blackjack_table", new[] { 1500, 0, 1 } },
                { "video_poker_machine", new[] { 900, 15, 3 } }
            };
            List<ItemCatalogEntry> defaults = ItemCatalogDefaults.CreateAll();
            var d30Items = new HashSet<string> { "slot_machine", "wheel_of_fortune", "roulette_table", "blackjack_table" };
            foreach (var pair in expected)
            {
                ItemDefinitionData item;
                Assert.IsTrue(catalog.TryGetItem(pair.Key, out item), pair.Key + " katalogda olmali");
                Assert.AreEqual(pair.Value[0], item.PriceStandard, pair.Key + " fiyat");
                Assert.AreEqual(pair.Value[1], item.NightlyUpkeep, pair.Key + " gider");
                if (d30Items.Contains(pair.Key))
                    Assert.That(item.MinTier, Is.EqualTo(1).Or.EqualTo(2), pair.Key + " MinTier (HE-41: SO #218'e kadar 1, sonra 2)");
                else
                    Assert.AreEqual(pair.Value[2], item.MinTier, pair.Key + " MinTier");
                ItemCatalogEntry entry = defaults.Find(e => e.Data.Id == pair.Key);
                Assert.IsNotNull(entry, pair.Key + " ItemCatalogDefaults");
                Assert.AreEqual(item.PriceStandard, entry.Data.PriceStandard, pair.Key + " generator fiyat senkronu");
                Assert.AreEqual(item.NightlyUpkeep, entry.Data.NightlyUpkeep, pair.Key + " generator gider senkronu");
                HouseEdge.Data.Item itemAsset = AssetDatabase.LoadAssetAtPath<HouseEdge.Data.Item>(
                    "Assets/_Project/ScriptableObjects/Items/" + pair.Key + ".asset");
                Assert.IsNotNull(itemAsset, pair.Key + ".asset");
                Assert.AreEqual(item.PriceStandard, itemAsset.PriceStandard, pair.Key + " item asset fiyat");
                Assert.AreEqual(item.NightlyUpkeep, itemAsset.NightlyUpkeep, pair.Key + " item asset gider");
            }
            ItemDefinitionData craps;
            Assert.IsTrue(catalog.TryGetItem("street_craps_table", out craps));
            Assert.AreEqual(EconomyBalanceDefaults.HandleFactorFor(GameKind.StreetCraps), craps.HandleFactor, 1e-4f);
            ItemDefinitionData wheel;
            Assert.IsTrue(catalog.TryGetItem("wheel_of_fortune", out wheel));
            Assert.AreEqual(EconomyBalanceDefaults.HandleFactorFor(GameKind.Wheel), wheel.HandleFactor, 1e-4f);
            ItemDefinitionData slot;
            Assert.IsTrue(catalog.TryGetItem("slot_machine", out slot));
            Assert.AreEqual(7.5f, slot.HandleFactor, 1e-4f);

            RoomDefinitionData bar;
            Assert.IsTrue(catalog.TryGetRoom("bar", out bar), "bar odasi");
            Assert.AreEqual(25, bar.NightlyRentIncrease, "BAL18-09 bar kirası");

            StaffRoleData manager;
            Assert.IsTrue(catalog.TryGetStaffRole("manager", out manager), "manager rolu");
            Assert.AreEqual(2, manager.MinTier, "BAL18-06 Manager MinTier 2");
        }
    }
}
