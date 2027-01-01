using UnityEngine;
using UnityEngine.Rendering;

namespace Casino
{
    /// Hazır malzemeler (Resources/Mats) ve mesh -> nesne yardımcıları.
    public static class Mats
    {
        static readonly string[] Names = { "Palette", "Prints", "Screens", "Glass", "Glow" };
        static Material[] mats;
        static Material Load(string n) => Resources.Load<Material>("Mats/" + n);
        public static Material Of(Sub s) { if (mats == null || !mats[0]) { mats = new Material[Names.Length]; for (int i = 0; i < mats.Length; i++) { mats[i] = Object.Instantiate(Load(Names[i])); mats[i].enableInstancing = true; } Relabel(); } return mats[(int)s]; }
        static Texture2D currentPrintsTex;
        /// Salondaki basılı yazılar (masa örtüsü, tabela, afiş) dile göre değişir: Prints.png Türkçe, aynı yerleşimli PrintsEN.png İngilizce.
        public static void Relabel()
        {
            if (mats == null) return;
            var t = Resources.Load<Texture2D>(Lang.English ? "Tex/PrintsEN" : "Tex/Prints");
            foreach (var s in new[] { Sub.Print, Sub.Screen }) if (mats[(int)s]) mats[(int)s].SetTexture("_BaseMap", t);
            if (currentPrintsTex && currentPrintsTex != t) Resources.UnloadAsset(currentPrintsTex);
            currentPrintsTex = t;
        }
        public static Material Overlay => overlay ? overlay : overlay = Load("Overlay");
        static Material overlay;

        public static readonly string[] FloorNames = { "Erik halı", "Kırmızı halı", "Lacivert halı", "Yeşil halı", "Parke", "Mermer", "Karo", "Eski tahta", "Dans pisti", "Siyah mermer", "Koyu parke", "Kumarhane halısı",
            "Kızıl kıvrım halı", "Altın yıldızlı halı", "Lacivert yıldızlı halı", "Madalyonlu halı", "Kartlı halı", "Sekizgenli halı", "Halkalı halı", "Dalgalı halı", "Yelpazeli halı", "Retro halı" };
        /// Kayıtta sıra numarası durur: yeni zemin hep sona eklenir. Hangi mekânda satıldığını GameMode.FloorIds söyler.
        public static readonly string[] FloorKeys = { "FloorPlum", "FloorRed", "FloorNavy", "FloorGreen", "FloorWood", "FloorMarble", "FloorKaro", "FloorPlank", "FloorDance", "FloorBlack", "FloorDark", "FloorCasino",
            "FloorSwirl", "FloorStarGold", "FloorStarBlue", "FloorMedal", "FloorCards", "FloorOcto", "FloorRings", "FloorWaves", "FloorFans", "FloorRetro" };
        public static Material Floor(int i) => Load(FloorKeys[Mathf.Clamp(i, 0, FloorKeys.Length - 1)]);
        /// Yeni on desenli halı (12-21): masa çevresindeki zemin yalnız bunlarda solar (#963).
        public const int NewCarpetFrom = 12;
        public static bool NewCarpet(int floor) => floor >= NewCarpetFrom && floor < FloorKeys.Length;

        /// Masa ve eşyaların çevresinde yeni halıyı biraz solduran yumuşak leke (#963).
        internal const float CarpetShadeAlpha = .16f;
        static Texture2D carpetShadeMap; static Material carpetShade;
        public static Texture2D CarpetShadeMap => carpetShadeMap ? carpetShadeMap : carpetShadeMap = MakeCarpetShadeMap();
        public static Material CarpetShade => carpetShade ? carpetShade : carpetShade = MakeCarpetShade();
        /// Ortası dolu, köşeleri yuvarlak, kenarı sıfıra inen beyaz leke.
        static Texture2D MakeCarpetShadeMap()
        {
            const int n = 64; var c = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = Mathf.Abs((x + .5f) / n * 2 - 1), b = Mathf.Abs((y + .5f) / n * 2 - 1), away = Mathf.Pow(a * a * a + b * b * b, 1 / 3f);
                    float alpha = Mathf.SmoothStep(0, 1, (.95f - away) / .45f);
                    c[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "CarpetShade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(c); tex.Apply(false);
            return tex;
        }
        static Material MakeCarpetShade()
        {
            var m = new Material(Overlay) { name = "CarpetShade", hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", CarpetShadeMap);
            m.SetColor("_BaseColor", new Color(.03f, .025f, .035f, CarpetShadeAlpha));
            return m;
        }

        public static Material[] For(int[] subs) { var r = new Material[subs.Length]; for (int i = 0; i < r.Length; i++) r[i] = Of((Sub)subs[i]); return r; }

        public static GameObject Spawn(string name, Mesh mesh, int[] subs, Transform parent, Vector3 pos = default, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = For(subs);
            bool noShadow = !shadows || (subs.Length == 1 && (subs[0] == (int)Sub.Glow || subs[0] == (int)Sub.Screen));
            r.shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return g;
        }
        public static GameObject Spawn(string name, MeshKit kit, Transform parent, Vector3 pos = default, bool shadows = true) { var m = kit.ToMesh(name, out var subs); return Spawn(name, m, subs, parent, pos, shadows); }

        public static void AddLight(Transform parent, LightSpec s)
        {
            var g = new GameObject("Light"); g.transform.SetParent(parent, false); g.transform.localPosition = s.pos;
            var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = s.color; l.range = s.range; l.intensity = s.intensity; l.shadows = LightShadows.None;
        }
    }
}
