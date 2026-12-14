using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Art/Generated/Items altindaki esya + oda sprite'larinin import
    /// ayarlarini otomatik uygular (tools/blender/README "Unity import
    /// ayarlari"): Sprite (2D and UI), PPU 128, Full Rect mesh, Bilinear,
    /// sikistirma yok. Pivot, ayni klasordeki pivots.json'daki
    /// pivot_norm_from_bottom_left degerinden (dosya adina gore) alinir;
    /// kaydi olmayan sprite'lar merkez pivot kullanir.
    /// </summary>
    public class ItemSpriteImportPostprocessor : AssetPostprocessor
    {
        public const string ItemsFolder = "Assets/_Project/Art/Generated/Items";
        public const int ItemsPixelsPerUnit = 128;

        private static readonly Regex PivotEntry = new Regex(
            "\"([^\"]+)\"\\s*:\\s*\\[\\s*([0-9]*\\.?[0-9]+)\\s*,\\s*([0-9]*\\.?[0-9]+)\\s*\\]",
            RegexOptions.Compiled);

        private static Dictionary<string, Vector2> _pivots;
        private static string _pivotsSource;

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(ItemsFolder + "/")) return;
            if (!path.EndsWith(".png")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ItemsPixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = (int)SpriteMeshType.FullRect;
            string stem = System.IO.Path.GetFileNameWithoutExtension(path);
            Vector2 pivot;
            if (TryGetPivot(stem, out pivot))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
            }
            importer.SetTextureSettings(settings);
        }

        private void OnPreprocessAsset()
        {
            string path = assetPath.Replace('\\', '/');
            if (path == ItemsFolder + "/pivots.json")
            {
                _pivots = null;
                _pivotsSource = null;
            }
        }

        private static bool TryGetPivot(string stem, out Vector2 pivot)
        {
            pivot = Vector2.zero;
            Dictionary<string, Vector2> pivots = LoadPivots();
            if (pivots == null) return false;
            return pivots.TryGetValue(stem, out pivot);
        }

        [MenuItem("House Edge/Content/Reimport Item Sprites")]
        public static void ReimportItemSprites()
        {
            _pivots = null;
            _pivotsSource = null;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ItemsFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ItemSpriteImportPostprocessor] Esya sprite'lari yeniden icice alindi: " + count);
        }

        private static Dictionary<string, Vector2> LoadPivots()
        {
            string path = ItemsFolder + "/pivots.json";
            if (_pivots != null && _pivotsSource == path) return _pivots;
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (asset == null) return null;
            _pivots = new Dictionary<string, Vector2>();
            foreach (Match match in PivotEntry.Matches(asset.text))
            {
                float x = float.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                float y = float.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                _pivots[match.Groups[1].Value] = new Vector2(x, y);
            }
            _pivotsSource = path;
            return _pivots;
        }
    }
}
