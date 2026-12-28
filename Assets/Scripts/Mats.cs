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
        public static Material Of(Sub s) { if (mats == null || !mats[0]) { mats = new Material[Names.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = Object.Instantiate(Load(Names[i])); Relabel(); } return mats[(int)s]; }
        /// Salondaki basılı yazılar (masa örtüsü, tabela, afiş) dile göre değişir: Prints.png Türkçe, aynı yerleşimli PrintsEN.png İngilizce.
        public static void Relabel()
        {
            if (mats == null) return; var t = Resources.Load<Texture2D>(Lang.English ? "Tex/PrintsEN" : "Tex/Prints"); foreach (var s in new[] { Sub.Print, Sub.Screen }) if (mats[(int)s]) mats[(int)s].SetTexture("_BaseMap", t);
        }
        public static Material Overlay => overlay ? overlay : overlay = Load("Overlay");
        static Material overlay;

        public static readonly string[] FloorNames = { "Erik halı", "Kırmızı halı", "Lacivert halı", "Yeşil halı", "Parke", "Mermer", "Karo", "Eski tahta", "Dans pisti", "Siyah mermer", "Koyu parke", "Kumarhane halısı",
            "Kızıl kıvrım halı", "Altın yıldızlı halı", "Lacivert yıldızlı halı", "Madalyonlu halı", "Kartlı halı", "Sekizgenli halı", "Halkalı halı", "Dalgalı halı", "Yelpazeli halı", "Retro halı" };
        /// Kayıtta sıra numarası durur: yeni zemin hep sona eklenir. Hangi mekânda satıldığını GameMode.FloorIds söyler.
        public static readonly string[] FloorKeys = { "FloorPlum", "FloorRed", "FloorNavy", "FloorGreen", "FloorWood", "FloorMarble", "FloorKaro", "FloorPlank", "FloorDance", "FloorBlack", "FloorDark", "FloorCasino",
            "FloorSwirl", "FloorStarGold", "FloorStarBlue", "FloorMedal", "FloorCards", "FloorOcto", "FloorRings", "FloorWaves", "FloorFans", "FloorRetro" };
        public static Material Floor(int i) => Load(FloorKeys[Mathf.Clamp(i, 0, FloorKeys.Length - 1)]);

        public static Material[] For(int[] subs) { var r = new Material[subs.Length]; for (int i = 0; i < r.Length; i++) r[i] = Of((Sub)subs[i]); return r; }

        public static GameObject Spawn(string name, Mesh mesh, int[] subs, Transform parent, Vector3 pos = default, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = For(subs);
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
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
