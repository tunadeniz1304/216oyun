using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Gardırop yoneticisi (ARCH 6.6). Kurallar saf CharacterWardrobe
    /// cekirdegindedir; bu MonoBehaviour yalnizca bagli GameState/catalog
    /// uzerinden cagirir, her basarili degisiklikte prestiji yeniler ve
    /// WardrobeChanged yayimlar (UI pull modeliyle okur, ARCH bolum 7).
    /// Sahne/GameSession baglama isi WP1/WP8 entegrasyonundadir:
    /// Initialize(state, catalog) sahne baslangicinda cagrilir.
    /// </summary>
    public class WardrobeManager : MonoBehaviour
    {
        private GameState _state;
        private IContentCatalog _catalog;
        private IPrestigeCalculator _prestigeCalculator;

        public event Action WardrobeChanged;

        public GameState BoundState => _state;
        public int Prestige => _state != null && _state.Secondary != null ? _state.Secondary.Prestige : 0;

        public void Initialize(GameState state, IContentCatalog catalog, IPrestigeCalculator prestigeCalculator = null)
        {
            _state = state;
            _catalog = catalog;
            _prestigeCalculator = prestigeCalculator ?? new CharacterPrestigeCalculator();
            RecalculatePrestige();
        }

        public bool IsOwned(string outfitId)
        {
            EnsureBound();
            return CharacterWardrobe.IsOwned(_state.Player, outfitId);
        }

        public bool IsEquipped(string outfitId)
        {
            EnsureBound();
            return CharacterWardrobe.IsEquipped(_state.Player, outfitId);
        }

        public bool IsUnlocked(OutfitDefinitionData definition)
        {
            EnsureBound();
            return CharacterWardrobe.IsUnlocked(_state.Player, definition);
        }

        public bool TryPurchase(string outfitId, out string errorCode)
        {
            EnsureBound();
            bool ok = CharacterWardrobe.TryPurchase(_state, _catalog, outfitId, out errorCode);
            if (ok) NotifyChanged();
            return ok;
        }

        public bool TryPurchaseAndEquip(string outfitId, out string errorCode)
        {
            EnsureBound();
            bool ok = CharacterWardrobe.TryPurchaseAndEquip(_state, _catalog, outfitId, out errorCode);
            if (ok) NotifyChanged();
            return ok;
        }

        public bool TryEquip(string outfitId, out string errorCode)
        {
            EnsureBound();
            bool ok = CharacterWardrobe.TryEquip(_state, _catalog, outfitId, out errorCode);
            if (ok) NotifyChanged();
            return ok;
        }

        public bool TryUnequip(string outfitId, out string errorCode)
        {
            EnsureBound();
            bool ok = CharacterWardrobe.TryUnequip(_state, _catalog, outfitId, out errorCode);
            if (ok) NotifyChanged();
            return ok;
        }

        public bool TryEquipHair(string hairId, out string errorCode)
        {
            EnsureBound();
            bool ok = CharacterWardrobe.TryEquipHair(_state, _catalog, hairId, out errorCode);
            if (ok) NotifyChanged();
            return ok;
        }

        public int GrantStarterOutfits()
        {
            EnsureBound();
            int equippedBefore = _state.Player != null && _state.Player.EquippedOutfitIds != null
                ? _state.Player.EquippedOutfitIds.Count
                : 0;
            int granted = CharacterWardrobe.GrantStarterOutfits(_state, _catalog);
            int equippedAfter = _state.Player != null && _state.Player.EquippedOutfitIds != null
                ? _state.Player.EquippedOutfitIds.Count
                : 0;
            if (granted > 0 || equippedAfter != equippedBefore) NotifyChanged();
            return granted;
        }

        /// <summary>Magazada gosterilebilir (sahipsiz + kilitsiz) parcalar.</summary>
        public List<OutfitDefinitionData> GetAvailableShopOutfits()
        {
            EnsureBound();
            return CharacterWardrobe.GetAvailableShopOutfits(_state, _catalog);
        }

        public int RecalculatePrestige()
        {
            if (_state == null) return 0;
            var calculator = _prestigeCalculator as CharacterPrestigeCalculator;
            if (calculator != null)
            {
                return calculator.RecalculateAndStore(_state, _catalog);
            }
            if (_state.Secondary == null) _state.Secondary = new SecondaryState();
            int prestige = _prestigeCalculator != null
                ? _prestigeCalculator.CalculatePrestige(_state, _catalog)
                : 0;
            _state.Secondary.Prestige = prestige;
            return prestige;
        }

        private void NotifyChanged()
        {
            RecalculatePrestige();
            if (WardrobeChanged != null) WardrobeChanged.Invoke();
        }

        private void EnsureBound()
        {
            if (_state == null || _catalog == null)
            {
                throw new InvalidOperationException(
                    "WardrobeManager is not initialized. Call Initialize(state, catalog) first.");
            }
        }
    }
}
