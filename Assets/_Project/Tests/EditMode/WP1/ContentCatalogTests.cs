using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using NUnit.Framework;

namespace HouseEdge.Tests.WP1
{
    public class ContentCatalogTests
    {
        private static ContentCatalogSnapshot CreateCatalog()
        {
            return new ContentCatalogSnapshot(
                new BalanceConfigData(),
                new List<GameDefinitionData>
                {
                    new GameDefinitionData { Id = "hi_lo", Kind = GameKind.HiLo, DisplayNameEn = "Hi-Lo", MinRtp = 0.85f, DefaultRtp = 0.95f, MaxRtp = 0.97f }
                },
                new List<ItemDefinitionData>
                {
                    new ItemDefinitionData { Id = "hilo_table", DisplayNameEn = "Hi-Lo Table", PriceStandard = 400, WidthCells = 2, HeightCells = 1, Capacity = 4 }
                },
                new List<RoomDefinitionData>
                {
                    new RoomDefinitionData { Id = "main_hall", DisplayNameEn = "Main Hall", Kind = RoomKind.MainHall, GridWidth = 6, GridHeight = 4 }
                },
                new List<RenovationDefinitionData>
                {
                    new RenovationDefinitionData { Id = "electrical", DisplayNameEn = "Electrical", Kind = RenovationKind.Electrical, Cost = 600 }
                },
                new List<VenueDefinitionData>
                {
                    new VenueDefinitionData { Id = "harbor_tier1", DisplayNameEn = "Harbor Tier 1", Tier = VenueTier.Tier1, PurchasePrice = 1500 }
                },
                new List<CustomerArchetypeData>
                {
                    new CustomerArchetypeData { Id = "gambler", Kind = CustomerArchetypeKind.Gambler, DisplayNameEn = "Gambler", BudgetMin = 100, BudgetMax = 400, Weight = 10 }
                },
                new List<StaffRoleData>
                {
                    new StaffRoleData { Id = "dealer", Kind = StaffRoleKind.Dealer, DisplayNameEn = "Dealer", WageMin = 30, WageMax = 80 }
                },
                new List<ThemeDefinitionData>
                {
                    new ThemeDefinitionData { Id = "neon_club", Kind = ThemeKind.NeonClub, DisplayNameEn = "Neon Club" }
                },
                new List<PerkDefinitionData>
                {
                    new PerkDefinitionData { Id = "police_friend", DisplayNameEn = "Police Friend", Code = "police_friend" }
                },
                new List<OutfitDefinitionData>
                {
                    new OutfitDefinitionData { Id = "starter_tee", DisplayNameEn = "Starter Tee", Price = 0, IsStarter = true }
                },
                new List<EventDefinitionData>
                {
                    new EventDefinitionData
                    {
                        Id = "machine_breakdown",
                        TitleEn = "Machine Breakdown",
                        Kind = EventKind.Instant,
                        Incident = IncidentKind.MachineBreakdown,
                        Weight = 1f
                    }
                },
                new List<MilestoneDefinitionData>
                {
                    new MilestoneDefinitionData { Id = "first_500", DisplayNameEn = "First $500", Metric = MilestoneMetric.CashOnHand, Threshold = 500f }
                });
        }

