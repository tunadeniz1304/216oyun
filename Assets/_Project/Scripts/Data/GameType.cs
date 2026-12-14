using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// ScriptableObject twin of <see cref="GameDefinitionData"/> (ARCHITECTURE §3.1).
    /// Assets for the four WP3 games live under Assets/_Project/ScriptableObjects/Games/ and are
    /// created from the House Edge/Games/Game Type menu with the values mirrored by
    /// HouseEdge.MiniGames.MiniGameDefaults; this class only carries data and the ToData() snapshot.
    /// Catalog registration (Scripts/Data/ContentCatalog.cs) is WP1's integration step.
    /// </summary>
    [CreateAssetMenu(fileName = "GameType", menuName = "House Edge/Games/Game Type")]
    public class GameType : ScriptableObject
    {
        public string Id = "";
        public GameKind Kind = GameKind.None;
        public string DisplayNameEn = "";
        public int MinTier = 0;
        public int Wave = 1;
        public bool IsStreetGame = false;
        public bool RequiresDealer = false;
        public bool CanBeRigged = false;
        public bool CanPlayerPlay = true;
        public float MinRtp = 0.85f;
        public float MaxRtp = 0.97f;
        public float DefaultRtp = 0.90f;
        public float StreetCheatSuccessChance = 0.72f;
        public float StreetCatchChancePerAttempt = 0.025f;
        public List<RuleVariantData> RuleVariants = new List<RuleVariantData>();
        public List<SlotSymbolData> SlotSymbols = new List<SlotSymbolData>();
        public List<WheelSliceData> WheelSlices = new List<WheelSliceData>();

        /// <summary>Snapshot conversion to the pure DTO (ARCHITECTURE §1.1). Lists are deep-copied.</summary>
        public GameDefinitionData ToData()
        {
            var data = new GameDefinitionData
            {
                Id = Id,
                Kind = Kind,
                DisplayNameEn = DisplayNameEn,
                MinTier = MinTier,
                Wave = Wave,
                IsStreetGame = IsStreetGame,
                RequiresDealer = RequiresDealer,
                CanBeRigged = CanBeRigged,
                CanPlayerPlay = CanPlayerPlay,
                MinRtp = MinRtp,
                MaxRtp = MaxRtp,
                DefaultRtp = DefaultRtp,
                StreetCheatSuccessChance = StreetCheatSuccessChance,
                StreetCatchChancePerAttempt = StreetCatchChancePerAttempt,
                RuleVariants = new List<RuleVariantData>(),
                SlotSymbols = new List<SlotSymbolData>(),
                WheelSlices = new List<WheelSliceData>()
            };

            if (RuleVariants != null)
            {
                foreach (var variant in RuleVariants)
                {
                    if (variant == null) continue;
                    data.RuleVariants.Add(new RuleVariantData
                    {
                        Id = variant.Id,
                        DisplayNameEn = variant.DisplayNameEn,
                        HouseEdge = variant.HouseEdge,
                        PayoutMultiplierOverride = variant.PayoutMultiplierOverride,
                        DealerHitsSoft17 = variant.DealerHitsSoft17
                    });
                }
            }

            if (SlotSymbols != null)
            {
                foreach (var symbol in SlotSymbols)
                {
                    if (symbol == null) continue;
                    data.SlotSymbols.Add(new SlotSymbolData
                    {
                        SymbolId = symbol.SymbolId,
                        Weight = symbol.Weight,
                        PayoutMultiplier = symbol.PayoutMultiplier
                    });
                }
            }

            if (WheelSlices != null)
            {
                foreach (var slice in WheelSlices)
                {
                    if (slice == null) continue;
                    data.WheelSlices.Add(new WheelSliceData
                    {
                        LabelEn = slice.LabelEn,
                        Weight = slice.Weight,
                        PayoutMultiplier = slice.PayoutMultiplier,
                        ColorHex = slice.ColorHex
                    });
                }
            }

            return data;
        }
    }
}
