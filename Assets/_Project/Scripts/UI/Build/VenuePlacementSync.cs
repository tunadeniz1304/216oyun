using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Venue sahnesindeki eşya görünümlerini BuildManager durumuyla
    /// senkronlar: BuildChanged'de TÜM odaların yerleşimlerinden
    /// ItemPlacementView'leri oluşturur/günceller/kaldırır. Her oda kendi
    /// 2B ızgara köşesinin (VenueLayoutDefaults) dünya ofsetiyle çizilir;
    /// ana salon (0,0)'da olduğu için PlacementModeController'ın tek-ızgara
    /// dünya koordinatı ana salon zeminiyle bire bir hizalıdır. Sprite seçimi
    /// Item SO'sunun kalite/tema bazlı "A" referansından gelir (D-25).
    /// </summary>
    public class VenuePlacementSync : MonoBehaviour
    {
        [SerializeField] private Item[] itemAssets;

        private BuildManager _buildManager;
        private Transform _itemsRoot;
        private const string TrashPileItemId = "trash_pile";
        private const float TrashPileScale = 1f;

        private readonly Dictionary<string, Item> _itemsById = new Dictionary<string, Item>();
        private readonly Dictionary<string, ItemPlacementView> _viewsById = new Dictionary<string, ItemPlacementView>();
        private readonly Dictionary<string, GameObject> _trashViewsById = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Sprite> _scaledSpriteByKey = new Dictionary<string, Sprite>();
        private string _selectedPlacementId = "";

        private void Start()
        {
            ResolveItemsRoot();
            ResolveBuildManager();
            Refresh();
        }

        private void OnEnable()
        {
            VenueWorldScale.Changed -= Refresh;
            VenueWorldScale.Changed += Refresh;
            ResolveItemsRoot();
            ResolveBuildManager();
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= Refresh;
                _buildManager.BuildChanged += Refresh;
            }
        }

        private void OnDisable()
        {
            VenueWorldScale.Changed -= Refresh;
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= Refresh;
            }
        }

        public void Refresh()
        {
            ResolveItemsRoot();
            ResolveBuildManager();
            if (_buildManager == null || _itemsRoot == null) return;

            VenueInstanceState venue = _buildManager.ActiveVenue;
            if (venue != null)
            {
                VenueLayoutDefaults.TryUpgradeLegacyRooms(venue);
            }
            VenueTier tier = venue != null ? VenueLayoutDefaults.NormalizeTier(venue.Tier) : VenueTier.Tier1;
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);

            var alive = new HashSet<string>();
            var aliveTrash = new HashSet<string>();
            if (venue != null && venue.Rooms != null)
            {
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null) continue;
                    RoomKind kind = VenueLayoutDefaults.ResolveRoomKind(room);
                    RoomLayout roomLayout;
                    int roomOriginOffsetX = 0;
                    int roomOriginOffsetY = 0;
                    int sortingOffset = 0;
                    if (kind != RoomKind.None && layout.TryGetRoom(kind, out roomLayout))
                    {
                        roomOriginOffsetX = roomLayout.GridX;
                        roomOriginOffsetY = roomLayout.GridY;
                        sortingOffset = IsometricGridMath.RoomSortingOffset(roomLayout.GridX, roomLayout.GridY);
                    }
                    Vector3 origin = _itemsRoot.position;
                    // Oda kökü dünya ofseti: oda ızgarasındaki (GridX, GridY)
                    // köşe hücresinin merkezine karşılık gelen kaydırma.
                    // Ana salon (0,0) olduğundan eski tek-oda davranışıyla aynıdır.
                    IsoWorldPosition roomOffset = IsometricGridMath.GridCellCenterToWorld(
                        roomOriginOffsetX, roomOriginOffsetY);
                    Vector3 roomOriginWorld = new Vector3(
                        origin.x + roomOffset.X, origin.y + roomOffset.Y, origin.z);
                    if (room.Placements != null)
                    {
                        for (int i = 0; i < room.Placements.Count; i++)
                        {
                            ItemPlacementState placement = room.Placements[i];
                            if (placement == null || string.IsNullOrEmpty(placement.PlacementId)) continue;
                            string key = RoomScopedKey(room, placement);
                            alive.Add(key);
                            ItemPlacementView view;
                            if (!_viewsById.TryGetValue(key, out view) || view == null)
                            {
                                var obj = new GameObject("Item_" + placement.ItemDefinitionId + "_" + placement.PlacementId);
                                obj.transform.SetParent(_itemsRoot, false);
                                var itemRenderer = obj.AddComponent<SpriteRenderer>();
                                // BUG-R4-01: dünya sprite'ı Default katmanında, UI altında.
                                itemRenderer.sortingLayerName = "Default";
                                view = obj.AddComponent<ItemPlacementView>();
                                _viewsById[key] = view;
                            }
                            view.Configure(placement, roomOriginWorld, ResolveSprite(placement, room), sortingOffset);
                            // H-25: seçili eşya altın tonla işaretlenir (PlacementModeController).
                            view.SetSelected(placement.PlacementId == _selectedPlacementId);
                        }
                    }
                    // RB18-01 / FP-0: BlockedCells'teki her çöp yığını görünür
                    // bir sprite olarak çizilir; sayılan ama görünmeyen yığın kalmasın.
                    if (room.BlockedCells != null)
                    {
                        Sprite trashSprite = ResolveTrashSprite();
                        for (int b = 0; b < room.BlockedCells.Count; b++)
                        {
                            GridCellState cell = room.BlockedCells[b];
                            if (cell == null) continue;
                            string trashKey = TrashScopedKey(room, cell);
                            aliveTrash.Add(trashKey);
                            GameObject trashView;
                            if (!_trashViewsById.TryGetValue(trashKey, out trashView) || trashView == null)
                            {
                                trashView = new GameObject("Trash_" + cell.X + "_" + cell.Y);
                                trashView.transform.SetParent(_itemsRoot, false);
                                var trashRenderer = trashView.AddComponent<SpriteRenderer>();
                                trashRenderer.sortingLayerName = "Default";
                                _trashViewsById[trashKey] = trashView;
                            }
                            IsoWorldPosition localCell = IsometricGridMath.GridCellCenterToWorld(cell.X, cell.Y);
                            trashView.transform.position = new Vector3(
                                roomOriginWorld.x + localCell.X, roomOriginWorld.y + localCell.Y, roomOriginWorld.z);
                            float trashScale = TrashPileScale * VenueWorldScale.Factor;
                            trashView.transform.localScale = new Vector3(trashScale, trashScale, 1f);
                            SpriteRenderer renderer = trashView.GetComponent<SpriteRenderer>();
                            if (renderer != null)
                            {
                                renderer.sprite = trashSprite;
                                renderer.sortingOrder = VenueSorting.ItemOrder(
                                    IsometricGridMath.GetSortingOrder(cell.X, cell.Y) + sortingOffset);
                            }
                        }
                    }
                }
            }

            var stale = new List<string>();
            foreach (KeyValuePair<string, ItemPlacementView> pair in _viewsById)
            {
                if (!alive.Contains(pair.Key)) stale.Add(pair.Key);
            }
            for (int i = 0; i < stale.Count; i++)
            {
                ItemPlacementView view = _viewsById[stale[i]];
                _viewsById.Remove(stale[i]);
                if (view != null) Destroy(view.gameObject);
            }
            var staleTrash = new List<string>();
            foreach (KeyValuePair<string, GameObject> pair in _trashViewsById)
            {
                if (!aliveTrash.Contains(pair.Key)) staleTrash.Add(pair.Key);
            }
            for (int i = 0; i < staleTrash.Count; i++)
            {
                GameObject trashView = _trashViewsById[staleTrash[i]];
                _trashViewsById.Remove(staleTrash[i]);
                if (trashView != null) Destroy(trashView);
            }
        }

        private static string RoomScopedKey(RoomInstanceState room, ItemPlacementState placement)
        {
            string roomId = room != null ? (room.RoomInstanceId ?? "") : "";
            return roomId + "|" + placement.PlacementId;
        }

        private static string TrashScopedKey(RoomInstanceState room, GridCellState cell)
        {
            string roomId = room != null ? (room.RoomInstanceId ?? "") : "";
            return "trash|" + roomId + "|" + cell.X + "|" + cell.Y;
        }

        /// <summary>H-25: seçili yerleşimi vurgular; boş kimlik vurguyu kaldırır.</summary>
        public void SetSelectedPlacementId(string placementId)
        {
            _selectedPlacementId = placementId ?? "";
            foreach (KeyValuePair<string, ItemPlacementView> pair in _viewsById)
            {
                if (pair.Value != null)
                {
                    string storedId = pair.Value.PlacementId ?? "";
                    pair.Value.SetSelected(storedId == _selectedPlacementId);
                }
            }
        }

        /// <summary>
        /// H-25 hayalet önizlemesi için tanım/kalite/tema sprite'ı. RP-1:
        /// yerleşmiş eşyayla aynı ölçekte görünsün diye footprint ölçeği
        /// sprite'ın PPU'suna yansıtılmış türetilmiş sprite döner.
        /// </summary>
        public Sprite ResolveSpriteFor(string itemDefinitionId, ItemQuality quality, ThemeKind theme)
        {
            EnsureItemMap();
            Item item;
            if (!string.IsNullOrEmpty(itemDefinitionId)
                && _itemsById.TryGetValue(itemDefinitionId, out item) && item != null)
            {
                Sprite sprite = item.GetSprite(quality, theme);
                float scale = ItemPlacementView.ScaleForFootprint(
                    item.WidthCells, item.HeightCells);
                return GetPresentationSprite(sprite, scale);
            }
            return null;
        }

        private Sprite GetPresentationSprite(Sprite sprite, float scale)
        {
            if (sprite == null) return null;
            if (Mathf.Abs(scale - 1f) < 0.001f) return sprite;
            int scaleKey = Mathf.RoundToInt(scale * 1000f);
            string key = sprite.name + "|" + scaleKey;
            Sprite scaled;
            if (_scaledSpriteByKey.TryGetValue(key, out scaled) && scaled != null) return scaled;
            Rect rect = sprite.rect;
            Vector2 pivot = rect.width > 0f && rect.height > 0f
                ? new Vector2(sprite.pivot.x / rect.width, sprite.pivot.y / rect.height)
                : new Vector2(0.5f, 0.5f);
            float ppu = Mathf.Max(1f, sprite.pixelsPerUnit) / scale;
            scaled = Sprite.Create(sprite.texture, rect, pivot, ppu, 0, SpriteMeshType.FullRect);
            scaled.name = sprite.name + "_x" + scale.ToString("0.00");
            _scaledSpriteByKey[key] = scaled;
            return scaled;
        }

        /// <summary>
        /// RB18-01 / FP-0: BlockedCells çöp yığını sprite'ı. Tek hücrelik
        /// engel için katalogdaki "trash_pile" prop ailesinin standart
        /// sprite'ı 1x1 hücre ölçeğinde kullanılır.
        /// </summary>
        private Sprite ResolveTrashSprite()
        {
            EnsureItemMap();
            Item item;
            if (_itemsById.TryGetValue(TrashPileItemId, out item) && item != null)
            {
                return item.GetSprite(ItemQuality.Standard, ThemeKind.None);
            }
            return null;
        }

        private Sprite ResolveSprite(ItemPlacementState placement, RoomInstanceState room)
        {
            Item item;
            if (placement != null && _itemsById.TryGetValue(placement.ItemDefinitionId, out item) && item != null)
            {
                // Tema önceliği: yerleşimin açık teması (Plan'da seçilen) >
                // odanın aktif teması > tanım teması (GetSprite zinciri).
                ThemeKind theme = ThemeKind.None;
                ThemeKind parsed;
                if (!string.IsNullOrEmpty(placement.ThemeKindId)
                    && Enum.TryParse(placement.ThemeKindId, out parsed))
                {
                    theme = parsed;
                }
                if (theme == ThemeKind.None && room != null)
                {
                    theme = room.ActiveTheme;
                }
                return item.GetSprite(placement.Quality, theme);
            }
            return null;
        }

        private void ResolveItemsRoot()
        {
            if (_itemsRoot != null) return;
            GameObject root = GameObject.Find("ItemsRoot");
            _itemsRoot = root != null ? root.transform : transform;
        }

        private void ResolveBuildManager()
        {
            EnsureItemMap();
            if (_buildManager == null)
            {
                // BuildManager bu bileşenle aynı Systems kökündedir; önce kökte
                // ara, sonra inaktifleri de içeren küresel aramaya düş (BUG-08).
                _buildManager = GetComponent<BuildManager>();
                if (_buildManager == null)
                    _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            }
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= Refresh;
                _buildManager.BuildChanged += Refresh;
                // Bootstrap yöneticiyi başlatamadıysa (durum/katalog boş)
                // oturumdan kendiliğinden başlat; yerleşimler aksi halde
                // hiçbir zaman görünür olmaz (BUG-04 sprite adımı).
                if ((_buildManager.State == null || _buildManager.Catalog == null)
                    && GameSession.Instance != null && GameSession.Instance.State != null)
                {
                    IContentCatalog catalog = GameBootstrap.SnapshotOf(GameSession.Instance);
                    if (catalog != null)
                    {
                        _buildManager.Initialize(GameSession.Instance.State, catalog);
                    }
                }
            }
        }

        private void EnsureItemMap()
        {
            if (itemAssets == null) return;
            if (_itemsById.Count == itemAssets.Length && _itemsById.Count > 0) return;
            _itemsById.Clear();
            for (int i = 0; i < itemAssets.Length; i++)
            {
                Item asset = itemAssets[i];
                if (asset != null && !string.IsNullOrEmpty(asset.Id)) _itemsById[asset.Id] = asset;
            }
        }
    }
}
