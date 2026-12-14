using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin mines view skeleton (WP3b): forwards reveal_cell/cashout to the pure session and mirrors
    /// the reveal count and running multiplier. Grid rendering and reveal animation are WP8's work;
    /// mine positions stay hidden in the session until the round resolves.
    /// </summary>
    public class MinesView : MonoBehaviour
    {
        public MinesSession Session { get; set; }

        /// <summary>Last refreshed number of revealed safe cells.</summary>
        public int LastSeenRevealedCount { get; private set; }

        /// <summary>Last refreshed running (applied) multiplier.</summary>
        public float LastSeenMultiplier { get; private set; } = 1f;

        public void Bind(MinesSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenRevealedCount = Session.RevealedCount;
            LastSeenMultiplier = Session.CurrentMultiplier;
        }

        public void OnRevealCell(int cellIndex)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = cellIndex });
            Refresh();
        }

        public void OnCashOut()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Refresh();
        }
    }
}
