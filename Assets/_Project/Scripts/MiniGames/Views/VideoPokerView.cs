using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin video poker view skeleton (WP3b): forwards deal/hold/draw to the pure session and mirrors
    /// the hand and hold toggles. Card art, hold-button highlights and win presentation are WP8's.
    /// </summary>
    public class VideoPokerView : MonoBehaviour
    {
        public VideoPokerSession Session { get; set; }

        /// <summary>Last refreshed hand copy (empty before deal).</summary>
        public IReadOnlyList<CardState> LastSeenHand { get; private set; } = new List<CardState>();

        /// <summary>Last refreshed hold toggles.</summary>
        public IReadOnlyList<bool> LastSeenHeld { get; private set; } = new bool[5];

        public void Bind(VideoPokerSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenHand = new List<CardState>(Session.CurrentHand);
            LastSeenHeld = new List<bool>(Session.HeldCards);
        }

        public void OnDeal()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            Refresh();
        }

        public void OnToggleHold(int index)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.HoldActionId(index) });
            Refresh();
        }

        public void OnDraw()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            Refresh();
        }
    }
}
