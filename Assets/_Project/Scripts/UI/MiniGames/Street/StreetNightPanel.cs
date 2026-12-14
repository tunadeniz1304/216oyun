using System;
using UnityEngine;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;

namespace HouseEdge.UI
{
    // Sokak gecesi paneli iskeleti: oyun seçim butonları ve gece sonu düğmesi.
    // Gerçek yerleşim Street sahne kurulumunda yapılır (bkz. PR sahne adımları);
    // bu bileşen yalnızca controller çağrılarını iletir, ekonomi hesaplamaz.
    public class StreetNightPanel : MonoBehaviour
    {
        [SerializeField] private StreetNightController _controller;
        [SerializeField] private int _betAmount = 20;

        public event Action<GameKind, int> GameSelected;

        public StreetNightController Controller
        {
            get { return _controller; }
            set { _controller = value; }
        }

        // kindValue: GameKind enum tamsayısı (Inspector butonlarından int bağlanır).
        public void OnSelectGame(int kindValue)
        {
            if (_controller == null) return;
            var kind = (GameKind)kindValue;
            IMiniGameSession session;
            string reason;
            if (_controller.TryStartSession(kind, _betAmount, out session, out reason))
            {
                if (GameSelected != null) GameSelected(kind, _betAmount);
            }
        }

        public void OnEndNight()
        {
            if (_controller == null) return;
            _controller.CompleteNight();
        }
    }
}
