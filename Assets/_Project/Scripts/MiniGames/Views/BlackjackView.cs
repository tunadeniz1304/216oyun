using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin blackjack view skeleton (WP3): forwards hit/stand/double_down to the pure session and mirrors
    /// hand state. Card art/animation and hole-card presentation are WP8's; while IsDealerHoleHidden is
    /// true the view must render only the dealer up-card (DealerVisibleHand), never the full dealer hand.
    /// </summary>
    public class BlackjackView : MonoBehaviour
    {
        public BlackjackSession Session { get; set; }

        public IReadOnlyList<CardState> LastSeenPlayerHand { get; private set; } = new List<CardState>();

        /// <summary>Dealer cards the player may see right now (up-card only while the hole is hidden).</summary>
        public IReadOnlyList<CardState> LastSeenDealerVisibleHand { get; private set; } = new List<CardState>();

        public bool LastSeenHoleHidden { get; private set; }

        public void Bind(BlackjackSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenPlayerHand = Session.PlayerHand;
            LastSeenHoleHidden = Session.IsDealerHoleHidden;
            LastSeenDealerVisibleHand = LastSeenHoleHidden
                ? new List<CardState> { Session.DealerUpCard }
                : Session.DealerHand;
        }

        public void OnHit()
        {
            Act(MiniGameActionIds.Hit);
        }

        public void OnStand()
        {
            Act(MiniGameActionIds.Stand);
        }

        public void OnDoubleDown()
        {
            Act(MiniGameActionIds.DoubleDown);
        }

        protected virtual void Act(string actionId)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = actionId });
            Refresh();
        }
    }
}
