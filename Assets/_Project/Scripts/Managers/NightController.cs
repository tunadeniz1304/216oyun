using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Gece zamanlayıcısı ve sahne köprüsü (ARCH §4.4): faz geçişlerini
    /// <see cref="NightFlow"/>'a (saf), hız/duraklatma tuşlarını (D-08: Space,
    /// 1/2/3 — yeni Input System) buraya, hesaplamayı INightSimulator'a bırakır.
    /// Gece sonunda borç/kilometre taşı/rakip işlemleri ve autosave buradan
    /// sıralanır; sahne yönlendirmesi rapordaki Continue ile yapılır.
    ///
    /// Hesap WP2 NightSimulator'ındadır (SeedMixer alt akışlarıyla); bu sınıf
    /// yalnızca zamanlamayı, tuşları ve gece sonu işlem sırasını sürer.
    /// </summary>
    public class NightController : MonoBehaviour
    {
        [SerializeField] private GameSession gameSession;
        [SerializeField] private EventManager eventManager;
        [SerializeField] private MilestoneManager milestoneManager;
        [SerializeField] private DebtManager debtManager;
        [SerializeField] private RivalManager rivalManager;
        [SerializeField] private StreetNightController streetController;

        public bool SettingsOpen { get; set; }
        private NightFlow _flow;
        private INightSimulator _simulator;
        private bool _simulatorResolved;
        private int _rngCounter;

        public NightFlow Flow { get { return _flow; } }
        public bool IsNightOpen
        {
            get { return _flow != null && _flow.State != null && _flow.State.CurrentPhase == NightPhase.Open; }
        }
        public NightReport LastReport { get { return _flow != null ? _flow.LastReport : null; } }
        public StreetNightReport LastStreetReport { get { return _flow != null ? _flow.LastStreetReport : null; } }
        public NightFlowOutcome Outcome { get { return _flow != null ? _flow.Outcome : NightFlowOutcome.None; } }

        public event Action<NightReport> NightFinished;
        public event Action<StreetNightReport> StreetNightFinished;
        public event Action<NightSpeed, bool> SpeedChanged;

        private void Awake()
        {
            AutoFind();
            EnsureFlow();
            ConfigureFlow();
        }

        // Akışı bir kez kurar. GameBootstrap (-50) bu bileşenin Awake'inden
        // önce ConfigureFromSession çağırabilir; akış o anda yoksa kurulum
        // sessizce atlanıp gece hiç yapılandırılmamış kalıyordu.
        private void EnsureFlow()
        {
            if (_flow != null) return;
            _flow = new NightFlow(NightFlowSettings.FromBalance(SessionBalance()));
            _flow.PhaseChanged += OnFlowPhaseChanged;
            _flow.SliceCompleted += OnFlowSliceCompleted;
            _flow.NightCompleted += OnFlowNightCompleted;
            _flow.StreetNightCompleted += OnFlowStreetCompleted;
            _flow.AutosaveRequested += OnFlowAutosave;
            _flow.PostNightProcessor = ApplyPostNight;
            _flow.StreetPostNightProcessor = ApplyStreetPostNight;
            // Sokak gecesi burada acilmaz: tek yetkili baslatici GameBootstrap.Start
            // (tum Awake'lerden sonra kosar; bkz. GameBootstrap). Yapilandirma
            // Awake/ConfigureFromSession tarafindan ayrica cagrilir; burada
            // yalniz akis kurulur (EnsureFlow idempotenttir).
        }

        private void OnDestroy()
        {
            if (_flow != null)
            {
                _flow.PhaseChanged -= OnFlowPhaseChanged;
                _flow.SliceCompleted -= OnFlowSliceCompleted;
                _flow.NightCompleted -= OnFlowNightCompleted;
                _flow.StreetNightCompleted -= OnFlowStreetCompleted;
                _flow.AutosaveRequested -= OnFlowAutosave;
            }
        }

        private void Update()
        {
            if (_flow == null || SettingsOpen) return;
            HandleSpeedKeys();
            if (_flow.State == null) return;

            float delta = flowDelta();
            _flow.Tick(Time.unscaledDeltaTime);
            // FIX-27: Gece bu karede kapandıysa (rapor açıldı, faz Plan oldu)
            // aynı karede EventManager.TickOpen çağrılmaz; rapor açıldıktan
            // sonra geç karar tetiklenmesine yol açabilecek çağrı engellenir.
            if (_flow.State.CurrentPhase != NightPhase.Open) return;
            if (eventManager != null && _flow.State.CurrentMode == NightMode.Venue)
            {
                eventManager.TickOpen(delta, _flow.IsEffectivelyPaused);
            }
        }

        private float flowDelta()
        {
            if (_flow.IsEffectivelyPaused) return 0f;
            return Time.unscaledDeltaTime * NightFlow.GetSpeedMultiplier(_flow.Speed);
        }

        // --- Kurulum ---

        public void ConfigureFromSession()
        {
            AutoFind();
            EnsureFlow();
            ConfigureFlow();
        }

        private void ConfigureFlow()
        {
            EnsureFlow();
            GameState state = SessionState();
            if (state == null || _flow == null) return;
            IContentCatalog catalog = SessionCatalog();
            _flow.Configure(state, catalog, ResolveSimulator(),
                delegate { return CreateRng(NextStreamCounter()); });
            if (eventManager != null)
            {
                eventManager.AutoDriveFromUpdate = false;
                eventManager.Configure(state, catalog, CreateRng(9001));
                // Anlik olay zari tek kaynaktan (EventManager.TickOpen) atilir;
                // zar araligi gece dilimi suresiyle eslenir (cift zar yok).
                eventManager.RollIntervalSeconds = _flow.Settings.SliceSeconds;
            }
        }

        private int NextStreamCounter()
        {
            return _rngCounter++;
        }

        /// <summary>Panel/bootstrap yardımcıları için deterministik RNG (canlı oyunda akışlar arası sayaçla).</summary>
        public IGameRandom CreateNightRng()
        {
            return CreateRng(NextStreamCounter());
        }

        /// <summary>Geceyi açar. Mekân gecesi: Plan → Open. Sokak gecesi street controller'a delege edilir.</summary>
        public bool OpenNight()
        {
            // Bootstrap/Awake anında katalog veya yönetici henüz çözülememiş
            // olabilir; açılışta bir kez daha dene (sessiz "not_configured"
            // yerine yapılandırma burada tamamlanır).
            if (_flow == null || !_flow.IsConfigured) ConfigureFromSession();
            GameState state = SessionState();
            if (state == null || _flow == null) return false;

            if (state.CurrentMode == NightMode.Street)
            {
                return OpenStreetNight();
            }

            // BUG-R3-01 (d): krupiyesiz masalar bu gece kapalı kalır; oyuncuyu
            // açılışta uyar (gece yine de açılır).
            List<string> dealerless = StaffManager.FindDealerlessPlacementIds(state, SessionCatalog());
            if (dealerless.Count > 0)
            {
                WarnToast("Warning: " + dealerless.Count
                    + " table(s) have no dealer and will stay closed tonight. "
                    + "Assign a dealer in the Plan panel.");
            }

            string reason;
            bool opened = _flow.TryOpenNight(out reason);
            if (!opened)
            {
                WarnToast(PlayerErrorMessages.NightFailure(reason));
                return false;
            }
            if (eventManager != null) eventManager.BeginNight();
            if (Session() != null) Session().RaiseStateChanged();
            return true;
        }

        private bool OpenStreetNight()
        {
            EnsureStreetConfigured();
            if (streetController == null) return false;
            if (streetController.BeginStreetNight() == null) return false;
            // Idempotent: gece zaten acikken tekrar cagrilmak (bootstrap/panel
            // guvenlik aglari) geceyi resetlemez, hata toast'i da basmaz.
            bool alreadyOpen = _flow.State != null && _flow.State.CurrentPhase == NightPhase.Open;
            if (!alreadyOpen && !_flow.BeginStreetOpen())
            {
                WarnToast("Cannot open the street night.");
                return false;
            }
            if (Session() != null) Session().RaiseStateChanged();
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.StartAmbience(AmbienceKind.StreetRain);
            return true;
        }

        /// <summary>Sokak gecesini kapatır (Panel/StreetNightController.CompleteNight sonrası akış).</summary>
        public NightFlowOutcome CompleteStreetNight(StreetNightReport report)
        {
            if (report == null || _flow == null) return NightFlowOutcome.None;
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.StopAmbience();
            return _flow.CompleteStreetNight(report);
        }

        /// <summary>Rapor ekranındaki devam düğmesi: sonuca göre sahne geçişi.</summary>
        public void AdvanceAfterReport()
        {
            GameState state = SessionState();
            if (state == null) { SceneFlow.LoadMainMenu(); return; }
            switch (_flow.Outcome)
            {
                case NightFlowOutcome.GameOver:
                case NightFlowOutcome.CareerComplete:
                    SceneFlow.LoadCareerSummary();
                    break;
                case NightFlowOutcome.CityMapUnlocked:
                    SceneFlow.LoadCityMap();
                    break;
                default:
                    // D-29: mekan yoksa sokak yerine sehir haritasi.
                    SceneFlow.Load(SceneFlow.SceneForActiveVenue(state));
                    break;
            }
        }

        // --- Hız kontrolleri (D-08) ---

        public void TogglePause()
        {
            if (_flow == null) return;
            _flow.TogglePause();
            RaiseSpeedChanged();
        }

        public void SetSpeed(NightSpeed speed)
        {
            if (_flow == null) return;
            _flow.SetSpeed(speed);
            RaiseSpeedChanged();
        }

        public void SetSpeedKey(int key)
        {
            if (_flow == null) return;
            _flow.SetSpeedKey(key);
            RaiseSpeedChanged();
        }

        public void SetExternalPause(bool paused)
        {
            if (_flow != null) _flow.SetExternalPause(paused);
        }

        public bool TryEnterDecisionEvent()
        {
            if (_flow != null && _flow.TryEnterDecisionEvent())
            {
                RaiseSpeedChanged();
                return true;
            }
            return false;
        }

        public bool ExitDecisionEvent()
        {
            if (_flow != null && _flow.ExitDecisionEvent())
            {
                RaiseSpeedChanged();
                return true;
            }
            return false;
        }

        private void RaiseSpeedChanged()
        {
            if (SpeedChanged != null && _flow != null)
            {
                SpeedChanged(_flow.Speed, _flow.IsPaused);
            }
        }

        private void HandleSpeedKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (IsTextInputFocused()) return;
            if (_flow.State == null) return;
            // H-23: Space/1/2/3 yalnız mekân gecesinin Open fazında işler;
            // sokak gecesinde Space hile refleksine aittir, mini masa
            // açıkken (dış duraklatma) hız tuşları masa girdisini yemez.
            if (!ShouldHandleSpeedKeys(_flow.State.CurrentMode,
                    _flow.State.CurrentPhase, _flow.IsExternalPause)) return;

            if (keyboard.spaceKey.wasPressedThisFrame) TogglePause();
            else if (keyboard.digit1Key.wasPressedThisFrame) SetSpeedKey(1);
            else if (keyboard.digit2Key.wasPressedThisFrame) SetSpeedKey(2);
            else if (keyboard.digit3Key.wasPressedThisFrame) SetSpeedKey(3);
        }

        /// <summary>H-23 hız tuşu kapısı (saf; EditMode testlerinde doğrulanır).</summary>
        public static bool ShouldHandleSpeedKeys(NightMode mode, NightPhase phase, bool externalPause)
        {
            return mode == NightMode.Venue && phase == NightPhase.Open && !externalPause;
        }

        private static bool IsTextInputFocused()
        {
            var selected = UnityEngine.EventSystems.EventSystem.current != null
                ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject
                : null;
            return selected != null && selected.GetComponentInParent<TMPro.TMP_InputField>() != null;
        }

        // --- Akış olayları ---

        private void OnFlowPhaseChanged(NightPhase previous, NightPhase next)
        {
            GameSession session = Session();
            if (session != null) session.RaiseStateChanged();
        }

        private void OnFlowSliceCompleted(NightSliceResult result)
        {
            // Bilerek bos: anlik olay zarini yalnizca Update'teki
            // eventManager.TickOpen atar. Burada da OnSlice cagirmak ayni dilimde
            // ikinci zar attirmak olurdu (iki ayri ikon, iki ayri etki).
        }

        private void OnFlowNightCompleted(NightReport report)
        {
            if (eventManager != null)
            {
                // BUG-R3-04: gece sonunda çözülen (ihmal/tırmanma) olayların
                // nakit/kaynak etkisi rapor kesinleştikten sonra uygulanır;
                // farkı rapora işle ki rapor kasayla tutsun.
                GameState state = SessionState();
                NightPlanState plan = state != null ? state.TonightPlan : null;
                int cashLedgerBefore = plan != null ? plan.EventCashDeltaTonight : 0;
                float heatLedgerBefore = plan != null ? plan.EventHeatDeltaTonight : 0f;
                float repLedgerBefore = plan != null ? plan.EventReputationDeltaTonight : 0f;
                float trustLedgerBefore = plan != null ? plan.EventTrustDeltaTonight : 0f;
                // FIX-24 / FIX-27 (BUG-R11-01, BUG-R12-01): gece sonu sırası
                // deterministik ve tek çağrı yığınındadır: önce OnNightEnded
                // (burada doğan gece sonu kararları senkron olarak koordinatöre
                // kaydolur ve sahipliği/kuyruğu alır), hemen ardından
                // NightFinished raporu ister (karar açıksa rapor kuyruğa girer,
                // rapor açıksa karar kuyrukta ve pasif kalır). Aynı gece için
                // ikinci bir rapor isteği panelde bekleyen bayrakla birleştirilir.
                eventManager.OnNightEnded();
                if (report != null && plan != null)
                {
                    int cashDelta = plan.EventCashDeltaTonight - cashLedgerBefore;
                    report.EventsCashDelta += cashDelta;
                    report.NetProfit += cashDelta;
                    report.CashAfter += cashDelta;
                    report.HeatDelta += plan.EventHeatDeltaTonight - heatLedgerBefore;
                    report.ReputationDelta += plan.EventReputationDeltaTonight - repLedgerBefore;
                    report.CustomerTrustDelta += plan.EventTrustDeltaTonight - trustLedgerBefore;
                }
            }
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.PlayCashRegister();
            if (NightFinished != null) NightFinished(report);
        }

        private void OnFlowStreetCompleted(StreetNightReport report)
        {
            if (StreetNightFinished != null) StreetNightFinished(report);
        }

        private void OnFlowAutosave()
        {
            GameSession session = Session();
            if (session != null) session.SaveNightEnd();
        }

        // --- Gece sonu işlem sırası: borç → kilometre taşı → rakipler (autosave'den önce) ---

        private void ApplyPostNight(NightReport report)
        {
            GameState state = SessionState();
            IContentCatalog catalog = SessionCatalog();
            if (state == null || catalog == null) return;

            if (debtManager != null)
            {
                DebtNightResult debt = debtManager.ApplyNight(state, catalog, CreateRng(4101));
                if (debt != null)
                {
                    // BUG-R3-04: taksit nakitten düştü; raporun borç satırına
                    // ve CashAfter'a yansıt (net kâr taksiti içermez).
                    report.DebtInstallmentPaid += debt.PaidAmount;
                    report.CashAfter -= debt.PaidAmount;
                    if (debt.ForeclosureTriggered)
                    {
                        report.ForeclosureTriggered = true;
                        if (string.IsNullOrEmpty(report.EndReasonCode)) report.EndReasonCode = "foreclosed";
                        state.IsGameOver = true;
                        state.EndReason = GameEndReason.Foreclosed;
                    }
                }
            }

            if (milestoneManager != null)
            {
                // Milestone ödül nakdi Evaluate içinde kasaya yazılır; rapor
                // değişmezliği için farkı rapora işle (taksit gibi nete giren
                // ama gider olmayan nakit hareketi: OtherCashDelta).
                int cashBeforeMilestone = state.Resources != null ? state.Resources.Cash : 0;
                var completions = milestoneManager.Evaluate(state, catalog);
                GameSession session = Session();
                if (session != null && completions != null)
                {
                    for (int i = 0; i < completions.Count; i++)
                    {
                        session.NotifyMilestoneCompleted(completions[i]);
                        if (completions[i] != null && !string.IsNullOrEmpty(completions[i].MilestoneId))
                        {
                            report.MilestoneIdsCompleted.Add(completions[i].MilestoneId);
                        }
                    }
                }
                int milestoneCashDelta = (state.Resources != null ? state.Resources.Cash : cashBeforeMilestone) - cashBeforeMilestone;
                if (milestoneCashDelta != 0)
                {
                    report.NetProfit += milestoneCashDelta;
                    report.OtherCashDelta += milestoneCashDelta;
                    report.CashAfter += milestoneCashDelta;
                }
            }

            ApplyRivals(state, catalog);
        }

        private void ApplyStreetPostNight(StreetNightReport report)
        {
            GameState state = SessionState();
            IContentCatalog catalog = SessionCatalog();
            if (state == null || catalog == null) return;

            if (debtManager != null)
            {
                DebtNightResult debt = debtManager.ApplyNight(state, catalog, CreateRng(4102));
                if (debt != null)
                {
                    // Taksit, sokak raporu kurulduktan sonra kasadan düşer;
                    // raporu güncel kasayla tut (yeni IOU bu gece doğduğu için
                    // ilk taksiti gelecek gecedir, burada tahsil edilmez).
                    if (report != null && debt.PaidAmount != 0)
                    {
                        report.CashAfter -= debt.PaidAmount;
                        report.DebtPaid = debt.PaidAmount;
                        report.NetChangeTonight -= debt.PaidAmount;
                    }
                    if (debt.ForeclosureTriggered)
                    {
                        state.IsGameOver = true;
                        state.EndReason = GameEndReason.Foreclosed;
                    }
                }
            }

            if (milestoneManager != null)
            {
                int cashBeforeMilestone = state.Resources != null ? state.Resources.Cash : 0;
                var completions = milestoneManager.Evaluate(state, catalog);
                GameSession session = Session();
                if (session != null && completions != null)
                {
                    for (int i = 0; i < completions.Count; i++) session.NotifyMilestoneCompleted(completions[i]);
                }
                int milestoneCashDelta = (state.Resources != null ? state.Resources.Cash : cashBeforeMilestone) - cashBeforeMilestone;
                if (report != null && milestoneCashDelta != 0)
                {
                    report.CashAfter += milestoneCashDelta;
                    report.MilestoneCash = milestoneCashDelta;
                    report.NetChangeTonight += milestoneCashDelta;
                }
            }

            if (report != null) report.SyncNetChangeToCashDelta();

            // D-26: Kara Necmi taban borcu StreetNightFlow'da doğdu; oyuncuya
            // toast ile bildir (rapor satırı StreetNightReport'tadır).
            if (report != null && report.LoanFromKaraNecmi > 0)
            {
                GameSession session = Session();
                if (session != null)
                {
                    session.ShowToast("Kara Necmi lends you $"
                        + report.LoanFromKaraNecmi + ". Do not make him regret it.");
                }
            }
        }

        private void ApplyRivals(GameState state, IContentCatalog catalog)
        {
            if (rivalManager == null) return;
            rivalManager.EnsureDefaultRivals(state);
            rivalManager.SimulateNight(state, catalog, CreateRng(5101));
            BalanceConfigData balance = catalog.Balance;
            int interval = balance != null && balance.WeeklyRankIntervalNights > 0
                ? balance.WeeklyRankIntervalNights : 7;
            if (state.NightNumber % interval == 0)
            {
                rivalManager.TakeWeeklySnapshot(state, catalog, state.NightNumber);
            }
        }

        // --- Servis çözümü ---

        private void AutoFind()
        {
            if (gameSession == null) gameSession = GameSession.Instance;
            if (eventManager == null) eventManager = FindManager<EventManager>();
            if (milestoneManager == null) milestoneManager = FindManager<MilestoneManager>();
            if (debtManager == null) debtManager = FindManager<DebtManager>();
            if (rivalManager == null) rivalManager = FindManager<RivalManager>();
            if (streetController == null) streetController = FindManager<StreetNightController>();
        }

        // Yöneticiler bu bileşenle aynı Systems kökündedir; önce kökte ara,
        // sonra inaktifleri de içeren küresel aramaya düş (bkz. BUG-08).
        private T FindManager<T>() where T : Component
        {
            T onRoot = GetComponent<T>();
            if (onRoot != null) return onRoot;
            return FindAnyObjectByType<T>(FindObjectsInactive.Include);
        }

        private GameSession Session()
        {
            if (gameSession == null) gameSession = GameSession.Instance;
            return gameSession;
        }

        private GameState SessionState()
        {
            GameSession session = Session();
            return session != null ? session.State : null;
        }

        private IContentCatalog SessionCatalog()
        {
            GameSession session = Session();
            if (session == null || session.Catalog == null) return null;
            var content = session.Catalog as ContentCatalog;
            return content != null ? content.TakeSnapshot() : session.Catalog;
        }

        private BalanceConfigData SessionBalance()
        {
            GameSession session = Session();
            return session != null && session.Catalog != null ? session.Catalog.Balance : null;
        }

        private void EnsureStreetConfigured()
        {
            if (streetController == null) AutoFind();
            if (streetController == null || streetController.IsConfigured) return;
            GameState state = SessionState();
            streetController.Configure(state, SessionBalance(), CreateRng(7101),
                new StreetMiniGameFactory(new MiniGameFactory()));
        }

        private void WarnToast(string message)
        {
            GameSession session = Session();
            if (session != null) session.ShowToast(message);
            else Debug.LogWarning("[NightController] " + message);
        }

        // --- WP2 servisleri (NightSimulator: ekonomi/gece hesabı) ---

        private INightSimulator ResolveSimulator()
        {
            if (!_simulatorResolved)
            {
                _simulatorResolved = true;
                _simulator = new NightSimulator();
            }
            return _simulator;
        }

        private IGameRandom CreateRng(int counter)
        {
            GameState state = SessionState();
            int masterSeed = state != null ? state.MasterSeed : 12345;
            int night = state != null ? state.NightNumber : 1;
            int seed = SeedMixer.Derive(masterSeed, StreamIds.NightCustomers, night, 0, counter);
            return new SystemRandomSource(seed);
        }
    }
}
