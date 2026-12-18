using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// B8 para akışı: jeton uçuşunun saf eğri/zamanlama matematiği. UnityEngine
    /// çağırmaz (yalnızca Vector2 veri tipi); EditMode testlerinde doğrudan doğrulanır.
    /// </summary>
    public static class CoinFlyMath
    {
        public const int MinCoins = 4;
        public const int MaxCoins = 10;
        public const float MinFlightDuration = 0.5f;
        public const float MaxFlightDuration = 0.8f;
        public const float StaggerSeconds = 0.045f;
        public const float ArcHeightRatio = 0.26f;
        public const float ArcMinHeight = 36f;
        public const float ArcMaxHeight = 220f;
        /// <summary>Reduce Motion açıkken yay genliği çarpanı (≥%80 azalma).</summary>
        public const float ReduceMotionArcScale = 0.2f;
        public const float CoinSize = 26f;
        public const float StartJitterX = 12f;
        public const float StartJitterY = 8f;

        /// <summary>Kazanç tutarına göre 4–10 jeton (≥$500 → 10).</summary>
        public static int CoinCountFor(int amount)
        {
            if (amount <= 0) return 0;
            if (amount >= 500) return MaxCoins;
            int count = MinCoins + (int)Math.Round((amount / 500.0) * (MaxCoins - MinCoins));
            if (count < MinCoins) count = MinCoins;
            if (count > MaxCoins) count = MaxCoins;
            return count;
        }

        /// <summary>Her jetonun uçuşu 0.5–0.8 sn aralığında kalır.</summary>
        public static float FlightDurationFor(int index, int count)
        {
            if (count <= 1) return MaxFlightDuration;
            float u = Mathf.Clamp01(index / (float)(count - 1));
            return Mathf.Lerp(MaxFlightDuration, MinFlightDuration, u);
        }

        /// <summary>Sıralı başlangıç gecikmesi (sn).</summary>
        public static float StaggerDelay(int index)
        {
            return Mathf.Max(0, index) * StaggerSeconds;
        }

        /// <summary>Son jetonun hedefe vardığı toplam süre (sn).</summary>
        public static float TotalFlightDuration(int count)
        {
            if (count <= 0) return 0f;
            return StaggerDelay(count - 1) + FlightDurationFor(count - 1, count);
        }

        public static float ArcHeightFor(Vector2 from, Vector2 to, int index)
        {
            float distance = Vector2.Distance(from, to);
            float height = Mathf.Clamp(distance * ArcHeightRatio, ArcMinHeight, ArcMaxHeight);
            float variation = 0.82f + 0.36f * ((index * 37 % 11) / 10f);
            return height * variation;
        }

        public static Vector2 StartJitter(int index)
        {
            float x = (((index * 37) % 21) - 10) / 10f * StartJitterX;
            float y = (((index * 53) % 17) - 8) / 8f * StartJitterY;
            return new Vector2(x, y);
        }

        /// <summary>
        /// İki nokta arasında tepe noktası yukarı doğru yay olan quadratic Bezier.
        /// Reduce Motion açıkken yay genliği %20'ye düşer (≥%80 azalma).
        /// </summary>
        public static Vector2 ArcPoint(Vector2 from, Vector2 to, float progress01, float arcHeight, bool reduceMotion)
        {
            float t = progress01 <= 0f ? 0f : progress01 >= 1f ? 1f : progress01;
            Vector2 delta = to - from;
            float length = delta.magnitude;
            Vector2 normal = length > 0.0001f
                ? new Vector2(-delta.y / length, delta.x / length)
                : Vector2.up;
            // Ekran yukarısı +Y: normalin dikey bileşenini yukarı çevir.
            if (normal.y < 0f) normal = -normal;
            float scale = reduceMotion ? ReduceMotionArcScale : 1f;
            Vector2 control = (from + to) * 0.5f + normal * (arcHeight * scale);
            float u = 1f - t;
            return u * u * from + 2f * u * t * control + t * t * to;
        }

        public static float ScaleAt(float progress01, bool reduceMotion)
        {
            float t = progress01 <= 0f ? 0f : progress01 >= 1f ? 1f : progress01;
            float scale;
            if (t < 0.25f)
            {
                float k = t / 0.25f;
                scale = Mathf.Lerp(0.72f, 1.10f, 1f - (1f - k) * (1f - k));
            }
            else
            {
                float k = (t - 0.25f) / 0.75f;
                scale = Mathf.Lerp(1.10f, 0.92f, k);
            }
            if (reduceMotion) scale = Mathf.Lerp(1f, scale, ReduceMotionArcScale);
            return scale;
        }

        public static float AlphaAt(float progress01)
        {
            float t = progress01 <= 0f ? 0f : progress01 >= 1f ? 1f : progress01;
            if (t >= 1f) return 0f;
            float fadeIn = Mathf.Clamp01(t / 0.1f);
            float fadeOut = Mathf.Clamp01((1f - t) / 0.18f);
            return Mathf.Min(fadeIn, fadeOut);
        }
    }

    /// <summary>
    /// B8 para akışı: verilen ekran konumundan HUD nakit ikonuna doğru 4–10 küçük
    /// jeton yay çizerek sıralı uçar (0.5–0.8 sn). Var olan jeton/çip sprite'ı
    /// (ui_plan_coin veya ui_rp3_chip_a) bulunamazsa sarı daire çizilir. Son jeton
    /// varınca HUD nakit sayacı güncellenir (HudController.OnCoinFlyArrived).
    /// Public API: CoinFlyFx.Play(Vector3 screenFrom, int amount).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CoinFlyFx : MonoBehaviour
    {
        private const int MaxPooledCoins = 32;

        private sealed class Coin
        {
            public RectTransform rect;
            public Image image;
            public Vector2 from;
            public Vector2 to;
            public float arcHeight;
            public float delay;
            public float duration;
            public float elapsed;
            public bool started;
            public int flightId;
        }

        private sealed class Flight
        {
            public int id;
            public int amount;
            public HudController hud;
            public int remaining;
        }

        private readonly List<Coin> _coins = new List<Coin>();
        private readonly List<Coin> _pool = new List<Coin>();
        private readonly List<Flight> _flights = new List<Flight>();
        private int _nextFlightId = 1;
        private int _latestFlightId;

        private static Sprite _fallbackSprite;
        private static Sprite _cachedSceneSprite;

        public bool HasActiveCoins { get { return _coins.Count > 0; } }
        public bool HasPendingFlight { get { return _flights.Count > 0; } }

        /// <summary>Ekran (piksel) konumundan HUD nakit ikonuna jeton uçurur.</summary>
        public static void Play(Vector3 screenFrom, int amount)
        {
            if (amount <= 0) return;
            HudController hud = FindHud();
            Canvas canvas = hud != null ? hud.GetComponentInParent<Canvas>() : FindCanvas();
            if (canvas == null) return;
            CoinFlyFx fx = EnsureInstance(canvas);
            if (fx == null) return;
            if (hud != null) hud.BeginCoinFlyDeferral();
            fx.Launch(screenFrom, amount, hud, canvas);
        }

        /// <summary>UI öğesinin ekran merkezinden HUD nakit ikonuna jeton uçurur.</summary>
        public static void PlayFrom(Component uiSource, int amount)
        {
            if (amount <= 0) return;
            Play(ScreenPointOf(uiSource != null ? uiSource.transform : null), amount);
        }

        /// <summary>UI öğesinin ekran (piksel) merkezini döndürür.</summary>
        public static Vector3 ScreenPointOf(Transform uiTransform)
        {
            if (uiTransform == null)
                return new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
            Canvas canvas = uiTransform.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(camera, uiTransform.position);
        }

        private static HudController FindHud()
        {
            HudController[] huds = FindObjectsByType<HudController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < huds.Length; i++)
            {
                if (huds[i] != null && huds[i].isActiveAndEnabled) return huds[i];
            }
            return huds.Length > 0 ? huds[0] : null;
        }

        private static Canvas FindCanvas()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].isRootCanvas) return canvases[i];
            }
            return canvases.Length > 0 ? canvases[0] : null;
        }

        private static CoinFlyFx EnsureInstance(Canvas canvas)
        {
            if (canvas == null) return null;
            CoinFlyFx existing = canvas.GetComponentInChildren<CoinFlyFx>(true);
            if (existing != null)
            {
                existing.transform.SetAsLastSibling();
                return existing;
            }
            var obj = new GameObject("CoinFlyFx", typeof(RectTransform), typeof(CoinFlyFx));
            obj.transform.SetParent(canvas.transform, false);
            obj.transform.SetAsLastSibling();
            return obj.GetComponent<CoinFlyFx>();
        }

        private void Awake()
        {
            StretchToCanvas();
        }

        private void StretchToCanvas()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private void Launch(Vector3 screenFrom, int amount, HudController hud, Canvas canvas)
        {
            StretchToCanvas();
            int count = CoinFlyMath.CoinCountFor(amount);
            if (count <= 0) return;

            var rect = (RectTransform)transform;
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 localFrom;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,
                new Vector2(screenFrom.x, screenFrom.y), camera, out localFrom);
            Vector3 targetScreen = hud != null
                ? hud.GetCashAnchorScreenPoint()
                : new Vector3(Screen.width * 0.5f, Screen.height - 48f, 0f);
            Vector2 localTo;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,
                new Vector2(targetScreen.x, targetScreen.y), camera, out localTo);

            Sprite sprite = ResolveCoinSprite();
            int flightId = _nextFlightId++;
            _latestFlightId = flightId;
            var flight = new Flight { id = flightId, amount = amount, hud = hud, remaining = count };
            _flights.Add(flight);
            for (int i = 0; i < count; i++)
            {
                Coin coin = AcquireCoin();
                coin.flightId = flightId;
                coin.from = localFrom + CoinFlyMath.StartJitter(i);
                coin.to = localTo;
                coin.arcHeight = CoinFlyMath.ArcHeightFor(coin.from, coin.to, i);
                coin.delay = CoinFlyMath.StaggerDelay(i);
                coin.duration = CoinFlyMath.FlightDurationFor(i, count);
                coin.elapsed = 0f;
                coin.started = false;
                coin.rect.SetAsLastSibling();
                coin.rect.anchoredPosition = coin.from;
                coin.rect.localScale = Vector3.one;
                coin.rect.localRotation = Quaternion.identity;
                coin.rect.sizeDelta = new Vector2(CoinFlyMath.CoinSize, CoinFlyMath.CoinSize);
                coin.image.sprite = sprite;
                coin.image.color = Color.white;
                coin.rect.gameObject.SetActive(false);
                _coins.Add(coin);
            }
        }

        private Coin AcquireCoin()
        {
            if (_pool.Count > 0)
            {
                int last = _pool.Count - 1;
                Coin reused = _pool[last];
                _pool.RemoveAt(last);
                reused.image.color = Color.white;
                return reused;
            }
            var obj = new GameObject("Coin", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            return new Coin { rect = rect, image = image };
        }

        private void ReleaseCoin(Coin coin)
        {
            coin.rect.gameObject.SetActive(false);
            if (_pool.Count < MaxPooledCoins) _pool.Add(coin);
            else Destroy(coin.rect.gameObject);
        }

        private void Update()
        {
            if (_coins.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            bool reduceMotion = A11ySettings.ReduceMotion;
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                Coin coin = _coins[i];
                coin.elapsed += dt;
                if (coin.elapsed < coin.delay)
                {
                    if (coin.started)
                    {
                        coin.started = false;
                        coin.rect.gameObject.SetActive(false);
                    }
                    continue;
                }
                if (!coin.started)
                {
                    coin.started = true;
                    coin.rect.gameObject.SetActive(true);
                }
                float t = Mathf.Clamp01((coin.elapsed - coin.delay) / Mathf.Max(0.01f, coin.duration));
                Vector2 pos = CoinFlyMath.ArcPoint(coin.from, coin.to, t, coin.arcHeight, reduceMotion);
                coin.rect.anchoredPosition = pos;
                float scale = CoinFlyMath.ScaleAt(t, reduceMotion);
                coin.rect.localScale = new Vector3(scale, scale, 1f);
                coin.rect.localRotation = reduceMotion
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, 0f, 360f * t);
                Color c = Color.white;
                c.a = CoinFlyMath.AlphaAt(t);
                coin.image.color = c;
                if (t >= 1f)
                {
                    int flightId = coin.flightId;
                    _coins.RemoveAt(i);
                    ReleaseCoin(coin);
                    OnCoinLanded(flightId);
                }
            }
        }

        private void OnCoinLanded(int flightId)
        {
            Flight flight = null;
            for (int i = 0; i < _flights.Count; i++)
            {
                if (_flights[i].id == flightId)
                {
                    flight = _flights[i];
                    break;
                }
            }
            if (flight == null) return;
            flight.remaining--;
            if (flight.remaining > 0) return;
            _flights.Remove(flight);
            if (flightId != _latestFlightId) return;
            if (flight.hud != null) flight.hud.OnCoinFlyArrived(flight.amount);
        }

        private static Sprite ResolveCoinSprite()
        {
            if (_cachedSceneSprite != null) return _cachedSceneSprite;
            Sprite found = FindLoadedSprite("ui_plan_coin");
            if (found == null) found = FindLoadedSprite("ui_rp3_chip_a");
            if (found != null)
            {
                _cachedSceneSprite = found;
                return found;
            }
            return FallbackCoinSprite();
        }

        private static Sprite FindLoadedSprite(string spriteName)
        {
            Sprite[] sprites = Resources.FindObjectsOfTypeAll<Sprite>();
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite != null && string.Equals(sprite.name, spriteName, StringComparison.OrdinalIgnoreCase))
                    return sprite;
            }
            return null;
        }

        /// <summary>Sprite bulunamazsa üretilen küçük altın/sarı daire.</summary>
        private static Sprite FallbackCoinSprite()
        {
            if (_fallbackSprite != null) return _fallbackSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.name = "CoinFlyFallback";
            float half = size * 0.5f;
            Color rim = new Color(0.906f, 0.635f, 0.290f, 1f);   // #E7A24A
            Color face = new Color(0.965f, 0.765f, 0.306f, 1f);  // #F6C34E
            Color shine = new Color(0.992f, 0.839f, 0.482f, 1f); // #FDD67B
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = d > 0.78f ? rim : (d < 0.34f ? shine : face);
                    c.a = Mathf.Clamp01((0.96f - d) / 0.08f);
                    texture.SetPixel(x, y, c);
                }
            }
            texture.Apply();
            _fallbackSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _fallbackSprite.name = "CoinFlyFallbackSprite";
            return _fallbackSprite;
        }
    }
}
