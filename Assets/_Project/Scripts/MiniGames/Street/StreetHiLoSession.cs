using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    // Sokak Hi-Lo sarmalayıcısı: dürüst çekirdek WP3'ün HiLoSession'ıdır (§9.3).
    // Bu sarmalayıcı kart kuralını değiştirmez; kart değiştirme hilesi için
    // controller'ın refleks + IStreetNightCalculator çalıştırabileceği pencereyi işaretler.
    // Kart değişiminin el sonucuna etkisi WP3 çekirdeğiyle entegrasyonda bağlanır (PR açık notu).
    public class StreetHiLoSession : IMiniGameSession
    {
        private readonly IMiniGameSession _inner;

        public IMiniGameSession Inner { get { return _inner; } }

        /// <summary>Çekirdek Hi-Lo oturumu (kart durumu/hile kilidi bu tipten okunur; çekirdek yoksa null).</summary>
        public HiLoSession InnerHiLo { get { return _inner as HiLoSession; } }
        public bool HasCheatWindowOpen { get { return _inner.State == MiniGameSessionState.AwaitingAction; } }

        public StreetHiLoSession(IMiniGameSession inner)
        {
            if (inner == null) throw new System.ArgumentNullException(nameof(inner));
            _inner = inner;
        }

        public GameKind Kind { get { return _inner.Kind; } }
        public MiniGameSessionState State { get { return _inner.State; } }
        public int Bet { get { return _inner.Bet; } }
        public string RuleVariantId { get { return _inner.RuleVariantId; } }
        public float TargetRtp { get { return _inner.TargetRtp; } }
        public float CurrentMultiplier { get { return _inner.CurrentMultiplier; } }
        public MiniGameRoundResult Result { get { return _inner.Result; } }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            _inner.StartRound(bet, ruleVariantId, targetRtp, rng);
        }

        public IReadOnlyList<MiniGameActionDefinition> AvailableActions { get { return _inner.AvailableActions; } }
        public MiniGameRoundResult Act(MiniGameAction action) { return _inner.Act(action); }
        public void Tick(float deltaSeconds) { _inner.Tick(deltaSeconds); }
        public int GetCashOutAmount() { return _inner.GetCashOutAmount(); }
    }
}
