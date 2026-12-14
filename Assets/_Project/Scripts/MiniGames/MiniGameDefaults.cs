using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Built-in default <see cref="GameDefinitionData"/> rows for the four WP3 games.
    /// These mirror the intended GameType ScriptableObject asset values (see Data/GameType.cs);
    /// sessions/factories fall back to them when a definition is null or a table is empty, so the games
    /// stay playable before the SO assets are created in the editor. Values follow MASTER.md ranges and
    /// ARCHITECTURE §3.1/§5.3; final balance numbers belong to docs/BALANCE.md + the SO assets.
    /// </summary>
    public static class MiniGameDefaults
    {
        /// <summary>Returns a fresh default definition for a kind, or null for unsupported kinds.</summary>
        public static GameDefinitionData ForKind(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return HiLo();
                case GameKind.Roulette: return Roulette();
                case GameKind.Slot: return Slot();
                case GameKind.Blackjack: return Blackjack();
                default: return null;
            }
        }

        public static GameDefinitionData HiLo()
        {
            return new GameDefinitionData
            {
                Id = "hi_lo",
                Kind = GameKind.HiLo,
                DisplayNameEn = "Hi-Lo",
                MinTier = 1,
                Wave = 1,
                IsStreetGame = true,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // No slider: RTP is the per-guess rule-variant RTP (tie_house = 0.95).
                MinRtp = 0f,
                MaxRtp = 1f,
                DefaultRtp = 0.95f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.HiLoTieHouse, DisplayNameEn = "Tie loses to the house", HouseEdge = 0.05f },
                    new RuleVariantData { Id = MiniGameVariantIds.HiLoTiePush, DisplayNameEn = "Tie refunds the stake", HouseEdge = 0f }
                }
            };
        }

        public static GameDefinitionData Roulette()
        {
            return new GameDefinitionData
            {
                Id = "roulette",
                Kind = GameKind.Roulette,
                DisplayNameEn = "Roulette",
                MinTier = 1,
                Wave = 1,
                IsStreetGame = false,
                RequiresDealer = true,
                CanBeRigged = true,
                CanPlayerPlay = true,
                MinRtp = 36f / 38f,
                MaxRtp = 36f / 37f,
                DefaultRtp = 36f / 37f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.RouletteEuropean, DisplayNameEn = "European (single zero)", HouseEdge = 1f / 37f },
                    new RuleVariantData { Id = MiniGameVariantIds.RouletteAmerican, DisplayNameEn = "American (double zero)", HouseEdge = 2f / 38f }
                }
            };
        }

        public static GameDefinitionData Slot()
        {
            return new GameDefinitionData
            {
                Id = "slot",
                Kind = GameKind.Slot,
                DisplayNameEn = "Slot Machine",
                MinTier = 1,
                Wave = 1,
                IsStreetGame = false,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // WP3 task brief: slider 85%-97% (MASTER table says 85%-95%; see PR open issues).
                MinRtp = 0.85f,
                MaxRtp = 0.97f,
                DefaultRtp = 0.93f,
                RuleVariants = new List<RuleVariantData>(),
                // Weights sum to 100. PayoutMultiplier is the GROSS return (stake included) for three of a kind.
                // Base RTP of this table = sum((w/100)^3 * payout) = 0.934797... The slider scales payouts
                // by targetRtp / baseRtp so the theoretical RTP equals the slider value exactly (SlotMath).
                SlotSymbols = new List<SlotSymbolData>
                {
                    new SlotSymbolData { SymbolId = "cherry", Weight = 26, PayoutMultiplier = 13f },
                    new SlotSymbolData { SymbolId = "lemon", Weight = 24, PayoutMultiplier = 16f },
                    new SlotSymbolData { SymbolId = "orange", Weight = 20, PayoutMultiplier = 24f },
                    new SlotSymbolData { SymbolId = "bell", Weight = 15, PayoutMultiplier = 45f },
                    new SlotSymbolData { SymbolId = "bar", Weight = 10, PayoutMultiplier = 110f },
                    new SlotSymbolData { SymbolId = "seven", Weight = 5, PayoutMultiplier = 250f }
                }
            };
        }

        public static GameDefinitionData Blackjack()
        {
            return new GameDefinitionData
            {
                Id = "blackjack",
                Kind = GameKind.Blackjack,
                DisplayNameEn = "Blackjack",
                MinTier = 1,
                Wave = 1,
                IsStreetGame = false,
                RequiresDealer = true,
                CanBeRigged = true,
                CanPlayerPlay = true,
                MinRtp = 0.976f,
                MaxRtp = 0.991f,
                DefaultRtp = BlackjackMath.ExpectedRtp32StandSoft17,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.Blackjack32, DisplayNameEn = "Blackjack pays 3:2", HouseEdge = 1f - BlackjackMath.ExpectedRtp32StandSoft17 },
                    new RuleVariantData { Id = MiniGameVariantIds.Blackjack65, DisplayNameEn = "Blackjack pays 6:5", HouseEdge = 1f - BlackjackMath.ExpectedRtp65StandSoft17 }
                }
            };
        }
    }
}
