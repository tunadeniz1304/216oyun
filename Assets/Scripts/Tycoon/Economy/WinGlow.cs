using UnityEngine;

namespace Casino.Tycoon
{
    /// Büyük kazançta kazanan masanın üstünde yavaşça açılıp sönen altın ışık (#819). Altın parçalarını WinSpark uçurur.
    /// Ekranda en çok bir tane yanar: biri sürerken gelen kazanç yenisini açmaz, ışıklar üst üste binmez.
    /// Yumuşak kenarlı düz bir resimdir: ışık kaynağı ve gölge yoktur, salonun rengi değişmez.
    public class WinGlow : MonoBehaviour
    {
        /// Açılış, parlak kalış ve sönüş, saniye.
        public const float Open = .3f, Hold = .2f, Close = .6f, Seconds = Open + Hold + Close;
        /// En parlak anındaki opaklık, kademeye göre. Soft: yanıp sönme ya da efekt azaltma ayarı açıkken bunun kaçta kaçı.
        static readonly float[] Strong = { .28f, .4f, .5f }; public const float Soft = .45f;
        /// Işığın masanın kenarından yere taşan payı, metre. Makinede ışığın eni ve kameraya doğru öne alınışı.
        const float Spill = .55f, RecordSpill = .9f, Machine = 1.9f, Ahead = .75f;
        /// Slotta ışık yalnız kazananın kasası kadardır, yandaki makineye taşmaz (#1001).
        static readonly Vector3 slot = new(.4f, 1, .72f);
        /// Bundan yüksek eşyanın (makine, çarkıfelek) üstüne değil önüne yanar.
        const float Tall = 1.3f;
        static readonly Color gold = new(1, .74f, .24f);
        static readonly int Col = Shader.PropertyToID("_BaseColor"), Map = Shader.PropertyToID("_BaseMap");

        static WinGlow one; static Texture2D soft; static Mesh quad; static Material shine;
        MeshRenderer top, floor; MaterialPropertyBlock paint; float t = float.MaxValue; WinTier tier;

        public static bool On => one && one.t < Seconds;
        /// Işığın yandığı eşya, yanmıyorsa null.
        public static PlacedItem Table { get; private set; }
        /// Işığın şu anki opaklığı.
        public static float Alpha => On ? At(one.t) : 0;
        public static WinGlow Now => On ? one : null;

        /// s: kazananın yeri. Işık zaten yanıyorsa bir şey yapmaz.
        public static bool Show(Seat s, WinTier tier = WinTier.Big)
        {
            if (On || s == null || !s.item) return false;
            if (!one) { one = new GameObject("WinGlow").AddComponent<WinGlow>(); one.Build(); if (World.I) one.transform.SetParent(World.I.transform, false); }
            Table = s.item; one.tier = tier;
            one.Put(s);
            one.t = 0; one.gameObject.SetActive(true); one.Paint();
            return true;
        }
        public static void Hide() { Table = null; if (one) { one.t = float.MaxValue; one.gameObject.SetActive(false); } }

        /// Yumuşak açılır, yumuşak söner; ani çakma yoktur.
        static float At(float t)
        {
            float up = Mathf.SmoothStep(0, 1, t / Open), down = Mathf.SmoothStep(0, 1, (Seconds - t) / Close);
            return Strong[(int)one.tier] * Mathf.Min(up, down) * (Settings.FewerFlashes || Effects.Fewer ? Soft : 1);
        }

        void Build()
        {
            paint = new MaterialPropertyBlock();
            (top, floor) = (Make(transform, "Top"), Make(transform, "Floor"));
        }
        /// Yumuşak lekeli düz bir resim. Limit yükselince masaların ışığı da (TablePools, #919) bununla çizilir.
        internal static MeshRenderer Make(Transform parent, string name)
        {
            if (!soft) soft = Fade();
            if (!quad) { quad = new Mesh { name = "WinGlow", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }; quad.RecalculateBounds(); }
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = shine ? shine : shine = Shine(); r.receiveShadows = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }
        internal static void Tint(MaterialPropertyBlock paint, Color c) { if (!soft) soft = Fade(); paint.SetTexture(Map, soft); paint.SetColor(Col, c); }
        /// Rengi örtmez, üstüne eklenir: mavi çuha altın ışıkta grileşmez.
        static Material Shine()
        {
            var m = new Material(Mats.Overlay) { name = "WinGlow", hideFlags = HideFlags.DontSave };
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            return m;
        }
        /// Köşeleri yuvarlak, ortası parlak, kenarı sıfıra inen beyaz leke.
        static Texture2D Fade()
        {
            const int n = 64; var c = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = Mathf.Abs((x + .5f) / n * 2 - 1), b = Mathf.Abs((y + .5f) / n * 2 - 1), away = Mathf.Pow(a * a * a + b * b * b, 1 / 3f);
                    c[y * n + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, (1 - away) / .75f)));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "WinGlow", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(c); tex.Apply(false, true);
            return tex;
        }

        void Put(Seat s)
        {
            var item = s.item; bool tall = IsTall(item), record = tier == WinTier.Record; floor.gameObject.SetActive(!tall && record); // yalnız rekorun ışığı yere taşar
            if (tall)
            {
                // makine sırasında yalnız kazananın makinesi: ışık önünde, yüzü kameraya
                var at = HallCheer.Top(s); at.y = item.built.height * item.data.scale * .6f;
                var look = IsoCamera.I ? IsoCamera.I.transform.rotation : Quaternion.Euler(35, 45, 0);
                top.transform.SetPositionAndRotation(at - look * Vector3.forward * Ahead, look * Quaternion.Euler(-90, 0, 0));
                top.transform.localScale = item.data.type == "slot" ? slot * item.data.scale : new Vector3(Machine / 2, 1, Machine / 2) * (record ? 1.25f : 1);
                return;
            }
            Lay(item, top.transform, floor.transform, RecordSpill);
        }
        internal static bool IsTall(PlacedItem item) => item.built.height * item.data.scale > Tall;
        /// Masanın üstü, masayla birlikte dönük; yerdeki pay odanın içinde kalır, duvardan sokağa taşmaz.
        internal static void Lay(PlacedItem item, Transform top, Transform floor, float spill = Spill)
        {
            float high = item.built.height * item.data.scale; var foot = item.Footprint;
            top.SetPositionAndRotation(new Vector3(foot.c.x, high + .02f, foot.c.y), item.transform.rotation);
            var size = item.built.footS * item.data.scale / 2;
            top.localScale = new Vector3(size.x * 1.12f, 1, size.y * 1.12f);
            Vector2 far = foot.Extents + Vector2.one * spill, low = foot.c - far, up = foot.c + far;
            if (World.I && World.I.data != null) { var room = HallPlan.At(World.I.data, foot.c); low = Vector2.Max(low, room.min); up = Vector2.Min(up, room.max); }
            floor.SetPositionAndRotation(new Vector3((low.x + up.x) / 2, .025f, (low.y + up.y) / 2), Quaternion.identity);
            floor.localScale = new Vector3((up.x - low.x) / 2, 1, (up.y - low.y) / 2);
        }

        void Update() => Step(TableLook.Dt);
        /// Zamanı oyunla akar: duraklatınca olduğu gibi kalır.
        public void Step(float dt)
        {
            if (!On || dt <= 0) return;
            t += dt;
            if (!On || !Table) { Hide(); return; }
            Paint();
        }
        void Paint()
        {
            var c = gold; c.a = Alpha; Tint(paint, c);
            top.SetPropertyBlock(paint); floor.SetPropertyBlock(paint);
        }
    }
}
