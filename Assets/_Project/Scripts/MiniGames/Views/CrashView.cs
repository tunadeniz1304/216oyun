using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin crash ("Rocket") view skeleton (WP3b): mirrors the running multiplier and forwards
    /// cash-out. Cash-out is keyboard-only (D-08): hosts must bind OnCashOut to a keyboard action,
    /// never to mouse/touch input. Rocket animation and multiplier tweening are WP8's scene work;
    /// the host drives Session.Tick every frame and calls Refresh.
    /// </summary>
    public class CrashView : MonoBehaviour
    {
        public CrashSession Session { get; set; }

        /// <summary>Last refreshed running multiplier.</summary>
        public float LastSeenMultiplier { get; private set; } = 1f;

        public void Bind(CrashSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenMultiplier = Session.CurrentMultiplier;
        }

        /// <summary>Keyboard cash-out (D-08). No-op outside the running state.</summary>
        public void OnCashOut()
        {
            if (Session == null || Session.State != MiniGameSessionState.RunningTick) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Refresh();
        }
    }
}
