using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Prestij hesabi (D-02, ARCH 6.6): giyili kiyafetlerin PrestigeValue
    /// toplami + kazanilan unvan bonuslari. Bilinmeyen kiyafet/unvan 0 sayilir;
    /// yinelenen Id'ler tek sayilir (bozuk kayda karsi guvenli).
    /// Unvan bonus tablosu sozlesmede DTO olarak yok; varsayilan tablo
    /// CharacterOptionCatalog'dadir, enjeksiyonla degistirilebilir.
    /// </summary>
    public class CharacterPrestigeCalculator : IPrestigeCalculator
    {
        private readonly IReadOnlyDictionary<string, int> _titleBonuses;

        public CharacterPrestigeCalculator()
            : this(null)
        {
        }

        public CharacterPrestigeCalculator(IReadOnlyDictionary<string, int> titleBonuses)
        {
            _titleBonuses = titleBonuses;
        }

        public int CalculatePrestige(GameState state, IContentCatalog catalog)
        {
            if (state == null || state.Player == null) return 0;

            int total = 0;

            if (catalog != null && state.Player.EquippedOutfitIds != null)
            {
                var seen = new HashSet<string>();
                foreach (string outfitId in state.Player.EquippedOutfitIds)
                {
                    if (string.IsNullOrEmpty(outfitId) || !seen.Add(outfitId)) continue;
                    OutfitDefinitionData definition;
                    if (catalog.TryGetOutfit(outfitId, out definition) && definition != null)
                    {
                        total += Math.Max(0, definition.PrestigeValue);
                    }
                }
            }

            if (state.Player.TitleIds != null)
            {
                var seenTitles = new HashSet<string>();
                foreach (string titleId in state.Player.TitleIds)
                {
                    if (string.IsNullOrEmpty(titleId) || !seenTitles.Add(titleId)) continue;
                    total += Math.Max(0, GetTitleBonus(titleId));
                }
            }

            return total;
        }

        public int RecalculateAndStore(GameState state, IContentCatalog catalog)
        {
            if (state == null) return 0;
            if (state.Secondary == null) state.Secondary = new SecondaryState();
            int prestige = CalculatePrestige(state, catalog);
            state.Secondary.Prestige = prestige;
            return prestige;
        }

        private int GetTitleBonus(string titleId)
        {
            if (_titleBonuses != null)
            {
                int value;
                return _titleBonuses.TryGetValue(titleId, out value) ? value : 0;
            }
            return CharacterOptionCatalog.GetTitlePrestige(titleId);
        }
    }
}
