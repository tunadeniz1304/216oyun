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

            EnsureTutorialController();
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

        // UX-D: yeni sahnelerde TutorialController Systems kokunde kurulur
        // (SceneBuilder.CreateSystems). Eski/y yeniden kurulmamis sahnelerde
        // overlay kendi Canvas'ini kuran bir runtime ornegiyle acilir.
        private void EnsureTutorialController()
        {
            if (FindAnyObjectByType<TutorialController>(FindObjectsInactive.Include) != null) return;
            if (GetComponent<TutorialController>() != null) return;
            var obj = new GameObject("NecmiTutorialRuntime");
            obj.AddComponent<TutorialController>();
        }

        private void InitializeManagers(GameSession session, GameState state, IContentCatalog catalog)
        {
            var buildManager = FindInScene<BuildManager>();
            if (buildManager != null) buildManager.Initialize(state, catalog);

            var relocationManager = FindInScene<RelocationManager>();
            if (relocationManager != null) relocationManager.Initialize(state, catalog);

            var staffManager = FindInScene<StaffManager>();
            if (staffManager != null)
            {
                staffManager.State = state;
                staffManager.Catalog = catalog;
            }

            var cityMapController = FindInScene<CityMapController>();
            if (cityMapController != null && relocationManager != null)
            {
                cityMapController.RelocationManager = relocationManager;
            }

            var rivalManager = FindInScene<RivalManager>();
            if (rivalManager != null) rivalManager.EnsureDefaultRivals(state);

            var nightController = FindInScene<NightController>();
            if (nightController != null) nightController.ConfigureFromSession();

            var buildPanel = FindInScene<BuildPanelController>();
            if (buildPanel != null && buildManager != null)
            {
                buildPanel.BuildManager = buildManager;
            }
        }

        private void WirePanels(GameSession session, GameState state, IContentCatalog catalog)
        {
            var nightController = FindInScene<NightController>();
            var milestoneManager = FindInScene<MilestoneManager>();
            var eventManager = FindInScene<EventManager>();

            var hud = FindInScene<HudController>();
            if (hud != null) hud.Bind(session, nightController, milestoneManager);

            var planPanel = FindInScene<PlanPanelController>();
            if (planPanel != null)
            {
                planPanel.Bind(session, nightController,
                    FindInScene<BuildManager>(),
                    FindInScene<StaffManager>(),
                    FindInScene<DebtManager>());
            }

            var reportPanel = FindInScene<NightReportPanel>();
            if (reportPanel != null)
            {
                reportPanel.Bind(nightController);
                if (nightController != null)
                {
                    nightController.NightFinished -= reportPanel.Show;
                    nightController.NightFinished += reportPanel.Show;
                }
            }

            var instantBar = FindInScene<InstantEventBar>();
            if (instantBar != null) instantBar.Bind(session, eventManager);

            var decisionCard = FindInScene<DecisionEventCard>();
            if (decisionCard != null) decisionCard.Bind(session, eventManager, nightController);

            var cityMapPanel = FindInScene<CityMapPanel>();
            if (cityMapPanel != null)
            {
                cityMapPanel.Bind(session, FindInScene<CityMapController>());
            }

            var careerPanel = FindInScene<CareerSummaryPanel>();
            if (careerPanel != null) careerPanel.Bind(session, milestoneManager);

            var pausePanel = FindInScene<PauseSettingsPanel>();
            if (pausePanel != null)
                pausePanel.BindGameplay(nightController, FindInScene<SaveSlotsPanel>());

            var creationPanel = FindInScene<CharacterCreationPanel>();
            if (creationPanel != null)
            {
                creationPanel.Bind(FindInScene<CharacterCreationController>(), session);
            }

            var mainMenu = FindInScene<MainMenuController>();
            if (mainMenu != null)
            {
                mainMenu.Bind(session, creationPanel, pausePanel);
                mainMenu.RefreshContinue();
            }

            var toast = FindInScene<ToastView>();
            if (toast != null) toast.Bind(session);
        }

        // Yöneticiler bu bileşenle aynı Systems kökündedir (SceneBuilder her
        // sahnede öyle kurar); önce kökte ara — küresel find'ın Awake sırası /
        // aktiflik tuhaflıklarına takılmadan yönetici bulunur. Paneller için
        // inaktifleri de içeren küresel aramaya düş (CharacterCreationPanel /
        // NightReportPanel / MiniGamePlayerHost Awake'te kapanır; Include
        // aktif bileşenleri de kapsar). Eski FindObjectsByType<T>(
        // FindObjectsInactive, FindObjectsSortMode) aşırı yüklemesi Unity
        // 6.7'de kullanılmıyor; duman testinde aktif Systems bileşenlerinde
        // null döndüğü görüldü (BUG-03/BUG-08).
        private T FindInScene<T>() where T : Component
        {
            T onRoot = GetComponent<T>();
            if (onRoot != null) return onRoot;
            return FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }
    }
}
