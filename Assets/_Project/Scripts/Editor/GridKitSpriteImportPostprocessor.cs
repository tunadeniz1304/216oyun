using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    /// <summary>
    /// M13-B: Art/GridKit/&lt;stil&gt;/ altındaki zemin+duvar kit PNG'lerinin import ayarlarını uygular:
    /// Sprite (Single), PPU 128, FullRect, Bilinear, mipmap yok, sıkıştırmasız; pivot aynı klasör ağacındaki
    /// <c>Art/GridKit/pivots.json</c>'dan (parça adına göre, <c>pivot_normalized_unity</c>, Unity 0-1 y-alttan).
    /// Elle yazılan .meta dosyaları aynı değerleri taşır; bu sınıf Unity'nin yeni/yeniden içe aktarmasında
    /// ayarları sözleşmeyle senkron tutar. Parça adı = dosya kökü (floor_tile, wall_left_seg, ...).
    /// </summary>
    public class GridKitSpriteImportPostprocessor : AssetPostprocessor
    {
        public const string GridKitFolder = "Assets/_Project/Art/GridKit";
        public const string PivotsPath = GridKitFolder + "/pivots.json";
        public const int PixelsPerUnit = 128;

        // "parça": { ... "pivot_normalized_unity": [x, y] ... } (iç içe süslü parantez yok).
        private static readonly Regex PieceEntry = new Regex(
            "\"([a-z0-9_]+)\"\\s*:\\s*\\{[^{}]*?\"pivot_normalized_unity\"\\s*:\\s*\\[\\s*([-0-9.eE+]+)\\s*,\\s*([-0-9.eE+]+)\\s*\\]",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static Dictionary<string, Vector2> _pivots;

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(GridKitFolder + "/") || !path.EndsWith(".png")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            Vector2 pivot;
            if (TryGetPivot(System.IO.Path.GetFileNameWithoutExtension(path), out pivot))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
            }
            importer.SetTextureSettings(settings);
        }

        private void OnPreprocessAsset()
        {
            if (assetPath.Replace('\\', '/') == PivotsPath) _pivots = null;
        }

        private static bool TryGetPivot(string part, out Vector2 pivot)
        {
            pivot = Vector2.zero;
            if (_pivots == null)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(PivotsPath);
                if (asset == null) return false;
                _pivots = new Dictionary<string, Vector2>();
                foreach (Match match in PieceEntry.Matches(asset.text))
                {
                    float x = float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                    float y = float.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
                    _pivots[match.Groups[1].Value] = new Vector2(x, y);
                }
            }
            return _pivots.TryGetValue(part, out pivot);
        }

        [MenuItem("House Edge/Content/Reimport Grid Kit Sprites")]
        public static void ReimportGridKitSprites()
        {
            _pivots = null;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GridKitFolder }))
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                count++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GridKitSpriteImportPostprocessor] Grid kit sprite'lari yeniden iceri aktarildi: " + count);
        }
    }
}
