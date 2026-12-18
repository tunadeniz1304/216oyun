using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using TMPro;
using UnityEditor;
using UnityEngine.TextCore.LowLevel;
using UnityEngine;

namespace HouseEdge.Editor
{
    // House Edge/Content/Generate All
    // Varsayilan icerik tablolarindan (MiniGameDefaults, Street oturumlari,
    // MilestoneDefinitions, StaffRoleDefaults, CharacterOptionCatalog,
    // CharacterPerkCatalog, BALANCE.md Bolum 1/2.4/4/5) ScriptableObject
    // asset'leri uretir ve ContentCatalog DTO listelerini bunlarla doldurur.
    // Get-or-create mantigi sayesinde tekrar calistirilabilir (idempotent).
    public static class ContentAssetGenerator
    {
        private const string Root = "Assets/_Project/ScriptableObjects";
        private const string GeneratedArtRoot = "Assets/_Project/Art/Generated";

        [MenuItem("House Edge/Content/Generate All")]
        public static void GenerateAll()
        {
            EventContentImporter.ImportEvents();

            var games = GenerateGames();
            var milestones = GenerateMilestones();
            var staffRoles = GenerateStaffRoles();
            var outfits = GenerateOutfits();
            var perks = GeneratePerks();
            var archetypes = GenerateArchetypes();
            var items = GenerateItems();
            var rooms = GenerateRooms();
            var renovations = GenerateRenovations();
            var venues = GenerateVenues();
            var themes = GenerateThemes();
            var balanceConfig = GenerateBalanceConfig();
            GenerateCharacterAppearance();

            var events = LoadEventCards();
            BindEventSprites(events);

            ContentCatalog catalog = RebuildCatalog(
                balanceConfig, games, items, rooms, renovations, venues,
                archetypes, staffRoles, themes, perks, outfits, events, milestones);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            CatalogValidationResult result = CatalogValidator.Validate(catalog);
            Debug.Log("[ContentAssetGenerator] Tamam: GameType=" + games.Count +
                " Milestone=" + milestones.Count + " StaffRole=" + staffRoles.Count +
                " Outfit=" + outfits.Count + " Perk=" + perks.Count +
                " CustomerArchetype=" + archetypes.Count + " Item=" + items.Count +
                " Room=" + rooms.Count + " Renovation=" + renovations.Count +
                " Venue=" + venues.Count + " Theme=" + themes.Count +
                " EventCard=" + events.Count +
                " | catalog valid=" + (result != null && result.IsValid));
        }

