using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// INT-VENUE: gece açık fazında aralıklı oynatılan dünya VFX'leri
    /// (P12 fx_venue_betslip / coin / light_pulse 4x2 sayfaları). Yalnız iki
    /// SpriteRenderer kullanır (bir ışık nabzı + bir jeton); kare sprite'ları
    /// sayfa dokusundan bir kez dilimlenir ve önbelleğe alınır. Gece kapalıyken
    /// veya bileşen devre dışıyken tamamen gizlenir; performans/okunabilirlik
    /// için ölçek, alfa ve aralıklar VenueNightFxPlanner'da sınırlıdır.
    /// </summary>
    public class VenueNightFx : MonoBehaviour
    {
        [SerializeField] private Sprite betslipSheet;
        [SerializeField] private Sprite coinSheet;
        [SerializeField] private Sprite lightPulseSheet;
        [SerializeField] private bool enableFx = true;

        private sealed class FxRunner
        {
            public bool Pulse;
            public SpriteRenderer Renderer;
            public bool Playing;
            public float Elapsed;
            public float Duration;
            public float Timer;
            public int Sequence;
            public int Cycle;
            public VenueNightFxKind ActiveKind;
        }

        private readonly Dictionary<VenueNightFxKind, Sprite[]> _frames = new Dictionary<VenueNightFxKind, Sprite[]>();
        private readonly List<Sprite> _createdSprites = new List<Sprite>();
        private FxRunner _pulse;
        private FxRunner _token;
        private GameSession _session;
        private bool _initialized;
        private bool _wasNightOpen;
        private int _nightNumber = -1;
        private VenueTier _tier = VenueTier.Street;

        private void Awake()
        {
            BuildRunners();
            BuildFrameCache();
        }

        private void OnEnable()
        {
            _session = GameSession.Instance;
            if (_session != null) _session.StateChanged += OnStateChanged;
            _wasNightOpen = false;
        }

        private void OnDisable()
        {
            if (_session != null) _session.StateChanged -= OnStateChanged;
            HideAll();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _createdSprites.Count; i++)
            {
                if (_createdSprites[i] != null) Destroy(_createdSprites[i]);
            }
            _createdSprites.Clear();
            _frames.Clear();
        }

        private void OnStateChanged()
        {
            // Gece fazı Update'te okunur; durum değişiminde ek iş yok.
        }

        private void Update()
        {
            if (!enableFx)
            {
                if (_wasNightOpen) HideAll();
                _wasNightOpen = false;
                return;
            }
            GameSession session = GameSession.Instance;
            GameState state = session != null ? session.State : null;
            bool nightOpen = state != null && state.CurrentMode == NightMode.Venue && state.CurrentPhase == NightPhase.Open;
            if (!nightOpen)
            {
                if (_wasNightOpen) HideAll();
                _wasNightOpen = false;
                return;
            }
            if (!_initialized || _pulse == null || _token == null)
            {
                _initialized = true;
                BuildRunners();
                BuildFrameCache();
            }
            int night = state.NightNumber <= 0 ? 1 : state.NightNumber;
            VenueTier tier = ResolveTier(state);
            if (!_wasNightOpen || night != _nightNumber || tier != _tier)
            {
                _wasNightOpen = true;
                _nightNumber = night;
                _tier = tier;
                ResetRunner(_pulse, VenueNightFxPlanner.FirstDelay(true, night));
                ResetRunner(_token, VenueNightFxPlanner.FirstDelay(false, night));
            }
            float dt = Time.deltaTime;
            UpdateRunner(_pulse, dt);
            UpdateRunner(_token, dt);
        }

        private void ResetRunner(FxRunner runner, float delay)
        {
            if (runner == null) return;
            runner.Playing = false;
            runner.Elapsed = 0f;
            runner.Cycle = 0;
            runner.Sequence = 0;
            runner.Timer = Mathf.Max(0f, delay);
            if (runner.Renderer != null) runner.Renderer.enabled = false;
        }

        private void UpdateRunner(FxRunner runner, float dt)
        {
            if (runner == null || runner.Renderer == null) return;
            if (runner.Playing)
            {
                runner.Elapsed += dt;
                float duration = Mathf.Max(0.05f, runner.Duration);
                if (runner.Elapsed >= duration)
                {
                    runner.Playing = false;
                    runner.Renderer.enabled = false;
                    runner.Timer = VenueNightFxPlanner.NextInterval(runner.Pulse, _nightNumber, runner.Sequence++);
                    return;
                }
                int frame = VenueNightFxPlanner.FrameIndexAt(runner.Elapsed, duration);
                Sprite[] frames;
                if (_frames.TryGetValue(runner.ActiveKind, out frames) && frames != null && frames.Length > 0)
                {
                    runner.Renderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
                }
                // Son %15'te yumuşak sönüm: okuyucuyu rahatsız etmeden kaybolur.
                float progress = runner.Elapsed / duration;
                float baseAlpha = runner.Pulse ? VenueNightFxPlanner.PulseAlpha : VenueNightFxPlanner.TokenAlpha;
                float fade = progress > 0.85f ? Mathf.Clamp01((1f - progress) / 0.15f) : 1f;
                Color c = runner.Renderer.color;
                c.a = baseAlpha * fade;
                runner.Renderer.color = c;
                return;
            }
            runner.Timer -= dt;
            if (runner.Timer > 0f) return;
            StartCycle(runner);
        }

        private void StartCycle(FxRunner runner)
        {
            List<VenueNightFxPlacement> placements =
                VenueNightFxPlanner.BuildCyclePlacements(_tier, _nightNumber, runner.Cycle++);
            VenueNightFxPlacement placement = default(VenueNightFxPlacement);
            bool found = false;
            for (int i = 0; i < placements.Count; i++)
            {
                bool isPulse = placements[i].Kind == VenueNightFxKind.LightPulse;
                if (isPulse == runner.Pulse)
                {
                    placement = placements[i];
                    found = true;
                    break;
                }
            }
            if (!found) return;
            Sprite[] frames;
            if (!_frames.TryGetValue(placement.Kind, out frames) || frames == null || frames.Length == 0)
            {
                runner.Timer = VenueNightFxPlanner.NextInterval(runner.Pulse, _nightNumber, runner.Sequence++);
                return;
            }
            runner.ActiveKind = placement.Kind;
            runner.Duration = runner.Pulse ? VenueNightFxPlanner.PulseDuration : VenueNightFxPlanner.TokenDuration;
            runner.Elapsed = 0f;
            runner.Playing = true;
            runner.Renderer.sprite = frames[0];
            runner.Renderer.enabled = true;
            runner.Renderer.sortingLayerName = "Default";
            runner.Renderer.sortingOrder = placement.SortingOrder;
            runner.Renderer.color = new Color(1f, 1f, 1f, placement.Alpha);
            Transform t = runner.Renderer.transform;
            t.position = new Vector3(placement.WorldX, placement.WorldY, 0f);
            float scale = placement.Scale > 0f ? placement.Scale : 1f;
            t.localScale = new Vector3(scale, scale, 1f);
        }

        private void HideAll()
        {
            if (_pulse != null) HideRunner(_pulse);
            if (_token != null) HideRunner(_token);
        }

        private static void HideRunner(FxRunner runner)
        {
            if (runner == null) return;
            runner.Playing = false;
            if (runner.Renderer != null)
            {
                runner.Renderer.enabled = false;
            }
        }

        private VenueTier ResolveTier(GameState state)
        {
            VenueInstanceState venue = state != null ? RelocationCalculator.FindActiveVenue(state) : null;
            if (venue == null) return VenueTier.Tier1;
            return VenueLayoutDefaults.NormalizeTier(venue.Tier);
        }

        private void BuildRunners()
        {
            if (_pulse == null)
            {
                _pulse = CreateRunner("NightFx_LightPulse", true);
            }
            if (_token == null)
            {
                _token = CreateRunner("NightFx_Token", false);
            }
        }

        private FxRunner CreateRunner(string name, bool pulse)
        {
            Transform existing = transform.Find(name);
            GameObject obj;
            if (existing != null)
            {
                obj = existing.gameObject;
            }
            else
            {
                obj = new GameObject(name);
                obj.transform.SetParent(transform, false);
            }
            SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = obj.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            renderer.sortingLayerName = "Default";
            return new FxRunner
            {
                Pulse = pulse,
                Renderer = renderer,
                Playing = false
            };
        }

        private void BuildFrameCache()
        {
            if (_frames.Count > 0) return;
            CacheSheet(VenueNightFxKind.Betslip, betslipSheet);
            CacheSheet(VenueNightFxKind.Coin, coinSheet);
            CacheSheet(VenueNightFxKind.LightPulse, lightPulseSheet);
        }

        private void CacheSheet(VenueNightFxKind kind, Sprite sheet)
        {
            if (sheet == null || sheet.texture == null) return;
            var frames = new Sprite[VenueNightFxPlanner.FrameCount];
            for (int i = 0; i < VenueNightFxPlanner.FrameCount; i++)
            {
                int x, y, w, h;
                if (!VenueNightFxPlanner.TryGetFrameRect(i, out x, out y, out w, out h)) continue;
                Sprite frame = Sprite.Create(sheet.texture, new Rect(x, y, w, h),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                frame.name = kind + "_" + i;
                frames[i] = frame;
                _createdSprites.Add(frame);
            }
            _frames[kind] = frames;
        }
    }
}
