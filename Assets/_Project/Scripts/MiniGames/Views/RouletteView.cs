using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin roulette view skeleton (WP3): forwards place_bet/spin to the pure session and mirrors the
    /// last pocket. Wheel animation, bet-chip UI and pocket highlights are WP8's scene work.
    /// Bet codes follow RouletteMath.NormalizeBetType (red/black/even/odd/low/high/dozen1..3/straight:&lt;n&gt;).
    /// </summary>
    public class RouletteView : MonoBehaviour
    {
        public RouletteSession Session { get; set; }

        /// <summary>Last refreshed pocket label ("0".."36", "00"), "" before the first spin.</summary>
        public string LastSeenPocketLabel { get; private set; } = "";

        public void Bind(RouletteSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenPocketLabel = Session.LastPocketLabel;
        }

        public void OnPlaceBet(string betType)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = betType });
            Refresh();
        }

        public void OnSpin()
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Refresh();
        }
    }
}
