using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin slot view skeleton (WP3): forwards spin to the pure session and mirrors the reel symbols.
    /// Reel spin animation and win presentation are WP8's; this component only exposes the results.
    /// </summary>
    public class SlotView : MonoBehaviour
    {
        public SlotSession Session { get; set; }

        /// <summary>Last refreshed reel symbol ids (3 entries after a spin).</summary>
        public IReadOnlyList<string> LastSeenReelSymbolIds { get; private set; } = new List<string>();

        public void Bind(SlotSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenReelSymbolIds = new List<string>(Session.ReelSymbolIds);
        }

        public void OnSpin()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Refresh();
        }
    }
}
