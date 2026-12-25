using UnityEditor;
using UnityEngine;

namespace Casino
{
    /// Assets/Resources/Icons/ altındaki 3B arayüz ikonlarının saydam kenarlı ve net (sıkıştırmasız, mipmapsiz) içe aktarılmasını sağlar.
    public class IconImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Icons/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 256;
        }
    }
}
