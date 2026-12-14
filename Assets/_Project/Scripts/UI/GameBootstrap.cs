using System.Reflection;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sahne bağlantı noktası: GameSession'ı (yoksa runtime'da) hazırlar,
    /// katalog anlık görüntüsünü alır, sahnedeki yöneticileri başlatır ve
    /// panelleri bağlar. Her sahnede Systems kökünde bulunur (SceneBuilder
    /// kurar); doğrudan sahne oynatımında da akış çalışır durumda açılır.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private ContentCatalog catalogAsset;
        [SerializeField] private TMP_FontAsset titleFontAsset;
        [SerializeField] private TMP_FontAsset bodyFontAsset;

        private void Awake()
        {
            UiFontRegistry.TitleFont = titleFontAsset;
            UiFontRegistry.BodyFont = bodyFontAsset;

            GameSession session = EnsureSession();
            if (session == null || session.State == null) return;

            GameState state = session.State;
            IContentCatalog catalog = SnapshotOf(session);
            if (catalog == null) return;

            InitializeManagers(session, state, catalog);
            WirePanels(session, state, catalog);
        }

        public static IContentCatalog SnapshotOf(GameSession session)
        {
            if (session == null || session.Catalog == null) return null;
            var content = session.Catalog as ContentCatalog;
            return content != null ? (IContentCatalog)content.TakeSnapshot() : session.Catalog;
        }

        private GameSession EnsureSession()
        {
            GameSession session = GameSession.Instance;
            if (session == null)
            {
                var root = new GameObject("GameSessionRuntime");
                session = root.AddComponent<GameSession>();
                var saveManager = root.AddComponent<SaveManager>();
                session.BindSaveManager(saveManager);
                ContentCatalog catalog = catalogAsset != null
                    ? catalogAsset
                    : Resources.Load<ContentCatalog>("ContentCatalog");
                if (catalog != null) session.BindCatalog(catalog);
                else Debug.LogWarning("[GameBootstrap] No ContentCatalog bound; contract defaults are used.");
                DontDestroyOnLoad(root);
            }
            else if (session.Catalog == null && catalogAsset != null)
            {
                session.BindCatalog(catalogAsset);
            }

            if (session.State == null)
            {
                // Doğrudan sahne oynatımı (editör kolaylığı): varsayılan yeni oyun.
                Debug.LogWarning("[GameBootstrap] No active game; starting a default new game for standalone scene play.");
                session.StartNewGame(new NewGameOptions());
            }
            return session;
        }

        private void InitializeManagers(GameSession session, GameState state, IContentCatalog catalog)
        {
            var buildManager = FindAnyObjectByType<BuildManager>();
            if (buildManager != null) buildManager.Initialize(state, catalog);

            var relocationManager = FindAnyObjectByType<RelocationManager>();
            if (relocationManager != null) relocationManager.Initialize(state, catalog);

            var staffManager = FindAnyObjectByType<StaffManager>();
            if (staffManager != null)
            {
                staffManager.State = state;
                staffManager.Catalog = catalog;
            }

            var cityMapController = FindAnyObjectByType<CityMapController>();
            if (cityMapController != null && relocationManager != null)
            {
                SetPrivateField(cityMapController, "relocationManager", relocationManager);
            }

            var rivalManager = FindAnyObjectByType<RivalManager>();
            if (rivalManager != null) rivalManager.EnsureDefaultRivals(state);

            var nightController = FindAnyObjectByType<NightController>();
            if (nightController != null) nightController.ConfigureFromSession();

            var streetController = FindAnyObjectByType<StreetNightController>();
            if (streetController != null && nightController != null && !streetController.IsConfigured)
            {
                streetController.Configure(state, catalog.Balance, nightController.CreateNightRng(),
                    new StreetMiniGameFactory(new MiniGameFactory()));
            }

            var buildPanel = FindAnyObjectByType<BuildPanelController>();
            if (buildPanel != null && buildManager != null)
            {
                SetPrivateField(buildPanel, "buildManager", buildManager);
            }
        }

        private void WirePanels(GameSession session, GameState state, IContentCatalog catalog)
        {
            var nightController = FindAnyObjectByType<NightController>();
            var milestoneManager = FindAnyObjectByType<MilestoneManager>();
            var eventManager = FindAnyObjectByType<EventManager>();
            var streetController = FindAnyObjectByType<StreetNightController>();

            var hud = FindAnyObjectByType<HudController>();
            if (hud != null) hud.Bind(session, nightController, milestoneManager);

            var planPanel = FindAnyObjectByType<PlanPanelController>();
            if (planPanel != null)
            {
                planPanel.Bind(session, nightController,
                    FindAnyObjectByType<BuildManager>(),
                    FindAnyObjectByType<StaffManager>(),
                    FindAnyObjectByType<DebtManager>());
            }

            var reportPanel = FindAnyObjectByType<NightReportPanel>();
            if (reportPanel != null)
            {
                reportPanel.Bind(nightController);
                if (nightController != null)
                {
                    nightController.NightFinished -= reportPanel.Show;
                    nightController.NightFinished += reportPanel.Show;
                    nightController.StreetNightFinished -= reportPanel.ShowStreet;
                    nightController.StreetNightFinished += reportPanel.ShowStreet;
                }
            }

            var instantBar = FindAnyObjectByType<InstantEventBar>();
            if (instantBar != null) instantBar.Bind(session, eventManager);

            var decisionCard = FindAnyObjectByType<DecisionEventCard>();
            if (decisionCard != null) decisionCard.Bind(session, eventManager, nightController);

            var miniGameHost = FindAnyObjectByType<MiniGamePlayerHost>();
            if (miniGameHost != null)
            {
                miniGameHost.Bind(session, nightController,
                    FindAnyObjectByType<HiLoView>(),
                    FindAnyObjectByType<RouletteView>(),
                    FindAnyObjectByType<SlotView>(),
                    FindAnyObjectByType<BlackjackView>());
            }

            var streetPanel = FindAnyObjectByType<StreetPlayPanel>();
            if (streetPanel != null)
            {
                streetPanel.Bind(session, streetController, nightController,
                    FindAnyObjectByType<ReflexKeyboardView>(),
                    FindAnyObjectByType<KeyboardReflexInputAdapter>());
            }

            var cityMapPanel = FindAnyObjectByType<CityMapPanel>();
            if (cityMapPanel != null)
            {
                cityMapPanel.Bind(session, FindAnyObjectByType<CityMapController>());
            }

            var careerPanel = FindAnyObjectByType<CareerSummaryPanel>();
            if (careerPanel != null) careerPanel.Bind(session, milestoneManager);

            var pausePanel = FindAnyObjectByType<PauseSettingsPanel>();

            var creationPanel = FindAnyObjectByType<CharacterCreationPanel>();
            if (creationPanel != null)
            {
                creationPanel.Bind(FindAnyObjectByType<CharacterCreationController>(), session);
            }

            var mainMenu = FindAnyObjectByType<MainMenuController>();
            if (mainMenu != null)
            {
                mainMenu.Bind(session, creationPanel, pausePanel);
                mainMenu.RefreshContinue();
            }

            var toast = FindAnyObjectByType<ToastView>();
            if (toast != null) toast.Bind(session);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null || value == null) return;
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(target, value);
        }
    }
}
