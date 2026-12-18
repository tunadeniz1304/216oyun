using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>FP-4: masa üstü canlılık efekt türü.</summary>
    public enum TableLifeKind
    {
        Card = 0,
        Roulette = 1,
        Machine = 2,
        Dice = 3
    }

    /// <summary>
    /// FP-4 masa hayatı saf eğrileri/zamanlamaları: kart masası kayışı (0.35 sn,
    /// 2–5 sn arayla, ara sıra 2–3 fiş itme), rulet çarkı (3 sn yavaşlayarak
    /// dönüş, 6–10 sn arayla), makine ışığı (0.8 sn nabız, 8–15 sn'de bir 1 sn
    /// hızlı kazanç çakması), barbut zarları (5–9 sn'de bir zıplayıp durma) ve
    /// masa üstünde yükselen yeşil "+$X" gelir etiketi (1 sn, masa başına en çok
    /// 1/3 sn). Reduce Motion tüm hareket genliklerini en az %80 azaltır.
    /// </summary>
    public static class TableLifeMath
    {
        public const float CardIntervalMin = 2f;
        public const float CardIntervalMax = 5f;
        public const float CardTravelSeconds = 0.35f;
        public const float ChipPushSeconds = 0.45f;
        public const float ChipChance = 0.45f;

        public const float RouletteIntervalMin = 6f;
        public const float RouletteIntervalMax = 10f;
        public const float RouletteSpinSeconds = 3f;
        public const float RouletteSpinDegrees = 990f;

        public const float MachinePulsePeriod = 0.8f;
        public const float MachinePulseMeanAlpha = 0.55f;
        public const float MachinePulseAmplitude = 0.35f;
        public const float MachineWinIntervalMin = 8f;
        public const float MachineWinIntervalMax = 15f;
        public const float MachineWinFlashSeconds = 1f;
        public const int MachineWinFlashCycles = 8;

        public const float DiceIntervalMin = 5f;
        public const float DiceIntervalMax = 9f;
        public const float DiceBounceSeconds = 0.9f;
        public const int DiceBounceHops = 3;
        public const float DiceBounceWorldHeight = 0.32f;

        public const float RevenueSeconds = 1f;
        public const float RevenueRiseWorld = 0.55f;
        public const float RevenueFadeStart = 0.6f;
        public const float RevenueCooldownSeconds = 3f;

        public const float FirstDelayMin = 0.15f;
        public const float FirstDelayMax = 0.95f;
        public const float ReducedMotionScale = 0.1f;

        /// <summary>Reduce Motion açıkken görsel genlik çarpanı (≥%80 azalma).</summary>
        public static float MotionScale(bool reduceMotion)
        {
            return reduceMotion ? ReducedMotionScale : 1f;
        }

        /// <summary>Oyun türüne göre masa üstü efekt türü.</summary>
        public static TableLifeKind KindFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.Roulette:
                    return TableLifeKind.Roulette;
                case GameKind.StreetCraps:
                    return TableLifeKind.Dice;
                case GameKind.Slot:
                case GameKind.Wheel:
                case GameKind.Crash:
                case GameKind.Mines:
                case GameKind.VideoPoker:
                    return TableLifeKind.Machine;
                case GameKind.Blackjack:
                case GameKind.HiLo:
                case GameKind.HighCard:
                default:
                    return TableLifeKind.Card;
            }
        }

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float Interval(float min, float max, float unit01)
        {
            return min + (max - min) * Clamp01(unit01);
        }

        /// <summary>tableSeed + tuzdan deterministik [0,1) değer.</summary>
        public static float Hash01(int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 747796405u + 2891336453u + (uint)salt * 2246822519u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        public static float FirstDelay(int seed)
        {
            return Interval(FirstDelayMin, FirstDelayMax, Hash01(seed, 7919));
        }

        /// <summary>Efekt türü + tohum + çevrimden deterministik sonraki bekleme.</summary>
        public static float NextDelay(TableLifeKind kind, int seed, int cycle)
        {
            float u = Hash01(seed, (int)kind * 131 + cycle * 17 + 43);
            switch (kind)
            {
                case TableLifeKind.Roulette:
                    return Interval(RouletteIntervalMin, RouletteIntervalMax, u);
                case TableLifeKind.Machine:
                    return Interval(MachineWinIntervalMin, MachineWinIntervalMax, u);
                case TableLifeKind.Dice:
                    return Interval(DiceIntervalMin, DiceIntervalMax, u);
                default:
                    return Interval(CardIntervalMin, CardIntervalMax, u);
            }
        }

        /// <summary>Kart/fiş kayışı yumuşatma eğrisi (0..1).</summary>
        public static float EaseSlide(float progress01)
        {
            float t = Clamp01(progress01);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Kayış konumu: tam harekette start→end; Reduce Motion'da hedefin
        /// yanında kalıp tam mesafenin yalnız motionScale kadarı kadar kayar.
        /// </summary>
        public static Vector3 SlidePosition(Vector3 start, Vector3 end, float progress01, float motionScale = 1f)
        {
            float t = EaseSlide(progress01);
            Vector3 offset = end - start;
            return end - offset * ((1f - t) * motionScale);
        }

        /// <summary>Bu çevrimde masanın ortasına fiş itilsin mi (deterministik, ~%45).</summary>
        public static bool ShouldPushChips(int seed, int cycle)
        {
            return Hash01(seed, cycle * 13 + 401) < ChipChance;
        }

        /// <summary>İtilen fiş sayısı: 2 ya da 3 (deterministik).</summary>
        public static int ChipCount(int seed, int cycle)
        {
            return Hash01(seed, cycle * 19 + 557) < 0.5f ? 2 : 3;
        }

        /// <summary>Ortalanmış fiş yelpaze ofseti (dünya birimi).</summary>
        public static float ChipFan(int index, int count, float spacing)
        {
            if (count <= 1) return 0f;
            return (index - (count - 1) * 0.5f) * spacing;
        }

        /// <summary>
        /// Rulet çarkı açısı (derece): 3 sn'de yavaşlayarak 990° döner ve durur
        /// (açısal hız = 2·(1−t)·toplam; t=1'de sıfır).
        /// </summary>
        public static float RouletteAngle(float progress01, float motionScale = 1f)
        {
            float t = Clamp01(progress01);
            double inv = 1.0 - t;
            double eased = 1.0 - inv * inv;
            return (float)(RouletteSpinDegrees * eased) * motionScale;
        }

        /// <summary>Makine ışığı nabız yoğunluğu (0..1), 0.8 sn periyot.</summary>
        public static float MachinePulseIntensity(float time, float phase)
        {
            double angle = 2.0 * Math.PI * (time / MachinePulsePeriod + phase);
            return (float)(0.5 + 0.5 * Math.Sin(angle));
        }

        /// <summary>
        /// Makine ışığı alfa değeri: yoğunluk 0..1 iken ortalama etrafında
        /// ±MachinePulseAmplitude*motionScale salınır.
        /// </summary>
        public static float MachineLightAlpha(float intensity, float motionScale = 1f)
        {
            float centered = Clamp01(intensity) * 2f - 1f;
            float alpha = MachinePulseMeanAlpha + MachinePulseAmplitude * motionScale * centered;
            if (alpha < 0f) return 0f;
            if (alpha > 1f) return 1f;
            return alpha;
        }

        /// <summary>
        /// Kazanç anı hızlı çakma yoğunluğu (0..1): 1 sn içinde 8 tam çevrim,
        /// son %10'da sönerek 0'da biter.
        /// </summary>
        public static float WinFlashIntensity(float progress01)
        {
            if (progress01 < 0f) return 0f;
            if (progress01 == 0f) return 1f;
            if (progress01 >= 1f) return 0f;
            double wave = 0.5 + 0.5 * Math.Cos(2.0 * Math.PI * progress01 * MachineWinFlashCycles);
            double fade = progress01 > 0.9f ? (1.0 - progress01) / 0.1 : 1.0;
            return (float)(wave * fade);
        }

        /// <summary>
        /// Zar zıplama yüksekliği (dünya birimi): 3 sönümlü sekme, iki uçta 0.
        /// </summary>
        public static float DiceBounceHeight(float progress01, float motionScale = 1f)
        {
            float t = Clamp01(progress01);
            double wave = Math.Abs(Math.Sin(Math.PI * DiceBounceHops * t));
            double decay = 1.0 - t;
            return (float)(DiceBounceWorldHeight * wave * decay) * motionScale;
        }

        /// <summary>Zarın yavaşlayan yuvarlanma açısı (derece); son karede 0 (düz).</summary>
        public static float DiceTumbleDegrees(float progress01, float motionScale = 1f)
        {
            float t = Clamp01(progress01);
            float inv = 1f - t;
            return 180f * inv * inv * motionScale;
        }

        /// <summary>
        /// Dilim brüt gelirini aktif masalara tam sayı olarak paylaştırır;
        /// payların toplamı gelire eşittir (0 gelir veya geçersiz girdi → 0).
        /// </summary>
        public static int RevenueShare(int tableIndex, int tableCount, int grossRevenue)
        {
            if (grossRevenue <= 0 || tableCount <= 0 || tableIndex < 0 || tableIndex >= tableCount) return 0;
            int baseShare = grossRevenue / tableCount;
            int remainder = grossRevenue % tableCount;
            return baseShare + (tableIndex < remainder ? 1 : 0);
        }

        /// <summary>Aynı masada en fazla 1/3 sn gelir etiketi.</summary>
        public static bool CanShowRevenue(float lastShownTime, float now)
        {
            return now - lastShownTime >= RevenueCooldownSeconds - 0.0001f;
        }

        public static float RevenueRise(float progress01, float motionScale = 1f)
        {
            float t = Clamp01(progress01);
            double inv = 1.0 - t;
            double eased = 1.0 - inv * inv * inv;
            return (float)(RevenueRiseWorld * eased) * motionScale;
        }

        public static float RevenueAlpha(float progress01)
        {
            float t = Clamp01(progress01);
            if (t <= RevenueFadeStart) return 1f;
            if (t >= 1f) return 0f;
            return (1f - t) / (1f - RevenueFadeStart);
        }
    }

    /// <summary>
    /// FP-4 masa hayatı efekti (VenueCrowdController kancasıyla gece başında
    /// kurulur, gece sonunda/DecisionEvent sonrası rapor fazında kapanır).
    /// Aktif her oyun masası/makinesi için türüne göre prosedürel hareket
    /// üretir: kart masalarında krupiyeden oyuncu koltuğuna kayan kart + ara
    /// sıra masanın ortasına itilen 2–3 fiş; rulette dönüp yavaşlayan çark;
    /// slot/çark makinelerinde 0.8 sn nabızlı ışık + kazanç anı hızlı çakması;
    /// barbutta zıplayıp duran iki zar; dilim geliriyle masa üstünde yükselen
    /// yeşil "+$X" etiketi (masa başına en çok 1/3 sn). Tüm parçacıklar sabit
    /// havuzlardan (6–10 obje) yeniden kullanılır; Update yalnız gece açıkken
    /// çalışır. Reduce Motion açıkken TableLifeMath genlikleri ≥%80 azalır.
    /// </summary>
    public class TableLifeFx : MonoBehaviour
    {
        public struct TableSpot
        {
            public string PlacementId;
            public GameKind GameKind;
            public Vector3 Position;
            public int SortingOrder;
        }

        private const int CardPoolSize = 10;
        private const int ChipPoolSize = 8;
        private const int WheelPoolSize = 6;
        private const int LightPoolSize = 10;
        private const int DicePoolSize = 8;
        private const int RevenueLabelPoolSize = 6;

        private const float CardStartY = 0.36f;
        private const float CardEndY = -0.44f;
        private const float ChipStartY = 0.33f;
        private const float ChipEndY = 0.02f;
        private const float ChipFanSpacing = 0.09f;
        private const float WheelOffsetY = 0.06f;
        private const float MachineLightOffsetY = 0.36f;
        private const float RevenueBaseY = 0.38f;
        private const float RoulettePlacedScale = 0.86f;
        private const float LabelWorldScale = 0.11f;

        private static readonly Color CardColor = new Color(0.97f, 0.94f, 0.85f, 1f);
        private static readonly Color WheelColor = new Color(0.86f, 0.5f, 0.22f, 0.95f);
        private static readonly Color LightColor = new Color(1f, 0.86f, 0.45f, 1f);
        private static readonly Color RevenueColor = new Color(0.49f, 0.89f, 0.58f, 1f);
        private static readonly Color[] ChipColors =
        {
            new Color(0.86f, 0.25f, 0.22f, 1f),
            new Color(0.22f, 0.55f, 0.86f, 1f),
            new Color(0.30f, 0.72f, 0.40f, 1f),
            new Color(0.95f, 0.78f, 0.30f, 1f)
        };

        private sealed class TableState
        {
            public string PlacementId = "";
            public GameKind GameKind;
            public TableLifeKind Kind;
            public Vector3 Center;
            public int SortingOrder;
            public int Seed;
            public float Timer;
            public int Cycle;
            public SpriteItem Wheel;
            public float SpinRemaining;
            public float WheelBaseAngle;
            public SpriteItem Light;
            public float PulsePhase;
            public float WinRemaining;
            public float LastRevenueTime = -1000f;
            public float PendingRevenue;
            public bool HasPendingRevenue;
        }

        private sealed class SpriteItem
        {
            public GameObject Go;
            public SpriteRenderer Renderer;
            public bool Active;
            public Vector3 Start;
            public Vector3 End;
            public Vector3 Ground;
            public float Elapsed;
            public float Duration;
            public float Delay;
            public float HeightFactor = 1f;
            public float SpinSign = 1f;
        }

        private sealed class RevenueLabel
        {
            public GameObject Root;
            public TextMeshPro Label;
            public bool Active;
            public Vector3 BasePosition;
            public float Elapsed;
        }

        private readonly List<TableState> _tables = new List<TableState>();
        private List<SpriteItem> _cards;
        private List<SpriteItem> _chips;
        private List<SpriteItem> _wheels;
        private List<SpriteItem> _lights;
        private List<SpriteItem> _dice;
        private List<RevenueLabel> _revenueLabels;
        private Transform _poolRoot;
        private bool _poolsReady;
        private bool _active;
        private int _wheelCursor;
        private int _lightCursor;
        private int _labelCursor;

        private static Sprite _cardSprite;
        private static Sprite _chipSprite;
        private static Sprite _rouletteSprite;
        private static Sprite _glowSprite;
        private static Sprite[] _diceSprites;

        /// <summary>
        /// Gece görseli başlarken (Open/DecisionEvent yaşam döngüsü) aktif
        /// masalar için efektleri kurar; önceki gece nesneleri havuza döner.
        /// </summary>
        public void BeginNight(List<TableSpot> spots, int nightNumber)
        {
            EndNight();
            EnsurePools();
            _active = true;
            _wheelCursor = 0;
            _lightCursor = 0;
            _labelCursor = 0;
            if (spots == null) return;
            bool reduce = A11ySettings.ReduceMotion;
            float motion = TableLifeMath.MotionScale(reduce);
            for (int i = 0; i < spots.Count; i++)
            {
                TableSpot spot = spots[i];
                var table = new TableState();
                table.PlacementId = spot.PlacementId ?? "";
                table.GameKind = spot.GameKind;
                table.Kind = TableLifeMath.KindFor(spot.GameKind);
                table.Center = spot.Position;
                table.SortingOrder = spot.SortingOrder;
                unchecked
                {
                    table.Seed = (int)VenueCrowdPlanner.StableHash(
                        "tablefx|" + nightNumber + "|" + table.PlacementId);
                }
                table.Timer = TableLifeMath.FirstDelay(table.Seed);
                table.PulsePhase = TableLifeMath.Hash01(table.Seed, 601);
                table.LastRevenueTime = -1000f;
                if (table.Kind == TableLifeKind.Roulette)
                {
                    if (_wheels != null && _wheelCursor < _wheels.Count)
                    {
                        table.Wheel = _wheels[_wheelCursor++];
                        table.Wheel.Active = true;
                        table.Wheel.Elapsed = 0f;
                        table.Wheel.Renderer.enabled = true;
                        PlaceSprite(table.Wheel,
                            table.Center + new Vector3(0f, WheelOffsetY, 0f),
                            WheelColor, VenueSorting.ClampBelowUi(table.SortingOrder + 3));
                        table.Wheel.Go.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
                    }
                }
                else if (table.Kind == TableLifeKind.Machine)
                {
                    if (_lights != null && _lightCursor < _lights.Count)
                    {
                        table.Light = _lights[_lightCursor++];
                        table.Light.Active = true;
                        table.Light.Elapsed = 0f;
                        table.Light.Renderer.enabled = true;
                        float pulse = TableLifeMath.MachinePulseIntensity(0f, table.PulsePhase);
                        Color c = LightColor;
                        c.a = TableLifeMath.MachineLightAlpha(pulse, motion);
                        PlaceSprite(table.Light,
                            table.Center + new Vector3(0f, MachineLightOffsetY, 0f),
                            c, VenueSorting.ClampBelowUi(table.SortingOrder + 5));
                    }
                }
                _tables.Add(table);
            }
        }

        /// <summary>Gece görseli bitince (rapor/plan, mod değişimi, yeni gece) temizler.</summary>
        public void EndNight()
        {
            _active = false;
            _tables.Clear();
            ResetSpritePool(_cards);
            ResetSpritePool(_chips);
            ResetSpritePool(_wheels);
            ResetSpritePool(_lights);
            ResetSpritePool(_dice);
            ResetLabelPool();
            _wheelCursor = 0;
            _lightCursor = 0;
            _labelCursor = 0;
        }

        /// <summary>
        /// NightFlow dilim sonucu brüt geliri: aktif masalara paylaştırılıp
        /// masa üstünde yükselen "+$X" etiketi tetiklenir. Masa başına en çok
        /// 1/3 sn; bekleme süresindeki paylar biriktirilip sırası gelince gösterilir.
        /// </summary>
        public void NotifySliceRevenue(int grossRevenue)
        {
            if (!_active || grossRevenue <= 0 || _tables.Count == 0) return;
            float now = Time.time;
            int count = _tables.Count;
            for (int i = 0; i < count; i++)
            {
                int share = TableLifeMath.RevenueShare(i, count, grossRevenue);
                if (share <= 0) continue;
                TableState table = _tables[i];
                if (TableLifeMath.CanShowRevenue(table.LastRevenueTime, now))
                {
                    if (!ShowRevenue(table, share, now))
                    {
                        table.PendingRevenue += share;
                        table.HasPendingRevenue = true;
                    }
                }
                else
                {
                    table.PendingRevenue += share;
                    table.HasPendingRevenue = true;
                }
            }
        }

        private void Update()
        {
            if (!_active) return;
            float dt = Time.deltaTime;
            if (dt < 0f) dt = 0f;
            float now = Time.time;
            float motion = TableLifeMath.MotionScale(A11ySettings.ReduceMotion);
            UpdateTables(dt, now, motion);
            UpdateSlidePool(_cards, dt, motion);
            UpdateSlidePool(_chips, dt, motion);
            UpdateDicePool(dt, motion);
            UpdateRevenueLabels(dt, motion);
        }

        private void UpdateTables(float dt, float now, float motion)
        {
            for (int i = 0; i < _tables.Count; i++)
            {
                TableState table = _tables[i];
                if (table.HasPendingRevenue && TableLifeMath.CanShowRevenue(table.LastRevenueTime, now))
                {
                    if (ShowRevenue(table, table.PendingRevenue, now))
                    {
                        table.PendingRevenue = 0f;
                        table.HasPendingRevenue = false;
                    }
                }
                switch (table.Kind)
                {
                    case TableLifeKind.Card:
                        table.Timer -= dt;
                        if (table.Timer <= 0f)
                        {
                            table.Cycle++;
                            SpawnCard(table, motion);
                            if (TableLifeMath.ShouldPushChips(table.Seed, table.Cycle)) SpawnChips(table, motion);
                            table.Timer = TableLifeMath.NextDelay(TableLifeKind.Card, table.Seed, table.Cycle);
                        }
                        break;
                    case TableLifeKind.Dice:
                        table.Timer -= dt;
                        if (table.Timer <= 0f)
                        {
                            table.Cycle++;
                            SpawnDice(table, motion);
                            table.Timer = TableLifeMath.NextDelay(TableLifeKind.Dice, table.Seed, table.Cycle);
                        }
                        break;
                    case TableLifeKind.Roulette:
                        UpdateRoulette(table, dt, motion);
                        break;
                    case TableLifeKind.Machine:
                        UpdateMachine(table, dt, now, motion);
                        break;
                }
            }
        }

        private void UpdateRoulette(TableState table, float dt, float motion)
        {
            // Süre tetikleme anından işler: çark dönerken de sayaç azalır,
            // böylece çark başlangıçları 6–10 sn arayla kalır.
            table.Timer -= dt;
            if (table.SpinRemaining > 0f)
            {
                table.SpinRemaining -= dt;
                float progress = 1f - TableLifeMath.Clamp01(table.SpinRemaining / TableLifeMath.RouletteSpinSeconds);
                float angle = table.WheelBaseAngle + TableLifeMath.RouletteAngle(progress, motion);
                if (table.Wheel != null && table.Wheel.Go != null)
                {
                    table.Wheel.Go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
                if (table.SpinRemaining <= 0f)
                {
                    table.WheelBaseAngle = Mathf.Repeat(
                        table.WheelBaseAngle + TableLifeMath.RouletteAngle(1f, motion), 360f);
                    if (table.Wheel != null && table.Wheel.Go != null)
                    {
                        table.Wheel.Go.transform.localRotation = Quaternion.Euler(0f, 0f, table.WheelBaseAngle);
                    }
                }
                return;
            }
            if (table.Timer > 0f) return;
            table.Cycle++;
            table.SpinRemaining = TableLifeMath.RouletteSpinSeconds;
            table.Timer = TableLifeMath.NextDelay(TableLifeKind.Roulette, table.Seed, table.Cycle);
        }

        private void UpdateMachine(TableState table, float dt, float now, float motion)
        {
            // Kazanç aralığı da tetikleme anından sayılır (8–15 sn); 1 sn'lik
            // hızlı çakma sırasında sayaç akmaya devam eder.
            table.Timer -= dt;
            float intensity;
            if (table.WinRemaining > 0f)
            {
                table.WinRemaining -= dt;
                float progress = 1f - TableLifeMath.Clamp01(table.WinRemaining / TableLifeMath.MachineWinFlashSeconds);
                intensity = TableLifeMath.WinFlashIntensity(progress);
            }
            else if (table.Timer <= 0f)
            {
                table.Cycle++;
                table.WinRemaining = TableLifeMath.MachineWinFlashSeconds;
                table.Timer = TableLifeMath.NextDelay(TableLifeKind.Machine, table.Seed, table.Cycle);
                intensity = 1f;
            }
            else
            {
                intensity = TableLifeMath.MachinePulseIntensity(now, table.PulsePhase);
            }
            if (table.Light != null && table.Light.Renderer != null)
            {
                Color c = LightColor;
                c.a = TableLifeMath.MachineLightAlpha(intensity, motion);
                table.Light.Renderer.color = c;
            }
        }

        private void SpawnCard(TableState table, float motion)
        {
            if (_cards == null) return;
            SpriteItem item = Acquire(_cards);
            if (item == null) return;
            float jitter = (TableLifeMath.Hash01(table.Seed, table.Cycle + 313) - 0.5f) * 0.1f;
            item.Active = true;
            item.Elapsed = 0f;
            item.Duration = TableLifeMath.CardTravelSeconds;
            item.Start = table.Center + new Vector3(jitter, CardStartY, 0f);
            item.End = table.Center + new Vector3(jitter, CardEndY, 0f);
            item.Renderer.enabled = true;
            item.Renderer.sprite = GetCardSprite();
            item.Renderer.color = CardColor;
            item.Renderer.sortingLayerName = "Default";
            item.Renderer.sortingOrder = VenueSorting.ClampBelowUi(table.SortingOrder + 4);
            item.Go.transform.position = TableLifeMath.SlidePosition(item.Start, item.End, 0f, motion);
        }

        private void SpawnChips(TableState table, float motion)
        {
            if (_chips == null) return;
            int count = TableLifeMath.ChipCount(table.Seed, table.Cycle);
            int colorBase = (table.Seed & 0x7FFFFFFF) + table.Cycle;
            for (int i = 0; i < count; i++)
            {
                SpriteItem item = Acquire(_chips);
                if (item == null) break;
                float fan = TableLifeMath.ChipFan(i, count, ChipFanSpacing);
                item.Active = true;
                item.Elapsed = 0f;
                item.Duration = TableLifeMath.ChipPushSeconds;
                item.Start = table.Center + new Vector3(fan * 0.6f, ChipStartY, 0f);
                item.End = table.Center + new Vector3(fan, ChipEndY, 0f);
                item.Renderer.enabled = true;
                item.Renderer.sprite = GetChipSprite();
                item.Renderer.color = ChipColors[(colorBase + i) & 3];
                item.Renderer.sortingLayerName = "Default";
                item.Renderer.sortingOrder = VenueSorting.ClampBelowUi(table.SortingOrder + 5);
                item.Go.transform.position = TableLifeMath.SlidePosition(item.Start, item.End, 0f, motion);
            }
        }

        private void SpawnDice(TableState table, float motion)
        {
            if (_dice == null) return;
            for (int d = 0; d < 2; d++)
            {
                SpriteItem item = Acquire(_dice);
                if (item == null) break;
                float side = d == 0 ? -0.14f : 0.14f;
                float row = d == 0 ? 0.10f : 0.01f;
                item.Active = true;
                item.Elapsed = 0f;
                item.Duration = TableLifeMath.DiceBounceSeconds;
                item.Delay = d == 0 ? 0f : 0.06f;
                item.HeightFactor = d == 0 ? 1f : 0.85f;
                item.SpinSign = d == 0 ? 1f : -1f;
                item.Ground = table.Center + new Vector3(side, row, 0f);
                item.Renderer.enabled = true;
                item.Renderer.color = Color.white;
                item.Renderer.sortingLayerName = "Default";
                item.Renderer.sortingOrder = VenueSorting.ClampBelowUi(table.SortingOrder + 5);
                item.Go.transform.position = item.Ground;
                item.Go.transform.localRotation = Quaternion.Euler(0f, 0f,
                    item.SpinSign * TableLifeMath.DiceTumbleDegrees(0f, motion));
            }
        }

        private void UpdateSlidePool(List<SpriteItem> pool, float dt, float motion)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Count; i++)
            {
                SpriteItem item = pool[i];
                if (!item.Active || item.Renderer == null) continue;
                item.Elapsed += dt;
                if (item.Elapsed >= item.Duration)
                {
                    item.Active = false;
                    item.Renderer.enabled = false;
                    continue;
                }
                float progress = item.Elapsed / item.Duration;
                item.Go.transform.position = TableLifeMath.SlidePosition(item.Start, item.End, progress, motion);
            }
        }

        private void UpdateDicePool(float dt, float motion)
        {
            if (_dice == null) return;
            for (int i = 0; i < _dice.Count; i++)
            {
                SpriteItem item = _dice[i];
                if (!item.Active || item.Renderer == null) continue;
                if (item.Delay > 0f)
                {
                    item.Delay -= dt;
                    item.Renderer.enabled = false;
                    continue;
                }
                item.Renderer.enabled = true;
                item.Elapsed += dt;
                if (item.Elapsed >= item.Duration)
                {
                    item.Active = false;
                    item.Renderer.enabled = false;
                    continue;
                }
                float progress = item.Elapsed / item.Duration;
                float height = TableLifeMath.DiceBounceHeight(progress, motion) * item.HeightFactor;
                item.Go.transform.position = item.Ground + new Vector3(0f, height, 0f);
                float angle = item.SpinSign * TableLifeMath.DiceTumbleDegrees(progress, motion);
                item.Go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void UpdateRevenueLabels(float dt, float motion)
        {
            if (_revenueLabels == null) return;
            for (int i = 0; i < _revenueLabels.Count; i++)
            {
                RevenueLabel item = _revenueLabels[i];
                if (!item.Active) continue;
                item.Elapsed += dt;
                float progress = item.Elapsed / TableLifeMath.RevenueSeconds;
                if (progress >= 1f)
                {
                    item.Active = false;
                    if (item.Root != null) item.Root.SetActive(false);
                    continue;
                }
                if (item.Root != null)
                {
                    float rise = TableLifeMath.RevenueRise(progress, motion);
                    item.Root.transform.position = item.BasePosition + new Vector3(0f, rise, 0f);
                }
                if (item.Label != null)
                {
                    Color c = RevenueColor;
                    c.a = TableLifeMath.RevenueAlpha(progress);
                    item.Label.color = c;
                }
            }
        }

        private bool ShowRevenue(TableState table, float amount, float now)
        {
            if (_revenueLabels == null || amount <= 0f) return false;
            int count = _revenueLabels.Count;
            if (count <= 0) return false;
            for (int attempt = 0; attempt < count; attempt++)
            {
                int index = (_labelCursor + attempt) % count;
                RevenueLabel item = _revenueLabels[index];
                if (item == null || item.Active) continue;
                _labelCursor = (index + 1) % count;
                item.Active = true;
                item.Elapsed = 0f;
                item.BasePosition = table.Center + new Vector3(0f, RevenueBaseY, 0f);
                if (item.Root != null)
                {
                    item.Root.transform.position = item.BasePosition;
                    item.Root.SetActive(true);
                }
                if (item.Label != null)
                {
                    item.Label.text = "+$" + Mathf.Max(1, Mathf.RoundToInt(amount));
                    item.Label.color = RevenueColor;
                    Renderer r = item.Label.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sortingLayerName = "Default";
                        r.sortingOrder = VenueSorting.ClampBelowUi(table.SortingOrder + 9);
                    }
                }
                table.LastRevenueTime = now;
                return true;
            }
            return false;
        }

        private void OnDisable()
        {
            if (_active) EndNight();
        }

        private static SpriteItem Acquire(List<SpriteItem> pool)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                SpriteItem item = pool[i];
                if (item != null && !item.Active) return item;
            }
            return null;
        }

        private static void PlaceSprite(SpriteItem item, Vector3 position, Color color, int sortingOrder)
        {
            if (item == null || item.Go == null || item.Renderer == null) return;
            item.Go.transform.position = position;
            item.Renderer.color = color;
            item.Renderer.sortingLayerName = "Default";
            item.Renderer.sortingOrder = sortingOrder;
        }

        // ---------------------------------------------------------------- havuzlar

        private void EnsurePools()
        {
            if (_poolsReady) return;
            _poolsReady = true;
            var poolRootObj = new GameObject("TableLifePool");
            poolRootObj.transform.SetParent(transform, false);
            _poolRoot = poolRootObj.transform;
            _cards = CreateSpritePool("Cards", CardPoolSize, GetCardSprite(), 0.72f);
            _chips = CreateSpritePool("Chips", ChipPoolSize, GetChipSprite(), 0.46f);
            _wheels = CreateSpritePool("RouletteWheels", WheelPoolSize, GetRouletteSprite(), RoulettePlacedScale);
            _lights = CreateSpritePool("MachineLights", LightPoolSize, GetGlowSprite(), 0.5f);
            _dice = CreateDicePool(DicePoolSize);
            _revenueLabels = CreateRevenueLabels(RevenueLabelPoolSize);
        }

        private List<SpriteItem> CreateSpritePool(string name, int count, Sprite sprite, float scale)
        {
            var list = new List<SpriteItem>(count);
            var rootObj = new GameObject(name);
            rootObj.transform.SetParent(_poolRoot, false);
            for (int i = 0; i < count; i++)
            {
                SpriteItem item = CreateSpriteItem(name + "_" + i, rootObj.transform, sprite, scale);
                list.Add(item);
            }
            return list;
        }

        private List<SpriteItem> CreateDicePool(int count)
        {
            var list = new List<SpriteItem>(count);
            var rootObj = new GameObject("Dice");
            rootObj.transform.SetParent(_poolRoot, false);
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = GetDiceSprite(i % 2);
                SpriteItem item = CreateSpriteItem("Die_" + i, rootObj.transform, sprite, 0.5f);
                list.Add(item);
            }
            return list;
        }

        private static SpriteItem CreateSpriteItem(string name, Transform parent, Sprite sprite, float scale)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Default";
            renderer.enabled = false;
            return new SpriteItem
            {
                Go = obj,
                Renderer = renderer,
                Active = false
            };
        }

        private List<RevenueLabel> CreateRevenueLabels(int count)
        {
            var list = new List<RevenueLabel>(count);
            var rootObj = new GameObject("RevenueLabels");
            rootObj.transform.SetParent(_poolRoot, false);
            for (int i = 0; i < count; i++)
            {
                var root = new GameObject("RevenueLabel_" + i);
                root.transform.SetParent(rootObj.transform, false);
                root.transform.localScale = new Vector3(LabelWorldScale, LabelWorldScale, 1f);
                var labelObj = new GameObject("Label");
                labelObj.transform.SetParent(root.transform, false);
                TextMeshPro label = labelObj.AddComponent<TextMeshPro>();
                label.fontSize = 2.2f;
                label.alignment = TextAlignmentOptions.Center;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                label.rectTransform.sizeDelta = new Vector2(10f, 3f);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                if (UiFontRegistry.BodyFont != null)
                {
                    label.font = UiFontRegistry.BodyFont;
                    if (UiFontRegistry.BodyFont.material != null) label.material = UiFontRegistry.BodyFont.material;
                }
                label.color = RevenueColor;
                label.text = "";
                Renderer labelRenderer = label.GetComponent<Renderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingLayerName = "Default";
                }
                root.SetActive(false);
                list.Add(new RevenueLabel
                {
                    Root = root,
                    Label = label,
                    Active = false
                });
            }
            return list;
        }

        private static void ResetSpritePool(List<SpriteItem> pool)
        {
            if (pool == null) return;
            for (int i = 0; i < pool.Count; i++)
            {
                SpriteItem item = pool[i];
                if (item == null) continue;
                item.Active = false;
                item.Elapsed = 0f;
                item.Delay = 0f;
                if (item.Renderer != null)
                {
                    item.Renderer.enabled = false;
                    item.Renderer.transform.localRotation = Quaternion.identity;
                }
            }
        }

        private void ResetLabelPool()
        {
            if (_revenueLabels == null) return;
            for (int i = 0; i < _revenueLabels.Count; i++)
            {
                RevenueLabel item = _revenueLabels[i];
                if (item == null) continue;
                item.Active = false;
                item.Elapsed = 0f;
                if (item.Root != null && item.Root.activeSelf) item.Root.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- kodla sprite

        private static Sprite GetCardSprite()
        {
            if (_cardSprite != null) return _cardSprite;
            const int w = 24;
            const int h = 16;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool cutCorner = (x == 0 || x == w - 1) && (y == 0 || y == h - 1);
                    if (cutCorner)
                    {
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                        continue;
                    }
                    bool border = x == 0 || y == 0 || x == w - 1 || y == h - 1;
                    if (x >= w / 2 - 2 && x <= w / 2 + 1 && y >= h / 2 - 2 && y <= h / 2 + 1)
                    {
                        texture.SetPixel(x, y, new Color(0.78f, 0.28f, 0.24f, 1f));
                        continue;
                    }
                    float v = border ? 0.84f : 1f;
                    texture.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            texture.Apply();
            _cardSprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _cardSprite.name = "table_life_card";
            return _cardSprite;
        }

        private static Sprite GetChipSprite()
        {
            if (_chipSprite != null) return _chipSprite;
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    bool ring = d > 7.0f && d < 8.6f;
                    float alpha = d <= 11.2f && !ring ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            _chipSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _chipSprite.name = "table_life_chip";
            return _chipSprite;
        }

        private static Sprite GetRouletteSprite()
        {
            if (_rouletteSprite != null) return _rouletteSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            const float radius = 30f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - center.x;
                    float dy = y + 0.5f - center.y;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d > radius || d < 4.5f || d > radius - 2f)
                    {
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                        continue;
                    }
                    double angle = Math.Atan2(dy, dx);
                    double sector = angle / (2.0 * Math.PI) * 8.0;
                    double frac = Math.Abs(sector - Math.Round(sector));
                    // 8 ince şeffaf jant teli: dönüş algısını verir.
                    if (frac < 0.06)
                    {
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                        continue;
                    }
                    texture.SetPixel(x, y, Color.white);
                }
            }
            texture.Apply();
            _rouletteSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 128f);
            _rouletteSprite.name = "table_life_roulette";
            return _rouletteSprite;
        }

        private static Sprite GetGlowSprite()
        {
            if (_glowSprite != null) return _glowSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float a = Mathf.Clamp01(1f - d / (size * 0.5f));
                    a = a * a;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            _glowSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _glowSprite.name = "table_life_glow";
            return _glowSprite;
        }

        private static Sprite GetDiceSprite(int variant)
        {
            if (_diceSprites == null) _diceSprites = new Sprite[2];
            int index = variant & 1;
            if (_diceSprites[index] != null) return _diceSprites[index];
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int[] pipX;
            int[] pipY;
            if (index == 0)
            {
                pipX = new[] { 7, 11, 15 };
                pipY = new[] { 7, 11, 15 };
            }
            else
            {
                pipX = new[] { 7, 15 };
                pipY = new[] { 7, 15 };
            }
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int bx = x - 3;
                    int by = y - 3;
                    bool outside = bx < 0 || bx > 17 || by < 0 || by > 17;
                    bool cutCorner = (bx == 0 || bx == 17) && (by == 0 || by == 17);
                    if (outside || cutCorner)
                    {
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));
                        continue;
                    }
                    bool pip = false;
                    for (int p = 0; p < pipX.Length; p++)
                    {
                        if (Math.Abs(x - pipX[p]) <= 1 && Math.Abs(y - pipY[p]) <= 1)
                        {
                            pip = true;
                            break;
                        }
                    }
                    if (pip)
                    {
                        texture.SetPixel(x, y, new Color(0.12f, 0.12f, 0.15f, 1f));
                        continue;
                    }
                    bool border = bx == 0 || bx == 17 || by == 0 || by == 17;
                    float v = border ? 0.82f : 1f;
                    texture.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = index == 0 ? "table_life_die_a" : "table_life_die_b";
            _diceSprites[index] = sprite;
            return sprite;
        }
    }
}
