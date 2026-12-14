using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin Hi-Lo view skeleton (WP3). Holds the pure session and mirrors its readable state for the
    /// UI/host layer. No input handling beyond forwarding button-style calls: scene buttons, card art
    /// and text binding are WP8's, and any timing/cheat interaction must be keyboard-only (D-08, WP9 view).
    /// </summary>
    public class HiLoView : MonoBehaviour
    {
        /// <summary>Session this view displays. Hosts assign it either directly or through Bind.</summary>
        public HiLoSession Session { get; set; }

        /// <summary>Last refreshed shown-card rank (1 = Ace low ... 13 = King).</summary>
        public int LastSeenCardRank { get; private set; }

        /// <summary>Last refreshed pot multiplier.</summary>
        public float LastSeenMultiplier { get; private set; }

        public void Bind(HiLoSession session)
        {
            Session = session;
            Refresh();
        }

        /// <summary>Pulls the current session state into view fields. Call after every Act.</summary>
        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenCardRank = Session.CurrentCard.Rank;
            LastSeenMultiplier = Session.CurrentMultiplier;
        }

        public void OnGuessHigh()
        {
            Act(MiniGameActionIds.GuessHigh);
        }

        public void OnGuessLow()
        {
            Act(MiniGameActionIds.GuessLow);
        }

        public void OnCashOut()
        {
            Act(MiniGameActionIds.CashOut);
        }

        protected virtual void Act(string actionId)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = actionId });
            Refresh();
        }
    }
}
