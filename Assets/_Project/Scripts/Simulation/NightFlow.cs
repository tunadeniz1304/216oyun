using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Gece akışının gece sonu kararı. Sahne yönlendirmesi NightController'ındır;
    /// kariyer/harita kapılarının hesabı bu saf katmandadır (ARCH §4.1/§4.3).
    /// </summary>
    public enum NightFlowOutcome
    {
        None = 0,
        ContinueNextNight = 1,
        CityMapUnlocked = 2,
        CareerComplete = 3,
        GameOver = 4
    }

    /// <summary>
    /// Gece durum makinesi ayarları. Dilim süresi BalanceConfigData'dan gelir;
    /// varsayılan 4 dilim × 15 sn = 60 sn (MASTER gece döngüsü: 60–90 sn).
    /// Karar kartları Dalga 2a'da aktiftir (D-06); zamanlama/onboarding kapısı
    /// EventManager + DecisionNightScheduler'dadır, bu ayar faz kapısını sürer.
    /// </summary>
    public class NightFlowSettings
    {
        public float SliceSeconds = 15f;
        public bool DecisionEventsEnabled = true;

        public static NightFlowSettings FromBalance(BalanceConfigData balance)
        {
            var settings = new NightFlowSettings();
            if (balance != null && balance.NightSliceSeconds > 0f)
            {
                settings.SliceSeconds = balance.NightSliceSeconds;
            }
            return settings;
        }
    }

    /// <summary>
    /// Saf gece faz makinesi: Plan → Open → (DecisionEvent) → Report → Plan.
    /// Hesap INightSimulator'dadır; zamanlama Unity tarafındadır (ARCH §1.2),
    /// bu sınıf yalnızca Tick girdisiyle dilimleri ve faz geçişlerini sürer —
    /// böylece hız/duraklatma ve gece sınırları sahnesiz test edilir.
    ///
    /// Sıra sözleşmesi (D-10): CompleteNight (nakit kesinleşir) → borç/kilometre
    /// taşı/rakip işlemcisi (NightController bağlar) → kaybetme denetimi →
    /// faz Plan → NightNumber ilerler → autosave. Kayıt her zaman bir sonraki
    /// gecenin Plan fazını taşır (ARCH §2.1). Kaybetmede NightNumber ilerlemez.
    /// </summary>
    public class NightFlow
    {
        private readonly NightFlowSettings _settings;
        private Func<IGameRandom> _rngFactory;
        private float _sliceAccumulator;
        private bool _externalPause;
        private bool _streetNightConsumed;
        private NightSpeed _speedBeforePause = NightSpeed.Normal;

        public GameState State { get; private set; }
        public IContentCatalog Catalog { get; private set; }
        public INightSimulator Simulator { get; private set; }
        public NightSimulationState Sim { get; private set; }
        public NightReport LastReport { get; private set; }
        public StreetNightReport LastStreetReport { get; private set; }
        public NightFlowOutcome Outcome { get; private set; }

        public NightSpeed Speed { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsExternalPause { get { return _externalPause; } }

        /// <summary>Karar kartı, mini oyun paneli veya dış duraklatma aktifken dilimler akmaz.</summary>
        public bool IsEffectivelyPaused
        {
            get
            {
                return IsPaused || _externalPause
                    || (State != null && State.CurrentPhase == NightPhase.DecisionEvent);
            }
        }

        public float SpeedMultiplier
        {
            get { return IsEffectivelyPaused ? 0f : GetSpeedMultiplier(Speed); }
        }

        public float SliceProgress01
        {
            get
            {
                if (_settings == null || _settings.SliceSeconds <= 0f) return 0f;
                return Math.Min(1f, Math.Max(0f, _sliceAccumulator / _settings.SliceSeconds));
            }
        }

        /// <summary>Gece sonuna kalan oyun saniyesi (hız çarpansız).</summary>
        public float RemainingOpenSeconds
        {
            get
            {
                if (Sim == null || _settings == null) return 0f;
                int remainingSlices = Math.Max(0, Sim.TotalSlicesPlanned - Sim.SliceIndex);
                return Math.Max(0f, remainingSlices * _settings.SliceSeconds - _sliceAccumulator);
            }
        }

        public event Action<NightPhase, NightPhase> PhaseChanged;
        public event Action<NightSliceResult> SliceCompleted;
        public event Action<NightReport> NightCompleted;
        public event Action<StreetNightReport> StreetNightCompleted;
        public event Action AutosaveRequested;
        public event Action<NightFlowOutcome> OutcomeDecided;

        /// <summary>
        /// Gece raporu kesinleştikten sonra, autosave'den önce çalışır:
        /// borç taksitleri, kilometre taşları, rakip simülasyonu burada uygulanır
        /// (NightController bağlar). WP2 simülatörüne bu sistemler enjekte
        /// edilmediğinden çift uygulama oluşmaz.
        /// </summary>
        public Action<NightReport> PostNightProcessor { get; set; }
        public Action<StreetNightReport> StreetPostNightProcessor { get; set; }

        public NightFlow(NightFlowSettings settings = null)
        {
            _settings = settings ?? new NightFlowSettings();
            Speed = NightSpeed.Normal;
            Outcome = NightFlowOutcome.None;
        }

        public NightFlowSettings Settings { get { return _settings; } }

        public void Configure(GameState state, IContentCatalog catalog, INightSimulator simulator, Func<IGameRandom> rngFactory)
        {
            State = state;
            Catalog = catalog;
            Simulator = simulator;
            _rngFactory = rngFactory;
            Sim = null;
            LastReport = null;
            LastStreetReport = null;
            Outcome = NightFlowOutcome.None;
            _sliceAccumulator = 0f;
            _externalPause = false;
            _streetNightConsumed = false;
            IsPaused = false;
            Speed = NightSpeed.Normal;
        }

        public bool IsConfigured
        {
            get { return State != null && Catalog != null && _rngFactory != null; }
        }

        public static float GetSpeedMultiplier(NightSpeed speed)
        {
            switch (speed)
            {
                case NightSpeed.Paused: return 0f;
                case NightSpeed.Double: return 2f;
                case NightSpeed.Triple: return 3f;
                default: return 1f;
            }
        }

        /// <summary>Mekân gecesini açar: Plan → Open, simülatör BeginNight'ı çağırır.</summary>
        public bool TryOpenNight(out string reasonCode)
        {
            reasonCode = "";
            if (!IsConfigured) { reasonCode = "not_configured"; return false; }
            if (Simulator == null) { reasonCode = "simulator_missing"; return false; }
            if (State.IsGameOver) { reasonCode = "game_over"; return false; }
            if (State.CurrentMode == NightMode.Street) { reasonCode = "street_mode"; return false; }
            if (State.CurrentPhase != NightPhase.Plan) { reasonCode = "not_in_plan_phase"; return false; }

            IGameRandom rng = _rngFactory();
            Sim = Simulator.BeginNight(State, Catalog, rng);
            _sliceAccumulator = 0f;
            Outcome = NightFlowOutcome.None;
            SetPhase(NightPhase.Open);
            return true;
        }

        /// <summary>
        /// Sokak gecesinde Open fazını açar. El hesabı StreetNightController'dadır;
        /// bu çağrı yalnızca fazı ve ilerleme sayaçlarını sıfırlar.
        /// </summary>
        public bool BeginStreetOpen()
        {
            if (!IsConfigured || State.IsGameOver) return false;
            if (State.CurrentMode != NightMode.Street) return false;
            if (State.CurrentPhase != NightPhase.Plan) return false;
            Sim = null;
            _sliceAccumulator = 0f;
            _streetNightConsumed = false;
            Outcome = NightFlowOutcome.None;
            SetPhase(NightPhase.Open);
            return true;
        }

        /// <summary>
        /// D-08 hız sözleşmesi: Space duraklat/devam, 1/2/3 hız seçer.
        /// Yalnızca Open fazında etkilidir; seçimler sonraki gecede de korunur.
        /// </summary>
        public void TogglePause()
        {
            if (State == null || State.CurrentPhase != NightPhase.Open) return;
            if (IsPaused)
            {
                IsPaused = false;
                Speed = _speedBeforePause;
            }
            else
            {
                _speedBeforePause = Speed;
                IsPaused = true;
            }
        }

        public void SetSpeed(NightSpeed speed)
        {
            if (speed == NightSpeed.Paused)
            {
                TogglePause();
                return;
            }
            Speed = speed;
            _speedBeforePause = speed;
            IsPaused = false;
        }

        /// <summary>1/2/3 tuşları: 1x / 2x / 3x.</summary>
        public void SetSpeedKey(int key)
        {
            switch (key)
            {
                case 1: SetSpeed(NightSpeed.Normal); break;
                case 2: SetSpeed(NightSpeed.Double); break;
                case 3: SetSpeed(NightSpeed.Triple); break;
            }
        }

        /// <summary>Mini oyun paneli gibi arayüzler geceyi dışarıdan durdurur (kullanıcı hızı korunur).</summary>
        public void SetExternalPause(bool paused)
        {
            _externalPause = paused;
        }

        /// <summary>
        /// Karar kartı kapısı (Dalga 2a aktif). Bayrak kapalıyken kart hiç
        /// açılmaz; açıkken Open → DecisionEvent ve gece seçim boyunca durur.
        /// Hangi gecede kart planlanacağı EventManager'dadır (tier/onboarding).
        /// </summary>
        public bool TryEnterDecisionEvent()
        {
            if (State == null) return false;
            if (!_settings.DecisionEventsEnabled) return false;
            if (State.CurrentPhase != NightPhase.Open) return false;
            SetPhase(NightPhase.DecisionEvent);
            return true;
        }

        public bool ExitDecisionEvent()
        {
            if (State == null || State.CurrentPhase != NightPhase.DecisionEvent) return false;
            SetPhase(NightPhase.Open);
            return true;
        }

        /// <summary>
        /// Gerçek zamanlı ilerletme. Biriken süre dilim süresini aştıkça
        /// SimulateSlice çağrılır; son dilimde gece raporu zinciri işler.
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            if (State == null || Sim == null || Simulator == null) return;
            if (State.CurrentPhase != NightPhase.Open || IsEffectivelyPaused) return;
            if (deltaSeconds <= 0f) return;

            _sliceAccumulator += deltaSeconds * GetSpeedMultiplier(Speed);
            float sliceSeconds = Math.Max(0.01f, _settings.SliceSeconds);
            int guard = 0;
            while (_sliceAccumulator >= sliceSeconds && guard++ < 64)
            {
                _sliceAccumulator -= sliceSeconds;
                NightSliceResult result = Simulator.SimulateSlice(State, Sim, Catalog, _rngFactory());
                if (SliceCompleted != null) SliceCompleted(result);
                if (result != null && result.IsLastSlice)
                {
                    FinishVenueNight();
                    return;
                }
                if (Sim.SliceIndex >= Math.Max(1, Sim.TotalSlicesPlanned))
                {
                    FinishVenueNight();
                    return;
                }
            }
        }

        /// <summary>
        /// Sokak gecesini kapatır: StreetNightController'ın raporu kasaya zaten
        /// işlediği için burada kariyer sayaçları, harita kapısı, autosave ve
        /// gece ilerlemesi uygulanır (sokak raporu fazı mekân gecesiyle aynıdır).
        /// </summary>
        public NightFlowOutcome CompleteStreetNight(StreetNightReport report)
        {
            if (State == null || report == null) { Outcome = NightFlowOutcome.None; return Outcome; }
            // Rapor yalnizca baslanmis sokak gecesinden uretilir (StreetNightFlow
            // baslamamis/kapatilmis gecede null doner): Open fazi hic acilmamissa
            // bile (kurulum desync'i) rapor + autosave sessizce yutulmaz. Ikinci
            // cagri (cift tiklama) ayni raporu yeniden ilerletmez.
            if (_streetNightConsumed) return Outcome;
            _streetNightConsumed = true;
            LastStreetReport = report;
            if (StreetPostNightProcessor != null) StreetPostNightProcessor(report);

            // Milestone rewards can cross the threshold after the last street hand.
            var balance = Catalog?.Balance;
            report.CityMapUnlockedNow |= BuildCityMapService.UnlockIfEligible(State, balance);
            report.IsCityMapUnlocked = BuildCityMapService.IsUnlocked(State, balance);
            report.CityMapUnlockCash = GoalProgress.GetCityMapUnlockCash(balance);
            report.FirstVenuePriceCash = GoalProgress.GetFirstVenuePriceCash(Catalog);
            report.FirstTablePriceCash = GoalProgress.GetFirstTablePriceCash(Catalog);

            State.Career.NightsPlayed++;
            State.Career.TotalProfitLifetime += report.NetChangeTonight;
            if (report.NetChangeTonight > State.Career.BestSingleNightProfit)
            {
                State.Career.BestSingleNightProfit = report.NetChangeTonight;
            }

            bool loanSharkForeclosure = State.IsGameOver && State.EndReason == GameEndReason.Foreclosed;

            SetPhase(NightPhase.Plan);
            if (State.IsGameOver)
            {
                Outcome = NightFlowOutcome.GameOver;
                RaiseAutosave();
            }
            else
            {
                State.NightNumber++;
                RaiseAutosave();
                if (!State.IsEndless && GameEndChecker.IsCareerTimeComplete(State))
                {
                    Outcome = NightFlowOutcome.CareerComplete;
                }
                else if (BuildCityMapService.IsUnlocked(State, Catalog != null ? Catalog.Balance : null)
                    && RelocationCalculator.FindActiveVenue(State) == null)
                {
                    Outcome = NightFlowOutcome.CityMapUnlocked;
                }
                else
                {
                    Outcome = NightFlowOutcome.ContinueNextNight;
                }
            }
            _ = loanSharkForeclosure;
            if (StreetNightCompleted != null) StreetNightCompleted(report);
            if (OutcomeDecided != null) OutcomeDecided(Outcome);
            return Outcome;
        }

        private void FinishVenueNight()
        {
            NightReport report = Simulator.CompleteNight(State, Sim, Catalog, _rngFactory());
            LastReport = report;
            if (report == null)
            {
                report = new NightReport();
                LastReport = report;
            }

            // Dalga 2a: bu gece çözülen kararlar rapora veri olarak girer ve
            // tamamlanan mekân gecesi sayacı onboarding muafiyetini ilerletir.
            DecisionNightScheduler.CopyResolutionsToReport(State, report);
            DecisionNightScheduler.MarkVenueNightCompleted(State);

            if (PostNightProcessor != null) PostNightProcessor(report);

            ApplyLoseConditions(report);

            SetPhase(NightPhase.Report);
            if (NightCompleted != null) NightCompleted(report);

            SetPhase(NightPhase.Plan);
            if (State.IsGameOver)
            {
                Outcome = NightFlowOutcome.GameOver;
                RaiseAutosave();
            }
            else
            {
                State.NightNumber++;
                RaiseAutosave();
                Outcome = (!State.IsEndless && GameEndChecker.IsCareerTimeComplete(State))
                    ? NightFlowOutcome.CareerComplete
                    : NightFlowOutcome.ContinueNextNight;
            }
            if (OutcomeDecided != null) OutcomeDecided(Outcome);
        }

        private void ApplyLoseConditions(NightReport report)
        {
            if (State.IsGameOver) return;
            if (report.ForeclosureTriggered)
            {
                State.IsGameOver = true;
                State.EndReason = GameEndReason.Foreclosed;
            }
            else if (report.RaidTriggered)
            {
                // Isı 100'de mekân mühürlenir (WP7 GameEndChecker tek noktası).
                GameEndChecker.ApplyRaidSealIfNeeded(State);
            }
        }

        private void RaiseAutosave()
        {
            if (AutosaveRequested != null) AutosaveRequested();
        }

        private void SetPhase(NightPhase newPhase)
        {
            NightPhase previous = State.CurrentPhase;
            if (previous == newPhase) return;
            State.CurrentPhase = newPhase;
            if (PhaseChanged != null) PhaseChanged(previous, newPhase);
        }
    }
}
