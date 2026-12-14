using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.WP9
{
    // Kuyruktan önceden belirlenmiş değerleri döner; biterse varsayılanlara düşer.
    // NextInt kuyruktaki değeri olduğu gibi verir (testler son zar/rütbeyi yazar).
    public sealed class StubGameRandom : IGameRandom
    {
        private readonly Queue<int> _ints = new Queue<int>();
        private readonly Queue<float> _floats = new Queue<float>();

        public void EnqueueInts(params int[] values)
        {
            foreach (int v in values) _ints.Enqueue(v);
        }

        public void EnqueueFloats(params float[] values)
        {
            foreach (float v in values) _floats.Enqueue(v);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return _ints.Count > 0 ? _ints.Dequeue() : minInclusive;
        }

        public float NextFloat()
        {
            return _floats.Count > 0 ? _floats.Dequeue() : 0.999f;
        }

        public bool NextBool(float probability)
        {
            return NextFloat() < probability;
        }

        public void Shuffle<T>(IList<T> items) { }
    }

    // Monte Carlo benzeri dağılım testleri için tohumlu LCG tabanlı rastgele.
    public sealed class LcgGameRandom : IGameRandom
    {
        private uint _state;

        public LcgGameRandom(uint seed) { _state = seed == 0 ? 1u : seed; }

        private uint NextRaw()
        {
            _state = _state * 1664525u + 1013904223u;
            return _state;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            int range = maxExclusive - minInclusive;
            if (range <= 0) return minInclusive;
            // LCG'nin alt bitleri kısa döngülüdür; üst bitleri kullanmak zar dağılımını düzeltir.
            uint value = NextRaw() >> 8;
            return minInclusive + (int)(value % (uint)range);
        }

        public float NextFloat()
        {
            return (NextRaw() >> 8) / 16777216f;
        }

        public bool NextBool(float probability)
        {
            return NextFloat() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }

    // WP3 Hi-Lo çekirdeği hazır olmadan sarmalayıcıyı sınamak için sahte oturum.
    public sealed class FakeHiLoSession : IMiniGameSession
    {
        public GameKind Kind { get { return GameKind.HiLo; } }
        public MiniGameSessionState State { get; private set; }
        public int Bet { get; private set; }
        public string RuleVariantId { get; private set; }
        public float TargetRtp { get; private set; }
        public float CurrentMultiplier { get; private set; }
        public MiniGameRoundResult Result { get; private set; }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            Bet = bet;
            RuleVariantId = ruleVariantId;
            TargetRtp = targetRtp;
            Result = null;
            State = MiniGameSessionState.AwaitingAction;
        }

        public IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                var def = new MiniGameActionDefinition();
                def.ActionId = "guess_high";
                def.LabelEn = "Higher";
                def.Enabled = State == MiniGameSessionState.AwaitingAction;
                return new List<MiniGameActionDefinition> { def };
            }
        }

        public MiniGameRoundResult Act(MiniGameAction action)
        {
            var result = new MiniGameRoundResult();
            result.Kind = Kind;
            result.Bet = Bet;
            result.GrossPayout = Bet;
            result.NetProfit = 0;
            result.Outcome = MiniGameOutcome.Pushed;
            Result = result;
            State = MiniGameSessionState.Resolved;
            return result;
        }

        public void Tick(float deltaSeconds) { }
        public int GetCashOutAmount() { return 0; }
    }

    public sealed class FakeHiLoFactory : IMiniGameFactory
    {
        public IMiniGameSession CreateSession(GameKind kind, GameDefinitionData definition)
        {
            return new FakeHiLoSession();
        }

        public IGameOddsModel GetOddsModel(GameKind kind, GameDefinitionData definition)
        {
            return null;
        }
    }
}
