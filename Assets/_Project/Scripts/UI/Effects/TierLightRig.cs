using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HouseEdge.UI
{
    /// <summary>Atmosfer bağlamı: sokak soğuk mavi/gri, basamaklar sıcak ampul / mor neon / altın-kırmızı.</summary>
    public enum AtmosphereSceneKind
    {
        Street = 0,
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3
    }

    /// <summary>ItemCatalog kategorisine göre eşya üzerine konan nokta ışığı türü.</summary>
    public enum VenueFixtureLightKind
    {
        None = 0,
        Chandelier = 1,
        Neon = 2,
        WarmBulb = 3,
        BarGlow = 4,
        StageGlow = 5,
        MachineGlow = 6,
        TableGlow = 7
    }

    /// <summary>Basamağa/bağlama göre global + nokta ışığı profili (saf veri).</summary>
    public struct TierLightProfile
    {
        public AtmosphereSceneKind Kind;
        public string Label;
        public Color GlobalColor;
        public float GlobalIntensity;
        public Color PointColor;
        public Color AccentColor;
        public Color DustColor;
        public float PointIntensity;
        public float PointOuterRadius;
        public float PointInnerRadius;
        public float Falloff;
        public float GlowDiameter;
        public float GlowAlpha;
        public float FlickerAmplitude;
        public float FlickerSpeed;
        public bool NeonBurstFlicker;
        public int AmbientLightCount;
        public int DustCount;
        public float GlobalTransitionSeconds;
    }

    /// <summary>Eşya/oda bağlamından türetilen nokta ışığı adayı (saf veri).</summary>
    public struct FixtureLightCandidate
    {
        public int Index;
        public string ItemId;
        public VenueFixtureLightKind Kind;
        public float WorldX;
        public float WorldY;
    }

    /// <summary>
    /// RP-5 ışık paleti ve saf karar fonksiyonları: basamak → global/nokta ışığı eşlemesi,
    /// ItemCatalog kategorisi → eşya ışığı sınıflandırması, ışık bütçesi seçimi ve
    /// diorama sınırlarına göre oransal ampul/neon/aplik ankrajları.
    /// </summary>
    public static class TierLightPalette
    {
        public const int MaxPointLights = 12;
        public const int HardLightBudget = 24; // global + nokta ışıkları (Light2D) toplamı
        public const int AdditiveBlendStyleIndex = 1;
        // FIX-7 (r8): mekân ışığı ölçülü. Ankraj dolgu ışıkları global ışığın yanında
        // yalnızca hafif sıcaklık verir (düşük yoğunluk, geniş yarıçap, glow yok);
        // eşya/ampul havuzları küçük yarıçap + düşük alfalı glow ile sınırlı kalır.
        public const float AmbientIntensityFactor = 0.40f;
        public const float AmbientRadiusScale = 1.35f;
        public const float AmbientFlickerScale = 0.5f;
        public const float FixtureGlowVerticalScale = 0.72f;
        // Glow sprite'ı zemin karosunun üstünde, duvar/eşya/karakterlerin ALTINDA
        // çizilir: ışık havuzu zeminde kalır, nesnelerin üstüne sarı bulut binmez.
        public const int FloorGlowSortingOrder = VenueSorting.FloorOrder + 100;

        // BUG-R7-10 / VP7-08: sokak lambası ışık profili — sıcak sarı havuz (zemin
        // #F6D58A), düşük yoğunluk ve ince halo; beyaza klip yok, diorama detayı görünür.
        private static readonly TierLightProfile StreetProfile = new TierLightProfile
        {
            Kind = AtmosphereSceneKind.Street,
            Label = "Street",
            GlobalColor = Rgb(0xBFD2F2),
            GlobalIntensity = 0.82f,
            PointColor = Rgb(0xF6D58A),
            AccentColor = Rgb(0xF6D58A),
            DustColor = Rgb(0xBFD4F2),
            PointIntensity = 0.65f,
            PointOuterRadius = 4.2f,
            PointInnerRadius = 0.8f,
            Falloff = 0.55f,
            GlowDiameter = 2.4f,
            GlowAlpha = 0.16f,
            FlickerAmplitude = 0.05f,
            FlickerSpeed = 1f,
            NeonBurstFlicker = false,
            AmbientLightCount = 1,
            DustCount = 0,
            GlobalTransitionSeconds = 1.2f
        };

        private static readonly TierLightProfile Tier1Profile = new TierLightProfile
        {
            Kind = AtmosphereSceneKind.Tier1,
            Label = "Tier1",
            // Sıcak ama nötr global çarpan: diorama kendi renklerini korur.
            GlobalColor = Rgb(0xFFF2DE),
            GlobalIntensity = 0.92f,
            PointColor = Rgb(0xFFC45C),
            AccentColor = Rgb(0xFDD67B),
            DustColor = Rgb(0xFDD67B),
            PointIntensity = 0.34f,
            PointOuterRadius = 2.4f,
            PointInnerRadius = 0.4f,
            Falloff = 0.65f,
            GlowDiameter = 1.35f,
            GlowAlpha = 0.10f,
            FlickerAmplitude = 0.05f,
            FlickerSpeed = 1f,
            NeonBurstFlicker = false,
            AmbientLightCount = 3,
            DustCount = 12,
            GlobalTransitionSeconds = 1.2f
        };

        private static readonly TierLightProfile Tier2Profile = new TierLightProfile
        {
            Kind = AtmosphereSceneKind.Tier2,
            Label = "Tier2",
            GlobalColor = Rgb(0xE2D4FF),
            GlobalIntensity = 0.86f,
            PointColor = Rgb(0xB563F5),
            AccentColor = Rgb(0xFF5CA8),
            DustColor = Rgb(0xB563F5),
            PointIntensity = 0.34f,
            PointOuterRadius = 2.8f,
            PointInnerRadius = 0.4f,
            Falloff = 0.65f,
            GlowDiameter = 1.55f,
            GlowAlpha = 0.11f,
            FlickerAmplitude = 0.02f,
            FlickerSpeed = 1f,
            NeonBurstFlicker = true,
            AmbientLightCount = 4,
            DustCount = 40,
            GlobalTransitionSeconds = 1.2f
        };

        private static readonly TierLightProfile Tier3Profile = new TierLightProfile
        {
            Kind = AtmosphereSceneKind.Tier3,
            Label = "Tier3",
            GlobalColor = Rgb(0xFFEBD2),
            GlobalIntensity = 0.90f,
            PointColor = Rgb(0xFFB84D),
            AccentColor = Rgb(0xFF6B5E),
            DustColor = Rgb(0xFFD27A),
            PointIntensity = 0.34f,
            PointOuterRadius = 2.3f,
            PointInnerRadius = 0.35f,
            Falloff = 0.65f,
            GlowDiameter = 1.4f,
            GlowAlpha = 0.10f,
            FlickerAmplitude = 0.04f,
            FlickerSpeed = 1f,
            NeonBurstFlicker = false,
            AmbientLightCount = 4,
            DustCount = 40,
            GlobalTransitionSeconds = 1.2f
        };

        private static readonly Vector2[] Tier1Anchors =
        {
            new Vector2(0.24f, 0.62f), new Vector2(0.50f, 0.68f),
            new Vector2(0.76f, 0.60f)
        };

        private static readonly Vector2[] Tier2Anchors =
        {
            new Vector2(0.20f, 0.64f), new Vector2(0.48f, 0.70f),
            new Vector2(0.78f, 0.62f), new Vector2(0.34f, 0.36f)
        };

        private static readonly Vector2[] Tier3Anchors =
        {
            new Vector2(0.20f, 0.62f), new Vector2(0.44f, 0.70f),
            new Vector2(0.68f, 0.66f), new Vector2(0.36f, 0.34f)
        };

        private static readonly Vector2[] NoAnchors = new Vector2[0];

        public static TierLightProfile For(AtmosphereSceneKind kind)
        {
            switch (kind)
            {
                case AtmosphereSceneKind.Street: return StreetProfile;
                case AtmosphereSceneKind.Tier2: return Tier2Profile;
                case AtmosphereSceneKind.Tier3: return Tier3Profile;
                default: return Tier1Profile;
            }
        }

        public static AtmosphereSceneKind FromTier(VenueTier tier)
        {
            switch (tier)
            {
                case VenueTier.Tier3: return AtmosphereSceneKind.Tier3;
                case VenueTier.Tier2: return AtmosphereSceneKind.Tier2;
                default: return AtmosphereSceneKind.Tier1;
            }
        }

        /// <summary>
        /// Eşya tanımını (ItemCatalog kategorisi + id + oyun türü) eşya üzeri ışık türüne çevirir:
        /// avize/neon/lamba/bar/sahne/makine/masa. Bilinmeyen eşyalar ışık almaz.
        /// </summary>
        public static VenueFixtureLightKind ClassifyFixture(string itemId, ItemCategory category, GameKind gameKind)
        {
            string id = (itemId ?? string.Empty).ToLowerInvariant();
            if (id.Contains("chandelier")) return VenueFixtureLightKind.Chandelier;
            if (id.Contains("neon")) return VenueFixtureLightKind.Neon;
            if (id.Contains("jukebox")) return VenueFixtureLightKind.Neon;
            if (id.Contains("bar_counter") || id == "bar") return VenueFixtureLightKind.BarGlow;
            if (id.Contains("stage")) return VenueFixtureLightKind.StageGlow;
            if (id.Contains("lamp") || id.Contains("sconce") || id.Contains("bulb") || id.Contains("lantern"))
                return VenueFixtureLightKind.WarmBulb;
            if (id.Contains("slot_machine") || id.Contains("video_poker") || id.Contains("arcade")
                || id.Contains("crash_machine") || id.Contains("mines_machine"))
                return VenueFixtureLightKind.MachineGlow;
            if (category == ItemCategory.Service) return VenueFixtureLightKind.BarGlow;
            if (category == ItemCategory.Game && gameKind != GameKind.None) return VenueFixtureLightKind.TableGlow;
            if (id.Contains("crt_tv")) return VenueFixtureLightKind.MachineGlow;
            return VenueFixtureLightKind.None;
        }

        /// <summary>Eşya ışığı türünün basamağa göre renk/ölçek/flicker stili.</summary>
        public static bool TryGetFixtureStyle(VenueFixtureLightKind kind, AtmosphereSceneKind scene,
            out Color color, out float intensityScale, out float radiusScale, out float glowScale,
            out FlickerMode flickerMode, out float flickerAmplitude)
        {
            TierLightProfile profile = For(scene);
            intensityScale = 1f;
            radiusScale = 1f;
            glowScale = 1f;
            flickerMode = FlickerMode.BulbWarm;
            flickerAmplitude = profile.FlickerAmplitude;
            switch (kind)
            {
                case VenueFixtureLightKind.Chandelier:
                    color = scene == AtmosphereSceneKind.Tier3 ? Rgb(0xFFD27A) : profile.PointColor;
                    intensityScale = 1.15f;
                    radiusScale = 1.05f;
                    glowScale = 1.1f;
                    flickerMode = FlickerMode.SconceGlow;
                    flickerAmplitude = 0.03f;
                    return true;
                case VenueFixtureLightKind.Neon:
                    color = scene == AtmosphereSceneKind.Tier2 ? Rgb(0xB563F5) : profile.AccentColor;
                    intensityScale = 0.85f;
                    radiusScale = 1.0f;
                    glowScale = 1.05f;
                    flickerMode = FlickerMode.NeonBurst;
                    flickerAmplitude = 0.02f;
                    return true;
                case VenueFixtureLightKind.WarmBulb:
                    color = scene == AtmosphereSceneKind.Tier2 ? Rgb(0xFFD08A) : Rgb(0xFFC85C);
                    intensityScale = 0.9f;
                    radiusScale = 1.0f;
                    glowScale = 0.9f;
                    flickerMode = FlickerMode.BulbWarm;
                    flickerAmplitude = 0.06f;
                    return true;
                case VenueFixtureLightKind.BarGlow:
                    color = Rgb(0xFFB067);
                    intensityScale = 0.75f;
                    radiusScale = 0.82f;
                    glowScale = 0.95f;
                    flickerMode = FlickerMode.SconceGlow;
                    flickerAmplitude = 0.04f;
                    return true;
                case VenueFixtureLightKind.StageGlow:
                    color = scene == AtmosphereSceneKind.Tier2 ? Rgb(0xFF6B8E)
                        : scene == AtmosphereSceneKind.Tier3 ? Rgb(0xFFB84D) : Rgb(0xFFC85C);
                    intensityScale = 0.95f;
                    radiusScale = 1.0f;
                    glowScale = 1.05f;
                    flickerMode = FlickerMode.SconceGlow;
                    flickerAmplitude = 0.05f;
                    return true;
                case VenueFixtureLightKind.MachineGlow:
                    color = scene == AtmosphereSceneKind.Tier2 ? Rgb(0xFF7AD9) : Rgb(0xFFD27A);
                    intensityScale = 0.65f;
                    radiusScale = 0.62f;
                    glowScale = 0.7f;
                    flickerMode = scene == AtmosphereSceneKind.Tier2 ? FlickerMode.NeonBurst : FlickerMode.BulbWarm;
                    flickerAmplitude = 0.04f;
                    return true;
                case VenueFixtureLightKind.TableGlow:
                    color = scene == AtmosphereSceneKind.Tier2 ? Rgb(0xC79BFF)
                        : scene == AtmosphereSceneKind.Tier3 ? Rgb(0xFFCF8A) : Rgb(0xFFD9A0);
                    intensityScale = 0.5f;
                    radiusScale = 0.66f;
                    glowScale = 0.7f;
                    flickerMode = FlickerMode.SconceGlow;
                    flickerAmplitude = 0.03f;
                    return true;
                default:
                    color = profile.PointColor;
                    return false;
            }
        }

        /// <summary>
        /// FP-5: eşya ışığı için atmosfer eğrisini seçer. Neon tabela ve renkli sahne/neon
        /// kaynakları yavaş nabız + seyrek kısa titreme (NeonPulse); masa üstü sıcak ışık
        /// havuzları çok hafif nefes (TableBreath); diğerleri mevcut titremesini korur.
        /// </summary>
        public static FlickerMode SelectAmbientFlickerMode(VenueFixtureLightKind kind,
            AtmosphereSceneKind scene, FlickerMode fallback)
        {
            switch (kind)
            {
                case VenueFixtureLightKind.Neon:
                    return FlickerMode.NeonPulse;
                case VenueFixtureLightKind.StageGlow:
                    return FlickerMode.NeonPulse;
                case VenueFixtureLightKind.MachineGlow:
                    return scene == AtmosphereSceneKind.Tier2 ? FlickerMode.NeonPulse : fallback;
                case VenueFixtureLightKind.TableGlow:
                    return FlickerMode.TableBreath;
                default:
                    return fallback;
            }
        }

        /// <summary>Basamağın sabit ankrajları (diorama sınırına göre 0..1 oran).</summary>
        public static Vector2[] AmbientAnchors(AtmosphereSceneKind kind)
        {
            switch (kind)
            {
                case AtmosphereSceneKind.Tier1: return Tier1Anchors;
                case AtmosphereSceneKind.Tier2: return Tier2Anchors;
                case AtmosphereSceneKind.Tier3: return Tier3Anchors;
                default: return NoAnchors;
            }
        }

        private static int Priority(VenueFixtureLightKind kind)
        {
            switch (kind)
            {
                case VenueFixtureLightKind.Chandelier: return 1;
                case VenueFixtureLightKind.Neon: return 2;
                case VenueFixtureLightKind.WarmBulb: return 3;
                case VenueFixtureLightKind.BarGlow: return 4;
                case VenueFixtureLightKind.StageGlow: return 5;
                case VenueFixtureLightKind.MachineGlow: return 6;
                case VenueFixtureLightKind.TableGlow: return 7;
                default: return 99;
            }
        }

        /// <summary>
        /// Nokta ışığı bütçesine göre eşya adaylarını deterministik seçer
        /// (öncelik: avize &gt; neon &gt; ampul &gt; bar &gt; sahne &gt; makine &gt; masa; eşitlikte üst/sol).
        /// </summary>
        public static List<FixtureLightCandidate> SelectFixtureLights(IList<FixtureLightCandidate> candidates, int maxSlots)
        {
            var selected = new List<FixtureLightCandidate>();
            int budget = Math.Min(Math.Max(0, maxSlots), MaxPointLights);
            if (candidates == null || budget == 0) return selected;
            var filtered = new List<FixtureLightCandidate>();
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Kind != VenueFixtureLightKind.None) filtered.Add(candidates[i]);
            }
            filtered.Sort(delegate (FixtureLightCandidate a, FixtureLightCandidate b)
            {
                int pa = Priority(a.Kind);
                int pb = Priority(b.Kind);
                if (pa != pb) return pa.CompareTo(pb);
                int y = b.WorldY.CompareTo(a.WorldY);
                if (y != 0) return y;
                int x = a.WorldX.CompareTo(b.WorldX);
                if (x != 0) return x;
                return a.Index.CompareTo(b.Index);
            });
            for (int i = 0; i < filtered.Count && selected.Count < budget; i++) selected.Add(filtered[i]);
            return selected;
        }

        /// <summary>Global + nokta ışığı sayısı sert bütçeyi aşar mı? (plan doğrulaması)</summary>
        public static bool WithinLightBudget(int globalLightCount, int pointLightCount)
        {
            return globalLightCount >= 0 && pointLightCount >= 0
                && globalLightCount + pointLightCount <= HardLightBudget;
        }

        private static Color Rgb(int hex)
        {
            return new Color(((hex >> 16) & 0xFF) / 255f, ((hex >> 8) & 0xFF) / 255f, (hex & 0xFF) / 255f, 1f);
        }
    }

    /// <summary>
    /// Sahne başına atmosfer ışığı ("Global Light 2D" kökünde yaşar; Core bu kökü her
    /// Rebuild'de silip yeniden kurar). Global Light2D + basamağa göre nokta ışıklarını
    /// çalışma anında yerleştirilmiş eşya/oda görünümlerine ve ItemCatalog kategorisine
    /// göre kurar; RP-1'in çok odalı yerleşimi ve kamera değişikliği sonrası sabit dünya
    /// koordinatı kullanmaz. Sokakta lamba ışığı kamera görüntü alanının oranlarına
    /// çapalanır. Toplam Light2D sayısı TierLightPalette.HardLightBudget (24) altında kalır.
    /// </summary>
    public class TierLightRig : MonoBehaviour
    {
        private const string RoomsRootName = "RoomsRoot";
        private const string ItemsRootName = "ItemsRoot";

        // Sokak lambası altındaki yumuşak sıcak havuz (ek elips glow): düşük alfa,
        // geniş yayılım; merkezde beyaz klip oluşturmaz (BUG-R7-10 / VP7-08).
        public const float StreetLampPoolDiameter = 4.4f;
        public const float StreetLampPoolVerticalScale = 0.42f;
        public const float StreetLampPoolAlpha = 0.10f;
        public static readonly Color StreetLampPoolColor = new Color(1f, 0.86f, 0.55f, 1f);
        public static readonly Vector2 StreetLampViewport = new Vector2(0.582f, 0.432f);
        public static readonly Vector2 StreetLampPoolViewport = new Vector2(0.563f, 0.286f);

        [SerializeField] private Light2D globalLight;
        [SerializeField] private AtmosphereSceneKind sceneKind = AtmosphereSceneKind.Tier1;
        [SerializeField] private Sprite glowSprite;
        [SerializeField] private Sprite dustSprite;
        [SerializeField] private Material litSpriteMaterial;
        [SerializeField] private bool enableDust = true;
        [SerializeField] private int maxPointLights = 8;
        [SerializeField] private float layoutRefreshSeconds = 0.5f;

        private TierLightProfile _profile;
        private AtmosphereSceneKind _activeKind;
        private VenueTier _lastTier = (VenueTier)(-1);
        private bool _initialized;
        private bool _streetBuilt;
        private bool _layoutDirty = true;
        private float _layoutTimer;
        private int _layoutSignature;

        private Transform _lightsRoot;
        private readonly List<GameObject> _spawnedLights = new List<GameObject>();
        private SpriteRenderer _streetPoolGlow;
        private ParticleSystem _dust;
        private ParticleSystemRenderer _dustRenderer;
        private AmbientHaze _ambientHaze;

        private GameSession _session;
        private BuildManager _buildManager;
        private Camera _camera;

        private Material _unlitMaterial;
        private Material _litMaterial;
        private Material _particleMaterial;
        private Texture2D _runtimeSpriteTexture;

        // Global renk/yoğunluk yumuşak geçişi (tier değişiminde 1.2 sn).
        private Color _globalFromColor = Color.white;
        private Color _globalToColor = Color.white;
        private float _globalFromIntensity = 1f;
        private float _globalToIntensity = 1f;
        private float _globalBlend = 1f;
        private float _globalDuration = 1.2f;

        private float _litRefreshTimer;
        private readonly List<SpriteRenderer> _litScratch = new List<SpriteRenderer>();

        public AtmosphereSceneKind ActiveProfileKind { get { return _activeKind; } }
        public int SpawnedPointLightCount { get { return _spawnedLights.Count; } }
        public Material LitSpriteMaterial { get { return _litMaterial; } }

        private void Awake()
        {
            if (globalLight == null) globalLight = GetComponent<Light2D>();
            _lightsRoot = new GameObject("AtmosphereLights").transform;
            _lightsRoot.SetParent(transform, false);
            EnsureMaterials();
        }

        private void OnEnable()
        {
            _session = GameSession.Instance;
            if (_session != null) _session.StateChanged += OnStateChanged;
        }

        private void Start()
        {
            ResolveSession();
            RefreshLitMaterialCache();
        }

        private void OnDisable()
        {
            if (_session != null) _session.StateChanged -= OnStateChanged;
        }

        private void OnDestroy()
        {
            if (_unlitMaterial != null) Destroy(_unlitMaterial);
            // The serialized material belongs to the project. Only the fallback is ours.
            if (_litMaterial != null && _litMaterial != litSpriteMaterial) Destroy(_litMaterial);
            if (_particleMaterial != null) Destroy(_particleMaterial);
            if (_runtimeSpriteTexture != null) Destroy(_runtimeSpriteTexture);
        }

        private void OnStateChanged()
        {
            _layoutDirty = true;
        }

        private void Update()
        {
            if (!_initialized)
            {
                ResolveSession();
                if (sceneKind == AtmosphereSceneKind.Street)
                {
                    ApplyProfileImmediate(TierLightPalette.For(AtmosphereSceneKind.Street));
                    BuildStreetLamp();
                    _initialized = true;
                }
                else if (GameSession.Instance != null && GameSession.Instance.State != null)
                {
                    VenueTier tier = ResolveTier();
                    if (tier != _lastTier)
                    {
                        _lastTier = tier;
                        AtmosphereSceneKind kind = TierLightPalette.FromTier(tier);
                        ApplyProfileImmediate(TierLightPalette.For(kind));
                        RebuildVenueLayout();
                        _layoutSignature = ComputeLayoutSignature(tier);
                        _layoutTimer = 0f;
                        _initialized = true;
                    }
                }
                if (!_initialized) return;
            }

            if (sceneKind == AtmosphereSceneKind.Street)
            {
                FollowStreetCamera();
                return;
            }

            if (_globalBlend < 1f)
            {
                _globalBlend = Mathf.Min(1f, _globalBlend + Time.deltaTime / Mathf.Max(0.01f, _globalDuration));
                float eased = _globalBlend * _globalBlend * (3f - 2f * _globalBlend);
                if (globalLight != null)
                {
                    globalLight.color = Color.Lerp(_globalFromColor, _globalToColor, eased);
                    globalLight.intensity = Mathf.Lerp(_globalFromIntensity, _globalToIntensity, eased);
                }
            }

            VenueTier currentTier = ResolveTier();
            if (currentTier != _lastTier)
            {
                _lastTier = currentTier;
                ApplyTierWithTransition(TierLightPalette.FromTier(currentTier));
                _layoutDirty = true;
                _layoutSignature = ComputeLayoutSignature(currentTier);
                RebuildVenueLayout();
                _layoutTimer = 0f;
            }

            _layoutTimer += Time.unscaledDeltaTime;
            if (_layoutTimer >= Mathf.Max(0.1f, layoutRefreshSeconds))
            {
                _layoutTimer = 0f;
                int signature = ComputeLayoutSignature(currentTier);
                if (signature != _layoutSignature) _layoutDirty = true;
                if (_layoutDirty)
                {
                    _layoutSignature = signature;
                    RebuildVenueLayout();
                }
            }

            _litRefreshTimer += Time.unscaledDeltaTime;
            if (_litRefreshTimer >= 0.4f)
            {
                _litRefreshTimer = 0f;
                RefreshLitMaterials();
            }

            UpdateAmbientHaze();
        }

        // ---------------------------------------------------------------- profil

        private void ApplyProfileImmediate(TierLightProfile profile)
        {
            _profile = profile;
            _activeKind = profile.Kind;
            if (globalLight != null)
            {
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.color = profile.GlobalColor;
                globalLight.intensity = profile.GlobalIntensity;
            }
            _globalFromColor = profile.GlobalColor;
            _globalToColor = profile.GlobalColor;
            _globalFromIntensity = profile.GlobalIntensity;
            _globalToIntensity = profile.GlobalIntensity;
            _globalBlend = 1f;
            _layoutDirty = true;
        }

        private void ApplyTierWithTransition(AtmosphereSceneKind kind)
        {
            TierLightProfile next = TierLightPalette.For(kind);
            if (globalLight != null)
            {
                _globalFromColor = globalLight.color;
                _globalFromIntensity = globalLight.intensity;
            }
            else
            {
                _globalFromColor = _profile.GlobalColor;
                _globalFromIntensity = _profile.GlobalIntensity;
            }
            _globalToColor = next.GlobalColor;
            _globalToIntensity = next.GlobalIntensity;
            _globalBlend = 0f;
            _globalDuration = Mathf.Max(0.01f, next.GlobalTransitionSeconds);
            _profile = next;
            _activeKind = next.Kind;
        }

        private VenueTier ResolveTier()
        {
            GameSession session = GameSession.Instance;
            VenueInstanceState venue = null;
            if (session != null && session.State != null)
                venue = RelocationCalculator.FindActiveVenue(session.State);
            if (venue == null && _buildManager != null) venue = _buildManager.ActiveVenue;
            VenueTier tier = venue != null ? venue.Tier : VenueTier.Tier1;
            if (tier == VenueTier.Street) tier = VenueTier.Tier1; // mekân sahnesi en az 1. basamak
            return tier;
        }

        private void ResolveSession()
        {
            GameSession session = GameSession.Instance;
            if (session != _session)
            {
                if (_session != null) _session.StateChanged -= OnStateChanged;
                _session = session;
                if (isActiveAndEnabled && _session != null) _session.StateChanged += OnStateChanged;
            }
            if (_buildManager == null)
                _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            if (_camera == null) _camera = Camera.main;
        }

        private void EnsureMaterials()
        {
            if (_unlitMaterial == null)
            {
                Shader unlit = Shader.Find("Sprites/Default");
                if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (unlit != null) _unlitMaterial = new Material(unlit);
            }
            if (_litMaterial == null && litSpriteMaterial != null) _litMaterial = litSpriteMaterial;
            if (_litMaterial == null)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
                if (lit != null) _litMaterial = new Material(lit);
            }
        }

        // ---------------------------------------------------------------- mekân yerleşimi

        private void RebuildVenueLayout()
        {
            _layoutDirty = false;
            if (_profile.Kind == AtmosphereSceneKind.Street) return;
            ClearSpawnedLights();

            int budget = Mathf.Clamp(maxPointLights, 0, TierLightPalette.MaxPointLights);
            if (budget <= 0) return;

            Bounds bounds;
            bool hasDiorama = TryComputeDioramaBounds(out bounds);
            if (!hasDiorama) bounds = FallbackViewBounds();

            var candidates = new List<FixtureLightCandidate>();
            CollectFixtureCandidates(candidates);

            List<FixtureLightCandidate> selected = TierLightPalette.SelectFixtureLights(candidates, budget);
            int slot = 0;
            float seedBase = 0.37f;
            for (int i = 0; i < selected.Count && slot < budget; i++)
            {
                FixtureLightCandidate candidate = selected[i];
                Color color;
                float intensityScale, radiusScale, glowScale, flickerAmplitude;
                FlickerMode flickerMode;
                if (!TierLightPalette.TryGetFixtureStyle(candidate.Kind, _profile.Kind, out color,
                    out intensityScale, out radiusScale, out glowScale, out flickerMode, out flickerAmplitude)) continue;
                float inner = _profile.PointInnerRadius * radiusScale;
                float outer = _profile.PointOuterRadius * radiusScale;
                FlickerMode ambientMode = TierLightPalette.SelectAmbientFlickerMode(candidate.Kind, _profile.Kind, flickerMode);
                CreatePointLight(slot, new Vector3(candidate.WorldX, candidate.WorldY, 0f), color,
                    _profile.PointIntensity * intensityScale, inner, outer, _profile.Falloff,
                    _profile.GlowDiameter * glowScale, _profile.GlowAlpha, ambientMode, flickerAmplitude,
                    _profile.FlickerSpeed, seedBase + slot * 1.37f);
                slot++;
            }

            Vector2[] anchors = TierLightPalette.AmbientAnchors(_profile.Kind);
            int ambientWanted = Mathf.Min(_profile.AmbientLightCount, anchors.Length);
            // Eşya ışıkları varsa kalan boşluklar kadar; hiç yoksa profilin tüm ankrajları.
            int ambientSlots = slot == 0 ? Mathf.Min(ambientWanted, budget) : Mathf.Min(ambientWanted, budget - slot);
            for (int i = 0; i < ambientSlots; i++)
            {
                Vector2 anchor = anchors[i];
                float x = bounds.min.x + bounds.size.x * anchor.x;
                float y = bounds.min.y + bounds.size.y * anchor.y;
                // FIX-7: ankraj ışıkları görünür bir lamba değil, düşük yoğunluklu
                // dolgu ışığıdır; glow sprite'ı çizmez (sarı bulut yığılması olmaz).
                CreatePointLight(slot, new Vector3(x, y, 0f), _profile.PointColor,
                    _profile.PointIntensity * TierLightPalette.AmbientIntensityFactor,
                    _profile.PointInnerRadius,
                    _profile.PointOuterRadius * TierLightPalette.AmbientRadiusScale,
                    _profile.Falloff, 0f, 0f,
                    _profile.NeonBurstFlicker ? FlickerMode.NeonBurst : FlickerMode.BulbWarm,
                    _profile.FlickerAmplitude * TierLightPalette.AmbientFlickerScale,
                    _profile.FlickerSpeed, seedBase + slot * 1.37f);
                slot++;
            }

            ConfigureDust(bounds);
            ConfigureAmbientHaze(bounds);
            RefreshLitMaterials();
        }

        private void ConfigureAmbientHaze(Bounds bounds)
        {
            if (_ambientHaze == null)
            {
                var hazeObj = new GameObject("AmbientHaze");
                hazeObj.transform.SetParent(transform, false);
                _ambientHaze = hazeObj.AddComponent<AmbientHaze>();
            }
            _ambientHaze.Configure(bounds, _profile.DustColor);
        }

        private void UpdateAmbientHaze()
        {
            if (_ambientHaze == null) return;
            GameSession session = GameSession.Instance;
            GameState state = session != null ? session.State : null;
            bool night = state != null && AmbientHazeMath.IsVenueNightView(state.CurrentMode, state.CurrentPhase);
            _ambientHaze.SetNightActive(night);
        }

        private void ClearSpawnedLights()
        {
            for (int i = 0; i < _spawnedLights.Count; i++)
            {
                if (_spawnedLights[i] != null) Destroy(_spawnedLights[i]);
            }
            _spawnedLights.Clear();
            _streetPoolGlow = null;
        }

        private bool TryComputeDioramaBounds(out Bounds bounds)
        {
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            // Müşteri/personel kökü bilinçli olarak dışarıda: gece boyunca hareket
            // ettikleri için sınır her karede değişir ve ışık yerleşimi zıplardı.
            string[] rootNames = { RoomsRootName, ItemsRootName };
            for (int i = 0; i < rootNames.Length; i++)
            {
                GameObject root = GameObject.Find(rootNames[i]);
                if (root == null) continue;
                SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(false);
                for (int r = 0; r < renderers.Length; r++)
                {
                    SpriteRenderer renderer = renderers[r];
                    if (renderer == null || renderer.sprite == null) continue;
                    if (!any) { bounds = renderer.bounds; any = true; }
                    else bounds.Encapsulate(renderer.bounds);
                }
            }
            ItemPlacementView[] views = FindObjectsByType<ItemPlacementView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                SpriteRenderer renderer = views[i].GetComponent<SpriteRenderer>();
                Bounds b = renderer != null && renderer.sprite != null
                    ? renderer.bounds
                    : new Bounds(views[i].transform.position, Vector3.one * 0.5f);
                if (!any) { bounds = b; any = true; }
                else bounds.Encapsulate(b);
            }
            if (!any) return false;
            // Tek/az eşyada diorama sanılmasın: en az 8×4.5 wu'luk bir alan.
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;
            float width = Mathf.Max(size.x, 8f);
            float height = Mathf.Max(size.y, 4.5f);
            bounds = new Bounds(new Vector3(center.x, center.y, 0f), new Vector3(width, height, 0.1f));
            return true;
        }

        private Bounds FallbackViewBounds()
        {
            Camera cam = _camera != null ? _camera : Camera.main;
            float height = cam != null ? cam.orthographicSize * 2f : 10f;
            float width = height * (cam != null ? Mathf.Max(0.1f, cam.aspect) : 16f / 9f);
            Vector3 center = Vector3.zero;
            GameObject itemsRoot = GameObject.Find(ItemsRootName);
            if (itemsRoot != null) center = itemsRoot.transform.position;
            else
            {
                GameObject roomsRoot = GameObject.Find(RoomsRootName);
                if (roomsRoot != null) center = roomsRoot.transform.position;
            }
            center.z = 0f;
            return new Bounds(center, new Vector3(width * 0.62f, height * 0.6f, 0.1f));
        }

        private void CollectFixtureCandidates(List<FixtureLightCandidate> candidates)
        {
            GameSession session = GameSession.Instance;
            if (session == null || session.State == null) return;
            IContentCatalog catalog = GameBootstrap.SnapshotOf(session);
            if (catalog == null) return;
            VenueInstanceState venue = null;
            if (_buildManager != null) venue = _buildManager.ActiveVenue;
            if (venue == null) venue = RelocationCalculator.FindActiveVenue(session.State);
            var placementsById = new Dictionary<string, ItemPlacementState>();
            var orderedPlacements = new List<ItemPlacementState>();
            if (venue != null && venue.Rooms != null)
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        ItemPlacementState placement = room.Placements[p];
                        if (placement == null || string.IsNullOrEmpty(placement.PlacementId)) continue;
                        placementsById[placement.PlacementId] = placement;
                        orderedPlacements.Add(placement);
                    }
                }
            }

            Vector3 itemsOrigin = Vector3.zero;
            GameObject itemsRoot = GameObject.Find(ItemsRootName);
            if (itemsRoot != null) itemsOrigin = itemsRoot.transform.position;

            var matched = new HashSet<string>();
            ItemPlacementView[] views = FindObjectsByType<ItemPlacementView>(FindObjectsInactive.Exclude);
            int index = 0;
            for (int i = 0; i < views.Length; i++)
            {
                ItemPlacementView view = views[i];
                if (view == null) continue;
                string placementId = view.PlacementId ?? "";
                ItemPlacementState placement = null;
                bool hasPlacement = !string.IsNullOrEmpty(placementId) && placementsById.TryGetValue(placementId, out placement);
                if (hasPlacement) matched.Add(placementId);
                string defId = hasPlacement ? placement.ItemDefinitionId : ParseItemIdFromName(view.gameObject.name);
                if (string.IsNullOrEmpty(defId)) continue;
                ItemDefinitionData data;
                if (!catalog.TryGetItem(defId, out data)) continue;
                VenueFixtureLightKind kind = TierLightPalette.ClassifyFixture(defId, data.Category, data.GameKind);
                if (kind == VenueFixtureLightKind.None) continue;
                Vector3 position = view.transform.position;
                SpriteRenderer renderer = view.GetComponent<SpriteRenderer>();
                if (renderer != null && renderer.sprite != null) position = renderer.bounds.center;
                candidates.Add(new FixtureLightCandidate
                {
                    Index = index++,
                    ItemId = defId,
                    Kind = kind,
                    WorldX = position.x,
                    WorldY = position.y + 0.15f
                });
            }

            // Yerleşim verisi olup görünümü henüz oluşmamış eşyalar (RP-1 görünüm adlarını
            // değiştirse bile) ışık konumunu ızgara matematiğinden alır.
            for (int i = 0; i < orderedPlacements.Count; i++)
            {
                ItemPlacementState placement = orderedPlacements[i];
                if (matched.Contains(placement.PlacementId)) continue;
                ItemDefinitionData data;
                if (!catalog.TryGetItem(placement.ItemDefinitionId, out data)) continue;
                VenueFixtureLightKind kind = TierLightPalette.ClassifyFixture(placement.ItemDefinitionId, data.Category, data.GameKind);
                if (kind == VenueFixtureLightKind.None) continue;
                IsoWorldPosition center = IsometricGridMath.FootprintCenterToWorld(
                    placement.GridX, placement.GridY, placement.WidthCells, placement.HeightCells);
                candidates.Add(new FixtureLightCandidate
                {
                    Index = index++,
                    ItemId = placement.ItemDefinitionId,
                    Kind = kind,
                    WorldX = itemsOrigin.x + center.X,
                    WorldY = itemsOrigin.y + center.Y + 0.25f
                });
            }
        }

        private static string ParseItemIdFromName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return "";
            const string prefix = "Item_";
            if (!objectName.StartsWith(prefix, StringComparison.Ordinal)) return "";
            string rest = objectName.Substring(prefix.Length);
            int split = rest.LastIndexOf('_');
            if (split <= 0) return rest;
            return rest.Substring(0, split);
        }

        private int ComputeLayoutSignature(VenueTier tier)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (int)tier;
                Bounds bounds;
                if (TryComputeDioramaBounds(out bounds))
                {
                    hash = hash * 31 + Mathf.RoundToInt(bounds.center.x * 10f);
                    hash = hash * 31 + Mathf.RoundToInt(bounds.center.y * 10f);
                    hash = hash * 31 + Mathf.RoundToInt(bounds.size.x * 10f);
                    hash = hash * 31 + Mathf.RoundToInt(bounds.size.y * 10f);
                }
                var candidates = new List<FixtureLightCandidate>();
                CollectFixtureCandidates(candidates);
                for (int i = 0; i < candidates.Count; i++)
                {
                    FixtureLightCandidate c = candidates[i];
                    hash = hash * 31 + (int)c.Kind;
                    hash = hash * 31 + Mathf.RoundToInt(c.WorldX * 10f);
                    hash = hash * 31 + Mathf.RoundToInt(c.WorldY * 10f);
                }
                return hash;
            }
        }

        private void CreatePointLight(int slot, Vector3 worldPosition, Color color, float intensity,
            float innerRadius, float outerRadius, float falloff, float glowDiameter, float glowAlpha,
            FlickerMode flickerMode, float flickerAmplitude, float flickerSpeed, float seed)
        {
            var lightObj = new GameObject("FixtureLight_" + slot.ToString("00", CultureInfo.InvariantCulture));
            lightObj.transform.SetParent(_lightsRoot, false);
            lightObj.transform.position = new Vector3(worldPosition.x, worldPosition.y, -0.05f);
            Light2D light = lightObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = Mathf.Max(0f, intensity);
            light.pointLightInnerRadius = Mathf.Max(0f, innerRadius);
            light.pointLightOuterRadius = Mathf.Max(innerRadius + 0.01f, outerRadius);
            light.pointLightInnerAngle = 360f;
            light.pointLightOuterAngle = 360f;
            light.falloffIntensity = Mathf.Clamp01(falloff);
            light.blendStyleIndex = TierLightPalette.AdditiveBlendStyleIndex;
            light.shadowsEnabled = false;

            SpriteRenderer glow = glowDiameter > 0f && glowAlpha > 0f
                ? CreateGlow(lightObj.transform, color, glowDiameter, glowAlpha, TierLightPalette.FixtureGlowVerticalScale)
                : null;
            LightFlicker flicker = lightObj.AddComponent<LightFlicker>();
            flicker.Configure(light, glow, flickerMode, flickerAmplitude, flickerSpeed, seed, color, intensity, glowAlpha);
            _spawnedLights.Add(lightObj);
        }

        private SpriteRenderer CreateGlow(Transform parent, Color color, float diameter, float alpha, float verticalScale)
        {
            if (glowSprite == null) return null;
            var glowObj = new GameObject("Glow");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, 0f, 0.01f);
            SpriteRenderer glow = glowObj.AddComponent<SpriteRenderer>();
            glow.sprite = glowSprite;
            glow.sortingLayerName = "Default";
            // FIX-7: ışık havuzu zeminin üstünde, duvar/eşya/karakterlerin altında.
            glow.sortingOrder = TierLightPalette.FloorGlowSortingOrder;
            if (_unlitMaterial != null) glow.sharedMaterial = _unlitMaterial;
            glow.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
            float natural = Mathf.Max(0.01f, glowSprite.bounds.size.x);
            float scale = diameter / natural;
            glowObj.transform.localScale = new Vector3(scale, scale * verticalScale, 1f);
            return glow;
        }

        private void ConfigureDust(Bounds bounds)
        {
            if (!enableDust) return;
            int count = Mathf.Min(_profile.DustCount, 40);
            if (_dust == null)
            {
                var dustObj = new GameObject("AtmosphereDust");
                dustObj.transform.SetParent(transform, false);
                _dust = dustObj.AddComponent<ParticleSystem>();
                _dustRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
            }
            _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _dust.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);
            ParticleSystem.MainModule main = _dust.main;
            main.loop = true;
            main.playOnAwake = false;
            main.useUnscaledTime = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(1, count);
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            Color dust = _profile.DustColor;
            dust.a = 0.35f;
            main.startColor = dust;
            main.gravityModifier = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ParticleSystem.EmissionModule emission = _dust.emission;
            emission.enabled = count > 0;
            emission.rateOverTime = count / 7.5f;

            ParticleSystem.ShapeModule shape = _dust.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Mathf.Max(2f, bounds.size.x * 0.8f), Mathf.Max(1.5f, bounds.size.y * 0.6f), 0.1f);
            shape.randomDirectionAmount = 1f;

            ParticleSystem.ColorOverLifetimeModule fade = _dust.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);

            if (_dustRenderer != null)
            {
                _dustRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                _dustRenderer.sortingLayerName = "Default";
                _dustRenderer.sortingOrder = VenueSorting.ClampBelowUi(3900);
                Material particleMaterial = EnsureParticleMaterial();
                if (particleMaterial != null) _dustRenderer.sharedMaterial = particleMaterial;
            }
            if (count > 0) _dust.Play(true);
        }

        private Material EnsureParticleMaterial()
        {
            if (_unlitMaterial == null) return null;
            Texture2D tex = ResolveParticleTexture();
            if (tex == null) return _unlitMaterial;
            if (_particleMaterial == null) _particleMaterial = new Material(_unlitMaterial);
            if (_particleMaterial.mainTexture != tex) _particleMaterial.mainTexture = tex;
            return _particleMaterial;
        }

        private Texture2D ResolveParticleTexture()
        {
            if (dustSprite != null && dustSprite.texture != null) return dustSprite.texture;
            if (glowSprite != null && glowSprite.texture != null) return glowSprite.texture;
            if (_runtimeSpriteTexture == null) _runtimeSpriteTexture = BuildSoftCircleTexture(32);
            return _runtimeSpriteTexture;
        }

        internal static Texture2D BuildSoftCircleTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d >= 1f ? 0f : (1f - d) * (1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            return texture;
        }

        // ---------------------------------------------------------------- sokak

        private void BuildStreetLamp()
        {
            if (_streetBuilt) return;
            _streetBuilt = true;
            ClearSpawnedLights();
            Camera cam = _camera != null ? _camera : Camera.main;
            _camera = cam;
            // Işık konumu kamera görüntü alanı oranından gelir (bgd_street_corner lambası).
            Vector3 lampPosition = ViewportToWorld(StreetLampViewport);
            CreatePointLight(0, lampPosition, _profile.PointColor,
                _profile.PointIntensity, _profile.PointInnerRadius, _profile.PointOuterRadius,
                _profile.Falloff, _profile.GlowDiameter, _profile.GlowAlpha,
                FlickerMode.BulbWarm, _profile.FlickerAmplitude, _profile.FlickerSpeed, 0.71f);

            // Lambanın altındaki sıcak ışık havuzu (yumuşak elips), düşük alfa.
            SpriteRenderer pool = CreateGlow(_lightsRoot, StreetLampPoolColor,
                StreetLampPoolDiameter, StreetLampPoolAlpha, StreetLampPoolVerticalScale);
            if (pool != null)
            {
                var poolRoot = new GameObject("StreetLampPool");
                poolRoot.transform.SetParent(_lightsRoot, false);
                pool.transform.SetParent(poolRoot.transform, true);
                _streetPoolGlow = pool;
            }
        }

        private void FollowStreetCamera()
        {
            Camera cam = _camera != null ? _camera : (_camera = Camera.main);
            if (cam == null) return;
            if (_spawnedLights.Count > 0 && _spawnedLights[0] != null)
            {
                Vector3 lamp = ViewportToWorld(StreetLampViewport);
                _spawnedLights[0].transform.position = new Vector3(lamp.x, lamp.y, -0.05f);
            }
            if (_streetPoolGlow != null)
            {
                Vector3 pool = ViewportToWorld(StreetLampPoolViewport);
                _streetPoolGlow.transform.position = new Vector3(pool.x, pool.y, 0.02f);
                float natural = Mathf.Max(0.01f, _streetPoolGlow.sprite != null
                    ? _streetPoolGlow.sprite.bounds.size.x : 2.56f);
                float scale = StreetLampPoolDiameter / natural;
                _streetPoolGlow.transform.localScale = new Vector3(scale, scale * StreetLampPoolVerticalScale, 1f);
            }
        }

        private Vector3 ViewportToWorld(Vector2 viewport)
        {
            Camera cam = _camera != null ? _camera : Camera.main;
            if (cam == null) return Vector3.zero;
            float depth = Mathf.Abs(cam.transform.position.z);
            Vector3 world = cam.ViewportToWorldPoint(new Vector3(viewport.x, viewport.y, depth));
            world.z = 0f;
            return world;
        }

        // ---------------------------------------------------------------- Sprite-Lit

        private void RefreshLitMaterialCache()
        {
            _litScratch.Clear();
            ItemPlacementView[] items = FindObjectsByType<ItemPlacementView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                SpriteRenderer r = items[i].GetComponent<SpriteRenderer>();
                if (r != null) _litScratch.Add(r);
                SpriteRenderer[] children = items[i].GetComponentsInChildren<SpriteRenderer>(true);
                for (int c = 0; c < children.Length; c++) _litScratch.Add(children[c]);
            }
            CustomerView[] customers = FindObjectsByType<CustomerView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < customers.Length; i++)
            {
                if (customers[i] == null) continue;
                SpriteRenderer r = customers[i].GetComponent<SpriteRenderer>();
                if (r != null) _litScratch.Add(r);
            }
            StaffView[] staff = FindObjectsByType<StaffView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < staff.Length; i++)
            {
                if (staff[i] == null) continue;
                SpriteRenderer r = staff[i].GetComponent<SpriteRenderer>();
                if (r != null) _litScratch.Add(r);
            }
        }

        private void RefreshLitMaterials()
        {
            if (_litMaterial == null) return;
            RefreshLitMaterialCache();
            for (int i = 0; i < _litScratch.Count; i++)
            {
                SpriteRenderer renderer = _litScratch[i];
                if (renderer == null) continue;
                if (renderer.sharedMaterial != _litMaterial) renderer.sharedMaterial = _litMaterial;
            }
        }
    }
}
