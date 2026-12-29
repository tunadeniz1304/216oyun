using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Casino.EditorTools
{
    /// Malzemeleri, ışığı, arayüz ayarını ve sahneyi tek seferde kurar. Tekrar çalıştırmak güvenlidir.
    public static class CasinoSetup
    {
        const string Tex = "Assets/Resources/Tex/", Mat = "Assets/Resources/Mats/", ScenePath = "Assets/Scenes/Casino.unity";

        [MenuItem("Casino/Kurulumu Yenile")]
        public static string Run()
        {
            Directory.CreateDirectory(Mat); Textures(); Materials(); Pipeline(); var ps = Panel(); Scene(ps); Player(); AssetDatabase.SaveAssets(); return "ok";
        }

        static void Textures()
        {
            File.WriteAllBytes(Tex + "Palette.png", Palette.MakeColorTexture().EncodeToPNG()); File.WriteAllBytes(Tex + "PaletteSurface.png", Palette.MakeSurfaceTexture().EncodeToPNG()); AssetDatabase.Refresh();
            void Imp(string n, System.Action<TextureImporter> f) { var i = (TextureImporter)AssetImporter.GetAtPath(Tex + n + ".png"); f(i); i.SaveAndReimport(); }
            foreach (var n in new[] { "Palette", "PaletteSurface" }) Imp(n, i => { i.filterMode = FilterMode.Point; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; i.wrapMode = TextureWrapMode.Clamp; i.sRGBTexture = n == "Palette"; i.npotScale = TextureImporterNPOTScale.None; i.alphaIsTransparency = false; });
            foreach (var n in new[] { "Prints", "PrintsEN" }) Imp(n, i => { i.maxTextureSize = 2048; i.mipmapEnabled = true; i.anisoLevel = 8; i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.CompressedHQ; i.mipMapBias = -.6f; });
            foreach (var f in Directory.GetFiles("Assets/Resources/Paper", "*.png")) { var i = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); i.npotScale = TextureImporterNPOTScale.None; i.mipmapEnabled = false; i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); }
            foreach (var n in Mats.FloorKeys) Imp(n, i => { i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 8; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.CompressedHQ; });
        }

        static Material M(string name, string shader) { var p = Mat + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var s = Shader.Find("Universal Render Pipeline/" + shader); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.shader = s; return m; }
        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + n + ".png");
        static void Transparent(Material m) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000; }

        static void Materials()
        {
            var a = M("Palette", "Lit"); a.SetTexture("_BaseMap", T("Palette")); a.SetTexture("_MetallicGlossMap", T("PaletteSurface")); a.SetFloat("_Smoothness", 1); a.EnableKeyword("_METALLICSPECGLOSSMAP");
            var b = M("Backdrop", "Lit"); b.SetTexture("_BaseMap", T("Palette")); b.SetTexture("_MetallicGlossMap", T("PaletteSurface")); b.SetFloat("_Smoothness", 1); b.EnableKeyword("_METALLICSPECGLOSSMAP"); b.SetColor("_EmissionColor", new Color(.2f, .3f, .35f)); b.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission; /* yoksa Unity içeri alırken ışımayı kapatır */ b.EnableKeyword("_EMISSION"); // çevre: arka planın rengi ışıma olarak karışır (Surroundings)
            var q = M("BackdropSoft", "Lit"); q.CopyPropertiesFromMaterial(b); Transparent(q); q.SetFloat("_ZWrite", 1); // sokağın ucunda saydamlaşan yaya (StreetLife)
            var p = M("Prints", "Lit"); p.SetTexture("_BaseMap", T("Prints")); p.SetFloat("_Smoothness", .1f); Transparent(p); p.renderQueue = 2950; p.SetFloat("_SpecularHighlights", 0); p.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            var s = M("Screens", "Unlit"); s.SetTexture("_BaseMap", T("Prints")); s.SetColor("_BaseColor", new Color(1.08f, 1.08f, 1.08f));
            var g = M("Glass", "Lit"); g.SetColor("_BaseColor", new Color(.62f, .82f, .92f, .2f)); g.SetFloat("_Smoothness", .92f); Transparent(g);
            var w = M("Glow", "Unlit"); w.SetTexture("_BaseMap", T("Palette")); w.SetColor("_BaseColor", new Color(1.55f, 1.5f, 1.4f));
            var o = M("Overlay", "Unlit"); o.SetColor("_BaseColor", Color.white); Transparent(o); o.SetFloat("_Cull", 0); o.renderQueue = 3100;
            foreach (var n in Mats.FloorKeys) { var f = M(n, "Lit"); f.SetTexture("_BaseMap", T(n)); f.SetFloat("_Smoothness", n is "FloorWood" ? .35f : n is "FloorKaro" ? .4f : n is "FloorPlank" ? .18f : n is "FloorMarble" ? .6f : n is "FloorDance" ? .5f : n is "FloorBlack" ? .6f : n is "FloorDark" ? .35f : .04f); EditorUtility.SetDirty(f); }
            foreach (var m in new[] { a, b, q, p, s, g, w, o }) EditorUtility.SetDirty(m);
        }

        static void Set(Object o, params (string p, object v)[] kv)
        {
            var so = new SerializedObject(o); foreach (var (p, v) in kv) { var q = so.FindProperty(p); if (q == null) { Debug.LogWarning($"{o.name}: {p} yok"); continue; } switch (v) { case int i: if (q.propertyType == SerializedPropertyType.Float) q.floatValue = i; else q.intValue = i; break; case float f: q.floatValue = f; break; case bool b: q.boolValue = b; break; } }
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(o);
        }

        static void Pipeline()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); rp.msaaSampleCount = 4; rp.shadowDistance = 90; rp.shadowCascadeCount = 1; rp.mainLightShadowmapResolution = 4096; rp.supportsHDR = true; rp.renderScale = 1; Set(rp, ("m_SoftShadowQuality", 3), ("m_ShadowDepthBias", .6f), ("m_ShadowNormalBias", .4f), ("m_AdditionalLightsPerObjectLimit", 8));
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset"); rd.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(rd);
            foreach (var f in rd.rendererFeatures) if (f && f.name.Contains("AmbientOcclusion") || f && f.GetType().Name.Contains("AmbientOcclusion")) Set(f, ("m_Settings.Intensity", 1.5f), ("m_Settings.Radius", .32f), ("m_Settings.DirectLightingStrength", .3f), ("m_Settings.Falloff", 200f), ("m_Settings.Downsample", false));
            for (int i = 0; i < QualitySettings.names.Length; i++) if (QualitySettings.names[i] == "PC") QualitySettings.SetQualityLevel(i, true);
        }

        static PanelSettings Panel()
        {
            const string tss = "Assets/Resources/UI/Theme.tss", path = "Assets/Resources/UI/Panel.asset"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(path); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, path); } p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = .5f; EditorUtility.SetDirty(p); return p;
        }

        static void Scene(PanelSettings ps)
        {
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cg = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 8; cam.clearFlags = CameraClearFlags.SolidColor; ColorUtility.TryParseHtmlString("#2A4155", out var bg); cam.backgroundColor = bg; cam.nearClipPlane = 1; cam.farClipPlane = 110; cg.AddComponent<AudioListener>(); var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None; cg.AddComponent<IsoCamera>();
            var lg = new GameObject("Key Light"); lg.transform.rotation = Quaternion.Euler(50, 12, 0); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; ColorUtility.TryParseHtmlString("#FFF0D8", out var lc); l.color = lc; l.intensity = 1.25f; l.shadows = LightShadows.Soft; l.shadowStrength = .62f;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .64f, .72f); RenderSettings.ambientEquatorColor = new Color(.5f, .46f, .48f); RenderSettings.ambientGroundColor = new Color(.3f, .25f, .25f); RenderSettings.skybox = null; RenderSettings.sun = l; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = .35f; RenderSettings.fog = false;
            var pp = "Assets/Settings/CasinoVolume.asset"; AssetDatabase.DeleteAsset(pp); var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, pp); T1 Add<T1>() where T1 : VolumeComponent { var c = prof.Add<T1>(true); c.name = typeof(T1).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            var tm = Add<Tonemapping>(); tm.mode.value = TonemappingMode.Neutral; var bl = Add<Bloom>(); bl.threshold.value = 1.05f; bl.intensity.value = .55f; bl.scatter.value = .62f; var vg = Add<Vignette>(); vg.intensity.value = .24f; vg.smoothness.value = .55f; ColorUtility.TryParseHtmlString("#0E1A26", out var vc); vg.color.value = vc; var ca = Add<ColorAdjustments>(); ca.saturation.value = 10; ca.contrast.value = 8; ca.postExposure.value = .12f; EditorUtility.SetDirty(prof);
            var vgO = new GameObject("Global Volume").AddComponent<Volume>(); vgO.isGlobal = true; vgO.sharedProfile = prof;
            new GameObject("World").AddComponent<World>(); new GameObject("Crowd").AddComponent<Crowd>(); new GameObject("Build").AddComponent<BuildController>(); new GameObject("Sfx").AddComponent<Sfx>(); new GameObject("ThumbStudio").AddComponent<ThumbStudio>(); var h = new GameObject("Hud"); h.AddComponent<UIDocument>().panelSettings = ps; h.AddComponent<Hud>(); h.AddComponent<StoryUI>(); h.AddComponent<Tycoon.TycoonHud>(); h.AddComponent<Tycoon.DevMenu>(); new GameObject("House Edge").AddComponent<Tycoon.GameRunner>(); new GameObject("Story").AddComponent<Story>(); new GameObject("Mood").AddComponent<Mood>(); new GameObject("Street").AddComponent<Street>();
            var es = new GameObject("EventSystem"); es.AddComponent<UnityEngine.EventSystems.EventSystem>(); es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
            Directory.CreateDirectory("Assets/Scenes"); EditorSceneManager.SaveScene(sc, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void Player() { PlayerSettings.productName = "House Edge"; PlayerSettings.companyName = "Casino Projesi"; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.SplashScreen.showUnityLogo = false; Icon(); }
        /// Oyunun simgesi (#670). Resmi Tools/make_game_icon.py çizer.
        [MenuItem("Casino/Oyun Simgesini Yaz")]
        public static void Icon() { var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Settings/GameIcon.png"); if (t) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { t }, IconKind.Any); AssetDatabase.SaveAssets(); }
    }
}
