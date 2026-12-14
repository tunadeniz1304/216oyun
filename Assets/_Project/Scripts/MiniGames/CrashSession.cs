using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure crash ("Rocket") maths (BALANCE §10.5). The bust point C follows P(C &gt;= x) = R / x for
    /// x &gt;= 1 (R = target RTP), sampled as C = R / (1 - U) with U uniform on [0,1), clamped below
    /// at 1.00 and capped at 100.00. Cashing out at multiplier m succeeds with probability R/m and
    /// pays m, so the expected return is R for every cash-out point. At m = 1 the 1 - R mass busts
    /// instantly (C clamped to 1.00).
    /// </summary>
    public static class CrashMath
    {
        public const float HardMinRtp = 0.92f;
        public const float HardMaxRtp = 0.97f;
        public const float HardDefaultRtp = 0.95f;
        public const float BustCap = 100f;

        /// <summary>Display growth: multiplier(t) = exp(GrowthRatePerSecond * t). Host pacing only; RTP is unaffected.</summary>
        public const float GrowthRatePerSecond = 0.22f;

        /// <summary>Clamps a slider value into the definition range (0.92-0.97 when unset/invalid).</summary>
        public static float ClampTargetRtp(GameDefinitionData definition, float targetRtp)
        {
            float min = definition != null ? definition.MinRtp : HardMinRtp;
            float max = definition != null ? definition.MaxRtp : HardMaxRtp;
            float fallback = definition != null ? definition.DefaultRtp : HardDefaultRtp;
            if (min <= 0f || max <= min || min >= 1f || max > 1f)
            {
                min = HardMinRtp;
                max = HardMaxRtp;
            }
            if (fallback <= 0f || float.IsNaN(fallback)) fallback = HardDefaultRtp;
            if (targetRtp <= 0f || float.IsNaN(targetRtp)) targetRtp = fallback;
            if (targetRtp < min) return min;
            if (targetRtp > max) return max;
            return targetRtp;
        }

        /// <summary>Samples a bust point from one uniform draw u in [0,1). u &gt;= 1 is treated as the cap.</summary>
        public static float SampleBustPoint(float rtp, float u)
        {
            float r = MiniGameHelpers.Clamp01(rtp);
            if (float.IsNaN(u) || u < 0f) u = 0f;
            if (u >= 1f) return BustCap;
            double c = r / (1.0 - u);
            if (c < 1.0) c = 1.0;
            if (c > BustCap) c = BustCap;
            return (float)c;
        }

        /// <summary>P(cash-out at multiplier m succeeds) = R / m (m &gt;= 1); 0 for m &lt; 1.</summary>
        public static float CashOutSuccessProbability(float rtp, float multiplier)
        {
            if (multiplier < 1f || float.IsNaN(multiplier)) return 0f;
            float p = MiniGameHelpers.Clamp01(rtp) / multiplier;
            return p > 1f ? 1f : p;
        }

        /// <summary>Multiplier shown after elapsedSeconds of Tick time.</summary>
        public static float MultiplierAtTime(float elapsedSeconds)
        {
            if (elapsedSeconds <= 0f || float.IsNaN(elapsedSeconds)) return 1f;
            return (float)Math.Exp(GrowthRatePerSecond * elapsedSeconds);
        }
    }

    /// <summary>
    /// Crash session (ARCHITECTURE §5.3, D-08): the bust point is drawn at StartRound, Tick grows the
    /// multiplier, and cashout is keyboard-only (RequiresKeyboard = true). Cashing out at or beyond
    /// the bust point loses the stake; Tick resolves the round as soon as the multiplier reaches it.
    /// </summary>
    public class CrashSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private float _elapsedSeconds;
        private float _multiplier = 1f;

        public CrashSession(GameDefinitionData definition = null) : base(GameKind.Crash)
        {
            _definition = definition;
        }

        /// <summary>
        /// Bust point drawn for this round (1.00..100.00). Exposed for tests/host diagnostics;
        /// views must not display it before the round resolves.
        /// </summary>
        public float BustPoint { get; private set; } = 1f;

        public float ElapsedSeconds => _elapsedSeconds;

        public override float CurrentMultiplier => _multiplier;

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.RunningTick) return new List<MiniGameActionDefinition>();
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.CashOut, "Cash Out", requiresKeyboard: true)
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            TargetRtp = CrashMath.ClampTargetRtp(_definition ?? MiniGameDefaults.Crash(), targetRtp);
            BustPoint = CrashMath.SampleBustPoint(TargetRtp, Rng.NextFloat());
            _elapsedSeconds = 0f;
            _multiplier = 1f;
            State = MiniGameSessionState.RunningTick;
        }

        public override void Tick(float deltaSeconds)
        {
            if (State != MiniGameSessionState.RunningTick) return;
            if (deltaSeconds > 0f && !float.IsNaN(deltaSeconds)) _elapsedSeconds += deltaSeconds;
            _multiplier = CrashMath.MultiplierAtTime(_elapsedSeconds);
            if (_multiplier >= BustPoint)
            {
                _multiplier = BustPoint;
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.CrashBust);
            }
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (_multiplier >= BustPoint)
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.CrashBust);
                return;
            }
            int gross = MiniGameHelpers.RoundGross(Bet * (double)_multiplier);
            Resolve(MiniGameOutcome.CashedOut, gross, MiniGameEndReasonCodes.CrashCashOut);
        }

        public override int GetCashOutAmount()
        {
            if (State != MiniGameSessionState.RunningTick) return 0;
            if (_multiplier >= BustPoint) return 0;
            return MiniGameHelpers.RoundGross(Bet * (double)_multiplier);
        }
    }
}
