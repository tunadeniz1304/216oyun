using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Hi-Lo odds model. The bot guesses the more probable side (flipped with probability
    /// 1 - DecisionSkill), cashes out when the running multiplier reaches TargetCashOutMultiplier,
    /// and otherwise continues with probability Aggressiveness per decision.
    /// GetExpectedRtp is the per-first-guess RTP (1 - HE); realised RTP under a multi-step policy
    /// compounds the per-guess edge (tie-house) and is measured by SimulateCustomerRoundPayout.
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
            return variant != null ? MiniGameHelpers.Clamp01(variant.HouseEdge) : 0.05f;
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
                    : MiniGameVariantIds.Blackjack32;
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
                _definition, MiniGameDefaults.Blackjack(), effectiveId, MiniGameVariantIds.Blackjack32);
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
    /// Venue mini-game factory (ARCHITECTURE §5.2): creates WP3 sessions and odds models.
    /// Returns null for unsupported kinds (street games are WP9's factory); the host must not start a round then.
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
                default: return null;
            }
        }
    }
}
