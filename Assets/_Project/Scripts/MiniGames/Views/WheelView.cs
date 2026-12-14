using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin wheel view skeleton (WP3b): forwards spin to the pure session and mirrors the landed
    /// slice. Wheel rotation animation and slice highlights are WP8's scene work.
    /// </summary>
    public class WheelView : MonoBehaviour
    {
        public WheelSession Session { get; set; }

        /// <summary>Last refreshed slice index (-1 before the first spin).</summary>
        public int LastSeenSliceIndex { get; private set; } = -1;

        /// <summary>Last refreshed slice payout multiplier.</summary>
        public float LastSeenMultiplier { get; private set; }

        public void Bind(WheelSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenSliceIndex = Session.LastSliceIndex;
            LastSeenMultiplier = Session.LastMultiplier;
        }

        public void OnSpin()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Refresh();
        }
    }
}
