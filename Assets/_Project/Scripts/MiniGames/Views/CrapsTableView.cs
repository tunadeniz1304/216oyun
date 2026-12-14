using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Thin venue craps view skeleton (WP3b): forwards the roll guess to the pure session and mirrors
    /// the dice. Dice animation, table art and bet-chip UI are WP8's scene work.
    /// </summary>
    public class CrapsTableView : MonoBehaviour
    {
        public CrapsTableSession Session { get; set; }

        /// <summary>Last refreshed die values (-1 before the first roll).</summary>
        public int LastSeenDie1 { get; private set; } = -1;

        public int LastSeenDie2 { get; private set; } = -1;

        public int LastSeenSum { get; private set; } = -1;

        public void Bind(CrapsTableSession session)
        {
            Session = session;
            Refresh();
        }

        public virtual void Refresh()
        {
            if (Session == null) return;
            LastSeenDie1 = Session.Die1;
            LastSeenDie2 = Session.Die2;
            LastSeenSum = Session.LastSum;
        }

        public void OnRollUnder()
        {
            Act(CrapsMath.GuessUnder);
        }

        public void OnRollOver()
        {
            Act(CrapsMath.GuessOver);
        }

        protected virtual void Act(string guess)
        {
            if (Session == null || Session.State != MiniGameSessionState.AwaitingAction) return;
            Session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Roll, StringValue = guess });
            Refresh();
        }
    }
}
