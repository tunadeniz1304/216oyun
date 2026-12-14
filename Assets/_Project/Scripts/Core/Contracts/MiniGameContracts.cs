using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public struct CardState
    {
        public int Rank;
        public Suit Suit;

        public CardState(int rank, Suit suit)
        {
            Rank = rank;
            Suit = suit;
        }
    }

    [Serializable]
    public class MiniGameAction
    {
        public string ActionId = "";
        public int IntValue = 0;
        public float FloatValue = 0f;
        public string StringValue = "";
    }

    [Serializable]
    public class MiniGameActionDefinition
    {
        public string ActionId = "";
        public string LabelEn = "";
        public bool Enabled = false;
        public bool RequiresKeyboard = false;
    }

    [Serializable]
    public class MiniGameRoundResult
    {
        public GameKind Kind = GameKind.None;
        public int Bet = 0;
        public int GrossPayout = 0;
        public int NetProfit = 0;
        public MiniGameOutcome Outcome = MiniGameOutcome.InProgress;
        public float FinalMultiplier = 0f;
        public string EndReasonCode = "";
    }

    [Serializable]
    public class MiniGamePlayerPolicy
    {
        public float TargetCashOutMultiplier = 2.0f;
        public float Aggressiveness = 0.5f;
        public float DecisionSkill = 0.5f;
    }

    public interface IMiniGameSession
    {
        GameKind Kind { get; }
        MiniGameSessionState State { get; }
        int Bet { get; }
        string RuleVariantId { get; }
        float TargetRtp { get; }
        float CurrentMultiplier { get; }
        MiniGameRoundResult Result { get; }
        void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng);
        IReadOnlyList<MiniGameActionDefinition> AvailableActions { get; }
        MiniGameRoundResult Act(MiniGameAction action);
        void Tick(float deltaSeconds);
        int GetCashOutAmount();
    }

    public interface IGameOddsModel
    {
        GameKind Kind { get; }
        string DefaultRuleVariantId { get; }
        float GetHouseEdge(string ruleVariantId, float targetRtp);
        float GetExpectedRtp(string ruleVariantId, float targetRtp);
        int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng);
        float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy);
    }

    public interface IMiniGameFactory
    {
        IMiniGameSession CreateSession(GameKind kind, GameDefinitionData definition);
        IGameOddsModel GetOddsModel(GameKind kind, GameDefinitionData definition);
    }

    [Serializable]
    public class ReflexChallengeConfig
    {
        public ReflexKind Kind = ReflexKind.TimingBar;
        public float TargetSeconds = 2.0f;
        public float PerfectWindowSeconds = 0.05f;
        public float GoodWindowSeconds = 0.20f;
        public int SequenceLength = 4;
        public float Difficulty = 0.5f;
    }

    [Serializable]
    public class ReflexSubmission
    {
        public float TimingErrorSeconds = 0f;
        public float ReactionSeconds = 0f;
        public string EnteredSequence = "";
    }

    [Serializable]
    public class ReflexResult
    {
        public ReflexGrade Grade = ReflexGrade.Miss;
        public float Quality = 0f;
        public bool IsSuccess = false;
    }

    public interface IReflexChallengeSession
    {
        ReflexKind Kind { get; }
        ReflexResult Result { get; }
        void Start(ReflexChallengeConfig config);
        ReflexResult Submit(ReflexSubmission submission);
    }
}
