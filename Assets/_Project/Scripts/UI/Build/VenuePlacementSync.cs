using System.Collections.Generic;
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
            List<ItemPlacementState> placements = null;
            if (venue != null && venue.Rooms != null && venue.Rooms.Count > 0)
            {
                placements = venue.Rooms[0].Placements;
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
                    obj.AddComponent<SpriteRenderer>();
                    view = obj.AddComponent<ItemPlacementView>();
                    _viewsById[placement.PlacementId] = view;
                }
                view.Configure(placement, Vector3.zero, ResolveSprite(placement));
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

        private Sprite ResolveSprite(ItemPlacementState placement)
        {
            Item item;
            if (placement != null && _itemsById.TryGetValue(placement.ItemDefinitionId, out item) && item != null)
            {
                return item.GetSprite(placement.Quality);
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
            if (_buildManager != null) return;
            // BuildManager bu bileşenle aynı Systems kökündedir; önce kökte
            // ara, sonra inaktifleri de içeren küresel aramaya düş (BUG-08).
            _buildManager = GetComponent<BuildManager>();
            if (_buildManager == null)
                _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= Refresh;
                _buildManager.BuildChanged += Refresh;
            }
            if (itemAssets != null)
            {
                _itemsById.Clear();
                for (int i = 0; i < itemAssets.Length; i++)
                {
                    Item asset = itemAssets[i];
                    if (asset != null && !string.IsNullOrEmpty(asset.Id)) _itemsById[asset.Id] = asset;
                }
            }
        }
    }
}
