using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Gece mekânı dünya VFX türü (P12 fx_venue_* 4x2 sayfaları).</summary>
    public enum VenueNightFxKind
    {
        LightPulse = 0,
        Coin = 1,
        Betslip = 2
    }

    /// <summary>Tek bir VFX oynatımının dünya yerleşimi (saf veri).</summary>
    public struct VenueNightFxPlacement
    {
        public VenueNightFxKind Kind;
        public float WorldX;
        public float WorldY;
        public float Scale;
        public float Alpha;
        public int SortingOrder;
    }

    /// <summary>
    /// INT-VENUE: gece açık fazında aralıklı oynatılan hafif dünya VFX'lerinin
    /// saf planlayıcısı. P12 sayfaları 1344x756, 4x2 = 8 kare (336x378 hücre);
    /// her döngüde bir ışık nabzı (zeminde, öğelerin altında) ve bir jeton
    /// (para/bahis fişi, dönüşümlü; karakterlerin üstünde, UI'ın altında) seçilir.
    /// Deterministik ve tek SpriteRenderer ile düşük maliyetlidir.
    /// </summary>
    public static class VenueNightFxPlanner
    {
        public const int SheetColumns = 4;
        public const int SheetRows = 2;
        public const int FrameCount = 8;
        public const int SheetWidth = 1344;
        public const int SheetHeight = 756;
        public const int FrameWidth = SheetWidth / SheetColumns;   // 336
        public const int FrameHeight = SheetHeight / SheetRows;    // 378

        public const float PulseDuration = 0.8f;
        public const float TokenDuration = 0.95f;
        public const float PulseIntervalMin = 4.2f;
        public const float PulseIntervalMax = 6.4f;
        public const float TokenIntervalMin = 3.0f;
        public const float TokenIntervalMax = 4.8f;
        public const float FirstPulseDelay = 1.2f;
        public const float FirstTokenDelay = 2.0f;

        // 336 px hücre, PPU 100 -> 3.36 wu; ölçekler okunabilir ama abartısız boy verir.
        public const float PulseScale = 0.72f;
        public const float CoinScale = 0.16f;
        public const float BetslipScale = 0.20f;
        public const float PulseAlpha = 0.55f;
        public const float TokenAlpha = 0.92f;
        public const float TokenLift = 0.32f;

        // Nabız zeminde kalır (FloorOrder + 200); jetonlar dünya öğelerinin/karakterlerin
        // üstünde ama UI tuvalinin (UiCanvasOrder) altındadır.
        public const int PulseSortingOrder = VenueSorting.FloorOrder + 200;
        public const int TokenSortingOrder = 500;

        private static readonly RoomKind[] PulseRoomPriority =
        {
            RoomKind.Stage,
            RoomKind.Bar,
            RoomKind.SlotSalon,
            RoomKind.MainHall
        };

        /// <summary>Kare indeksinin Unity doku (sol-alt köken) piksel dikdörtgeni.</summary>
        public static bool TryGetFrameRect(int frameIndex, out int x, out int y, out int width, out int height)
        {
            x = 0;
            y = 0;
            width = FrameWidth;
            height = FrameHeight;
            if (frameIndex < 0 || frameIndex >= FrameCount) return false;
            int rowFromTop = frameIndex / SheetColumns;
            int column = frameIndex % SheetColumns;
            x = column * FrameWidth;
            y = SheetHeight - (rowFromTop + 1) * FrameHeight;
            return true;
        }

        /// <summary>Geçen süre / toplam süreden 0..7 kare indeksi (dışarı taşarsa uçlara kelepçelenir).</summary>
        public static int FrameIndexAt(float elapsedSeconds, float durationSeconds)
        {
            if (durationSeconds <= 0.0001f) return FrameCount - 1;
            float t = elapsedSeconds / durationSeconds;
            if (t <= 0f) return 0;
            if (t >= 1f) return FrameCount - 1;
            int index = (int)(t * FrameCount);
            if (index < 0) index = 0;
            if (index >= FrameCount) index = FrameCount - 1;
            return index;
        }

        /// <summary>Oynatım sonrası bekleme süresi: gece/sıra hash'inden deterministik aralık.</summary>
        public static float NextInterval(bool pulse, int nightNumber, int sequence)
        {
            uint hash = VenueCrowdPlanner.StableHash("nightfx|" + (pulse ? "pulse" : "token")
                + "|" + nightNumber + "|" + sequence);
            float unit = (hash % 1000u) / 1000f;
            if (pulse) return PulseIntervalMin + (PulseIntervalMax - PulseIntervalMin) * unit;
            return TokenIntervalMin + (TokenIntervalMax - TokenIntervalMin) * unit;
        }

        /// <summary>İlk gecikme: oyun sırasındaki önceki geceden kalan desenle deterministik.</summary>
        public static float FirstDelay(bool pulse, int nightNumber)
        {
            uint hash = VenueCrowdPlanner.StableHash("nightfx|first|" + (pulse ? "pulse" : "token")
                + "|" + nightNumber);
            float unit = (hash % 1000u) / 1000f;
            float baseDelay = pulse ? FirstPulseDelay : FirstTokenDelay;
            return baseDelay + unit * 0.6f;
        }

        /// <summary>
        /// Bir VFX döngüsü: 1 ışık nabzı + 1 jeton (para/bahis fişi dönüşümlü).
        /// Konumlar basamak düzenindeki odaların içinden deterministik seçilir.
        /// </summary>
        public static List<VenueNightFxPlacement> BuildCyclePlacements(VenueTier tier, int nightNumber, int cycleIndex)
        {
            var result = new List<VenueNightFxPlacement>(2);
            VenueTier normalized = VenueLayoutDefaults.NormalizeTier(tier);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(normalized);
            if (layout == null || layout.Rooms == null || layout.Rooms.Length == 0) return result;

            // 1) Işık nabzı: odak odalardan (sahne > bar > slot salonu > ana salon) dönüşümlü.
            var anchors = new List<RoomLayout>();
            for (int p = 0; p < PulseRoomPriority.Length; p++)
            {
                for (int r = 0; r < layout.Rooms.Length; r++)
                {
                    if (layout.Rooms[r].Kind == PulseRoomPriority[p])
                    {
                        anchors.Add(layout.Rooms[r]);
                        break;
                    }
                }
            }
            if (anchors.Count == 0) anchors.Add(layout.Rooms[0]);
            int anchorIndex = PositiveMod(cycleIndex + nightNumber, anchors.Count);
            RoomLayout pulseRoom = anchors[anchorIndex];
            IsoWorldPosition pulsePos = IsometricGridMath.RoomFootprintCenterToWorld(
                pulseRoom.GridX, pulseRoom.GridY, 0, 0, Math.Max(1, pulseRoom.Width), Math.Max(1, pulseRoom.Height));
            result.Add(new VenueNightFxPlacement
            {
                Kind = VenueNightFxKind.LightPulse,
                WorldX = pulsePos.X,
                WorldY = pulsePos.Y,
                Scale = PulseScale,
                Alpha = PulseAlpha,
                SortingOrder = VenueSorting.ClampBelowUi(PulseSortingOrder)
            });

            // 2) Jeton: para / bahis fişi dönüşümlü, odalar içinde deterministik noktada.
            bool coin = PositiveMod(nightNumber + cycleIndex, 2) == 0;
            VenueNightFxKind tokenKind = coin ? VenueNightFxKind.Coin : VenueNightFxKind.Betslip;
            uint hash = VenueCrowdPlanner.StableHash("nightfx|token|" + nightNumber + "|" + cycleIndex
                + "|" + normalized);
            RoomLayout tokenRoom = layout.Rooms[(int)(hash % (uint)layout.Rooms.Length)];
            float u = ((hash / 7u) % 1000u) / 1000f;
            float v = ((hash / 7009u) % 1000u) / 1000f;
            float cellX = ClampFloat(0.5f + u * Math.Max(0.01f, tokenRoom.Width - 1f),
                0.35f, Math.Max(0.35f, tokenRoom.Width - 1.35f));
            float cellY = ClampFloat(0.5f + v * Math.Max(0.01f, tokenRoom.Height - 1f),
                0.35f, Math.Max(0.35f, tokenRoom.Height - 1.35f));
            float gridX = tokenRoom.GridX + cellX;
            float gridY = tokenRoom.GridY + cellY;
            float worldX = (gridX - gridY) * IsometricGridMath.CellSizeX * 0.5f;
            float worldY = -(gridX + gridY) * IsometricGridMath.CellSizeY * 0.5f + TokenLift;
            result.Add(new VenueNightFxPlacement
            {
                Kind = tokenKind,
                WorldX = worldX,
                WorldY = worldY,
                Scale = coin ? CoinScale : BetslipScale,
                Alpha = TokenAlpha,
                SortingOrder = VenueSorting.ClampBelowUi(TokenSortingOrder)
            });
            return result;
        }

        private static int PositiveMod(int value, int modulus)
        {
            if (modulus <= 0) return 0;
            int result = value % modulus;
            return result < 0 ? result + modulus : result;
        }

        private static float ClampFloat(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
