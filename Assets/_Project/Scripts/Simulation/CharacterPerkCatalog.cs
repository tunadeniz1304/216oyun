using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// MASTER "Yetenek kartlari" bolumundeki 6 ornek perk (ikinci oncelik,
    /// Wave 3). Kodlar ARCH 3.7'deki orneklerle ayni tutulur
    /// (bargain_hunter, police_friend); kullanildiklari hesap noktalarinda
    /// PlayerState.PerkIds icinde Code aranir, merkezi perk servisi yoktur.
    /// </summary>
    public static class CharacterPerkCatalog
    {
        public static List<PerkDefinitionData> CreateExamplePerks()
        {
            return new List<PerkDefinitionData>
            {
                new PerkDefinitionData
                {
                    Id = "perk_bargain_hunter",
                    DisplayNameEn = "Bargain Hunter",
                    DescriptionEn = "Items cost 10% less.",
                    Code = "bargain_hunter",
                    Wave = 3
                },
                new PerkDefinitionData
                {
                    Id = "perk_handyman",
                    DisplayNameEn = "Handyman",
                    DescriptionEn = "Breakdown chance reduced by 30%.",
                    Code = "handyman",
                    Wave = 3
                },
                new PerkDefinitionData
                {
                    Id = "perk_police_friend",
                    DisplayNameEn = "Police Friend",
                    DescriptionEn = "Bribes are 25% more effective.",
                    Code = "police_friend",
                    Wave = 3
                },
                new PerkDefinitionData
                {
                    Id = "perk_daredevil",
                    DisplayNameEn = "Daredevil",
                    DescriptionEn = "Bet limit doubled in mini games.",
                    Code = "daredevil",
                    Wave = 3
                },
                new PerkDefinitionData
                {
                    Id = "perk_sweet_talker",
                    DisplayNameEn = "Sweet Talker",
                    DescriptionEn = "Extra option in angry customer events.",
                    Code = "sweet_talker",
                    Wave = 3
                },
                new PerkDefinitionData
                {
                    Id = "perk_accountant_mind",
                    DisplayNameEn = "Accountant Mind",
                    DescriptionEn = "Next night forecast shown in the night report.",
                    Code = "accountant_mind",
                    Wave = 3
                }
            };
        }

        public static PerkDefinitionData GetByCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            foreach (PerkDefinitionData perk in CreateExamplePerks())
            {
                if (perk.Code == code) return perk;
            }
            return null;
        }
    }
}
