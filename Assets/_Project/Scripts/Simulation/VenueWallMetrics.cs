using System;
using System.Collections.Generic;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Tek bir duvar sprite'ının (rom_wall_{left,right}_t{1..3}_{damaged,painted,solid}_a)
    /// gerçek alpha>=128 içerik ölçümü. Ölçüler kaynak PNG'nin 1024x1024 tuvalindeki
    /// piksel değerleridir (görüntü koordinatı: x sağa, y aşağı; pivot 512,512).
    /// EditMode testi bu tabloyu PNG alpha bbox'ından yeniden ölçüp doğrular.
    /// </summary>
    public struct VenueWallSpriteMetric
    {
        public bool Left;
        public int Tier;
        public int State;
        /// <summary>alpha>=128 içerik genişliği (px).</summary>
        public float ContentWidthPx;
        /// <summary>Orta kolonda üst kenar ile taban çizgisi arasındaki yüz yüksekliği (px).</summary>
        public float FaceHeightPx;
        /// <summary>İçerik bbox ilk/son sütun indeksleri (kırpma için).</summary>
        public float ContentX0Px;
        public float ContentX1Px;
        /// <summary>Taban kenarı doğrusu: y_img(x) = BaseSlopeSigned * x + BaseIntercept.</summary>
        public float BaseSlopeSigned;
        public float BaseIntercept;
        /// <summary>Taban çizgisinin x=512 (pivot) sütunundaki sprite-yerel Y değeri (wu).</summary>
        public float BaseLocalY;
        /// <summary>|taban eğimi| (ekran eğimi 0.5'e eşlenir).</summary>
        public float AbsSlope { get { return Math.Abs(BaseSlopeSigned); } }
        /// <summary>Pivot sütunundaki taban piksel satırı (görüntü koordinatı).</summary>
        public float BaseImageYAtPivot { get { return BaseSlopeSigned * 512f + BaseIntercept; } }
        public float BaseImageYAt(float columnIndex)
        {
            return BaseSlopeSigned * columnIndex + BaseIntercept;
        }
    }

    /// <summary>Duvar paneli kırpma/ölçek planı (saf veri; renderer ve testler aynı formülü kullanır).</summary>
    public struct VenueWallPanelPlan
    {
        public VenueWallSpriteMetric Metric;
        public float TargetHeight;
        public float ScaleX;
        public float ScaleY;
        /// <summary>Hedef yükseklikte tam bir panelin doğal genişliği (wu).</summary>
        public float NaturalWidthWu;
        public int PanelCount;
        /// <summary>Eşit panel genişliği (wu) = span / PanelCount; taban çizgisi boyunca boşluksuz.</summary>
        public float PieceLenWu;
        /// <summary>Her panelin sprite içeriğinden yatay kırpılacak genişliği (px).</summary>
        public float CropWidthPx;
        public float SpanWu;
        public float RenderedHeightWu;
    }

    /// <summary>
    /// Duvar sprite'ı gerçek içerik ölçüm tablosu ve panel geometrisi.
    /// Sabit 449x422 / 688x500 / eğim 0.441 varsayımları yalnız T1 solid'e uyuyordu;
    /// bu tablo 18 sprite'ın tamamı için ölçülen genişlik/yüz yüksekliği/eğim/taban
    /// offsetini kullanır. Panel yüksekliği sabit tutulur (1.85 wu), yatayda panel
    /// sprite'tan kırpılır: bindirme/boşluk 0, üst ray ve taban kesintisiz.
    /// </summary>
    public static class VenueWallMetrics
    {
        public const float TextureSizePx = 1024f;
        public const float PivotColumnPx = 512f;
        public const float PixelsPerUnit = 128f;
        /// <summary>Tüm tier/state duvar panelleri için ortak ekran yüksekliği (wu).</summary>
        public const float WallRenderHeight = 1.85f;

        private static readonly VenueWallSpriteMetric[] Table =
        {
            // Left, Tier, State, W, F, x0, x1, BaseSlopeSigned, BaseIntercept, BaseLocalY
            new VenueWallSpriteMetric { Left = true, Tier = 1, State = 0, ContentWidthPx = 746f, FaceHeightPx = 515.01f, ContentX0Px = 138f, ContentX1Px = 883f, BaseSlopeSigned = -0.4884f, BaseIntercept = 1018.21f, BaseLocalY = -2.0009f },
            new VenueWallSpriteMetric { Left = true, Tier = 1, State = 1, ContentWidthPx = 614f, FaceHeightPx = 451.08f, ContentX0Px = 205f, ContentX1Px = 818f, BaseSlopeSigned = -0.5221f, BaseIntercept = 996.65f, BaseLocalY = -1.6985f },
            new VenueWallSpriteMetric { Left = true, Tier = 1, State = 2, ContentWidthPx = 689f, FaceHeightPx = 505.66f, ContentX0Px = 169f, ContentX1Px = 857f, BaseSlopeSigned = -0.5028f, BaseIntercept = 1020.74f, BaseLocalY = -1.9626f },
            new VenueWallSpriteMetric { Left = true, Tier = 2, State = 0, ContentWidthPx = 684f, FaceHeightPx = 459.91f, ContentX0Px = 167f, ContentX1Px = 850f, BaseSlopeSigned = -0.5083f, BaseIntercept = 998.08f, BaseLocalY = -1.7640f },
            new VenueWallSpriteMetric { Left = true, Tier = 2, State = 1, ContentWidthPx = 708f, FaceHeightPx = 452.19f, ContentX0Px = 154f, ContentX1Px = 861f, BaseSlopeSigned = -0.5148f, BaseIntercept = 998.47f, BaseLocalY = -1.7411f },
            new VenueWallSpriteMetric { Left = true, Tier = 2, State = 2, ContentWidthPx = 720f, FaceHeightPx = 457.93f, ContentX0Px = 153f, ContentX1Px = 872f, BaseSlopeSigned = -0.5087f, BaseIntercept = 998.34f, BaseLocalY = -1.7649f },
            new VenueWallSpriteMetric { Left = true, Tier = 3, State = 0, ContentWidthPx = 608f, FaceHeightPx = 553.33f, ContentX0Px = 210f, ContentX1Px = 817f, BaseSlopeSigned = -0.4998f, BaseIntercept = 1047.11f, BaseLocalY = -2.1805f },
            new VenueWallSpriteMetric { Left = true, Tier = 3, State = 1, ContentWidthPx = 649f, FaceHeightPx = 551.11f, ContentX0Px = 188f, ContentX1Px = 836f, BaseSlopeSigned = -0.5043f, BaseIntercept = 1044.78f, BaseLocalY = -2.1448f },
            new VenueWallSpriteMetric { Left = true, Tier = 3, State = 2, ContentWidthPx = 566f, FaceHeightPx = 580.35f, ContentX0Px = 229f, ContentX1Px = 794f, BaseSlopeSigned = -0.4939f, BaseIntercept = 1056.35f, BaseLocalY = -2.2767f },
            new VenueWallSpriteMetric { Left = false, Tier = 1, State = 0, ContentWidthPx = 615f, FaceHeightPx = 483.42f, ContentX0Px = 204f, ContentX1Px = 818f, BaseSlopeSigned = 0.5159f, BaseIntercept = 489.05f, BaseLocalY = -1.8839f },
            new VenueWallSpriteMetric { Left = false, Tier = 1, State = 1, ContentWidthPx = 628f, FaceHeightPx = 485.11f, ContentX0Px = 198f, ContentX1Px = 825f, BaseSlopeSigned = 0.5259f, BaseIntercept = 488.76f, BaseLocalY = -1.9217f },
            new VenueWallSpriteMetric { Left = false, Tier = 1, State = 2, ContentWidthPx = 450f, FaceHeightPx = 420.56f, ContentX0Px = 287f, ContentX1Px = 736f, BaseSlopeSigned = 0.5204f, BaseIntercept = 456.48f, BaseLocalY = -1.6478f },
            new VenueWallSpriteMetric { Left = false, Tier = 2, State = 0, ContentWidthPx = 690f, FaceHeightPx = 501.53f, ContentX0Px = 167f, ContentX1Px = 856f, BaseSlopeSigned = 0.5258f, BaseIntercept = 493.99f, BaseLocalY = -1.9628f },
            new VenueWallSpriteMetric { Left = false, Tier = 2, State = 1, ContentWidthPx = 690f, FaceHeightPx = 499.66f, ContentX0Px = 167f, ContentX1Px = 856f, BaseSlopeSigned = 0.5239f, BaseIntercept = 492.81f, BaseLocalY = -1.9457f },
            new VenueWallSpriteMetric { Left = false, Tier = 2, State = 2, ContentWidthPx = 739f, FaceHeightPx = 423.84f, ContentX0Px = 142f, ContentX1Px = 880f, BaseSlopeSigned = 0.5081f, BaseIntercept = 459.77f, BaseLocalY = -1.6237f },
            new VenueWallSpriteMetric { Left = false, Tier = 3, State = 0, ContentWidthPx = 391f, FaceHeightPx = 675.86f, ContentX0Px = 316f, ContentX1Px = 706f, BaseSlopeSigned = 0.5260f, BaseIntercept = 584.92f, BaseLocalY = -2.6744f },
            new VenueWallSpriteMetric { Left = false, Tier = 3, State = 1, ContentWidthPx = 616f, FaceHeightPx = 580.38f, ContentX0Px = 201f, ContentX1Px = 816f, BaseSlopeSigned = 0.5031f, BaseIntercept = 554.90f, BaseLocalY = -2.3478f },
            new VenueWallSpriteMetric { Left = false, Tier = 3, State = 2, ContentWidthPx = 640f, FaceHeightPx = 530.62f, ContentX0Px = 189f, ContentX1Px = 828f, BaseSlopeSigned = 0.5112f, BaseIntercept = 514.92f, BaseLocalY = -2.0678f }
        };

        private static readonly Dictionary<int, VenueWallSpriteMetric> ByKey = BuildIndex();

        private static Dictionary<int, VenueWallSpriteMetric> BuildIndex()
        {
            var map = new Dictionary<int, VenueWallSpriteMetric>();
            for (int i = 0; i < Table.Length; i++)
            {
                VenueWallSpriteMetric m = Table[i];
                map[Key(m.Left, m.Tier, m.State)] = m;
            }
            return map;
        }

        private static int Key(bool left, int tier, int state)
        {
            int t = tier < 1 ? 1 : (tier > 3 ? 3 : tier);
            int s = state < 0 ? 0 : (state > 2 ? 2 : state);
            return (left ? 100 : 0) + t * 10 + s;
        }

        public static VenueWallSpriteMetric[] All()
        {
            var copy = new VenueWallSpriteMetric[Table.Length];
            Array.Copy(Table, copy, Table.Length);
            return copy;
        }

        public static VenueWallSpriteMetric Get(bool left, int tier, int state)
        {
            VenueWallSpriteMetric metric;
            if (ByKey.TryGetValue(Key(left, tier, state), out metric)) return metric;
            return Table[0];
        }

        /// <summary>Hedef yükseklikte tam bir panelin doğal genişliği (wu).</summary>
        public static float NaturalWidth(float contentWidthPx, float faceHeightPx, float absSlope, float heightWu)
        {
            if (faceHeightPx <= 0.01f || absSlope <= 0.001f) return 1f;
            float scaleY = heightWu * PixelsPerUnit / faceHeightPx;
            float scaleX = scaleY * absSlope / 0.5f;
            return contentWidthPx / PixelsPerUnit * scaleX;
        }

        /// <summary>Verilen segment uzunluğu için panel/kırpma planını hesaplar.</summary>
        public static VenueWallPanelPlan PlanSegment(VenueWallSpriteMetric metric, float spanWu, float heightWu)
        {
            var plan = new VenueWallPanelPlan();
            plan.Metric = metric;
            plan.TargetHeight = heightWu;
            plan.SpanWu = spanWu;
            float absSlope = metric.AbsSlope > 0.001f ? metric.AbsSlope : 0.5f;
            float faceH = metric.FaceHeightPx > 1f ? metric.FaceHeightPx : 420f;
            float widthPx = metric.ContentWidthPx > 1f ? metric.ContentWidthPx : 450f;
            plan.ScaleY = heightWu * PixelsPerUnit / faceH;
            // Ekran eğimi 0.5: worldSlope = imgSlope * scaleY/scaleX = 0.5 → scaleX = scaleY*absSlope/0.5.
            plan.ScaleX = plan.ScaleY * absSlope / 0.5f;
            plan.NaturalWidthWu = widthPx / PixelsPerUnit * plan.ScaleX;
            int count = 1;
            if (plan.NaturalWidthWu > 0.01f && spanWu > 0f)
            {
                count = (int)Math.Ceiling(spanWu / plan.NaturalWidthWu - 0.0001f);
                if (count < 1) count = 1;
            }
            plan.PanelCount = count;
            plan.PieceLenWu = spanWu / count;
            plan.CropWidthPx = plan.PieceLenWu * PixelsPerUnit / plan.ScaleX;
            if (plan.CropWidthPx > widthPx) plan.CropWidthPx = widthPx;
            if (plan.CropWidthPx < 1f) plan.CropWidthPx = 1f;
            plan.RenderedHeightWu = faceH * plan.ScaleY / PixelsPerUnit;
            return plan;
        }

        /// <summary>Kırpılan panelin sprite içindeki sol kenarı (px). startAnchored duvar başlangıç postunu korur.</summary>
        public static float CropStartPx(VenueWallSpriteMetric metric, float cropWidthPx, bool leftWall, bool startAnchored)
        {
            float contentStart = metric.ContentX0Px;
            float contentEnd = metric.ContentX1Px + 1f;
            bool anchorAtContentStart = leftWall ? !startAnchored : startAnchored;
            return anchorAtContentStart ? contentStart : contentEnd - cropWidthPx;
        }

        /// <summary>Kırpılmış sprite pivotunun normalize Y'si (taban çizgisi kırpma merkezinde).</summary>
        public static float CropPivotYNormalized(VenueWallSpriteMetric metric, float cropStartPx, float cropWidthPx)
        {
            float centerColumn = cropStartPx + cropWidthPx * 0.5f - 0.5f;
            float baseYImage = metric.BaseImageYAt(centerColumn);
            float baseYTexture = TextureSizePx - (baseYImage + 0.5f);
            return baseYTexture / TextureSizePx;
        }
    }
}
