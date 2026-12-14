using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    /// <summary>
    /// Eşya sprite dosya adı ayrıştırması, tema sprite seçimi ve katalog
    /// bütünlüğü testleri. Unity/SO yüklemeden, dosya adı listesi üzerinden
    /// çalışır: önce diskteki Items klasörünü yukarı yürüyerek bulur
    /// (EditMode'da proje kökü), bulamazsa bu sınıftaki gömülü anlık
    /// görüntü listesini kullanır (dotnet koşusunda yedek).
    /// </summary>
    [TestFixture]
    public class ItemSpriteCatalogTests
    {
        private static readonly string[] EmbeddedItemFileNames =
        {
            "itm_air_conditioner_cheap_a.png",
            "itm_air_conditioner_luxury_a.png",
            "itm_air_conditioner_standard_a.png",
            "itm_bar_counter_cheap_a.png",
            "itm_bar_counter_coffeehouse_a.png",
            "itm_bar_counter_luxury_a.png",
            "itm_bar_counter_neonclub_a.png",
            "itm_bar_counter_palace_a.png",
            "itm_bar_counter_standard_a.png",
            "itm_bar_counter_vegas_a.png",
            "itm_bar_stool_cheap_a.png",
            "itm_bar_stool_luxury_a.png",
            "itm_bar_stool_standard_a.png",
            "itm_blackjack_table_cheap_a.png",
            "itm_blackjack_table_luxury_a.png",
            "itm_blackjack_table_standard_a.png",
            "itm_broken_furniture_a.png",
            "itm_cardboard_boxes_a.png",
            "itm_cash_register_cheap_a.png",
            "itm_cash_register_luxury_a.png",
            "itm_cash_register_standard_a.png",
            "itm_cassette_radio_cheap_a.png",
            "itm_cassette_radio_luxury_a.png",
            "itm_cassette_radio_standard_a.png",
            "itm_chair_cheap_a.png",
            "itm_chair_luxury_a.png",
            "itm_chair_standard_a.png",
            "itm_chandelier_cheap_a.png",
            "itm_chandelier_coffeehouse_a.png",
            "itm_chandelier_luxury_a.png",
            "itm_chandelier_neonclub_a.png",
            "itm_chandelier_palace_a.png",
            "itm_chandelier_standard_a.png",
            "itm_chandelier_vegas_a.png",
            "itm_coat_rack_cheap_a.png",
            "itm_coat_rack_luxury_a.png",
            "itm_coat_rack_standard_a.png",
            "itm_craps_table_cheap_a.png",
            "itm_craps_table_luxury_a.png",
            "itm_craps_table_standard_a.png",
            "itm_crash_arcade_cheap_a.png",
            "itm_crash_arcade_luxury_a.png",
            "itm_crash_arcade_standard_a.png",
            "itm_crt_tv_cheap_a.png",
            "itm_crt_tv_luxury_a.png",
            "itm_crt_tv_standard_a.png",
            "itm_generator_cheap_a.png",
            "itm_generator_luxury_a.png",
            "itm_generator_standard_a.png",
            "itm_hilo_table_cheap_a.png",
            "itm_hilo_table_luxury_a.png",
            "itm_hilo_table_standard_a.png",
            "itm_jukebox_cheap_a.png",
            "itm_jukebox_luxury_a.png",
            "itm_jukebox_standard_a.png",
            "itm_mines_machine_cheap_a.png",
            "itm_mines_machine_luxury_a.png",
            "itm_mines_machine_standard_a.png",
            "itm_neon_sign_cheap_a.png",
            "itm_neon_sign_luxury_a.png",
            "itm_neon_sign_standard_a.png",
            "itm_payphone_cheap_a.png",
            "itm_payphone_luxury_a.png",
            "itm_payphone_standard_a.png",
            "itm_plant_cheap_a.png",
            "itm_plant_coffeehouse_a.png",
            "itm_plant_luxury_a.png",
            "itm_plant_neonclub_a.png",
            "itm_plant_palace_a.png",
            "itm_plant_standard_a.png",
            "itm_plant_vegas_a.png",
            "itm_roulette_table_cheap_a.png",
            "itm_roulette_table_luxury_a.png",
            "itm_roulette_table_standard_a.png",
            "itm_rug_cheap_a.png",
            "itm_rug_coffeehouse_a.png",
            "itm_rug_luxury_a.png",
            "itm_rug_neonclub_a.png",
            "itm_rug_palace_a.png",
            "itm_rug_standard_a.png",
            "itm_rug_vegas_a.png",
            "itm_security_camera_cheap_a.png",
            "itm_security_camera_luxury_a.png",
            "itm_security_camera_standard_a.png",
            "itm_slot_machine_cheap_a.png",
            "itm_slot_machine_luxury_a.png",
            "itm_slot_machine_standard_a.png",
            "itm_sofa_set_cheap_a.png",
            "itm_sofa_set_coffeehouse_a.png",
            "itm_sofa_set_luxury_a.png",
            "itm_sofa_set_neonclub_a.png",
            "itm_sofa_set_palace_a.png",
            "itm_sofa_set_standard_a.png",
            "itm_sofa_set_vegas_a.png",
            "itm_stage_platform_cheap_a.png",
            "itm_stage_platform_luxury_a.png",
            "itm_stage_platform_standard_a.png",
            "itm_steel_safe_cheap_a.png",
            "itm_steel_safe_luxury_a.png",
            "itm_steel_safe_standard_a.png",
            "itm_table_props_sheet_a.png",
            "itm_toilet_sink_cheap_a.png",
            "itm_toilet_sink_luxury_a.png",
            "itm_toilet_sink_standard_a.png",
            "itm_toolbox_a.png",
            "itm_trash_pile_v1_a.png",
            "itm_trash_pile_v2_a.png",
            "itm_video_poker_machine_cheap_a.png",
            "itm_video_poker_machine_luxury_a.png",
            "itm_video_poker_machine_standard_a.png",
            "itm_vip_lounge_table_cheap_a.png",
            "itm_vip_lounge_table_luxury_a.png",
            "itm_vip_lounge_table_standard_a.png",
            "itm_wall_painting_cheap_a.png",
            "itm_wall_painting_coffeehouse_a.png",
            "itm_wall_painting_luxury_a.png",
            "itm_wall_painting_neonclub_a.png",
            "itm_wall_painting_palace_a.png",
            "itm_wall_painting_standard_a.png",
            "itm_wall_painting_vegas_a.png",
            "itm_wheel_of_fortune_cheap_a.png",
            "itm_wheel_of_fortune_luxury_a.png",
            "itm_wheel_of_fortune_standard_a.png"
        };

        // --- Dosya adı ayrıştırma ---

        [Test]
        public void Parse_QualityFile_GivesStemAndQuality()
        {
            ItemSpriteFile file;
            Assert.IsTrue(ItemSpriteFiles.TryParse("itm_slot_machine_luxury_a.png", out file));
            Assert.AreEqual("slot_machine", file.Stem);
            Assert.AreEqual(ItemSpriteVariantKind.Quality, file.VariantKind);
            Assert.AreEqual(ItemQuality.Luxury, file.Quality);
            Assert.AreEqual("itm_slot_machine_luxury_a.png", file.FileName);
        }

        [Test]
        public void Parse_ThemeFile_GivesStemAndTheme()
        {
            ItemSpriteFile file;
            Assert.IsTrue(ItemSpriteFiles.TryParse("itm_rug_vegas_a.png", out file));
            Assert.AreEqual("rug", file.Stem);
            Assert.AreEqual(ItemSpriteVariantKind.Theme, file.VariantKind);
            Assert.AreEqual(ThemeKind.RetroLasVegas, file.Theme);
        }

        [Test]
        public void Parse_AllThemeTokens_RoundTrip()
        {
            ThemeKind[] themes =
            {
                ThemeKind.Coffeehouse, ThemeKind.NeonClub,
                ThemeKind.RetroLasVegas, ThemeKind.PalaceLuxury
            };
            for (int i = 0; i < themes.Length; i++)
            {
                string token = ItemSpriteFiles.ThemeToken(themes[i]);
                Assert.IsFalse(string.IsNullOrEmpty(token));
                ThemeKind parsed;
                Assert.IsTrue(ItemSpriteFiles.TryParseThemeToken(token, out parsed));
                Assert.AreEqual(themes[i], parsed);

                string built = ItemSpriteFiles.FileNameForTheme("plant", themes[i]);
                ItemSpriteFile file;
                Assert.IsTrue(ItemSpriteFiles.TryParse(built, out file));
                Assert.AreEqual("plant", file.Stem);
                Assert.AreEqual(themes[i], file.Theme);
            }
        }

        [Test]
        public void Parse_PlainFile_AndVersionFile()
        {
            ItemSpriteFile plain;
            Assert.IsTrue(ItemSpriteFiles.TryParse("itm_toolbox_a.png", out plain));
            Assert.AreEqual("toolbox", plain.Stem);
            Assert.AreEqual(ItemSpriteVariantKind.Plain, plain.VariantKind);

            ItemSpriteFile versioned;
            Assert.IsTrue(ItemSpriteFiles.TryParse("itm_trash_pile_v2_a.png", out versioned));
            Assert.AreEqual("trash_pile", versioned.Stem);
            Assert.AreEqual(ItemSpriteVariantKind.Version, versioned.VariantKind);
            Assert.AreEqual("v2", versioned.Version);
        }

        [Test]
        public void Parse_RejectsNonItemFiles()
        {
            ItemSpriteFile file;
            Assert.IsFalse(ItemSpriteFiles.TryParse("rom_floor_wood_a.png", out file));
            Assert.IsFalse(ItemSpriteFiles.TryParse("itm_rug_vegas_b.png", out file));
            Assert.IsFalse(ItemSpriteFiles.TryParse("", out file));
            Assert.IsFalse(ItemSpriteFiles.TryParse(null, out file));
        }

        [Test]
        public void Parse_WithDirectoryPath()
        {
            ItemSpriteFile file;
            Assert.IsTrue(ItemSpriteFiles.TryParse(
                "Assets/_Project/Art/Generated/Items/itm_plant_standard_a.png", out file));
            Assert.AreEqual("plant", file.Stem);
            Assert.AreEqual(ItemQuality.Standard, file.Quality);
            Assert.AreEqual("itm_plant_standard_a.png", file.FileName);
        }

        // --- Tema/kalite sprite seçimi (saf çözümleyici) ---

        private static Dictionary<string, List<ItemSpriteFile>> IndexOf(params string[] names)
        {
            return ItemSpriteFiles.BuildIndex(names);
        }

        [Test]
        public void Resolve_ThemeWinsOverQuality()
        {
            var index = IndexOf(
                "itm_rug_standard_a.png", "itm_rug_luxury_a.png", "itm_rug_vegas_a.png");
            string resolved = ItemSpriteFiles.ResolveFileName(
                index, "rug", ItemQuality.Luxury, ThemeKind.RetroLasVegas);
            Assert.AreEqual("itm_rug_vegas_a.png", resolved);
        }

        [Test]
        public void Resolve_MissingThemeFallsBackToQuality()
        {
            var index = IndexOf("itm_rug_standard_a.png", "itm_rug_luxury_a.png");
            string resolved = ItemSpriteFiles.ResolveFileName(
                index, "rug", ItemQuality.Luxury, ThemeKind.NeonClub);
            Assert.AreEqual("itm_rug_luxury_a.png", resolved);
        }

        [Test]
        public void Resolve_MissingQualityFallsBackToStandard()
        {
            var index = IndexOf("itm_plant_standard_a.png", "itm_plant_coffeehouse_a.png");
            string resolved = ItemSpriteFiles.ResolveFileName(
                index, "plant", ItemQuality.Luxury, ThemeKind.None);
            Assert.AreEqual("itm_plant_standard_a.png", resolved);
        }

        [Test]
        public void Resolve_MissingStandardFallsToCheapThenLuxury()
        {
            var cheapOnly = IndexOf("itm_chair_cheap_a.png");
            Assert.AreEqual("itm_chair_cheap_a.png", ItemSpriteFiles.ResolveFileName(
                cheapOnly, "chair", ItemQuality.Standard, ThemeKind.None));

            var luxuryOnly = IndexOf("itm_chair_luxury_a.png");
            Assert.AreEqual("itm_chair_luxury_a.png", ItemSpriteFiles.ResolveFileName(
                luxuryOnly, "chair", ItemQuality.Standard, ThemeKind.None));
        }

        [Test]
        public void Resolve_PlainAndVersionFamilies()
        {
            var plain = IndexOf("itm_toolbox_a.png");
            Assert.AreEqual("itm_toolbox_a.png", ItemSpriteFiles.ResolveFileName(
                plain, "toolbox", ItemQuality.Luxury, ThemeKind.PalaceLuxury));

            var trash = IndexOf("itm_trash_pile_v2_a.png", "itm_trash_pile_v1_a.png");
            Assert.AreEqual("itm_trash_pile_v1_a.png", ItemSpriteFiles.ResolveFileName(
                trash, "trash_pile", ItemQuality.Standard, ThemeKind.None));
        }

        [Test]
        public void Resolve_UnknownStemReturnsNull()
        {
            var index = IndexOf("itm_plant_standard_a.png");
            Assert.IsNull(ItemSpriteFiles.ResolveFileName(
                index, "nonexistent", ItemQuality.Standard, ThemeKind.None));
            Assert.IsNull(ItemSpriteFiles.ResolveStandardFileName(index, "nonexistent"));
        }

        // --- Katalog bütünlüğü (gerçek dosya listesi üzerinden) ---

        [Test]
        public void Catalog_EveryItemResolvesAtLeastStandardSprite()
        {
            var index = ItemSpriteFiles.BuildIndex(LoadItemFileNames());
            var missing = new List<string>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (ItemSpriteFiles.ResolveStandardFileName(index, entry.SpriteStem) == null)
                {
                    missing.Add(entry.Data.Id + " (stem: " + entry.SpriteStem + ")");
                }
            }
            Assert.IsEmpty(missing,
                "Sprite'i cozulemeyen katalog esyalari: " + string.Join(", ", missing));
        }

        [Test]
        public void Catalog_PurchasableItemsHaveExactStandardFile()
        {
            // Satinalinabilir (Category != None) her esyanin standart kalite
            // dosyasi birebir var olmali; prop aileleri (None) plain/version
            // yedegine duser, bu denetimin disindadir.
            var index = ItemSpriteFiles.BuildIndex(LoadItemFileNames());
            var missing = new List<string>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (entry.Data.Category == ItemCategory.None) continue;
                if (!ItemSpriteFiles.HasExactStandardFile(index, entry.SpriteStem))
                {
                    missing.Add(entry.Data.Id);
                }
            }
            Assert.IsEmpty(missing, "Standart dosyasi olmayan esyalar: " + string.Join(", ", missing));
        }

        [Test]
        public void Catalog_NoOrphanSpriteStems()
        {
            var index = ItemSpriteFiles.BuildIndex(LoadItemFileNames());
            var known = new HashSet<string>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                known.Add(entry.SpriteStem);
            }
            var orphans = new List<string>();
            foreach (string stem in index.Keys)
            {
                if (!known.Contains(stem)) orphans.Add(stem);
            }
            orphans.Sort();
            Assert.IsEmpty(orphans,
                "Katalog karsiligi olmayan sprite aileleri: " + string.Join(", ", orphans));
        }

        [Test]
        public void Catalog_ThemeSetItemsHaveAllFourThemeFiles()
        {
            // ART_REQUESTS Batch 2E tema seti: sofa_set (= seat_set), avize,
            // tablo, hali, bitki, bar tezgahi; her biri 4 temayla uretilir.
            var index = ItemSpriteFiles.BuildIndex(LoadItemFileNames());
            string[] stems = { "sofa_set", "chandelier", "wall_painting", "rug", "plant", "bar_counter" };
            for (int s = 0; s < stems.Length; s++)
            {
                for (int t = 0; t < ItemSpriteFiles.AllThemes.Length; t++)
                {
                    string fileName = ItemSpriteFiles.FindExactThemeFileName(
                        index, stems[s], ItemSpriteFiles.AllThemes[t]);
                    Assert.IsNotNull(fileName,
                        "Tema dosyasi yok: " + stems[s] + " / " + ItemSpriteFiles.AllThemes[t]);
                }
            }
        }

        [Test]
        public void CatalogDefaults_UniqueIdsAndStems()
        {
            var ids = new HashSet<string>();
            var stems = new HashSet<string>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                Assert.IsTrue(ids.Add(entry.Data.Id), "Yinelenen Id: " + entry.Data.Id);
                Assert.IsTrue(stems.Add(entry.SpriteStem), "Yinelenen stem: " + entry.SpriteStem);
                Assert.IsFalse(string.IsNullOrEmpty(entry.Data.DisplayNameEn), entry.Data.Id);
                Assert.GreaterOrEqual(entry.Data.WidthCells, 1, entry.Data.Id);
                Assert.GreaterOrEqual(entry.Data.HeightCells, 1, entry.Data.Id);
            }
        }

        [Test]
        public void CatalogValidator_NoErrorsForCatalogDefaults()
        {
            var items = new List<ItemDefinitionData>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                items.Add(entry.Data);
            }
            var snapshot = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                new List<GameDefinitionData>(), items,
                new List<RoomDefinitionData>(), new List<RenovationDefinitionData>(),
                new List<VenueDefinitionData>(), new List<CustomerArchetypeData>(),
                new List<StaffRoleData>(), new List<ThemeDefinitionData>(),
                new List<PerkDefinitionData>(), new List<OutfitDefinitionData>(),
                new List<EventDefinitionData>(), new List<MilestoneDefinitionData>());
            CatalogValidationResult result = ContentCatalogValidator.Validate(snapshot);
            Assert.IsTrue(result.IsValid,
                "Katalog hatalari: " + string.Join(" | ", result.Errors));
        }

        // --- Yerleşim teması: açık tema tanım varsayılanını geçer ---

        [Test]
        public void BuyAndPlace_ExplicitThemeOverridesDefinitionDefault()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState venue = state.Venues[0];
            RoomInstanceState room = venue.Rooms[0];
            room.BlockedCells.Clear();

            // coffee_plant tanimi Coffeehouse temali; 5'i de acik NeonClub
            // temasıyla yerlestirilirse set temasi NeonClub olmali.
            for (int i = 0; i < 5; i++)
            {
                BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(
                    state, venue, room, "coffee_plant", ItemQuality.Standard, i, 0, 0,
                    ThemeKind.NeonClub, catalog);
                Assert.IsTrue(placed.Success, placed.ReasonCode);
            }
            Assert.AreEqual("NeonClub", room.Placements[0].ThemeKindId);

            BuildVenueService.TryCompleteRenovation(state, venue, room, "paint_and_signage", catalog);
            Assert.AreEqual(ThemeKind.NeonClub, room.ActiveTheme);
        }

        // --- Dosya listesi konumu ---

        private static List<string> LoadItemFileNames()
        {
            var starts = new List<string> { Directory.GetCurrentDirectory() };
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrEmpty(baseDir)) starts.Add(baseDir);
            for (int s = 0; s < starts.Count; s++)
            {
                string dir = starts[s];
                for (int depth = 0; depth < 10 && !string.IsNullOrEmpty(dir); depth++)
                {
                    string candidate = Path.Combine(dir, "Assets", "_Project", "Art", "Generated", "Items");
                    if (Directory.Exists(candidate))
                    {
                        string[] found = Directory.GetFiles(candidate, "itm_*.png");
                        if (found.Length > 0)
                        {
                            var names = new List<string>();
                            for (int i = 0; i < found.Length; i++) names.Add(Path.GetFileName(found[i]));
                            return names;
                        }
                    }
                    DirectoryInfo parent = Directory.GetParent(dir);
                    dir = parent != null ? parent.FullName : null;
                }
            }
            return new List<string>(EmbeddedItemFileNames);
        }
    }
}
