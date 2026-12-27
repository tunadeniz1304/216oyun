using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Casino
{
    /// Yeni arayüzün çerçeve ve chip görsellerinin ayarını kilitler (#817): Sprite, sabit kenar payı, mipmap kapalı, sıkıştırma yok.
    /// Ayar Inspector'da değişse de her içe aktarmada geri gelir. Görselleri Tools/make_ui_kit.py üretir.
    public class KitImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Resources/UI/Sprites/";
        /// Dosyada kaç piksel ekranda 1 birim: 4K'da da net kalsın.
        public const int Density = 2;

        /// Uzamayan köşe payı, ekran birimi: köşenin yarıçapı + 2, düğmede alttaki 4'lük kalınlık da. Chip uzamaz.
        static readonly Dictionary<string, int> Edges = new() { ["Capsule"] = 22, ["Tray"] = 20, ["Card"] = 14, ["Button"] = 18, ["Chip"] = 0 };

        /// Parçanın kenar payı, dosya pikseli. "CardHover" da "Card" sayılır. Tanınmayan ad -1.
        public static int EdgeOf(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file).Replace("Hover", "").Replace("Pressed", "");
            return Edges.TryGetValue(name, out int e) ? e * Density : -1;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            int e = EdgeOf(assetPath);
            if (e < 0) { context.LogImportWarning(assetPath + ": KitImport.Edges içinde kenar payı yok"); e = 0; }
            var imp = (TextureImporter)assetImporter;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite;
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteMeshType = SpriteMeshType.FullRect; // dilimlenen görsel kırpılmaz
            s.spriteGenerateFallbackPhysicsOutline = false;
            s.spritePixelsPerUnit = 100 * Density;
            s.spriteBorder = new Vector4(e, e, e, e);
            s.alphaSource = TextureImporterAlphaSource.FromInput;
            s.alphaIsTransparency = true;
            s.sRGBTexture = true;
            s.mipmapEnabled = false;
            s.readable = false;
            s.wrapMode = TextureWrapMode.Clamp;
            s.filterMode = FilterMode.Bilinear;
            s.npotScale = TextureImporterNPOTScale.None;
            imp.SetTextureSettings(s);
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 256;
        }
    }
}
