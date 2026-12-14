using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Venue sahnesindeki VenueBackground sprite'ını aktif mekân basamağına göre
    /// seçer (bgd_tier1_*, bgd_tier2_*, bgd_tier3_*). Yalnız sprite seçimine dokunur;
    /// yerleştirme/kalabalık HA ve UX-C katmanlarındadır.
    /// </summary>
    public class VenueBackgroundView : MonoBehaviour
    {
        [SerializeField] private Sprite tier1Ruined;
        [SerializeField] private Sprite tier1Renovated;
        [SerializeField] private Sprite tier2Worn;
        [SerializeField] private Sprite tier2Renovated;
        [SerializeField] private Sprite tier3Luxury;
        [SerializeField] private Sprite themeCoffeehouse;
        [SerializeField] private Sprite themeNeonClub;
        [SerializeField] private Sprite themeRetroLasVegas;
        [SerializeField] private Sprite themePalaceLuxury;
        [SerializeField] private SpriteRenderer targetRenderer;

        private GameSession _session;

        public string CurrentSpriteKey { get; private set; }

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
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
        }

        public void Refresh()
        {
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;
            VenueInstanceState venue = state != null ? RelocationCalculator.FindActiveVenue(state) : null;
            if (venue == null) return;

            string key = VenueBackgroundKeys.GetSpriteKey(venue.Tier, VenueBackgroundKeys.HasCompletedRenovation(venue));
            // Aktif tema seti (boya tamam + gerekli dekor) varsa tema duvarı arka planı basamağın yerini alır.
            ThemeSetProgress theme = _session != null && _session.Catalog != null
                ? BuildMetricsCalculator.GetBestThemeProgress(venue, _session.Catalog)
                : null;
            if (theme != null && theme.IsActive)
            {
                string themeKey = VenueBackgroundKeys.GetThemeSpriteKey(theme.Theme);
                if (themeKey != null && PickSprite(themeKey) != null) key = themeKey;
            }
            CurrentSpriteKey = key;
            Sprite sprite = PickSprite(key);
            if (sprite != null && targetRenderer != null) targetRenderer.sprite = sprite;
        }

        public Sprite PickSprite(string spriteKey)
        {
            switch (spriteKey)
            {
                case VenueBackgroundKeys.Tier1Renovated: return tier1Renovated != null ? tier1Renovated : tier1Ruined;
                case VenueBackgroundKeys.Tier2Worn: return tier2Worn;
                case VenueBackgroundKeys.Tier2Renovated: return tier2Renovated != null ? tier2Renovated : tier2Worn;
                case VenueBackgroundKeys.Tier3Luxury: return tier3Luxury;
                case VenueBackgroundKeys.ThemeCoffeehouse: return themeCoffeehouse;
                case VenueBackgroundKeys.ThemeNeonClub: return themeNeonClub;
                case VenueBackgroundKeys.ThemeRetroLasVegas: return themeRetroLasVegas;
                case VenueBackgroundKeys.ThemePalaceLuxury: return themePalaceLuxury;
                default: return tier1Ruined;
            }
        }
    }
}
