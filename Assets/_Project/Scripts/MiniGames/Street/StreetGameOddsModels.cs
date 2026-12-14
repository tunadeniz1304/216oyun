using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    // Sokak oyunları odds modelleri (§5.4): müşteri Monte Carlo'su oturumu botla sürer.
    // Hi-Lo odds modeli WP3 factory'sine delege edilir (bu dosyada değil).
    public class StreetCrapsOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public GameKind Kind { get { return GameKind.StreetCraps; } }
        public string DefaultRuleVariantId { get { return StreetCrapsSession.VariantSevenHouseWins; } }

        public StreetCrapsOddsModel(GameDefinitionData definition) { _definition = definition; }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            var probe = new StreetCrapsSession(_definition);
            return probe.GetHouseEdgeForVariant(effectiveVariant(ruleVariantId));
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return 1f - GetHouseEdge(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            var session = new StreetCrapsSession(_definition);
            session.StartRound(bet, effectiveVariant(ruleVariantId), targetRtp, rng);
            var action = new MiniGameAction();
            action.ActionId = StreetCrapsSession.ActionRoll;
            action.StringValue = rng.NextBool(0.5f) ? StreetCrapsSession.GuessUnder : StreetCrapsSession.GuessOver;
            MiniGameRoundResult result = session.Act(action);
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy) { return 0f; }

        private string effectiveVariant(string variantId)
        {
            return string.IsNullOrEmpty(variantId) ? DefaultRuleVariantId : variantId;
        }
    }

    public class ShellGameOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public GameKind Kind { get { return GameKind.ShellGame; } }
        public string DefaultRuleVariantId { get { return "fair"; } }

        public ShellGameOddsModel(GameDefinitionData definition) { _definition = definition; }

        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            var probe = new ShellGameSession(_definition);
            probe.StartRound(1, effectiveVariant(ruleVariantId), targetRtp, new ConstantRandom());
            return 1f - probe.ResolveMultiplier() / 3f;
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return 1f - GetHouseEdge(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            var session = new ShellGameSession(_definition);
            session.StartRound(bet, effectiveVariant(ruleVariantId), targetRtp, rng);
            var action = new MiniGameAction();
            action.ActionId = ShellGameSession.ActionPickPrefix + rng.NextInt(0, 3);
            MiniGameRoundResult result = session.Act(action);
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy) { return 0f; }

        private string effectiveVariant(string variantId)
        {
            return string.IsNullOrEmpty(variantId) ? DefaultRuleVariantId : variantId;
        }

        // Kenar hesabı yalnızca Görev tanımını okur; zar atılmaz.
        private sealed class ConstantRandom : IGameRandom
        {
            public int NextInt(int minInclusive, int maxExclusive) { return minInclusive; }
            public float NextFloat() { return 0f; }
            public bool NextBool(float probability) { return false; }
            public void Shuffle<T>(System.Collections.Generic.IList<T> items) { }
        }
    }

    public class HighCardOddsModel : IGameOddsModel
    {
        private readonly GameDefinitionData _definition;

        public GameKind Kind { get { return GameKind.HighCard; } }
        public string DefaultRuleVariantId { get { return "standard"; } }

        public HighCardOddsModel(GameDefinitionData definition) { _definition = definition; }

        // Kenar karttan bağımsız yaklaşık değerdir: gerçek ödeme kart bazlı hesaplanır.
        public float GetHouseEdge(string ruleVariantId, float targetRtp)
        {
            if (_definition != null && _definition.RuleVariants != null)
            {
                string variantId = effectiveVariant(ruleVariantId);
                foreach (RuleVariantData v in _definition.RuleVariants)
                    if (v.Id == variantId) return v.HouseEdge;
            }
            return HighCardSession.DefaultHouseEdge;
        }

        public float GetExpectedRtp(string ruleVariantId, float targetRtp)
        {
            return 1f - GetHouseEdge(ruleVariantId, targetRtp);
        }

        public int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng)
        {
            var session = new HighCardSession(_definition);
            session.StartRound(bet, effectiveVariant(ruleVariantId), targetRtp, rng);
            bool guessHigh = HighCardSession.WinProbability(session.PlayerRank, true)
                           >= HighCardSession.WinProbability(session.PlayerRank, false);
            float skill = policy != null ? policy.DecisionSkill : 0.5f;
            if (rng.NextFloat() > skill)
            {
                guessHigh = rng.NextBool(0.5f);
                if (session.PlayerRank >= 14) guessHigh = false;
                if (session.PlayerRank <= 2) guessHigh = true;
            }
            var action = new MiniGameAction();
            action.ActionId = guessHigh ? HighCardSession.ActionGuessHigh : HighCardSession.ActionGuessLow;
            MiniGameRoundResult result = session.Act(action);
            return result != null ? result.GrossPayout : 0;
        }

        public float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy) { return 0f; }

        private string effectiveVariant(string variantId)
        {
            return string.IsNullOrEmpty(variantId) ? DefaultRuleVariantId : variantId;
        }
    }
}