        [Test]
        public void Snapshot_LookupsByIdAndKind()
        {
            ContentCatalogSnapshot catalog = CreateCatalog();

            GameDefinitionData game;
            Assert.IsTrue(catalog.TryGetGame("hi_lo", out game));
            Assert.AreEqual(GameKind.HiLo, game.Kind);
            Assert.IsTrue(catalog.TryGetGameByKind(GameKind.HiLo, out game));
            Assert.IsFalse(catalog.TryGetGame("missing", out game));
            Assert.IsNull(game);

            ItemDefinitionData item;
            Assert.IsTrue(catalog.TryGetItem("hilo_table", out item));
            Assert.AreEqual(400, item.PriceStandard);

            StaffRoleData role;
            Assert.IsTrue(catalog.TryGetStaffRoleByKind(StaffRoleKind.Dealer, out role));
            Assert.AreEqual("dealer", role.Id);

            CustomerArchetypeData archetype;
            Assert.IsTrue(catalog.TryGetArchetype(CustomerArchetypeKind.Gambler, out archetype));
            Assert.AreEqual(400, archetype.BudgetMax);

            ThemeDefinitionData theme;
            Assert.IsTrue(catalog.TryGetTheme(ThemeKind.NeonClub, out theme));

            VenueDefinitionData venue;
            Assert.IsTrue(catalog.TryGetVenue("harbor_tier1", out venue));
            Assert.AreEqual(1500, venue.PurchasePrice);

            EventDefinitionData evt;
            Assert.IsTrue(catalog.TryGetEvent("machine_breakdown", out evt));

            MilestoneDefinitionData milestone;
            Assert.IsTrue(catalog.TryGetMilestone("first_500", out milestone));

            OutfitDefinitionData outfit;
            Assert.IsTrue(catalog.TryGetOutfit("starter_tee", out outfit));
        }

        [Test]
        public void Snapshot_NullListsBecomeEmptyAndLookupsFailSafely()
        {
            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                new BalanceConfigData(), null, null, null, null, null, null, null, null, null, null, null, null);

            Assert.AreEqual(0, catalog.Games.Count);
            Assert.AreEqual(0, catalog.Items.Count);
            GameDefinitionData game;
            Assert.IsFalse(catalog.TryGetGame("hi_lo", out game));
            Assert.IsFalse(catalog.TryGetGame(null, out game));
        }

        [Test]
        public void Validator_AcceptsWellFormedCatalog()
        {
            CatalogValidationResult result = ContentCatalogValidator.Validate(CreateCatalog());
            Assert.IsTrue(result.IsValid, string.Join("; ", result.Errors));
        }

        [Test]
        public void Validator_RejectsDuplicateIds()
        {
            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                null,
                new List<ItemDefinitionData>
                {
                    new ItemDefinitionData { Id = "dup", DisplayNameEn = "One", WidthCells = 1, HeightCells = 1 },
                    new ItemDefinitionData { Id = "dup", DisplayNameEn = "Two", WidthCells = 1, HeightCells = 1 }
                },
                null, null, null, null, null, null, null, null, null, null);

