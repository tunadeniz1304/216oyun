using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Mekân üzerindeki küçük tema seti rozeti ("Neon Club set 3/5"). Plan
    /// panelinden ayrı, mekânın üstünde duran tek satırlık overlay'dir; veri
    /// BuildMetricsCalculator.GetBestThemeProgress'ten gelir. Tema dekoru yoksa gizlenir.
    /// </summary>
    public class ThemeSetBadgeView : MonoBehaviour
    {
        private GameSession _session;
        private TextMeshProUGUI _badgeText;
        private Transform _badgeRoot;

        public bool IsVisible { get; private set; }
        public string LastBadgeText { get; private set; }

        private void Awake()
        {
            _badgeRoot = UiLookup.FindChild(transform, "BadgeRoot");
            _badgeText = UiLookup.FindText(transform, "BadgeText");
            UiFontRegistry.ApplyBody(_badgeText);
            if (_session == null) _session = GameSession.Instance;
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_session != null)
            {
                _session.StateChanged -= Refresh;
                _session.StateChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (_session != null) _session.StateChanged -= Refresh;
            IsVisible = false;
        }

        public void Refresh()
        {
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;
            if (state == null) { HideBadge(); return; }

            VenueInstanceState venue = RelocationCalculator.FindActiveVenue(state);
            ThemeSetProgress progress = venue != null
                ? BuildMetricsCalculator.GetBestThemeProgress(venue, GameBootstrap.SnapshotOf(_session))
                : null;
            if (progress == null || progress.DecorCount <= 0) { HideBadge(); return; }

            string text = FormatBadge(progress);
            LastBadgeText = text;
            UiLookup.SetText(_badgeText, text);
            // Rozet kökü aktif kalır (StateChanged aboneliği sürsün); iç kabuk gizlenir.
            if (_badgeRoot != null && !ReferenceEquals(_badgeRoot, transform) && !_badgeRoot.gameObject.activeSelf)
                _badgeRoot.gameObject.SetActive(true);
            IsVisible = true;
        }

        private void HideBadge()
        {
            LastBadgeText = "";
            IsVisible = false;
            UiLookup.SetText(_badgeText, "");
            if (_badgeRoot != null && !ReferenceEquals(_badgeRoot, transform) && _badgeRoot.gameObject.activeSelf)
                _badgeRoot.gameObject.SetActive(false);
        }

        /// <summary>"Neon Club set 3/5" ya da set açıksa "Neon Club set bonus! 5/5".</summary>
        public static string FormatBadge(ThemeSetProgress progress)
        {
            if (progress == null || progress.Theme == ThemeKind.None) return "";
            string name = string.IsNullOrEmpty(progress.ThemeNameEn)
                ? BuildMetricsCalculator.GetThemeDisplayName(progress.Theme)
                : progress.ThemeNameEn;
            string suffix = progress.IsActive ? " set bonus! " : " set ";
            return name + suffix + progress.DecorCount + "/" + progress.RequiredCount;
        }
    }
}
