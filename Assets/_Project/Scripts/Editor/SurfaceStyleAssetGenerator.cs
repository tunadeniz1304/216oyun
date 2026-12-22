using System.Collections.Generic;
using HouseEdge.Data;
using HouseEdge.Simulation;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Editor
{
    /// <summary>
    /// M13-B: Art/GridKit/&lt;stil&gt;/ PNG'lerinden ScriptableObjects/SurfaceStyles/&lt;stil&gt;.asset
    /// (SurfaceStyleSet) üretir/günceller. Get-or-create: mevcut asset'in GUID'i korunur; alan değerleri
    /// repoya elle yazılmış asset'lerle aynıdır, bu yüzden Generate All sonrası diff beklenmez.
    /// Stil kimlikleri <see cref="VenueSurfaceStyles.KnownStyleIds"/>'ten gelir.
    /// </summary>
    public static class SurfaceStyleAssetGenerator
    {
        public const string SetFolder = "Assets/_Project/ScriptableObjects/SurfaceStyles";
        public const string ArtFolder = "Assets/_Project/Art/GridKit";

        private static readonly string[] DisplayNames = { "Warm Wood", "Dark Slate", "Mint Teal" };

        [MenuItem("House Edge/Content/Generate Surface Styles")]
        public static List<SurfaceStyleSet> Generate()
        {
            var list = new List<SurfaceStyleSet>();
            IReadOnlyList<string> ids = VenueSurfaceStyles.KnownStyleIds;
            for (int i = 0; i < ids.Count; i++)
            {
                list.Add(GenerateOne(ids[i], i < DisplayNames.Length ? DisplayNames[i] : ids[i]));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SurfaceStyleAssetGenerator] Tamam: SurfaceStyleSet=" + list.Count);
            return list;
        }

        private static SurfaceStyleSet GenerateOne(string styleId, string displayName)
        {
            EnsureFolder(SetFolder);
            string path = SetFolder + "/" + styleId + ".asset";
            SurfaceStyleSet asset = AssetDatabase.LoadAssetAtPath<SurfaceStyleSet>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SurfaceStyleSet>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.Id = styleId;
            asset.DisplayNameEn = displayName;
            asset.FloorTile = Load(styleId, VenueGridKitPieceKind.Floor);
            asset.WallLeftSeg = Load(styleId, VenueGridKitPieceKind.WallLeft);
            asset.WallRightSeg = Load(styleId, VenueGridKitPieceKind.WallRight);
            asset.WallLeftEnd = Load(styleId, VenueGridKitPieceKind.WallLeftEnd);
            asset.WallRightEnd = Load(styleId, VenueGridKitPieceKind.WallRightEnd);
            asset.CornerInner = Load(styleId, VenueGridKitPieceKind.CornerInner);
            asset.WallLeftDoor = Load(styleId, VenueGridKitPieceKind.WallLeftDoor);
            asset.WallRightDoor = Load(styleId, VenueGridKitPieceKind.WallRightDoor);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Sprite Load(string styleId, VenueGridKitPieceKind kind)
        {
            string path = ArtFolder + "/" + VenueSurfaceStyles.SpriteKey(styleId, kind) + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[SurfaceStyleAssetGenerator] Sprite bulunamadi: " + path);
            return sprite;
        }

        private static void EnsureFolder(string folderAssetPath)
        {
            if (AssetDatabase.IsValidFolder(folderAssetPath)) return;
            string parent = System.IO.Path.GetDirectoryName(folderAssetPath).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folderAssetPath));
        }
    }
}
