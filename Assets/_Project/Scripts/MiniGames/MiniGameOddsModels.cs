using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Hi-Lo odds model. The bot guesses the more probable side (flipped with probability
    /// 1 - DecisionSkill), cashes out when the running multiplier reaches TargetCashOutMultiplier,
    /// and otherwise continues with probability Aggressiveness per decision.
    /// GetExpectedRtp is the per-first-guess RTP (1 - HE). Realised RTP depends on the policy:
    /// venue variants compound (1 - HE)^k while street_standard is capped at 2 steps by the
    /// session (BAL18-01) and calibrated so the 2-step RTP is 1.05; SimulateCustomerRoundPayout
    /// measures the realised value.
    /// </summary>
    public class HiLoOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public HiLoOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.HiLo;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.HiLo();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.HiLoTieHouse;
            }
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            var variant = MiniGameHelpers.ResolveVariant(
                _definition, MiniGameDefaults.HiLo(), ruleVariantId, MiniGameVariantIds.HiLoTieHouse);
            return variant != null ? MiniGameHelpers.ClampHouseEdge(variant.HouseEdge) : 0.05f;
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return 1f - GetHouseEdge(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            var session = new HiLoSession(_definition);
            session.StartRound(bet, ruleVariantId, targetRtp, rng);

            for (int step = 0; step < 10000 && session.Result == null; step++)
            {
                if (session.CorrectGuesses > 0)
                {
                    if (session.CurrentMultiplier >= effectivePolicy.TargetCashOutMultiplier)
                    {
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                        break;
                    }
                    if (rng.NextFloat() >= MiniGameHelpers.Clamp01(effectivePolicy.Aggressiveness))
                    {
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                        break;
                    }
                }

                var probs = session.CurrentProbabilities;
                bool guessHigh = probs.PHigh >= probs.PLow;
                if (rng.NextFloat() >= MiniGameHelpers.Clamp01(effectivePolicy.DecisionSkill))
                    guessHigh = !guessHigh;
                // İmkânsız taraf aksiyon olarak sunulmaz (V62); bot da o tarafa bahis yapamaz.
                if (guessHigh && probs.PHigh <= 0f && probs.PLow > 0f) guessHigh = false;
                else if (!guessHigh && probs.PLow <= 0f && probs.PHigh > 0f) guessHigh = true;
                session.Act(new MiniGameAction { ActionId = guessHigh ? MiniGameActionIds.GuessHigh : MiniGameActionIds.GuessLow });
            }

            return session.Result != null ? session.Result.GrossPayout : 0;
        }

        /// <summary>
        /// P(bot cashes out when the running multiplier is exactly <paramref name="multiplier"/> after a correct guess):
        /// 1 at/above the policy target, otherwise the per-step voluntary cash-out chance (1 - Aggressiveness).
        /// </summary>
        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            if (multiplier <= 1f) return 0f;
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            if (multiplier >= effectivePolicy.TargetCashOutMultiplier) return 1f;
            return 1f - MiniGameHelpers.Clamp01(effectivePolicy.Aggressiveness);
        }
    }

    /// <summary>
    /// Roulette odds model. Every bet type has the same RTP for a given wheel, so the customer bot only
    /// chooses a bet flavour by Aggressiveness: even-money (red/black/even/odd), then dozens, then straights.
    /// </summary>
    public class RouletteOddsModel : IGameOddsModel
    {
        private static readonly string[] EvenMoneyBets = { "red", "black", "even", "odd" };

        private readonly GameDefinitionData _definition;

        public RouletteOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Roulette;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.Roulette();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.RouletteEuropean;
            }
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return RouletteMath.HouseEdge(RouletteMath.IsAmericanVariant(ResolveVariantId(ruleVariantId)));
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return RouletteMath.ExpectedRtp(RouletteMath.IsAmericanVariant(ResolveVariantId(ruleVariantId)));
        }

        private string ResolveVariantId(string ruleVariantId)
        {
            if (!string.IsNullOrEmpty(ruleVariantId)
                && (MiniGameHelpers.FindVariant(_definition, ruleVariantId) != null
                    || MiniGameHelpers.FindVariant(MiniGameDefaults.Roulette(), ruleVariantId) != null))
                return ruleVariantId;
            var def = _definition ?? MiniGameDefaults.Roulette();
            return def.RuleVariants != null && def.RuleVariants.Count > 0
                ? def.RuleVariants[0].Id
                : MiniGameVariantIds.RouletteEuropean;
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float aggressiveness = MiniGameHelpers.Clamp01(effectivePolicy.Aggressiveness);
            bool american = RouletteMath.IsAmericanVariant(ResolveVariantId(ruleVariantId));

            string betType;
            if (aggressiveness < 0.34f)
            {
                betType = EvenMoneyBets[rng.NextInt(0, EvenMoneyBets.Length)];
            }
            else if (aggressiveness < 0.67f)
            {
                betType = "dozen" + (rng.NextInt(0, 3) + 1).ToString();
            }
            else
            {
                int pocket = rng.NextInt(0, RouletteMath.PocketCount(american));
                betType = "straight:" + RouletteMath.PocketLabel(pocket, american);
            }

            var session = new RouletteSession(_definition);
            session.StartRound(bet, ResolveVariantId(ruleVariantId), targetRtp, rng);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = betType });
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>Slot odds model: expected RTP is the clamped slider value; simulation drives a real SlotSession.</summary>
    public class SlotOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public SlotOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Slot;

        public string DefaultRuleVariantId => "";

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            var definition = _definition ?? MiniGameDefaults.Slot();
            var symbols = definition.SlotSymbols != null && definition.SlotSymbols.Count > 0
                ? definition.SlotSymbols
                : MiniGameDefaults.Slot().SlotSymbols;
            return SlotMath.TheoreticalRtp(definition, symbols, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var session = new SlotSession(_definition);
            session.StartRound(bet, ruleVariantId, targetRtp, rng);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>
    /// Blackjack odds model. The bot follows simplified basic strategy with probability DecisionSkill,
    /// otherwise picks a random legal action. A single session/shoe is reused across calls on this
    /// instance (not thread-safe), which is both faster and keeps shoe penetration realistic.
    /// Expected RTP uses the calibrated BlackjackMath constants for the requested variant.
    /// </summary>
    public class BlackjackOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;
        private BlackjackSession _session;

        public BlackjackOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Blackjack;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.Blackjack();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.Blackjack65;
            }
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            string effectiveId = ResolveVariantId(ruleVariantId);
            var variant = MiniGameHelpers.ResolveVariant(
                _definition, MiniGameDefaults.Blackjack(), effectiveId, MiniGameVariantIds.Blackjack65);
            float gross = BlackjackMath.GrossPayoutForVariant(effectiveId, variant);
            bool hitsSoft17 = BlackjackMath.DealerHitsSoft17ForVariant(effectiveId) ?? false;
            return BlackjackMath.ExpectedRtp(gross, hitsSoft17);
        }

        private string ResolveVariantId(string ruleVariantId)
        {
            if (!string.IsNullOrEmpty(ruleVariantId)
                && (MiniGameHelpers.FindVariant(_definition, ruleVariantId) != null
                    || MiniGameHelpers.FindVariant(MiniGameDefaults.Blackjack(), ruleVariantId) != null
                    || BlackjackMath.GrossPayoutForVariant(ruleVariantId, null) == BlackjackMath.GrossPayout65
                    || BlackjackMath.GrossPayoutForVariant(ruleVariantId, null) == BlackjackMath.GrossPayout32))
                return ruleVariantId;
            return DefaultRuleVariantId;
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float skill = MiniGameHelpers.Clamp01(effectivePolicy.DecisionSkill);

            if (_session == null) _session = new BlackjackSession(_definition);
            _session.StartRound(bet, ResolveVariantId(ruleVariantId), targetRtp, rng);

            for (int step = 0; step < 64 && _session.Result == null; step++)
            {
                var playerHand = _session.PlayerHand;
                bool canDouble = playerHand.Count == 2;
                string actionId;
                if (rng.NextFloat() < skill)
                {
                    actionId = BlackjackStrategy.ChooseAction(playerHand, _session.DealerUpCard, canDouble);
                }
                else
                {
                    int choices = canDouble ? 3 : 2;
                    int pick = rng.NextInt(0, choices);
                    actionId = pick == 0 ? MiniGameActionIds.Hit
                        : pick == 1 ? MiniGameActionIds.Stand
                        : MiniGameActionIds.DoubleDown;
                }
                _session.Act(new MiniGameAction { ActionId = actionId });
            }

            return _session.Result != null ? _session.Result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>
    /// Venue craps odds model (BALANCE §10.2). The bot guesses under/over at random (both sides are
    /// symmetric); expected RTP is the variant RTP. Default variant is the venue half-refund table.
    /// </summary>
    public class CrapsTableOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public CrapsTableOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.StreetCraps;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.CrapsTable();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.CrapsSevenHalfRefund;
            }
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            string effectiveId = ResolveVariantId(ruleVariantId);
            var variant = MiniGameHelpers.ResolveVariant(
                _definition, MiniGameDefaults.CrapsTable(), effectiveId, MiniGameVariantIds.CrapsSevenHalfRefund);
            return variant != null
                ? MiniGameHelpers.Clamp01(variant.HouseEdge)
                : CrapsMath.HouseEdgeForVariant(effectiveId);
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return 1f - GetHouseEdge(ruleVariantId, targetRtp);
        }

        private string ResolveVariantId(string ruleVariantId)
        {
            if (ruleVariantId == MiniGameVariantIds.CrapsSevenHouseWins
                || ruleVariantId == MiniGameVariantIds.CrapsSevenHalfRefund)
                return ruleVariantId;
            return DefaultRuleVariantId;
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var session = new CrapsTableSession(_definition);
            session.StartRound(bet, ResolveVariantId(ruleVariantId), targetRtp, rng);
            var result = session.Act(new MiniGameAction
            {
                ActionId = MiniGameActionIds.Roll,
                StringValue = rng.NextBool(0.5f) ? CrapsMath.GuessUnder : CrapsMath.GuessOver
            });
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>
    /// Wheel odds model (BALANCE §10.4). Expected RTP is the preset RTP (or the custom definition
    /// table RTP); simulation drives a real WheelSession.
    /// </summary>
    public class WheelOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public WheelOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Wheel;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.Wheel();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.WheelRtp90;
            }
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            float effectiveRtp;
            WheelMath.EffectiveSlices(_definition, ruleVariantId, targetRtp, out effectiveRtp);
            return effectiveRtp;
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var session = new WheelSession(_definition);
            session.StartRound(bet, ruleVariantId, targetRtp, rng);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>
    /// Crash odds model (BALANCE §10.5). Expected RTP is the clamped slider value. The bot ticks in
    /// small steps and cashes out once the multiplier reaches TargetCashOutMultiplier (no voluntary
    /// early cash-out), so realised RTP equals the slider for every policy target.
    /// </summary>
    public class CrashOddsModel : IGameOddsModel
    {
        private const float BotTickStepSeconds = 0.05f;

        private readonly GameDefinitionData _definition;

        public CrashOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Crash;

        public string DefaultRuleVariantId => "";

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return CrashMath.ClampTargetRtp(_definition ?? MiniGameDefaults.Crash(), targetRtp);
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float cashOutAt = effectivePolicy.TargetCashOutMultiplier > 1f ? effectivePolicy.TargetCashOutMultiplier : 1f;

            var session = new CrashSession(_definition);
            session.StartRound(bet, ruleVariantId, targetRtp, rng);

            int guard = 0;
            while (session.State == MiniGameSessionState.RunningTick && guard++ < 200000)
            {
                if (session.CurrentMultiplier >= cashOutAt)
                {
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                    break;
                }
                session.Tick(BotTickStepSeconds);
            }

            return session.Result != null ? session.Result.GrossPayout : 0;
        }

        /// <summary>1 once the multiplier reaches the policy cash-out target, otherwise 0 (no voluntary early cash-out).</summary>
        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            if (multiplier <= 1f) return 0f;
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float cashOutAt = effectivePolicy.TargetCashOutMultiplier > 1f ? effectivePolicy.TargetCashOutMultiplier : 1f;
            return multiplier >= cashOutAt ? 1f : 0f;
        }
    }

    /// <summary>
    /// Mines odds model (BALANCE §10.6). Expected RTP is the clamped slider value for every mine
    /// count. The bot reveals uniformly random unrevealed cells and cashes out once the running
    /// multiplier reaches TargetCashOutMultiplier, so realised RTP equals the slider.
    /// </summary>
    public class MinesOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public MinesOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.Mines;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.Mines();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.Mines5;
            }
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return MinesMath.ClampTargetRtp(_definition ?? MiniGameDefaults.Mines(), targetRtp);
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float cashOutAt = effectivePolicy.TargetCashOutMultiplier > 1f ? effectivePolicy.TargetCashOutMultiplier : 1f;

            var session = new MinesSession(_definition);
            session.StartRound(bet, ruleVariantId, targetRtp, rng);

            var remaining = new List<int>(MinesMath.GridCells);
            for (int i = 0; i < MinesMath.GridCells; i++) remaining.Add(i);

            int guard = 0;
            while (session.Result == null && guard++ < MinesMath.GridCells + 1)
            {
                if (session.RevealedCount > 0 && session.CurrentMultiplier >= cashOutAt)
                {
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                    break;
                }
                int pick = rng.NextInt(0, remaining.Count);
                int cell = remaining[pick];
                remaining.RemoveAt(pick);
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = cell });
            }

            return session.Result != null ? session.Result.GrossPayout : 0;
        }

        /// <summary>1 once the multiplier reaches the policy cash-out target, otherwise 0 (no voluntary early cash-out).</summary>
        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            if (multiplier <= 1f) return 0f;
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float cashOutAt = effectivePolicy.TargetCashOutMultiplier > 1f ? effectivePolicy.TargetCashOutMultiplier : 1f;
            return multiplier >= cashOutAt ? 1f : 0f;
        }
    }

    /// <summary>
    /// Video poker odds model (BALANCE §10.9). Expected RTP is the paytable's calibrated RTP under
    /// near-optimal play (royal 800). The bot plays the priority hold strategy with probability
    /// DecisionSkill, otherwise holds each card at random; at DecisionSkill 1 realised RTP matches
    /// the calibrated value within sampling error.
    /// </summary>
    public class VideoPokerOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public VideoPokerOddsModel(GameDefinitionData definition = null)
        {
            _definition = definition;
        }

        public GameKind Kind => GameKind.VideoPoker;

        public string DefaultRuleVariantId
        {
            get
            {
                var def = _definition ?? MiniGameDefaults.VideoPoker();
                return def.RuleVariants != null && def.RuleVariants.Count > 0
                    ? def.RuleVariants[0].Id
                    : MiniGameVariantIds.VideoPoker65;
            }
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return VideoPokerMath.ExpectedRtp(ResolveVariantId(ruleVariantId));
        }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            return 1f - GetExpectedRtp(ruleVariantId, targetRtp);
        }

        private string ResolveVariantId(string ruleVariantId)
        {
            if (!string.IsNullOrEmpty(ruleVariantId)
                && (MiniGameHelpers.FindVariant(_definition, ruleVariantId) != null
                    || MiniGameHelpers.FindVariant(MiniGameDefaults.VideoPoker(), ruleVariantId) != null))
                return ruleVariantId;
            return DefaultRuleVariantId;
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var effectivePolicy = policy ?? new MiniGamePlayerPolicy();
            float skill = MiniGameHelpers.Clamp01(effectivePolicy.DecisionSkill);

            var session = new VideoPokerSession(_definition);
            session.StartRound(bet, ResolveVariantId(ruleVariantId), targetRtp, rng);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });

            bool[] holds;
            if (rng.NextFloat() < skill)
            {
                holds = VideoPokerStrategy.ChooseHolds(session.CurrentHand);
            }
            else
            {
                holds = new bool[5];
                for (int i = 0; i < 5; i++) holds[i] = rng.NextBool(0.5f);
            }
            for (int i = 0; i < 5; i++)
            {
                if (holds[i])
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.HoldActionId(i) });
            }

            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy)
        {
            return 0f;
        }
    }

    /// <summary>
    /// Venue mini-game factory (ARCHITECTURE §5.2): creates sessions and odds models for the wave-1
    /// games (Hi-Lo, Roulette, Slot, Blackjack) and the wave-2 venue games (craps table, wheel,
    /// crash, mines, video poker). Street-only games (ShellGame, HighCard) belong to the WP9 street
    /// factory; null is returned for unsupported kinds and the host must not start a round then.
    /// </summary>
    public class MiniGameFactory : IMiniGameFactory
    {
        public IMiniGameSession CreateSession(GameKind kind, GameDefinitionData definition)
        {
            switch (kind)
            {
                case GameKind.HiLo: return new HiLoSession(definition);
                case GameKind.Roulette: return new RouletteSession(definition);
                case GameKind.Slot: return new SlotSession(definition);
                case GameKind.Blackjack: return new BlackjackSession(definition);
                case GameKind.StreetCraps: return new CrapsTableSession(definition);
                case GameKind.Wheel: return new WheelSession(definition);
                case GameKind.Crash: return new CrashSession(definition);
                case GameKind.Mines: return new MinesSession(definition);
                case GameKind.VideoPoker: return new VideoPokerSession(definition);
                default: return null;
            }
        }

        public IGameOddsModel GetOddsModel(GameKind kind, GameDefinitionData definition)
        {
            switch (kind)
            {
                case GameKind.HiLo: return new HiLoOddsModel(definition);
                case GameKind.Roulette: return new RouletteOddsModel(definition);
                case GameKind.Slot: return new SlotOddsModel(definition);
                case GameKind.Blackjack: return new BlackjackOddsModel(definition);
                case GameKind.StreetCraps: return new CrapsTableOddsModel(definition);
                case GameKind.Wheel: return new WheelOddsModel(definition);
                case GameKind.Crash: return new CrashOddsModel(definition);
                case GameKind.Mines: return new MinesOddsModel(definition);
                case GameKind.VideoPoker: return new VideoPokerOddsModel(definition);
                default: return null;
            }
        }
    }
}
