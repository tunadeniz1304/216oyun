#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.UI;
using UnityEditor;
using UnityEditor.Build.Content;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseEdge.Editor
{
    /// <summary>
    /// VEN-V-01 (FP-A): VenueCrowdController sprite dizileri, sahne en son ne
    /// zaman üretilmiş olursa olsun, her player build'inde ve Play mode sahne
    /// yüklemesinde Art/Generated'daki güncel chr_customer_/chr_guest_/chr_staff_
    /// sprite'larıyla doldurulur (Unity 6.7 AssetPostprocessor.OnProcessScene).
    /// Bağlama mantığı SceneBuilder'ınkiyle aynıdır (FillVenueCrowdSprites);
    /// diskteki sahne değişmez, yalnız işlenen sahne kopyası güncellenir.
    /// İşlenen sahne önbelleği, kalabalık sprite kümesine özel bağımlılıkla
    /// (sprite eklenince/silinince/yeniden import edilince) geçersiz olur.
    /// </summary>
    public class VenueCrowdSpriteBinder : AssetPostprocessor
    {
        /// <summary>chr_* kalabalık sprite kümesinin özel bağımlılık adı.</summary>
        public const string SpriteSetDependency = "HouseEdge/VenueCrowdSpriteSet";

        private const string ArtGeneratedFolder = "Assets/_Project/Art/Generated";
        private static readonly string[] CrowdPrefixes = { "chr_customer_", "chr_guest_", "chr_staff_" };

        public override uint GetVersion()
        {
            return 1;
        }

        /// <summary>Player build'i ve Play mode sahne yüklemesi için sahne işleme.</summary>
        public void OnProcessScene(Scene scene, SceneImportContext sceneContext)
        {
            if (BindScene(scene) > 0 && context != null) context.DependsOnCustomDependency(SpriteSetDependency);
        }

        internal static int BindScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                VenueCrowdController[] crowds = roots[i].GetComponentsInChildren<VenueCrowdController>(true);
                for (int c = 0; c < crowds.Length; c++)
                {
                    Bind(crowds[c]);
                    count++;
                }
            }
            return count;
        }

        /// <summary>Tek denetleyicinin kalabalık sprite dizilerini Art/Generated'dan doldurur.</summary>
        public static void Bind(VenueCrowdController crowd)
        {
            if (crowd == null) return;
            SceneBuilder.FillVenueCrowdSprites(crowd);
        }

        /// <summary>Kalabalık sprite kümesinin (ad + GUID) kararlı özeti.</summary>
        public static Hash128 ComputeSpriteSetHash()
        {
            var entries = new List<string>();
            if (AssetDatabase.IsValidFolder(ArtGeneratedFolder))
            {
                string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder });
                for (int i = 0; i < guids.Length; i++)
                {
                    string name = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guids[i]));
                    if (IsCrowdSpriteName(name)) entries.Add(name.ToLowerInvariant() + ":" + guids[i]);
                }
            }
            entries.Sort(StringComparer.Ordinal);
            return Hash128.Compute(string.Join("|", entries));
        }

        [InitializeOnLoadMethod]
        private static void RegisterOnLoad()
        {
            EditorApplication.delayCall += RegisterSpriteSetDependency;
        }

        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (TouchesCrowdSprites(importedAssets) || TouchesCrowdSprites(deletedAssets)
                || TouchesCrowdSprites(movedAssets) || TouchesCrowdSprites(movedFromAssetPaths))
            {
                RegisterSpriteSetDependency();
            }
        }

        private static void RegisterSpriteSetDependency()
        {
            AssetDatabase.RegisterCustomDependency(SpriteSetDependency, ComputeSpriteSetHash());
        }

        private static bool TouchesCrowdSprites(string[] paths)
        {
            if (paths == null) return false;
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                if (string.IsNullOrEmpty(path)
                    || !path.StartsWith(ArtGeneratedFolder + "/", StringComparison.OrdinalIgnoreCase)) continue;
                if (IsCrowdSpriteName(Path.GetFileNameWithoutExtension(path))) return true;
            }
            return false;
        }

        private static bool IsCrowdSpriteName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < CrowdPrefixes.Length; i++)
            {
                if (name.StartsWith(CrowdPrefixes[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
#endif
