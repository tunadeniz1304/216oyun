using System;
using UnityEngine;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;

namespace HouseEdge.Managers
{
    // Sokak gecesi denetleyicisi (ince kabuk): hesap StreetNightFlow/Calculator'da,
    // bu bileşen yalnızca oturum yaşam döngüsünü ve view olaylarını bağlar.
    // GameSession (WP1) Configure ile bağlanır; zar WP2 SeedMixer'dan (StreetCheat akışı)
    // türetilmiş IGameRandom olarak enjekte edilir. Sahne kurulumu PR notundadır.
    public class StreetNightController : MonoBehaviour
    {
        public StreetNightFlow Flow { get; private set; }
        public IStreetNightCalculator Calculator { get; private set; }
        public IMiniGameFactory StreetFactory { get; private set; }

        public event Action<string> CaughtCutsceneRequested;
        public event Action<StreetNightReport> NightCompleted;

        private GameState _state;
        private BalanceConfigData _balance;
        private IGameRandom _rng;

        private void Awake()
        {
            Calculator = new StreetNightCalculator();
            Flow = new StreetNightFlow(Calculator);
        }

        public void Configure(GameState state, BalanceConfigData balance, IGameRandom rng, IMiniGameFactory streetFactory)
        {
            _state = state;
            _balance = balance;
            _rng = rng;
            StreetFactory = streetFactory;
            if (Calculator == null) Calculator = new StreetNightCalculator();
            Flow = new StreetNightFlow(Calculator);
        }

        public bool IsConfigured { get { return _state != null && _balance != null && _rng != null; } }

        /// <summary>Bu gecenin sokak akışı başladı mı (henüz kapatılmadı mı)?</summary>
        public bool IsNightBegun { get { return Flow != null && Flow.IsBegun; } }

        public StreetNightReport BeginStreetNight()
        {
            if (!IsConfigured) return null;
            return Flow.BeginStreetNight(_state, _balance);
        }

        /// <summary>Seçili masada yeni el açılamıyorsa nedeni (bahisten bağımsız); yoksa "".</summary>
        public string HandBlockReason(GameKind kind)
        {
            if (!IsConfigured || Flow == null) return "";
            return Flow.HandBlockReason(_state, kind);
        }

        public bool TryStartSession(GameKind kind, int bet, out IMiniGameSession session, out string reasonCode)
        {
            session = null;
            reasonCode = "";
            if (!IsConfigured || StreetFactory == null) { reasonCode = "not_configured"; return false; }
            // Sahne açılışında geceyi açan çağrı ıskalansa bile panel eli
            // başlatabilmeli; BeginStreetNight idempotenttir, gece ortasında resetlemez.
            if (!IsNightBegun) BeginStreetNight();
            string why;
            if (!Flow.CanPlayGame(_state, kind, bet, out why))
            {
                reasonCode = why;
                return false;
            }
            session = StreetFactory.CreateSession(kind, null);
            if (session == null) { reasonCode = "session_unavailable"; return false; }
            session.StartRound(bet, StreetMiniGameFactory.DefaultVariantId(kind), 0f, _rng);
            return true;
        }

        // Çözülmüş eli kasaya işler. Hile ayrı yoldan çözülür (ApplyCheat);
        // yakalanma ara sahnesi tetiği bu katmandan yayımlanır (şiddetsiz, D-20).
        public MiniGameRoundResult ResolveStreetHand(GameKind kind, IMiniGameSession session, MiniGameAction action)
        {
            if (!IsConfigured || session == null) return null;
            MiniGameRoundResult result = session.Act(action);
            if (result == null) return null;
            Flow.RecordHandResult(_state, kind, result);
            return result;
        }

        public StreetCheatResolution ApplyCheat(GameKind kind, int bet, float reflexQuality, float opponentAttention)
        {
            // Geriye dönük: çağıran refleks başarısını zaten kapıladıysa sayar.
            return ApplyCheat(kind, bet, reflexQuality, opponentAttention, true);
        }

        /// <summary>Yakalanma her denemede atılır; sayaç/beceri yalnız başarılı refleksde artar.</summary>
        public StreetCheatResolution ApplyCheat(GameKind kind, int bet, float reflexQuality, float opponentAttention, bool reflexSucceeded)
        {
            if (!IsConfigured) return null;
            var input = new StreetCheatInput();
            input.Kind = kind;
            input.Bet = bet;
            input.CheatSkill = _state.Player.CheatSkill;
            input.OpponentAttention = opponentAttention;
            input.ReflexQuality = reflexQuality;
            input.GameDifficulty = StreetGameRules.GetDifficulty(kind);
            StreetCheatResolution resolution = Flow.ResolveCheatAndApply(_state, kind, input, _rng, reflexSucceeded);
            if (resolution != null && resolution.Caught && CaughtCutsceneRequested != null)
                CaughtCutsceneRequested("street_caught_cutscene");
            return resolution;
        }

        public StreetNightReport CompleteNight()
        {
            if (!IsConfigured) return null;
            StreetNightReport report = Flow.CompleteStreetNight(_state);
            if (report != null && NightCompleted != null) NightCompleted(report);
            return report;
        }
    }
}
