using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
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

        // HE-51: masadan yükselen "+$X" yazısı.
        public const float GainLabelSeconds = 1.2f;
        public const float GainLabelRise = 34f;

        /// <summary>"+$X" yazısının yükselmesi (px, ease-out); Reduce Motion'da yazı yerinde durur.</summary>
        public static float GainLabelRiseAt(float progress01, bool reduceMotion)
        {
            if (reduceMotion) return 0f;
            float t = progress01 <= 0f ? 0f : progress01 >= 1f ? 1f : progress01;
            float u = 1f - t;
            return GainLabelRise * (1f - u * u);
        }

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

    /// <summary>HE-51: bir gelir dilimi bitince tek masadan HUD nakit çipine giden uçuş isteği.</summary>
    public struct TableCoinFlight
    {
        public int SliceIndex;
        public string PlacementId;
        public int Amount;
        public int Coins;
        /// <summary>Masanın ayak izi merkezi (kalabalık kökü uzayında dünya birimi).</summary>
        public Vector2 TableCenter;
    }

    /// <summary>
    /// HE-51: gelir dilimi → masa başına uçuş isteği eşlemesi (saf). Masa sırası ve tutar
    /// paylaşımı masa üstündeki "+$X" etiketiyle (TableLifeFx) aynıdır; bir dilimin
    /// isteklerinin toplamı dilimin brüt gelirine eşittir.
    /// </summary>
    public static class CoinFlyPlan
    {
        /// <summary>Bir dilimde bütün masalardan uçan jetonların üst sınırı (jeton havuzu kadar).</summary>
        public const int MaxSliceCoins = 32;

        /// <summary>Gece açılırken gelir getirecek masalar.</summary>
        public static List<VenueSeatSlot> TablesFor(GameState state, IContentCatalog catalog)
        {
            VenueInstanceState venue = state != null ? RelocationCalculator.FindActiveVenue(state) : null;
            if (venue == null || catalog == null) return new List<VenueSeatSlot>();
            return ActiveTables(VenueCrowdPlanner.BuildSlots(
                VenueSnapshotCalculator.Calculate(state, venue, catalog)));
        }

        /// <summary>Yalnız bu gece çalışan oyun masaları; sıra korunur.</summary>
        public static List<VenueSeatSlot> ActiveTables(IList<VenueSeatSlot> slots)
        {
            var tables = new List<VenueSeatSlot>();
            if (slots == null) return tables;
            for (int i = 0; i < slots.Count; i++)
            {
                VenueSeatSlot slot = slots[i];
                if (slot != null && slot.IsGame && slot.IsActiveGame) tables.Add(slot);
            }
            return tables;
        }

        /// <summary>Dilimin geliri olan her masa için bir istek; gelirsiz dilimde boş liste.</summary>
        public static List<TableCoinFlight> ForSlice(NightSliceResult slice, IList<VenueSeatSlot> tables)
        {
            var flights = new List<TableCoinFlight>();
            if (slice == null || tables == null) return flights;
            for (int i = 0; i < tables.Count; i++)
            {
                int amount = TableLifeMath.RevenueShare(i, tables.Count, slice.GrossRevenueThisSlice);
                if (amount <= 0) continue;
                flights.Add(new TableCoinFlight
                {
                    SliceIndex = slice.SliceIndex,
                    PlacementId = tables[i].PlacementId ?? "",
                    Amount = amount,
                    Coins = CoinsFor(amount, tables.Count),
                    TableCenter = new Vector2(tables[i].CenterX, tables[i].CenterY)
                });
            }
            return flights;
        }

        /// <summary>Masa başına jeton: tutara göre 4–10, çok masada toplam sınırı aşmayacak kadar az.</summary>
        public static int CoinsFor(int amount, int tableCount)
        {
            if (amount <= 0 || tableCount <= 0) return 0;
            return Math.Min(CoinFlyMath.CoinCountFor(amount), Math.Max(1, MaxSliceCoins / tableCount));
        }
    }

    /// <summary>
    /// B8 para akışı: verilen ekran konumundan HUD nakit ikonuna doğru 4–10 küçük
    /// jeton yay çizerek sıralı uçar (0.5–0.8 sn). Var olan jeton/çip sprite'ı
    /// (ui_plan_coin veya ui_rp3_chip_a) bulunamazsa sarı daire çizilir. Son jeton
    /// varınca HUD nakit sayacı güncellenir (HudController.OnCoinFlyArrived).
    /// Public API: CoinFlyFx.Play(Vector3 screenFrom, int amount); gece gelir dilimleri
    /// için CoinFlyFx.PlaySlice (HE-51: masadan uçuş + "+$X"; Reduce Motion'da yalnız yazı).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CoinFlyFx : MonoBehaviour
    {
        private const int MaxPooledCoins = CoinFlyPlan.MaxSliceCoins;
        // Masa sprite'ının üstü: ayak izi merkezinden dünya birimi (TableLifeFx etiketiyle aynı yer).
        private const float TableTopOffsetY = 0.38f;
        // Plaka kenara doğru sönen bir leke: yazının (~64x26 px) arkası koyu kalsın diye geniş.
        private static readonly Vector2 GainLabelSize = new Vector2(210f, 92f);
        private const float GainLabelFontSize = 28f;
        private const float GainPlateAlpha = 1f;
        private static readonly Color GainLabelColor = new Color(0.62f, 0.95f, 0.68f, 1f);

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

        private sealed class GainLabel
        {
            public RectTransform rect;
            public Image plate;
            public TextMeshProUGUI text;
            public Vector2 from;
            public float elapsed;
            public bool active;
        }

        private readonly List<GainLabel> _gainLabels = new List<GainLabel>();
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

        /// <summary>
        /// HE-51: gelir dilimi bitince her masadan HUD nakit çipine jeton uçurur ve masanın
        /// üstünde "+$X" gösterir. Reduce Motion açıkken uçuş yoktur, yalnız yazı görünür.
        /// </summary>
        public static void PlaySlice(NightSliceResult slice, IList<VenueSeatSlot> tables)
        {
            List<TableCoinFlight> flights = CoinFlyPlan.ForSlice(slice, tables);
            if (flights.Count == 0) return;
            HudController hud = FindHud();
            Canvas canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
            Camera world = Camera.main;
            if (canvas == null || world == null) return;
            CoinFlyFx fx = EnsureInstance(canvas);
            if (fx != null) fx.LaunchSlice(flights, hud, canvas, world);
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
            Camera camera = CanvasCamera(canvas);
            int flightId = BeginFlight(amount, count, hud);
            AddCoins(flightId, count, ToLocal(screenFrom, camera), CashTarget(hud, camera));
        }

        private void LaunchSlice(List<TableCoinFlight> flights, HudController hud, Canvas canvas, Camera world)
        {
            StretchToCanvas();
            bool reduceMotion = A11ySettings.ReduceMotion;
            Camera camera = CanvasCamera(canvas);
            Vector3 origin = TableOrigin();
            int total = 0;
            int coins = 0;
            for (int i = 0; i < flights.Count; i++)
            {
                total += flights[i].Amount;
                coins += flights[i].Coins;
            }

            int flightId = 0;
            Vector2 target = Vector2.zero;
            if (!reduceMotion)
            {
                // Dilimin bütün masaları tek uçuş sayılır: HUD, son masanın son jetonuyla tepki verir.
                hud.BeginCoinFlyDeferral();
                flightId = BeginFlight(total, coins, hud);
                target = CashTarget(hud, camera);
            }
            for (int i = 0; i < flights.Count; i++)
            {
                TableCoinFlight flight = flights[i];
                Vector3 table = origin + new Vector3(flight.TableCenter.x, flight.TableCenter.y + TableTopOffsetY, 0f);
                Vector2 from = ToLocal(world.WorldToScreenPoint(table), camera);
                if (!reduceMotion) AddCoins(flightId, flight.Coins, from, target);
                ShowGainLabel(from, flight.Amount);
            }
        }

        private static Camera CanvasCamera(Canvas canvas)
        {
            return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        private Vector2 ToLocal(Vector3 screen, Camera camera)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                new Vector2(screen.x, screen.y), camera, out local);
            return local;
        }

        private Vector2 CashTarget(HudController hud, Camera camera)
        {
            return ToLocal(hud != null
                ? hud.GetCashAnchorScreenPoint()
                : new Vector3(Screen.width * 0.5f, Screen.height - 48f, 0f), camera);
        }

        /// <summary>Masa konumlarının kökü; kalabalık ve masa efektleri de bu kökü kullanır.</summary>
        private static Vector3 TableOrigin()
        {
            GameObject root = GameObject.Find("CustomersRoot");
            return root != null ? root.transform.position : Vector3.zero;
        }

        private int BeginFlight(int amount, int count, HudController hud)
        {
            int flightId = _nextFlightId++;
            _latestFlightId = flightId;
            _flights.Add(new Flight { id = flightId, amount = amount, hud = hud, remaining = count });
            return flightId;
        }

        private void AddCoins(int flightId, int count, Vector2 from, Vector2 to)
        {
            Sprite sprite = ResolveCoinSprite();
            for (int i = 0; i < count; i++)
            {
                Coin coin = AcquireCoin();
                coin.flightId = flightId;
                coin.from = from + CoinFlyMath.StartJitter(i);
                coin.to = to;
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

        private void ShowGainLabel(Vector2 from, int amount)
        {
            GainLabel label = null;
            for (int i = 0; i < _gainLabels.Count && label == null; i++)
            {
                if (!_gainLabels[i].active) label = _gainLabels[i];
            }
            if (label == null)
            {
                label = CreateGainLabel();
                _gainLabels.Add(label);
            }
            label.active = true;
            label.elapsed = 0f;
            label.from = from;
            label.text.text = HudTextFormatter.FormatSignedCash(amount);
            label.rect.gameObject.SetActive(true);
            label.rect.SetAsLastSibling();
            ApplyGainLabel(label, 0f);
        }

        private GainLabel CreateGainLabel()
        {
            var obj = new GameObject("TableGainLabel", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = GainLabelSize;
            var plate = obj.GetComponent<Image>();
            plate.sprite = MiniGameJuiceSprites.Glow();
            plate.raycastTarget = false;

            var textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(rect, false);
            var textRect = (RectTransform)textObj.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = textObj.GetComponent<TextMeshProUGUI>();
            text.fontStyle = FontStyles.Bold;
            text.fontSize = GainLabelFontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            UiFontRegistry.ApplyBody(text);
            return new GainLabel { rect = rect, plate = plate, text = text };
        }

        private static void ApplyGainLabel(GainLabel label, float progress01)
        {
            float rise = CoinFlyMath.GainLabelRiseAt(progress01, A11ySettings.ReduceMotion);
            label.rect.anchoredPosition = label.from + new Vector2(0f, rise);
            float alpha = HudTextFormatter.CashDeltaLabelAlpha(progress01);
            Color plate = UiTheme.Ink900;
            plate.a = GainPlateAlpha * alpha;
            label.plate.color = plate;
            Color text = GainLabelColor;
            text.a = alpha;
            label.text.color = text;
        }

        private void UpdateGainLabels(float dt)
        {
            for (int i = 0; i < _gainLabels.Count; i++)
            {
                GainLabel label = _gainLabels[i];
                if (!label.active) continue;
                label.elapsed += dt;
                float t = Mathf.Clamp01(label.elapsed / CoinFlyMath.GainLabelSeconds);
                ApplyGainLabel(label, t);
                if (t < 1f) continue;
                label.active = false;
                label.rect.gameObject.SetActive(false);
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
            float dt = Time.unscaledDeltaTime;
            UpdateGainLabels(dt);
            if (_coins.Count == 0) return;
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
