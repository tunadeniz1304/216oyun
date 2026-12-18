using System;
using System.Collections.Generic;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// UI-G3 ortak "oyun parçacıkları" kümesi: küçük vektör ikonlar (tik, ünlem,
    /// çanta, yıldız, maske, bina, masa, kart, koltuk, bitki, kalkan, kilit ...),
    /// yuvarlak madalyon zemini ve 9-slice yuvarlak kart sprite'ı.
    ///
    /// Neden çalışma anında çiziliyor? (a) SceneBuilder editörde çalışır ve
    /// ürettiği Sprite sahneye serileşmez; (b) yeni PNG + .meta import turu
    /// gerektirmeden palet değişince ikonlar aynı kalır. Bu yüzden görünüm
    /// bileşenleri (PlanPanelController, ObjectivesCardView, ToastView,
    /// BuildCatalogView) ikonları Awake/Resolve sırasında buradan ister.
    ///
    /// Sınıf aynı zamanda saf (Unity nesnesi üretmeyen) sınıflama yardımcılarını
    /// taşır: toast türü -> ikon, hedef satırı metni -> ikon, "$188 / $500"
    /// metni -> ilerleme oranı. EditMode testleri bu saf fonksiyonları sürer.
    /// </summary>
    public static class UiGameBits
    {
        /// <summary>Üretilen ikon dokusunun kenarı (px). 16–30 px kullanımda keskindir.</summary>
        public const int IconPixels = 64;

        /// <summary>Kenar yumuşatma için iç çizim çarpanı (256x256 çizip 64'e indirir).</summary>
        private const int Supersample = 4;

        /// <summary>Madalyon/çip ikonlarının görünür kenarı (px).</summary>
        public const float MedallionSize = 18f;
        public const float LedgerIconSize = 16f;
        public const float TabIconSize = 18f;
        public const float SecondaryTabIconSize = 16f;
        public const float ObjectiveIconSize = 22f;
        public const float ToastMedallionSize = 28f;

        public enum UiGameIcon
        {
            Check = 0,
            Warning = 1,
            Info = 2,
            Error = 3,
            Lock = 4,
            Guests = 5,
            Revenue = 6,
            Net = 7,
            Bag = 8,
            Star = 9,
            Mask = 10,
            Building = 11,
            Door = 12,
            Table = 13,
            Cards = 14,
            Chair = 15,
            Plant = 16,
            Shield = 17,
            Wrench = 18,
            Staff = 19,
            Finance = 20,
            Map = 21,
            Trash = 22,
            Sparkle = 23
        }

        private static readonly Dictionary<UiGameIcon, Sprite> _icons =
            new Dictionary<UiGameIcon, Sprite>();
        private static readonly Dictionary<int, Sprite> _circleSprites = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, Sprite> _roundedSprites = new Dictionary<int, Sprite>();

        private static readonly Color32 Glyph = new Color32(255, 255, 255, 255);

        /// <summary>Uyarı madalyonu: krem kart üstünde 3:1 üzeri kontrastlı amber.</summary>
        private static readonly Color WarningMedal = new Color32(0xB8, 0x79, 0x1F, 0xFF);

        // ------------------------------------------------------------------
        // Sprite üretimi
        // ------------------------------------------------------------------

        /// <summary>Beyaz (tint'e hazır) vektör ikon sprite'ı; sonuç önbelleklenir.</summary>
        public static Sprite Icon(UiGameIcon kind)
        {
            Sprite cached;
            if (_icons.TryGetValue(kind, out cached) && cached != null) return cached;
            Sprite sprite = BuildIcon(kind);
            _icons[kind] = sprite;
            return sprite;
        }

        /// <summary>Daire madalyon zemini (beyaz; Image.color ile boyanır).</summary>
        public static Sprite Circle()
        {
            return CircleSprite(IconPixels);
        }

        public static Sprite CircleSprite(int pixels)
        {
            int size = Mathf.Clamp(pixels, 8, 256);
            Sprite cached;
            if (_circleSprites.TryGetValue(size, out cached) && cached != null) return cached;
            var raster = new Raster(size * 2);
            raster.FillCircle(size, size, size * 0.96f, Glyph);
            Sprite sprite = MakeSprite(raster.Downsample(2), "ui_g_circle_" + size, Vector4.zero);
            _circleSprites[size] = sprite;
            return sprite;
        }

        /// <summary>
        /// 9-slice yuvarlak köşeli kart (krem zemin; Image.color ile boyanır).
        /// Toast kartı ve küçük "chip" yüzeyleri bu sprite'ı Sliced olarak kullanır.
        /// </summary>
        public static Sprite Rounded(int cornerRadius)
        {
            int radius = Mathf.Clamp(cornerRadius, 4, 40);
            Sprite cached;
            if (_roundedSprites.TryGetValue(radius, out cached) && cached != null) return cached;
            int body = radius * 4;
            var raster = new Raster(body * 2);
            raster.FillRoundRect(0f, 0f, body * 2f, body * 2f, radius * 2f, Glyph);
            var border = new Vector4(radius, radius, radius, radius);
            Sprite sprite = MakeSprite(raster.Downsample(2), "ui_g_round_" + radius, border);
            _roundedSprites[radius] = sprite;
            return sprite;
        }

        private static Sprite BuildIcon(UiGameIcon kind)
        {
            int size = IconPixels * Supersample;
            var raster = new Raster(size);
            switch (kind)
            {
                case UiGameIcon.Check: DrawCheck(raster); break;
                case UiGameIcon.Warning: DrawWarning(raster); break;
                case UiGameIcon.Info: DrawInfo(raster); break;
                case UiGameIcon.Error: DrawError(raster); break;
                case UiGameIcon.Lock: DrawLock(raster); break;
                case UiGameIcon.Guests: DrawGuests(raster); break;
                case UiGameIcon.Revenue: DrawRevenue(raster); break;
                case UiGameIcon.Net: DrawNet(raster); break;
                case UiGameIcon.Bag: DrawBag(raster); break;
                case UiGameIcon.Star: DrawStar(raster); break;
                case UiGameIcon.Mask: DrawMask(raster); break;
                case UiGameIcon.Building: DrawBuilding(raster); break;
                case UiGameIcon.Door: DrawDoor(raster); break;
                case UiGameIcon.Table: DrawTable(raster); break;
                case UiGameIcon.Cards: DrawCards(raster); break;
                case UiGameIcon.Chair: DrawChair(raster); break;
                case UiGameIcon.Plant: DrawPlant(raster); break;
                case UiGameIcon.Shield: DrawShield(raster); break;
                case UiGameIcon.Wrench: DrawWrench(raster); break;
                case UiGameIcon.Staff: DrawStaff(raster); break;
                case UiGameIcon.Finance: DrawFinance(raster); break;
                case UiGameIcon.Map: DrawMap(raster); break;
                case UiGameIcon.Trash: DrawTrash(raster); break;
                default: DrawSparkle(raster); break;
            }
            return MakeSprite(raster.Downsample(Supersample), "ui_g_icon_" + kind.ToString().ToLowerInvariant(),
                Vector4.zero);
        }

        private static Sprite MakeSprite(Raster raster, string name, Vector4 border)
        {
            var texture = new Texture2D(raster.Size, raster.Size, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixels32(raster.Pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, raster.Size, raster.Size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // ------------------------------------------------------------------
        // İkon çizimleri (normalize 0..1, y aşağı; kalın ve okunur silüetler)
        // ------------------------------------------------------------------

        private static void DrawCheck(Raster r)
        {
            float s = r.Size;
            r.StrokeLine(0.17f * s, 0.54f * s, 0.40f * s, 0.77f * s, 0.15f * s, Glyph);
            r.StrokeLine(0.40f * s, 0.77f * s, 0.85f * s, 0.24f * s, 0.15f * s, Glyph);
        }

        private static void DrawWarning(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.42f * s, 0.14f * s, 0.58f * s, 0.62f * s, 0.08f * s, Glyph);
            r.FillCircle(0.50f * s, 0.79f * s, 0.10f * s, Glyph);
        }

        private static void DrawInfo(Raster r)
        {
            float s = r.Size;
            r.FillCircle(0.50f * s, 0.19f * s, 0.10f * s, Glyph);
            r.FillRoundRect(0.42f * s, 0.34f * s, 0.58f * s, 0.84f * s, 0.08f * s, Glyph);
        }

        private static void DrawError(Raster r)
        {
            float s = r.Size;
            r.StrokeLine(0.24f * s, 0.24f * s, 0.76f * s, 0.76f * s, 0.15f * s, Glyph);
            r.StrokeLine(0.76f * s, 0.24f * s, 0.24f * s, 0.76f * s, 0.15f * s, Glyph);
        }

        private static void DrawLock(Raster r)
        {
            float s = r.Size;
            r.StrokeArc(0.50f * s, 0.44f * s, 0.24f * s, 0.09f * s, 180f, 360f, Glyph);
            r.FillRoundRect(0.20f * s, 0.42f * s, 0.80f * s, 0.88f * s, 0.10f * s, Glyph);
            r.EraseCircle(0.50f * s, 0.63f * s, 0.07f * s);
            r.EraseRoundRect(0.46f * s, 0.63f * s, 0.54f * s, 0.76f * s, 0.03f * s);
        }

        private static void DrawGuests(Raster r)
        {
            float s = r.Size;
            r.FillCircle(0.50f * s, 0.28f * s, 0.17f * s, Glyph);
            r.FillRoundRect(0.24f * s, 0.50f * s, 0.76f * s, 0.90f * s, 0.24f * s, Glyph);
        }

        private static void DrawRevenue(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.06f * s, 0.26f * s, 0.94f * s, 0.74f * s, 0.10f * s, Glyph);
            r.EraseCircle(0.50f * s, 0.50f * s, 0.16f * s);
            r.FillRoundRect(0.46f * s, 0.32f * s, 0.54f * s, 0.68f * s, 0.04f * s, Glyph);
        }

        private static void DrawNet(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.10f * s, 0.60f * s, 0.90f * s, 0.76f * s, 0.08f * s, Glyph);
            r.FillRoundRect(0.16f * s, 0.42f * s, 0.84f * s, 0.58f * s, 0.08f * s, Glyph);
            r.FillRoundRect(0.22f * s, 0.24f * s, 0.78f * s, 0.40f * s, 0.08f * s, Glyph);
        }

        private static void DrawBag(Raster r)
        {
            float s = r.Size;
            r.FillCircle(0.50f * s, 0.60f * s, 0.34f * s, Glyph);
            var knot = new[]
            {
                new Vector2(0.34f * s, 0.30f * s), new Vector2(0.66f * s, 0.30f * s),
                new Vector2(0.58f * s, 0.14f * s), new Vector2(0.42f * s, 0.14f * s)
            };
            r.FillPoly(knot, Glyph);
            r.EraseRoundRect(0.46f * s, 0.42f * s, 0.54f * s, 0.80f * s, 0.03f * s);
            r.EraseRoundRect(0.40f * s, 0.52f * s, 0.60f * s, 0.60f * s, 0.03f * s);
        }

        private static void DrawStar(Raster r)
        {
            float s = r.Size;
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                float radius = (i % 2 == 0 ? 0.46f : 0.20f) * s;
                points[i] = new Vector2(0.5f * s + Mathf.Cos(angle) * radius,
                    0.52f * s + Mathf.Sin(angle) * radius);
            }
            r.FillPoly(points, Glyph);
        }

        private static void DrawSparkle(Raster r)
        {
            float s = r.Size;
            var points = new Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float angle = (-90f + i * 45f) * Mathf.Deg2Rad;
                float radius = (i % 2 == 0 ? 0.48f : 0.12f) * s;
                points[i] = new Vector2(0.5f * s + Mathf.Cos(angle) * radius,
                    0.5f * s + Mathf.Sin(angle) * radius);
            }
            r.FillPoly(points, Glyph);
        }

        private static void DrawMask(Raster r)
        {
            float s = r.Size;
            var band = new[]
            {
                new Vector2(0.06f * s, 0.38f * s), new Vector2(0.94f * s, 0.38f * s),
                new Vector2(0.84f * s, 0.70f * s), new Vector2(0.50f * s, 0.60f * s),
                new Vector2(0.16f * s, 0.70f * s)
            };
            r.FillPoly(band, Glyph);
            r.EraseCircle(0.31f * s, 0.50f * s, 0.10f * s);
            r.EraseCircle(0.69f * s, 0.50f * s, 0.10f * s);
        }

        private static void DrawBuilding(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.16f * s, 0.16f * s, 0.84f * s, 0.90f * s, 0.06f * s, Glyph);
            r.EraseRoundRect(0.24f * s, 0.24f * s, 0.36f * s, 0.36f * s, 0.02f * s);
            r.EraseRoundRect(0.40f * s, 0.24f * s, 0.52f * s, 0.36f * s, 0.02f * s);
            r.EraseRoundRect(0.56f * s, 0.24f * s, 0.68f * s, 0.36f * s, 0.02f * s);
            r.EraseRoundRect(0.24f * s, 0.42f * s, 0.36f * s, 0.54f * s, 0.02f * s);
            r.EraseRoundRect(0.56f * s, 0.42f * s, 0.68f * s, 0.54f * s, 0.02f * s);
            r.EraseRoundRect(0.42f * s, 0.66f * s, 0.58f * s, 0.90f * s, 0.03f * s);
        }

        private static void DrawDoor(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.24f * s, 0.12f * s, 0.76f * s, 0.90f * s, 0.06f * s, Glyph);
            r.EraseRoundRect(0.32f * s, 0.22f * s, 0.68f * s, 0.44f * s, 0.03f * s);
            r.EraseCircle(0.62f * s, 0.62f * s, 0.05f * s);
        }

        private static void DrawTable(Raster r)
        {
            float s = r.Size;
            var top = new[]
            {
                new Vector2(0.50f * s, 0.16f * s), new Vector2(0.94f * s, 0.36f * s),
                new Vector2(0.50f * s, 0.56f * s), new Vector2(0.06f * s, 0.36f * s)
            };
            r.FillPoly(top, Glyph);
            r.StrokeLine(0.24f * s, 0.44f * s, 0.30f * s, 0.86f * s, 0.07f * s, Glyph);
            r.StrokeLine(0.76f * s, 0.44f * s, 0.70f * s, 0.86f * s, 0.07f * s, Glyph);
            r.StrokeLine(0.50f * s, 0.54f * s, 0.50f * s, 0.88f * s, 0.06f * s, Glyph);
        }

        private static void DrawCards(Raster r)
        {
            float s = r.Size;
            var back = RotateRect(0.30f * s, 0.52f * s, 0.44f * s, 0.62f * s, -18f);
            r.FillPoly(back, Glyph);
            var front = RotateRect(0.62f * s, 0.46f * s, 0.44f * s, 0.62f * s, 12f);
            r.FillPoly(front, Glyph);
            r.EraseCircle(0.62f * s, 0.44f * s, 0.09f * s);
        }

        private static Vector2[] RotateRect(float cx, float cy, float w, float h, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            var offsets = new[]
            {
                new Vector2(-w * 0.5f, -h * 0.5f), new Vector2(w * 0.5f, -h * 0.5f),
                new Vector2(w * 0.5f, h * 0.5f), new Vector2(-w * 0.5f, h * 0.5f)
            };
            var result = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                result[i] = new Vector2(cx + offsets[i].x * cos - offsets[i].y * sin,
                    cy + offsets[i].x * sin + offsets[i].y * cos);
            }
            return result;
        }

        private static void DrawChair(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.24f * s, 0.14f * s, 0.76f * s, 0.52f * s, 0.10f * s, Glyph);
            r.FillRoundRect(0.14f * s, 0.50f * s, 0.86f * s, 0.68f * s, 0.09f * s, Glyph);
            r.FillRoundRect(0.20f * s, 0.68f * s, 0.30f * s, 0.88f * s, 0.04f * s, Glyph);
            r.FillRoundRect(0.70f * s, 0.68f * s, 0.80f * s, 0.88f * s, 0.04f * s, Glyph);
        }

        private static void DrawPlant(Raster r)
        {
            float s = r.Size;
            r.FillEllipse(0.50f * s, 0.30f * s, 0.13f * s, 0.22f * s, Glyph);
            r.FillEllipse(0.30f * s, 0.42f * s, 0.16f * s, 0.12f * s, Glyph);
            r.FillEllipse(0.70f * s, 0.42f * s, 0.16f * s, 0.12f * s, Glyph);
            r.FillRoundRect(0.42f * s, 0.50f * s, 0.58f * s, 0.60f * s, 0.03f * s, Glyph);
            var pot = new[]
            {
                new Vector2(0.24f * s, 0.60f * s), new Vector2(0.76f * s, 0.60f * s),
                new Vector2(0.66f * s, 0.90f * s), new Vector2(0.34f * s, 0.90f * s)
            };
            r.FillPoly(pot, Glyph);
        }

        private static void DrawShield(Raster r)
        {
            float s = r.Size;
            var shield = new[]
            {
                new Vector2(0.50f * s, 0.08f * s), new Vector2(0.88f * s, 0.24f * s),
                new Vector2(0.80f * s, 0.66f * s), new Vector2(0.50f * s, 0.92f * s),
                new Vector2(0.20f * s, 0.66f * s), new Vector2(0.12f * s, 0.24f * s)
            };
            r.FillPoly(shield, Glyph);
            r.EraseCircle(0.50f * s, 0.50f * s, 0.16f * s);
            r.FillRoundRect(0.46f * s, 0.24f * s, 0.54f * s, 0.72f * s, 0.04f * s, Glyph);
        }

        private static void DrawWrench(Raster r)
        {
            float s = r.Size;
            r.StrokeLine(0.30f * s, 0.72f * s, 0.70f * s, 0.30f * s, 0.16f * s, Glyph);
            r.StrokeArc(0.72f * s, 0.26f * s, 0.20f * s, 0.10f * s, 30f, 300f, Glyph);
            r.EraseCircle(0.36f * s, 0.78f * s, 0.06f * s);
        }

        private static void DrawStaff(Raster r)
        {
            float s = r.Size;
            // Arkadaki (sağ üst, daha küçük) figür.
            r.FillCircle(0.70f * s, 0.26f * s, 0.115f * s, Glyph);
            r.FillRoundRect(0.55f * s, 0.44f * s, 0.93f * s, 0.80f * s, 0.14f * s, Glyph);
            // Öndeki (sol alt, daha büyük) figür; silüetler ince bir boşlukla ayrılır.
            r.FillCircle(0.32f * s, 0.38f * s, 0.155f * s, Glyph);
            r.FillRoundRect(0.10f * s, 0.58f * s, 0.58f * s, 0.92f * s, 0.17f * s, Glyph);
        }

        private static void DrawFinance(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.06f * s, 0.30f * s, 0.74f * s, 0.72f * s, 0.06f * s, Glyph);
            r.EraseRoundRect(0.14f * s, 0.38f * s, 0.66f * s, 0.64f * s, 0.03f * s);
            r.FillRoundRect(0.30f * s, 0.46f * s, 0.50f * s, 0.56f * s, 0.03f * s, Glyph);
            r.FillCircle(0.76f * s, 0.68f * s, 0.22f * s, Glyph);
            r.EraseRoundRect(0.73f * s, 0.54f * s, 0.79f * s, 0.82f * s, 0.03f * s);
            r.EraseRoundRect(0.66f * s, 0.62f * s, 0.86f * s, 0.68f * s, 0.03f * s);
        }

        private static void DrawMap(Raster r)
        {
            float s = r.Size;
            var left = new[]
            {
                new Vector2(0.10f * s, 0.26f * s), new Vector2(0.36f * s, 0.18f * s),
                new Vector2(0.36f * s, 0.78f * s), new Vector2(0.10f * s, 0.86f * s)
            };
            var mid = new[]
            {
                new Vector2(0.36f * s, 0.18f * s), new Vector2(0.64f * s, 0.26f * s),
                new Vector2(0.64f * s, 0.86f * s), new Vector2(0.36f * s, 0.78f * s)
            };
            var right = new[]
            {
                new Vector2(0.64f * s, 0.26f * s), new Vector2(0.90f * s, 0.18f * s),
                new Vector2(0.90f * s, 0.78f * s), new Vector2(0.64f * s, 0.86f * s)
            };
            r.FillPoly(left, Glyph);
            r.FillPoly(mid, Glyph);
            r.FillPoly(right, Glyph);
            r.EraseLine(0.36f * s, 0.18f * s, 0.36f * s, 0.78f * s, 0.02f * s);
            r.EraseLine(0.64f * s, 0.26f * s, 0.64f * s, 0.86f * s, 0.02f * s);
        }

        private static void DrawTrash(Raster r)
        {
            float s = r.Size;
            r.FillRoundRect(0.26f * s, 0.10f * s, 0.74f * s, 0.24f * s, 0.05f * s, Glyph);
            var can = new[]
            {
                new Vector2(0.22f * s, 0.28f * s), new Vector2(0.78f * s, 0.28f * s),
                new Vector2(0.70f * s, 0.90f * s), new Vector2(0.30f * s, 0.90f * s)
            };
            r.FillPoly(can, Glyph);
            r.EraseRoundRect(0.44f * s, 0.40f * s, 0.48f * s, 0.78f * s, 0.02f * s);
            r.EraseRoundRect(0.56f * s, 0.40f * s, 0.60f * s, 0.78f * s, 0.02f * s);
        }

        // ------------------------------------------------------------------
        // Saf sınıflama / biçimlendirme (EditMode testleri buradan sürer)
        // ------------------------------------------------------------------

        /// <summary>Toast türü -> ikon madalyonu (başarı tik, bilgi i, uyarı !, hata x).</summary>
        public static UiGameIcon ToastIcon(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Success: return UiGameIcon.Check;
                case ToastKind.Warning: return UiGameIcon.Warning;
                case ToastKind.Error: return UiGameIcon.Error;
                default: return UiGameIcon.Info;
            }
        }

        /// <summary>Toast türünün madalyon zemini (krem kart üstünde doygun renkli daire).</summary>
        public static Color ToastMedalColor(ToastKind kind)
        {
            switch (kind)
            {
                case ToastKind.Success: return Theme.UiTheme.Green700;
                case ToastKind.Warning: return WarningMedal;
                case ToastKind.Error: return Theme.UiTheme.Red600;
                default: return Theme.UiTheme.Navy700;
            }
        }

        /// <summary>
        /// OBJECTIVES satır metnine göre ikon: para çantası (kazanç), bina (mekân),
        /// maske (izini kaybet), yıldız (gece/şöhret), kart (masa), çöp, personel.
        /// </summary>
        public static UiGameIcon ObjectiveIconFor(string text)
        {
            if (string.IsNullOrEmpty(text)) return UiGameIcon.Star;
            string lower = text.ToLowerInvariant();
            if (lower.Contains("clean getaway") || lower.Contains("clean fingers") || lower.Contains("finger")
                || lower.Contains("mask")) return UiGameIcon.Mask;
            if (lower.Contains("map")) return UiGameIcon.Map;
            if (lower.Contains("trash") || lower.Contains("pile")) return UiGameIcon.Trash;
            if (lower.Contains("dealer") || lower.Contains("staff") || lower.Contains("hire")) return UiGameIcon.Staff;
            if (lower.Contains("table") || lower.Contains("slot") || lower.Contains("machine")) return UiGameIcon.Cards;
            if (lower.Contains("venue") || lower.Contains("room") || lower.Contains("renovat") || lower.Contains("door"))
                return UiGameIcon.Building;
            if (lower.Contains("night") || lower.Contains("reputation") || lower.Contains("star")) return UiGameIcon.Star;
            if (lower.Contains("$")) return UiGameIcon.Bag;
            return UiGameIcon.Sparkle;
        }

        /// <summary>
        /// "$188 / $500 · $312 to go" / "Clean Getaway 0/3" / "$1,440/500" metninden
        /// ilerleme oranı ve tamamlanma durumu. Metin iki sayı içermiyorsa false.
        /// </summary>
        public static bool TryObjectiveProgress(string text, out float fraction, out bool complete)
        {
            fraction = 0f;
            complete = false;
            if (string.IsNullOrEmpty(text)) return false;
            string lower = text.ToLowerInvariant();
            int slash = text.IndexOf('/');
            if (slash < 0)
            {
                if (lower.Contains("open") || lower.Contains("ready") || lower.Contains("done")) complete = true;
                return false;
            }
            int leftEnd = slash;
            while (leftEnd > 0 && text[leftEnd - 1] == ' ') leftEnd--;
            while (leftEnd > 0 && IsValueChar(text[leftEnd - 1])) leftEnd--;
            int rightStart = slash + 1;
            while (rightStart < text.Length && text[rightStart] == ' ') rightStart++;
            int rightEnd = rightStart;
            while (rightEnd < text.Length && IsValueChar(text[rightEnd])) rightEnd++;
            if (leftEnd >= slash || rightEnd <= rightStart) return false;
            string left = text.Substring(leftEnd, slash - leftEnd).Trim();
            string right = text.Substring(rightStart, rightEnd - rightStart).Trim();
            if (left.Length == 0 || right.Length == 0) return false;
            float current;
            float target;
            if (!TryParseValue(left, out current) || !TryParseValue(right, out target)) return false;
            if (target <= 0f) return false;
            fraction = Mathf.Clamp01(current / target);
            complete = current + 0.0001f >= target || lower.Contains("open") || lower.Contains("ready");
            return true;
        }

        private static bool IsValueChar(char c)
        {
            return char.IsDigit(c) || c == ',' || c == '.' || c == '$';
        }

        private static bool TryParseValue(string raw, out float value)
        {
            value = 0f;
            string clean = raw.Replace("$", "").Replace(",", "").Trim();
            if (clean.Length == 0) return false;
            float parsed;
            if (!float.TryParse(clean, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out parsed)) return false;
            value = parsed;
            return true;
        }

        /// <summary>Hedef satırının dikey ölçüsü: tek satır + ilerleme çubuğu payı.</summary>
        public static float ObjectiveRowContentHeight(bool withProgressBar)
        {
            return HudLayout.ObjectivesRowTextHeight + (withProgressBar ? HudLayout.ObjectivesRowBarHeight + 4f : 0f);
        }

        // ------------------------------------------------------------------
        // Basit raster (kenar yumuşatmalı silüet çizimi)
        // ------------------------------------------------------------------

        private sealed class Raster
        {
            public readonly int Size;
            public readonly Color32[] Pixels;

            public Raster(int size)
            {
                Size = size;
                Pixels = new Color32[size * size];
            }

            public void FillCircle(float cx, float cy, float radius, Color32 color)
            {
                if (radius <= 0f) return;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 1f));
                int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cx + radius + 1f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - 1f));
                int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cy + radius + 1f));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x + 0.5f - cx;
                        float dy = y + 0.5f - cy;
                        float coverage = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        if (coverage > 0f) Blend(x, y, color, coverage);
                    }
                }
            }

            public void FillEllipse(float cx, float cy, float rx, float ry, Color32 color)
            {
                if (rx <= 0f || ry <= 0f) return;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 1f));
                int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cx + rx + 1f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 1f));
                int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cy + ry + 1f));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x + 0.5f - cx) / rx;
                        float dy = (y + 0.5f - cy) / ry;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float coverage = Mathf.Clamp01((1f - distance) * Mathf.Min(rx, ry) + 0.5f);
                        if (coverage > 0f) Blend(x, y, color, coverage);
                    }
                }
            }

            public void FillRoundRect(float x0, float y0, float x1, float y1, float radius, Color32 color)
            {
                if (x1 <= x0 || y1 <= y0) return;
                float cx = (x0 + x1) * 0.5f;
                float cy = (y0 + y1) * 0.5f;
                float halfW = (x1 - x0) * 0.5f;
                float halfH = (y1 - y0) * 0.5f;
                float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(x0 - 1f));
                int ix1 = Mathf.Min(Size - 1, Mathf.CeilToInt(x1 + 1f));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt(y0 - 1f));
                int iy1 = Mathf.Min(Size - 1, Mathf.CeilToInt(y1 + 1f));
                for (int y = iy0; y <= iy1; y++)
                {
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float px = Mathf.Abs(x + 0.5f - cx) - (halfW - r);
                        float py = Mathf.Abs(y + 0.5f - cy) - (halfH - r);
                        float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f)
                            + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                        float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                        float coverage = Mathf.Clamp01(0.5f - distance);
                        if (coverage > 0f) Blend(x, y, color, coverage);
                    }
                }
            }

            public void StrokeLine(float x0, float y0, float x1, float y1, float thickness, Color32 color)
            {
                float half = thickness * 0.5f;
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1f));
                int ix1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1f));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1f));
                int iy1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1f));
                float dx = x1 - x0;
                float dy = y1 - y0;
                float lengthSq = dx * dx + dy * dy;
                for (int y = iy0; y <= iy1; y++)
                {
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float t = lengthSq <= 0.0001f ? 0f
                            : Mathf.Clamp01(((x + 0.5f - x0) * dx + (y + 0.5f - y0) * dy) / lengthSq);
                        float px = x0 + dx * t;
                        float py = y0 + dy * t;
                        float distance = Mathf.Sqrt((x + 0.5f - px) * (x + 0.5f - px)
                            + (y + 0.5f - py) * (y + 0.5f - py));
                        float coverage = Mathf.Clamp01(half - distance + 0.5f);
                        if (coverage > 0f) Blend(x, y, color, coverage);
                    }
                }
            }

            /// <summary>Dış halka: verilen açı aralığında yay (derece, saat yönü).</summary>
            public void StrokeArc(float cx, float cy, float radius, float thickness, float startDegrees,
                float endDegrees, Color32 color)
            {
                float half = thickness * 0.5f;
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius - half - 1f));
                int ix1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cx + radius + half + 1f));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius - half - 1f));
                int iy1 = Mathf.Min(Size - 1, Mathf.CeilToInt(cy + radius + half + 1f));
                for (int y = iy0; y <= iy1; y++)
                {
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float dx = x + 0.5f - cx;
                        float dy = y + 0.5f - cy;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float coverage = Mathf.Clamp01(half - Mathf.Abs(distance - radius) + 0.5f);
                        if (coverage <= 0f) continue;
                        float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        if (angle < 0f) angle += 360f;
                        float normalizedEnd = endDegrees < startDegrees ? endDegrees + 360f : endDegrees;
                        float candidate = angle < startDegrees ? angle + 360f : angle;
                        if (candidate < startDegrees - 0.5f || candidate > normalizedEnd + 0.5f) continue;
                        Blend(x, y, color, coverage);
                    }
                }
            }

            public void FillPoly(Vector2[] points, Color32 color)
            {
                if (points == null || points.Length < 3) return;
                float minY = float.MaxValue;
                float maxY = float.MinValue;
                for (int i = 0; i < points.Length; i++)
                {
                    minY = Mathf.Min(minY, points[i].y);
                    maxY = Mathf.Max(maxY, points[i].y);
                }
                int y0 = Mathf.Max(0, Mathf.FloorToInt(minY));
                int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(maxY));
                var crossings = new List<float>(points.Length);
                for (int y = y0; y <= y1; y++)
                {
                    float scan = y + 0.5f;
                    crossings.Clear();
                    for (int i = 0; i < points.Length; i++)
                    {
                        Vector2 a = points[i];
                        Vector2 b = points[(i + 1) % points.Length];
                        if (Mathf.Approximately(a.y, b.y)) continue;
                        if ((scan >= a.y && scan < b.y) || (scan >= b.y && scan < a.y))
                        {
                            float t = (scan - a.y) / (b.y - a.y);
                            crossings.Add(a.x + (b.x - a.x) * t);
                        }
                    }
                    if (crossings.Count < 2) continue;
                    crossings.Sort();
                    for (int i = 0; i + 1 < crossings.Count; i += 2)
                    {
                        int startX = Mathf.Max(0, Mathf.FloorToInt(crossings[i]));
                        int endX = Mathf.Min(Size - 1, Mathf.CeilToInt(crossings[i + 1]));
                        for (int x = startX; x <= endX; x++) Blend(x, y, color, 1f);
                    }
                }
            }

            public void EraseCircle(float cx, float cy, float radius)
            {
                EraseBlob(cx - radius, cy - radius, cx + radius, cy + radius, delegate (int x, int y)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                });
            }

            public void EraseRoundRect(float x0, float y0, float x1, float y1, float radius)
            {
                float cx = (x0 + x1) * 0.5f;
                float cy = (y0 + y1) * 0.5f;
                float halfW = (x1 - x0) * 0.5f;
                float halfH = (y1 - y0) * 0.5f;
                float r = Mathf.Min(radius, Mathf.Min(halfW, halfH));
                EraseBlob(x0, y0, x1, y1, delegate (int x, int y)
                {
                    float px = Mathf.Abs(x + 0.5f - cx) - (halfW - r);
                    float py = Mathf.Abs(y + 0.5f - cy) - (halfH - r);
                    float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f)
                        + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                    return Mathf.Clamp01(0.5f - distance);
                });
            }

            public void EraseLine(float x0, float y0, float x1, float y1, float thickness)
            {
                float half = thickness * 0.5f;
                float dx = x1 - x0;
                float dy = y1 - y0;
                float lengthSq = dx * dx + dy * dy;
                EraseBlob(Mathf.Min(x0, x1) - half, Mathf.Min(y0, y1) - half,
                    Mathf.Max(x0, x1) + half, Mathf.Max(y0, y1) + half, delegate (int x, int y)
                    {
                        float t = lengthSq <= 0.0001f ? 0f
                            : Mathf.Clamp01(((x + 0.5f - x0) * dx + (y + 0.5f - y0) * dy) / lengthSq);
                        float px = x0 + dx * t;
                        float py = y0 + dy * t;
                        float distance = Mathf.Sqrt((x + 0.5f - px) * (x + 0.5f - px)
                            + (y + 0.5f - py) * (y + 0.5f - py));
                        return Mathf.Clamp01(half - distance + 0.5f);
                    });
            }

            private void EraseBlob(float x0, float y0, float x1, float y1, Func<int, int, float> coverage)
            {
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(x0 - 1f));
                int ix1 = Mathf.Min(Size - 1, Mathf.CeilToInt(x1 + 1f));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt(y0 - 1f));
                int iy1 = Mathf.Min(Size - 1, Mathf.CeilToInt(y1 + 1f));
                for (int y = iy0; y <= iy1; y++)
                {
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float amount = coverage(x, y);
                        if (amount <= 0f) continue;
                        int index = y * Size + x;
                        Color32 existing = Pixels[index];
                        float alpha = existing.a / 255f * (1f - amount);
                        existing.a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                        Pixels[index] = existing;
                    }
                }
            }

            private void Blend(int x, int y, Color32 color, float coverage)
            {
                if (x < 0 || y < 0 || x >= Size || y >= Size) return;
                int index = y * Size + x;
                Color32 existing = Pixels[index];
                float srcA = color.a / 255f * Mathf.Clamp01(coverage);
                float dstA = existing.a / 255f;
                float outA = srcA + dstA * (1f - srcA);
                if (outA <= 0.0001f)
                {
                    Pixels[index] = new Color32(0, 0, 0, 0);
                    return;
                }
                float outR = (color.r * srcA + existing.r * dstA * (1f - srcA)) / outA;
                float outG = (color.g * srcA + existing.g * dstA * (1f - srcA)) / outA;
                float outB = (color.b * srcA + existing.b * dstA * (1f - srcA)) / outA;
                Pixels[index] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outR), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outG), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outB), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
            }

            /// <summary>Kutu ortalamasıyla küçültme (alfa ağırlıklı renk ortalaması).</summary>
            public Raster Downsample(int factor)
            {
                if (factor <= 1) return this;
                int size = Mathf.Max(1, Size / factor);
                var result = new Raster(size);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float r = 0f;
                        float g = 0f;
                        float b = 0f;
                        float a = 0f;
                        for (int dy = 0; dy < factor; dy++)
                        {
                            for (int dx = 0; dx < factor; dx++)
                            {
                                int sx = x * factor + dx;
                                int sy = y * factor + dy;
                                if (sx >= Size || sy >= Size) continue;
                                Color32 c = Pixels[sy * Size + sx];
                                float alpha = c.a / 255f;
                                r += c.r * alpha;
                                g += c.g * alpha;
                                b += c.b * alpha;
                                a += alpha;
                            }
                        }
                        int samples = factor * factor;
                        float outA = a / samples;
                        if (outA <= 0.0001f)
                        {
                            result.Pixels[y * size + x] = new Color32(0, 0, 0, 0);
                            continue;
                        }
                        result.Pixels[y * size + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(r / a), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(g / a), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(b / a), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255));
                    }
                }
                return result;
            }
        }
    }
}
