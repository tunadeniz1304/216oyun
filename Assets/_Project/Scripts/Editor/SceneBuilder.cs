#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Sahne/prefab kurulumunu kodla yapan idempotent builder (menü:
    /// House Edge/Build/Rebuild All Scenes). Bilinen kökler (Canvas,
    /// EventSystem, Systems, Main Camera, Global Light 2D, Venue Volume) her koşuda
    /// silinip yeniden kurulur; UI prefab'ları Assets/_Project/Prefabs/UI/
    /// altında aynı isimlerle yenilenir. Katalog, fontlar, sprite ve ses
    /// klipleri AssetDatabase yolundan bulunur; bulunamazsa uyarı verilir
    /// ama kurulum çökmeden tamamlanır.
    ///
    /// Canvas: 1920×1080 referans, ScaleWithScreenSize, match 0.5 (D-17).
    /// EventSystem: InputSystemUIInputModule (yeni Input System).
    /// Venue ızgarası: Grid cellSize (1, 0.5) izometrik taban.
    /// </summary>
    public static partial class SceneBuilder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string PrefabsFolder = "Assets/_Project/Prefabs/UI";
        private const string CatalogPath = "Assets/_Project/ScriptableObjects/ContentCatalog.asset";
        private const string ArtGeneratedFolder = "Assets/_Project/Art/Generated";
        private const string IconsFolder = "Assets/_Project/Art/Icons";
        private const string FontsFolder = "Assets/_Project/Art/Fonts";
        private const string AudioFolder = "Assets/_Project/Audio";

        // UIS tema: renkler UiTheme'den gelir (tek merkez). BUG-09/15:
        // paneller tam opak; yari saydam arka plan arkadaki ekranlari
        // hayalet gibi gosteriyordu.
        private static readonly Color PanelColor = UiTheme.PanelColor;
        private static readonly Color ModalDimColor = UiTheme.ModalDimColor;
        private static readonly Color ButtonColor = UiTheme.ButtonSolidColor;
        private static readonly Color TextColor = UiTheme.TextColor;
        private static readonly Color DimColor = UiTheme.DimTextColor;

        // BUG-11/12/R2-04/R3: HUD toplam yuksekligi (ana kutucuk satiri + ince
        // ikinci satir). Sag yan paneller (Plan, CityMap) bu
        // yukseklik + 8px bosluk altindan baslar; hicbir HUD etiketi panel
        // altinda kalmaz.
        // RP-2: üst ortada 88 px kapsül + 14 px üst boşluk = 102 px HUD bandı.
        private const float HudTotalHeight = 102f;
        private const float HudBottomOffset = HudTotalHeight + 8f;

        // Venue oda icerigi (Grid/Items/Rooms/Customers kokleri) PlanPanel'in
        // (640px, sagda) solundaki gorunur alana ortalanir: 1920 referans
        // genisliginde gorunur merkez 632px, kamera genisligi (ortho 5,
        // 16:9) 17.78 birim oldugundan kaydirma -328/1920*17.78 = -3.04.
        private const float VenueContentOffsetX = -3.04f;

        public class BuilderContext
        {
            public ContentCatalog Catalog;
            /// <summary>Limelight: yalnız logo yedeği, gazete manşeti, kesit başlığı (≥40 px).</summary>
            public TMP_FontAsset TitleFont;
            /// <summary>Geriye uyum: Barlow Regular (deterministik gövde fontu).</summary>
            public TMP_FontAsset BodyFont;
            public TMP_FontAsset BodyRegularFont;
            public TMP_FontAsset BodySemiBoldFont;
            public TMP_FontAsset BodyBoldFont;
            public readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
            public readonly Dictionary<SfxKind, AudioClip> Sfx = new Dictionary<SfxKind, AudioClip>();
            public AudioClip RainClip;
            public readonly Dictionary<string, AudioClip> ClipsByName =
                new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);
            public Scene WorkshopScene;
        }

        [MenuItem("House Edge/Build/Rebuild All Scenes")]
        public static void RebuildAllScenes()
        {
            var ctx = new BuilderContext();
            try
            {
                // Hem başlangıçta hem BuildScenes içinde Single tüm açık sahneleri kapatabilir.
                var scenes = new (string path, bool isDirty)[SceneManager.sceneCount];
                for (int i = 0; i < scenes.Length; i++)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    scenes[i] = (scene.path, scene.isDirty);
                }
                string startScene = GetRebuildStartScene(scenes);
                if (startScene != null)
                    EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

                EnsureFolder("Assets/_Project/Prefabs");
                EnsureFolder(PrefabsFolder);
                EnsureFolder("Assets/_Project/ScriptableObjects");
                EnsureFolder("Assets/_Project/Resources");
                EnsureCreditsTextAsset();
                ctx.Catalog = EnsureCatalog();
                LoadFonts(ctx);
                LoadSprites(ctx);
                LoadAudioClips(ctx);
                BuildPrefabs(ctx);
                BuildScenes(ctx);
                UpdateBuildSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[HouseEdge] SceneBuilder: all scenes and UI prefabs rebuilt.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[HouseEdge] SceneBuilder failed: " + ex);
                if (Application.isBatchMode) throw;
            }
            finally
            {
                if (ctx.WorkshopScene.IsValid() && ctx.WorkshopScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(ctx.WorkshopScene, true);
                }
            }
        }

        // Unity, Untitled açıkken atölye sahnesini Additive modda oluşturamaz.
        // null dönerse açık sahnelerle devam edilebilir.
        public static string GetRebuildStartScene(IEnumerable<(string path, bool isDirty)> scenes)
        {
            bool hasUntitled = false;
            foreach (var scene in scenes)
            {
                bool untitled = string.IsNullOrEmpty(scene.path);
                if (scene.isDirty)
                {
                    string name = untitled ? "Untitled" : scene.path;
                    throw new InvalidOperationException(
                        $"Rebuild All Scenes durduruldu. '{name}' sahnesindeki değişiklikleri kaydedin veya sahneyi kapatın.");
                }
                hasUntitled |= untitled;
            }
            return hasUntitled ? ScenesFolder + "/" + AllScenes[0] + ".unity" : null;
        }

        // ------------------------------------------------------------------
        // Varlık çözümü (bulamazsa uyarı, çökme yok)
        // ------------------------------------------------------------------

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && parent != "Assets" && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder(parent ?? "Assets", leaf);
            }
        }

        private static ContentCatalog EnsureCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogPath);
            if (catalog != null) return catalog;
            string[] guids = AssetDatabase.FindAssets("t:ContentCatalog", new[] { "Assets/_Project/ScriptableObjects" });
            if (guids.Length > 0)
            {
                catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
                if (catalog != null) return catalog;
            }
            Debug.LogWarning("[SceneBuilder] ContentCatalog bulunamadı; boş katalog oluşturuluyor: " + CatalogPath);
            catalog = ScriptableObject.CreateInstance<ContentCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            return catalog;
        }

        // RP-2 tipografi: AD-13. Eski davranış "barlow içeren ilk TMP font
        // asset'i" gövde seçiyordu (Regular/SemiBold/Bold sırası garanti
        // değildi, HUD bazen Bold bazen Regular oluyordu). Artık üç Barlow
        // ağırlığı adlarına göre ayrı ve deterministik yüklenir: Regular
        // gövde/açıklama, SemiBold etiket/buton, Bold başlık/değer. Limelight
        // yalnız logo yedeği, gazete manşeti ve kesit başlığında kullanılır.
        private static void LoadFonts(BuilderContext ctx)
        {
            var paths = new SortedDictionary<string, TMP_FontAsset>(StringComparer.Ordinal);
            string[] folders = { FontsFolder, "Assets/_Project/Art" };
            for (int f = 0; f < folders.Length; f++)
            {
                string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { folders[f] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path) || paths.ContainsKey(path)) continue;
                    var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                    if (font != null) paths[path] = font;
                }
            }
            foreach (var pair in paths)
            {
                TMP_FontAsset font = pair.Value;
                string name = (font.name ?? "").ToLowerInvariant().Replace('_', '-').Replace(' ', '-');
                if (name.Contains("limelight"))
                {
                    if (ctx.TitleFont == null) ctx.TitleFont = font;
                }
                else if (name.Contains("barlow"))
                {
                    if (name.Contains("bold") && !name.Contains("semibold"))
                    {
                        if (ctx.BodyBoldFont == null) ctx.BodyBoldFont = font;
                    }
                    else if (name.Contains("semibold"))
                    {
                        if (ctx.BodySemiBoldFont == null) ctx.BodySemiBoldFont = font;
                    }
                    else if (name.Contains("regular") || name.Contains("medium"))
                    {
                        if (ctx.BodyRegularFont == null) ctx.BodyRegularFont = font;
                    }
                }
            }
            if (ctx.BodyBoldFont == null) ctx.BodyBoldFont = ctx.BodySemiBoldFont ?? ctx.BodyRegularFont;
            if (ctx.BodySemiBoldFont == null) ctx.BodySemiBoldFont = ctx.BodyBoldFont ?? ctx.BodyRegularFont;
            if (ctx.BodyRegularFont == null) ctx.BodyRegularFont = ctx.BodySemiBoldFont ?? ctx.BodyBoldFont;
            ctx.BodyFont = ctx.BodyRegularFont;
            if (ctx.TitleFont == null) Debug.LogWarning("[SceneBuilder] Limelight TMP font asset bulunamadı (Assets/_Project/Art/Fonts). Görsel başlıklar Barlow Bold ile kurulur.");
            if (ctx.BodyFont == null) Debug.LogWarning("[SceneBuilder] Barlow TMP font asset bulunamadı (Assets/_Project/Art/Fonts). Gövde TMP varsayılanıyla kurulur.");
        }

        // Font ağırlığı seçimi: 0 Regular, 1 SemiBold, 2 Bold. Bulunamazsa
        // mevcut ağırlığa düşer; hiçbiri yoksa null (TMP varsayılanı kalır).
        private static TMP_FontAsset FontForWeight(BuilderContext ctx, int weight)
        {
            if (weight >= 2) return ctx.BodyBoldFont ?? ctx.BodySemiBoldFont ?? ctx.BodyRegularFont;
            if (weight == 1) return ctx.BodySemiBoldFont ?? ctx.BodyBoldFont ?? ctx.BodyRegularFont;
            return ctx.BodyRegularFont ?? ctx.BodySemiBoldFont ?? ctx.BodyBoldFont;
        }

        private static void ApplyFont(TextMeshProUGUI tmp, TMP_FontAsset font)
        {
            if (tmp == null || font == null) return;
            tmp.font = font;
            if (font.material != null) tmp.material = font.material;
        }

        // UIS: ana menü Credits paneli Resources/Credits metnini okur.
        // Kök CREDITS.md her rebuild'de Resources kopyasına senkronlanır.
        private static void EnsureCreditsTextAsset()
        {
            string source = ReadCreditsSourceText();
            if (source == null) return;
            string destPath = Application.dataPath + "/_Project/Resources/Credits.txt";
            bool stale = true;
            if (File.Exists(destPath))
            {
                try { stale = File.ReadAllText(destPath) != source; }
                catch { stale = false; }
            }
            if (!stale) return;
            File.WriteAllText(destPath, source);
            AssetDatabase.ImportAsset("Assets/_Project/Resources/Credits.txt", ImportAssetOptions.ForceUpdate);
        }

        private static string ReadCreditsSourceText()
        {
            string root = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(root)) return null;
            string path = Path.Combine(root, "CREDITS.md");
            if (!File.Exists(path))
            {
                Debug.LogWarning("[SceneBuilder] CREDITS.md bulunamadı; Credits paneli gömülü metni kullanır.");
                return null;
            }
            return File.ReadAllText(path);
        }

        private static void LoadSprites(BuilderContext ctx)
        {
            // BUG-14: HUD kutucuk ikonlari Art/Icons altindadir; olusturulan
            // sprite'lar (Generated) oncelikli, eksik anahtarlar ikonlarla dolar.
            string[] folders = { ArtGeneratedFolder, IconsFolder, "Assets/_Project/Art/Cards" };
            for (int f = 0; f < folders.Length; f++)
            {
                if (!AssetDatabase.IsValidFolder(folders[f]))
                {
                    Debug.LogWarning("[SceneBuilder] Sprite klasoru yok: " + folders[f]);
                    continue;
                }
                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folders[f] });
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null) continue;
                    string key = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (!ctx.Sprites.ContainsKey(key)) ctx.Sprites[key] = sprite;
                }
            }
            Debug.Log("[SceneBuilder] " + ctx.Sprites.Count + " placeholder/ikon sprite bulundu.");
        }

        private static Sprite FindSprite(BuilderContext ctx, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                Sprite sprite;
                string key = names[i].ToLowerInvariant();
                if (key.EndsWith(".png")) key = key.Substring(0, key.Length - 4);
                if (ctx.Sprites.TryGetValue(key, out sprite)) return sprite;
            }
            return null;
        }

        // Sokak placeholder PNG'leri (STR-* plakali, opak #E6E6E6) 6-26 KB duz cizimlerdir;
        // gercek Nano Banana chr_* teslimleri 200 KB uzerindedir. Birincil sprite placeholder
        // boyutundaysa yedek gercek sprite kullanilir; teslim gelince (dosya ayni adla buyur)
        // birincil kendiliginden devreye girer.
        private const long PlaceholderFileMaxBytes = 64 * 1024;

        private static bool IsPlaceholderFile(Sprite sprite)
        {
            if (sprite == null) return false;
            string assetPath = AssetDatabase.GetAssetPath(sprite);
            if (string.IsNullOrEmpty(assetPath)) return false;
            string root = Path.GetDirectoryName(Application.dataPath);
            if (string.IsNullOrEmpty(root)) return false;
            string fullPath = Path.Combine(root, assetPath.Replace('/', Path.DirectorySeparatorChar));
            var info = new FileInfo(fullPath);
            return info.Exists && info.Length < PlaceholderFileMaxBytes;
        }

        private static Sprite FindPreferredSprite(BuilderContext ctx, string primaryName, params string[] fallbackNames)
        {
            Sprite primary = FindSprite(ctx, primaryName);
            if (primary != null && !IsPlaceholderFile(primary)) return primary;
            Sprite fallback = fallbackNames != null && fallbackNames.Length > 0
                ? FindSprite(ctx, fallbackNames)
                : null;
            return fallback != null ? fallback : primary;
        }

        private static void LoadAudioClips(BuilderContext ctx)
        {
            if (!AssetDatabase.IsValidFolder(AudioFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;
                string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                // FP-6: ayni adli Kenney klibi hem SFX/Casino hem Kenney/CasinoAudio
                // altinda olabilir; tercih edilen kopya Kenney/CasinoAudio'dur.
                if (!ctx.ClipsByName.ContainsKey(name)
                    || path.IndexOf("/Kenney/CasinoAudio/", StringComparison.OrdinalIgnoreCase) >= 0)
                    ctx.ClipsByName[name] = clip;
            }
            // FP-6: tekil yuvalar artik isimle deterministik dolar (FindAssets sirasi karisik).
            AssignSingleAudioClip(ctx, SfxKind.CardDeal, "card-slide-1", "card-place-1", "card-slide-2");
            AssignSingleAudioClip(ctx, SfxKind.DiceRoll, "dice-throw-1", "die-throw-1", "dice-shake-1");
            AssignSingleAudioClip(ctx, SfxKind.ChipStack, "chips-stack-1", "chips-stack-2", "chip-lay-1");
            AssignSingleAudioClip(ctx, SfxKind.SlotSpin, "chips-handle-1", "chips-handle-2", "chips-stack-1");
            AssignSingleAudioClip(ctx, SfxKind.Jackpot, "win_jingle", "chips-stack-1");
            AssignSingleAudioClip(ctx, SfxKind.UiClick, "click_001", "click_002", "select_001");
            AssignSingleAudioClip(ctx, SfxKind.CashRegister, "coin", "coin_001");
            AudioClip rain;
            if (ctx.ClipsByName.TryGetValue("rain_loop", out rain) && rain != null) ctx.RainClip = rain;
        }

        private static void AssignSingleAudioClip(BuilderContext ctx, SfxKind kind, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                AudioClip clip;
                if (ctx.ClipsByName.TryGetValue(names[i], out clip) && clip != null)
                {
                    ctx.Sfx[kind] = clip;
                    return;
                }
            }
        }

        private static void ApplyAudioClips(BuilderContext ctx, AudioManager audio)
        {
            if (audio == null) return;
            foreach (var pair in ctx.Sfx) audio.SetClip(pair.Key, pair.Value);
            ApplyAtmosphereAudioClips(audio, ctx.ClipsByName);
            ApplyVariationAudioClips(audio, ctx);
            if (ctx.RainClip != null) audio.SetAmbienceClip(AmbienceKind.StreetRain, ctx.RainClip);
        }

        // FP-6: her kumarhane olayi icin 2-6 kliplik varyasyon havuzu.
        private static void ApplyVariationAudioClips(AudioManager audio, BuilderContext ctx)
        {
            audio.SetVariationClips(SfxKind.CardDeal, ResolveAudioClips(ctx,
                "card-slide-1", "card-slide-2", "card-slide-3", "card-slide-4", "card-place-1", "card-place-2"));
            audio.SetVariationClips(SfxKind.CardPlace, ResolveAudioClips(ctx,
                "card-place-1", "card-place-2", "card-place-3", "card-place-4"));
            audio.SetVariationClips(SfxKind.CardSlide, ResolveAudioClips(ctx,
                "card-slide-1", "card-slide-2", "card-slide-3", "card-slide-4", "card-slide-5", "card-slide-6"));
            audio.SetVariationClips(SfxKind.CardShuffle, ResolveAudioClips(ctx,
                "card-shuffle", "card-fan-1", "card-fan-2"));
            audio.SetVariationClips(SfxKind.ChipLay, ResolveAudioClips(ctx,
                "chip-lay-1", "chip-lay-2", "chip-lay-3", "chips-handle-1", "chips-handle-2", "chips-handle-3"));
            audio.SetVariationClips(SfxKind.ChipHandle, ResolveAudioClips(ctx,
                "chips-handle-1", "chips-handle-2", "chips-handle-3", "chips-handle-4", "chips-handle-5", "chips-handle-6"));
            audio.SetVariationClips(SfxKind.ChipStack, ResolveAudioClips(ctx,
                "chips-stack-1", "chips-stack-2", "chips-stack-3", "chips-stack-4", "chips-stack-5", "chips-stack-6"));
            audio.SetVariationClips(SfxKind.ChipCollide, ResolveAudioClips(ctx,
                "chips-collide-1", "chips-collide-2", "chips-collide-3", "chips-collide-4"));
            audio.SetVariationClips(SfxKind.Payout, ResolveAudioClips(ctx,
                "chips-stack-1", "chips-stack-2", "chips-stack-3", "chips-collide-1", "chips-collide-2", "chips-collide-3"));
            audio.SetVariationClips(SfxKind.DiceShake, ResolveAudioClips(ctx,
                "dice-shake-1", "dice-shake-2", "dice-shake-3"));
            AudioClip[] diceThrow = ResolveAudioClips(ctx,
                "dice-throw-1", "dice-throw-2", "dice-throw-3", "die-throw-1", "die-throw-2", "die-throw-3");
            audio.SetVariationClips(SfxKind.DiceRoll, diceThrow);
            audio.SetVariationClips(SfxKind.DiceThrow, diceThrow);
            audio.SetVariationClips(SfxKind.SlotSpin, ResolveAudioClips(ctx,
                "chips-handle-1", "chips-handle-2", "chips-handle-3"));
        }

        private static AudioClip[] ResolveAudioClips(BuilderContext ctx, params string[] names)
        {
            var clips = new List<AudioClip>();
            for (int i = 0; i < names.Length; i++)
            {
                AudioClip clip;
                if (ctx.ClipsByName.TryGetValue(names[i], out clip) && clip != null && !clips.Contains(clip))
                    clips.Add(clip);
            }
            return clips.Count > 0 ? clips.ToArray() : null;
        }

        // ------------------------------------------------------------------
        // Prefab kurucusu (Workshop sahnesinde kur, prefab kaydet, sahneyi kapat)
        // ------------------------------------------------------------------

        private static void BuildPrefabs(BuilderContext ctx)
        {
            ctx.WorkshopScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            ctx.WorkshopScene.name = "PrefabWorkshop";

            SavePrefab(ctx, "HudPanel", delegate (Transform root) { BuildHudPanel(ctx, root); });
            SavePrefab(ctx, "MainMenuPanel", delegate (Transform root) { BuildMainMenuPanel(ctx, root); });
            SavePrefab(ctx, "CharacterCreationPanel", delegate (Transform root) { BuildCharacterCreationPanel(ctx, root); });
            SavePrefab(ctx, "PlanPanel", delegate (Transform root) { BuildPlanPanel(ctx, root); });
            // W2b: kiyafet magazasi + personel paneli (kendi sol-alt dugmeleriyle acilir).
            SavePrefab(ctx, "WardrobeShopPanel", delegate (Transform root) { BuildWardrobeShopPanel(ctx, root); });
            SavePrefab(ctx, "StaffPanel", delegate (Transform root) { BuildStaffPanel(ctx, root); });
            SavePrefab(ctx, "NightReportPanel", delegate (Transform root) { BuildNightReportPanel(ctx, root); });
            SavePrefab(ctx, "InstantEventBar", delegate (Transform root) { BuildInstantEventBar(ctx, root); });
            SavePrefab(ctx, "DecisionEventCard", delegate (Transform root) { BuildDecisionCard(ctx, root); });
            SavePrefab(ctx, "CityMapPanel", delegate (Transform root) { BuildCityMapPanel(ctx, root); });
            SavePrefab(ctx, "CareerSummaryPanel", delegate (Transform root) { BuildCareerSummaryPanel(ctx, root); });
            SavePrefab(ctx, "PauseSettingsPanel", delegate (Transform root) { BuildPauseSettingsPanel(ctx, root); });
            SavePrefab(ctx, "ToastView", delegate (Transform root) { BuildToastView(ctx, root); });
            SavePrefab(ctx, "RankingPanel", delegate (Transform root) { BuildRankingPanel(ctx, root); });
            SavePrefab(ctx, "ThemeSetBadge", delegate (Transform root) { BuildThemeSetBadge(ctx, root); });
            // W3 (D-10/D-20): coklu kayit slotlari + anlatim panelleri.
            SavePrefab(ctx, "SaveSlotsPanel", delegate (Transform root) { BuildSaveSlotsPanel(ctx, root); });
            SavePrefab(ctx, "NewspaperPanel", delegate (Transform root) { BuildNewspaperPanel(ctx, root); });
            SavePrefab(ctx, "PhoneCallPanel", delegate (Transform root) { BuildPhoneCallPanel(ctx, root); });
            SavePrefab(ctx, "CutscenePanel", delegate (Transform root) { BuildCutscenePanel(ctx, root); });
            SavePrefab(ctx, "NarrativeDirectorPanel", delegate (Transform root) { BuildNarrativeDirectorPanel(ctx, root); });
        }

        public delegate void PanelBuilder(Transform root);

        private const string StableTempFolder = PrefabsFolder + "/__idstable_tmp__";

        private static void CleanupTempAsset(string tempPath)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(tempPath) != null)
            {
                AssetDatabase.DeleteAsset(tempPath);
            }
            if (File.Exists(tempPath)) File.Delete(tempPath);
            if (File.Exists(tempPath + ".meta")) File.Delete(tempPath + ".meta");
        }

        private static string EnsureStableTempFolder()
        {
            if (!AssetDatabase.IsValidFolder(StableTempFolder))
            {
                AssetDatabase.CreateFolder(PrefabsFolder, "__idstable_tmp__");
            }
            return StableTempFolder;
        }

        private static void CleanupStableTempFolderIfEmpty()
        {
            if (!AssetDatabase.IsValidFolder(StableTempFolder)) return;
            string absolute = Path.GetFullPath(StableTempFolder);
            if (Directory.Exists(absolute) && Directory.GetFiles(absolute).Length == 0
                && Directory.GetDirectories(absolute).Length == 0)
            {
                AssetDatabase.DeleteAsset(StableTempFolder);
            }
        }

        // QA18 fix T1 (REV-07 / TECH18-01): prefab uretimi idempotenttir.
        // Eski prefab'daki nesne/bilesen kimlikleri hiyerarsi yoluyla yeni
        // icerige tasinir; boylece sahnelerdeki prefab-instance override
        // hedefleri rebuild'de bayatlamaz.
        public static void SavePrefab(BuilderContext ctx, string prefabName, PanelBuilder builder)
        {
            var rootObject = new GameObject(prefabName, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(rootObject, ctx.WorkshopScene);
            var root = rootObject.transform;
            builder(root);
            // HE-52: MakeButton dışındaki buton kurucuları (hap/flat/sekme/satır/ikon
            // butonları) da aynı bileşeni alsın diye prefab kaydından önce tek geçiş.
            Button[] prefabButtons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < prefabButtons.Length; i++) EnsureButtonFeedback(prefabButtons[i]);
            string path = PrefabsFolder + "/" + prefabName + ".prefab";
            // FIX-28: prefab kökü kendi başına tam ekran gergin olsun. Eskiden
            // kök 100x100 (merkez) kalıp sahne prefab-instance override'ına
            // güveniyordu; prefab yeniden üretilince iç fileID'ler değişince
            // (DeleteAsset + SaveAsPrefabAsset) sahne override'ları düşüyor ve
            // panel merkezde 100x100 minik kalıyordu (02_character regresyonu).
            var rootRect = root as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }
            bool existed = File.Exists(path);
            string oldYaml = existed ? File.ReadAllText(path) : null;
            string tempFolder = EnsureStableTempFolder();
            string tempPath = tempFolder + "/" + prefabName + ".prefab";
            try
            {
                CleanupTempAsset(tempPath);
                PrefabUtility.SaveAsPrefabAsset(rootObject, tempPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rootObject);
            }
            if (!File.Exists(tempPath))
            {
                Debug.LogError("[SceneBuilder] Prefab gecici dosyasi yazilamadi: " + tempPath);
                CleanupStableTempFolderIfEmpty();
                return;
            }
            string newYaml = File.ReadAllText(tempPath);
            if (existed && !string.IsNullOrEmpty(oldYaml))
            {
                newYaml = StableIdYaml.RemapPrefabYaml(oldYaml, newYaml);
            }
            File.WriteAllText(path, newYaml, new UTF8Encoding(false));
            CleanupTempAsset(tempPath);
            CleanupStableTempFolderIfEmpty();
            AssetDatabase.ImportAsset(path,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        private static RectTransform AddRect(GameObject obj, Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            obj.name = name;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static GameObject Child(Transform parent, string name, params Type[] components)
        {
            var obj = new GameObject(name, components);
            obj.transform.SetParent(parent, false);
            return obj;
        }

        // RP-2 panel varyantları:
        //  Cream (varsayılan): ui_panel_frame_ai_a (krem + altın iç çizgi, 9-slice 36), tintsiz.
        //  Navy: ui_panel_frame_ai_dark (#1C2D3F gövde + #C9A45C altın çerçeve, 9-slice 36).
        //  Paper: ui_card_cream_a (krem kart, 9-slice 20).
        // Sprite bulunamazsa varyantın düz rengi kullanılır.
        private static RectTransform PanelRoot(BuilderContext ctx, Transform root, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            PanelVariant variant = PanelVariant.Cream)
        {
            var obj = Child(root, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            ApplyPanelStyle(ctx, image, variant);
            return AddRect(obj, root, name, anchorMin, anchorMax, offsetMin, offsetMax);
        }

        private static void ApplyPanelStyle(BuilderContext ctx, Image image, PanelVariant variant)
        {
            if (image == null) return;
            string key = UiTheme.PanelSpriteKeyFor(variant);
            string fallback = UiTheme.PanelFallbackSpriteKeyFor(variant);
            Sprite sprite = FindSprite(ctx, key, fallback, "ui_panel_frame_ai_a", "ui_panel_bg", "panel_bg");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.sprite = null;
                image.color = UiTheme.PanelColorFor(variant);
            }
        }

        // Krem kapsül (HUD kapsülü, rozetler, hız barı, sokak gece paneli):
        // ui_pill_bg_a 9-slice 32; yoksa krem düz renk.
        private static Image ApplyPillStyle(BuilderContext ctx, Image image, Color? fallbackColor = null)
        {
            if (image == null) return null;
            Sprite sprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = fallbackColor ?? UiTheme.Cream100;
            }
            return image;
        }

        // Krem kart (OBJECTIVES, EVENT LOG, tooltip, seçenek kartları):
        // ui_card_cream_a 9-slice 20; yoksa krem düz renk.
        private static Image ApplyCardStyle(BuilderContext ctx, Image image, Color? fallbackColor = null)
        {
            if (image == null) return null;
            Sprite sprite = FindSprite(ctx, UiTheme.CardSpriteKey, UiTheme.PillSpriteKey);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = fallbackColor ?? UiTheme.Cream100;
            }
            return image;
        }

        private static Image MakePill(BuilderContext ctx, Transform parent, string name, Color? fallbackColor = null)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyPillStyle(ctx, obj.GetComponent<Image>(), fallbackColor);
            obj.GetComponent<Image>().raycastTarget = false;
            return obj.GetComponent<Image>();
        }

        private static Image MakeCard(BuilderContext ctx, Transform parent, string name)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyCardStyle(ctx, obj.GetComponent<Image>());
            return obj.GetComponent<Image>();
        }

        // Modal panellerin ortak arkasi: tam ekran %60 karartma (BUG-09/15/16).
        // Panelden ONCE eklenir; kok nesne gizlenince birlikte gizlenir.
        private static void AddModalDim(Transform root)
        {
            var obj = Child(root, "ModalDim", typeof(RectTransform), typeof(Image));
            obj.GetComponent<Image>().color = ModalDimColor;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // Ayarlar paneli yalnizca SettingsPanel cocugunu gizler (kok Esc icin
        // aktif kalir); karartma bu yuzden panelin ilk cocugu olarak, panel
        // dikdortgenini ekranin tamamini ortacak sekilde tasiyarak kurulur.
        private static void AddModalDimInPanel(RectTransform panel)
        {
            var obj = Child(panel, "ModalDim", typeof(RectTransform), typeof(Image));
            obj.GetComponent<Image>().color = ModalDimColor;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-560f, -240f);
            rect.offsetMax = new Vector2(560f, 240f);
        }

        // Eski imza (diğer partial'lar kullanır): title=true başlık → Barlow
        // Bold + koyu mürekkep; title=false gövde → Barlow Regular. Limelight
        // gereken yerler MakeDisplayText kullanır.
        private static TextMeshProUGUI MakeText(BuilderContext ctx, Transform parent, string name, string text,
            float size, TextAlignmentOptions alignment, bool title, Color? color = null)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = color ?? (title ? UiTheme.TitleColor : UiTheme.TextColor);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            ApplyFont(tmp, FontForWeight(ctx, title ? 2 : 0));
            return tmp;
        }

        // RP-2 rol tabanlı metin: boyut + ağırlık + harf aralığı + yüzey rengi
        // UiTheme.TextRole tablosundan gelir. uppercase null ise rolün
        // varsayılanı (H1/H2/H3/HudLabel büyük harf) uygulanır.
        private static TextMeshProUGUI MakeTextRole(BuilderContext ctx, Transform parent, string name, string text,
            TextRole role, TextAlignmentOptions alignment, PanelVariant surface = PanelVariant.Cream,
            Color? color = null, bool? uppercase = null)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            bool upper = uppercase ?? UiTheme.IsUppercaseRole(role);
            string value = text ?? "";
            tmp.text = upper ? value.ToUpperInvariant() : value;
            tmp.fontSize = UiTheme.FontSizeFor(role);
            tmp.characterSpacing = UiTheme.CharacterSpacingFor(role);
            tmp.alignment = alignment;
            tmp.color = color ?? UiTheme.TextColorFor(surface);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            ApplyFont(tmp, FontForWeight(ctx, UiTheme.FontWeightFor(role)));
            return tmp;
        }

        // Limelight yalnız logo yedeği, gazete manşeti ve kesit başlığı için
        // (≥40 px). Diğer tüm başlıklar Barlow Bold'dur.
        private static TextMeshProUGUI MakeDisplayText(BuilderContext ctx, Transform parent, string name, string text,
            float size, TextAlignmentOptions alignment, Color? color = null)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = color ?? UiTheme.TitleColor;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            ApplyFont(tmp, ctx.TitleFont ?? FontForWeight(ctx, 2));
            return tmp;
        }

        // RP-2 buton sınıfları (UiTheme.ButtonVariant): Primary altın (varsayılan),
        // Secondary krem, Success yeşil, Danger kırmızı, GoldGhost şeffaf+altın,
        // NavySecondary lacivert+altın çerçeve. 9-slice sprite + ColorBlock +
        // UiButtonHover (1.03/0.97). Metin rengi sınıfa göre UiTheme'den gelir.
        private static Button MakeButton(BuilderContext ctx, Transform parent, string name, string label,
            float fontSize = 24f, ButtonVariant variant = ButtonVariant.Primary)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var image = obj.GetComponent<Image>();
            string key = UiTheme.ButtonSpriteKeyFor(variant);
            string fallbackKey = UiTheme.ButtonFallbackSpriteKeyFor(variant);
            Sprite primary = key != null ? FindSprite(ctx, key) : null;
            Sprite sprite = primary;
            if (sprite == null && fallbackKey != null && key != null) sprite = FindSprite(ctx, fallbackKey);
            if (variant == ButtonVariant.Primary && sprite == null) sprite = FindSprite(ctx, UiTheme.ButtonSpriteFallbackKey, "button_bg");
            bool hasSprite = sprite != null && variant != ButtonVariant.GoldGhost && variant != ButtonVariant.NavySecondary;
            if (variant == ButtonVariant.NavySecondary)
            {
                image.color = UiTheme.Navy700;
                image.sprite = null;
            }
            else if (hasSprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                bool tintedFallback = primary == null && (variant == ButtonVariant.Success || variant == ButtonVariant.Danger || variant == ButtonVariant.Secondary);
                image.color = tintedFallback ? UiTheme.ButtonColorFor(variant) : Color.white;
            }
            else
            {
                image.sprite = null;
                image.color = UiTheme.ButtonColorFor(variant);
            }
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = UiTheme.ButtonNormalColor,
                highlightedColor = UiTheme.ButtonHighlightedColor,
                pressedColor = UiTheme.ButtonPressedColor,
                selectedColor = UiTheme.ButtonSelectedColor,
                disabledColor = UiTheme.ButtonDisabledColor,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            EnsureButtonFeedback(button);
            var labelObj = Child(obj.transform, "Label", typeof(RectTransform));
            var rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            float padX = variant == ButtonVariant.NavySecondary ? 14f : 10f;
            rect.offsetMin = new Vector2(padX, 4f);
            rect.offsetMax = new Vector2(-padX, -4f);
            var tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            // BUG-R3-05: sabit yukseklikli butonda uzun metin tasmasin;
            // TMP otomatik kucultur (en az 18pt), gerekirse tek satir kirpar.
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(18f, fontSize);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = UiTheme.ButtonTextColorFor(variant);
            tmp.characterSpacing = 1.5f;
            ApplyFont(tmp, FontForWeight(ctx, 2));
            return button;
        }

        // HE-52: tüm butonlara basma efekti + tık sesi bileşeni (UiButtonSound içinde
        // UiJuice.ButtonPress bağlantısı da var). Idempotent; prefab'lara elle dokunulmaz.
        private static void EnsureButtonFeedback(Button button)
        {
            if (button == null) return;
            if (button.GetComponent<UiButtonSound>() == null)
                button.gameObject.AddComponent<UiButtonSound>();
        }

        /// <summary>
        /// Buton sınıfını çalışma anında değiştirir (örn. seçili hız düğmesi yeşil
        /// kapsül). Sprite/renk/metin rengini UiTheme'den uygular.
        /// </summary>
        private static void ApplyButtonVariant(BuilderContext ctx, Button button, ButtonVariant variant)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            if (image == null) return;
            string key = UiTheme.ButtonSpriteKeyFor(variant);
            string fallbackKey = UiTheme.ButtonFallbackSpriteKeyFor(variant);
            Sprite primary = key != null ? FindSprite(ctx, key) : null;
            Sprite sprite = primary;
            if (sprite == null && fallbackKey != null && key != null) sprite = FindSprite(ctx, fallbackKey);
            if (variant == ButtonVariant.NavySecondary)
            {
                image.sprite = null;
                image.color = UiTheme.Navy700;
            }
            else if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                bool tintedFallback = primary == null && (variant == ButtonVariant.Success || variant == ButtonVariant.Danger || variant == ButtonVariant.Secondary);
                image.color = tintedFallback ? UiTheme.ButtonColorFor(variant) : Color.white;
            }
            else
            {
                image.sprite = null;
                image.color = UiTheme.ButtonColorFor(variant);
            }
            TextMeshProUGUI label = UiLookup.FindText(button.transform, "Label");
            if (label != null) label.color = UiTheme.ButtonTextColorFor(variant);
        }

        /// <summary>
        /// Lacivert modal başlık şeridi (R-09/R-14/R-21 ortak dil): 60 px
        /// yüksekliğinde #162132 şerit, 2 px altın alt çizgi, 32 px ikon,
        /// Barlow Bold 32 px BÜYÜK HARF açık başlık, isteğe bağlı 40×40 X.
        /// Dönüş: başlık şeridinin RectTransform'u.
        /// </summary>
        private static RectTransform AddModalHeader(BuilderContext ctx, RectTransform panel, string title,
            string iconKey = null, bool withCloseButton = false, string titleName = "TitleText")
        {
            var headerObj = Child(panel, "Header", typeof(RectTransform), typeof(Image));
            var headerImage = headerObj.GetComponent<Image>();
            headerImage.color = UiTheme.ModalHeaderColor;
            var header = headerObj.GetComponent<RectTransform>();
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(14f, -14f - 60f);
            header.offsetMax = new Vector2(-14f, -14f);

            float textLeft = 24f;
            if (!string.IsNullOrEmpty(iconKey))
            {
                Sprite icon = FindSprite(ctx, iconKey);
                if (icon != null)
                {
                    var iconObj = Child(header, "HeaderIcon", typeof(RectTransform), typeof(Image));
                    var iconImage = iconObj.GetComponent<Image>();
                    iconImage.sprite = icon;
                    iconImage.preserveAspect = true;
                    iconImage.raycastTarget = false;
                    var iconRect = iconObj.GetComponent<RectTransform>();
                    iconRect.anchorMin = new Vector2(0f, 0.5f);
                    iconRect.anchorMax = new Vector2(0f, 0.5f);
                    iconRect.pivot = new Vector2(0f, 0.5f);
                    iconRect.anchoredPosition = new Vector2(20f, 0f);
                    iconRect.sizeDelta = new Vector2(34f, 34f);
                    textLeft = 64f;
                }
            }
            var titleText = MakeTextRole(ctx, header, titleName, title, TextRole.H2,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.Light100);
            titleText.verticalAlignment = VerticalAlignmentOptions.Middle;
            titleText.fontSize = 32f;
            titleText.overflowMode = TextOverflowModes.Ellipsis;
            var titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(textLeft, 2f);
            titleRect.offsetMax = new Vector2(withCloseButton ? -68f : -20f, -2f);

            var accentObj = Child(header, "HeaderAccent", typeof(RectTransform), typeof(Image));
            accentObj.GetComponent<Image>().color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
            accentObj.GetComponent<Image>().raycastTarget = false;
            var accent = accentObj.GetComponent<RectTransform>();
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(1f, 0f);
            accent.pivot = new Vector2(0.5f, 0f);
            accent.offsetMin = new Vector2(8f, 0f);
            accent.offsetMax = new Vector2(-8f, 2f);

            if (withCloseButton)
            {
                var close = MakeButton(ctx, header, "HeaderCloseButton", "X", 22f, ButtonVariant.Secondary);
                var closeRect = close.GetComponent<RectTransform>();
                closeRect.anchorMin = new Vector2(1f, 0.5f);
                closeRect.anchorMax = new Vector2(1f, 0.5f);
                closeRect.pivot = new Vector2(1f, 0.5f);
                closeRect.anchoredPosition = new Vector2(-10f, 0f);
                closeRect.sizeDelta = new Vector2(40f, 40f);
            }
            return header;
        }

        private static RectTransform FixedRect(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform StretchTopLeft(Transform parent, string name, float top, float height, float width = 0f)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = width <= 0f ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            // BUG-11/12 kok neden: offsetMin/Max y yonleri terse yazilmisti;
            // rect negatif yukseklige donup uste capali cocuklar (HUD
            // kutucuklari) top+height kadar asagiya kayiyordu ve yan
            // paneller HUD'un ustune biniyordu. StretchTop ile ayni duzen:
            // min = alt kenar (-top-height), max = ust kenar (-top).
            rect.offsetMin = new Vector2(0f, -top - height);
            rect.offsetMax = new Vector2(width, -top);
            return rect;
        }

        private static void AddVerticalList(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            // "BuildSection/ItemButtonsRoot" gibi yollar: ara düğümü kur, yaprağı içine yerleştir.
            Transform holder = parent;
            string leafName = name;
            int slash = name.IndexOf('/');
            if (slash >= 0)
            {
                var holderObj = Child(parent, name.Substring(0, slash), typeof(RectTransform));
                AddRect(holderObj, parent, holderObj.name, anchorMin, anchorMax, offsetMin, offsetMax);
                holder = holderObj.transform;
                leafName = name.Substring(slash + 1);
            }
            var obj = Child(holder, leafName, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            if (slash >= 0)
            {
                // Ara dugum (holder) dikdortgeni tasiyor; yaprak onu doldurur.
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            else
            {
                // BUG-11/15/16 kok nedeni: onceki surum yaprak koku her zaman
                // panelin tamamini dolduracak sekilde buyutuyordu; liste satiri
                // (orn. CityMap mekani) basligin ustune biniyordu. Gecilen
                // dikdortgeni aynen uygula.
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.offsetMin = offsetMin;
                rect.offsetMax = offsetMax;
            }
            rect.gameObject.AddComponent<VerticalLayoutGroup>();
            var layout = rect.gameObject.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static void PlaceFixed(GameObject obj, float x, float y, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchCenter(Transform child, float x, float y, float width, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Transform Section(RectTransform panel, string name, float top, float height)
        {
            var obj = Child(panel, name, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(0f, -top - height);
            rect.offsetMax = new Vector2(0f, -top);
            return obj.transform;
        }

        private static void StretchTop(Transform child, float top, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(24f, -top - height);
            rect.offsetMax = new Vector2(-24f, -top);
        }

        private static void PlaceSectionText(Transform child, float x, float top, float width, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        // ------------------------------------------------------------------
        // Sahne kurulumu
        // ------------------------------------------------------------------

        private static readonly string[] AllScenes = { "MainMenu", "CityMap", "Venue", "CareerSummary" };

        private static void BuildScenes(BuilderContext ctx)
        {
            for (int i = 0; i < AllScenes.Length; i++)
            {
                string sceneName = AllScenes[i];
                try
                {
                    BuildScene(ctx, sceneName);
                }
                catch (Exception ex)
                {
                    Debug.LogError("[SceneBuilder] Scene failed: " + sceneName + " — " + ex.Message);
                    if (Application.isBatchMode) throw;
                }
            }
            // QA18 fix T1: rebuild sonrasi ana menu acik kalir.
            string mainMenuPath = ScenesFolder + "/MainMenu.unity";
            if (File.Exists(mainMenuPath))
            {
                EditorSceneManager.OpenScene(mainMenuPath, OpenSceneMode.Single);
            }
        }

        private static void BuildScene(BuilderContext ctx, string sceneName)
        {
            string path = ScenesFolder + "/" + sceneName + ".unity";
            bool existed = File.Exists(path);
            string oldYaml = existed ? File.ReadAllText(path) : null;
            Scene scene;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                scene.name = sceneName;
            }

            DeleteRoot(scene, "Canvas");
            DeleteRoot(scene, "EventSystem");
            DeleteRoot(scene, "Systems");
            DeleteRoot(scene, "Audio");
            DeleteRoot(scene, "GameSession");
            DeleteRoot(scene, "Main Camera");
            DeleteRoot(scene, "Global Light 2D");
            DeleteRoot(scene, "Grid");
            DeleteRoot(scene, "RoomsRoot");
            DeleteRoot(scene, "ItemsRoot");
            DeleteRoot(scene, "CustomersRoot");
            DeleteRoot(scene, "VenueBackground");
            DeleteRoot(scene, VenueLighting.VolumeRootName);

            CreateCamera(scene);
            CreateGlobalLight(scene);
            CreateEventSystem(scene);
            Transform canvas = CreateCanvas(scene);

            switch (sceneName)
            {
                case "MainMenu": BuildMainMenuScene(ctx, scene, canvas); break;
                case "CityMap": BuildCityMapScene(ctx, scene, canvas); break;
                case "Venue": BuildVenueScene(ctx, scene, canvas); break;
                case "CareerSummary": BuildCareerSummaryScene(ctx, scene, canvas); break;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            // QA18 fix T1: ara sahneye kaydet, eski sahneyle hiyerarsi
            // kimligi uzerinden yerel fileID'leri sabitle, nihai dosyaya yaz.
            string tempScenePath = ScenesFolder + "/__stable_" + sceneName + ".unity";
            CleanupTempAsset(tempScenePath);
            EditorSceneManager.SaveScene(scene, tempScenePath);
            string newYaml = File.ReadAllText(tempScenePath);
            string finalYaml = oldYaml != null
                ? StableIdYaml.RemapSceneYaml(oldYaml, newYaml)
                : newYaml;
            File.WriteAllText(path, finalYaml, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path,
                ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            // Ayni karede nihai yolu Single modda ac: gecici sahne kapanir,
            // "son yuklu sahne kapatilamaz" uyarisi olusmaz.
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            CleanupTempAsset(tempScenePath);
            Debug.Log("[SceneBuilder] Built scene: " + path + (existed ? " (stable ids)" : ""));
        }

        private static void DeleteRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    UnityEngine.Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static void CreateCamera(Scene scene)
        {
            var obj = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.tag = "MainCamera";
            obj.transform.position = new Vector3(0f, 0f, -10f);
            var camera = obj.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            // Referans R-16/R-17/R-20: diorama çevresi slate lacivert zemin (#2A3949).
            camera.backgroundColor = UiTheme.SceneSlate;
            obj.AddComponent<AudioListener>();
            var data = obj.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Base;
        }

        private static void CreateGlobalLight(Scene scene)
        {
            var obj = new GameObject("Global Light 2D");
            SceneManager.MoveGameObjectToScene(obj, scene);
            var light = obj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            // Varsayılan davranış korunur: tüm sahnelerde beyaz, 1.0.
            // Venue'nun T1 ışık tabanı BuildVenueScene içinden ayrıca uygulanır.
        }

        // HE-18 (M12): Venue color grading Volume'u. Kök her rebuild'de silinip
        // yeniden kurulur (StableIdYaml aynı kimliği korur); profil asset'i ise
        // bul-ya-da-oluştur ile yerinde güncellenir; GUID ve alt nesne kimlikleri
        // sabit kalır, mevcut asset silinip yeniden yaratılmaz.
        private static Volume CreateVenueVolume(Scene scene)
        {
            // HE-18 (M12) R2-01: 2D renderer post-process verisi boşsa color
            // grading ekranda hiç çalışmaz; renderer asset'ini burada doldur.
            EnsureVenueRendererPostProcessData();
            VolumeProfile profile = EnsureVenueVolumeProfile();
            var obj = new GameObject(VenueLighting.VolumeRootName);
            SceneManager.MoveGameObjectToScene(obj, scene);
            var volume = obj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = VenueLighting.VolumePriority;
            volume.weight = 1f;
            volume.blendDistance = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        // HE-18 (M12) R2-01: URP 2D renderer'ın m_PostProcessData alanı boşken
        // m_PostProcess hiç oluşturulmaz ve color grading sessizce çalışmaz.
        // Alan boşsa paketteki PostProcessData atanır; doluysa hiç yazılmaz.
        // postProcessData özelliği internal olduğundan SerializedObject kullanılır.
        private static void EnsureVenueRendererPostProcessData()
        {
            Renderer2DData rendererData =
                AssetDatabase.LoadAssetAtPath<Renderer2DData>(VenueLighting.RendererDataPath);
            if (rendererData == null)
            {
                Debug.LogError("[SceneBuilder] " + VenueLighting.RendererDataPath + " Renderer2DData olarak bulunamadı; 2D renderer post-process verisi atanmadı.");
                return;
            }

            var serialized = new SerializedObject(rendererData);
            SerializedProperty postProcessData = serialized.FindProperty("m_PostProcessData");
            if (postProcessData == null)
            {
                Debug.LogError("[SceneBuilder] " + VenueLighting.RendererDataPath + " içinde m_PostProcessData alanı bulunamadı; post-process verisi atanmadı.");
                return;
            }
            if (postProcessData.objectReferenceValue != null) return;

            PostProcessData packageData =
                AssetDatabase.LoadAssetAtPath<PostProcessData>(VenueLighting.PostProcessDataPath);
            if (packageData == null)
            {
                Debug.LogError("[SceneBuilder] " + VenueLighting.PostProcessDataPath + " bulunamadı; 2D renderer post-process verisi atanmadı.");
                return;
            }

            postProcessData.objectReferenceValue = packageData;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);
            AssetDatabase.SaveAssets();
        }

        private static VolumeProfile EnsureVenueVolumeProfile()
        {
            EnsureFolder("Assets/_Project/Settings");
            string path = VenueLighting.VolumeProfilePath;
            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            VolumeProfile profile = existing as VolumeProfile;
            if (existing != null && profile == null)
            {
                Debug.LogError("[SceneBuilder] " + path + " bir VolumeProfile değil; asset korunuyor, color grading atanmadı.");
                return null;
            }
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "HouseEdgeVenueVolume";
                AssetDatabase.CreateAsset(profile, path);
            }

            ColorAdjustments color = EnsureVolumeComponent<ColorAdjustments>(profile);
            color.active = true;
            color.postExposure.overrideState = false;
            color.postExposure.value = VenueLighting.ColorPostExposure;
            color.contrast.overrideState = true;
            color.contrast.value = VenueLighting.ColorContrast;
            color.colorFilter.overrideState = false;
            color.colorFilter.value = Color.white;
            color.hueShift.overrideState = false;
            color.hueShift.value = 0f;
            color.saturation.overrideState = true;
            color.saturation.value = VenueLighting.ColorSaturation;

            SplitToning split = EnsureVolumeComponent<SplitToning>(profile);
            split.active = true;
            split.shadows.overrideState = true;
            split.shadows.value = VenueLighting.ShadowTint;
            split.highlights.overrideState = true;
            split.highlights.value = VenueLighting.HighlightTint;
            split.balance.overrideState = true;
            split.balance.value = VenueLighting.SplitToningBalance;

            EditorUtility.SetDirty(color);
            EditorUtility.SetDirty(split);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T EnsureVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component;
            if (profile.TryGet(out component) && component != null) return component;
            component = profile.Add<T>(false);
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static void CreateEventSystem(Scene scene)
        {
            var obj = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.AddComponent<EventSystem>();
            obj.AddComponent<InputSystemUIInputModule>();
            var standalone = obj.GetComponent<StandaloneInputModule>();
            if (standalone != null) UnityEngine.Object.DestroyImmediate(standalone);
        }

        private static Transform CreateCanvas(Scene scene)
        {
            var obj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(obj, scene);
            var canvas = obj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // BUG-R4-01: UI, dünya sprite'larının her zaman üstünde. Overlay
            // modda zaten öndedir; sortingOrder, ScreenSpaceCamera'ya çevrilen
            // görüntülerde de UI'ın önde çizilmesini garanti eder.
            canvas.sortingOrder = VenueSorting.UiCanvasOrder;
            var scaler = obj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(UiA11y.CanvasReferenceWidth, UiA11y.CanvasReferenceHeight);
            // A11Y18-03: 1280x720 dahil ayni ölçek formülü UiA11y'de test edilir.
            scaler.matchWidthOrHeight = UiA11y.CanvasMatchWidthOrHeight;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            return obj.transform;
        }

        private static GameObject CreateSystems(Scene scene, BuilderContext ctx, Action<GameObject> configure)
        {
            // BUG-R2-01: AudioManager yöneticilerle aynı Systems kökünde
            // olursa yinelenen singleton Awake'i kökü yok edip tüm
            // yöneticileri siler. Kalıcı ses bileşeni ayrı "Audio"
            // GameObject'inde durur; Systems yalnızca sahne yöneticilerini
            // ve GameBootstrap'ı taşır.
            var audioObj = new GameObject("Audio");
            SceneManager.MoveGameObjectToScene(audioObj, scene);
            var audio = audioObj.AddComponent<AudioManager>();
            ApplyAudioClips(ctx, audio);

            var obj = new GameObject("Systems");
            SceneManager.MoveGameObjectToScene(obj, scene);
            var bootstrap = obj.AddComponent<GameBootstrap>();
            SetSerializedRef(bootstrap, "catalogAsset", ReloadCatalogIfUnloaded(ctx));
            SetSerializedRef(bootstrap, "titleFontAsset", ctx.TitleFont);
            SetSerializedRef(bootstrap, "bodyFontAsset", ctx.BodyFont);
            // UX-D: Kara Necmi ogretici overlay'i her sahnede Systems kokunde;
            // balon kendi Canvas'ini kurar, diger panellere bagimli degildir.
            var tutorial = obj.AddComponent<TutorialController>();
            SetSerializedRef(tutorial, "portraitNeutral", FindSprite(ctx, "chr_kara_necmi_portrait_neutral"));
            SetSerializedRef(tutorial, "portraitTeasing", FindSprite(ctx, "chr_kara_necmi_portrait_teasing"));
            SetSerializedRef(tutorial, "portraitSerious", FindSprite(ctx, "chr_kara_necmi_portrait_serious"));
            // RP-2: krem konuşma balonu + altın/krem buton sprite'ları (9-slice).
            SetSerializedRef(tutorial, "bubbleSprite", FindSprite(ctx, UiTheme.CardSpriteKey, UiTheme.PillSpriteKey));
            SetSerializedRef(tutorial, "goldButtonSprite", FindSprite(ctx, UiTheme.ButtonSpriteKey));
            SetSerializedRef(tutorial, "creamButtonSprite", FindSprite(ctx, UiTheme.ButtonCreamSpriteKey, UiTheme.ButtonCreamFallbackKey));
            if (configure != null) configure(obj);
            return obj;
        }

        // EditorSceneManager.OpenScene (Single) kullanilmayan asset'leri
        // bosaltir; LoadAssetAtPath ile bellekte tutulan katalog referansi
        // sahte-null'a duser. Kullanim aninda yeniden yukleyip ctx'i guncelleriz.
        private static ContentCatalog ReloadCatalogIfUnloaded(BuilderContext ctx)
        {
            if (ctx.Catalog == null)
            {
                ctx.Catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogPath);
            }
            return ctx.Catalog;
        }

        private static void SetSerializedRef(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            if (target == null || value == null) return;
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] Serialized alan bulunamadı: " + propertyName + " (" + target.GetType().Name + ")");
                return;
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstantiatePanel(BuilderContext ctx, string prefabName, Transform canvas, bool active = true)
        {
            string path = PrefabsFolder + "/" + prefabName + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning("[SceneBuilder] Prefab bulunamadı: " + path);
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, canvas.gameObject.scene);
            instance.transform.SetParent(canvas, false);
            var rect = instance.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            instance.SetActive(active);
        }

        // Arka plan sprite'ini kamera gorunur yuksekligine (orthoSize 5 -> 10
        // birim) sigdirir; placeholder'lar farkli PPU/boyutta olabilir.
        private static void FitBackgroundToCamera(GameObject bgObj, Sprite bg)
        {
            FitBackgroundToCamera(bgObj, bg, 10f);
        }

        private static void FitBackgroundToCamera(GameObject bgObj, Sprite bg, float targetHeight)
        {
            float heightWorld = bg.rect.height / Mathf.Max(1f, bg.pixelsPerUnit);
            if (heightWorld <= 0f) return;
            float scale = targetHeight / heightWorld;
            bgObj.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static void SetSerializedSpriteArray(UnityEngine.Object target, string propertyName, List<UnityEngine.Object> sprites)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] " + target.GetType().Name + "." + propertyName + " alanı bulunamadı.");
                return;
            }
            property.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateWorldRoot(Scene scene, string name)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            return obj;
        }

        private static void UpdateBuildSettings()
        {
            var wanted = new HashSet<string>();
            var scenes = new List<EditorBuildSettingsScene>();
            for (int i = 0; i < AllScenes.Length; i++)
            {
                string path = ScenesFolder + "/" + AllScenes[i] + ".unity";
                wanted.Add(path);
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (!wanted.Contains(existing[i].path))
                {
                    scenes.Add(existing[i]);
                }
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    /// <summary>
    /// HE-18 (M12): Venue color grading değerleri (öneri; son onay #194 HE-22).
    /// Color grading tek ortak profildir. Venue Global Light 2D tabanı TierLightRig
    /// ile tek kaynaktan (TierLightPalette T1 profili) okunur; burada kopya ışık
    /// sabiti tutulmaz.
    /// </summary>
    public static class VenueLighting
    {
        public const string VolumeRootName = "Venue Volume";
        public const string VolumeProfilePath = "Assets/_Project/Settings/HouseEdgeVenueVolume.asset";
        public const string RendererDataPath = "Assets/_Project/Settings/HouseEdge2DRenderer.asset";
        public const string PostProcessDataPath = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
        public const float VolumePriority = 1f;

        // ColorAdjustments — ılımlı ortak ton: hafif kontrast + hafif düşük doygunluk.
        public const float ColorPostExposure = 0f;
        public const float ColorContrast = 5f;
        public const float ColorSaturation = -4f;

        // SplitToning — gölgeler hafif slate-mavi (arka plan #2A3949), ışıklar
        // hafif sıcak krem; basamak rengini ezmeyecek kadar düşük sapma.
        public static readonly Color ShadowTint = new Color(0.47f, 0.50f, 0.55f, 1f);
        public static readonly Color HighlightTint = new Color(0.55f, 0.52f, 0.47f, 1f);
        public const float SplitToningBalance = -5f;
    }
}
#endif
