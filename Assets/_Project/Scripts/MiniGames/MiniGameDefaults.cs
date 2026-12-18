using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Built-in default <see cref="GameDefinitionData"/> rows for the WP3 wave-1 games plus the
    /// wave-2 venue games (craps table, wheel, crash, mines, video poker).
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
                case GameKind.StreetCraps: return CrapsTable();
                case GameKind.Wheel: return Wheel();
                case GameKind.Crash: return Crash();
                case GameKind.Mines: return Mines();
                case GameKind.VideoPoker: return VideoPoker();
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
                StreetCatchChancePerAttempt = 0.04f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.HiLoTieHouse, DisplayNameEn = "Tie loses to the house", HouseEdge = 0.05f },
                    new RuleVariantData { Id = MiniGameVariantIds.HiLoTiePush, DisplayNameEn = "Tie refunds the stake", HouseEdge = 0f },
                    // D-28 + BAL18-01: yalnız sokak oturumu bu varyantı seçer (StreetGameRules);
                    // 2 adım tavanı + adım kenarı 1 - sqrt(1,05) ≈ -0,0247 (2 adımda RTP %105).
                    new RuleVariantData { Id = MiniGameVariantIds.HiLoStreetStandard, DisplayNameEn = "Street table — regulars' odds", HouseEdge = HiLoMath.StreetStandardStepHouseEdge }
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
                // Slider range 85%-97% per DECISIONS D-09 band (BALANCE §10.3 presets are the
                // 85/90/95 weight sets; MASTER/ARCHITECTURE slot range is 85%-95%).
                MinRtp = 0.85f,
                MaxRtp = 0.97f,
                DefaultRtp = 0.90f,
                RuleVariants = new List<RuleVariantData>(),
                // BALANCE §10.3 default (%90) preset: weights sum to 100, payouts are gross returns.
                // Base RTP of this table = sum((w/100)^3 * payout) = 0.899978 (BALANCE %90.00).
                // The slider scales payouts by targetRtp / baseRtp so the theoretical RTP equals
                // the slider value exactly (SlotMath); BALANCE's discrete weight-preset mechanism
                // is not represented in GameDefinitionData, so payout scaling is kept (see SlotMath).
                SlotSymbols = new List<SlotSymbolData>
                {
                    new SlotSymbolData { SymbolId = "cherry", Weight = 30, PayoutMultiplier = 8f },
                    new SlotSymbolData { SymbolId = "lemon", Weight = 29, PayoutMultiplier = 12f },
                    new SlotSymbolData { SymbolId = "bell", Weight = 19, PayoutMultiplier = 20f },
                    new SlotSymbolData { SymbolId = "bar", Weight = 17, PayoutMultiplier = 50f },
                    new SlotSymbolData { SymbolId = "seven", Weight = 4, PayoutMultiplier = 120f },
                    new SlotSymbolData { SymbolId = "diamond", Weight = 1, PayoutMultiplier = 800f }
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
                // BAL18-05: mekân varsayılanı BALANCE §10.8 ile 6:5'tir (~%2,17 ev
                // avantajı); 3:2 dürüst masa varyantı açık seçim olarak ikinci sırada kalır.
                DefaultRtp = BlackjackMath.ExpectedRtp65StandSoft17,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.Blackjack65, DisplayNameEn = "Blackjack pays 6:5", HouseEdge = 1f - BlackjackMath.ExpectedRtp65StandSoft17 },
                    new RuleVariantData { Id = MiniGameVariantIds.Blackjack32, DisplayNameEn = "Blackjack pays 3:2", HouseEdge = 1f - BlackjackMath.ExpectedRtp32StandSoft17 }
                }
            };
        }

        public static GameDefinitionData CrapsTable()
        {
            return new GameDefinitionData
            {
                Id = "craps_table",
                Kind = GameKind.StreetCraps,
                DisplayNameEn = "Barbut Table",
                MinTier = 1,
                Wave = 2,
                IsStreetGame = false,
                RequiresDealer = true,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // BALANCE §10.2: venue default is the half-refund table (RTP 11/12); see CrapsMath.
                MinRtp = 5f / 6f,
                MaxRtp = 11f / 12f,
                DefaultRtp = 11f / 12f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.CrapsSevenHalfRefund, DisplayNameEn = "Seven refunds half the stake", HouseEdge = 1f / 12f },
                    new RuleVariantData { Id = MiniGameVariantIds.CrapsSevenHouseWins, DisplayNameEn = "Seven loses to the house", HouseEdge = 1f / 6f }
                }
            };
        }

        public static GameDefinitionData Wheel()
        {
            return new GameDefinitionData
            {
                Id = "wheel_of_fortune",
                Kind = GameKind.Wheel,
                DisplayNameEn = "Prize Wheel",
                MinTier = 1,
                Wave = 2,
                IsStreetGame = false,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // BALANCE §10.4 presets: RTP 85 and RTP 90 (default). The slice table below is the 90 preset.
                MinRtp = WheelMath.PresetRtp85,
                MaxRtp = WheelMath.PresetRtp90,
                DefaultRtp = WheelMath.PresetRtp90,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.WheelRtp90, DisplayNameEn = "Wheel RTP 90%", HouseEdge = 0.10f },
                    new RuleVariantData { Id = MiniGameVariantIds.WheelRtp85, DisplayNameEn = "Wheel RTP 85%", HouseEdge = 0.15f }
                },
                WheelSlices = WheelMath.PresetSlices(WheelMath.PresetRtp90)
            };
        }

        public static GameDefinitionData Crash()
        {
            return new GameDefinitionData
            {
                Id = "crash",
                Kind = GameKind.Crash,
                DisplayNameEn = "Crash (Rocket)",
                MinTier = 2,
                Wave = 2,
                IsStreetGame = false,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // BALANCE §10.5: slider 0.92 / 0.95 (default) / 0.97.
                MinRtp = CrashMath.HardMinRtp,
                MaxRtp = CrashMath.HardMaxRtp,
                DefaultRtp = CrashMath.HardDefaultRtp,
                RuleVariants = new List<RuleVariantData>()
            };
        }

        public static GameDefinitionData Mines()
        {
            return new GameDefinitionData
            {
                Id = "mines",
                Kind = GameKind.Mines,
                DisplayNameEn = "Mines",
                MinTier = 2,
                Wave = 2,
                IsStreetGame = false,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // BALANCE §10.6: slider 0.92-0.97 (default 0.95); variant ids pick the mine count.
                MinRtp = CrashMath.HardMinRtp,
                MaxRtp = CrashMath.HardMaxRtp,
                DefaultRtp = CrashMath.HardDefaultRtp,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.Mines5, DisplayNameEn = "5 mines", HouseEdge = 0.05f },
                    new RuleVariantData { Id = MiniGameVariantIds.Mines3, DisplayNameEn = "3 mines (low risk)", HouseEdge = 0.05f },
                    new RuleVariantData { Id = MiniGameVariantIds.Mines10, DisplayNameEn = "10 mines (high risk)", HouseEdge = 0.05f }
                }
            };
        }

        public static GameDefinitionData VideoPoker()
        {
            return new GameDefinitionData
            {
                Id = "video_poker",
                Kind = GameKind.VideoPoker,
                DisplayNameEn = "Video Poker (Jacks or Better)",
                MinTier = 3,
                Wave = 2,
                IsStreetGame = false,
                RequiresDealer = false,
                CanBeRigged = true,
                CanPlayerPlay = true,
                // BALANCE §10.9: venue default table is 6/5 (RTP 0.9451 with the 800 royal).
                MinRtp = VideoPokerMath.ExpectedRtp65,
                MaxRtp = VideoPokerMath.ExpectedRtp96,
                DefaultRtp = VideoPokerMath.ExpectedRtp65,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = MiniGameVariantIds.VideoPoker65, DisplayNameEn = "6/5 (Full House 6, Flush 5)", HouseEdge = 1f - VideoPokerMath.ExpectedRtp65 },
                    new RuleVariantData { Id = MiniGameVariantIds.VideoPoker96, DisplayNameEn = "9/6 (Full House 9, Flush 6)", HouseEdge = 1f - VideoPokerMath.ExpectedRtp96 },
                    new RuleVariantData { Id = MiniGameVariantIds.VideoPoker85, DisplayNameEn = "8/5 (Full House 8, Flush 5)", HouseEdge = 1f - VideoPokerMath.ExpectedRtp85 }
                }
            };
        }
    }
}
