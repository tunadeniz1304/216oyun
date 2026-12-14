using HouseEdge.UI.Theme;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    /// <summary>
    /// UI panel/buton/kapsül/kart sprite'larının içe aktarma ayarlarını otomatik
    /// uygular: Sprite (2D and UI), sıkıştırma kapalı, mipmap kapalı ve 9-slice
    /// sınırı UiTheme'deki saf eşlemeden (panel 36, buton 52, kapsül 32, kart 20).
    /// Yalnız Art/Generated altındaki ui_panel_frame_* / ui_button_* /
    /// ui_pill_* / ui_card_cream_* PNG'lerine dokunur; ikonlara dokunmaz.
    /// </summary>
    public class UiSpriteImportPostprocessor : AssetPostprocessor
    {
        public const string GeneratedFolder = "Assets/_Project/Art/Generated";

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(GeneratedFolder + "/")) return;
            if (!path.EndsWith(".png")) return;

            Vector4 border;
            if (!UiTheme.TryGetUiSpriteBorder(path, out border)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteBorder = border;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = (int)SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }

        [MenuItem("House Edge/UI/Reimport UI Sprites")]
        public static void ReimportUiSprites()
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GeneratedFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Vector4 border;
                if (!UiTheme.TryGetUiSpriteBorder(path, out border)) continue;
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UiSpriteImportPostprocessor] UI sprite'lari yeniden icice alindi: " + count);
        }
    }
}
