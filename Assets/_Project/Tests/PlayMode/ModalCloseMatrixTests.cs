using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HouseEdge.Tests.PlayMode
{
    /// <summary>
    /// PT263-01 (sokak mini masası kapanmıyor: X, Escape ve dış tıklama) dahil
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
            StreetMiniTableView,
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
            new ModalCase(ModalId.StreetMiniTableView, "StreetMiniTableView (Hi-Lo)", "Street",
                "StreetPlayPanel.OnSpotClicked(GameKind.HiLo) [yoksa StreetMiniTableView.ShowFor]",
                "CloseButton", "StreetPlayPanel + SpotsRoot/HiLoSpot"),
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
                "HudController + PlanToggleButton (Venue)")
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
        public IEnumerator StreetMiniTableView_CloseButtonEscapeAndPreviousScreen()
        {
            yield return RunModalMatrix(ModalId.StreetMiniTableView);
        }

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
                        if (IsModalOpen(row.Id))
                        {
                            failures.Add("(a) Kapatma tıklaması: '" + row.CloseControlPath
                                + "' modalı kapatmadı [" + row.Name + "] — " + click.Describe());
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

        // ------------------------------------------------------------
        // Açma / kapatma / önceki ekran eşlemeleri
        // ------------------------------------------------------------

        private static void OpenModal(ModalCase row)
        {
            switch (row.Id)
            {
                case ModalId.StreetMiniTableView:
                {
                    StreetPlayPanel streetPanel = PlayModeTestSupport.FindInScene<StreetPlayPanel>();
                    StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
                    if (streetPanel == null || table == null) break;
                    MethodInfo onSpot = typeof(StreetPlayPanel).GetMethod("OnSpotClicked",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    if (onSpot != null)
                    {
                        try
                        {
                            onSpot.Invoke(streetPanel, new object[] { GameKind.HiLo });
                            break;
                        }
                        catch (TargetInvocationException)
                        {
                            // ShowFor yedek yoluna düş.
                        }
                    }
                    table.ShowFor(GameKind.HiLo, StreetSceneController.GetDisplayName(GameKind.HiLo));
                    break;
                }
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
                case ModalId.StreetMiniTableView:
                {
                    StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
                    return table != null && table.IsTableOpen;
                }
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
                case ModalId.StreetMiniTableView:
                {
                    StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
                    return table != null ? UiLookup.FindChild(table.transform, row.CloseControlPath) : null;
                }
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

        private static bool IsPreviousScreenActive(ModalId id)
        {
            switch (id)
            {
                case ModalId.StreetMiniTableView:
                {
                    StreetPlayPanel streetPanel = PlayModeTestSupport.FindInScene<StreetPlayPanel>();
                    if (streetPanel == null || !streetPanel.gameObject.activeInHierarchy) return false;
                    Transform spot = UiLookup.FindChild(streetPanel.transform, "SpotsRoot/HiLoSpot");
                    return spot != null && spot.gameObject.activeInHierarchy;
                }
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
                    GameObject toggle = UiLookup.FindObject(plan.transform, "PlanToggleButton");
                    return toggle != null && toggle.activeInHierarchy;
                }
            }
            return false;
        }
    }
}