            CatalogValidationResult result = ContentCatalogValidator.Validate(catalog);
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("dup", catalog.Items[0].Id);
            ItemDefinitionData found;
            Assert.IsTrue(catalog.TryGetItem("dup", out found));
            Assert.AreEqual("One", found.DisplayNameEn);
        }

        [Test]
        public void Validator_RejectsEmptyIdNullEntryAndMissingBalance()
        {
            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                null,
                new List<GameDefinitionData> { new GameDefinitionData { Id = "", DisplayNameEn = "No Id" }, null },
                null, null, null, null, null, null, null, null, null, null, null);

            CatalogValidationResult result = ContentCatalogValidator.Validate(catalog);
            Assert.IsFalse(result.IsValid);
            Assert.GreaterOrEqual(result.Errors.Count, 3);
        }

        [Test]
        public void Validator_RejectsInvalidRanges()
        {
            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                new List<GameDefinitionData>
                {
                    new GameDefinitionData { Id = "bad_game", DisplayNameEn = "Bad", MinRtp = 0.9f, DefaultRtp = 0.5f, MaxRtp = 0.8f }
                },
                new List<ItemDefinitionData>
                {
                    new ItemDefinitionData { Id = "bad_item", DisplayNameEn = "Bad Item", WidthCells = 0, HeightCells = 1, PriceStandard = -1 }
                },
                null, null, null,
                new List<CustomerArchetypeData>
                {
                    new CustomerArchetypeData { Id = "bad_arch", DisplayNameEn = "Bad", BudgetMin = 500, BudgetMax = 100, Weight = 0 }
                },
                new List<StaffRoleData>
                {
                    new StaffRoleData { Id = "bad_role", DisplayNameEn = "Bad Role", WageMin = 100, WageMax = 10 }
                },
                null, null, null, null, null);

            CatalogValidationResult result = ContentCatalogValidator.Validate(catalog);
            Assert.IsFalse(result.IsValid);
            Assert.GreaterOrEqual(result.Errors.Count, 4);
        }

        // D-28: sokak tanımlarında RTP %100 üstü geçerlidir; mekânda hâlâ hatadır.
        [Test]
        public void Validator_StreetRtpAbove100Percent_ValidVenueInvalid()
        {
            var street = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                new List<GameDefinitionData>
                {
                    new GameDefinitionData { Id = "street_game", DisplayNameEn = "Street", IsStreetGame = true, MinRtp = 1.05f, DefaultRtp = 1.05f, MaxRtp = 1.05f }
                },
                null, null, null, null, null, null, null, null, null, null, null);
            Assert.IsTrue(ContentCatalogValidator.Validate(street).IsValid);

            var venue = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                new List<GameDefinitionData>
                {
                    new GameDefinitionData { Id = "venue_game", DisplayNameEn = "Venue", IsStreetGame = false, MinRtp = 1.05f, DefaultRtp = 1.05f, MaxRtp = 1.05f }
                },
                null, null, null, null, null, null, null, null, null, null, null);
            Assert.IsFalse(ContentCatalogValidator.Validate(venue).IsValid);
        }

        [Test]
        public void Validator_WarnsOnDecisionEventWithTooFewChoices()
        {
            EventDefinitionData decision = new EventDefinitionData();
            decision.Id = "thin_decision";
            decision.TitleEn = "Thin";
            decision.Kind = EventKind.Decision;
            decision.Choices = new List<EventChoiceData> { new EventChoiceData { Id = "only" } };

            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                new BalanceConfigData(), null, null, null, null, null, null, null, null, null, null,
                new List<EventDefinitionData> { decision }, null);

            CatalogValidationResult result = ContentCatalogValidator.Validate(catalog);
            Assert.IsTrue(result.IsValid, string.Join("; ", result.Errors));
            Assert.AreEqual(1, result.Warnings.Count);
        }

#if UNITY_EDITOR
        [Test]
        public void ScriptableObjectCatalog_AddAndImportDefinitions()
        {
            ContentCatalog catalog = UnityEngine.ScriptableObject.CreateInstance<ContentCatalog>();
            try
            {
                Assert.IsTrue(catalog.AddDefinition(new ItemDefinitionData { Id = "so_item", DisplayNameEn = "SO Item", WidthCells = 1, HeightCells = 1 }));

                int imported = catalog.ImportDefinitions(new object[]
                {
                    new FakeDefinitionSource(),
                    new GameDefinitionData { Id = "imported_direct", Kind = GameKind.Slot, DisplayNameEn = "Slot" }
                });
                Assert.AreEqual(2, imported);

                ItemDefinitionData item;
                Assert.IsTrue(catalog.TryGetItem("so_item", out item));
                ItemDefinitionData importedItem;
                Assert.IsTrue(catalog.TryGetItem("from_source", out importedItem));
                GameDefinitionData game;
                Assert.IsTrue(catalog.TryGetGameByKind(GameKind.Slot, out game));
                Assert.AreEqual("imported_direct", game.Id);

                ContentCatalogSnapshot snapshot = catalog.TakeSnapshot();
                Assert.AreEqual(2, snapshot.Items.Count);
                Assert.IsTrue(ContentCatalogValidator.Validate(snapshot).IsValid);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(catalog);
            }
        }

        private class FakeDefinitionSource
        {
            public string Id = "from_source";

            public ItemDefinitionData ToData()
            {
                return new ItemDefinitionData { Id = Id, DisplayNameEn = "Imported", WidthCells = 1, HeightCells = 1 };
            }
        }
#endif
    }
}
