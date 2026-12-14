using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    // Editor sarmalayıcısı: seçili (ya da projedeki tüm) ContentCatalog
    // asset'lerini saf ContentCatalogValidator ile doğrular.
    // Menü: House Edge/Validate Content Catalog
    public static class CatalogValidator
    {
        [MenuItem("House Edge/Validate Content Catalog")]
        public static void ValidateSelectedCatalog()
        {
            ContentCatalog catalog = Selection.activeObject as ContentCatalog;
            if (catalog != null)
            {
                Validate(catalog);
                return;
            }

            string[] guids = AssetDatabase.FindAssets("t:ContentCatalog");
            if (guids == null || guids.Length == 0)
            {
                Debug.LogWarning("[CatalogValidator] No ContentCatalog asset found. Create one from Create > House Edge > Content Catalog.");
                EditorUtility.DisplayDialog("House Edge", "No ContentCatalog asset found.", "OK");
                return;
            }

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ContentCatalog found = AssetDatabase.LoadAssetAtPath<ContentCatalog>(path);
                if (found != null)
                {
                    Validate(found);
                }
            }
        }

        public static CatalogValidationResult Validate(ContentCatalog catalog)
        {
            if (catalog == null)
            {
                Debug.LogError("[CatalogValidator] Catalog is null.");
                return null;
            }

            IContentCatalog snapshot = catalog.TakeSnapshot();
            CatalogValidationResult result = ContentCatalogValidator.Validate(snapshot);

            for (int i = 0; i < result.Errors.Count; i++)
            {
                Debug.LogError("[ContentCatalog:" + catalog.name + "] " + result.Errors[i]);
            }

            for (int i = 0; i < result.Warnings.Count; i++)
            {
                Debug.LogWarning("[ContentCatalog:" + catalog.name + "] " + result.Warnings[i]);
            }

            if (result.IsValid)
            {
                Debug.Log("[CatalogValidator] " + catalog.name + " is valid (" + result.Warnings.Count + " warning(s)).");
            }

            return result;
        }
    }
}
