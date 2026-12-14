using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Venue sahnesindeki esya gorunumlerini BuildManager durumuyla
    /// senkronlar: BuildChanged'de ilk odanin yerlesimlerinden
    /// ItemPlacementView'leri olusturur/gunceller/kaldirir. Sprite secimi
    /// Item SO'sunun kalite bazli "A" referansindan gelir (D-25 donusumu
    /// ItemPlacementView uygular). Cok odali guncellemede diger odalar
    /// kendi origin'leriyle ayrica senkronlanir (sahip: odalar adlariyla).
    /// </summary>
    public class VenuePlacementSync : MonoBehaviour
    {
        [SerializeField] private Item[] itemAssets;

        private BuildManager _buildManager;
        private Transform _itemsRoot;
        private readonly Dictionary<string, Item> _itemsById = new Dictionary<string, Item>();
        private readonly Dictionary<string, ItemPlacementView> _viewsById = new Dictionary<string, ItemPlacementView>();
        private string _selectedPlacementId = "";

        private void Start()
        {
            ResolveItemsRoot();
            ResolveBuildManager();
            Refresh();
        }

        private void OnEnable()
        {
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
            RoomInstanceState room = null;
            List<ItemPlacementState> placements = null;
            if (venue != null && venue.Rooms != null && venue.Rooms.Count > 0)
            {
                room = venue.Rooms[0];
                placements = room.Placements;
            }
            if (placements == null) placements = new List<ItemPlacementState>();

            var alive = new HashSet<string>();
            for (int i = 0; i < placements.Count; i++)
            {
                ItemPlacementState placement = placements[i];
                if (placement == null || string.IsNullOrEmpty(placement.PlacementId)) continue;
                alive.Add(placement.PlacementId);
                ItemPlacementView view;
                if (!_viewsById.TryGetValue(placement.PlacementId, out view) || view == null)
                {
                    var obj = new GameObject("Item_" + placement.ItemDefinitionId + "_" + placement.PlacementId);
                    obj.transform.SetParent(_itemsRoot, false);
                    var itemRenderer = obj.AddComponent<SpriteRenderer>();
                    // BUG-R4-01: dünya sprite'ı Default katmanında, UI altında.
                    itemRenderer.sortingLayerName = "Default";
                    view = obj.AddComponent<ItemPlacementView>();
                    _viewsById[placement.PlacementId] = view;
                }
                // BUG-R3B-venue: SceneBuilder oda koklerini (Grid/ItemsRoot/...)
                // -3.04 kaydirir; Configure dunya konumu atadigindan origin
                // ItemsRoot'un dunya konumu olmali, yoksa esyalar kaydirilmamis
                // merkezde arka plandan 3.04 sagda cizilir. Kok bulunamazsa
                // transform (Systems) konumu 0 oldugundan davranis eskisiyle ayni.
                view.Configure(placement, _itemsRoot.position, ResolveSprite(placement, room));
                // H-25: seçili eşya altın tonla işaretlenir (PlacementModeController).
                view.SetSelected(placement.PlacementId == _selectedPlacementId);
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
        }

        /// <summary>H-25: seçili yerleşimi vurgular; boş kimlik vurguyu kaldırır.</summary>
        public void SetSelectedPlacementId(string placementId)
        {
            _selectedPlacementId = placementId ?? "";
            foreach (KeyValuePair<string, ItemPlacementView> pair in _viewsById)
            {
                if (pair.Value != null) pair.Value.SetSelected(pair.Key == _selectedPlacementId);
            }
        }

        /// <summary>H-25 hayalet önizlemesi için tanım/kalite/tema sprite'ı.</summary>
        public Sprite ResolveSpriteFor(string itemDefinitionId, ItemQuality quality, ThemeKind theme)
        {
            EnsureItemMap();
            Item item;
            if (!string.IsNullOrEmpty(itemDefinitionId)
                && _itemsById.TryGetValue(itemDefinitionId, out item) && item != null)
            {
                return item.GetSprite(quality, theme);
            }
            return null;
        }

        private Sprite ResolveSprite(ItemPlacementState placement, RoomInstanceState room)
        {
            Item item;
            if (placement != null && _itemsById.TryGetValue(placement.ItemDefinitionId, out item) && item != null)
            {
                // Tema onceligi: yerlesimin acik temasi (Plan'da secilen) >
                // odanin aktif temasi > tanim temasi (GetSprite zinciri).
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
                // Bootstrap yoneticiyi baslatamadiysa (durum/katalog bos)
                // oturumdan kendiliginden baslat; yerlesimler aksi halde
                // hicbir zaman gorunur olmaz (BUG-04 sprite adimi).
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