        // Tek BalanceConfig asset'i: Contracts v2 sonrasi BalanceConfigData
        // varsayilanlari BALANCE.md degerleriyle esit (startingCash 200 vb.),
        // bu yuzden asset dogrudan yeni DTO klonuyla doldurulur (WP2 sinifi).
        private static BalanceConfig GenerateBalanceConfig()
        {
            BalanceConfig asset = GetOrCreate<BalanceConfig>("", "BalanceConfig");
            asset.Data = BalanceConfig.Clone(new BalanceConfigData());
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static List<GameType> GenerateGames()
        {
            var list = new List<GameType>();
            AddGame(list, MiniGameDefaults.ForKind(GameKind.HiLo));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Roulette));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Slot));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Blackjack));
            // WP3b Dalga 2 venue oyunlari (MiniGameDefaults artik bunlari da kapsar).
            // REV-06 / BAL18-05: StreetCraps Kind'ini paylasan iki tanim var.
            // Mekan tanimi (craps_table, varsayilan seven_half_refund ~%91,67 RTP)
            // once gelir; TryGetGameByKind(StreetCraps) mekan varsayilanini doner.
            // Sokak tanimi (street_craps) Id ile ayrica kayitlidir ve sokak akisi
            // (StreetGameRules.GetDefaultVariantId) seven_full_refund kullanir.
            AddGame(list, MiniGameDefaults.CrapsTable());
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Wheel));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Crash));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.Mines));
            AddGame(list, MiniGameDefaults.ForKind(GameKind.VideoPoker));
            AddGame(list, StreetCraps());
            AddGame(list, ShellGame());
            AddGame(list, HighCard());
            return list;
        }

        private static GameDefinitionData StreetCraps()
        {
            return new GameDefinitionData
            {
                Id = "street_craps",
                Kind = GameKind.StreetCraps,
                DisplayNameEn = "Street Craps",
                MinTier = 0,
                Wave = 2,
                IsStreetGame = true,
                RequiresDealer = false,
                CanBeRigged = false,
                CanPlayerPlay = true,
                MinRtp = 1f - 1f / 6f,
                MaxRtp = 1f,
                DefaultRtp = 1f,
                StreetCheatSuccessChance = 0.75f,
                StreetCatchChancePerAttempt = 0.030f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = StreetCrapsSession.VariantSevenHouseWins, DisplayNameEn = "Seven loses to the house", HouseEdge = 1f / 6f },
                    new RuleVariantData { Id = StreetCrapsSession.VariantSevenHalfRefund, DisplayNameEn = "Seven refunds half", HouseEdge = 1f / 12f },
                    // D-28: sokak varsayılanı (StreetGameRules) — yedide tam iade, RTP %100.
                    new RuleVariantData { Id = StreetCrapsSession.VariantSevenFullRefund, DisplayNameEn = "Seven refunds the stake", HouseEdge = 0f }
                }
            };
        }

        private static GameDefinitionData ShellGame()
        {
            return new GameDefinitionData
            {
                Id = "shell_game",
                Kind = GameKind.ShellGame,
                DisplayNameEn = "Shell Game",
                MinTier = 0,
                Wave = 2,
                IsStreetGame = true,
                RequiresDealer = false,
                CanBeRigged = false,
                CanPlayerPlay = true,
                MinRtp = 1.05f,
                MaxRtp = 1.05f,
                DefaultRtp = 1.05f,
                StreetCheatSuccessChance = 0.60f,
                StreetCatchChancePerAttempt = 0.065f,
                RuleVariants = new List<RuleVariantData>
                {
                    // D-28: sokak ödemesi 3,15x (RTP %105).
                    new RuleVariantData { Id = "fair", DisplayNameEn = "Street odds (3.15×)", HouseEdge = -0.05f, PayoutMultiplierOverride = ShellGameSession.DefaultStreetMultiplier }
                }
            };
        }

        private static GameDefinitionData HighCard()
        {
            return new GameDefinitionData
            {
                Id = "high_card",
                Kind = GameKind.HighCard,
                DisplayNameEn = "High Card",
                MinTier = 0,
                Wave = 2,
                IsStreetGame = true,
                RequiresDealer = false,
                CanBeRigged = false,
                CanPlayerPlay = true,
                MinRtp = 1f - HighCardSession.DefaultHouseEdge,
                MaxRtp = 1f - HighCardSession.DefaultHouseEdge,
                DefaultRtp = 1f - HighCardSession.DefaultHouseEdge,
                StreetCheatSuccessChance = 0.80f,
                StreetCatchChancePerAttempt = 0.025f,
                RuleVariants = new List<RuleVariantData>
                {
                    new RuleVariantData { Id = "standard", DisplayNameEn = "Standard", HouseEdge = HighCardSession.DefaultHouseEdge }
                }
            };
        }

        private static void AddGame(List<GameType> list, GameDefinitionData data)
        {
            if (data == null) return;
            GameType asset = GetOrCreate<GameType>("Games", data.Id);
            asset.Id = data.Id;
            asset.Kind = data.Kind;
            asset.DisplayNameEn = data.DisplayNameEn;
            asset.MinTier = data.MinTier;
            asset.Wave = data.Wave;
            asset.IsStreetGame = data.IsStreetGame;
            asset.RequiresDealer = data.RequiresDealer;
            asset.CanBeRigged = data.CanBeRigged;
            asset.CanPlayerPlay = data.CanPlayerPlay;
            asset.MinRtp = data.MinRtp;
            asset.MaxRtp = data.MaxRtp;
            asset.DefaultRtp = data.DefaultRtp;
            asset.StreetCheatSuccessChance = data.StreetCheatSuccessChance;
            asset.StreetCatchChancePerAttempt = data.StreetCatchChancePerAttempt;
            asset.RuleVariants = CopyVariants(data.RuleVariants);
            asset.SlotSymbols = CopySymbols(data.SlotSymbols);
            asset.WheelSlices = CopySlices(data.WheelSlices);
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        private static List<RuleVariantData> CopyVariants(List<RuleVariantData> source)
        {
            var copy = new List<RuleVariantData>();
            if (source == null) return copy;
            foreach (RuleVariantData v in source)
            {
                if (v == null) continue;
                copy.Add(new RuleVariantData { Id = v.Id, DisplayNameEn = v.DisplayNameEn, HouseEdge = v.HouseEdge, PayoutMultiplierOverride = v.PayoutMultiplierOverride, DealerHitsSoft17 = v.DealerHitsSoft17 });
            }
            return copy;
        }

        private static List<SlotSymbolData> CopySymbols(List<SlotSymbolData> source)
        {
            var copy = new List<SlotSymbolData>();
            if (source == null) return copy;
            foreach (SlotSymbolData s in source)
            {
                if (s == null) continue;
                copy.Add(new SlotSymbolData { SymbolId = s.SymbolId, Weight = s.Weight, PayoutMultiplier = s.PayoutMultiplier });
            }
            return copy;
        }

        private static List<WheelSliceData> CopySlices(List<WheelSliceData> source)
        {
            var copy = new List<WheelSliceData>();
            if (source == null) return copy;
            foreach (WheelSliceData s in source)
            {
                if (s == null) continue;
                copy.Add(new WheelSliceData { LabelEn = s.LabelEn, Weight = s.Weight, PayoutMultiplier = s.PayoutMultiplier, ColorHex = s.ColorHex });
            }
            return copy;
        }

        private static List<Milestone> GenerateMilestones()
        {
            var list = new List<Milestone>();
            foreach (MilestoneDefinitionData data in MilestoneDefinitions.CreateWave1Milestones())
            {
                Milestone asset = GetOrCreate<Milestone>("Milestones", data.Id);
                asset.CopyFromData(data);
                EditorUtility.SetDirty(asset);
                list.Add(asset);
            }
            return list;
        }

        private static List<StaffRole> GenerateStaffRoles()
        {
            var list = new List<StaffRole>();
            foreach (StaffRoleData data in StaffRoleDefaults.GetAll())
            {
                StaffRole asset = GetOrCreate<StaffRole>("StaffRoles", data.Id);
                asset.ApplyData(data);
                EditorUtility.SetDirty(asset);
                list.Add(asset);
            }
            return list;
        }

        private static List<Outfit> GenerateOutfits()
        {
            var list = new List<Outfit>();
            var all = new List<OutfitDefinitionData>();
            all.AddRange(CharacterOptionCatalog.CreateWave1OutfitDefinitions());
            all.AddRange(CharacterOptionCatalog.CreateWave2ShopOutfitDefinitions());
            foreach (OutfitDefinitionData data in all)
            {
                Outfit asset = GetOrCreate<Outfit>("Outfits", data.Id);
                asset.Id = data.Id;
                asset.DisplayNameEn = data.DisplayNameEn;
                asset.Slot = data.Slot;
                asset.Gender = data.Gender;
                asset.Price = data.Price;
                asset.PrestigeValue = data.PrestigeValue;
                asset.RequiredTitleId = data.RequiredTitleId;
                asset.Wave = data.Wave;
                asset.IsStarter = data.IsStarter;
                Sprite layer = LoadGeneratedSprite(OutfitSpriteFile(data.Id));
                if (layer != null) asset.LayerSprite = layer;
                EditorUtility.SetDirty(asset);
                list.Add(asset);
            }
            return list;
        }

        private static string OutfitSpriteFile(string outfitId)
        {
            switch (outfitId)
            {
                case "hair_m_01": return "chr_player_m_hair_01";
                case "hair_m_02": return "chr_player_m_hair_02";
                case "hair_m_03": return "chr_player_m_hair_03";
                case "hair_m_04": return "chr_player_m_hair_04";
                case "hair_f_01": return "chr_player_f_hair_01";
                case "hair_f_02": return "chr_player_f_hair_02";
                case "hair_f_03": return "chr_player_f_hair_03";
                case "hair_f_04": return "chr_player_f_hair_04";
                case "starter_outfit_m_01": return "chr_player_m_outfit_01";
                case "starter_outfit_m_02": return "chr_player_m_outfit_02";
                case "starter_outfit_f_01": return "chr_player_f_outfit_01";
                case "starter_outfit_f_02": return "chr_player_f_outfit_02";
                case "shop_suit_01": return "wrd_suit_01";
                case "shop_suit_02": return "wrd_suit_02";
                case "shop_leather_jacket_01": return "wrd_leather_jacket_01";
                case "shop_leather_jacket_02": return "wrd_leather_jacket_02";
                case "shop_hat_01": return "wrd_hat_01";
                case "shop_hat_02": return "wrd_hat_02";
                case "shop_glasses_01": return "wrd_glasses_01";
                case "shop_glasses_02": return "wrd_glasses_02";
                case "shop_ring_01": return "wrd_ring_01";
                case "shop_ring_02": return "wrd_ring_02";
                case "shop_watch_01": return "wrd_watch_01";
                case "shop_watch_02": return "wrd_watch_02";
                default: return null;
            }
        }

        private static List<Perk> GeneratePerks()
        {
            var list = new List<Perk>();
            foreach (PerkDefinitionData data in CharacterPerkCatalog.CreateExamplePerks())
            {
                Perk asset = GetOrCreate<Perk>("Perks", data.Id);
                asset.Id = data.Id;
                asset.DisplayNameEn = data.DisplayNameEn;
                asset.DescriptionEn = data.DescriptionEn;
                asset.Code = data.Code;
                asset.Wave = data.Wave;
                EditorUtility.SetDirty(asset);
                list.Add(asset);
            }
            return list;
        }

        // BALANCE.md Bolum 2.4 arsetip tablosu.
        private static List<CustomerArchetype> GenerateArchetypes()
        {
            var list = new List<CustomerArchetype>();
            AddArchetype(list, new CustomerArchetypeData { Id = "local", Kind = CustomerArchetypeKind.LocalRegular, DisplayNameEn = "Local Regular", BudgetMin = 50, BudgetMax = 150, RiskAppetite = 1.0f, HouseEdgeTolerance = 0.08f, SatisfactionSensitivity = 3.5f, Weight = 35, MinTier = 1, SpecialBehaviorCode = "" });
            AddArchetype(list, new CustomerArchetypeData { Id = "tourist", Kind = CustomerArchetypeKind.Tourist, DisplayNameEn = "First-Timer / Tourist", BudgetMin = 100, BudgetMax = 300, RiskAppetite = 1.5f, HouseEdgeTolerance = 0.06f, SatisfactionSensitivity = 5.0f, Weight = 25, MinTier = 1, SpecialBehaviorCode = "" });
            AddArchetype(list, new CustomerArchetypeData { Id = "gambler", Kind = CustomerArchetypeKind.Gambler, DisplayNameEn = "Gambler", BudgetMin = 100, BudgetMax = 400, RiskAppetite = 2.0f, HouseEdgeTolerance = 0.12f, SatisfactionSensitivity = 2.5f, Weight = 40, MinTier = 1, SpecialBehaviorCode = "" });
            AddArchetype(list, new CustomerArchetypeData { Id = "cheater", Kind = CustomerArchetypeKind.Cheat, DisplayNameEn = "Cheat", BudgetMin = 200, BudgetMax = 400, RiskAppetite = 1.0f, HouseEdgeTolerance = 0.08f, SatisfactionSensitivity = 3.0f, Weight = 15, MinTier = 2, SpecialBehaviorCode = "" });
            AddArchetype(list, new CustomerArchetypeData { Id = "plainclothes", Kind = CustomerArchetypeKind.UndercoverCop, DisplayNameEn = "Undercover Cop", BudgetMin = 100, BudgetMax = 200, RiskAppetite = 0.5f, HouseEdgeTolerance = 0.06f, SatisfactionSensitivity = 4.0f, Weight = 5, MinTier = 2, SpecialBehaviorCode = "" });
            AddArchetype(list, new CustomerArchetypeData { Id = "whale", Kind = CustomerArchetypeKind.Whale, DisplayNameEn = "Whale", BudgetMin = 2000, BudgetMax = 6000, RiskAppetite = 1.5f, HouseEdgeTolerance = 0.05f, SatisfactionSensitivity = 6.0f, Weight = 8, MinTier = 2, SpecialBehaviorCode = "vip_room_only" });
            return list;
        }

        private static void AddArchetype(List<CustomerArchetype> list, CustomerArchetypeData data)
        {
            CustomerArchetype asset = GetOrCreate<CustomerArchetype>("CustomerArchetypes", data.Id);
            asset.Id = data.Id;
            asset.Kind = data.Kind;
            asset.DisplayNameEn = data.DisplayNameEn;
            asset.BudgetMin = data.BudgetMin;
            asset.BudgetMax = data.BudgetMax;
            asset.RiskAppetite = data.RiskAppetite;
            asset.HouseEdgeTolerance = data.HouseEdgeTolerance;
            asset.SatisfactionSensitivity = data.SatisfactionSensitivity;
            asset.Weight = data.Weight;
            asset.MinTier = data.MinTier;
            asset.SpecialBehaviorCode = data.SpecialBehaviorCode;
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        // Esya katalog tablosu ItemCatalogDefaults'ta tek kaynaktan gelir
        // (BALANCE.md Bolum 4 + Bolum 4.1 genislemesi); burasi yalniz SO'ya
        // cevirir ve sprite'lari Items klasorundeki gercek dosya adlarindan
        // kurulan indeksle baglar (elle stem listesi tutulmaz).
        private static List<Item> GenerateItems()
        {
            var list = new List<Item>();
            Dictionary<string, List<ItemSpriteFile>> spriteIndex = LoadItemSpriteIndex();
            var knownStems = new HashSet<string>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (entry == null || entry.Data == null) continue;
                knownStems.Add(entry.SpriteStem);
                AddItem(list, entry, spriteIndex);
            }
            foreach (string stem in spriteIndex.Keys)
            {
                if (!knownStems.Contains(stem))
                {
                    Debug.LogWarning("[ContentAssetGenerator] Katalog kaydi olmayan esya sprite ailesi: itm_"
                        + stem + "_* (ItemCatalogDefaults'a ekleyin).");
                }
            }
            return list;
        }

        private static void AddItem(List<Item> list, ItemCatalogEntry entry,
            Dictionary<string, List<ItemSpriteFile>> spriteIndex)
        {
            ItemDefinitionData data = entry.Data;
            Item asset = GetOrCreate<Item>("Items", data.Id);
            asset.Id = data.Id;
            asset.DisplayNameEn = data.DisplayNameEn;
            asset.Category = data.Category;
            asset.GameKind = data.GameKind;
            asset.PriceStandard = data.PriceStandard;
            asset.NightlyUpkeep = data.NightlyUpkeep;
            asset.WidthCells = data.WidthCells;
            asset.HeightCells = data.HeightCells;
            asset.Capacity = data.Capacity;
            asset.Attraction = data.Attraction;
            asset.Comfort = data.Comfort;
            asset.Security = data.Security;
            asset.Concealment = data.Concealment;
            asset.CanBreak = data.CanBreak;
            asset.IsMachine = data.IsMachine;
            asset.RequiresDealer = data.RequiresDealer;
            asset.DurabilityLossPerNight = data.DurabilityLossPerNight;
            if (data.Category == ItemCategory.Game)
            {
                asset.HandleFactor = EconomyBalanceDefaults.HandleFactorFor(data.GameKind);
                asset.HandleCapPerCustomer = EconomyBalanceDefaults.HandleCapPerCustomerFor(data.GameKind);
            }
            else
            {
                asset.HandleFactor = 1.0f;
                asset.HandleCapPerCustomer = 0;
            }
            asset.JackpotAmount = data.JackpotAmount;
            asset.MinTier = data.MinTier;
            asset.Wave = data.Wave;
            asset.Theme = data.Theme;
            asset.SpriteStem = string.IsNullOrEmpty(entry.SpriteStem) ? data.Id : entry.SpriteStem;
            BindItemSprites(asset, spriteIndex);
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        // Items klasorundeki gercek dosya adlarindan stem dizini kurar:
        // AssetDatabase indeksindeki dokular + disk listesi (henuz import
        // edilmemis dosyalar da gorunsun diye birlesim; BuildIndex yineleneni
        // tekler). itm_ olmayanlar (rom_*) ayristiricida elenir.
        private static Dictionary<string, List<ItemSpriteFile>> LoadItemSpriteIndex()
        {
            var names = new List<string>();
            string folder = GeneratedArtRoot + "/Items";
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            if (guids != null)
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path)) names.Add(Path.GetFileName(path));
                }
            }
            string diskFolder = Path.Combine(Application.dataPath, "..", folder);
            if (Directory.Exists(diskFolder))
            {
                foreach (string path in Directory.GetFiles(diskFolder, "*.png"))
                {
                    names.Add(Path.GetFileName(path));
                }
            }
            return ItemSpriteFiles.BuildIndex(names);
        }

        private static void BindItemSprites(Item asset, Dictionary<string, List<ItemSpriteFile>> spriteIndex)
        {
            string stem = asset.SpriteStem;
            Sprite cheap = LoadResolvedItemSprite(spriteIndex, stem, ItemQuality.Cheap);
            if (cheap != null) asset.SpriteCheap = cheap;
            Sprite standard = LoadResolvedItemSprite(spriteIndex, stem, ItemQuality.Standard);
            if (standard != null) asset.SpriteStandard = standard;
            Sprite luxury = LoadResolvedItemSprite(spriteIndex, stem, ItemQuality.Luxury);
            if (luxury != null) asset.SpriteLuxury = luxury;

            // Tema varyantlari her calistirmada yeniden kurulur (idempotent;
            // eski girdi birikmez). Eksik kalite/tema dosyasi oncekinin
            // yerine gecmez: cozumleme standart'a duser, tema yoksa girdi
            // hic eklenmez.
            var themeSprites = new List<ItemThemeSpriteEntry>();
            for (int i = 0; i < ItemSpriteFiles.AllThemes.Length; i++)
            {
                ThemeKind theme = ItemSpriteFiles.AllThemes[i];
                string fileName = ItemSpriteFiles.FindExactThemeFileName(spriteIndex, stem, theme);
                if (fileName == null) continue;
                Sprite sprite = LoadItemSpriteFile(fileName);
                if (sprite == null) continue;
                themeSprites.Add(new ItemThemeSpriteEntry { Theme = theme, Sprite = sprite });
            }
            asset.ThemeSprites = themeSprites;
        }

        private static Sprite LoadResolvedItemSprite(
            Dictionary<string, List<ItemSpriteFile>> spriteIndex, string stem, ItemQuality quality)
        {
            string fileName = ItemSpriteFiles.ResolveFileName(spriteIndex, stem, quality, ThemeKind.None);
            return fileName == null ? null : LoadItemSpriteFile(fileName);
        }

        private static Sprite LoadItemSpriteFile(string fileName)
        {
            string path = GeneratedArtRoot + "/Items/" + fileName;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite LoadItemSprite(string fileNameWithoutExtension)
        {
            string path = GeneratedArtRoot + "/Items/" + fileNameWithoutExtension + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // BALANCE.md Bolum 5 oda tablosu.
        private static List<Room> GenerateRooms()
        {
            var list = new List<Room>();
            // RP-1: cok odali kesit icin kanonik oda boyutlari (VenueLayoutDefaults).
            int w, h;
            VenueLayoutDefaults.CanonicalSize(RoomKind.MainHall, out w, out h);
            AddRoom(list, "main_hall", "Main Hall", RoomKind.MainHall, 0, 0, w, h, 1, 0, 0, 0, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.FrontParavan, out w, out h);
            AddRoom(list, "front_paravan", "Front (Paravan)", RoomKind.FrontParavan, 500, 10, w, h, 1, 0, 0, 0, 5, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.ToiletCloakroom, out w, out h);
            AddRoom(list, "toilet_cloakroom", "Toilet and Cloakroom", RoomKind.ToiletCloakroom, 600, 15, w, h, 1, 0, 4, 0, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.Bar, out w, out h);
            AddRoom(list, "bar", "Bar", RoomKind.Bar, 1200, 25, w, h, 1, 0, 0, 0, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.SlotSalon, out w, out h);
            AddRoom(list, "slot_salon", "Slot Salon", RoomKind.SlotSalon, 2500, 80, w, h, 2, 3, 0, 0, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.CashOffice, out w, out h);
            AddRoom(list, "cash_office", "Cash Office", RoomKind.CashOffice, 2000, 30, w, h, 2, 0, 0, 5, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.HiddenEntrance, out w, out h);
            AddRoom(list, "hidden_entrance", "Hidden Entrance", RoomKind.HiddenEntrance, 1800, 20, w, h, 2, 0, 0, 0, 8, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.VipRoom, out w, out h);
            AddRoom(list, "vip_room", "VIP Room", RoomKind.VipRoom, 6000, 200, w, h, 2, 0, 0, 0, 0, 0);
            VenueLayoutDefaults.CanonicalSize(RoomKind.Stage, out w, out h);
            AddRoom(list, "stage", "Stage", RoomKind.Stage, 4000, 120, w, h, 3, 10, 0, 0, 0, 0);
            return list;
        }

        private static void AddRoom(List<Room> list, string id, string displayNameEn, RoomKind kind,
            int installCost, int rentIncrease, int gridWidth, int gridHeight, int minTier,
            int attractionBonus, int comfortBonus, int securityBonus, int concealmentBonus, int capacityBonus)
        {
            Room asset = GetOrCreate<Room>("Rooms", id);
            asset.Id = id;
            asset.DisplayNameEn = displayNameEn;
            asset.Kind = kind;
            asset.InstallCost = installCost;
            asset.NightlyRentIncrease = rentIncrease;
            asset.GridWidth = gridWidth;
            asset.GridHeight = gridHeight;
            asset.MinTier = minTier;
            asset.Wave = 1;
            asset.AttractionBonus = attractionBonus;
            asset.ComfortBonus = comfortBonus;
            asset.SecurityBonus = securityBonus;
            asset.ConcealmentBonus = concealmentBonus;
            asset.CapacityBonus = capacityBonus;
            BindRoomSprites(asset);
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        // Oda SO'larina rom_* oda karo seti referanslarini baglar (zemin +
        // hasarli/boyali/saglam sol-sag duvar + kapi/pencere/kasa/gizli kapi;
        // basamaga gore t1/t2/t3 varyantlari). Idempotent: dosya yoksa mevcut
        // referans korunur.
        private static void BindRoomSprites(Room asset)
        {
            int tier = RoomTileSet.ClampTier(asset.MinTier);
            Sprite floor = LoadItemSprite(RoomTileSet.FloorFileName(asset.Kind));
            if (floor != null) asset.FloorSprite = floor;

            Sprite leftSolid = LoadItemSprite(RoomTileSet.WallFileName(true, tier, RoomTileSet.StateSolid));
            if (leftSolid != null) asset.WallLeftSprite = leftSolid;
            Sprite leftPainted = LoadItemSprite(RoomTileSet.WallFileName(true, tier, RoomTileSet.StatePainted));
            if (leftPainted != null) asset.WallLeftPaintedSprite = leftPainted;
            Sprite leftDamaged = LoadItemSprite(RoomTileSet.WallFileName(true, tier, RoomTileSet.StateDamaged));
            if (leftDamaged != null) asset.WallLeftDamagedSprite = leftDamaged;

            Sprite rightSolid = LoadItemSprite(RoomTileSet.WallFileName(false, tier, RoomTileSet.StateSolid));
            if (rightSolid != null) asset.WallRightSprite = rightSolid;
            Sprite rightPainted = LoadItemSprite(RoomTileSet.WallFileName(false, tier, RoomTileSet.StatePainted));
            if (rightPainted != null) asset.WallRightPaintedSprite = rightPainted;
            Sprite rightDamaged = LoadItemSprite(RoomTileSet.WallFileName(false, tier, RoomTileSet.StateDamaged));
            if (rightDamaged != null) asset.WallRightDamagedSprite = rightDamaged;

            Sprite door = LoadItemSprite(RoomTileSet.DoorFileName(tier));
            if (door != null) asset.DoorSprite = door;
            Sprite window = LoadItemSprite(RoomTileSet.WindowBoard);
            if (window != null) asset.WindowSprite = window;
            Sprite vault = LoadItemSprite(RoomTileSet.VaultDoor);
            if (vault != null) asset.VaultDoorSprite = vault;
            Sprite secret = LoadItemSprite(RoomTileSet.SecretDoor);
            if (secret != null) asset.SecretDoorSprite = secret;
        }

        // BALANCE.md Bolum 5 tadilat tablosu.
        private static List<Renovation> GenerateRenovations()
        {
            var list = new List<Renovation>();
            AddRenovation(list, "trash_cleanup", "Trash Cleanup", RenovationKind.TrashCleanup, 30, true, false, 0, 0, 0);
            AddRenovation(list, "wall_repair", "Wall Repair", RenovationKind.WallRepair, 300, false, true, 5, 0, 0);
            AddRenovation(list, "flooring", "Flooring", RenovationKind.Flooring, 400, false, true, 0, 4, 0);
            AddRenovation(list, "electrical", "Electrical", RenovationKind.Electrical, 600, false, false, 0, 0, 0);
            AddRenovation(list, "plumbing", "Plumbing", RenovationKind.Plumbing, 500, false, false, 0, 0, 0);
            AddRenovation(list, "paint_and_signage", "Paint and Signage", RenovationKind.PaintAndSignage, 200, false, true, 0, 3, 0);
            return list;
        }

        private static void AddRenovation(List<Renovation> list, string id, string displayNameEn, RenovationKind kind,
            int cost, bool isPerTrashPile, bool isRepeatablePerRoom, int comfortBonus, int attractionBonus, int concealmentBonus)
        {
            Renovation asset = GetOrCreate<Renovation>("Renovations", id);
            asset.Id = id;
            asset.DisplayNameEn = displayNameEn;
            asset.Kind = kind;
            asset.Cost = cost;
            asset.MinTier = 1;
            asset.Wave = 1;
            asset.IsPerTrashPile = isPerTrashPile;
            asset.IsRepeatablePerRoom = isRepeatablePerRoom;
            asset.ComfortBonus = comfortBonus;
            asset.AttractionBonus = attractionBonus;
            asset.ConcealmentBonus = concealmentBonus;
            asset.UnlocksFeatureId = "";
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        // BALANCE.md Bolum 1 basamak/mahalle tablosu (D-07/D-13).
        private static List<Venue> GenerateVenues()
        {
            var list = new List<Venue>();
            AddVenue(list, "venue_tier1_harbor", "Back Room", "Coffeehouse", VenueTier.Tier1, Neighborhood.Harbor,
                1500, 20, 3, 4,
                new List<RoomKind> { RoomKind.MainHall },
                new List<string> { "main_hall", "front_paravan", "toilet_cloakroom", "bar" });
            AddVenue(list, "venue_tier2_market", "Old Depot", "Night Club", VenueTier.Tier2, Neighborhood.Market,
                6000, 90, 6, 2,
                new List<RoomKind> { RoomKind.MainHall, RoomKind.Bar },
                new List<string> { "main_hall", "front_paravan", "toilet_cloakroom", "bar", "slot_salon", "cash_office", "hidden_entrance", "vip_room" });
            AddVenue(list, "venue_tier3_seaside", "Hotel Basement", "Hotel", VenueTier.Tier3, Neighborhood.Seaside,
                15000, 220, 9, 0,
                new List<RoomKind> { RoomKind.MainHall },
                new List<string> { "main_hall", "front_paravan", "toilet_cloakroom", "bar", "slot_salon", "cash_office", "hidden_entrance", "vip_room", "stage" });
            return list;
        }

        private static void AddVenue(List<Venue> list, string id, string displayNameEn, string paravanNameEn,
            VenueTier tier, Neighborhood neighborhood, int purchasePrice, int baseRentPerNight, int maxRooms,
            int initialTrashPileCount, List<RoomKind> initialRoomKinds, List<string> allowedRoomDefinitionIds)
        {
            Venue asset = GetOrCreate<Venue>("Venues", id);
            asset.Id = id;
            asset.DisplayNameEn = displayNameEn;
            asset.ParavanNameEn = paravanNameEn;
            asset.Tier = tier;
            asset.Neighborhood = neighborhood;
            asset.PurchasePrice = purchasePrice;
            asset.BaseRentPerNight = baseRentPerNight;
            asset.MaxRooms = maxRooms;
            asset.InitialRoomKinds = new List<RoomKind>(initialRoomKinds);
            asset.AllowedRoomDefinitionIds = new List<string>(allowedRoomDefinitionIds);
            asset.InitialTrashPileCount = initialTrashPileCount;
            asset.Wave = 1;
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        // MASTER dekor temalari (ARCH 3.7): bonus arsetipler temanin getirdigi
        // musteri tipinden alinir.
        private static List<Theme> GenerateThemes()
        {
            var list = new List<Theme>();
            AddTheme(list, "theme_coffeehouse", ThemeKind.Coffeehouse, "Coffeehouse", 1, CustomerArchetypeKind.LocalRegular, 5);
            AddTheme(list, "theme_neon_club", ThemeKind.NeonClub, "Neon Club", 2, CustomerArchetypeKind.Gambler, 6);
            AddTheme(list, "theme_retro_las_vegas", ThemeKind.RetroLasVegas, "Retro Las Vegas", 2, CustomerArchetypeKind.Tourist, 5);
            AddTheme(list, "theme_palace_luxury", ThemeKind.PalaceLuxury, "Palace Luxury", 3, CustomerArchetypeKind.Whale, 5);
            return list;
        }

        private static void AddTheme(List<Theme> list, string id, ThemeKind kind, string displayNameEn,
            int minTier, CustomerArchetypeKind bonusArchetype, int attractionBonus)
        {
            Theme asset = GetOrCreate<Theme>("Themes", id);
            asset.Id = id;
            asset.Kind = kind;
            asset.DisplayNameEn = displayNameEn;
            asset.RequiredDecorCount = 5;
            asset.AttractionBonus = attractionBonus;
            asset.BonusArchetype = bonusArchetype;
            asset.MinTier = minTier;
            asset.Wave = 2;
            EditorUtility.SetDirty(asset);
            list.Add(asset);
        }

        private static void GenerateCharacterAppearance()
        {
            CharacterAppearanceSet asset = GetOrCreate<CharacterAppearanceSet>("CharacterAppearance", "appearance_set_wave1");
            asset.Id = "appearance_set_wave1";
            Sprite male = LoadGeneratedSprite("chr_player_m_body_base");
            if (male != null) asset.MaleBaseSprite = male;
            Sprite female = LoadGeneratedSprite("chr_player_f_body_base");
            if (female != null) asset.FemaleBaseSprite = female;
            if (asset.FaceSprites == null || asset.FaceSprites.Length != 3)
            {
                asset.FaceSprites = new Sprite[3];
            }
            for (int i = 0; i < 3; i++)
            {
                Sprite face = LoadGeneratedSprite("chr_player_face_0" + (i + 1));
                if (face != null) asset.FaceSprites[i] = face;
            }
            EditorUtility.SetDirty(asset);
        }

        private static Sprite LoadGeneratedSprite(string fileNameWithoutExtension)
        {
            if (string.IsNullOrEmpty(fileNameWithoutExtension)) return null;
            string path = GeneratedArtRoot + "/" + fileNameWithoutExtension + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static List<EventCard> LoadEventCards()
        {
            var list = new List<EventCard>();
            string folder = Root + "/Events";
            string[] guids = AssetDatabase.FindAssets("t:EventCard", new[] { folder });
            if (guids == null) return list;
            var paths = new List<string>();
            foreach (string guid in guids) paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort();
            foreach (string path in paths)
            {
                EventCard card = AssetDatabase.LoadAssetAtPath<EventCard>(path);
                if (card != null) list.Add(card);
            }
            return list;
        }

        // Anlik olay iconKey -> P2 olay ikonu (icon_ai_event_<stem>_a) ve
        // bilinen portraitKey -> chr_*_portrait_* eslemesi (PR #36 notu).
        // Idempotent: dosya bulunamazsa karttaki mevcut referans korunur,
        // ayni referans yeniden atanmazsa dirty de isaretlenmez.
        private static readonly Dictionary<string, string> EventIconStems = new Dictionary<string, string>
        {
            { "wrench_red", "wrench" },
            { "warning_yellow", "roulette" },
            { "power_dark", "power" },
            { "water_drop", "pipe" },
            { "trash_pile", "trash" },
            { "crowd_bubble", "queue" },
            { "bottle", "bottle" },
            { "fist", "glove" },
            { "eye", "eye" },
            { "badge", "badge" },
            { "star", "vipstar" },
            { "jackpot_burst", "trophy" },
            { "alarm", "alarm" }
        };

        private static readonly Dictionary<string, string> EventPortraitFiles = new Dictionary<string, string>
        {
            { "commissioner_haydar", "chr_commissioner_haydar_portrait_neutral" },
            { "hasan_amca", "chr_hasan_amca_portrait_gentle" },
            { "kara_necmi", "chr_kara_necmi_portrait_neutral" },
            { "tefeci_riza", "chr_tefeci_riza_portrait_friendly" }
        };

        private static void BindEventSprites(List<EventCard> events)
        {
            if (events == null) return;
            foreach (EventCard card in events)
            {
                if (card == null) continue;
                string stem;
                if (!string.IsNullOrEmpty(card.IconId) && EventIconStems.TryGetValue(card.IconId, out stem))
                {
                    Sprite icon = LoadGeneratedSprite("icon_ai_event_" + stem + "_a");
                    if (icon != null && card.IconSprite != icon)
                    {
                        card.IconSprite = icon;
                        EditorUtility.SetDirty(card);
                    }
                }
                string portraitFile;
                if (!string.IsNullOrEmpty(card.PortraitId) && EventPortraitFiles.TryGetValue(card.PortraitId, out portraitFile))
                {
                    Sprite portrait = LoadGeneratedSprite(portraitFile);
                    if (portrait != null && card.PortraitSprite != portrait)
                    {
                        card.PortraitSprite = portrait;
                        EditorUtility.SetDirty(card);
                    }
                }
            }
        }

        private static ContentCatalog RebuildCatalog(
            BalanceConfig balanceConfig,
            List<GameType> games, List<Item> items, List<Room> rooms,
            List<Renovation> renovations, List<Venue> venues,
            List<CustomerArchetype> archetypes, List<StaffRole> staffRoles,
            List<Theme> themes, List<Perk> perks, List<Outfit> outfits,
            List<EventCard> events, List<Milestone> milestones)
        {
            ContentCatalog catalog = GetOrCreate<ContentCatalog>("", "ContentCatalog");
            ClearCatalogLists(catalog);
            catalog.SetBalance(balanceConfig != null ? balanceConfig.ToData() : new BalanceConfigData());
            foreach (GameType so in games) catalog.AddDefinition(so.ToData());
            foreach (Item so in items) catalog.AddDefinition(so.ToData());
            foreach (Room so in rooms) catalog.AddDefinition(so.ToData());
            foreach (Renovation so in renovations) catalog.AddDefinition(so.ToData());
            foreach (Venue so in venues) catalog.AddDefinition(so.ToData());
            foreach (CustomerArchetype so in archetypes) catalog.AddDefinition(so.ToData());
            foreach (StaffRole so in staffRoles) catalog.AddDefinition(so.ToData());
            foreach (Theme so in themes) catalog.AddDefinition(so.ToData());
            foreach (Perk so in perks) catalog.AddDefinition(so.ToData());
            foreach (Outfit so in outfits) catalog.AddDefinition(so.ToData());
            foreach (EventCard so in events) catalog.AddDefinition(so.ToData());
            foreach (Milestone so in milestones) catalog.AddDefinition(so.ToData());
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static void ClearCatalogLists(ContentCatalog catalog)
        {
            Type type = typeof(ContentCatalog);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            SetField(type, flags, catalog, "games", new List<GameDefinitionData>());
            SetField(type, flags, catalog, "items", new List<ItemDefinitionData>());
            SetField(type, flags, catalog, "rooms", new List<RoomDefinitionData>());
            SetField(type, flags, catalog, "renovations", new List<RenovationDefinitionData>());
            SetField(type, flags, catalog, "venues", new List<VenueDefinitionData>());
            SetField(type, flags, catalog, "archetypes", new List<CustomerArchetypeData>());
            SetField(type, flags, catalog, "staffRoles", new List<StaffRoleData>());
            SetField(type, flags, catalog, "themes", new List<ThemeDefinitionData>());
            SetField(type, flags, catalog, "perks", new List<PerkDefinitionData>());
            SetField(type, flags, catalog, "outfits", new List<OutfitDefinitionData>());
            SetField(type, flags, catalog, "eventCards", new List<EventDefinitionData>());
            SetField(type, flags, catalog, "milestones", new List<MilestoneDefinitionData>());
        }

        private static void SetField(Type type, BindingFlags flags, object target, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, flags);
            if (field != null) field.SetValue(target, value);
        }

        private static T GetOrCreate<T>(string subFolder, string assetName) where T : ScriptableObject
        {
            string folder = string.IsNullOrEmpty(subFolder) ? Root : Root + "/" + subFolder;
            EnsureFolder(folder);
            string path = folder + "/" + assetName + ".asset";
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string folderAssetPath)
        {
            if (AssetDatabase.IsValidFolder(folderAssetPath)) return;
            string[] parts = folderAssetPath.Split('/');
            string current = "";
            for (int i = 0; i < parts.Length; i++)
            {
                current = i == 0 ? parts[i] : current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(current))
                {
                    string parent = i == 0 ? "" : string.Join("/", parts, 0, i);
                    AssetDatabase.CreateFolder(parent, parts[i]);
                }
            }
        }

        // Ithal edilen 2D/ses asset'lerinin Unity import ayarlarini klasor
        // kurallariyla uygular (kart/UI/ikon: Sprite 2D, tam dikdortgen,
        // Bilinear; SFX: Decompress On Load; ambiyans: Streaming).
        [MenuItem("House Edge/Content/Configure Import Settings")]
        public static void ConfigureImportSettings()
        {
            int sprites = ConfigureSpriteFolder("Assets/_Project/Art/Cards", 128);
            sprites += ConfigureSpriteFolder("Assets/_Project/Art/UI", 100);
            sprites += ConfigureSpriteFolder("Assets/_Project/Art/Icons", 100);
            sprites += ConfigureSpriteFolder(GeneratedArtRoot, 100);
            int sfx = ConfigureAudioFolder("Assets/_Project/Audio/SFX", AudioClipLoadType.DecompressOnLoad);
            int ambience = ConfigureAudioFolder("Assets/_Project/Audio/Ambience", AudioClipLoadType.Streaming);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ContentAssetGenerator] Import ayarlari: sprite=" + sprites + " sfx=" + sfx + " ambience=" + ambience);
        }

        private static int ConfigureSpriteFolder(string folder, int pixelsPerUnit)
        {
            if (!Directory.Exists(Path.Combine(Application.dataPath, "..", folder))) return 0;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.filterMode = FilterMode.Bilinear;
                // FIX-15: kart sprite'ları 256x360 net vektör; mipmap kapalı.
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.alphaIsTransparency = true;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                count++;
            }
            return count;
        }

        private static int ConfigureAudioFolder(string folder, AudioClipLoadType loadType)
        {
            if (!Directory.Exists(Path.Combine(Application.dataPath, "..", folder))) return 0;
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = loadType;
                importer.defaultSampleSettings = settings;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
                count++;
            }
            return count;
        }

        // Art/Fonts altindaki her TTF icin TextMeshPro SDF font asset'i uretir
        // (Latin + Latin-1 karakter seti, dinamik atlas).
        // TMP Settings / shader'lari olmadan CreateFontAsset NRE verir.
        // Essentials paketi (settings + shader'lar + varsayilan font) henuz
        // projede degilse etkilesimsiz import edilir.
        private static void EnsureTmpSettings()
        {
            if (Shader.Find("TextMeshPro/Mobile/Distance Field") != null) return;
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string[] packageDirs = Directory.GetDirectories(
                Path.Combine(projectRoot, "Library", "PackageCache"), "com.unity.ugui@*");
            foreach (string dir in packageDirs)
            {
                string packagePath = Path.Combine(dir, "Package Resources", "TMP Essential Resources.unitypackage");
                if (File.Exists(packagePath))
                {
                    UnityEditor.AssetPackage.Package.Import(packagePath, false);
                    break;
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("House Edge/Content/Create Font Assets")]
        public static void CreateFontAssets()
        {
            EnsureTmpSettings();
            string folder = "Assets/_Project/Art/Fonts";
            if (!Directory.Exists(Path.Combine(Application.dataPath, "..", folder)))
            {
                Debug.LogError("[ContentAssetGenerator] Font klasoru yok: " + folder);
                return;
            }

            var characters = new StringBuilder();
            for (int c = 32; c <= 255; c++) characters.Append((char)c);
            string characterSet = characters.ToString();

            int created = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { folder }))
            {
                string fontPath = AssetDatabase.GUIDToAssetPath(fontPathFromGuid(guid));
                Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
                if (font == null) continue;
                string assetPath = folder + "/" + font.name + " SDF.asset";
                TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
                if (fontAsset == null)
                {
                    fontAsset = TMP_FontAsset.CreateFontAsset(
                        font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                        AtlasPopulationMode.Dynamic, true);
                    if (fontAsset == null)
                    {
                        Debug.LogError("[ContentAssetGenerator] SDF uretilemedi: " + fontPath);
                        continue;
                    }
                    AssetDatabase.CreateAsset(fontAsset, assetPath);
                    created++;
                }
                fontAsset.TryAddCharacters(characterSet);
                // Atlas dokusu + materyal sub-asset olarak gomulmezse listener
                // kayda gecmez ve runtime'da "Font Atlas Texture is missing"
                // uyarisiyla hicbir metin cizilmez (TMP Font Asset Creator da
                // ayni AddObjectToAsset adimlarini yapar).
                if (fontAsset.atlasTextures != null)
                {
                    for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                    {
                        Texture2D atlas = fontAsset.atlasTextures[i];
                        if (atlas != null && AssetDatabase.GetAssetPath(atlas) != assetPath)
                        {
                            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                        }
                    }
                }
                if (fontAsset.material != null && AssetDatabase.GetAssetPath(fontAsset.material) != assetPath)
                {
                    AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                }
                EditorUtility.SetDirty(fontAsset);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ContentAssetGenerator] Font asset'leri tamam, yeni=" + created);
        }

        private static string fontPathFromGuid(string guid)
        {
            return guid;
        }
    }
}
