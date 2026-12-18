using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HouseEdge.Tests.PlayMode
{
    /// <summary>
    /// PT263-02 / PT263-03 sınıfı "gerçek oyuncu tıklaması kırık" hatalarını
    /// yakalamak için yapılan tıklanabilirlik denetimi. Her oynanabilir sahnede
    /// ve her açılan panel/modalda aktif+görünür Button'lar için:
    ///  1) RectTransform merkezinden EventSystem.current.RaycastAll atılır; ilk
    ///     isabet butonun kendisi veya alt öğesi olmalıdır,
    ///  2) button.interactable true olmalıdır,
    ///  3) onClick'in kalıcı ya da çalışma zamanı dinleyicisi olmalıdır.
    /// İhlaller tek listede toplanır; sahne/panel/hiyerarşi yolu ve üstteki
    /// engelleyici objeyle raporlanır.
    /// </summary>
    [TestFixture]
    public class ClickabilityAuditTests
    {
        private sealed class ClickabilityViolation
        {
            public string Surface;
            public string Path;
            public readonly List<string> Reasons = new List<string>();

            public override string ToString()
            {
                return "[" + Surface + "] " + Path + " -> " + string.Join("; ", Reasons.ToArray());
            }
        }

        private sealed class ClickabilityReport
        {
            public readonly string SceneName;
            public int AuditedButtons;
            public readonly List<ClickabilityViolation> Violations = new List<ClickabilityViolation>();
            public readonly List<string> SetupFailures = new List<string>();

            public ClickabilityReport(string sceneName)
            {
                SceneName = sceneName;
            }

            public void AddSetupFailure(string message)
            {
                SetupFailures.Add(message);
            }

            public void AssertClean()
            {
                if (SetupFailures.Count == 0 && Violations.Count == 0)
                {
                    Debug.Log("[ClickabilityAudit] " + SceneName + ": "
                        + AuditedButtons + " buton denetlendi, ihlal yok.");
                    return;
                }
                var sb = new StringBuilder();
                sb.Append("ClickabilityAudit ").Append(SceneName).Append(" — ")
                    .Append(AuditedButtons).Append(" buton, ")
                    .Append(Violations.Count).Append(" ihlal");
                if (SetupFailures.Count > 0)
                {
                    sb.Append(", ").Append(SetupFailures.Count).Append(" kurulum hatası");
                }
                sb.AppendLine();
                for (int i = 0; i < SetupFailures.Count; i++)
                {
                    sb.Append("SETUP ").Append(i + 1).Append(") ").AppendLine(SetupFailures[i]);
                }
                for (int i = 0; i < Violations.Count; i++)
                {
                    sb.Append(i + 1).Append(") ").AppendLine(Violations[i].ToString());
                }
                Assert.Fail(sb.ToString());
            }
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
        // Sahne başına denetim (tek ihlal listesi)
        // ------------------------------------------------------------

        [UnityTest]
        public IEnumerator MainMenu_ClickabilityAudit()
        {
            yield return PlayModeTestSupport.LoadScene("MainMenu");
            var report = new ClickabilityReport("MainMenu");
            yield return AuditSceneBase(report, "MainMenu/scene");
            yield return AuditCharacterCreation(report);
            yield return AuditPauseSettings(report, "PauseSettingsPanel[MainMenu]");
            yield return AuditSaveSlots(report, "SaveSlotsPanel[MainMenu]");
            report.AssertClean();
        }

        [UnityTest]
        public IEnumerator Street_ClickabilityAudit()
        {
            yield return PlayModeTestSupport.LoadScene("Street");
            var report = new ClickabilityReport("Street");
            yield return AuditSceneBase(report, "Street/scene");
            yield return AuditStreetMiniTable(report);
            yield return AuditPauseSettings(report, "PauseSettingsPanel[Street]");
            yield return AuditSaveSlots(report, "SaveSlotsPanel[Street]");
            report.AssertClean();
        }

        [UnityTest]
        public IEnumerator CityMap_ClickabilityAudit()
        {
            yield return PlayModeTestSupport.LoadScene("CityMap");
            var report = new ClickabilityReport("CityMap");
            yield return AuditSceneBase(report, "CityMap/scene");
            yield return AuditRankingPanel(report, "RankingPanel[CityMap]");
            yield return AuditPauseSettings(report, "PauseSettingsPanel[CityMap]");
            yield return AuditSaveSlots(report, "SaveSlotsPanel[CityMap]");
            report.AssertClean();
        }

        [UnityTest]
        public IEnumerator Venue_ClickabilityAudit()
        {
            yield return PlayModeTestSupport.LoadScene("Venue");
            var report = new ClickabilityReport("Venue");
            yield return AuditSceneBase(report, "Venue/scene");
            yield return AuditPlanPanel(report);
            yield return AuditStaffPanel(report);
            yield return AuditWardrobePanel(report);
            yield return AuditRankingPanel(report, "RankingPanel[Venue]");
            yield return AuditPauseSettings(report, "PauseSettingsPanel[Venue]");
            yield return AuditSaveSlots(report, "SaveSlotsPanel[Venue]");
            report.AssertClean();
        }

        // ------------------------------------------------------------
        // PT263-02 / PT263-03 doğrudan raycast-tıklama doğrulamaları
        // (denetim listesi geçse bile işleyici sonucu değişmiyorsa yakalar)
        // ------------------------------------------------------------

        /// <summary>
        /// PT263-02: ATTRIBUTES adımında + ve - butonları gerçek raycast
        /// tıklamasıyla değeri/UNSPENT POINTS'i değiştirmelidir.
        /// </summary>
        [UnityTest]
        public IEnumerator CharacterCreation_AttributesPlusMinus_RaycastClickChangesValues()
        {
            yield return PlayModeTestSupport.LoadScene("MainMenu");
            CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
            Assert.IsNotNull(panel, "CharacterCreationPanel bulunamadı.");
            panel.Show(delegate { });
            yield return PlayModeTestSupport.WaitFrames(3);

            CharacterCreationController controller = ResolveCreationController(panel);
            Assert.IsNotNull(controller, "CharacterCreationController bulunamadı.");
            NavigateCreationToAttributes(controller);
            yield return PlayModeTestSupport.SettlePanel(0.15f);

            Assert.AreEqual(CharacterCreationStep.Attributes, controller.CurrentStep,
                "Karakter oluşturma ATTRIBUTES adımında olmalı.");
            CharacterCreationDraft draft = controller.Draft;
            Assert.IsNotNull(draft, "Taslak (draft) null.");
            int charismaBefore = draft.Charisma;
            int unspentBefore = draft.UnspentPoints;
            Assert.Greater(unspentBefore, 0, "Başlangıçta harcanabilir puan olmalı.");

            Button plus = UiLookup.FindComponent<Button>(panel.transform,
                "ProfileCard/AttributesSection/CharismaPlusButton");
            Assert.IsNotNull(plus, "CharismaPlusButton bulunamadı.");
            Assert.IsTrue(plus.interactable, "PT263-02: CharismaPlusButton interactable olmalı.");
            RaycastClickResult plusClick = PlayModeTestSupport.ClickThroughRaycast(plus);
            Assert.IsTrue(plusClick.TopHitIsTargetOrDescendant,
                "PT263-02: CharismaPlusButton merkezinde üstte engelleyici var: " + plusClick.Describe());
            yield return null;
            Assert.AreEqual(charismaBefore + 1, draft.Charisma,
                "PT263-02: Charisma '+' tıklaması niteliği artırmadı. " + plusClick.Describe());
            Assert.AreEqual(unspentBefore - 1, draft.UnspentPoints,
                "PT263-02: Charisma '+' tıklaması UnspentPoints'i azaltmadı. " + plusClick.Describe());

            Button minus = UiLookup.FindComponent<Button>(panel.transform,
                "ProfileCard/AttributesSection/CharismaMinusButton");
            Assert.IsNotNull(minus, "CharismaMinusButton bulunamadı.");
            Assert.IsTrue(minus.interactable,
                "PT263-02: Charisma puanı harcandıktan sonra '-' butonu etkin olmalı.");
            RaycastClickResult minusClick = PlayModeTestSupport.ClickThroughRaycast(minus);
            Assert.IsTrue(minusClick.TopHitIsTargetOrDescendant,
                "PT263-02: CharismaMinusButton merkezinde üstte engelleyici var: " + minusClick.Describe());
            yield return null;
            Assert.AreEqual(charismaBefore, draft.Charisma,
                "PT263-02: Charisma '-' tıklaması niteliği geri düşürmedi. " + minusClick.Describe());
            Assert.AreEqual(unspentBefore, draft.UnspentPoints,
                "PT263-02: Charisma '-' tıklaması UnspentPoints'i geri vermedi. " + minusClick.Describe());

            panel.Hide();
            yield return null;
        }

        /// <summary>
        /// PT263-03: Hi-Lo chip rail'inde $25 çipi, limit yeterliyken gerçek
        /// raycast tıklamasıyla bahsi değiştirmelidir. Varsayılan limit altında
        /// çipin pasif kalması ClickabilityAudit'in interactable=true kontrolüyle
        /// ayrıca raporlanır.
        /// </summary>
        [UnityTest]
        public IEnumerator Street_HiLo_Chip25_RaycastClickChangesBet_WhenLimitAllows()
        {
            yield return PlayModeTestSupport.LoadScene("Street");
            GameSession session = GameSession.Instance;
            Assert.IsNotNull(session, "GameSession.Instance null.");
            Assert.IsNotNull(session.State, "GameSession.State null.");
            session.State.Player.Attributes.Cool = 5;
            session.State.Resources.Cash = 1000;
            session.RaiseStateChanged();
            yield return null;

            StreetPlayPanel streetPanel = PlayModeTestSupport.FindInScene<StreetPlayPanel>();
            StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
            Assert.IsNotNull(streetPanel, "StreetPlayPanel bulunamadı.");
            Assert.IsNotNull(table, "StreetMiniTableView bulunamadı.");
            OpenStreetTable(streetPanel, table, GameKind.HiLo);
            yield return PlayModeTestSupport.SettlePanel(0.25f);
            Assert.IsTrue(table.IsTableOpen, "Hi-Lo mini masası açılmadı.");

            int betBefore = streetPanel.SelectedBet;
            Button chip25 = UiLookup.FindComponent<Button>(table.transform, "Chip25Button");
            Assert.IsNotNull(chip25, "Chip25Button bulunamadı.");
            Assert.IsTrue(chip25.interactable,
                "PT263-03: Limit yeterliyken ($" + betBefore + " + $25) Chip25Button interactable olmalı.");
            RaycastClickResult click = PlayModeTestSupport.ClickThroughRaycast(chip25);
            Assert.IsTrue(click.TopHitIsTargetOrDescendant,
                "PT263-03: Chip25Button merkezinde üstte engelleyici var: " + click.Describe());
            yield return null;
            Assert.AreEqual(betBefore + 25, streetPanel.SelectedBet,
                "PT263-03: $25 çipine tıklama bahsi değiştirmedi. " + click.Describe());

            table.Hide();
            yield return null;
        }

        // ------------------------------------------------------------
        // Yüzey denetimleri
        // ------------------------------------------------------------

        private IEnumerator AuditSceneBase(ClickabilityReport report, string surfaceName)
        {
            yield return CloseAllModalsForTest();
            AuditSurface(report, surfaceName + " (aktif modalsız)", null);
        }

        private IEnumerator AuditCharacterCreation(ClickabilityReport report)
        {
            CharacterCreationPanel panel = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
            if (panel == null)
            {
                report.AddSetupFailure("CharacterCreationPanel bulunamadı.");
                yield break;
            }
            panel.Show(delegate { });
            yield return PlayModeTestSupport.WaitFrames(3);
            CharacterCreationController controller = ResolveCreationController(panel);
            if (controller == null)
            {
                report.AddSetupFailure("CharacterCreationController bulunamadı.");
                panel.Hide();
                yield break;
            }
            NavigateCreationToAttributes(controller);
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (controller.CurrentStep != CharacterCreationStep.Attributes)
            {
                report.AddSetupFailure("CharacterCreationPanel ATTRIBUTES adımına geçilemedi (step="
                    + controller.CurrentStep + ").");
            }
            AuditSurface(report, "CharacterCreationPanel[" + controller.CurrentStep + "]", panel.transform);
            panel.Hide();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditPauseSettings(ClickabilityReport report, string surfaceName)
        {
            PauseSettingsPanel panel = PlayModeTestSupport.FindInScene<PauseSettingsPanel>();
            if (panel == null) yield break;
            panel.Open();
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (!panel.IsOpen)
            {
                report.AddSetupFailure(surfaceName + " açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "SettingsPanel");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, surfaceName, scope);
            panel.Close();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditSaveSlots(ClickabilityReport report, string surfaceName)
        {
            SaveSlotsPanel panel = PlayModeTestSupport.FindInScene<SaveSlotsPanel>();
            if (panel == null) yield break;
            panel.Open();
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (!panel.IsOpen)
            {
                report.AddSetupFailure(surfaceName + " açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "SlotsPanel");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, surfaceName, scope);
            panel.Close();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditRankingPanel(ClickabilityReport report, string surfaceName)
        {
            RankingPanel panel = PlayModeTestSupport.FindInScene<RankingPanel>();
            if (panel == null) yield break;
            panel.ShowLatest();
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (!panel.gameObject.activeInHierarchy)
            {
                report.AddSetupFailure(surfaceName + " açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "RankingPanelRoot");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, surfaceName, scope);
            panel.Hide();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditStaffPanel(ClickabilityReport report)
        {
            StaffPanel panel = PlayModeTestSupport.FindInScene<StaffPanel>();
            if (panel == null) yield break;
            panel.Open();
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (!panel.IsOpen)
            {
                report.AddSetupFailure("StaffPanel açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "StaffPanel");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, "StaffPanel[Venue]", scope);
            panel.Close();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditWardrobePanel(ClickabilityReport report)
        {
            WardrobeShopPanel panel = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
            if (panel == null) yield break;
            panel.Open();
            yield return PlayModeTestSupport.SettlePanel(0.2f);
            if (!panel.IsOpen)
            {
                report.AddSetupFailure("WardrobeShopPanel açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "ShopPanel");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, "WardrobeShopPanel[Venue]", scope);
            panel.Close();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditPlanPanel(ClickabilityReport report)
        {
            PlanPanelController panel = PlayModeTestSupport.FindInScene<PlanPanelController>();
            if (panel == null) yield break;
            panel.OpenPanel();
            yield return PlayModeTestSupport.SettlePanel(0.3f);
            if (!panel.IsPanelVisible)
            {
                report.AddSetupFailure("PlanPanel açılamadı.");
                yield break;
            }
            Transform scope = UiLookup.FindChild(panel.transform, "PlanPanel");
            if (scope == null) scope = panel.transform;
            AuditSurface(report, "PlanPanel[Venue]", scope);
            panel.ClosePanel();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        private IEnumerator AuditStreetMiniTable(ClickabilityReport report)
        {
            StreetPlayPanel streetPanel = PlayModeTestSupport.FindInScene<StreetPlayPanel>();
            StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
            if (streetPanel == null || table == null)
            {
                report.AddSetupFailure("StreetPlayPanel / StreetMiniTableView bulunamadı.");
                yield break;
            }
            OpenStreetTable(streetPanel, table, GameKind.HiLo);
            yield return PlayModeTestSupport.SettlePanel(0.25f);
            if (!table.IsTableOpen)
            {
                report.AddSetupFailure("StreetMiniTableView (Hi-Lo) açılamadı.");
                yield break;
            }
            AuditSurface(report, "StreetMiniTableView[HiLo]", table.transform);
            table.Hide();
            yield return PlayModeTestSupport.WaitFrames(2);
        }

        // ------------------------------------------------------------
        // Çekirdek raycast/görünürlük/dinleyici denetimi
        // ------------------------------------------------------------

        private static void AuditSurface(ClickabilityReport report, string surfaceName, Transform scopeRoot)
        {
            if (EventSystem.current == null)
            {
                report.AddSetupFailure(surfaceName + ": EventSystem.current null; raycast yapılamadı.");
                return;
            }
            Button[] buttons = scopeRoot != null
                ? scopeRoot.GetComponentsInChildren<Button>(false)
                : Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            int audited = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                Vector2 screenPoint;
                if (!PlayModeTestSupport.TryGetVisibleScreenPoint(button, out screenPoint)) continue;
                audited++;
                report.AuditedButtons++;

                var violation = new ClickabilityViolation
                {
                    Surface = surfaceName,
                    Path = PlayModeTestSupport.HierarchyPath(button.transform)
                };

                if (!button.interactable) violation.Reasons.Add("interactable=false");
                if (!PlayModeTestSupport.HasClickListener(button))
                    violation.Reasons.Add("onClick dinleyicisi yok (persistent=0, runtime=0)");

                RaycastResult top;
                List<RaycastResult> hits;
                bool hasHit = PlayModeTestSupport.TryRaycastTop(screenPoint, out top, out hits);
                if (!hasHit)
                {
                    violation.Reasons.Add("raycast isabeti yok (merkez="
                        + screenPoint.x.ToString("0") + "," + screenPoint.y.ToString("0") + ")");
                }
                else
                {
                    GameObject hit = top.gameObject;
                    bool isSelfOrChild = hit == button.gameObject || hit.transform.IsChildOf(button.transform);
                    if (!isSelfOrChild)
                    {
                        violation.Reasons.Add("üstte engelleyici: "
                            + PlayModeTestSupport.HierarchyPath(hit.transform)
                            + " (hedef='" + button.name + "', ilk isabet='" + hit.name + "')");
                    }
                }

                if (violation.Reasons.Count > 0) report.Violations.Add(violation);
            }
            if (audited == 0)
            {
                report.AddSetupFailure(surfaceName + ": aktif+görünür Button bulunamadı; denetim kapsamı boş.");
            }
        }

        // ------------------------------------------------------------
        // Açma / kapatma yardımcıları
        // ------------------------------------------------------------

        private static CharacterCreationController ResolveCreationController(CharacterCreationPanel panel)
        {
            if (panel == null) return null;
            CharacterCreationController controller = panel.GetComponent<CharacterCreationController>();
            if (controller == null) controller = panel.GetComponentInChildren<CharacterCreationController>(true);
            return controller;
        }

        private static void NavigateCreationToAttributes(CharacterCreationController controller)
        {
            if (controller == null) return;
            controller.SetDisplayName("Tony");
            controller.SetNickname("Lucky");
            controller.SetVenueName("Corner Bar");
            CharacterValidationResult result;
            for (int guard = 0; guard < 6 && controller.CurrentStep != CharacterCreationStep.Attributes; guard++)
            {
                if (!controller.GoNext(out result)) break;
            }
        }

        private static void OpenStreetTable(StreetPlayPanel streetPanel, StreetMiniTableView table, GameKind kind)
        {
            if (streetPanel != null)
            {
                MethodInfo onSpot = typeof(StreetPlayPanel).GetMethod("OnSpotClicked",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (onSpot != null)
                {
                    try
                    {
                        onSpot.Invoke(streetPanel, new object[] { kind });
                        return;
                    }
                    catch (TargetInvocationException)
                    {
                        // Düşerse aşağıdaki doğrudan ShowFor yolu kullanılır.
                    }
                }
            }
            if (table != null)
            {
                table.ShowFor(kind, StreetSceneController.GetDisplayName(kind));
            }
        }

        private static IEnumerator CloseAllModalsForTest()
        {
            CharacterCreationPanel creation = PlayModeTestSupport.FindInScene<CharacterCreationPanel>();
            if (creation != null && creation.gameObject.activeInHierarchy) creation.Hide();
            PauseSettingsPanel pause = PlayModeTestSupport.FindInScene<PauseSettingsPanel>();
            if (pause != null && pause.IsOpen) pause.Close();
            SaveSlotsPanel slots = PlayModeTestSupport.FindInScene<SaveSlotsPanel>();
            if (slots != null && slots.IsOpen) slots.Close();
            RankingPanel ranking = PlayModeTestSupport.FindInScene<RankingPanel>();
            if (ranking != null && ranking.gameObject.activeInHierarchy) ranking.Hide();
            StaffPanel staff = PlayModeTestSupport.FindInScene<StaffPanel>();
            if (staff != null && staff.IsOpen) staff.Close();
            WardrobeShopPanel wardrobe = PlayModeTestSupport.FindInScene<WardrobeShopPanel>();
            if (wardrobe != null && wardrobe.IsOpen) wardrobe.Close();
            StreetMiniTableView table = PlayModeTestSupport.FindInScene<StreetMiniTableView>();
            if (table != null && table.IsTableOpen) table.Hide();
            PlanPanelController plan = PlayModeTestSupport.FindInScene<PlanPanelController>();
            if (plan != null && (plan.IsPanelVisible || plan.IsPanelExpanded)) plan.ClosePanel();
            yield return PlayModeTestSupport.WaitFrames(2);
            Canvas.ForceUpdateCanvases();
        }
    }
}
