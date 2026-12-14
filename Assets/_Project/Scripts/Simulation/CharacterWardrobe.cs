using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public static class WardrobeErrorCodes
    {
        public const string OutfitNotFound = "outfit_not_found";
        public const string TitleLocked = "title_locked";
        public const string InsufficientCash = "insufficient_cash";
        public const string AlreadyOwned = "already_owned";
        public const string NotOwned = "not_owned";
        public const string NotEquipped = "not_equipped";
        public const string GenderMismatch = "gender_mismatch";
        public const string InvalidOutfitSlot = "invalid_outfit_slot";
    }

    /// <summary>
    /// Gardırop kurallarinin saf cekirdegi (WardrobeManager MonoBehaviour
    /// bunun ince sarmalayicisidir). Sahiplik PlayerState.OwnedOutfitIds,
    /// giyim EquippedOutfitIds/HairId uzerindendir (ARCH 2.2). Ayni slota
    /// ikinci parca giyilirse onceki cikar; sac ayri HairId ile tutulur ve
    /// Equipped listesine girmez. Satin alma nakdi dusar; prestij hesabini
    /// CharacterPrestigeCalculator yapar (manager her degisiklikte yeniden
    /// hesaplayip Secondary.Prestige'e yazar).
    /// </summary>
    public static class CharacterWardrobe
    {
        public static bool IsOwned(PlayerState player, string outfitId)
        {
            return player != null
                && player.OwnedOutfitIds != null
                && !string.IsNullOrEmpty(outfitId)
                && player.OwnedOutfitIds.Contains(outfitId);
        }

        public static bool IsEquipped(PlayerState player, string outfitId)
        {
            return player != null
                && player.EquippedOutfitIds != null
                && !string.IsNullOrEmpty(outfitId)
                && player.EquippedOutfitIds.Contains(outfitId);
        }

        public static bool IsUnlocked(PlayerState player, OutfitDefinitionData definition)
        {
            if (definition == null) return false;
            if (string.IsNullOrEmpty(definition.RequiredTitleId)) return true;
            return player != null
                && player.TitleIds != null
                && player.TitleIds.Contains(definition.RequiredTitleId);
        }

        /// <summary>
        /// Magaza fiyati. bargain_hunter perki (esya %10 ucuz, MASTER/ARCH 3.7)
        /// burada uygulanir; katalogda Perks listesi yoksa indirim uygulanmaz.
        /// </summary>
        public static int GetEffectivePrice(GameState state, IContentCatalog catalog, OutfitDefinitionData definition)
        {
            if (definition == null) return 0;
            int price = Math.Max(0, definition.Price);
            if (state != null && state.Player != null && catalog != null
                && HasPerkCode(state.Player, catalog, "bargain_hunter"))
            {
                price = (int)Math.Round(price * 0.9f);
            }
            return price;
        }

        public static bool HasPerkCode(PlayerState player, IContentCatalog catalog, string code)
        {
            if (player == null || catalog == null || player.PerkIds == null
                || string.IsNullOrEmpty(code) || catalog.Perks == null)
            {
                return false;
            }
            foreach (PerkDefinitionData perk in catalog.Perks)
            {
                if (perk != null && perk.Code == code && player.PerkIds.Contains(perk.Id))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsAvailableInShop(GameState state, OutfitDefinitionData definition)
        {
            if (state == null || state.Player == null || definition == null) return false;
            if (IsOwned(state.Player, definition.Id)) return false;
            if (!IsGenderAllowed(state.Player, definition)) return false;
            return IsUnlocked(state.Player, definition);
        }

        /// <summary>
        /// Dalga 2 magaza satin alma API'si. Basarida nakit duser ve parca
        /// sahiplenilir; giyme ayri adimdir (TryEquip). Basarisizlikta
        /// hicbir durum degismez, errorCode makine okur sabit doner.
        /// </summary>
        public static bool TryPurchase(GameState state, IContentCatalog catalog, string outfitId, out string errorCode)
        {
            EnsureState(state, catalog);
            errorCode = "";

            OutfitDefinitionData definition;
            if (!catalog.TryGetOutfit(outfitId, out definition) || definition == null)
            {
                errorCode = WardrobeErrorCodes.OutfitNotFound;
                return false;
            }
            if (IsOwned(state.Player, definition.Id))
            {
                errorCode = WardrobeErrorCodes.AlreadyOwned;
                return false;
            }
            if (!IsGenderAllowed(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.GenderMismatch;
                return false;
            }
            if (!IsUnlocked(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.TitleLocked;
                return false;
            }
            int effectivePrice = GetEffectivePrice(state, catalog, definition);
            if (state.Resources.Cash < effectivePrice)
            {
                errorCode = WardrobeErrorCodes.InsufficientCash;
                return false;
            }

            state.Resources.Cash -= effectivePrice;
            EnsureOwnedList(state.Player).Add(definition.Id);
            return true;
        }

        public static bool TryPurchaseAndEquip(GameState state, IContentCatalog catalog, string outfitId, out string errorCode)
        {
            if (!TryPurchase(state, catalog, outfitId, out errorCode)) return false;
            return TryEquip(state, catalog, outfitId, out errorCode);
        }

        public static bool TryEquip(GameState state, IContentCatalog catalog, string outfitId, out string errorCode)
        {
            EnsureState(state, catalog);
            errorCode = "";

            OutfitDefinitionData definition;
            if (!catalog.TryGetOutfit(outfitId, out definition) || definition == null)
            {
                errorCode = WardrobeErrorCodes.OutfitNotFound;
                return false;
            }
            if (definition.Slot == OutfitSlot.Hair)
            {
                return TryEquipHair(state, catalog, outfitId, out errorCode);
            }
            if (!IsOwned(state.Player, definition.Id))
            {
                errorCode = WardrobeErrorCodes.NotOwned;
                return false;
            }
            if (!IsGenderAllowed(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.GenderMismatch;
                return false;
            }
            if (!IsUnlocked(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.TitleLocked;
                return false;
            }

            List<string> equipped = EnsureEquippedList(state.Player);
            if (equipped.Contains(definition.Id)) return true;

            RemoveEquippedInSlot(state.Player, catalog, definition.Slot);
            equipped.Add(definition.Id);
            return true;
        }

        public static bool TryUnequip(GameState state, IContentCatalog catalog, string outfitId, out string errorCode)
        {
            EnsureState(state, catalog);
            errorCode = "";

            OutfitDefinitionData definition;
            if (!catalog.TryGetOutfit(outfitId, out definition) || definition == null)
            {
                errorCode = WardrobeErrorCodes.OutfitNotFound;
                return false;
            }
            if (definition.Slot == OutfitSlot.Hair)
            {
                errorCode = WardrobeErrorCodes.InvalidOutfitSlot;
                return false;
            }
            if (!IsEquipped(state.Player, definition.Id))
            {
                errorCode = WardrobeErrorCodes.NotEquipped;
                return false;
            }
            EnsureEquippedList(state.Player).Remove(definition.Id);
            return true;
        }

        /// <summary>
        /// Sac degisimi: baslangic saclari tum oyunculara aciktir; digerleri
        /// sahiplenilmelidir (saclarin fiyatli seti ileride cikar).
        /// </summary>
        public static bool TryEquipHair(GameState state, IContentCatalog catalog, string hairId, out string errorCode)
        {
            EnsureState(state, catalog);
            errorCode = "";

            OutfitDefinitionData definition;
            if (!catalog.TryGetOutfit(hairId, out definition) || definition == null)
            {
                errorCode = WardrobeErrorCodes.OutfitNotFound;
                return false;
            }
            if (definition.Slot != OutfitSlot.Hair)
            {
                errorCode = WardrobeErrorCodes.InvalidOutfitSlot;
                return false;
            }
            if (!IsGenderAllowed(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.GenderMismatch;
                return false;
            }
            if (!IsUnlocked(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.TitleLocked;
                return false;
            }
            if (!definition.IsStarter && !IsOwned(state.Player, definition.Id))
            {
                errorCode = WardrobeErrorCodes.NotOwned;
                return false;
            }

            state.Player.HairId = definition.Id;
            return true;
        }

        /// <summary>
        /// Odeme/unvan denetimsiz sahiplendirme (baslangic seti, milestone
        /// odulu). Cinsiyet uyumu yine denetlenir.
        /// </summary>
        public static bool GrantOutfit(GameState state, IContentCatalog catalog, string outfitId, out string errorCode)
        {
            EnsureState(state, catalog);
            errorCode = "";

            OutfitDefinitionData definition;
            if (!catalog.TryGetOutfit(outfitId, out definition) || definition == null)
            {
                errorCode = WardrobeErrorCodes.OutfitNotFound;
                return false;
            }
            if (!IsGenderAllowed(state.Player, definition))
            {
                errorCode = WardrobeErrorCodes.GenderMismatch;
                return false;
            }
            List<string> owned = EnsureOwnedList(state.Player);
            if (!owned.Contains(definition.Id))
            {
                owned.Add(definition.Id);
            }
            return true;
        }

        /// <summary>
        /// Cinsiyete uygun baslangic kiyafetlerini sahiplendirir; hicbir
        /// giyilebilir parca giyili degilse ilk baslangic kiyafetini giyer.
        /// Donus: yeni sahiplenilen parca sayisi.
        /// </summary>
        public static int GrantStarterOutfits(GameState state, IContentCatalog catalog)
        {
            EnsureState(state, catalog);

            int granted = 0;
            string firstStarterId = "";
            foreach (OutfitDefinitionData definition in catalog.Outfits)
            {
                if (definition == null) continue;
                if (!definition.IsStarter) continue;
                if (definition.Slot == OutfitSlot.Hair) continue;
                if (!IsGenderAllowed(state.Player, definition)) continue;

                if (firstStarterId.Length == 0) firstStarterId = definition.Id;
                if (!IsOwned(state.Player, definition.Id))
                {
                    EnsureOwnedList(state.Player).Add(definition.Id);
                    granted++;
                }
            }

            if (firstStarterId.Length > 0 && !IsAnyClothingEquipped(state.Player, catalog))
            {
                string error;
                TryEquip(state, catalog, firstStarterId, out error);
            }

            return granted;
        }

        public static List<OutfitDefinitionData> GetAvailableShopOutfits(GameState state, IContentCatalog catalog)
        {
            EnsureState(state, catalog);
            var result = new List<OutfitDefinitionData>();
            foreach (OutfitDefinitionData definition in catalog.Outfits)
            {
                if (definition != null && IsAvailableInShop(state, definition))
                {
                    result.Add(definition);
                }
            }
            return result;
        }

        private static bool IsAnyClothingEquipped(PlayerState player, IContentCatalog catalog)
        {
            if (player.EquippedOutfitIds == null) return false;
            foreach (string equippedId in player.EquippedOutfitIds)
            {
                OutfitDefinitionData definition;
                if (catalog.TryGetOutfit(equippedId, out definition)
                    && definition != null
                    && definition.Slot != OutfitSlot.Hair)
                {
                    return true;
                }
            }
            return false;
        }

        private static void RemoveEquippedInSlot(PlayerState player, IContentCatalog catalog, OutfitSlot slot)
        {
            List<string> equipped = EnsureEquippedList(player);
            for (int i = equipped.Count - 1; i >= 0; i--)
            {
                OutfitDefinitionData definition;
                if (catalog.TryGetOutfit(equipped[i], out definition)
                    && definition != null
                    && definition.Slot == slot)
                {
                    equipped.RemoveAt(i);
                }
            }
        }

        private static bool IsGenderAllowed(PlayerState player, OutfitDefinitionData definition)
        {
            if (definition.Gender == CharacterGender.Any) return true;
            return player.Gender == definition.Gender;
        }

        private static List<string> EnsureOwnedList(PlayerState player)
        {
            if (player.OwnedOutfitIds == null) player.OwnedOutfitIds = new List<string>();
            return player.OwnedOutfitIds;
        }

        private static List<string> EnsureEquippedList(PlayerState player)
        {
            if (player.EquippedOutfitIds == null) player.EquippedOutfitIds = new List<string>();
            return player.EquippedOutfitIds;
        }

        private static void EnsureState(GameState state, IContentCatalog catalog)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            if (state.Player == null) state.Player = new PlayerState();
            if (state.Resources == null) state.Resources = new ResourceState();
            if (state.Secondary == null) state.Secondary = new SecondaryState();
        }
    }
}
