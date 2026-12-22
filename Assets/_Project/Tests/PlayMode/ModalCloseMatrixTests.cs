using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HouseEdge.Tests.PlayMode
{
    /// <summary>
    /// PT263-01 (X, Escape ve dış tıklama) dahil
    /// modal kapatma matrisi. Veri tablosu panel tipi → sahnedeki açma yolu,
    /// kapatma kontrolü ve önceki ekran eşlemesini taşır. Her modal satırı ayrı
    /// bir PlayMode testidir:
    ///  (a) kapatma kontrolüne ExecuteEvents.pointerClick ile değil, merkezine
    ///      EventSystem.RaycastAll atılıp bulunan ilk hedefe pointerDown/Up/Click
    ///      gönderilerek tıklanır; panel kapanmalıdır,
    ///  (b) Input System klavyesine Escape durumu kuyruklanır; panel kapanmalıdır,
    ///  (c) panel kapandıktan sonra önceki ekran aktif olmalıdır.
    /// </summary>
    [TestFixture]
    public class ModalCloseMatrixTests
    {
        private enum ModalId
        {
            CharacterCreationPanel,
            PauseSettingsPanel,
            StaffPanel,
            WardrobeShopPanel,
            RankingPanel,
            SaveSlotsPanel,
            PlanPanel
        }

        private sealed class ModalCase
        {
            public ModalId Id;
            public string Name;
            public string Scene;
            public string OpenMethod;
            public string CloseControlPath;
            public string PreviousScreen;

            public ModalCase(ModalId id, string name, string scene, string openMethod,
                string closeControlPath, string previousScreen)
            {
                Id = id;
                Name = name;
                Scene = scene;
                OpenMethod = openMethod;
                CloseControlPath = closeControlPath;
                PreviousScreen = previousScreen;
            }
        }

        // Veri tablosu: panel tipi → sahne, açma yolu, kapatma kontrolü, önceki ekran.
        private static readonly ModalCase[] Matrix =
        {
            new ModalCase(ModalId.CharacterCreationPanel, "CharacterCreationPanel", "MainMenu",
                "CharacterCreationPanel.Show(callback)", "CancelButton", "MainMenuController"),
            new ModalCase(ModalId.PauseSettingsPanel, "PauseSettingsPanel", "MainMenu",
                "PauseSettingsPanel.Open()", "SettingsPanel/ResumeButton", "MainMenuController"),
            new ModalCase(ModalId.StaffPanel, "StaffPanel", "Venue",
                "StaffPanel.Open()", "StaffPanel/CloseButton", "HudController (Venue)"),
            new ModalCase(ModalId.WardrobeShopPanel, "WardrobeShopPanel", "Venue",
                "WardrobeShopPanel.Open()", "ShopPanel/CloseButton", "HudController (Venue)"),
            new ModalCase(ModalId.RankingPanel, "RankingPanel", "CityMap",
                "RankingPanel.ShowLatest()", "RankingPanelRoot/CloseButton", "CityMapPanel"),
            new ModalCase(ModalId.SaveSlotsPanel, "SaveSlotsPanel", "MainMenu",
                "SaveSlotsPanel.Open()", "SlotsPanel/CloseButton", "MainMenuController"),
            new ModalCase(ModalId.PlanPanel, "PlanPanel", "Venue",
                "PlanPanelController.OpenPanel() [kapalıdan aç]", "PlanPanel/PlanCloseButton",
                "HudController + PLAN yan sekmesi (Venue)")
        };

        private static ModalCase CaseFor(ModalId id)
        {
            for (int i = 0; i < Matrix.Length; i++)
            {
                if (Matrix[i].Id == id) return Matrix[i];
            }
            throw new ArgumentOutOfRangeException("id");
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            PlayModeTestSupport.ResetGlobals();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return PlayModeTestSupport.TearDownSession();
        }

        // ------------------------------------------------------------
        // Satır başına ayrı TestCase
        // ------------------------------------------------------------

        [UnityTest]
        public IEnumerator CharacterCreationPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.CharacterCreationPanel);
        }

        [UnityTest]
        public IEnumerator PauseSettingsPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.PauseSettingsPanel);
        }

        [UnityTest]
        public IEnumerator StaffPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.StaffPanel);
        }

        [UnityTest]
        public IEnumerator WardrobeShopPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.WardrobeShopPanel);
        }

        [UnityTest]
        public IEnumerator RankingPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.RankingPanel);
        }

        [UnityTest]
        public IEnumerator SaveSlotsPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.SaveSlotsPanel);
        }

        [UnityTest]
        public IEnumerator PlanPanel_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.PlanPanel);
        }

        // ------------------------------------------------------------
        // HE-08: karakter yaratmada adım değişimi ve yazı alanında Escape
        // ------------------------------------------------------------

        [UnityTest]
        public IEnumerator CharacterCreationPanel_EscapeInNameField_LeavesFieldFirstThenCloses()
        {
            yield return PlayModeTestSupport.LoadScene("MainMenu");
            CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
            Assert.That(panel, Is.Not.Null, "CharacterCreationPanel bulunamadı.");
            panel.Show(delegate { });
            yield return PlayModeTestSupport.SettlePanel(0.2f);

            CharacterCreationController controller = PlayModeTestSupport.FindInScene<CharacterCreationController>();
            Assert.That(controller, Is.Not.Null, "CharacterCreationController bulunamadı.");
            CharacterValidationResult result;
            for (int i = 0; i < 4 && controller.CurrentStep != CharacterCreationStep.Identity; i++)
                controller.GoNext(out result);
            yield return PlayModeTestSupport.WaitFrames(2);
            Assert.That(controller.CurrentStep, Is.EqualTo(CharacterCreationStep.Identity));

            TMP_InputField nameInput = UiLookup.FindInput(panel.transform, "IdentitySection/NameInput");
            Assert.That(nameInput, Is.Not.Null, "NameInput bulunamadı.");
            ModalFocusScope scope = FocusNavigator.FindScope(panel);
            Assert.That(scope, Is.Not.Null, "Panel açıkken odak kapsamı yok.");
            Assert.That(scope.Focusables.Contains(nameInput), Is.True,
                "Adım değişince yeni adımın alanları Tab sırasına girmeli.");

            FocusNavigator.SetSelected(nameInput.gameObject);
            yield return PlayModeTestSupport.WaitFrames(2);
            yield return PlayModeTestSupport.PressEscapeKey();
            Assert.That(panel.gameObject.activeInHierarchy, Is.True,
                "Yazı alanındayken ilk Escape paneli kapatmamalı.");

            yield return PlayModeTestSupport.PressEscapeKey();
            Assert.That(panel.gameObject.activeInHierarchy, Is.False, "İkinci Escape paneli kapatmalı.");
            Assert.That(IsPreviousScreenActive(ModalId.CharacterCreationPanel), Is.True,
                "Panel kapanınca ana menü geri gelmeli.");
        }

        // ------------------------------------------------------------
        // R1-02: Venue açılışında arka plan kilidi regresyonu
        // ------------------------------------------------------------

        [UnityTest]
        public IEnumerator VenueLoaded_NoPanelOpened_BackgroundButtonsInteractableAndBuildActionsFollowSelection()
        {
            yield return PlayModeTestSupport.LoadScene("Venue");
            yield return PlayModeTestSupport.WaitFrames(2);

            var failures = new List<string>();
            StaffPanel staff = PlayModeTestSupport.FindInScene<StaffPanel>();
            WardrobeShopPanel wardrobe = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
            VenueSideChrome sideChrome = PlayModeTestSupport.FindInScene<VenueSideChrome>();
            PlanPanelController plan = PlayModeTestSupport.FindInScene<PlanPanelController>();
            PlacementModeController placement = PlayModeTestSupport.FindInScene<PlacementModeController>();

            if (placement == null)
            {
                failures.Add("PlacementModeController bulunamadı; seçim yok durumu doğrulanamadı.");
            }
            else if (placement.Mode != PlacementInteractionMode.None)
            {
                failures.Add("Venue açılışında seçim yok bekleniyordu; PlacementModeController.Mode="
                    + placement.Mode + ".");
            }

            string staffRoot = staff != null
                ? PlayModeTestSupport.HierarchyPath(staff.transform)
                : "Canvas/StaffPanel";
            string wardrobeRoot = wardrobe != null
                ? PlayModeTestSupport.HierarchyPath(wardrobe.transform)
                : "Canvas/WardrobeShopPanel";
            string sideRoot = sideChrome != null
                ? PlayModeTestSupport.HierarchyPath(sideChrome.transform)
                : "Canvas/HudPanel/" + VenueSideChrome.RootName;
            string planRoot = plan != null
                ? PlayModeTestSupport.HierarchyPath(plan.transform)
                : "Canvas/PlanPanel";

            if (sideChrome == null)
                failures.Add("VenueSideChrome bulunamadı: '" + sideRoot + "' kapsayıcısı yok.");

            ExpectInteractable(staffRoot + "/StaffPanel/CloseButton", true, failures);
            ExpectInteractable(wardrobeRoot + "/ShopPanel/CloseButton", true, failures);
            ExpectInteractable(sideRoot + "/" + VenueChromeVisibility.StaffButtonName, true, failures);
            ExpectInteractable(sideRoot + "/" + VenueChromeVisibility.WardrobeButtonName, true, failures);
            ExpectInteractable(planRoot + "/BuildActionBar/BuildRotateButton", false, failures);
            ExpectInteractable(planRoot + "/BuildActionBar/BuildMoveButton", false, failures);
            ExpectInteractable(planRoot + "/BuildActionBar/BuildSellButton", false, failures);
            ExpectInteractable(planRoot + "/BuildActionBar/BuildDoneButton", true, failures);

            if (failures.Count > 0)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Venue açılış regresyonu [Venue] — hiçbir panel açılmadan arka plan düğmeleri:");
                for (int i = 0; i < failures.Count; i++)
                {
                    sb.AppendLine("- " + failures[i]);
                }
                Assert.Fail(sb.ToString());
            }
        }

        private static Button FindButtonIncludingInactive(string hierarchyPath)
        {
            if (string.IsNullOrEmpty(hierarchyPath)) return null;
            Button[] buttons = Object.FindObjectsByType<Button>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button != null && PlayModeTestSupport.HierarchyPath(button.transform) == hierarchyPath)
                    return button;
            }
            return null;
        }

        private static void ExpectInteractable(string hierarchyPath, bool expected, List<string> failures)
        {
            Button button = FindButtonIncludingInactive(hierarchyPath);
            if (button == null)
            {
                failures.Add("düğme bulunamadı: '" + hierarchyPath + "'");
                return;
            }
            if (button.interactable != expected)
            {
                failures.Add("'" + PlayModeTestSupport.HierarchyPath(button.transform)
                    + "' interactable=" + button.interactable + " (beklenen " + expected + ")");
            }
        }

        // ------------------------------------------------------------
        // Matris çekirdeği
        // ------------------------------------------------------------

        private IEnumerator RunModalMatrix(ModalId id)
        {
            ModalCase row = CaseFor(id);
            var failures = new List<string>();

            // (a) Kapatma kontrolü: gerçek raycast hedefine pointerDown/Up/Click
            yield return PlayModeTestSupport.LoadScene(row.Scene);
            OpenModal(row);
            yield return PlayModeTestSupport.SettlePanel(0.3f);

            if (!IsModalOpen(row.Id))
            {
                failures.Add("(a) Kapatma tıklaması: modal açılamadı (" + row.OpenMethod + ").");
            }
            else
            {
                Transform close = FindCloseControl(row);
                if (close == null)
                {
                    failures.Add("(a) Kapatma tıklaması: kapatma kontrolü bulunamadı ('"
                        + row.CloseControlPath + "').");
                }
                else
                {
                    Button closeButton = close.GetComponent<Button>();
                    if (closeButton == null) closeButton = close.GetComponentInParent<Button>();
                    if (closeButton == null)
                    {
                        failures.Add("(a) Kapatma tıklaması: '" + PlayModeTestSupport.HierarchyPath(close)
                            + "' üzerinde Button yok.");
                    }
                    else
                    {
                        RaycastClickResult click = PlayModeTestSupport.ClickThroughRaycast(closeButton);
                        yield return PlayModeTestSupport.WaitFrames(2);
                        yield return WaitForPreviousScreen(row.Id);
                        if (IsModalOpen(row.Id))
                        {
                            failures.Add("(a) Kapatma tıklaması: '" + row.CloseControlPath
                                + "' modalı kapatmadı [" + row.Name + "] — " + click.Describe()
                                + " — " + DescribeCloseButton(closeButton));
                        }
                        else if (!IsPreviousScreenActive(row.Id))
                        {
                            failures.Add("(c) Tıklama sonrası önceki ekran aktif değil [" + row.Name
                                + "; beklenen: " + row.PreviousScreen + "].");
                        }
                    }
                }
            }

            // (b) Escape: Input System klavyesine sanal Escape durumu
            yield return PlayModeTestSupport.LoadScene(row.Scene);
            OpenModal(row);
            yield return PlayModeTestSupport.SettlePanel(0.3f);

            if (!IsModalOpen(row.Id))
            {
                failures.Add("(b) Escape: modal açılamadı (" + row.OpenMethod + ").");
            }
            else
            {
                ModalEscapeGuard.Reset();
                yield return null;
                yield return PlayModeTestSupport.PressEscapeKey();
                yield return PlayModeTestSupport.WaitFrames(2);
                yield return WaitForPreviousScreen(row.Id);

                if (IsModalOpen(row.Id))
                {
                    failures.Add("(b) Escape modalı kapatmadı [" + row.Name + "].");
                }
                else if (!IsPreviousScreenActive(row.Id))
                {
                    failures.Add("(c) Escape sonrası önceki ekran aktif değil [" + row.Name
                        + "; beklenen: " + row.PreviousScreen + "].");
                }
            }

            if (failures.Count > 0)
            {
                var sb = new StringBuilder();
                sb.Append("ModalCloseMatrix ").Append(row.Name).Append("[")
                    .Append(row.Scene).Append("] — açma: ").AppendLine(row.OpenMethod);
                for (int i = 0; i < failures.Count; i++)
                {
                    sb.AppendLine("- " + failures[i]);
                }
                Assert.Fail(sb.ToString());
            }
        }

        /// <summary>
        /// M01-QA2-01 tanı bilgisi: tıklama doğru hedefe düşüp modal kapanmıyorsa nedeni
        /// ayırt eder (Button.interactable, üst CanvasGroup zinciri, onClick dinleyici sayısı).
        /// Test davranışını değiştirmez; yalnız hata mesajına ek bilgi yazar.
        /// </summary>
        private static string DescribeCloseButton(Button button)
        {
            if (button == null) return "buton yok";
            var sb = new StringBuilder();
            sb.Append("buton[interactable=").Append(button.interactable)
                .Append(", IsInteractable=").Append(button.IsInteractable())
                .Append(", aktifEtkin=").Append(button.isActiveAndEnabled)
                .Append(", onClick(kalıcı=").Append(button.onClick.GetPersistentEventCount())
                .Append(", çalışma=").Append(PlayModeTestSupport.GetRuntimeListenerCount(button.onClick))
                .Append(")]");
            sb.Append(" canvasGroup[");
            Transform node = button.transform;
            bool any = false;
            while (node != null)
            {
                CanvasGroup group = node.GetComponent<CanvasGroup>();
                if (group != null)
                {
                    if (any) sb.Append("; ");
                    sb.Append(node.name).Append(":a=").Append(group.alpha.ToString("0.##"))
                        .Append(",i=").Append(group.interactable)
                        .Append(",r=").Append(group.blocksRaycasts)
                        .Append(",ign=").Append(group.ignoreParentGroups);
                    any = true;
                }
                node = node.parent;
            }
            sb.Append("]");
            return sb.ToString();
        }

        // ------------------------------------------------------------
        // Açma / kapatma / önceki ekran eşlemeleri
        // ------------------------------------------------------------

        private static void OpenModal(ModalCase row)
        {
            switch (row.Id)
            {
                case ModalId.CharacterCreationPanel:
                {
                    CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
                    if (panel != null) panel.Show(delegate { });
                    break;
                }
                case ModalId.PauseSettingsPanel:
                {
                    PauseSettingsPanel panel = PlayModeTestSupport.FindInScene<PauseSettingsPanel>();
                    if (panel != null) panel.Open();
                    break;
                }
                case ModalId.StaffPanel:
                {
                    StaffPanel panel = PlayModeTestSupport.FindInScene<StaffPanel>();
                    if (panel != null) panel.Open();
                    break;
                }
                case ModalId.WardrobeShopPanel:
                {
                    WardrobeShopPanel panel = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
                    if (panel != null) panel.Open();
                    break;
                }
                case ModalId.RankingPanel:
                {
                    RankingPanel panel = PlayModeTestSupport.FindInScene<RankingPanel>();
                    if (panel != null) panel.ShowLatest();
                    break;
                }
                case ModalId.SaveSlotsPanel:
                {
                    SaveSlotsPanel panel = PlayModeTestSupport.FindInScene<SaveSlotsPanel>();
                    if (panel != null) panel.Open();
                    break;
                }
                case ModalId.PlanPanel:
                {
                    PlanPanelController panel = PlayModeTestSupport.FindInScene<PlanPanelController>();
                    if (panel != null)
                    {
                        // Sahne provesinde varsayılan açık olabilir; kapatıp açınca
                        // FocusNavigator kapsamı da taze kurulur (gerçek oyuncu açma yolu).
                        panel.ClosePanel();
                        panel.OpenPanel();
                    }
                    break;
                }
            }
        }

        private static bool IsModalOpen(ModalId id)
        {
            switch (id)
            {
                case ModalId.CharacterCreationPanel:
                {
                    CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
                    return panel != null && panel.gameObject.activeInHierarchy;
                }
                case ModalId.PauseSettingsPanel:
                {
                    PauseSettingsPanel panel = PlayModeTestSupport.FindInScene<PauseSettingsPanel>();
                    return panel != null && panel.IsOpen;
                }
                case ModalId.StaffPanel:
                {
                    StaffPanel panel = PlayModeTestSupport.FindInScene<StaffPanel>();
                    return panel != null && panel.IsOpen;
                }
                case ModalId.WardrobeShopPanel:
                {
                    WardrobeShopPanel panel = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
                    return panel != null && panel.IsOpen;
                }
                case ModalId.RankingPanel:
                {
                    RankingPanel panel = PlayModeTestSupport.FindInScene<RankingPanel>();
                    return panel != null && panel.gameObject.activeInHierarchy;
                }
                case ModalId.SaveSlotsPanel:
                {
                    SaveSlotsPanel panel = PlayModeTestSupport.FindInScene<SaveSlotsPanel>();
                    return panel != null && panel.IsOpen;
                }
                case ModalId.PlanPanel:
                {
                    PlanPanelController panel = PlayModeTestSupport.FindInScene<PlanPanelController>();
                    return panel != null && panel.IsPanelVisible;
                }
            }
            return false;
        }

        private static Transform FindCloseControl(ModalCase row)
        {
            switch (row.Id)
            {
                case ModalId.CharacterCreationPanel:
                {
                    CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.PauseSettingsPanel:
                {
                    PauseSettingsPanel panel = PlayModeTestSupport.FindInScene<PauseSettingsPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.StaffPanel:
                {
                    StaffPanel panel = PlayModeTestSupport.FindInScene<StaffPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.WardrobeShopPanel:
                {
                    WardrobeShopPanel panel = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.RankingPanel:
                {
                    RankingPanel panel = PlayModeTestSupport.FindInScene<RankingPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.SaveSlotsPanel:
                {
                    SaveSlotsPanel panel = PlayModeTestSupport.FindInScene<SaveSlotsPanel>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
                case ModalId.PlanPanel:
                {
                    PlanPanelController panel = PlayModeTestSupport.FindInScene<PlanPanelController>();
                    return panel != null ? UiLookup.FindChild(panel.transform, row.CloseControlPath) : null;
                }
            }
            return null;
        }

        /// <summary>
        /// Önceki ekran kapanış animasyonuyla dönebilir (PLAN yan sekmesi 0,25 sn'de kayarak
        /// gelir); koşul sağlanınca hemen, sağlanmazsa en geç 1 sn sonra devam eder.
        /// </summary>
        private static IEnumerator WaitForPreviousScreen(ModalId id)
        {
            float deadline = Time.realtimeSinceStartup + 1f;
            while (!IsModalOpen(id) && !IsPreviousScreenActive(id) && Time.realtimeSinceStartup < deadline)
                yield return null;
        }

        private static bool IsUsableButton(GameObject target)
        {
            if (target == null || !target.activeInHierarchy) return false;
            Button button = target.GetComponent<Button>();
            return button != null && button.IsInteractable();
        }

        private static bool IsPreviousScreenActive(ModalId id)
        {
            switch (id)
            {
                case ModalId.CharacterCreationPanel:
                case ModalId.PauseSettingsPanel:
                case ModalId.SaveSlotsPanel:
                {
                    MainMenuController menu = PlayModeTestSupport.FindInScene<MainMenuController>();
                    return menu != null && menu.gameObject.activeInHierarchy;
                }
                case ModalId.StaffPanel:
                case ModalId.WardrobeShopPanel:
                {
                    HudController hud = PlayModeTestSupport.FindInScene<HudController>();
                    return hud != null && hud.gameObject.activeInHierarchy;
                }
                case ModalId.RankingPanel:
                {
                    CityMapPanel map = PlayModeTestSupport.FindInScene<CityMapPanel>();
                    return map != null && map.gameObject.activeInHierarchy;
                }
                case ModalId.PlanPanel:
                {
                    HudController hud = PlayModeTestSupport.FindInScene<HudController>();
                    if (hud == null || !hud.gameObject.activeInHierarchy) return false;
                    PlanPanelController plan = PlayModeTestSupport.FindInScene<PlanPanelController>();
                    if (plan == null) return false;
                    // C1: panel kapanınca geri açma yolu sağ kenardaki yan sekmedir;
                    // PlanToggleButton yalnız sekme kurulamazsa görünen yedektir.
                    return IsUsableButton(UiLookup.FindObject(plan.transform, "PlanSideTab"))
                        || IsUsableButton(UiLookup.FindObject(plan.transform, "PlanToggleButton"));
                }
            }
            return false;
        }
    }
}
