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
using TMPro;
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
    /// HE-07 (#179): bilerek pasif tutulan ve nedenini ekranda gösteren (D-30 D)
    /// düğmeler yalnız PassiveButtonExceptions listesindeki dar
    /// "yol + koşul" istisnalarıyla düşer; FocusNavigator yetim tuzağı satırları
    /// (#178) istisna değildir, ihlal olarak kalır ve ayrıca etiketlenir.
    /// </summary>
    [TestFixture]
    public class ClickabilityAuditTests
    {
        private sealed class ClickabilityViolation
        {
            public string Surface;
            public string Path;
            public bool AwaitsIssue178;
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
            public readonly List<string> AppliedExceptions = new List<string>();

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
                for (int i = 0; i < AppliedExceptions.Count; i++)
                {
                    Debug.Log("[ClickabilityAudit] " + SceneName + ": gerekçeli istisna (ihlal sayılmadı) "
                        + AppliedExceptions[i]);
                }
                if (SetupFailures.Count == 0 && Violations.Count == 0)
                {
                    Debug.Log("[ClickabilityAudit] " + SceneName + ": "
                        + AuditedButtons + " buton denetlendi, ihlal yok ("
                        + AppliedExceptions.Count + " gerekçeli istisna).");
                    return;
                }
                int awaitingIssue178 = 0;
                for (int i = 0; i < Violations.Count; i++)
                {
                    if (Violations[i].AwaitsIssue178) awaitingIssue178++;
                }
                var sb = new StringBuilder();
                sb.Append("ClickabilityAudit ").Append(SceneName).Append(" — ")
                    .Append(AuditedButtons).Append(" buton, ")
                    .Append(Violations.Count).Append(" ihlal");
                if (awaitingIssue178 > 0)
                {
                    sb.Append(" (bunlardan ").Append(awaitingIssue178)
                        .Append(" tanesi FocusNavigator yetim tuzağı: #178/HE-06 bekliyor, istisna değil)");
                }
                if (SetupFailures.Count > 0)
                {
                    sb.Append(", ").Append(SetupFailures.Count).Append(" kurulum hatası");
                }
                if (AppliedExceptions.Count > 0)
                {
                    sb.Append(", ").Append(AppliedExceptions.Count).Append(" gerekçeli istisna");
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
                for (int i = 0; i < AppliedExceptions.Count; i++)
                {
                    sb.Append("İSTİSNA ").Append(i + 1).Append(") ").AppendLine(AppliedExceptions[i]);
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

                if (!button.interactable)
                {
                    PassiveButtonException exception = FindPassiveButtonException(button, violation.Path);
                    if (exception != null)
                    {
                        report.AppliedExceptions.Add("[" + surfaceName + "] " + violation.Path
                            + " — " + exception.Rationale);
                    }
                    else if (IsIssue178OrphanTrapRow(report.SceneName, violation.Path))
                    {
                        violation.AwaitsIssue178 = true;
                        violation.Reasons.Add("interactable=false [FocusNavigator yetim tuzağı: #178/HE-06 bekliyor]");
                    }
                    else
                    {
                        violation.Reasons.Add("interactable=false");
                    }
                }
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
            PlanPanelController plan = PlayModeTestSupport.FindInScene<PlanPanelController>();
            bool planClosing = false;
            if (plan != null && (plan.IsPanelVisible || plan.IsPanelExpanded))
            {
                plan.ClosePanel();
                planClosing = true;
            }
            yield return PlayModeTestSupport.WaitFrames(2);
            // HE-07 (#179): PLAN paneli kapanırken ~0,25 sn sağa kayar; 2 karede taban
            // yüzey kayma bitmeden denetlenir ve panelin OPEN NIGHT/CANCEL düğmeleri
            // "aktif modalsız" yüzeye karışırdı. Gövde pasifleşene kadar beklenir.
            if (planClosing) yield return WaitPlanPanelSettled(plan);
            Canvas.ForceUpdateCanvases();
        }

        private const float PlanCollapseSettleTimeoutSeconds = 1.5f;

        private static IEnumerator WaitPlanPanelSettled(PlanPanelController plan)
        {
            if (plan == null) yield break;
            Transform body = UiLookup.FindChild(plan.transform, "PlanPanel");
            float deadline = Time.realtimeSinceStartup + PlanCollapseSettleTimeoutSeconds;
            while (body != null && body.gameObject.activeInHierarchy && !plan.IsPanelExpanded
                && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            yield return null;
        }

        // ------------------------------------------------------------
        // HE-07 (#179): bilerek pasif düğmeler için dar, gerekçeli istisnalar
        // ------------------------------------------------------------

        /// <summary>
        /// Bilerek pasif tutulan ve pasifliğin nedenini ekranda gösteren düğme
        /// (D-30 D: "pasif düğme nedenini gösterir"). İstisna yalnız yol soneki
        /// eşleşir VE çalışma anı koşulu (neden görünür ve durumla tutarlı) tutarsa
        /// "interactable=false" nedenini düşürür; dinleyici/engelleyici nedenleri yine
        /// sayılır. Genel bir "interactable=false'u yoksay" kuralı YOKTUR. Nedenini
        /// gösteremeyen pasif düğme istisnaya alınmaz, ürün kodunda gizlenir
        /// (HE-07: boş slot Load/Delete, PLAN CANCEL, yan sekme OPEN NIGHT).
        /// </summary>
        private sealed class PassiveButtonException
        {
            public readonly string PathSuffix;
            public readonly string Rationale;
            public readonly Func<Button, bool> ReasonVisible;

            public PassiveButtonException(string pathSuffix, string rationale, Func<Button, bool> reasonVisible)
            {
                PathSuffix = pathSuffix;
                Rationale = rationale;
                ReasonVisible = reasonVisible;
            }
        }

        private const string PlanNotReadyPrefix = "NOT READY";
        private const string WardrobeWearableStatus = "In your wardrobe";
        private const string WardrobeWornStatus = "Worn right now";

        private static readonly PassiveButtonException[] PassiveButtonExceptions =
        {
            new PassiveButtonException(
                "CharacterCreationPanel/ProfileCard/AttributesSection/CharismaMinusButton",
                "WP-8/V40: nitelik tabanda (1 + köken bonusu) iken '-' bilerek pasif; değer satırı tabanı gösterir.",
                b => AttributeAtFloor(b, PlayerAttributeKind.Charisma)),
            new PassiveButtonException(
                "CharacterCreationPanel/ProfileCard/AttributesSection/StreetSmartsMinusButton",
                "WP-8/V40: nitelik tabanda (1 + köken bonusu) iken '-' bilerek pasif; değer satırı tabanı gösterir.",
                b => AttributeAtFloor(b, PlayerAttributeKind.StreetSmarts)),
            new PassiveButtonException(
                "CharacterCreationPanel/ProfileCard/AttributesSection/CoolMinusButton",
                "WP-8/V40: nitelik tabanda (1 + köken bonusu) iken '-' bilerek pasif; değer satırı tabanı gösterir.",
                b => AttributeAtFloor(b, PlayerAttributeKind.Cool)),
            new PassiveButtonException(
                "PlanPanel/PlanPanel/OpenNightButton",
                "D-30 D/HCI18-19: hazırlık eksikken OPEN NIGHT bilerek pasif; durum kartı başlığı engeli yazar ('NOT READY · …').",
                PlanReadinessReasonVisible),
            new PassiveButtonException(
                "WardrobeShopPanel/ShopPanel/EquipButton",
                "V44: seçili parça giyilebilir değilken Wear bilerek pasif; detay kartının durum satırı nedenini yazar.",
                b => WardrobeStatusExplains(b, WardrobeWearableStatus)),
            new PassiveButtonException(
                "WardrobeShopPanel/ShopPanel/UnequipButton",
                "V44: seçili parça üzerinde değilken Remove bilerek pasif; detay kartının durum satırı nedenini yazar.",
                b => WardrobeStatusExplains(b, WardrobeWornStatus)),
        };

        private static PassiveButtonException FindPassiveButtonException(Button button, string path)
        {
            for (int i = 0; i < PassiveButtonExceptions.Length; i++)
            {
                PassiveButtonException exception = PassiveButtonExceptions[i];
                if (!PathEndsWithSegments(path, exception.PathSuffix)) continue;
                if (exception.ReasonVisible(button)) return exception;
            }
            return null;
        }

        private static bool PathEndsWithSegments(string path, string suffix)
        {
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(suffix)) return false;
            return path == suffix || path.EndsWith("/" + suffix, StringComparison.Ordinal);
        }

        private static bool AttributeAtFloor(Button button, PlayerAttributeKind kind)
        {
            CharacterCreationPanel panel = button != null
                ? button.GetComponentInParent<CharacterCreationPanel>()
                : null;
            CharacterCreationController controller = ResolveCreationController(panel);
            CharacterCreationDraft draft = controller != null ? controller.Draft : null;
            return draft != null && !CharacterCreationPanel.CanRefundPoint(draft, kind);
        }

        private static bool PlanReadinessReasonVisible(Button button)
        {
            PlanPanelController plan = button != null ? button.GetComponentInParent<PlanPanelController>() : null;
            if (plan == null) return false;
            TextMeshProUGUI heading = UiLookup.FindText(plan.transform, "ReadinessHeading");
            return IsReasonTextVisible(heading)
                && heading.text.Trim().StartsWith(PlanNotReadyPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Durum satırı görünür ve düğmenin eyleme geçilebildiği tek durumu
        /// (<paramref name="actionableStatus"/>) söylemiyorsa pasiflik açıklanmıştır.
        /// </summary>
        private static bool WardrobeStatusExplains(Button button, string actionableStatus)
        {
            WardrobeShopPanel panel = button != null ? button.GetComponentInParent<WardrobeShopPanel>() : null;
            if (panel == null) return false;
            TextMeshProUGUI status = UiLookup.FindText(panel.transform, "DetailStatusText");
            return IsReasonTextVisible(status)
                && !string.Equals(status.text.Trim(), actionableStatus, StringComparison.Ordinal);
        }

        private static bool IsReasonTextVisible(TextMeshProUGUI text)
        {
            return text != null && text.enabled && text.gameObject.activeInHierarchy
                && !string.IsNullOrEmpty(text.text) && text.text.Trim().Length > 0;
        }

        // ------------------------------------------------------------
        // HE-07 (#179): #178'e bağlı satırlar (istisna DEĞİL, yalnız etiket)
        // ------------------------------------------------------------

        /// <summary>
        /// Venue yüklenirken PlanPanelController.OnEnable → Refresh → FocusNavigator.OpenPanel
        /// → TrapBackground arka plan düğmelerini interactable=false yapıp kapsama yazar;
        /// ardından sceneLoaded → FocusNavigatorHost.OnSceneLoaded →
        /// FocusNavigator.ResetScopesForSceneChange kapsamı RestoreTrapped çağırmadan siler
        /// ve düğmeler kalıcı pasif kalır (#178 / HE-06, HE-07 taban ölçümü §5). Bu satırlar
        /// ihlal olarak sayılmaya devam eder; yalnız raporda ayrı etiketlenir.
        /// #178 kapandığında liste ve etiket kaldırılmalıdır.
        /// </summary>
        private static readonly string[] Issue178OrphanTrapPaths =
        {
            "HudPanel/BottomToolbar/ToolbarBuildButton",
            "HudPanel/BottomToolbar/ToolbarHireButton",
            "HudPanel/BottomToolbar/ToolbarFinanceButton",
            "HudPanel/BottomToolbar/ToolbarStatsButton",
            "HudPanel/VenueSideChrome/WardrobeButton",
            "HudPanel/VenueSideChrome/StaffButton",
            "StaffPanel/StaffPanel/Viewport/Content/RefreshCandidatesButton",
            "StaffPanel/StaffPanel/CloseButton",
            "WardrobeShopPanel/ShopPanel/CategoryTabAll",
            "WardrobeShopPanel/ShopPanel/CategoryTabSuits",
            "WardrobeShopPanel/ShopPanel/CategoryTabHats",
            "WardrobeShopPanel/ShopPanel/CategoryTabAccessories",
            "WardrobeShopPanel/ShopPanel/CloseButton",
            "RankingPanel/RankingPanelRoot/CloseButton",
            "PauseSettingsPanel/SettingsPanel/Resolution1920Button",
            "PauseSettingsPanel/SettingsPanel/Resolution720Button",
            "PauseSettingsPanel/SettingsPanel/ResumeButton",
            "PauseSettingsPanel/SettingsPanel/BackToMenuButton",
        };

        private static bool IsIssue178OrphanTrapRow(string sceneName, string path)
        {
            if (sceneName != "Venue") return false;
            for (int i = 0; i < Issue178OrphanTrapPaths.Length; i++)
            {
                if (PathEndsWithSegments(path, Issue178OrphanTrapPaths[i])) return true;
            }
            return false;
        }
    }
}
