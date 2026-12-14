#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Sahne/prefab kurulumunu kodla yapan idempotent builder (menü:
    /// House Edge/Build/Rebuild All Scenes). Bilinen kökler (Canvas,
    /// EventSystem, Systems, Main Camera, Global Light 2D) her koşuda
    /// silinip yeniden kurulur; UI prefab'ları Assets/_Project/Prefabs/UI/
    /// altında aynı isimlerle yenilenir. Katalog, fontlar, sprite ve ses
    /// klipleri AssetDatabase yolundan bulunur; bulunamazsa uyarı verilir
    /// ama kurulum çökmeden tamamlanır.
    ///
    /// Canvas: 1920×1080 referans, ScaleWithScreenSize, match 0.5 (D-17).
    /// EventSystem: InputSystemUIInputModule (yeni Input System).
    /// Venue ızgarası: Grid cellSize (1, 0.5) izometrik taban.
    /// </summary>
    public static class SceneBuilder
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
        // ikinci satir). Sag yan paneller (Plan, CityMap) ve StreetPanel bu
        // yukseklik + 8px bosluk altindan baslar; hicbir HUD etiketi panel
        // altinda kalmaz.
        private const float HudTotalHeight = 88f;
        private const float HudBottomOffset = HudTotalHeight + 8f;

        // Venue oda icerigi (Grid/Items/Rooms/Customers kokleri) PlanPanel'in
        // (640px, sagda) solundaki gorunur alana ortalanir: 1920 referans
        // genisliginde gorunur merkez 632px, kamera genisligi (ortho 5,
        // 16:9) 17.78 birim oldugundan kaydirma -328/1920*17.78 = -3.04.
        private const float VenueContentOffsetX = -3.04f;

        private class BuilderContext
        {
            public ContentCatalog Catalog;
            public TMP_FontAsset TitleFont;
            public TMP_FontAsset BodyFont;
            public readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
            public readonly Dictionary<SfxKind, AudioClip> Sfx = new Dictionary<SfxKind, AudioClip>();
            public AudioClip RainClip;
            public Scene WorkshopScene;
        }

        [MenuItem("House Edge/Build/Rebuild All Scenes")]
        public static void RebuildAllScenes()
        {
            var ctx = new BuilderContext();
            try
            {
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
            }
            finally
            {
                if (ctx.WorkshopScene.IsValid() && ctx.WorkshopScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(ctx.WorkshopScene, true);
                }
            }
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

        private static void LoadFonts(BuilderContext ctx)
        {
            string[] guids = new List<string>(AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontsFolder }))
                .Concat(AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets/_Project/Art" }))
                .ToArray();
            var seen = new HashSet<string>();
            for (int i = 0; i < guids.Length; i++)
            {
                if (!seen.Add(guids[i])) continue;
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (font == null) continue;
                string name = font.name.ToLowerInvariant();
                if (ctx.TitleFont == null && name.Contains("limelight")) ctx.TitleFont = font;
                else if (ctx.BodyFont == null && name.Contains("barlow")) ctx.BodyFont = font;
            }
            if (ctx.TitleFont == null) Debug.LogWarning("[SceneBuilder] Limelight TMP font asset bulunamadı (Assets/_Project/Art/Fonts). Başlıklar TMP varsayılanıyla kurulur.");
            if (ctx.BodyFont == null) Debug.LogWarning("[SceneBuilder] Barlow TMP font asset bulunamadı (Assets/_Project/Art/Fonts). Gövde TMP varsayılanıyla kurulur.");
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
                if (name.Contains("jackpot")) ctx.Sfx[SfxKind.Jackpot] = clip;
                else if (name.Contains("card")) ctx.Sfx[SfxKind.CardDeal] = clip;
                else if (name.Contains("dice")) ctx.Sfx[SfxKind.DiceRoll] = clip;
                else if (name.Contains("chip")) ctx.Sfx[SfxKind.ChipStack] = clip;
                else if (name.Contains("slot")) ctx.Sfx[SfxKind.SlotSpin] = clip;
                else if (name.Contains("cash") || name.Contains("register")) ctx.Sfx[SfxKind.CashRegister] = clip;
                else if (name.Contains("click") || name.Contains("ui")) ctx.Sfx[SfxKind.UiClick] = clip;
                else if (name.Contains("rain")) ctx.RainClip = clip;
            }
        }

        private static void ApplyAudioClips(BuilderContext ctx, AudioManager audio)
        {
            if (audio == null) return;
            foreach (var pair in ctx.Sfx) audio.SetClip(pair.Key, pair.Value);
            if (ctx.RainClip != null) audio.SetAmbienceClip(AmbienceKind.StreetRain, ctx.RainClip);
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
            SavePrefab(ctx, "MiniGameHostPanel", delegate (Transform root) { BuildMiniGameHostPanel(ctx, root); });
            SavePrefab(ctx, "StreetPlayPanel", delegate (Transform root) { BuildStreetPlayPanel(ctx, root); });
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

        private delegate void PanelBuilder(Transform root);

        private static void SavePrefab(BuilderContext ctx, string prefabName, PanelBuilder builder)
        {
            var rootObject = new GameObject(prefabName, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(rootObject, ctx.WorkshopScene);
            var root = rootObject.transform;
            builder(root);
            string path = PrefabsFolder + "/" + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            PrefabUtility.SaveAsPrefabAsset(rootObject, path);
            UnityEngine.Object.DestroyImmediate(rootObject);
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

        private static RectTransform PanelRoot(BuilderContext ctx, Transform root, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var obj = Child(root, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            // UIS tema: koyu lacivert türevi çerçeve, 9-slice. Krem orijinal
            // bulunursa koyu tint ile; sprite yoksa düz panel rengi.
            Sprite sprite = FindSprite(ctx, UiTheme.PanelSpriteKey, UiTheme.PanelSpriteFallbackKey, "ui_panel_bg", "panel_bg");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = sprite.name.Contains("dark") ? Color.white : UiTheme.PanelTint;
            }
            else
            {
                image.color = PanelColor;
            }
            return AddRect(obj, root, name, anchorMin, anchorMax, offsetMin, offsetMax);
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
            TMP_FontAsset font = title ? ctx.TitleFont : ctx.BodyFont;
            if (font != null) { tmp.font = font; if (font.material != null) tmp.material = font.material; }
            return tmp;
        }

        private static Button MakeButton(BuilderContext ctx, Transform parent, string name, string label, float fontSize = 24f)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var image = obj.GetComponent<Image>();
            // UIS tema: altın buton sprite'ı 9-slice; hover/pressed/disabled
            // geçişleri UiTheme ColorBlock'ından, hover ölçeği UiButtonHover'dan.
            Sprite sprite = FindSprite(ctx, UiTheme.ButtonSpriteKey, UiTheme.ButtonSpriteFallbackKey, "button_bg");
            bool hasSprite = sprite != null;
            if (hasSprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = ButtonColor;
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
            var labelObj = Child(obj.transform, "Label", typeof(RectTransform));
            var rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(8f, 2f);
            rect.offsetMax = new Vector2(-8f, -2f);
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
            tmp.color = hasSprite ? UiTheme.ButtonTextColor : UiTheme.ButtonTextFallbackColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            return button;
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

        // ------------------------------------------------------------------
        // Panel tanımları (isim sözleşmesi ilgili C# bileşenleriyle bire bir)
        // ------------------------------------------------------------------

        // BUG-14: ust cubuk ana satir + ince satir. Satir 1: esit genislikli
        // yedi kaynak kutusu (Cash/Reputation/Heat/Trust/Last night/
        // Commissioner/Credit).
        // Ince satirda Night/Phase/Location + Tables (asagida kurulur).
        // Satir 2: gece + konum solda, Tables saga dayali. Metinler TopBar'in
        // dogrudan cocuklaridir;
        // HudController'in "TopBar/<Ad>" yolu aynen calismaya devam eder.
        private static void BuildHudPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<HudController>();
            var topBar = StretchTopLeft(root, "TopBar", 0f, HudTotalHeight);
            topBar.gameObject.AddComponent<Image>().color = UiTheme.BarColor;

            // BUG-11/12/R2-04/R3: ana satirda ekran genisligine sigan 7 esit
            // kutucuk (16px kenar, 9px aralik, 262px genislik): Cash,
            // Reputation, Heat, Trust, Satisfaction (Last night),
            // Commissioner, Credit. Ince ikinci satir: Night/Phase/Location
            // + saga dayali Tables dugmesi. Toplam yukseklik HudTotalHeight.
            // UIS: AIH ikon kümesi (game-icons yerine). Trust varsayılanı orta
            // seviye kalkan; düşük/yüksek anahtarları UiTheme'de hazır.
            string[] chipIcons =
            {
                UiTheme.HudCashIconKey, UiTheme.HudReputationIconKey, UiTheme.HudHeatIconKey,
                UiTheme.HudTrustMedIconKey, UiTheme.HudSatisfactionIconKey, UiTheme.HudCommissionerIconKey,
                UiTheme.HudCreditIconKey
            };
            string[] chipNames =
            {
                "CashText", "ReputationText", "HeatText", "TrustText", "SatisfactionText", "CommissionerText", "CreditText"
            };
            string[] chipTexts =
            {
                "$0", "Reputation 20/100", "Heat 0/100", "Trust 50/100", "Satisfaction (last night) 50/100", "Commissioner 20/100", "Credit 50"
            };
            // H-17: ikincil çipler (Commissioner/Credit) ana kaynakların
            // gerisinde, daha küçük puntoyla yarışmaz.
            float[] chipFonts = { 28f, 22f, 22f, 22f, 22f, 18f, 18f };
            const float chipWidth = 262f;
            const float chipGap = 9f;
            for (int i = 0; i < chipNames.Length; i++)
            {
                float x = 16f + i * (chipWidth + chipGap);
                MakeHudChip(ctx, topBar, chipIcons[i], chipNames[i], chipTexts[i], x, 24f, chipWidth, 40f, chipFonts[i]);
            }

            MakeHudIcon(ctx, topBar, "NightIcon", "moon", 16f, 66f, 24f);
            MakeText(ctx, topBar, "NightText", "Night 1 / 60", 20f, TextAlignmentOptions.Left, false);
            PlaceInTopBar(FindTextObj(topBar, "NightText"), 44f, 280f, 66f);
            FindTextObj(topBar, "NightText").GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 28f);
            MakeText(ctx, topBar, "TierText", "Street", 20f, TextAlignmentOptions.Left, false);
            PlaceInTopBar(FindTextObj(topBar, "TierText"), 332f, 1404f, 66f);
            FindTextObj(topBar, "TierText").GetComponent<RectTransform>().sizeDelta = new Vector2(1404f, 28f);

            var miniGameButton = MakeButton(ctx, topBar, "MiniGameButton", "Tables", 18f);
            PlaceHudRect(miniGameButton.gameObject, 1744f, 66f, 160f, 28f);

            var goals = StretchTopLeft(root, "GoalsPanel", HudBottomOffset, 152f, 760f);
            goals.gameObject.AddComponent<Image>().color = UiTheme.BarColor;
            MakeText(ctx, goals, "Goal1Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal1Text").gameObject, 16f, 4f, 720f, 36f);
            MakeText(ctx, goals, "Goal2Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal2Text").gameObject, 16f, 44f, 720f, 36f);
            MakeText(ctx, goals, "Goal3Text", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(goals.transform.Find("Goal3Text").gameObject, 16f, 84f, 720f, 36f);
            // H-01 ilerleme çubuğu: $500 harita eşiğine dolum (HudController doldurur).
            var goalBarBg = Child(goals, "GoalProgressBarBg", typeof(RectTransform), typeof(Image));
            goalBarBg.GetComponent<Image>().color = UiTheme.BarTrackColor;
            PlaceFixed(goalBarBg, 16f, 126f, 720f, 14f);
            var goalBarFill = Child(goals, "GoalProgressFill", typeof(RectTransform), typeof(Image));
            var goalBarFillImage = goalBarFill.GetComponent<Image>();
            goalBarFillImage.type = Image.Type.Filled;
            goalBarFillImage.fillMethod = Image.FillMethod.Horizontal;
            goalBarFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            goalBarFillImage.color = UiTheme.BarFillColor;
            goalBarFillImage.fillAmount = 0f;
            PlaceFixed(goalBarFill, 16f, 126f, 720f, 14f);

            var speedObj = Child(root, "SpeedControls", typeof(RectTransform));
            var speed = speedObj.GetComponent<RectTransform>();
            speed.anchorMin = new Vector2(1f, 0f);
            speed.anchorMax = new Vector2(1f, 0f);
            speed.pivot = new Vector2(1f, 0f);
            speed.sizeDelta = new Vector2(560f, 64f);
            speed.anchoredPosition = new Vector2(-16f, 16f);
            speedObj.AddComponent<Image>().color = UiTheme.BarColor;

            MakeButton(ctx, speed, "PauseButton", "II", 24f);
            PlaceFixed(speed.transform.Find("PauseButton").gameObject, 36f, 10f, 64f, 44f);
            MakeButton(ctx, speed, "Speed1Button", "1x", 24f);
            PlaceFixed(speed.transform.Find("Speed1Button").gameObject, 104f, 10f, 60f, 44f);
            MakeButton(ctx, speed, "Speed2Button", "2x", 24f);
            PlaceFixed(speed.transform.Find("Speed2Button").gameObject, 168f, 10f, 60f, 44f);
            MakeButton(ctx, speed, "Speed3Button", "3x", 24f);
            PlaceFixed(speed.transform.Find("Speed3Button").gameObject, 232f, 10f, 60f, 44f);
            MakeText(ctx, speed, "SpeedStateText", "", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(speed.transform.Find("SpeedStateText").gameObject, 300f, 10f, 120f, 44f);
            MakeText(ctx, speed, "TimeLeftText", "", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(speed.transform.Find("TimeLeftText").gameObject, 424f, 10f, 120f, 44f);
        }

        private static Transform FindTextObj(Transform parent, string name)
        {
            return parent.Find(name);
        }

        // centreY: cubugun ust kenarindan asagi merkez uzakligi.
        private static void PlaceInTopBar(Transform child, float x, float width, float centreY)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -centreY);
            rect.sizeDelta = new Vector2(width, 40f);
        }

        private static void PlaceHudRect(GameObject obj, float x, float centreY, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -centreY);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void MakeHudIcon(BuilderContext ctx, Transform topBar, string iconName, string spriteKey,
            float x, float centreY, float size)
        {
            var obj = Child(topBar, iconName, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            Sprite sprite = FindSprite(ctx, spriteKey);
            if (sprite == null)
            {
                // AI ikon bulunamazsa eski game-icons karşılığına düş.
                string legacy = LegacyHudIconKey(spriteKey);
                if (legacy != null) sprite = FindSprite(ctx, legacy);
            }
            if (sprite != null) image.sprite = sprite;
            PlaceHudRect(obj, x, centreY, size, size);
        }

        // AIH ikonu eksikse eski game-icons dosya adı (yedek zinciri).
        private static string LegacyHudIconKey(string spriteKey)
        {
            switch (spriteKey)
            {
                case UiTheme.HudCashIconKey: return "cash";
                case UiTheme.HudReputationIconKey: return "star-medal";
                case UiTheme.HudHeatIconKey: return "flame";
                case UiTheme.HudTrustLowIconKey:
                case UiTheme.HudTrustMedIconKey:
                case UiTheme.HudTrustHighIconKey: return "thumb-up";
                case UiTheme.HudSatisfactionIconKey: return "meeple-group";
                case UiTheme.HudCommissionerIconKey: return "police-badge";
                case UiTheme.HudCreditIconKey: return "credits-currency";
                default: return null;
            }
        }

        // Esit aralıklı kaynak kutucugu: arka plan + ikon (Art/Icons) + deger
        // metni. Metin TopBar cocugu kalir (HudController yolu bozulmaz).
        private static void MakeHudChip(BuilderContext ctx, Transform topBar, string iconSpriteKey, string textName,
            string text, float x, float centreY, float width, float height, float fontSize)
        {
            var chip = Child(topBar, textName + "Chip", typeof(RectTransform), typeof(Image));
            chip.GetComponent<Image>().color = UiTheme.ChipColor;
            PlaceHudRect(chip, x, centreY, width, height);

            MakeHudIcon(ctx, topBar, textName + "Icon", iconSpriteKey, x + 8f, centreY, height - 8f);

            var label = MakeText(ctx, topBar, textName, text, fontSize, TextAlignmentOptions.Left, false);
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            // Esit kutucukta uzun etiketler (Commissioner/Credit) tasmasin:
            // TMP otomatik kucultur, tek satirda kirpar.
            label.fontSizeMax = fontSize;
            label.fontSizeMin = 14f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            PlaceInTopBar(label.transform, x + 52f, width - 60f, centreY);
            label.rectTransform.sizeDelta = new Vector2(width - 60f, height - 4f);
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

        // UIS ana menu: tam ekran illüstrasyon + hafif karartma, solda logo
        // ve dikey buton sütunu, sağ altta sürüm/sorumluluk, açılış fade'i
        // (MainMenuController) ve kaydırılabilir Credits paneli. Load
        // düğmesi W3 slot panelini arar, yoksa Continue'a düşer (denetleyici).
        private static void BuildMainMenuPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MainMenuController>();

            // Arka plan illüstrasyonu (paralaks için küçük taşma payı).
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, UiTheme.MenuBackgroundKey);
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.PanelColor;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one,
                new Vector2(-60f, -34f), new Vector2(60f, 34f));

            var dimObj = Child(root, "MenuDim", typeof(RectTransform), typeof(Image));
            var dimImage = dimObj.GetComponent<Image>();
            dimImage.color = UiTheme.MenuDimColor;
            dimImage.raycastTarget = false;
            AddRect(dimObj, root, "MenuDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Sol sütunu sakinleştiren gölge + altın ayraç çizgisi.
            var shadeObj = Child(root, "LeftShade", typeof(RectTransform), typeof(Image));
            var shadeImage = shadeObj.GetComponent<Image>();
            shadeImage.color = UiTheme.MenuSideShadeColor;
            shadeImage.raycastTarget = false;
            AddRect(shadeObj, root, "LeftShade", new Vector2(0f, 0f), new Vector2(0f, 1f),
                Vector2.zero, new Vector2(640f, 0f));

            var dividerObj = Child(root, "LeftDivider", typeof(RectTransform), typeof(Image));
            var dividerImage = dividerObj.GetComponent<Image>();
            Color dividerColor = UiTheme.AccentGold;
            dividerColor.a = 0.45f;
            dividerImage.color = dividerColor;
            dividerImage.raycastTarget = false;
            AddRect(dividerObj, root, "LeftDivider", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(637f, 0f), new Vector2(640f, 0f));

            // Fade-in grubu: logo + butonlar.
            var columnObj = Child(root, "MenuColumn", typeof(RectTransform));
            AddRect(columnObj, root, "MenuColumn", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            columnObj.AddComponent<CanvasGroup>();
            Transform column = columnObj.transform;

            var logoObj = Child(column, "LogoImage", typeof(RectTransform), typeof(Image));
            var logoImage = logoObj.GetComponent<Image>();
            Sprite logoSprite = FindSprite(ctx, UiTheme.LogoSpriteKey);
            if (logoSprite != null) logoImage.sprite = logoSprite;
            logoImage.preserveAspect = true;
            logoImage.raycastTarget = false;
            StretchCenter(logoObj.transform, -640f, 285f, 780f, 439f);

            // Logo sprite'ı yoksa TMP başlığı aynı noktada yedek durur.
            MakeText(ctx, column, "TitleText", "HOUSE EDGE", UiTheme.TitleLargeFontSize, TextAlignmentOptions.Center, true);
            StretchCenter(column.Find("TitleText"), -640f, 285f, 640f, 110f);
            if (logoSprite != null) column.Find("TitleText").gameObject.SetActive(false);

            string[] buttons = { "NewGameButton", "ContinueButton", "LoadButton", "SettingsButton", "CreditsButton", "QuitButton" };
            string[] labels = { "New Game", "Continue", "Load Game", "Settings", "Credits", "Quit" };
            for (int i = 0; i < buttons.Length; i++)
            {
                MakeButton(ctx, column, buttons[i], labels[i], 26f);
                float y = 95f - i * (UiTheme.MenuButtonHeight + UiTheme.ButtonSpacing);
                StretchCenter(column.Find(buttons[i]), -640f, y, UiTheme.MenuButtonWidth, UiTheme.MenuButtonHeight);
            }

            MakeText(ctx, root, "ResponsibilityText", MainMenuController.ResponsibilityNote, 17f, TextAlignmentOptions.Right, false, UiTheme.DimTextColor);
            PlaceBottomRight(root.transform.Find("ResponsibilityText"), 760f, 28f, -24f, 58f);
            MakeText(ctx, root, "VersionText", "v" + Application.version, 18f, TextAlignmentOptions.Right, false, UiTheme.TextColor);
            PlaceBottomRight(root.transform.Find("VersionText"), 320f, 26f, -24f, 24f);

            BuildMenuCreditsPanel(ctx, root);

            var fadeObj = Child(root, "FadeOverlay", typeof(RectTransform), typeof(Image));
            fadeObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            fadeObj.GetComponent<Image>().raycastTarget = false;
            AddRect(fadeObj, root, "FadeOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fadeObj.SetActive(false);
        }

        private static void PlaceBottomRight(Transform child, float width, float height, float offsetX, float offsetY)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(offsetX, offsetY);
        }

        private static void BuildMenuCreditsPanel(BuilderContext ctx, Transform root)
        {
            var containerObj = Child(root, "CreditsPanel", typeof(RectTransform));
            AddRect(containerObj, root, "CreditsPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Transform container = containerObj.transform;

            var dimObj = Child(container, "CreditsDim", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = UiTheme.ModalDimColor;
            AddRect(dimObj, container, "CreditsDim", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var card = PanelRoot(ctx, container, "CreditsCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-460f, -330f), new Vector2(460f, 330f));

            MakeText(ctx, card, "TitleText", "CREDITS", 40f, TextAlignmentOptions.Center, true);
            StretchTop(card.transform.Find("TitleText"), 16f, 52f);

            var viewportObj = Child(card, "CreditsViewport", typeof(RectTransform), typeof(Image));
            var viewportImage = viewportObj.GetComponent<Image>();
            viewportImage.color = new Color(0.05f, 0.05f, 0.10f, 0.55f);
            viewportObj.AddComponent<RectMask2D>();
            var viewportRect = AddRect(viewportObj, card, "CreditsViewport",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -548f), new Vector2(-24f, -84f));

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1500f);
            contentRect.offsetMax = new Vector2(0f, 0f);

            string creditsText = ReadCreditsSourceText()
                ?? "House Edge includes third-party assets listed in CREDITS.md.";
            MakeText(ctx, contentObj.transform, "CreditsText", creditsText, 19f, TextAlignmentOptions.TopLeft, false, UiTheme.TextColor);
            var creditsRect = contentObj.transform.Find("CreditsText").GetComponent<RectTransform>();
            creditsRect.anchorMin = Vector2.zero;
            creditsRect.anchorMax = Vector2.one;
            creditsRect.offsetMin = new Vector2(10f, -10f);
            creditsRect.offsetMax = new Vector2(-10f, 10f);

            var scrollRect = viewportObj.AddComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            MakeButton(ctx, card, "CreditsCloseButton", "Close", 24f);
            PlaceFixed(card.transform.Find("CreditsCloseButton").gameObject, 330f, 572f, 260f, 56f);

            containerObj.SetActive(false);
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

        private static void BuildCharacterCreationPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CharacterCreationController>();
            root.gameObject.AddComponent<CharacterCreationPanel>();

            // BUG-09: tam ekran karartma + opak panel (menu hayaleti gider).
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "CreationPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -420f), new Vector2(560f, 420f));

            MakeText(ctx, panel, "TitleText", "CREATE YOUR CHARACTER", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 60f);
            MakeText(ctx, panel, "StepText", "", 26f, TextAlignmentOptions.Center, false);
            StretchTop(panel.transform.Find("StepText"), 80f, 34f);
            MakeText(ctx, panel, "StepIndicatorText", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(panel.transform.Find("StepIndicatorText"), 114f, 28f);
            MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(panel.transform.Find("SummaryText"), 142f, 34f);

            var gender = Section(panel, "GenderSection", 180f, 150f);
            MakeText(ctx, gender, "GenderLabel", "You are:", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(gender.transform.Find("GenderLabel").gameObject, 120f, 20f, 300f, 40f);
            MakeText(ctx, gender, "GenderHintText", "Pick a look — you can dress up later.", 21f, TextAlignmentOptions.Left, false, DimColor);
            PlaceFixed(gender.transform.Find("GenderHintText").gameObject, 120f, 58f, 560f, 32f);
            MakeButton(ctx, gender, "GenderMaleButton", "Male", 28f);
            PlaceFixed(gender.transform.Find("GenderMaleButton").gameObject, 120f, 96f, 280f, 64f);
            MakeButton(ctx, gender, "GenderFemaleButton", "Female", 28f);
            PlaceFixed(gender.transform.Find("GenderFemaleButton").gameObject, 440f, 96f, 280f, 64f);

            var appearance = Section(panel, "AppearanceSection", 180f, 330f);
            string[][] rows =
            {
                new[] { "Hair", "HairPrevButton", "HairNextButton" },
                new[] { "Face", "FacePrevButton", "FaceNextButton" },
                new[] { "Skin tone", "SkinPrevButton", "SkinNextButton" },
                new[] { "Starter outfit", "OutfitPrevButton", "OutfitNextButton" }
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = 24f + i * 64f;
                MakeText(ctx, appearance, rows[i][0] + "Label", rows[i][0], 26f, TextAlignmentOptions.Left, false);
                PlaceFixed(appearance.transform.Find(rows[i][0] + "Label").gameObject, 40f, y + 12f, 220f, 36f);
                MakeButton(ctx, appearance, rows[i][1], "<", 28f);
                PlaceFixed(appearance.transform.Find(rows[i][1]).gameObject, 272f, y + 20f, 56f, 44f);
                MakeButton(ctx, appearance, rows[i][2], ">", 28f);
                PlaceFixed(appearance.transform.Find(rows[i][2]).gameObject, 340f, y + 20f, 56f, 44f);
            }
            // UX-F: ten tonu renk ornekleri (D-11 hex degerleri).
            Color[] skinSwatches =
            {
                new Color(0.949f, 0.788f, 0.627f, 1f),
                new Color(0.812f, 0.604f, 0.373f, 1f),
                new Color(0.553f, 0.353f, 0.200f, 1f)
            };
            string[] skinNames = { "Light", "Medium", "Dark" };
            for (int s = 0; s < skinSwatches.Length; s++)
            {
                string swatchName = "SkinToneSwatch" + s;
                MakeButton(ctx, appearance, swatchName, skinNames[s], 16f);
                PlaceFixed(appearance.transform.Find(swatchName).gameObject, 416f + s * 58f, 172f, 52f, 44f);
                appearance.transform.Find(swatchName).GetComponent<Image>().color = skinSwatches[s];
            }

            // BUG-10: gorunum onizlemesi. Satir kontrollerinin sagindaki bos
            // alana katmanli onizleme kutusu; katmanlar LayeredCharacterView
            // sirasinda (Base altta ... Accessory ustte) Image olarak kurulur
            // ve gorsel secimi buradan surulur.
            BuildCharacterPreview(ctx, root.gameObject.GetComponent<CharacterCreationController>(), appearance);

            var identity = Section(panel, "IdentitySection", 180f, 280f);
            MakeIdentityRow(ctx, identity, "NameInput", "Your name", 40f);
            MakeIdentityRow(ctx, identity, "NicknameInput", "Street nickname", 130f);
            MakeIdentityRow(ctx, identity, "VenueNameInput", "Venue sign", 220f);

            var attributes = Section(panel, "AttributesSection", 180f, 330f);
            string[] attrNames = { "Charisma", "StreetSmarts", "Cool" };
            string[] attrDescs =
            {
                "Charisma — better deals, easier bribes, happier customers.",
                "Street Smarts — spot cheats, traps and hot corners sooner.",
                "Cool — calm under pressure; raises your street bet limit."
            };
            for (int i = 0; i < attrNames.Length; i++)
            {
                float y = 30f + i * 84f;
                MakeText(ctx, attributes, attrNames[i] + "Label", attrNames[i], 26f, TextAlignmentOptions.Left, false);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "Label").gameObject, 120f, y + 8f, 320f, 36f);
                MakeText(ctx, attributes, attrNames[i] + "DescText", attrDescs[i], 20f, TextAlignmentOptions.Left, false, DimColor);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "DescText").gameObject, 120f, y + 44f, 640f, 28f);
                MakeButton(ctx, attributes, attrNames[i] + "MinusButton", "-", 28f);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "MinusButton").gameObject, 780f, y + 16f, 56f, 48f);
                MakeText(ctx, attributes, attrNames[i] + "ValueText", "1", 30f, TextAlignmentOptions.Center, false);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "ValueText").gameObject, 844f, y + 16f, 64f, 48f);
                MakeButton(ctx, attributes, attrNames[i] + "PlusButton", "+", 28f);
                PlaceFixed(attributes.transform.Find(attrNames[i] + "PlusButton").gameObject, 916f, y + 16f, 56f, 48f);
            }
            MakeText(ctx, attributes, "PointsText", "Unspent points: 2", 24f, TextAlignmentOptions.Center, false);
            PlaceFixed(attributes.transform.Find("PointsText").gameObject, 0f, 300f, 1120f, 36f);

            var confirm = Section(panel, "ConfirmSection", 180f, 150f);
            MakeText(ctx, confirm, "ConfirmText", "Ready to hit the street?", 28f, TextAlignmentOptions.Center, false);
            StretchTop(confirm.transform.Find("ConfirmText"), 20f, 44f);

            MakeButton(ctx, panel, "BackButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("BackButton").gameObject, 60f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "NextButton", "Next", 26f);
            PlaceFixed(panel.transform.Find("NextButton").gameObject, 840f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "ConfirmButton", "Hit the street", 26f);
            PlaceFixed(panel.transform.Find("ConfirmButton").gameObject, 840f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "CancelButton", "Cancel", 26f);
            PlaceFixed(panel.transform.Find("CancelButton").gameObject, 300f, 770f, 220f, 60f);
            MakeButton(ctx, panel, "RandomizeButton", "Randomize", 26f);
            PlaceFixed(panel.transform.Find("RandomizeButton").gameObject, 540f, 770f, 260f, 60f);
            MakeText(ctx, panel, "ValidationText", "", 24f, TextAlignmentOptions.Center, false, new Color(1f, 0.55f, 0.45f));
            StretchTop(panel.transform.Find("ValidationText"), 700f, 36f);
        }

        // BUG-10: LayeredCharacterView + UI katman Image'lari + asset baglantilari.
        // Baz/yuz sprite'lari mevcut CharacterAppearanceSet asset'indedir
        // (chr_player_*), sac/kiyafet Outfits SO'larindan beslenir; denetleyici
        // onizlemesi secim degistikce RefreshPreview ile bu katmanlari surer.
        private static void BuildCharacterPreview(BuilderContext ctx, CharacterCreationController controller, Transform appearance)
        {
            var previewObj = Child(appearance, "PreviewRoot", typeof(RectTransform), typeof(Image));
            previewObj.GetComponent<Image>().color = new Color(0.13f, 0.13f, 0.20f, 1f);
            // UX-F: buyuk onizleme kutusu (tum katmanlar ayni 3:4 canvas).
            PlaceFixed(previewObj, 600f, 0f, 500f, 330f);

            var view = previewObj.AddComponent<LayeredCharacterView>();

            string[] layerNames =
            {
                "Base", "Bottom", "Outfit", "Top", "Shoes",
                "Face", "Hair", "Hat", "Eyewear", "Accessory"
            };
            string[] imageFields =
            {
                "baseImage", "bottomImage", "outfitImage", "topImage", "shoesImage",
                "faceImage", "hairImage", "hatImage", "eyewearImage", "accessoryImage"
            };
            // Prefab'da da dolu gorunsun diye varsayilan erkek katmanlari.
            string[] defaultSprites =
            {
                "chr_player_m_body_base", null, "chr_player_m_outfit_01", null, null,
                "chr_player_face_01", "chr_player_m_hair_01", null, null, null
            };
            var images = new Image[layerNames.Length];
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layerObj = Child(previewObj.transform, layerNames[i], typeof(RectTransform), typeof(Image));
                var rect = layerObj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var image = layerObj.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (defaultSprites[i] != null)
                {
                    Sprite sprite = FindSprite(ctx, defaultSprites[i]);
                    if (sprite != null) image.sprite = sprite;
                }
                images[i] = image;
            }

            var appearanceSet = AssetDatabase.LoadAssetAtPath<CharacterAppearanceSet>(
                "Assets/_Project/ScriptableObjects/CharacterAppearance/appearance_set_wave1.asset");
            if (appearanceSet == null)
            {
                Debug.LogWarning("[SceneBuilder] CharacterAppearanceSet bulunamadi; onizleme baz/yuz katmansiz kurulur.");
            }
            SetSerializedRef(view, "appearanceSet", appearanceSet);
            for (int i = 0; i < layerNames.Length; i++)
            {
                SetSerializedRef(view, imageFields[i], images[i]);
            }

            if (controller != null)
            {
                SetSerializedRef(controller, "previewView", view);
                Outfit[] outfits = LoadOutfitAssets();
                var serialized = new SerializedObject(controller);
                SerializedProperty property = serialized.FindProperty("outfitAssets");
                if (property != null && property.isArray)
                {
                    property.arraySize = outfits.Length;
                    for (int i = 0; i < outfits.Length; i++)
                    {
                        property.GetArrayElementAtIndex(i).objectReferenceValue = outfits[i];
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    Debug.LogWarning("[SceneBuilder] CharacterCreationController.outfitAssets alani bulunamadi.");
                }
            }
        }

        private static Outfit[] LoadOutfitAssets()
        {
            string[] guids = AssetDatabase.FindAssets("t:Outfit", new[] { "Assets/_Project/ScriptableObjects/Outfits" });
            var assets = new List<Outfit>();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var outfit = AssetDatabase.LoadAssetAtPath<Outfit>(path);
                if (outfit != null) assets.Add(outfit);
            }
            assets.Sort(delegate (Outfit a, Outfit b) { return string.Compare(a.name, b.name, StringComparison.Ordinal); });
            return assets.ToArray();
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

        private static void MakeIdentityRow(BuilderContext ctx, Transform section, string inputName, string label, float y)
        {
            MakeText(ctx, section, inputName + "Label", label, 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(section.transform.Find(inputName + "Label").gameObject, 120f, y + 20f, 320f, 36f);
            var inputObj = Child(section, inputName, typeof(RectTransform), typeof(Image));
            PlaceFixed(inputObj, 460f, y + 56f, 520f, 52f);
            inputObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var input = inputObj.AddComponent<TMP_InputField>();
            var textObj = Child(inputObj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 26f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            input.textComponent = tmp;
        }

        // BUG-12/13: Plan artik tam ekran karartan bir katman degil; ekranin
        // saginda, HUD'in altinda ve hiz dugmelerinin ustunde duran bir yan
        // paneldir. Oda (VenueBackground + izgara) solda gorunur kalir.
        // Icerik tek sutundur ve panel kendi icinde dikey kaydirilir; boylece
        // uzun esya/personel listeleri kenardan tasmaz, alt bolumlere
        // kaydirarak ulasilir. Tum cocuk/bolum adlari ve bulma yollari
        // (BuildSection/..., StaffSection/...) aynen korunur.
        private static void BuildPlanPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PlanPanelController>();
            root.gameObject.AddComponent<BuildPanelController>();
            var panel = PanelRoot(ctx, root, "PlanPanel", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-656f, 92f), new Vector2(-16f, -HudBottomOffset));

            // Liste bant yukseklikleri katalog sayimlarindan: sabit bantlar
            // yetersiz kalip (9 oyun esyasi / 9 oda / 6 tadilat) alt bolumlerin
            // ustune biniyordu; kaydirma icerigi de buna gore uzar.
            int itemCount = 0;
            int furnitureCount = 0;
            int roomCount = 0;
            int renovationCount = 0;
            if (ctx.Catalog != null)
            {
                if (ctx.Catalog.Items != null)
                {
                    for (int i = 0; i < ctx.Catalog.Items.Count; i++)
                    {
                        ItemDefinitionData item = ctx.Catalog.Items[i];
                        if (item == null || item.Category == ItemCategory.None) continue;
                        if (item.Category == ItemCategory.Game) itemCount++;
                        else furnitureCount++;
                    }
                }
                if (ctx.Catalog.Rooms != null)
                {
                    for (int i = 0; i < ctx.Catalog.Rooms.Count; i++)
                        if (ctx.Catalog.Rooms[i] != null) roomCount++;
                }
                if (ctx.Catalog.Renovations != null)
                {
                    for (int i = 0; i < ctx.Catalog.Renovations.Count; i++)
                        if (ctx.Catalog.Renovations[i] != null) renovationCount++;
                }
            }
            int candidateCount = ctx.Catalog != null && ctx.Catalog.Balance != null
                && ctx.Catalog.Balance.CandidateCountDefault > 0
                ? ctx.Catalog.Balance.CandidateCountDefault : 3;
            float itemHeight = PlanListHeight(itemCount);
            float furnitureHeight = PlanListHeight(furnitureCount);
            float roomHeight = PlanListHeight(roomCount);
            float renovationHeight = PlanListHeight(renovationCount);
            float candidateHeight = PlanListHeight(candidateCount);
            // BUG-R3-05: her bolum tek sutun, basliklar alt alta siralanir.
            // Rooms ve Renovation artik yan yana degil; hicbir liste ayni
            // dikey bantta cakismaz. Games -> Furniture -> Rooms ->
            // Renovation -> Staff -> Finance sirasiyla imlec ilerler.
            const float headingHeight = 36f;
            const float headingGap = 6f;
            // H-20/H-25: hazir-olus + tahmin + yerlestirme blogu uste eklendi;
            // Games basligi bu cursor'dan asagi kayar (icerik kaydirilir).
            float cursor = 816f;
            float gamesHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float itemsTop = cursor;
            cursor += itemHeight + 8f;
            float furnitureHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float furnitureTop = cursor;
            cursor += furnitureHeight + 8f;
            float roomsHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float roomsTop = cursor;
            cursor += roomHeight + 8f;
            float renovationHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float renovationsTop = cursor;
            cursor += renovationHeight + 8f;
            float staffHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float staffTop = cursor;
            float candidatesTop = staffTop + 66f;
            float refreshY = candidatesTop + candidateHeight + 8f;
            cursor = refreshY + 56f;
            float financeHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float creditTop = cursor;
            float loanY = creditTop + 68f;
            float loanButtonsY = loanY + 106f;
            float bribeTop = loanButtonsY + 60f;
            float bribeButtonY = bribeTop + 68f;
            float contentHeight = bribeButtonY + 60f;

            var content = AddPlanScrollContent(panel, contentHeight);

            MakeText(ctx, content, "TitleText", "PLAN", 40f, TextAlignmentOptions.Center, true);
            StretchTop(content.transform.Find("TitleText"), 12f, 52f);
            MakeText(ctx, content, "SummaryText", "", 24f, TextAlignmentOptions.Center, false);
            StretchTop(content.transform.Find("SummaryText"), 68f, 60f);
            MakeButton(ctx, content, "CleanTrashButton", "Clean trash", 24f);
            PlaceFixed(content.transform.Find("CleanTrashButton").gameObject, 24f, 136f, 186f, 52f);
            MakeButton(ctx, content, "OpenNightButton", "Open the night", 24f);
            PlaceFixed(content.transform.Find("OpenNightButton").gameObject, 222f, 136f, 186f, 52f);
            // H-14: mekândan haritaya yol (D-12/D-13 kapısı PlanPanelController'dadır).
            MakeButton(ctx, content, "CityMapButton", "City Map / Relocate", 20f);
            PlaceFixed(content.transform.Find("CityMapButton").gameObject, 420f, 136f, 186f, 52f);

            // H-20: gece acmadan once hazir-olus kontrol listesi + tahmin.
            var readinessText = MakeText(ctx, content, "ReadinessText", "", 21f, TextAlignmentOptions.TopLeft, false);
            readinessText.fontSizeMax = 21f;
            readinessText.fontSizeMin = 16f;
            readinessText.enableAutoSizing = true;
            StretchTop(content.transform.Find("ReadinessText"), 196f, 150f);
            var estimateText = MakeText(ctx, content, "TonightEstimateText", "", 21f, TextAlignmentOptions.TopLeft, false);
            estimateText.fontSizeMax = 21f;
            estimateText.fontSizeMin = 16f;
            estimateText.enableAutoSizing = true;
            StretchTop(content.transform.Find("TonightEstimateText"), 352f, 56f);

            // Insa bolumu: her liste tam genislikte tek sutun (BUG-R3-05).
            MakeText(ctx, content, "BuildSummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("BuildSummaryText"), 414f, 44f);

            // H-25: kalite secimi + yerlestirme iptali + ipucu + secili esya aksiyonlari.
            MakeButton(ctx, content, "QualityButton", "Quality: Standard — tap to change", 20f);
            PlaceFixed(content.transform.Find("QualityButton").gameObject, 24f, 464f, 300f, 52f);
            MakeButton(ctx, content, "CancelPlacementButton", "Cancel placement", 20f);
            PlaceFixed(content.transform.Find("CancelPlacementButton").gameObject, 336f, 464f, 264f, 52f);
            var placementHint = MakeText(ctx, content, "PlacementHintText", "", 21f, TextAlignmentOptions.TopLeft, false);
            placementHint.fontSizeMax = 21f;
            placementHint.fontSizeMin = 16f;
            placementHint.enableAutoSizing = true;
            StretchTop(content.transform.Find("PlacementHintText"), 522f, 44f);
            MakePlanHeading(ctx, content, "PlacementHeadingText", "Placed item", 572f);
            AddVerticalList(content, "PlacementSection/SelectedItemButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(614f + PlanListHeight(4))), new Vector2(-24f, -614f));

            MakePlanHeading(ctx, content, "GamesHeadingText", "Games", gamesHeadingTop);
            AddVerticalList(content, "BuildSection/ItemButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(itemsTop + itemHeight)), new Vector2(-24f, -itemsTop));

            MakePlanHeading(ctx, content, "FurnitureHeadingText", "Furniture", furnitureHeadingTop);
            AddVerticalList(content, "BuildSection/FurnitureButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(furnitureTop + furnitureHeight)), new Vector2(-24f, -furnitureTop));

            MakePlanHeading(ctx, content, "RoomsHeadingText", "Rooms", roomsHeadingTop);
            AddVerticalList(content, "BuildSection/RoomButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(roomsTop + roomHeight)), new Vector2(-24f, -roomsTop));

            MakePlanHeading(ctx, content, "RenovationHeadingText", "Renovation", renovationHeadingTop);
            AddVerticalList(content, "BuildSection/RenovationButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(renovationsTop + renovationHeight)), new Vector2(-24f, -renovationsTop));

            // Personel bolumu
            MakePlanHeading(ctx, content, "StaffHeadingText", "Staff", staffHeadingTop);
            MakeText(ctx, content, "StaffSummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("StaffSummaryText"), staffTop, 60f);
            AddVerticalList(content, "StaffSection/CandidateButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(candidatesTop + candidateHeight)), new Vector2(-24f, -candidatesTop));
            MakeButton(ctx, content, "RefreshCandidatesButton", "New candidates (3)", 24f);
            PlaceFixed(content.transform.Find("RefreshCandidatesButton").gameObject, 24f, refreshY, 280f, 48f);

            // Borc / rusvet bolumu (kredi dugmeleri giris alaninin altindan baslar)
            MakePlanHeading(ctx, content, "FinanceHeadingText", "Finance", financeHeadingTop);
            MakeText(ctx, content, "CreditText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("CreditText"), creditTop, 60f);
            MakeIdentityRowOnPanel(ctx, content, "LoanAmountInput", "Loan amount", 24f, loanY, 576f);
            MakeButton(ctx, content, "BankLoanButton", "Bank loan", 24f);
            PlaceFixed(content.transform.Find("BankLoanButton").gameObject, 24f, loanButtonsY, 280f, 52f);
            MakeButton(ctx, content, "LoanSharkButton", "Loan shark", 24f);
            PlaceFixed(content.transform.Find("LoanSharkButton").gameObject, 320f, loanButtonsY, 280f, 52f);
            MakeText(ctx, content, "BribeText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("BribeText"), bribeTop, 60f);
            MakeButton(ctx, content, "BribeButton", "Pay bribe step", 24f);
            PlaceFixed(content.transform.Find("BribeButton").gameObject, 24f, bribeButtonY, 280f, 52f);
        }

        // Liste satiri 44px + 6px bosluk (UiLookup.CreateListButton / VerticalLayoutGroup).
        private static float PlanListHeight(int count)
        {
            return Mathf.Max(1, count) * 50f - 6f;
        }

        // BUG-R3-05: tek sutun bolum basliklari (Games/Furniture/Rooms/
        // Renovation/Staff/Finance). Sabit 36px bant, otomatik kucultme.
        private static void MakePlanHeading(BuilderContext ctx, Transform content, string name, string text, float top)
        {
            var heading = MakeText(ctx, content, name, text, 26f, TextAlignmentOptions.TopLeft, false);
            heading.fontSizeMax = 26f;
            heading.fontSizeMin = 18f;
            heading.enableAutoSizing = true;
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            heading.overflowMode = TextOverflowModes.Ellipsis;
            StretchTop(content.transform.Find(name), top, 36f);
        }

        // Yan panelin kaydirilabilir govdesi: Viewport + Mask + Content +
        // dikey ScrollRect. Content yuksekligi tum bolumleri kapsar.
        private static RectTransform AddPlanScrollContent(RectTransform panel, float contentHeight)
        {
            // BUG-R2-03: Viewport goruntusu saydam (alpha 0) oldugundan
            // stencil Mask icerigi tamamen gomuyordu (bos siyah kutu).
            // RectMask2D alfa'ya bakmadan dikdortgenle kirpar.
            var viewportObj = Child(panel, "Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            viewportObj.GetComponent<Image>().raycastTarget = false;
            var viewport = viewportObj.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(18f, 12f);
            viewport.offsetMax = new Vector2(-18f, -12f);

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var content = contentObj.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, -contentHeight);
            content.offsetMax = Vector2.zero;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            // Icerik en ustten baslar (BUG-R2-03); yukseklik bolumlerin
            // toplamini kapsar, panel yuksekliginden uzunsa kaydirilir.
            scroll.verticalNormalizedPosition = 1f;
            content.anchoredPosition = Vector2.zero;

            var trackObj = Child(panel, "VerticalScrollbar", typeof(RectTransform), typeof(Image));
            trackObj.GetComponent<Image>().color = new Color(0.30f, 0.26f, 0.18f, 0.9f);
            var track = trackObj.GetComponent<RectTransform>();
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(-14f, 12f);
            track.offsetMax = new Vector2(0f, -12f);
            var scrollbar = trackObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var handleObj = Child(trackObj.transform, "SlidingArea", typeof(RectTransform));
            var sliding = handleObj.GetComponent<RectTransform>();
            sliding.anchorMin = Vector2.zero;
            sliding.anchorMax = Vector2.one;
            sliding.offsetMin = Vector2.zero;
            sliding.offsetMax = Vector2.zero;
            var handle = Child(handleObj.transform, "Handle", typeof(RectTransform), typeof(Image));
            handle.GetComponent<Image>().color = new Color(0.55f, 0.42f, 0.20f, 1f);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(1f, 0f);
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            handleRect.sizeDelta = new Vector2(0f, 120f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            return content;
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

        private static void MakeIdentityRowOnPanel(BuilderContext ctx, Transform panel, string inputName, string label, float x, float y, float width)
        {
            MakeText(ctx, panel, inputName + "Label", label, 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find(inputName + "Label").gameObject, x, y + 18f, 200f, 32f);
            var inputObj = Child(panel, inputName, typeof(RectTransform), typeof(Image));
            PlaceFixed(inputObj, x + 210f, y + 50f, width - 210f, 48f);
            inputObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var input = inputObj.AddComponent<TMP_InputField>();
            var textObj = Child(inputObj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 24f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            input.textComponent = tmp;
        }

        // W2b: kiyafet magazasi. Kok aktif kalir; ic panel (ShopPanel) +
        // karartma bileşen Awake'inde gizlenir. Sol-alt "Wardrobe" dugmesi
        // Plan panelinin disinda, kokun cocugudur (HA'nin Plan icine koyulan
        // dugmeleriyle cakismaz). Onizleme oyuncunun cinsiyet baz gorunumune
        // katmanli olarak giydirilir (LayeredCharacterView).
        private static void BuildWardrobeShopPanel(BuilderContext ctx, Transform root)
        {
            var panelComponent = root.gameObject.AddComponent<WardrobeShopPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "ShopPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-640f, -430f), new Vector2(640f, 430f));

            MakeText(ctx, panel, "TitleText", "CLOTHING SHOP", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            var prestigeTextObj = MakeText(ctx, panel, "PrestigeText", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlacePanelText(prestigeTextObj.transform, 24f, 74f, 1232f, 36f);
            var effectsTextObj = MakeText(ctx, panel, "EffectsText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlacePanelText(effectsTextObj.transform, 24f, 112f, 1232f, 62f);

            // Sol: parca listesi (kendi kaydirma alani; 12 satir).
            var viewportObj = Child(panel, "ListViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.9f);
            PlacePanelRect(viewportObj, 24f, 188f, 620f, 612f);
            var contentObj = Child(viewportObj.transform, "ListContent", typeof(RectTransform));
            var contentRect = contentObj.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = new Vector2(0f, -1100f);
            contentRect.offsetMax = Vector2.zero;
            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.childControlHeight = false;
            vlg.childControlWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childForceExpandWidth = false;
            var listScroll = viewportObj.AddComponent<ScrollRect>();
            listScroll.content = contentRect;
            listScroll.viewport = viewportObj.GetComponent<RectTransform>();
            listScroll.horizontal = false;
            listScroll.vertical = true;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 24f;
            listScroll.verticalNormalizedPosition = 1f;

            // Sag: prova onizlemesi (oyuncunun cinsiyet bazinda katmanlar).
            var previewObj = Child(panel, "PreviewRoot", typeof(RectTransform), typeof(Image));
            previewObj.GetComponent<Image>().color = new Color(0.13f, 0.13f, 0.20f, 1f);
            PlacePanelRect(previewObj, 664f, 188f, 345f, 460f);
            BuildWardrobePreview(ctx, panelComponent, previewObj.transform);

            var detailObj = MakeText(ctx, panel, "DetailText", "", 23f, TextAlignmentOptions.TopLeft, false);
            PlacePanelRect(detailObj.gameObject, 664f, 660f, 592f, 88f);

            var buyButton = MakeButton(ctx, panel, "BuyButton", "Buy", 22f);
            PlacePanelRect(buyButton.gameObject, 664f, 758f, 180f, 46f);
            var equipButton = MakeButton(ctx, panel, "EquipButton", "Wear", 22f);
            PlacePanelRect(equipButton.gameObject, 856f, 758f, 180f, 46f);
            var unequipButton = MakeButton(ctx, panel, "UnequipButton", "Remove", 22f);
            PlacePanelRect(unequipButton.gameObject, 1048f, 758f, 180f, 46f);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f);
            PlacePanelRect(closeButton.gameObject, 1136f, 14f, 120f, 44f);

            // Sol-alt acma dugmesi (panel kapaliyken gorevde; acikken de kapatir).
            // Y=256: Necmi ogretici balonu sol altta 24..844 x, 24..248 y bandini
            // kaplar (TutorialController); dugme balonun ustunde kalir / balon
            // gorunurken de tiklanabilir olur.
            var opener = MakeButton(ctx, root, "WardrobeButton", "Wardrobe", 22f);
            var openerRect = opener.GetComponent<RectTransform>();
            openerRect.anchorMin = Vector2.zero;
            openerRect.anchorMax = Vector2.zero;
            openerRect.pivot = Vector2.zero;
            openerRect.anchoredPosition = new Vector2(16f, 256f);
            openerRect.sizeDelta = new Vector2(170f, 46f);
        }

        // Panel-ici yerlesim: sol ustten (anchor 0,1) x/top olculu dikdortgen.
        private static void PlacePanelText(Transform child, float x, float top, float width, float height)
        {
            PlacePanelRect(child.gameObject, x, top, width, height);
        }

        private static void PlacePanelRect(GameObject obj, float x, float top, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        // Magaza prova onizlemesi: CharacterCreation onizlemesiyle ayni katman
        // Image duzeni; panelin outfitAssets + previewView alanlari doldurulur.
        private static void BuildWardrobePreview(BuilderContext ctx, WardrobeShopPanel shopPanel, Transform previewRoot)
        {
            var view = previewRoot.gameObject.AddComponent<LayeredCharacterView>();

            string[] layerNames =
            {
                "Base", "Bottom", "Outfit", "Top", "Shoes",
                "Face", "Hair", "Hat", "Eyewear", "Accessory"
            };
            string[] imageFields =
            {
                "baseImage", "bottomImage", "outfitImage", "topImage", "shoesImage",
                "faceImage", "hairImage", "hatImage", "eyewearImage", "accessoryImage"
            };
            string[] defaultSprites =
            {
                "chr_player_m_body_base", null, "chr_player_m_outfit_01", null, null,
                "chr_player_face_01", "chr_player_m_hair_01", null, null, null
            };
            var images = new Image[layerNames.Length];
            for (int i = 0; i < layerNames.Length; i++)
            {
                var layerObj = Child(previewRoot, layerNames[i], typeof(RectTransform), typeof(Image));
                var rect = layerObj.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                var image = layerObj.GetComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                if (defaultSprites[i] != null)
                {
                    Sprite sprite = FindSprite(ctx, defaultSprites[i]);
                    if (sprite != null) image.sprite = sprite;
                }
                images[i] = image;
            }

            var appearanceSet = AssetDatabase.LoadAssetAtPath<CharacterAppearanceSet>(
                "Assets/_Project/ScriptableObjects/CharacterAppearance/appearance_set_wave1.asset");
            if (appearanceSet == null)
            {
                Debug.LogWarning("[SceneBuilder] CharacterAppearanceSet bulunamadi; magaza onizlemesi baz/yuz katmansiz kurulur.");
            }
            SetSerializedRef(view, "appearanceSet", appearanceSet);
            for (int i = 0; i < layerNames.Length; i++)
            {
                SetSerializedRef(view, imageFields[i], images[i]);
            }
            SetSerializedRef(shopPanel, "previewView", view);

            Outfit[] outfits = LoadOutfitAssets();
            var serialized = new SerializedObject(shopPanel);
            SerializedProperty property = serialized.FindProperty("outfitAssets");
            if (property != null && property.isArray)
            {
                property.arraySize = outfits.Length;
                for (int i = 0; i < outfits.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).objectReferenceValue = outfits[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] WardrobeShopPanel.outfitAssets alani bulunamadi.");
            }
        }

        // W2b: personel paneli. Icerik tek kaydirma alaninda bolum bolum
        // dizilir; bolum konumlari StaffPanel.Refresh'te satir sayilarindan
        // yeniden hesaplanir (builder yerlesimleri yalniz prefab ilk durumu).
        private static void BuildStaffPanel(BuilderContext ctx, Transform root)
        {
            var panelComponent = root.gameObject.AddComponent<StaffPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "StaffPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-720f, -450f), new Vector2(720f, 450f));

            MakeText(ctx, panel, "TitleText", "STAFF", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            var summaryObj = MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var summaryRect = summaryObj.GetComponent<RectTransform>();
            summaryRect.anchorMin = new Vector2(0f, 1f);
            summaryRect.anchorMax = new Vector2(1f, 1f);
            summaryRect.offsetMin = new Vector2(24f, -128f);
            summaryRect.offsetMax = new Vector2(-24f, -74f);

            var content = AddPlanScrollContent(panel, 2200f);
            // Kaydirma alani baslik/ozet satirinin altindan baslasin.
            var viewportRect = content.parent as RectTransform;
            if (viewportRect != null)
            {
                viewportRect.offsetMin = new Vector2(18f, 16f);
                viewportRect.offsetMax = new Vector2(-18f, -140f);
            }

            MakeText(ctx, content, "RosterHeadingText", "On staff", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("RosterHeadingText"), 24f, 16f, 600f, 36f);
            AddVerticalList(content, "RosterListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -260f), new Vector2(-24f, -60f));

            MakeText(ctx, content, "CandidatesHeadingText", "Candidates", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("CandidatesHeadingText"), 24f, 300f, 600f, 36f);
            var refreshButton = MakeButton(ctx, content, "RefreshCandidatesButton", "New candidates (3)", 22f);
            PlaceSectionText(refreshButton.transform, 24f, 344f, 320f, 48f);
            AddVerticalList(content, "CandidateListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -700f), new Vector2(-24f, -400f));

            MakeText(ctx, content, "AssignmentsHeadingText", "Assignments", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(content.transform.Find("AssignmentsHeadingText"), 24f, 740f, 600f, 36f);
            AddVerticalList(content, "AssignmentListRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -990f), new Vector2(-24f, -784f));

            var lockedObj = MakeText(ctx, content, "LockedRolesText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlaceSectionText(lockedObj.transform, 24f, 1030f, 1392f, 170f);

            var closeButton = MakeButton(ctx, panel, "CloseButton", "Close", 22f);
            PlacePanelRect(closeButton.gameObject, 1296f, 14f, 120f, 44f);

            // Sol-alt acma dugmesi (Wardrobe dugmesinin yaninda; ayni balon bandi
            // gerekcesiyle Wardrobe dugmesiyle ayni yuksiklikte, balon ustunde).
            var opener = MakeButton(ctx, root, "StaffButton", "Staff", 22f);
            var openerRect = opener.GetComponent<RectTransform>();
            openerRect.anchorMin = Vector2.zero;
            openerRect.anchorMax = Vector2.zero;
            openerRect.pivot = Vector2.zero;
            openerRect.anchoredPosition = new Vector2(196f, 256f);
            openerRect.sizeDelta = new Vector2(170f, 46f);

            // chr_staff_* portreleri panelin staffSprites dizisine (VenueCrowd ile ayni havuz).
            var staffSprites = new List<UnityEngine.Object>();
            var staffKeys = new List<string>();
            foreach (var pair in ctx.Sprites)
            {
                if (pair.Key.StartsWith("chr_staff_")) staffKeys.Add(pair.Key);
            }
            staffKeys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < staffKeys.Count; i++) staffSprites.Add(ctx.Sprites[staffKeys[i]]);
            SetSerializedSpriteArray(panelComponent, "staffSprites", staffSprites);
        }

        private static void BuildNightReportPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<NightReportPanel>();
            // BUG-15: modal karartma + opak panel; arkadaki plan yazilari sizmaz.
            AddModalDim(root);
            // BUG-R3-04 satirlari (Events/Other/Debt + Loan): govde en kotu
            // durumda ~20 satir tasir; eski 720px panelin 526px govdesi bunu
            // Continue dugmesinin ustune tasiriyordu. Panel 880px'e cikar,
            // govde 666px olur; NightReportPanel Awake'te autosize ile de
            // sigdirir (eski prefab'da bile).
            var panel = PanelRoot(ctx, root, "ReportPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-480f, -440f), new Vector2(480f, 440f));
            MakeText(ctx, panel, "TitleText", "Night report", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 16f, 56f);
            MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(36f, -750f);
            body.offsetMax = new Vector2(-36f, -84f);
            MakeButton(ctx, panel, "ContinueButton", "Continue", 26f);
            PlaceFixed(panel.transform.Find("ContinueButton").gameObject, 564f, 800f, 360f, 60f);
        }

        private static void BuildInstantEventBar(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<InstantEventBar>();
            // BUG-R3-03: bar artik 96x96 kare ikon + altinda etiketi tasiyacak
            // kadar yuksek (144px). Yatay duzen ikon kapsayicilarini
            // (112x144, InstantEventBar.CreateIcon) yan yana dizer; eski
            // 56px yukseklik + kontrolsuz genislik etiketi dikey eziyordu.
            var bar = Child(root, "InstantBar", typeof(RectTransform));
            var rect = bar.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(16f, 84f);
            rect.sizeDelta = new Vector2(1200f, 144f);
            var iconsObj = Child(bar.transform, "IconsRoot", typeof(RectTransform));
            var icons = iconsObj.GetComponent<RectTransform>();
            icons.anchorMin = Vector2.zero;
            icons.anchorMax = Vector2.one;
            icons.offsetMin = Vector2.zero;
            icons.offsetMax = Vector2.zero;
            var layout = iconsObj.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.LowerLeft;
        }

        private static void BuildDecisionCard(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<DecisionEventCard>();
            AddModalDim(root);
            var card = PanelRoot(ctx, root, "CardPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-420f, -320f), new Vector2(420f, 320f));
            MakeText(ctx, card, "TitleText", "", 40f, TextAlignmentOptions.Center, true);
            StretchTop(card.transform.Find("TitleText"), 16f, 52f);
            MakeText(ctx, card, "SpeakerText", "", 24f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(card.transform.Find("SpeakerText"), 72f, 32f);
            // Dalga 2a: portre (EventCard.PortraitSprite runtime'da baglanir;
            // sprite yoksa FallbackText kategori monogramini gosterir).
            var portrait = Child(card, "PortraitImage", typeof(RectTransform), typeof(Image));
            PlaceFixed(portrait, 32f, 116f, 120f, 120f);
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.color = new Color(0.35f, 0.28f, 0.16f, 1f);
            portraitImage.preserveAspect = true;
            MakeText(ctx, portrait.transform, "FallbackText", "?", 44f, TextAlignmentOptions.Center, true);
            var fallback = portrait.transform.Find("FallbackText").GetComponent<RectTransform>();
            fallback.anchorMin = Vector2.zero;
            fallback.anchorMax = Vector2.one;
            fallback.offsetMin = Vector2.zero;
            fallback.offsetMax = Vector2.zero;
            MakeText(ctx, card, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            var body = card.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(168f, -330f);
            body.offsetMax = new Vector2(-32f, -116f);
            AddVerticalList(card, "ChoicesRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(32f, -600f), new Vector2(-32f, -340f));
        }

        private static void BuildMiniGameHostPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MiniGamePlayerHost>();
            Child(root, "HiLoView", typeof(RectTransform)).AddComponent<HiLoView>();
            Child(root, "RouletteView", typeof(RectTransform)).AddComponent<RouletteView>();
            Child(root, "SlotView", typeof(RectTransform)).AddComponent<SlotView>();
            Child(root, "BlackjackView", typeof(RectTransform)).AddComponent<BlackjackView>();

            // BUG-16: modal karartma + opak panel (plan yazilari sizmaz).
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "MiniGamePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-580f, -400f), new Vector2(580f, 400f));
            MakeText(ctx, panel, "TitleText", "Hi-Lo", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 14f, 52f);
            MakeText(ctx, panel, "CashText", "", 24f, TextAlignmentOptions.Right, false);
            PlaceSectionText(panel.transform.Find("CashText"), 820f, 20f, 320f, 40f);

            string[] kinds = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "Hi-Lo", "Roulette", "Slot", "Blackjack" };
            for (int i = 0; i < kinds.Length; i++)
            {
                MakeButton(ctx, panel, kinds[i], kindLabels[i], 24f);
                PlaceFixed(panel.transform.Find(kinds[i]).gameObject, 40f + i * 200f, 130f, 180f, 52f);
            }

            MakeText(ctx, panel, "BetLabel", "Bet", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("BetLabel").gameObject, 40f, 220f, 80f, 40f);
            var betObj = Child(panel, "BetInput", typeof(RectTransform), typeof(Image));
            PlaceFixed(betObj, 130f, 260f, 200f, 52f);
            betObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var betInput = betObj.AddComponent<TMP_InputField>();
            betInput.text = "50";
            betInput.textComponent = MakeInputText(ctx, betObj.transform);

            var rouletteSection = Section(panel, "RouletteBetSection", 285f, 115f);
            MakeText(ctx, rouletteSection, "RouletteBetLabel", "Roulette bet (red, black, even, odd, 17...)", 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(rouletteSection.transform.Find("RouletteBetLabel").gameObject, 360f, 40f, 560f, 36f);
            var rbObj = Child(rouletteSection, "RouletteBetInput", typeof(RectTransform), typeof(Image));
            PlaceFixed(rbObj, 360f, 84f, 320f, 48f);
            rbObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var rbInput = rbObj.AddComponent<TMP_InputField>();
            rbInput.text = "red";
            rbInput.textComponent = MakeInputText(ctx, rbObj.transform);

            MakeButton(ctx, panel, "StartButton", "Sit down", 24f);
            PlaceFixed(panel.transform.Find("StartButton").gameObject, 940f, 260f, 180f, 52f);
            MakeButton(ctx, panel, "CloseButton", "Leave table", 24f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 940f, 700f, 180f, 52f);

            var cardObj = Child(panel, "CardImage", typeof(RectTransform), typeof(Image));
            PlaceFixed(cardObj, 40f, 495f, 120f, 160f);
            var cardImage = cardObj.GetComponent<Image>();
            cardImage.color = new Color(0.92f, 0.90f, 0.84f, 1f);
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back", "playing_card_back");
            if (cardBack != null) cardImage.sprite = cardBack;

            MakeText(ctx, panel, "TableText", "", 26f, TextAlignmentOptions.TopLeft, false);
            PlaceSectionText(panel.transform.Find("TableText"), 200f, 415f, 720f, 72f);

            // UX-C görsel masa şeridi: host açılışında VisualMiniGameViews
            // bu köklerin altına kart/çark/makara öğelerini kurar.
            var visualRoot = Child(panel, "VisualTableRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 200f, 495f, 720f, 160f);
            visualRoot.AddComponent<VisualMiniGameViews>();
            var chipsRoot = Child(panel, "BetChipsRoot", typeof(RectTransform));
            PlaceFixed(chipsRoot, 340f, 260f, 600f, 52f);

            AddVerticalList(panel, "ActionsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(200f, -730f), new Vector2(-240f, -665f));
            MakeText(ctx, panel, "ResultText", "", 26f, TextAlignmentOptions.TopLeft, false, new Color(0.65f, 1f, 0.75f));
            PlaceSectionText(panel.transform.Find("ResultText"), 40f, 738f, 880f, 44f);

            FillMiniGameCardSprites(root.GetComponent<MiniGamePlayerHost>());
        }

        // H-10: kart sprite'ları Art/Cards klasöründen host'un seri alanına yazılır
        // (çalışma anı sözlüğü prefab'da kaybolduğu için dizi kalıcı taşınır).
        private static void FillMiniGameCardSprites(MiniGamePlayerHost host)
        {
            if (host == null) return;
            const string cardsFolder = "Assets/_Project/Art/Cards";
            if (!AssetDatabase.IsValidFolder(cardsFolder))
            {
                Debug.LogWarning("[SceneBuilder] Kart klasörü yok: " + cardsFolder);
                return;
            }
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { cardsFolder });
            var sprites = new List<UnityEngine.Object>();
            Sprite back = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                sprites.Add(sprite);
                if (sprite.name == "card_back") back = sprite;
            }
            sprites.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            // AI kart arkasi (840x1200) varsa Kenney 64px yerine onu kullan.
            var aiBack = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/card_back_ai_a.png");
            if (aiBack != null) back = aiBack;
            var serialized = new SerializedObject(host);
            SerializedProperty property = serialized.FindProperty("cardSprites");
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] MiniGamePlayerHost.cardSprites alanı bulunamadı.");
                return;
            }
            property.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            SerializedProperty backProperty = serialized.FindProperty("cardBackSprite");
            if (backProperty != null) backProperty.objectReferenceValue = back;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI MakeInputText(BuilderContext ctx, Transform parent)
        {
            var obj = Child(parent, "Text", typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 26f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            return tmp;
        }

        // UX-B (H-03…H-09): tam ekran sokak üstünde 4 tıklanabilir nokta + NPC'ler;
        // ekranı kaplayan menü paneli yok. Noktaya tıklayınca ortalanmış görsel
        // mini masa (StreetMiniTableView) açılır; bahis fiş rayıyla seçilir (H-08),
        // hile zamanlama çubuğu/dizisi masada çizilir (H-04/H-07). Gece paneli sağ
        // altta (UX-A hedef çubuğuyla çakışmaz). STR-* görselleri Art/Generated
        // altında aynı dosya adlarıyla gelir; bulunamazsa Image renksiz kalır.
        private static void BuildStreetPlayPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<StreetPlayPanel>();

            // --- Oyun noktaları (H-03) ---
            var spotsRoot = Child(root, "SpotsRoot", typeof(RectTransform));
            AddRect(spotsRoot, root, "SpotsRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            spotsRoot.gameObject.AddComponent<StreetSceneController>();
            // Yerlesim (1920x1080, ekran merkezli): hedef paneli ustte 96..248;
            // Necmi balonu sol altta 24..844 x, 248 yukseklikte. Noktalar bu
            // bantlara girmesin diye: HighCard 250..490, HiLo 490..830 (ustten).
            MakeStreetSpot(ctx, spotsRoot.transform, "HiLoSpot", GameKind.HiLo, "Hi-Lo case",
                "itm_street_hilo_case_a", "chr_staff_dealer_01", new Vector2(-570f, -120f), new Vector2(370f, 340f));
            MakeStreetSpot(ctx, spotsRoot.transform, "CrapsSpot", GameKind.StreetCraps, "Barbut wall",
                "itm_street_craps_wall_a", "chr_operator_craps_01", new Vector2(650f, 185f), new Vector2(370f, 340f),
                "chr_staff_dealer_02");
            MakeStreetSpot(ctx, spotsRoot.transform, "ShellSpot", GameKind.ShellGame, "Shell box",
                "itm_street_shell_box_a", "chr_operator_shell_01", new Vector2(520f, -165f), new Vector2(350f, 330f),
                "chr_customer_cheat_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "HighCardSpot", GameKind.HighCard, "High-card lamp",
                "itm_street_highcard_lamp_a", "chr_customer_gambler_01", new Vector2(-660f, 170f), new Vector2(330f, 240f));

            // Kara Necmi rehber NPC'si (UX-D öğreticisi bu noktaya balon bağlar).
            var necmi = Child(spotsRoot.transform, "NecmiNpc", typeof(RectTransform), typeof(Image));
            var necmiImage = necmi.GetComponent<Image>();
            necmiImage.raycastTarget = false;
            Sprite necmiSprite = FindPreferredSprite(ctx, "chr_kara_necmi_fullbody_teasing_a",
                "chr_kara_necmi_portrait_teasing", "chr_kara_necmi_portrait_neutral");
            if (necmiSprite != null) { necmiImage.sprite = necmiSprite; necmiImage.preserveAspect = true; }
            StretchCenter(necmi.transform, -360f, 205f, 105f, 145f);
            MakeText(ctx, spotsRoot.transform, "NecmiLabel", "Kara Necmi", 20f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(spotsRoot.transform.Find("NecmiLabel"), -360f, 118f, 180f, 32f);

            MakeText(ctx, root, "HintText", "Pick a corner — cards, dice and cups are waiting.", 24f,
                TextAlignmentOptions.Center, false, DimColor);
            StretchTop(root.transform.Find("HintText"), 112f, 36f);

            // --- Gece paneli: sağ alt (hedef çubuğundan ayrı köşe) ---
            var nightObj = Child(root, "NightPanel", typeof(RectTransform), typeof(Image));
            nightObj.GetComponent<Image>().color = PanelColor;
            var nightRect = nightObj.GetComponent<RectTransform>();
            nightRect.anchorMin = new Vector2(1f, 0f);
            nightRect.anchorMax = new Vector2(1f, 0f);
            nightRect.pivot = new Vector2(1f, 0f);
            nightRect.anchoredPosition = new Vector2(-16f, 16f);
            nightRect.sizeDelta = new Vector2(350f, 124f);
            MakeText(ctx, nightObj.transform, "NightText", "", 24f, TextAlignmentOptions.Left, false);
            StretchTop(nightObj.transform.Find("NightText"), 10f, 36f);
            MakeText(ctx, nightObj.transform, "NightCashText", "", 22f, TextAlignmentOptions.Left, false);
            StretchTop(nightObj.transform.Find("NightCashText"), 48f, 34f);
            MakeButton(ctx, nightObj.transform, "EndNightButton", "End night", 22f);
            PlaceFixed(nightObj.transform.Find("EndNightButton").gameObject, 190f, 86f, 140f, 34f);

            // --- Mini masa (ortalanmış modal) ---
            var tableRootObj = Child(root, "MiniTableRoot", typeof(RectTransform));
            AddRect(tableRootObj, root, "MiniTableRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimObj = Child(tableRootObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = ModalDimColor;
            AddRect(dimObj, tableRootObj.transform, "DimImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var tablePanel = PanelRoot(ctx, tableRootObj.transform, "TablePanel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-590f, -400f), new Vector2(590f, 400f));
            var tableView = tablePanel.gameObject.AddComponent<StreetMiniTableView>();

            MakeText(ctx, tablePanel, "TitleText", "STREET GAME", 36f, TextAlignmentOptions.Center, true);
            StretchTop(tablePanel.transform.Find("TitleText"), 12f, 48f);
            MakeButton(ctx, tablePanel, "CloseButton", "X", 26f);
            PlaceFixed(tablePanel.transform.Find("CloseButton").gameObject, 1104f, 14f, 60f, 48f);
            MakeText(ctx, tablePanel, "InfoText", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(tablePanel.transform.Find("InfoText"), 64f, 34f);

            var visualRoot = Child(tablePanel, "VisualRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 40f, 106f, 1100f, 292f);
            BuildStreetVisuals(ctx, visualRoot.transform);

            MakeText(ctx, tablePanel, "ResultText", "", 25f, TextAlignmentOptions.TopLeft, false, new Color(0.65f, 1f, 0.75f));
            PlaceSectionText(tablePanel.transform.Find("ResultText"), 40f, 406f, 1100f, 38f);

            // Bahis rayı (H-08): fişler + ince adım, tavan gösterimi; sayı kutusu yok.
            MakeButton(ctx, tablePanel, "BetMinusButton", "-", 28f);
            PlaceFixed(tablePanel.transform.Find("BetMinusButton").gameObject, 40f, 452f, 56f, 56f);
            MakeText(ctx, tablePanel, "BetText", "Bet $10", 26f, TextAlignmentOptions.Center, false);
            PlaceFixed(tablePanel.transform.Find("BetText").gameObject, 104f, 452f, 180f, 56f);
            MakeButton(ctx, tablePanel, "BetPlusButton", "+", 28f);
            PlaceFixed(tablePanel.transform.Find("BetPlusButton").gameObject, 292f, 452f, 56f, 56f);
            string[] chipNames = { "Chip10Button", "Chip25Button", "Chip50Button" };
            string[] chipLabels = { "$10", "$25", "$50" };
            string[] chipSprites = { "chip_stack_10_a", "chip_stack_25_a", "chip_stack_50_a" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                MakeButton(ctx, tablePanel, chipNames[i], chipLabels[i], 24f);
                PlaceFixed(tablePanel.transform.Find(chipNames[i]).gameObject, 360f + i * 92f, 452f, 84f, 56f);
                Sprite chipSprite = FindSprite(ctx, chipSprites[i]);
                Image chipImage = tablePanel.transform.Find(chipNames[i]).GetComponent<Image>();
                if (chipSprite != null && chipImage != null) chipImage.sprite = chipSprite;
            }
            MakeButton(ctx, tablePanel, "StartHandButton", "Start hand", 26f);
            PlaceFixed(tablePanel.transform.Find("StartHandButton").gameObject, 830f, 452f, 310f, 56f);

            MakeText(ctx, tablePanel, "MaxBetText", "", 22f, TextAlignmentOptions.Left, false, DimColor);
            PlaceFixed(tablePanel.transform.Find("MaxBetText").gameObject, 40f, 516f, 760f, 36f);
            MakeButton(ctx, tablePanel, "CheatButton", "Cheat (keyboard)", 24f);
            PlaceFixed(tablePanel.transform.Find("CheatButton").gameObject, 830f, 516f, 310f, 56f);
            MakeText(ctx, tablePanel, "CheatHintText", "", 22f, TextAlignmentOptions.Left, false, DimColor);
            PlaceFixed(tablePanel.transform.Find("CheatHintText").gameObject, 40f, 556f, 1100f, 34f);

            AddVerticalList(tablePanel, "ActionsRoot", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -724f), new Vector2(1140f, -598f));

            BuildStreetTimingBar(ctx, tablePanel);
            var reflexObj = Child(tablePanel, "ReflexViewRoot", typeof(RectTransform));
            PlaceFixed(reflexObj, 40f, 730f, 1100f, 40f);
            reflexObj.AddComponent<KeyboardReflexInputAdapter>();
            reflexObj.AddComponent<ReflexKeyboardView>();

            FillStreetTableSprites(ctx, tableView);
            tableRootObj.gameObject.SetActive(false);

            // --- Yakalanma kartı (D-20: siyah bantlı, şiddetsiz/mizahi) ---
            var caught = Child(root, "CaughtPanel", typeof(RectTransform));
            AddRect(caught, root, "CaughtPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeBand(caught.transform, "TopBand", true);
            MakeBand(caught.transform, "BottomBand", false);
            var caughtCard = PanelRoot(ctx, caught.transform, "CaughtCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-330f, -235f), new Vector2(330f, 195f));
            var portraitObj = Child(caughtCard, "CaughtPortrait", typeof(RectTransform), typeof(Image));
            var portraitImage = portraitObj.GetComponent<Image>();
            portraitImage.raycastTarget = false;
            Sprite necmiPortrait = FindSprite(ctx, "chr_kara_necmi_portrait_serious", "chr_kara_necmi_portrait_teasing");
            if (necmiPortrait != null) { portraitImage.sprite = necmiPortrait; portraitImage.preserveAspect = true; }
            StretchCenter(portraitObj.transform, -205f, 45f, 210f, 260f);
            MakeText(ctx, caughtCard, "CaughtTitle", "CAUGHT!", 52f, TextAlignmentOptions.Left, true, new Color(1f, 0.45f, 0.4f));
            PlaceFixed(caughtCard.transform.Find("CaughtTitle").gameObject, 120f, 24f, 380f, 64f);
            MakeText(ctx, caughtCard, "CaughtText",
                "The operator folds your cards, keeps the stake for the trouble,\nand points at the door.\nNo hard feelings — walk it off.\nThis corner is closed tonight.",
                24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(caughtCard.transform.Find("CaughtText").gameObject, 120f, 100f, 380f, 190f);
            MakeButton(ctx, caughtCard, "CaughtContinueButton", "Walk it off", 26f);
            PlaceFixed(caughtCard.transform.Find("CaughtContinueButton").gameObject, 140f, 330f, 380f, 60f);
            caught.SetActive(false);
        }

        private static void MakeStreetSpot(BuilderContext ctx, Transform parent, string name, GameKind kind,
            string label, string propSpriteName, string npcSpriteName, Vector2 center, Vector2 size,
            string npcFallbackSpriteName = null)
        {
            var spotObj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var spotRect = spotObj.GetComponent<RectTransform>();
            spotRect.anchorMin = new Vector2(0.5f, 0.5f);
            spotRect.anchorMax = new Vector2(0.5f, 0.5f);
            spotRect.pivot = new Vector2(0.5f, 0.5f);
            spotRect.anchoredPosition = center;
            spotRect.sizeDelta = size;
            spotObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            var spotView = spotObj.AddComponent<StreetSpotView>();
            spotView.SpotKind = kind;

            var propObj = Child(spotObj.transform, "PropImage", typeof(RectTransform), typeof(Image));
            var propImage = propObj.GetComponent<Image>();
            Sprite propSprite = FindSprite(ctx, propSpriteName);
            if (propSprite != null) { propImage.sprite = propSprite; propImage.preserveAspect = true; }
            StretchCenter(propObj.transform, 0f, 18f, size.x - 36f, size.y - 84f);

            var npcObj = Child(spotObj.transform, "NpcImage", typeof(RectTransform), typeof(Image));
            var npcImage = npcObj.GetComponent<Image>();
            npcImage.raycastTarget = false;
            Sprite npcSprite = npcFallbackSpriteName != null
                ? FindPreferredSprite(ctx, npcSpriteName, npcFallbackSpriteName)
                : FindSprite(ctx, npcSpriteName);
            if (npcSprite != null) { npcImage.sprite = npcSprite; npcImage.preserveAspect = true; }
            StretchCenter(npcObj.transform, size.x * 0.5f - 62f, -size.y * 0.5f + 104f, 108f, 148f);

            MakeText(ctx, spotObj.transform, "NameText", label, 26f, TextAlignmentOptions.Center, true);
            StretchCenter(spotObj.transform.Find("NameText"), 0f, -size.y * 0.5f + 26f, size.x - 20f, 42f);

            var dimObj = Child(spotObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            dimObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(dimObj.transform, 0f, 18f, size.x - 36f, size.y - 84f);
            dimObj.SetActive(false);

            var bandObj = Child(spotObj.transform, "ClosedBand", typeof(RectTransform), typeof(Image));
            bandObj.GetComponent<Image>().color = new Color(0.55f, 0.12f, 0.10f, 0.95f);
            bandObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(bandObj.transform, 0f, 18f, size.x - 70f, 58f);
            MakeText(ctx, bandObj.transform, "ClosedText", "Closed tonight", 28f, TextAlignmentOptions.Center, true);
            var closedTextRect = bandObj.transform.Find("ClosedText").GetComponent<RectTransform>();
            closedTextRect.anchorMin = Vector2.zero;
            closedTextRect.anchorMax = Vector2.one;
            closedTextRect.offsetMin = new Vector2(8f, 4f);
            closedTextRect.offsetMax = new Vector2(-8f, -4f);
            bandObj.SetActive(false);

            var tipObj = Child(spotObj.transform, "TooltipPanel", typeof(RectTransform), typeof(Image));
            tipObj.GetComponent<Image>().color = new Color(0.06f, 0.06f, 0.10f, 0.96f);
            tipObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(tipObj.transform, 0f, size.y * 0.5f + 64f, 340f, 112f);
            MakeText(ctx, tipObj.transform, "TooltipText", "", 21f, TextAlignmentOptions.TopLeft, false);
            var tipTextRect = tipObj.transform.Find("TooltipText").GetComponent<RectTransform>();
            tipTextRect.anchorMin = Vector2.zero;
            tipTextRect.anchorMax = Vector2.one;
            tipTextRect.offsetMin = new Vector2(14f, 8f);
            tipTextRect.offsetMax = new Vector2(-14f, -8f);
            tipObj.SetActive(false);
        }

        private static void BuildStreetVisuals(BuilderContext ctx, Transform visualRoot)
        {
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back");

            // Hi-Lo: açık kart + sıradaki kartın arkası (H-09).
            var hiloObj = Child(visualRoot, "HiLoVisual", typeof(RectTransform));
            AddRect(hiloObj, visualRoot, "HiLoVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(hiloObj.transform, "OpenCardImage", cardBack, -230f, 12f);
            MakeStreetCardImage(hiloObj.transform, "NextCardImage", cardBack, 230f, 12f);
            MakeText(ctx, hiloObj.transform, "PotText", "", 26f, TextAlignmentOptions.Center, false);
            StretchCenter(hiloObj.transform.Find("PotText"), 0f, 128f, 840f, 40f);
            MakeText(ctx, hiloObj.transform, "OpenCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(hiloObj.transform.Find("OpenCardLabel"), -230f, -118f, 320f, 36f);
            MakeText(ctx, hiloObj.transform, "NextCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(hiloObj.transform.Find("NextCardLabel"), 230f, -118f, 320f, 36f);

            // Barbut: iki zar + tahmin seçimi (H-06).
            var crapsObj = Child(visualRoot, "CrapsVisual", typeof(RectTransform));
            AddRect(crapsObj, visualRoot, "CrapsVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetDiceImage(crapsObj.transform, "Dice1Image", -150f, 52f);
            MakeStreetDiceImage(crapsObj.transform, "Dice2Image", 150f, 52f);
            MakeText(ctx, crapsObj.transform, "DiceSumText", "", 26f, TextAlignmentOptions.Center, false);
            StretchCenter(crapsObj.transform.Find("DiceSumText"), 0f, -48f, 840f, 42f);
            MakeButton(ctx, crapsObj.transform, "UnderButton", "Under 7", 26f);
            StretchCenter(crapsObj.transform.Find("UnderButton"), -175f, -112f, 320f, 60f);
            MakeButton(ctx, crapsObj.transform, "OverButton", "Over 7", 26f);
            StretchCenter(crapsObj.transform.Find("OverButton"), 175f, -112f, 320f, 60f);

            // Üç kâğıt: üç kupa (H-07).
            var shellObj = Child(visualRoot, "ShellVisual", typeof(RectTransform));
            AddRect(shellObj, visualRoot, "ShellVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite cupSprite = FindSprite(ctx, "itm_shell_cup_a");
            for (int i = 0; i < 3; i++)
            {
                float x = -280f + i * 280f;
                var cupObj = Child(shellObj.transform, "CupButton" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var cupImage = cupObj.GetComponent<Image>();
                if (cupSprite != null) { cupImage.sprite = cupSprite; cupImage.preserveAspect = true; }
                cupObj.GetComponent<Button>().targetGraphic = cupImage;
                StretchCenter(cupObj.transform, x, 16f, 156f, 196f);
                var markObj = Child(shellObj.transform, "CupMark" + i, typeof(RectTransform), typeof(Image));
                markObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
                markObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(markObj.transform, x, -104f, 34f, 34f);
                markObj.SetActive(false);
            }

            // Yüksek kart: iki kart.
            var highObj = Child(visualRoot, "HighCardVisual", typeof(RectTransform));
            AddRect(highObj, visualRoot, "HighCardVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(highObj.transform, "PlayerCardImage", cardBack, -200f, 12f);
            MakeStreetCardImage(highObj.transform, "DrawnCardImage", cardBack, 200f, 12f);
            MakeText(ctx, highObj.transform, "VersusText", "vs", 40f, TextAlignmentOptions.Center, true, DimColor);
            StretchCenter(highObj.transform.Find("VersusText"), 0f, 12f, 120f, 60f);
            MakeText(ctx, highObj.transform, "PlayerCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(highObj.transform.Find("PlayerCardLabel"), -200f, -118f, 320f, 36f);
            MakeText(ctx, highObj.transform, "DrawnCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(highObj.transform.Find("DrawnCardLabel"), 200f, -118f, 320f, 36f);
        }

        private static void MakeStreetCardImage(Transform parent, string name, Sprite sprite, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            if (sprite != null) { image.sprite = sprite; image.preserveAspect = true; }
            image.raycastTarget = false;
            StretchCenter(obj.transform, x, y, 150f, 210f);
        }

        private static void MakeStreetDiceImage(Transform parent, string name, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            StretchCenter(obj.transform, x, y, 140f, 140f);
        }

        private static void BuildStreetTimingBar(BuilderContext ctx, Transform tablePanel)
        {
            var timingObj = Child(tablePanel, "TimingBarRoot", typeof(RectTransform));
            PlaceFixed(timingObj, 40f, 598f, 1100f, 126f);
            timingObj.AddComponent<StreetTimingBarView>();

            var trackRoot = Child(timingObj.transform, "TimingTrackRoot", typeof(RectTransform));
            AddRect(trackRoot, timingObj.transform, "TimingTrackRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var trackObj = Child(trackRoot.transform, "TrackImage", typeof(RectTransform), typeof(Image));
            trackObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            trackObj.GetComponent<Image>().raycastTarget = false;
            AddRect(trackObj, trackRoot.transform, "TrackImage", new Vector2(0f, 0.30f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero);

            var goodObj = Child(trackObj.transform, "GoodZoneImage", typeof(RectTransform), typeof(Image));
            goodObj.GetComponent<Image>().color = new Color(0.25f, 0.65f, 0.35f, 0.95f);
            goodObj.GetComponent<Image>().raycastTarget = false;
            var perfectObj = Child(trackObj.transform, "PerfectZoneImage", typeof(RectTransform), typeof(Image));
            perfectObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
            perfectObj.GetComponent<Image>().raycastTarget = false;
            var markerObj = Child(trackObj.transform, "MarkerImage", typeof(RectTransform), typeof(Image));
            markerObj.GetComponent<Image>().color = Color.white;
            markerObj.GetComponent<Image>().raycastTarget = false;

            MakeText(ctx, trackRoot.transform, "SpaceLabel", "SPACE", 24f, TextAlignmentOptions.Center, true, TextColor);
            StretchCenter(trackRoot.transform.Find("SpaceLabel"), 0f, -52f, 320f, 34f);

            var seqObj = Child(timingObj.transform, "SequenceRoot", typeof(RectTransform));
            AddRect(seqObj, timingObj.transform, "SequenceRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeText(ctx, seqObj.transform, "SeqLabel", "Type the sequence:", 24f, TextAlignmentOptions.Left, false);
            StretchCenter(seqObj.transform.Find("SeqLabel"), -430f, 0f, 340f, 48f);
            for (int i = 0; i < 4; i++)
            {
                var keyObj = Child(seqObj.transform, "SeqKey" + i, typeof(RectTransform), typeof(Image));
                keyObj.GetComponent<Image>().color = new Color(0.20f, 0.20f, 0.28f, 1f);
                keyObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(keyObj.transform, -150f + i * 112f, 0f, 88f, 88f);
                MakeText(ctx, keyObj.transform, "SeqKeyText", "", 40f, TextAlignmentOptions.Center, true);
                var keyRect = keyObj.transform.Find("SeqKeyText").GetComponent<RectTransform>();
                keyRect.anchorMin = Vector2.zero;
                keyRect.anchorMax = Vector2.one;
                keyRect.offsetMin = Vector2.zero;
                keyRect.offsetMax = Vector2.zero;
            }
            seqObj.SetActive(false);
            timingObj.SetActive(false);
        }

        private static void FillStreetTableSprites(BuilderContext ctx, StreetMiniTableView view)
        {
            if (view == null) return;
            var serialized = new SerializedObject(view);
            string[] suits = { "spades", "hearts", "diamonds", "clubs" };
            SerializedProperty cards = serialized.FindProperty("_cardSprites");
            if (cards != null)
            {
                cards.arraySize = 52;
                int index = 0;
                for (int s = 0; s < suits.Length; s++)
                {
                    for (int rank = 1; rank <= 13; rank++)
                    {
                        string fileName = "card_" + suits[s] + "_" + StreetMiniTableView.CardRankToken(rank);
                        cards.GetArrayElementAtIndex(index).objectReferenceValue = FindSprite(ctx, fileName);
                        index++;
                    }
                }
            }
            SerializedProperty back = serialized.FindProperty("_cardBackSprite");
            if (back != null) back.objectReferenceValue = FindSprite(ctx, "card_back_ai_a", "card_back");
            SerializedProperty dice = serialized.FindProperty("_diceFaceSprites");
            if (dice != null)
            {
                dice.arraySize = 7;
                dice.GetArrayElementAtIndex(0).objectReferenceValue = null;
                for (int face = 1; face <= 6; face++)
                    dice.GetArrayElementAtIndex(face).objectReferenceValue = FindSprite(ctx, "dice_face_" + face);
            }
            SerializedProperty cup = serialized.FindProperty("_cupSprite");
            if (cup != null) cup.objectReferenceValue = FindSprite(ctx, "itm_shell_cup_a");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeBand(Transform parent, string name, bool top)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            obj.GetComponent<Image>().color = Color.black;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = new Vector2(0f, 140f);
        }

        private static void BuildCityMapPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CityMapPanel>();
            // BUG-11: panel HUD cubugunun (HudBottomOffset = HUD yuksekligi
            // + 8) altinda, ust kenara capali baslar.
            // UX-E (H-18): solda map_city gorseli + mahalle bolgeleri + pinler,
            // sagda secili mekan detay karti (Buy/Relocate + kilit nedeni).
            var panel = PanelRoot(ctx, root, "CityMapPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-620f, -(HudBottomOffset + 800f)), new Vector2(620f, -HudBottomOffset));
            MakeText(ctx, panel, "TitleText", "CITY MAP", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 12f, 56f);
            MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.Center, false);
            // UX-A ozet satiri ikinci satir ekler: yukseklik 68 (72..140);
            // harita/detay karti 148'de baslar, 620'de biter (asagidaki bantlar).
            StretchTop(panel.transform.Find("SummaryText"), 72f, 68f);

            var mapRoot = Child(panel, "MapRoot", typeof(RectTransform), typeof(Image));
            mapRoot.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.18f, 1f);
            PlaceFixed(mapRoot, 36f, 148f, 760f, 472f);
            var mapImageObj = Child(mapRoot.transform, "MapImage", typeof(RectTransform), typeof(Image));
            UiLookup.Stretch(mapImageObj.GetComponent<RectTransform>());
            var mapImage = mapImageObj.GetComponent<Image>();
            mapImage.color = Color.white;
            Sprite mapSprite = FindSprite(ctx, "map_city_overview", "map_city");
            if (mapSprite != null) mapImage.sprite = mapSprite;
            else Debug.LogWarning("[SceneBuilder] City map sprite bulunamadi (map_city_overview/map_city).");

            string[] hoodButtons = { "NeighborhoodHarborButton", "NeighborhoodMarketButton", "NeighborhoodSeasideButton" };
            string[] hoodLabels = { "Harbor", "Market", "Seaside" };
            for (int i = 0; i < hoodButtons.Length; i++)
            {
                MakeButton(ctx, mapRoot.transform, hoodButtons[i], hoodLabels[i], 22f);
                PlaceFixed(mapRoot.transform.Find(hoodButtons[i]).gameObject, 16f + i * 258f, 10f, 220f, 42f);
                mapRoot.transform.Find(hoodButtons[i]).GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 0.72f);
            }

            var pinsRoot = Child(mapRoot.transform, "PinsRoot", typeof(RectTransform));
            UiLookup.Stretch(pinsRoot.GetComponent<RectTransform>());

            // Eski liste yolu icin gorunmez uyumluluk koku.
            var venuesRoot = Child(panel, "VenuesRoot", typeof(RectTransform));
            PlaceFixed(venuesRoot, 0f, 0f, 1f, 1f);
            venuesRoot.gameObject.SetActive(false);

            var detail = Child(panel, "DetailCard", typeof(RectTransform), typeof(Image));
            detail.GetComponent<Image>().color = new Color(0.13f, 0.12f, 0.20f, 1f);
            PlaceFixed(detail, 816f, 148f, 388f, 472f);
            MakeText(ctx, detail.transform, "DetailTitleText", "Select a pin", 27f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(detail.transform.Find("DetailTitleText").gameObject, 20f, 14f, 348f, 68f);
            MakeText(ctx, detail.transform, "DetailBodyText", "", 22f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(detail.transform.Find("DetailBodyText").gameObject, 20f, 84f, 348f, 238f);
            MakeText(ctx, detail.transform, "DetailLockText", "", 22f, TextAlignmentOptions.TopLeft, false, new Color(1f, 0.55f, 0.45f));
            PlaceFixed(detail.transform.Find("DetailLockText").gameObject, 20f, 330f, 348f, 56f);
            MakeButton(ctx, detail.transform, "BuyButton", "Buy venue", 26f);
            PlaceFixed(detail.transform.Find("BuyButton").gameObject, 60f, 396f, 268f, 60f);

            MakeText(ctx, panel, "MapHintText", "Tap a neighborhood or a pin for details.", 21f, TextAlignmentOptions.Center, false, DimColor);
            PlaceFixed(panel.transform.Find("MapHintText").gameObject, 36f, 628f, 760f, 34f);
            MakeButton(ctx, panel, "LeaveButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("LeaveButton").gameObject, 980f, 700f, 220f, 60f);
            MakeButton(ctx, panel, "RankingsButton", "Rankings", 26f);
            PlaceFixed(panel.transform.Find("RankingsButton").gameObject, 736f, 700f, 220f, 60f);

            // W2c taşınma onay penceresi: yeni bedel/kira, eski mekân satışı veya
            // pasif tutma (müdür), eşya taşıma/satış ve net nakit önizlemesi.
            var confirm = Child(panel, "RelocationConfirmPanel", typeof(RectTransform), typeof(Image));
            confirm.GetComponent<Image>().color = new Color(0.13f, 0.12f, 0.20f, 1f);
            PlaceFixed(confirm, 260f, 120f, 720f, 560f);
            MakeText(ctx, confirm.transform, "TitleText", "Relocate?", 30f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(confirm.transform.Find("TitleText").gameObject, 24f, 16f, 672f, 50f);
            MakeText(ctx, confirm.transform, "BodyText", "", 23f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(confirm.transform.Find("BodyText").gameObject, 24f, 76f, 672f, 260f);
            MakeButton(ctx, confirm.transform, "ItemsModeButton", "Items: move (unfitting sold)", 24f);
            PlaceFixed(confirm.transform.Find("ItemsModeButton").gameObject, 24f, 348f, 672f, 56f);
            MakeButton(ctx, confirm.transform, "OldVenueButton", "Old venue: sold", 24f);
            PlaceFixed(confirm.transform.Find("OldVenueButton").gameObject, 24f, 412f, 672f, 56f);
            MakeButton(ctx, confirm.transform, "ConfirmButton", "Confirm relocation", 26f);
            PlaceFixed(confirm.transform.Find("ConfirmButton").gameObject, 24f, 476f, 320f, 60f);
            MakeButton(ctx, confirm.transform, "CancelButton", "Cancel", 26f);
            PlaceFixed(confirm.transform.Find("CancelButton").gameObject, 376f, 476f, 320f, 60f);
            confirm.SetActive(false);
        }

        // W2c (D-14): haftalık şehir sıralaması paneli. Bileşen Awake'te kendini
        // gizler; Venue sahnesinde yeni snapshot'ta, haritada Rankings düğmesiyle açılır.
        private static void BuildRankingPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<RankingPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "RankingPanelRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-480f, -340f), new Vector2(480f, 340f));
            MakeText(ctx, panel, "TitleText", "City rankings", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 56f);
            MakeText(ctx, panel, "BodyText", "", 26f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(48f, -560f);
            body.offsetMax = new Vector2(-48f, -96f);
            MakeButton(ctx, panel, "CloseButton", "Close", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 340f, 600f, 280f, 60f);
        }

        // W2c: mekân üzerinde tema seti rozeti (Plan panelinden ayrı küçük overlay).
        private static void BuildThemeSetBadge(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<ThemeSetBadgeView>();
            var badgeRect = StretchTopLeft(root, "BadgeRoot", HudBottomOffset + 8f, 44f, 380f);
            var badge = badgeRect.gameObject;
            badge.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
            MakeText(ctx, badge.transform, "BadgeText", "", 22f, TextAlignmentOptions.Left, false);
            var text = badge.transform.Find("BadgeText").GetComponent<RectTransform>();
            text.anchorMin = new Vector2(0f, 0f);
            text.anchorMax = new Vector2(1f, 1f);
            text.offsetMin = new Vector2(12f, 4f);
            text.offsetMax = new Vector2(-12f, -4f);
        }

        private static void BuildCareerSummaryPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CareerSummaryPanel>();
            var bgObj = Child(root, "BackgroundImage", typeof(RectTransform), typeof(Image));
            var bgImage = bgObj.GetComponent<Image>();
            Sprite bgSprite = FindSprite(ctx, "bg_career_summary");
            if (bgSprite != null) bgImage.sprite = bgSprite;
            else bgImage.color = UiTheme.PanelColor;
            bgImage.preserveAspect = false;
            bgImage.raycastTarget = false;
            AddRect(bgObj, root, "BackgroundImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = PanelRoot(ctx, root, "SummaryPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -420f), new Vector2(560f, 420f));
            MakeText(ctx, panel, "TitleText", "CAREER SUMMARY", 48f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 64f);
            MakeText(ctx, panel, "BodyText", "", 26f, TextAlignmentOptions.TopLeft, false);
            var body = panel.transform.Find("BodyText").GetComponent<RectTransform>();
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(48f, -640f);
            body.offsetMax = new Vector2(-48f, -100f);
            MakeButton(ctx, panel, "EndlessButton", "Keep going (endless)", 26f);
            PlaceFixed(panel.transform.Find("EndlessButton").gameObject, 60f, 770f, 360f, 60f);
            MakeButton(ctx, panel, "MenuButton", "Main menu", 26f);
            PlaceFixed(panel.transform.Find("MenuButton").gameObject, 440f, 770f, 280f, 60f);
            MakeButton(ctx, panel, "QuitButton", "Quit", 26f);
            PlaceFixed(panel.transform.Find("QuitButton").gameObject, 740f, 770f, 280f, 60f);
        }

        private static void BuildPauseSettingsPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PauseSettingsPanel>();
            var panel = PanelRoot(ctx, root, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-420f, -320f), new Vector2(420f, 320f));
            // Modal karartma panelin ilk cocugudur; panel gizlenince kapanir.
            AddModalDimInPanel(panel);
            MakeText(ctx, panel, "TitleText", "SETTINGS", 40f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 16f, 56f);

            MakeSliderRow(ctx, panel, "MasterVolumeSlider", "Master volume", 120f);
            MakeSliderRow(ctx, panel, "SfxVolumeSlider", "Effects volume", 210f);

            var toggleObj = Child(panel, "FullscreenToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
            PlaceFixed(toggleObj, 60f, 340f, 48f, 48f);
            toggleObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            MakeText(ctx, panel, "FullscreenLabel", "Fullscreen", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("FullscreenLabel").gameObject, 130f, 364f, 360f, 44f);

            var tutorialToggleObj = Child(panel, "TutorialToggle", typeof(RectTransform), typeof(Image), typeof(Toggle));
            PlaceFixed(tutorialToggleObj, 60f, 408f, 48f, 48f);
            tutorialToggleObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var tutorialToggle = tutorialToggleObj.GetComponent<Toggle>();
            tutorialToggle.targetGraphic = tutorialToggleObj.GetComponent<Image>();
            var tutorialCheckObj = Child(tutorialToggleObj.transform, "Checkmark", typeof(RectTransform), typeof(Image));
            tutorialCheckObj.GetComponent<Image>().color = new Color(0.98f, 0.84f, 0.45f, 1f);
            var tutorialCheckRect = tutorialCheckObj.GetComponent<RectTransform>();
            tutorialCheckRect.anchorMin = new Vector2(0.25f, 0.25f);
            tutorialCheckRect.anchorMax = new Vector2(0.75f, 0.75f);
            tutorialCheckRect.offsetMin = Vector2.zero;
            tutorialCheckRect.offsetMax = Vector2.zero;
            tutorialToggle.graphic = tutorialCheckObj.GetComponent<Image>();
            tutorialToggle.isOn = true;
            MakeText(ctx, panel, "TutorialLabel", "Kara Necmi tips", 26f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find("TutorialLabel").gameObject, 130f, 412f, 460f, 44f);

            MakeButton(ctx, panel, "Resolution1920Button", "1920 x 1080", 24f);
            PlaceFixed(panel.transform.Find("Resolution1920Button").gameObject, 60f, 472f, 300f, 56f);
            MakeButton(ctx, panel, "Resolution720Button", "1280 x 720", 24f);
            PlaceFixed(panel.transform.Find("Resolution720Button").gameObject, 380f, 472f, 300f, 56f);
            MakeButton(ctx, panel, "ResumeButton", "Resume", 26f);
            PlaceFixed(panel.transform.Find("ResumeButton").gameObject, 260f, 556f, 320f, 60f);
        }

        private static void MakeSliderRow(BuilderContext ctx, Transform panel, string sliderName, string label, float y)
        {
            MakeText(ctx, panel, sliderName + "Label", label, 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find(sliderName + "Label").gameObject, 60f, y + 22f, 320f, 36f);
            var obj = Child(panel, sliderName, typeof(RectTransform), typeof(Slider));
            PlaceFixed(obj, 60f, y + 70f, 720f, 36f);
            var slider = obj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
        }

        // ------------------------------------------------------------------
        // W3 anlatim + kayit slotlari (D-10/D-18/D-20). Isim sozlesmeleri
        // UI/Saves/SaveSlotsPanel ve UI/Narrative panelleriyle bire bir.
        // ------------------------------------------------------------------

        private static void BuildSaveSlotsPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<SaveSlotsPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "SlotsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620f, -400f), new Vector2(620f, 400f));

            MakeText(ctx, panel, "TitleText", "LOAD GAME", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 18f, 60f);

            AddVerticalList(panel, "CardsRoot", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(32f, 104f), new Vector2(-32f, -96f));

            MakeButton(ctx, panel, "CloseButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 520f, 712f, 200f, 56f);
        }

        private static void BuildNewspaperPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<NewspaperPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "NewspaperSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520f, -380f), new Vector2(520f, 380f));

            // ui_newspaper_template sablonu tum sayfayi kaplar; metinler ustune biner.
            var template = Child(panel, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_newspaper_template");
            if (sprite != null) templateImage.sprite = sprite;
            AddRect(template, panel, "TemplateImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            MakeText(ctx, panel, "HeadlineText", "", 50f, TextAlignmentOptions.Center, true);
            PlaceFixed(panel.transform.Find("HeadlineText").gameObject, 40f, 40f, 960f, 150f);
            MakeText(ctx, panel, "SubheadlineText", "", 26f, TextAlignmentOptions.Center, false);
            PlaceFixed(panel.transform.Find("SubheadlineText").gameObject, 40f, 200f, 960f, 44f);
            MakeText(ctx, panel, "BodyText", "", 24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(panel.transform.Find("BodyText").gameObject, 64f, 264f, 912f, 320f);

            MakeButton(ctx, panel, "CloseButton", "Continue", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 400f, 656f, 240f, 56f);
        }

        private static void BuildPhoneCallPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PhoneCallPanel>();
            AddModalDim(root);
            var panel = PanelRoot(ctx, root, "PhoneSheet", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560f, -340f), new Vector2(560f, 340f));

            var template = Child(panel, "TemplateImage", typeof(RectTransform), typeof(Image));
            var templateImage = template.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_phone_template");
            if (sprite != null) templateImage.sprite = sprite;
            AddRect(template, panel, "TemplateImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var portrait = Child(panel, "PortraitImage", typeof(RectTransform), typeof(Image));
            var portraitImage = portrait.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            Sprite portraitSprite = FindSprite(ctx, "chr_commissioner_haydar_portrait_neutral");
            if (portraitSprite != null) portraitImage.sprite = portraitSprite;
            PlaceFixed(portrait, 48f, 64f, 300f, 300f);

            MakeText(ctx, panel, "CallerText", "", 34f, TextAlignmentOptions.Left, true);
            PlaceFixed(panel.transform.Find("CallerText").gameObject, 384f, 64f, 680f, 48f);
            MakeText(ctx, panel, "LineText", "", 28f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(panel.transform.Find("LineText").gameObject, 384f, 128f, 680f, 260f);
            MakeText(ctx, panel, "SubLineText", "", 22f, TextAlignmentOptions.TopLeft, false, DimColor);
            PlaceFixed(panel.transform.Find("SubLineText").gameObject, 384f, 404f, 680f, 80f);

            MakeButton(ctx, panel, "CloseButton", "Hang up", 26f);
            PlaceFixed(panel.transform.Find("CloseButton").gameObject, 780f, 584f, 260f, 56f);
        }

        private static void BuildCutscenePanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CutscenePlayer>();

            var blackout = Child(root, "Blackout", typeof(RectTransform), typeof(Image));
            blackout.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.96f);
            AddRect(blackout, root, "Blackout", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var frame = Child(root, "FrameImage", typeof(RectTransform), typeof(Image));
            var frameImage = frame.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "cut_opening_night_tier1");
            if (sprite != null) frameImage.sprite = sprite;
            var frameRect = frame.GetComponent<RectTransform>();
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.anchoredPosition = new Vector2(0f, 10f);
            frameRect.sizeDelta = new Vector2(1240f, 660f);

            // Siyah bantlar: ustte baslik, altta konusmacı + altyazi.
            var topBar = Child(root, "TopBar", typeof(RectTransform), typeof(Image));
            topBar.GetComponent<Image>().color = Color.black;
            AddRect(topBar, root, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -150f), new Vector2(0f, 0f));

            var bottomBar = Child(root, "BottomBar", typeof(RectTransform), typeof(Image));
            bottomBar.GetComponent<Image>().color = Color.black;
            AddRect(bottomBar, root, "BottomBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 150f));

            MakeText(ctx, root, "TitleText", "", 32f, TextAlignmentOptions.Center, true);
            AddRect(root.transform.Find("TitleText").gameObject, root, "TitleText", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(80f, -92f), new Vector2(-80f, -36f));

            MakeText(ctx, root, "SpeakerText", "", 20f, TextAlignmentOptions.Center, false, DimColor);
            AddRect(root.transform.Find("SpeakerText").gameObject, root, "SpeakerText", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(80f, 104f), new Vector2(-80f, 134f));

            MakeText(ctx, root, "CaptionText", "", 26f, TextAlignmentOptions.Center, false);
            AddRect(root.transform.Find("CaptionText").gameObject, root, "CaptionText", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(120f, 36f), new Vector2(-240f, 100f));

            MakeText(ctx, root, "ProgressText", "", 18f, TextAlignmentOptions.Right, false, DimColor);
            AddRect(root.transform.Find("ProgressText").gameObject, root, "ProgressText", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-320f, 108f), new Vector2(-24f, 134f));

            MakeButton(ctx, root, "SkipButton", "Skip >", 22f);
            var skipRect = root.transform.Find("SkipButton").GetComponent<RectTransform>();
            skipRect.anchorMin = new Vector2(1f, 0f);
            skipRect.anchorMax = new Vector2(1f, 0f);
            skipRect.pivot = new Vector2(1f, 0f);
            skipRect.anchoredPosition = new Vector2(-24f, 20f);
            skipRect.sizeDelta = new Vector2(180f, 48f);
        }

        private static void BuildNarrativeDirectorPanel(BuilderContext ctx, Transform root)
        {
            // Director gorsel degil; panelleri bulup kuyrugu yonetimden sorumlu.
            root.gameObject.AddComponent<NarrativeDirector>();
        }

        private static void BuildToastView(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<ToastView>();
            var toast = Child(root, "ToastPanel", typeof(RectTransform), typeof(Image));
            toast.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.94f);
            var rect = toast.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 170f);
            // H-24: panel 3 toast satırı taşır (eski tek satır 64px yerine
            // 3 x 60px + aralıklar); ToastView kuyruktan doldurur.
            rect.sizeDelta = new Vector2(900f, 188f);
            string[] slotNames = { "ToastText", "ToastText2", "ToastText3" };
            for (int i = 0; i < slotNames.Length; i++)
            {
                MakeText(ctx, toast.transform, slotNames[i], "", 26f, TextAlignmentOptions.Center, false);
                var textRect = toast.transform.Find(slotNames[i]).GetComponent<RectTransform>();
                textRect.anchorMin = new Vector2(0f, 1f);
                textRect.anchorMax = new Vector2(1f, 1f);
                textRect.offsetMin = new Vector2(16f, -(i * 64f + 60f));
                textRect.offsetMax = new Vector2(-16f, -(i * 64f));
            }
        }

        // ------------------------------------------------------------------
        // Sahne kurulumu
        // ------------------------------------------------------------------

        private static readonly string[] AllScenes = { "MainMenu", "Street", "CityMap", "Venue", "CareerSummary" };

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
                }
            }
        }

        private static void BuildScene(BuilderContext ctx, string sceneName)
        {
            string path = ScenesFolder + "/" + sceneName + ".unity";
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
            DeleteRoot(scene, "GameSession");
            DeleteRoot(scene, "Main Camera");
            DeleteRoot(scene, "Global Light 2D");
            DeleteRoot(scene, "Grid");
            DeleteRoot(scene, "RoomsRoot");
            DeleteRoot(scene, "ItemsRoot");
            DeleteRoot(scene, "CustomersRoot");
            DeleteRoot(scene, "VenueBackground");
            DeleteRoot(scene, "StreetBackground");
            DeleteRoot(scene, "StreetSet");

            CreateCamera(scene);
            CreateGlobalLight(scene);
            CreateEventSystem(scene);
            Transform canvas = CreateCanvas(scene);

            switch (sceneName)
            {
                case "MainMenu": BuildMainMenuScene(ctx, scene, canvas); break;
                case "Street": BuildStreetScene(ctx, scene, canvas); break;
                case "CityMap": BuildCityMapScene(ctx, scene, canvas); break;
                case "Venue": BuildVenueScene(ctx, scene, canvas); break;
                case "CareerSummary": BuildCareerSummaryScene(ctx, scene, canvas); break;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[SceneBuilder] Built scene: " + path);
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
            camera.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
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
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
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

        private static void BuildMainMenuScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            var sessionRoot = new GameObject("GameSession");
            SceneManager.MoveGameObjectToScene(sessionRoot, scene);
            var saveManager = sessionRoot.AddComponent<SaveManager>();
            var session = sessionRoot.AddComponent<GameSession>();
            SetSerializedRef(session, "catalogAsset", ReloadCatalogIfUnloaded(ctx));
            SetSerializedRef(session, "saveManagerBehaviour", saveManager);

            CreateSystems(scene, ctx, null);
            InstantiatePanel(ctx, "MainMenuPanel", canvas);
            InstantiatePanel(ctx, "CharacterCreationPanel", canvas, false);
            InstantiatePanel(ctx, "SaveSlotsPanel", canvas, false);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
        }

        private static void BuildStreetScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<StreetNightController>();
                systems.AddComponent<NightController>();
                systems.AddComponent<MilestoneManager>();
                systems.AddComponent<WardrobeManager>();
            });
            Sprite bg = FindSprite(ctx, "bgd_street_corner", "bg_street_night", "street_night", "bg_street");
            if (bg != null)
            {
                var bgObj = new GameObject("StreetBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                // BUG-R4-01 şeması (UX-C): dünya sprite'ı UI Canvas'ının
                // (UiCanvasOrder) çok altında; nokta/NPC görselleri Canvas
                // altındaki UI Image'larıdır, böylece her zaman üstte çizilir.
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                bgObj.transform.position = new Vector3(0f, 0f, 5f);
                FitBackgroundToCamera(bgObj, bg);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] Sokak arka plan sprite'ı bulunamadı (bgd_street_corner).");
            }
            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "StreetPlayPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            // W2b: sokakta yalnizca kiyafet magazasi (personel mekanda); sol-alt dugmesiyle acilir.
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
        }

        private static void BuildCityMapScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<RelocationManager>();
                systems.AddComponent<CityMapController>();
                systems.AddComponent<MilestoneManager>();
            });
            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "CityMapPanel", canvas);
            InstantiatePanel(ctx, "RankingPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
        }

        private static void BuildVenueScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            var gridObj = new GameObject("Grid", typeof(Grid), typeof(Tilemap), typeof(TilemapRenderer));
            SceneManager.MoveGameObjectToScene(gridObj, scene);
            var grid = gridObj.GetComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1f, 0.5f, 0f);
            grid.cellGap = Vector3.zero;
            // BUG-R4-01: zemin/Yerleşim katmanı UI altında, eşyaların altında.
            var tilemapRenderer = gridObj.GetComponent<TilemapRenderer>();
            if (tilemapRenderer != null)
            {
                tilemapRenderer.sortingLayerName = "Default";
                tilemapRenderer.sortingOrder = VenueSorting.FloorOrder;
            }

            // PlanPanel odanin sagini ortuyordu: oda icerigi (izgara + kokler)
            // panelin solundaki gorunur alana ortalanir. ItemsRoot altindaki
            // esyalar panelin altinda kalmaz (VenueContentOffsetX turetilisi
            // sabit tanimindaki yorumda).
            gridObj.transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "RoomsRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "ItemsRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "CustomersRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);

            Sprite bg = FindSprite(ctx, "bgd_tier1_room_ruined", "bg_venue_main", "venue_main", "bg_venue");
            if (bg != null)
            {
                var bgObj = new GameObject("VenueBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                bgObj.transform.position = new Vector3(VenueContentOffsetX, 0f, 5f);
                // Kaydirilmis merkez tum gorunumu kaplasin diye hedef yukseklik
                // genisletilir: (17.78 + 2*3.04) / 1.78 = 13.42 birim.
                FitBackgroundToCamera(bgObj, bg, 13.42f);
                // W2c: basamağa göre arka plan seçimi (yalnız sprite; tier2 worn/renovated, tier3 luxury).
                var bgView = bgObj.AddComponent<VenueBackgroundView>();
                SetSerializedRef(bgView, "tier1Ruined", FindSprite(ctx, "bgd_tier1_room_ruined"));
                SetSerializedRef(bgView, "tier1Renovated", FindSprite(ctx, "bgd_tier1_room_renovated"));
                SetSerializedRef(bgView, "tier2Worn", FindSprite(ctx, "bgd_tier2_room_worn"));
                SetSerializedRef(bgView, "tier2Renovated", FindSprite(ctx, "bgd_tier2_room_renovated"));
                SetSerializedRef(bgView, "tier3Luxury", FindSprite(ctx, "bgd_tier3_room_luxury"));
                SetSerializedRef(bgView, "themeCoffeehouse", FindSprite(ctx, "bgd_theme_wall_coffeehouse"));
                SetSerializedRef(bgView, "themeNeonClub", FindSprite(ctx, "bgd_theme_wall_neonclub"));
                SetSerializedRef(bgView, "themeRetroLasVegas", FindSprite(ctx, "bgd_theme_wall_vegas"));
                SetSerializedRef(bgView, "themePalaceLuxury", FindSprite(ctx, "bgd_theme_wall_palace"));
                SetSerializedRef(bgView, "targetRenderer", bgRenderer);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] Mekân arka plan sprite'ı bulunamadı (bgd_tier1_room_ruined).");
            }

            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<BuildManager>();
                systems.AddComponent<StaffManager>();
                systems.AddComponent<WardrobeManager>();
                var events = systems.AddComponent<EventManager>();
                // Dalga 2a: karar olaylari aktif (tier/onboarding EventManager'da).
                events.DecisionEventsEnabled = true;
                events.CurrentWave = 2;
                AssignEventCards(events);
                systems.AddComponent<DebtManager>();
                systems.AddComponent<MilestoneManager>();
                systems.AddComponent<RivalManager>();
                systems.AddComponent<RelocationManager>();
                systems.AddComponent<NightController>();
                systems.AddComponent<VenuePlacementSync>();
                // H-25: hayalet yerlestirme/seçim denetleyicisi (dünya giridi).
                systems.AddComponent<PlacementModeController>();
                systems.AddComponent<VenueCrowdController>();
            });

            VenuePlacementSync sync = null;
            VenueCrowdController crowd = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == "Systems")
                {
                    sync = roots[i].GetComponent<VenuePlacementSync>();
                    crowd = roots[i].GetComponent<VenueCrowdController>();
                }
            }
            if (sync != null) FillVenueItemAssets(sync);
            if (crowd != null) FillVenueCrowdSprites(crowd);

            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "PlanPanel", canvas);
            // W2b: kiyafet magazasi + personel paneli (Plan disi, sol-alt dugmelerle).
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "StaffPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            InstantiatePanel(ctx, "InstantEventBar", canvas);
            InstantiatePanel(ctx, "DecisionEventCard", canvas, false);
            InstantiatePanel(ctx, "MiniGameHostPanel", canvas);
            InstantiatePanel(ctx, "RankingPanel", canvas);
            InstantiatePanel(ctx, "ThemeSetBadge", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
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

        private static void FillVenueItemAssets(VenuePlacementSync sync)
        {
            string[] guids = AssetDatabase.FindAssets("t:Item", new[] { "Assets/_Project/ScriptableObjects/Items" });
            var assets = new List<UnityEngine.Object>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var item = AssetDatabase.LoadAssetAtPath<HouseEdge.Data.Item>(path);
                if (item != null) assets.Add(item);
            }
            assets.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            var serialized = new SerializedObject(sync);
            SerializedProperty property = serialized.FindProperty("itemAssets");
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] VenuePlacementSync.itemAssets alanı bulunamadı.");
                return;
            }
            property.arraySize = assets.Count;
            for (int i = 0; i < assets.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // UX-C: chibi müşteri/personel sprite'ları Art/Generated'dan kalabalık
        // denetleyicisinin seri dizilerine yazılır (yoksa çalışma anı yer tutucu).
        private static void FillVenueCrowdSprites(VenueCrowdController crowd)
        {
            var customers = new List<UnityEngine.Object>();
            var staff = new List<UnityEngine.Object>();
            CollectCharacterSprites("chr_customer_", customers);
            CollectCharacterSprites("chr_staff_", staff);
            SetSerializedSpriteArray(crowd, "customerSprites", customers);
            SetSerializedSpriteArray(crowd, "staffSprites", staff);
        }

        private static void CollectCharacterSprites(string prefix, List<UnityEngine.Object> target)
        {
            if (!AssetDatabase.IsValidFolder(ArtGeneratedFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null && sprite.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    target.Add(sprite);
                }
            }
            target.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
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

        private static void AssignEventCards(EventManager eventManager)
        {
            string[] guids = AssetDatabase.FindAssets("t:EventCard", new[] { "Assets/_Project/ScriptableObjects" });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[SceneBuilder] EventCard asset'i bulunamadı; anlık olay listesi boş kurulur.");
                return;
            }
            var cards = new List<EventCard>();
            for (int i = 0; i < guids.Length; i++)
            {
                var card = AssetDatabase.LoadAssetAtPath<EventCard>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (card != null) cards.Add(card);
            }
            var serialized = new SerializedObject(eventManager);
            SerializedProperty list = serialized.FindProperty("EventCards");
            if (list == null || !list.isArray) return;
            list.arraySize = cards.Count;
            for (int i = 0; i < cards.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildCareerSummaryScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<MilestoneManager>();
            });
            InstantiatePanel(ctx, "CareerSummaryPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
        }

        // W3: anlatim panelleri gece sonu / buyuk an sahnelerinde kurulur.
        // Paneller kendi Awake'inde kapanir; director kok aktif kalir.
        private static void InstantiateNarrativePanels(BuilderContext ctx, Transform canvas)
        {
            InstantiatePanel(ctx, "NewspaperPanel", canvas, false);
            InstantiatePanel(ctx, "PhoneCallPanel", canvas, false);
            InstantiatePanel(ctx, "CutscenePanel", canvas, false);
            InstantiatePanel(ctx, "NarrativeDirectorPanel", canvas);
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
}
#endif
