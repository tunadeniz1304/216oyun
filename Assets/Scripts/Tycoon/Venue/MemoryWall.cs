using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// İlk gece fotoğrafının paylaşılan dokusu ve malzemesi (#824). Bir kez üretilir, foto değişince yerinde yenilenir.
    public static class MemoryPhoto
    {
        public const string Part = "memoryphoto";

        static Texture2D tex;
        static Material mat;
        static string loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            loaded = null;
            if (tex) { DestroyObj(tex); tex = null; }
            if (mat) { DestroyObj(mat); mat = null; }
        }

        static void DestroyObj(UnityEngine.Object o)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(o);
            else UnityEngine.Object.DestroyImmediate(o);
        }

        /// Paylaşılan fotoğraf malzemesini döndürür; gerekirse ilk kez üretir ve dokuyu günceller.
        public static Material Material(string base64 = null)
        {
            Ensure();
            Sync(base64 ?? Game.I?.Find<Memories>()?.Data.photo ?? "");
            return mat;
        }

        /// Verilen base64 JPG'yi paylaşılan dokuya yükler; aynıysa bir şey yapmaz.
        public static void Sync(string base64)
        {
            base64 ??= "";
            if (!tex || !mat || loaded == base64) return;
            loaded = base64;

            bool ok = false;
            if (base64.Length > 0)
            {
                try
                {
                    byte[] bytes = Convert.FromBase64String(base64);
                    if (bytes.Length > 0) ok = tex.LoadImage(bytes, false);
                }
                catch (Exception e) { Debug.LogWarning("İlk gece fotoğrafı okunamadı: " + e.Message); }
            }
            if (!ok) FillBlank();
            mat.SetTexture("_BaseMap", tex);
        }

        /// Fotoğraf quad parçasına paylaşılan malzemeyi bağlar.
        public static void Apply(Transform part)
        {
            if (!part || !part.TryGetComponent<MeshRenderer>(out var r)) return;
            r.sharedMaterial = Material();
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Ensure()
        {
            if (!tex)
            {
                tex = new Texture2D(2, 2, TextureFormat.RGB24, false)
                {
                    name = "MemoryPhotoTex",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                loaded = null;
                FillBlank();
            }
            if (!mat)
            {
                var src = Resources.Load<Material>("Mats/FloorWood");
                var shader = src ? src.shader : Shader.Find("Universal Render Pipeline/Lit") ?? Mats.Of(Sub.Print)?.shader;
                mat = new Material(shader) { name = "MemoryPhotoMat" };
                mat.SetFloat("_Smoothness", .12f);
                mat.SetFloat("_SpecularHighlights", 0);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", tex);
            }
        }

        static void FillBlank()
        {
            if (tex.width != 2 || tex.height != 2) tex.Reinitialize(2, 2);
            var c = Palette.Get(Pal.BeigeDark);
            tex.SetPixels(new[] { c, c, c, c });
            tex.Apply();
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        static readonly Vector2[][] CommaStroke = { new[] { new Vector2(.55f, .2f), new Vector2(.32f, -.06f) } };

        /// Duvardaki hatıralar (#824): üstte ahşap çerçeveli ilk gece fotoğrafı, altında en çok 6 pirinç plaket (2 sütun x 3 satır).
        /// Plaket yoksa yalnız fotoğraf çerçevesi görünür.
        public static void MemoryWall(Shape s)
        {
            var k = s.k;
            const float FrameW = 1.28f, FrameH = .78f, FrameT = .074f, Depth = .056f;
            const float MatW = 1.12f, MatH = .62f, PhotoW = .98f, PhotoH = .52f;
            const float FrameY = .28f;

            // ahşap arka levha ve krem paspartu
            k.Box(V(0, FrameY, -.016f), V(FrameW - .04f, FrameH - .04f, .032f), Pal.WoodDark, .006f);
            k.Box(V(0, FrameY, -.034f), V(MatW, MatH, .012f), Pal.Cream, .003f);
            // fotoğraf çevresinde ince pirinç şerit
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(0, FrameY + e * (PhotoH + .018f) / 2, -.039f), V(PhotoW + .036f, .018f, .008f), Pal.GoldDark, .002f);
                k.Box(V(e * (PhotoW + .018f) / 2, FrameY, -.039f), V(.018f, PhotoH, .008f), Pal.GoldDark, .002f);
            }
            // dış ahşap çerçeve ve iç çıta
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(0, FrameY + e * (FrameH - FrameT) / 2, -Depth / 2), V(FrameW, FrameT, Depth), Pal.WoodDark, .012f);
                k.Box(V(e * (FrameW - FrameT) / 2, FrameY, -Depth / 2), V(FrameT, FrameH - FrameT * 1.2f, Depth * .96f), Pal.WoodDark, .012f);
                k.Box(V(0, FrameY + e * (MatH + .018f) / 2, -.045f), V(MatW + .036f, .018f, .014f), Pal.WoodMid, .004f);
                k.Box(V(e * (MatW + .018f) / 2, FrameY, -.045f), V(.018f, MatH, .014f), Pal.WoodMid, .004f);
            }

            // fotoğraf quad'ı: kendi paylaşılan dokusu ve malzemesiyle ayrı parça
            var pic = s.Part(Tycoon.MemoryPhoto.Part, V(0, FrameY, -.042f));
            float hw = PhotoW / 2, hh = PhotoH / 2;
            pic.Raw(
                new List<Vector3> { V(-hw, -hh, 0), V(-hw, hh, 0), V(hw, hh, 0), V(hw, -hh, 0) },
                new List<Vector2> { new(0, 0), new(0, 1), new(1, 1), new(1, 0) },
                new List<int> { 0, 1, 2, 0, 2, 3 },
                Vector3.back);

            // veda gecesinin plakası (#942): fotoğrafın hemen altında, çerçevenin genişliğinde; altı plaket onun altına iner
            float under = FrameY - FrameH / 2 - .035f;
            if (Tycoon.Game.I?.Find<Tycoon.Memories>()?.Data is { lastCall: > 0 } last)
            {
                const float LastH = .17f;
                k.Push(V(0, 0, -.045f));
                MemoryPlaque(k, 0, under - LastH / 2, FrameW, LastH, Tycoon.Memories.LastCallText(last));
                k.Pop();
                under -= LastH + .025f;
            }

            // pirinç plaketler (2 sütun x 3 satır, en çok 6)
            var plaques = Tycoon.Game.I?.Find<Tycoon.Memories>()?.Data.plaques;
            if (plaques != null && plaques.Count > 0)
            {
                const float PW = .62f, PH = .13f, GX = .04f, GY = .025f;
                float topY = under - PH / 2;
                int count = Min(plaques.Count, Tycoon.Memories.MaxPlaques);
                k.Push(V(0, 0, -.045f)); // lambrinin çıtası önünde dursun
                for (int i = 0; i < count; i++)
                {
                    float x = (i % 2 == 0 ? -1 : 1) * (PW + GX) / 2;
                    float y = topY - (i / 2) * (PH + GY);
                    MemoryPlaque(k, x, y, PW, PH, Tycoon.Memories.PlaqueText(plaques[i]));
                }
                k.Pop();
            }

            s.Light(V(0, FrameY + .1f, -.55f), Pal.GlowWarm, 1.8f, .8f);
            s.Foot(1.32f, 1.36f);
            s.o.height = .5f;
        }

        /// Tek pirinç plaket ve üstüne kazınmış koyu 3B yazı.
        static void MemoryPlaque(MeshKit k, float x, float y, float w, float h, string text)
        {
            k.Box(V(x, y, .011f), V(w, h, .068f), Pal.GoldDark, .005f);
            k.Box(V(x, y, -.021f), V(w - .03f, h - .026f, .008f), Pal.Gold, .003f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    k.Box(V(x + sx * (w / 2 - .024f), y + sy * (h / 2 - .022f), -.025f), V(.012f, .012f, .004f), Pal.WoodBlack, .002f);

            Engrave(k, text, V(x, y, -.0265f), w - .085f, h - .05f);
        }

        /// NameSign ile aynı Glyphs harflerini düz koyu çizgilerle yazar.
        static void Engrave(MeshKit k, string text, Vector3 at, float maxW, float maxH)
        {
            if (string.IsNullOrEmpty(text)) return;
            float step = Min(maxH / 1.15f, maxW / Max(1, text.Length));
            float cw = step * .68f, ch = step * 1.1f;
            float r = Clamp(step * .09f, .0026f, .0046f);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                var strokes = c == ',' ? CommaStroke : Glyphs.Of(c);
                if (strokes.Length == 0) continue;
                var corner = at + V((i - (text.Length - 1) / 2f) * step - cw / 2, -ch / 2, 0);
                foreach (var line in strokes)
                {
                    var pts = new Vector3[line.Length];
                    for (int j = 0; j < line.Length; j++) pts[j] = corner + V(line[j].x * cw, line[j].y * ch, 0);
                    k.Tube(pts, r, Pal.Black, 4);
                }
            }
        }
    }
}
