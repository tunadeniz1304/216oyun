using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure mines maths (BALANCE §10.6). 5x5 grid, M mines among 25 cells. After k safe reveals the
    /// fair multiplier is C(25,k) / C(25-M,k) = product_{i=0..k-1} (25-i)/(25-M-i); the applied
    /// multiplier is fair * RTP, so the expected return is the RTP for every cash-out point k.
    /// Mine-count options: M = 3 (low), 5 (standard default), 10 (high).
    /// </summary>
    public static class MinesMath
    {
        public const int GridCells = 25;
        public const int DefaultMineCount = 5;

        public static readonly int[] MineCountOptions = { 3, 5, 10 };

        /// <summary>Fair (zero-edge) multiplier after k safe reveals with mineCount mines.</summary>
        public static float FairMultiplier(int mineCount, int revealedCount)
        {
            int m = ClampMineCount(mineCount);
            int k = revealedCount;
            if (k <= 0) return 1f;
            int safe = GridCells - m;
            if (k > safe) k = safe;
            double value = 1.0;
            for (int i = 0; i < k; i++)
                value *= (double)(GridCells - i) / (GridCells - m - i);
            return (float)value;
        }

        /// <summary>Applied multiplier: fair multiplier scaled by the target RTP.</summary>
        public static float AppliedMultiplier(int mineCount, int revealedCount, float targetRtp)
        {
            return FairMultiplier(mineCount, revealedCount) * MiniGameHelpers.Clamp01(targetRtp);
        }

        /// <summary>Probability that k random reveals all avoid the mines: C(25-M,k) / C(25,k).</summary>
        public static float SurvivalProbability(int mineCount, int revealedCount)
        {
            int m = ClampMineCount(mineCount);
            int safe = GridCells - m;
            int k = revealedCount;
            if (k <= 0) return 1f;
            if (k > safe) return 0f;
            double value = 1.0;
            for (int i = 0; i < k; i++)
                value *= (double)(safe - i) / (GridCells - i);
            return (float)value;
        }

        /// <summary>Reuses the slot slider clamp (definition MinRtp/MaxRtp/DefaultRtp).</summary>
        public static float ClampTargetRtp(GameDefinitionData definition, float targetRtp)
        {
            return SlotMath.ClampTargetRtp(definition, targetRtp);
        }

        /// <summary>
        /// Mine count encoded in a rule variant id ("mines_3", "mines_5", "mines_10", or a bare
        /// number). Empty/unknown ids fall back to the standard 5.
        /// </summary>
        public static int MineCountForVariant(string ruleVariantId)
        {
            if (string.IsNullOrEmpty(ruleVariantId)) return DefaultMineCount;
            // Trailing number parse ("mines_3" / "mines_10" / bare "10"); custom counts stay usable.
            int start = ruleVariantId.Length;
            while (start > 0 && char.IsDigit(ruleVariantId[start - 1])) start--;
            if (start < ruleVariantId.Length)
            {
                int parsed;
                if (int.TryParse(ruleVariantId.Substring(start), out parsed))
                    return ClampMineCount(parsed);
            }
            if (ruleVariantId.IndexOf("low", StringComparison.OrdinalIgnoreCase) >= 0) return 3;
            if (ruleVariantId.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0) return 10;
            return DefaultMineCount;
        }

        private static int ClampMineCount(int mineCount)
        {
            if (mineCount < 1) return 1;
            if (mineCount > GridCells - 1) return GridCells - 1;
            return mineCount;
        }
    }

    /// <summary>
    /// Mines session (ARCHITECTURE §5.3): reveal_cell (IntValue 0..24) opens cells one by one,
    /// cashout banks the current applied multiplier. Hitting a mine loses the stake; revealing
    /// every safe cell cashes out automatically.
    /// </summary>
    public class MinesSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private readonly bool[] _isMine = new bool[MinesMath.GridCells];
        private readonly bool[] _revealed = new bool[MinesMath.GridCells];
        private readonly List<int> _mineCells = new List<int>();

        public MinesSession(GameDefinitionData definition = null) : base(GameKind.Mines)
        {
            _definition = definition;
        }

        public int MineCount { get; private set; } = MinesMath.DefaultMineCount;

        public int RevealedCount { get; private set; }

        public int SafeCellCount => MinesMath.GridCells - MineCount;

        /// <summary>Sorted mine cell indices. Exposed for tests and post-round reveals; views must not show it mid-round.</summary>
        public IReadOnlyList<int> MineCells => _mineCells;

        public override float CurrentMultiplier =>
            AppliedMultiplierFor(RevealedCount);

        public IReadOnlyList<bool> RevealedCells => _revealed;

        public bool IsRevealed(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= MinesMath.GridCells)
                throw new ArgumentOutOfRangeException(nameof(cellIndex));
            return _revealed[cellIndex];
        }

        public bool IsMineCell(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= MinesMath.GridCells)
                throw new ArgumentOutOfRangeException(nameof(cellIndex));
            return _isMine[cellIndex];
        }

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.RevealCell, "Reveal Cell"),
                    ActionDef(MiniGameActionIds.CashOut, "Cash Out", enabled: RevealedCount > 0)
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            TargetRtp = MinesMath.ClampTargetRtp(_definition ?? MiniGameDefaults.Mines(), targetRtp);
            MineCount = MinesMath.MineCountForVariant(ruleVariantId);

            for (int i = 0; i < MinesMath.GridCells; i++)
            {
                _isMine[i] = false;
                _revealed[i] = false;
            }
            RevealedCount = 0;

            var cells = new List<int>(MinesMath.GridCells);
            for (int i = 0; i < MinesMath.GridCells; i++) cells.Add(i);
            Rng.Shuffle(cells);
            _mineCells.Clear();
            for (int i = 0; i < MineCount; i++)
            {
                _isMine[cells[i]] = true;
                _mineCells.Add(cells[i]);
            }
            _mineCells.Sort();

            State = MiniGameSessionState.AwaitingAction;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (action.ActionId == MiniGameActionIds.CashOut)
            {
                int gross = MiniGameHelpers.RoundGross(Bet * (double)CurrentMultiplier);
                Resolve(MiniGameOutcome.CashedOut, gross, MiniGameEndReasonCodes.MinesCashOut);
                return;
            }

            int cell = action.IntValue;
            if (cell < 0 || cell >= MinesMath.GridCells)
                throw new ArgumentOutOfRangeException(nameof(action),
                    "reveal_cell IntValue must be in [0, " + MinesMath.GridCells + "), got " + cell + ".");
            if (_revealed[cell])
                throw new InvalidOperationException("Cell " + cell + " is already revealed.");

            if (_isMine[cell])
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.MinesHit);
                return;
            }

            _revealed[cell] = true;
            RevealedCount++;

            if (RevealedCount >= SafeCellCount)
            {
                int gross = MiniGameHelpers.RoundGross(Bet * (double)CurrentMultiplier);
                Resolve(MiniGameOutcome.CashedOut, gross, MiniGameEndReasonCodes.MinesCleared);
            }
        }

        public override int GetCashOutAmount()
        {
            if (State != MiniGameSessionState.AwaitingAction || RevealedCount <= 0) return 0;
            return MiniGameHelpers.RoundGross(Bet * (double)CurrentMultiplier);
        }

        private float AppliedMultiplierFor(int revealedCount)
        {
            return MinesMath.AppliedMultiplier(MineCount, revealedCount, TargetRtp);
        }
    }
}
