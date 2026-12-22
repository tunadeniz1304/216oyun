using System;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// M13 grid kit parça türleri (tools/art/grid_kit çıktısı ile bire bir).
    /// </summary>
    public enum VenueGridKitPieceKind
    {
        /// <summary>Hücre başına 1 zemin elması (128x64 px).</summary>
        Floor = 0,
        /// <summary>Arka-sol (kuzey-batı) duvar parçası; hücre (x0, y0+k), y yönünde uzanır.</summary>
        WallLeft = 1,
        /// <summary>Arka-sağ (kuzey-doğu) duvar parçası; hücre (x0+k, y0), x yönünde uzanır.</summary>
        WallRight = 2,
        /// <summary>Sol duvar dizisinin serbest ucu (son hücrenin sol köşesi).</summary>
        WallLeftEnd = 3,
        /// <summary>Sağ duvar dizisinin serbest ucu (son hücrenin sağ köşesi).</summary>
        WallRightEnd = 4,
        /// <summary>İç köşe kapağı; yalnız oda başlangıç hücresinin üst köşesinde.</summary>
        CornerInner = 5,
        /// <summary>Sol duvar kapı boşluğu segmenti; düz sol segmentin yerine geçer (aynı tuval/pivot).</summary>
        WallLeftDoor = 6,
        /// <summary>Sağ duvar kapı boşluğu segmenti; düz sağ segmentin yerine geçer (aynı tuval/pivot).</summary>
        WallRightDoor = 7
    }

    /// <summary>
    /// Tek bir kit parçasının sözleşmesi: tuval boyutu, pivot ve hücre merkezine göre
    /// pivotun dünya ofseti. Değerler grid_kit varsayılan ayarı (yükseklik 147 px,
    /// kalınlık 14 px) için <c>pivots.json</c> ile aynıdır.
    /// </summary>
    public struct VenueGridKitPieceSpec
    {
        public VenueGridKitPieceKind Kind;
        /// <summary>Dosya kökü (stil klasörü altında); sprite anahtarı = stil + "/" + bu ad.</summary>
        public string PartName;
        public int WidthPx;
        public int HeightPx;
        /// <summary>Pivot, sol-üst köşeden piksel (görüntü koordinatı: y aşağı).</summary>
        public int PivotXPx;
        public int PivotYPx;
        /// <summary>Referans hücrenin merkezinden pivotun dünya ofseti (wu).</summary>
        public float OffsetX;
        public float OffsetY;

        /// <summary>Unity normalize pivot X (0..1, soldan).</summary>
        public float PivotNormX { get { return (float)PivotXPx / WidthPx; } }
        /// <summary>Unity normalize pivot Y (0..1, alttan).</summary>
        public float PivotNormY { get { return (float)(HeightPx - PivotYPx) / HeightPx; } }
    }

    /// <summary>
    /// M13 Aşama 1 geometri sabitleri tek yerde (Unity'siz). PPU 128, hücre 1,0 x 0,5 wu
    /// = 128x64 px (<see cref="IsometricGridMath"/> ile aynı). Eski duvar sabitlerine
    /// (<c>VenueWallMetrics.WallRenderHeight</c> = 1,85, <c>VenueLayoutDefaults.WallHeightWorld</c> = 1,9)
    /// dokunulmaz; yeni yol kendi yüksekliğini buradan alır.
    /// </summary>
    public static class VenueGridKitMetrics
    {
        public const int PixelsPerUnit = 128;
        public const int CellWidthPx = 128;
        public const int CellHeightPx = 64;

        /// <summary>Duvarın kapak dahil toplam yüksekliği (px).</summary>
        public const int WallHeightPx = 147;
        /// <summary>Anma değeri 1,15 wu (= 147 px ≈ 1,1484 wu).</summary>
        public const float WallHeightWu = 1.15f;
        /// <summary>Duvar kalınlığı (yatay px); oda dışına (arkaya) taşar, zemin kısılmaz.</summary>
        public const int WallThicknessPx = 14;
        /// <summary>Duvar kalınlığı dünya birimi (wu): serbest uç parçaları elmas köşesinin bu kadar dışına taşar.</summary>
        public const float WallThicknessWu = (float)WallThicknessPx / PixelsPerUnit;

        /// <summary>Zemin elması 128x64, pivot merkez.</summary>
        public static readonly VenueGridKitPieceSpec Floor = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.Floor,
            PartName = "floor_tile",
            WidthPx = 128, HeightPx = 64, PivotXPx = 64, PivotYPx = 32,
            OffsetX = 0f, OffsetY = 0f
        };

        /// <summary>Sol duvar segmenti: taban çizgisinin (sol-üst elmas kenarı) orta noktası.</summary>
        public static readonly VenueGridKitPieceSpec WallLeft = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallLeft,
            PartName = "wall_left_seg",
            WidthPx = 92, HeightPx = 172, PivotXPx = 46, PivotYPx = 156,
            OffsetX = -0.25f, OffsetY = 0.125f
        };

        /// <summary>Sağ duvar segmenti: taban çizgisinin (sağ-üst elmas kenarı) orta noktası.</summary>
        public static readonly VenueGridKitPieceSpec WallRight = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallRight,
            PartName = "wall_right_seg",
            WidthPx = 92, HeightPx = 172, PivotXPx = 46, PivotYPx = 156,
            OffsetX = 0.25f, OffsetY = 0.125f
        };

        /// <summary>Sağ duvar kapı boşluğu segmenti: düz sağ segmentle aynı tuval ve pivot.</summary>
        public static readonly VenueGridKitPieceSpec WallRightDoor = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallRightDoor,
            PartName = "wall_right_door",
            WidthPx = 92, HeightPx = 172, PivotXPx = 46, PivotYPx = 156,
            OffsetX = 0.25f, OffsetY = 0.125f
        };

        /// <summary>Sol duvar kapı boşluğu segmenti: düz sol segmentle aynı tuval ve pivot.</summary>
        public static readonly VenueGridKitPieceSpec WallLeftDoor = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallLeftDoor,
            PartName = "wall_left_door",
            WidthPx = 92, HeightPx = 172, PivotXPx = 46, PivotYPx = 156,
            OffsetX = -0.25f, OffsetY = 0.125f
        };

        /// <summary>Sol serbest uç: son hücrenin sol köşesi, kalınlık yüzünün sağ-alt köşesi.</summary>
        public static readonly VenueGridKitPieceSpec WallLeftEnd = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallLeftEnd,
            PartName = "wall_left_end",
            WidthPx = 14, HeightPx = 140, PivotXPx = 14, PivotYPx = 140,
            OffsetX = -0.5f, OffsetY = 0f
        };

        /// <summary>Sağ serbest uç: son hücrenin sağ köşesi, kalınlık yüzünün sol-alt köşesi.</summary>
        public static readonly VenueGridKitPieceSpec WallRightEnd = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.WallRightEnd,
            PartName = "wall_right_end",
            WidthPx = 14, HeightPx = 140, PivotXPx = 0, PivotYPx = 140,
            OffsetX = 0.5f, OffsetY = 0f
        };

        /// <summary>İç köşe kapağı: hücre (0,0) üst köşesi.</summary>
        public static readonly VenueGridKitPieceSpec CornerInner = new VenueGridKitPieceSpec
        {
            Kind = VenueGridKitPieceKind.CornerInner,
            PartName = "corner_inner",
            WidthPx = 28, HeightPx = 147, PivotXPx = 14, PivotYPx = 147,
            OffsetX = 0f, OffsetY = 0.25f
        };

        public static VenueGridKitPieceSpec Get(VenueGridKitPieceKind kind)
        {
            switch (kind)
            {
                case VenueGridKitPieceKind.Floor: return Floor;
                case VenueGridKitPieceKind.WallLeft: return WallLeft;
                case VenueGridKitPieceKind.WallRight: return WallRight;
                case VenueGridKitPieceKind.WallLeftDoor: return WallLeftDoor;
                case VenueGridKitPieceKind.WallRightDoor: return WallRightDoor;
                case VenueGridKitPieceKind.WallLeftEnd: return WallLeftEnd;
                case VenueGridKitPieceKind.WallRightEnd: return WallRightEnd;
                case VenueGridKitPieceKind.CornerInner: return CornerInner;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    /// <summary>
    /// Grid kit çizim sırası sözleşmesi. Mevcut <see cref="VenueSorting"/> bandlarını yeniden
    /// kullanır, yeni band açmaz:
    /// zemin &lt; duvar &lt; eşya/karakter.
    /// <list type="bullet">
    /// <item>Zemin: <c>FloorOrder + (gx + gy)</c> (global hücre; eski renderer ile aynı).</item>
    /// <item>Duvar parçası: <c>WallOrder(gx + gy) + alt sıra</c> = -1000 + 10·(gx+gy) - 6 + alt sıra;
    /// parça kendi hücresinin diyagonalinden sıralanır (parça başına 1 hücre). Alt sıra: sol segment/kapı 0,
    /// sağ segment/kapı 1, iç köşe 2; serbest uçlar kendi segmentlerinin <see cref="VenueGridKitSorting.SubOrderEndBonus"/>
    /// (+1) üstündedir (sol uç 1, sağ uç 2) — uç, son segmentle aynı hücrede çakıştığından eşitlikte
    /// segmentin altında kalırsa uç yüzünün ilk sütunları yüz renginde görünürdü. Kapı boşluğu segmenti
    /// yerine geçtiği düz segmentin alt sırasını alır; böylece uç kapı hücresinde de onun üstünde kalır,
    /// kapı söve/lento sprite'ı da oda içeriğinin (kişi ofseti en az -2) altında kalır.</item>
    /// <item>Eşya: <c>ItemOrder(10·(farX+farY) + DiagonalTieBreak)</c> (oda ofseti dahil global diyagonal d').
    /// Oda içi yerel x-y &gt;= -9 (10x10'a kadar) iken eşya sırası en az 10·d' - 4'tür (tie-break -4).
    /// İç köşe parçası yalnız odanın ilk diyagonalindedir (orada en küçük eşya sırası ≥ 10·d_köşe + 0);
    /// köşe dışındaki en yüksek duvar parçası sağ uçtur (10·d - 4). Sağ uç ile eşya sırası yalnız
    /// <c>w = h = 10</c> odada, ekranın zıt iki ucundaki hücre çiftinde (sağ uç (w-1,0) ve eşya (0,h-1), aynı
    /// diyagonal) eşit olabilir; bu iki parça ekranda hiç çakışmaz. Diğer her durumda aynı veya daha öndeki
    /// diyagonaldeki (d' &gt;= d) her eşya/karakter (karakter ofseti en az -2) duvar parçasının üstünde çizilir.
    /// Sol duvar segmenti (alt sıra 0) için güvenli sınır x-y &gt;= -11'dir; sol uç (alt sıra 1) için
    /// x-y &gt;= -9'dur (h &lt;= 10; en büyük oda 10x10): 1x11+ odada uç, en uçtaki hücrenin eşyasıyla eşitlenir.</item>
    /// </list>
    /// Sol/sağ duvar ve uç/köşe parçaları piksel olarak ayrıktır (uç ile segment aynı hücrede ama uç
    /// yüzü segmentin üstüne biner: bu çift +1 ile sıralanır); diğer alt sıra farkları yalnız Unity'nin
    /// kararsız eşit-sıra davranışını deterministik yapar.
    /// </summary>
    public static class VenueGridKitSorting
    {
        public const int SubOrderLeft = 0;
        public const int SubOrderRight = 1;
        public const int SubOrderCorner = 2;

        /// <summary>
        /// Serbest uç parçası, son segmentle aynı hücrede olduğundan segmentin (kendi tarafındaki) alt
        /// sırasına eklenen deterministik pay: uç her zaman son segmentin üstünde çizilir.
        /// </summary>
        public const int SubOrderEndBonus = 1;

        public static int FloorOrder(int gridX, int gridY)
        {
            return VenueSorting.FloorOrder + gridX + gridY;
        }

        public static int WallPieceOrder(VenueGridKitPieceKind kind, int gridX, int gridY)
        {
            int sub;
            switch (kind)
            {
                case VenueGridKitPieceKind.WallLeft:
                case VenueGridKitPieceKind.WallLeftDoor:
                    sub = SubOrderLeft; break;
                case VenueGridKitPieceKind.WallLeftEnd:
                    sub = SubOrderLeft + SubOrderEndBonus; break;
                case VenueGridKitPieceKind.WallRight:
                case VenueGridKitPieceKind.WallRightDoor:
                    sub = SubOrderRight; break;
                case VenueGridKitPieceKind.WallRightEnd:
                    sub = SubOrderRight + SubOrderEndBonus; break;
                case VenueGridKitPieceKind.CornerInner:
                    sub = SubOrderCorner; break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), "Zemin için FloorOrder kullanın.");
            }
            return VenueSorting.ClampBelowUi(VenueSorting.WallOrder(gridX + gridY) + sub);
        }

        public static int PieceOrder(VenueGridKitPieceKind kind, int gridX, int gridY)
        {
            return kind == VenueGridKitPieceKind.Floor
                ? FloorOrder(gridX, gridY)
                : WallPieceOrder(kind, gridX, gridY);
        }
    }
}
