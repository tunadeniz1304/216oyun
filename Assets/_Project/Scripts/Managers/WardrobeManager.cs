using System;
using System.Collections.Generic;
using HouseEdge.Core;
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

        /// <summary>
        /// W2b magaza UI'si: kilitli ve sahip olunan parcalar dahil tum
        /// Dalga 2 magaza katalogu (6 parca x 2 varyant, katalog sirasiyla).
        /// Satin alinabilirlik/kilit durumu WardrobeShopQuery ile cozulur.
        /// </summary>
        public List<OutfitDefinitionData> GetShopOutfits()
        {
            EnsureBound();
            return WardrobeShopQuery.GetShopDefinitions(_state, _catalog);
        }

        /// <summary>Panel baglamayi atlamis sahnelerde GameSession'dan tembel tamamla.</summary>
        private void EnsureBoundFromSession()
        {
            if (_state != null && _catalog != null) return;
            GameSession session = GameSession.Instance;
            if (session == null) return;
            if (_state == null) _state = session.State;
            if (_catalog == null) _catalog = session.Catalog;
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
            EnsureBoundFromSession();
            if (_state == null || _catalog == null)
            {
                throw new InvalidOperationException(
                    "WardrobeManager is not initialized. Call Initialize(state, catalog) first.");
            }
        }
    }

    /// <summary>Magaza satirinin panelde gosterimi icin cozulmus durum ozeti (W2b).</summary>
    public sealed class WardrobeShopEntry
    {
        public OutfitDefinitionData Definition;
        public bool IsOwned;
        public bool IsEquipped;
        public bool IsGenderAllowed = true;
        public bool IsTitleUnlocked = true;
        public int EffectivePrice;
        public string LockReason = "";
    }

    /// <summary>
    /// W2b kiyafet magazasi sorgulari (saf, test edilebilir). Satin alma/giyim
    /// kurallari CharacterWardrobe'da; burasi yalnizca katalogun panel
    /// gorunumunu (kilitli/sahip olunan dahil) ve onizleme giyim listesini cozler.
    /// </summary>
    public static class WardrobeShopQuery
    {
        public static List<OutfitDefinitionData> GetShopDefinitions(GameState state, IContentCatalog catalog)
        {
            var result = new List<OutfitDefinitionData>();
            if (state == null || catalog == null || catalog.Outfits == null) return result;
            for (int i = 0; i < catalog.Outfits.Count; i++)
            {
                OutfitDefinitionData definition = catalog.Outfits[i];
                if (definition == null || definition.IsStarter) continue;
                if (definition.Slot == OutfitSlot.Hair) continue;
                if (definition.Wave < 2) continue;
                result.Add(definition);
            }
            return result;
        }

        public static List<WardrobeShopEntry> GetEntries(GameState state, IContentCatalog catalog)
        {
            var result = new List<WardrobeShopEntry>();
            if (state == null || state.Player == null || catalog == null) return result;
            List<OutfitDefinitionData> definitions = GetShopDefinitions(state, catalog);
            for (int i = 0; i < definitions.Count; i++)
            {
                OutfitDefinitionData definition = definitions[i];
                var entry = new WardrobeShopEntry
                {
                    Definition = definition,
                    IsOwned = CharacterWardrobe.IsOwned(state.Player, definition.Id),
                    IsEquipped = CharacterWardrobe.IsEquipped(state.Player, definition.Id),
                    EffectivePrice = CharacterWardrobe.GetEffectivePrice(state, catalog, definition),
                };
                entry.IsGenderAllowed = definition.Gender == CharacterGender.Any
                    || state.Player.Gender == definition.Gender;
                entry.IsTitleUnlocked = CharacterWardrobe.IsUnlocked(state.Player, definition);
                if (!entry.IsGenderAllowed)
                {
                    entry.LockReason = "Cut for the other look.";
                }
                else if (!entry.IsTitleUnlocked)
                {
                    entry.LockReason = "Requires title: " + GetTitleDisplayName(catalog, definition.RequiredTitleId);
                }
                result.Add(entry);
            }
            return result;
        }

        /// <summary>Unvan goruntu adi: odul unvani tasiyan kilometre tasindan, yoksa Id'den turetilir.</summary>
        public static string GetTitleDisplayName(IContentCatalog catalog, string titleId)
        {
            if (string.IsNullOrEmpty(titleId)) return "";
            if (catalog != null && catalog.Milestones != null)
            {
                for (int i = 0; i < catalog.Milestones.Count; i++)
                {
                    MilestoneDefinitionData milestone = catalog.Milestones[i];
                    if (milestone != null && milestone.RewardTitleId == titleId
                        && !string.IsNullOrEmpty(milestone.DisplayNameEn))
                    {
                        return milestone.DisplayNameEn;
                    }
                }
            }
            string id = titleId.StartsWith("title_") ? titleId.Substring("title_".Length) : titleId;
            string[] parts = id.Split('_');
            var builder = new System.Text.StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                if (builder.Length > 0) builder.Append(' ');
                builder.Append(char.ToUpperInvariant(parts[i][0]));
                if (parts[i].Length > 1) builder.Append(parts[i].Substring(1));
            }
            return builder.ToString();
        }

        /// <summary>
        /// Onizleme giyim listesi: gercek giyimden secilen slottakiler cikarilir,
        /// secilen parca (sahiplik/kilit ne olursa olsun urun prova goruntusu)
        /// eklenir. Secim yoksa gercek giyim listesinin kopyasi doner.
        /// </summary>
        public static List<string> BuildPreviewEquippedIds(GameState state, IContentCatalog catalog, string selectedOutfitId)
        {
            var result = new List<string>();
            if (state == null || state.Player == null) return result;
            if (state.Player.EquippedOutfitIds != null) result.AddRange(state.Player.EquippedOutfitIds);
            if (string.IsNullOrEmpty(selectedOutfitId) || catalog == null) return result;

            OutfitDefinitionData selected;
            if (!catalog.TryGetOutfit(selectedOutfitId, out selected) || selected == null) return result;
            for (int i = result.Count - 1; i >= 0; i--)
            {
                OutfitDefinitionData equipped;
                if (catalog.TryGetOutfit(result[i], out equipped) && equipped != null
                    && equipped.Slot == selected.Slot)
                {
                    result.RemoveAt(i);
                }
            }
            result.Add(selected.Id);
            return result;
        }

        /// <summary>Giyili parcalarin prestij toplami (tekrarsiz).</summary>
        public static int GetEquippedPrestige(GameState state, IContentCatalog catalog)
        {
            int total = 0;
            if (state == null || state.Player == null || catalog == null
                || state.Player.EquippedOutfitIds == null)
            {
                return 0;
            }
            var seen = new HashSet<string>();
            for (int i = 0; i < state.Player.EquippedOutfitIds.Count; i++)
            {
                string id = state.Player.EquippedOutfitIds[i];
                if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                OutfitDefinitionData definition;
                if (catalog.TryGetOutfit(id, out definition) && definition != null)
                {
                    total += Math.Max(0, definition.PrestigeValue);
                }
            }
            return total;
        }

        /// <summary>Unvan bonuslarinin toplami (CharacterOptionCatalog tablosu).</summary>
        public static int GetTitlePrestige(GameState state)
        {
            int total = 0;
            if (state == null || state.Player == null || state.Player.TitleIds == null) return 0;
            var seen = new HashSet<string>();
            for (int i = 0; i < state.Player.TitleIds.Count; i++)
            {
                string id = state.Player.TitleIds[i];
                if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                total += Math.Max(0, CharacterOptionCatalog.GetTitlePrestige(id));
            }
            return total;
        }
    }

    /// <summary>
    /// Prestijin simulasyon etkilerinin panel ozeti (MASTER: VIP/balina
    /// davetleri + aday kalitesi). Aday kademesi StaffGenerator.RollSkill'in
    /// 100/300 esiklerinin aynasidir; balina carpani
    /// EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier ile birebir ayni
    /// degeri kullanir (CustomerSpawner balina agirliklarinda uygular).
    /// </summary>
    public static class PrestigeEffects
    {
        public const int CandidateQualityPrestigeBasic = 100;
        public const int CandidateQualityPrestigeStrong = 300;

        public static int GetCandidateQualityTier(int prestige)
        {
            if (prestige >= CandidateQualityPrestigeStrong) return 2;
            if (prestige >= CandidateQualityPrestigeBasic) return 1;
            return 0;
        }

        public static float GetWhaleWeightMultiplier(int prestige)
        {
            return EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(prestige);
        }

        public static string BuildSummary(GameState state)
        {
            int prestige = state != null && state.Secondary != null ? state.Secondary.Prestige : 0;
            string tier = GetCandidateQualityTier(prestige) == 2 ? "strong"
                : GetCandidateQualityTier(prestige) == 1 ? "boosted" : "standard";
            string multiplier = GetWhaleWeightMultiplier(prestige)
                .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return "Candidate quality: " + tier + " (needs " + CandidateQualityPrestigeBasic
                + "+ / " + CandidateQualityPrestigeStrong + "+ prestige)"
                + "\nWhale visits (VIP room): x" + multiplier + " weight";
        }
    }
}
