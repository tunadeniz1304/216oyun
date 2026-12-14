using HouseEdge.Core;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// GameSession.ToastRequested metinlerini ekranda gösterir (ARCH §7).
    /// Metinler hazır İngilizcedir; görünüm süre sonunda gizlenir.
    /// </summary>
    public class ToastView : MonoBehaviour
    {
        private TextMeshProUGUI _text;
        private float _hideAt;
        private GameSession _session;

        public void Bind(GameSession session)
        {
            Unsubscribe();
            _session = session;
            Subscribe();
        }

        private void Awake()
        {
            _text = UiLookup.FindText(transform, "ToastText");
            if (_text != null) UiFontRegistry.ApplyBody(_text);
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (gameObject.activeSelf && Time.unscaledTime >= _hideAt)
            {
                gameObject.SetActive(false);
            }
        }

        private bool _subscribed;

        private void Subscribe()
        {
            if (_session == null || _subscribed) return;
            _session.ToastRequested += Show;
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (_session == null || !_subscribed) return;
            _session.ToastRequested -= Show;
            _subscribed = false;
        }

        public void Show(string message)
        {
            UiLookup.SetText(_text, message ?? "");
            gameObject.SetActive(true);
            _hideAt = Time.unscaledTime + 3.5f;
        }
    }
}
