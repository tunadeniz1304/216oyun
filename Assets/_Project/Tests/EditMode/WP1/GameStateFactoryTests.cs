using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using NUnit.Framework;

namespace HouseEdge.Tests.WP1
{
    public class GameStateFactoryTests
    {
        // M01 / D-29: yeni oyun sokaga girmeden $3.000 ile CityMap'ten baslar.
        [Test]
        public void NewGame_D29_StartsOnCityMapWithThreeThousandAndNoStreetGate()
        {
            Assert.AreEqual(3000, BalanceConfigData.DefaultStartingCash);
            Assert.AreEqual(3000, new BalanceConfigData().StartingCash);

            GameState state = GameStateFactory.CreateNewGame(new NewGameOptions(), new BalanceConfigData());

            Assert.AreEqual(3000, state.Resources.Cash);
            Assert.AreEqual(1, state.NightNumber);
            Assert.AreEqual("", state.ActiveVenueInstanceId);
            Assert.AreEqual(0, state.Venues.Count);
            Assert.AreEqual(SceneNames.CityMap, SceneFlow.SceneForGame(state));
            Assert.IsTrue(GameStateValidator.IsBeforeFirstVenue(state), "D-29: mekan oncesi durum");
            Assert.IsTrue(GameStateValidator.Validate(state).IsValid, string.Join("; ", GameStateValidator.Validate(state).Errors));
        }

        [Test]
        public void SceneForGame_RoutesActiveVenueToVenue_NoVenueToCityMap_NeverStreet()
        {
            Assert.AreEqual(SceneNames.MainMenu, SceneFlow.SceneForGame(null));

            GameState state = GameStateFactory.CreateNewGame();
            Assert.AreEqual(SceneNames.CityMap, SceneFlow.SceneForGame(state));
            Assert.AreEqual(SceneNames.CityMap, SceneFlow.SceneForActiveVenue(state));

            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.Status = VenueStatus.Active;
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;
            Assert.AreEqual(SceneNames.Venue, SceneFlow.SceneForGame(state));

            state.IsGameOver = true;
            Assert.AreEqual(SceneNames.CareerSummary, SceneFlow.SceneForGame(state));
        }

        [Test]
        public void BalanceAssets_D29_StartingCashIsThreeThousand()
        {
            string root = EventsTestHelpers.FindRepoRoot();
            string[] assets =
            {
                System.IO.Path.Combine(root, "Assets", "_Project", "ScriptableObjects", "BalanceConfig.asset"),
                System.IO.Path.Combine(root, "Assets", "_Project", "ScriptableObjects", "ContentCatalog.asset"),
            };
            for (int i = 0; i < assets.Length; i++)
            {
                string text = System.IO.File.ReadAllText(assets[i]);
                StringAssert.Contains("StartingCash: 3000", text, assets[i]);
            }
        }

        [Test]
        public void NewGame_UsesContractBalanceDefaults()
        {
            GameState state = GameStateFactory.CreateNewGame(null, new BalanceConfigData());

            Assert.AreEqual(SaveSchema.CurrentVersion, state.SchemaVersion);
            Assert.AreEqual(1, state.NightNumber);
            Assert.AreEqual(60, state.TotalNights);
            Assert.AreEqual(NightPhase.Plan, state.CurrentPhase);
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual(Neighborhood.Harbor, state.CurrentNeighborhood);
            Assert.AreEqual(3000, state.Resources.Cash);
            Assert.AreEqual(20f, state.Resources.Reputation);
            Assert.AreEqual(0f, state.Resources.Heat);
            Assert.AreEqual(50f, state.Resources.CustomerTrust);
            Assert.AreEqual(50f, state.Resources.LastNightSatisfaction);
            Assert.AreEqual(50f, state.Resources.TonightSatisfaction);
            Assert.AreEqual(20f, state.Secondary.CommissionerRelation);
            Assert.AreEqual(50, state.Secondary.CreditScore);
            Assert.AreEqual(0, state.Secondary.CreditLimit);
            Assert.AreEqual(0, state.Secondary.Prestige);
            Assert.AreEqual(2, state.Player.Attributes.UnspentPoints);
            Assert.AreEqual(1, state.Player.Attributes.Charisma);
            Assert.False(state.IsGameOver);
            Assert.AreEqual(GameEndReason.None, state.EndReason);
            Assert.IsFalse(string.IsNullOrEmpty(state.SaveId));
            Assert.IsNotNull(state.Venues);
            Assert.IsNotNull(state.Staff);
            Assert.IsNotNull(state.Flags);
            Assert.IsNotNull(state.LatestRankSnapshot);
            Assert.IsNotNull(state.LatestRankSnapshot.Entries);
            Assert.IsTrue(GameStateValidator.Validate(state).IsValid, string.Join("; ", GameStateValidator.Validate(state).Errors));
        }

        [Test]
        public void NewGame_RespectsCustomBalanceAndOptions()
        {
            BalanceConfigData balance = new BalanceConfigData();
            balance.StartingCash = 250;
            balance.StartingReputation = 35f;
            balance.StartingCustomerTrust = 65f;
            balance.AttributePointsAtStart = 2;
            balance.TotalNights = 60;

            NewGameOptions options = new NewGameOptions();
            options.PlayerDisplayName = "  Berke  ";
            options.PlayerNickname = " Joker ";
            options.Gender = CharacterGender.Female;
            options.HairId = "hair_long";
            options.FaceId = "face_2";
            options.SkinToneId = "skin_3";
            options.StartingOutfitIds = new List<string> { "starter_tee", "", "starter_tee", "starter_jeans" };
            options.Charisma = 9;
            options.StreetSmarts = 0;
            options.Cool = 3;
            options.SaveId = "fixed-save-id";
            options.MasterSeed = 424242;

            GameState state = GameStateFactory.CreateNewGame(options, balance);

            Assert.AreEqual("Berke", state.Player.DisplayName);
            Assert.AreEqual("Joker", state.Player.Nickname);
            Assert.AreEqual(CharacterGender.Female, state.Player.Gender);
            Assert.AreEqual("hair_long", state.Player.HairId);
            Assert.AreEqual("face_2", state.Player.FaceId);
            Assert.AreEqual("skin_3", state.Player.SkinToneId);
            Assert.AreEqual(250, state.Resources.Cash);
            Assert.AreEqual(35f, state.Resources.Reputation);
            Assert.AreEqual(65f, state.Resources.CustomerTrust);
            Assert.AreEqual(5, state.Player.Attributes.Charisma);
            Assert.AreEqual(1, state.Player.Attributes.StreetSmarts);
            Assert.AreEqual(3, state.Player.Attributes.Cool);
            Assert.AreEqual("fixed-save-id", state.SaveId);
            Assert.AreEqual(424242, state.MasterSeed);
            Assert.AreEqual(new[] { "starter_tee", "starter_jeans" }, state.Player.OwnedOutfitIds);
            Assert.AreEqual(new[] { "starter_tee", "starter_jeans" }, state.Player.EquippedOutfitIds);
            Assert.IsTrue(GameStateValidator.Validate(state).IsValid);
        }

        [Test]
        public void NewGame_WithoutOptions_GeneratesIdentityAndDefaultsName()
        {
            GameState first = GameStateFactory.CreateNewGame();
            GameState second = GameStateFactory.CreateNewGame();

            Assert.AreEqual("Player", first.Player.DisplayName);
            Assert.AreEqual("Player", first.Player.Nickname);
            Assert.AreNotEqual(first.SaveId, second.SaveId);
            Assert.IsTrue(GameStateValidator.Validate(first).IsValid);
        }

        [Test]
        public void Validator_RejectsBrokenInvariants()
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.NightNumber = 0;
            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);

            state = GameStateFactory.CreateNewGame();
            state.Resources.Heat = 101f;
            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);

            state = GameStateFactory.CreateNewGame();
            state.Resources.Reputation = -1f;
            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);

            state = GameStateFactory.CreateNewGame();
            state.IsGameOver = true;
            state.EndReason = GameEndReason.None;
            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);

            state = GameStateFactory.CreateNewGame();
            state.ActiveVenueInstanceId = "missing_venue";
            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);

            // D-29: Venue modu + bos aktif mekan artik gecerli mekan oncesi durumdur
            // (PreVenueState_VenueModeWithoutActiveVenue_IsValid); burada reddedilmez.
        }

        [Test]
        public void PreVenueState_VenueModeWithoutActiveVenue_IsValid()
        {
            // D-29: mekan oncesi durum = Venue modu + bos ActiveVenueInstanceId (CityMap'te ilk mekan secimi).
            GameState state = GameStateFactory.CreateNewGame(null, new BalanceConfigData());
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual("", state.ActiveVenueInstanceId);
            GameStateValidationResult result = GameStateValidator.Validate(state);
            Assert.IsTrue(result.IsValid, string.Join("; ", result.Errors));
        }

        [Test]
        public void NightMode_VenueKeepsSerializedValueOne_AndLegacyZeroNormalizes()
        {
            // JsonUtility enum'u tamsayi yazar: Venue = 1 degismemeli, 0 (eski sokak) tanimsizdir.
            Assert.AreEqual(1, (int)NightMode.Venue);
            Assert.IsFalse(System.Enum.IsDefined(typeof(NightMode), 0));
            Assert.AreEqual(NightMode.Venue, GameStateValidator.NormalizeMode((NightMode)0));
            Assert.AreEqual(NightMode.Venue, GameStateValidator.NormalizeMode((NightMode)7));

            GameState state = GameStateFactory.CreateNewGame(null, new BalanceConfigData());
            state.CurrentMode = (NightMode)0;
            state.TonightPlan.Mode = (NightMode)0;
            GameStateValidator.Normalize(state);
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual(NightMode.Venue, state.TonightPlan.Mode);
        }

        [Test]
        public void Validator_RejectsStaffPlacementOutsideVenue()
        {
            GameState state = GameStateFactory.CreateNewGame();
            StaffMemberState member = new StaffMemberState();
            member.StaffId = "staff_1";
            member.AssignedVenueInstanceId = "venue_1";
            member.AssignedPlacementId = "missing_placement";
            state.Staff.Add(member);

            Assert.IsFalse(GameStateValidator.Validate(state).IsValid);
        }

        [Test]
        public void Validator_AcceptsConsistentActiveVenueAndPlacement()
        {
            GameState state = GameStateFactory.CreateNewGame();
            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.Status = VenueStatus.Active;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_1";
            ItemPlacementState placement = new ItemPlacementState();
            placement.PlacementId = "placement_1";
            placement.ItemDefinitionId = "hilo_table";
            placement.WidthCells = 2;
            placement.HeightCells = 1;
            room.Placements.Add(placement);
            venue.Rooms.Add(room);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;

            StaffMemberState member = new StaffMemberState();
            member.StaffId = "staff_1";
            member.AssignedVenueInstanceId = "venue_1";
            member.AssignedPlacementId = "placement_1";
            state.Staff.Add(member);

            Assert.IsTrue(GameStateValidator.Validate(state).IsValid, string.Join("; ", GameStateValidator.Validate(state).Errors));
            Assert.AreSame(venue, GameStateAccess.GetActiveVenue(state));
            Assert.AreSame(placement, GameStateAccess.FindPlacement(state, "placement_1"));
        }

        [Test]
        public void Validator_WithCatalogChecksRotatedFootprint()
        {
            ContentCatalogSnapshot catalog = new ContentCatalogSnapshot(
                new BalanceConfigData(),
                null,
                new List<ItemDefinitionData>
                {
                    new ItemDefinitionData { Id = "hilo_table", DisplayNameEn = "Hi-Lo Table", WidthCells = 2, HeightCells = 1 }
                },
                null, null, null, null, null, null, null, null, null, null);

            GameState state = GameStateFactory.CreateNewGame();
            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.Status = VenueStatus.Active;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_1";
            ItemPlacementState wrong = new ItemPlacementState();
            wrong.PlacementId = "p_wrong";
            wrong.ItemDefinitionId = "hilo_table";
            wrong.RotationQuarterTurns = 1;
            wrong.WidthCells = 2;
            wrong.HeightCells = 1;
            room.Placements.Add(wrong);
            venue.Rooms.Add(room);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;

            Assert.IsFalse(GameStateValidator.Validate(state, catalog).IsValid);

            wrong.WidthCells = 1;
            wrong.HeightCells = 2;
            Assert.IsTrue(GameStateValidator.Validate(state, catalog).IsValid, string.Join("; ", GameStateValidator.Validate(state, catalog).Errors));
        }

        [Test]
        public void Normalize_FillsNullCollectionsAndObjects()
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.Venues = null;
            state.Flags = null;
            state.Player = null;
            state.LatestRankSnapshot = null;

            GameStateValidator.Normalize(state);

            Assert.IsNotNull(state.Player);
            Assert.IsNotNull(state.Player.Attributes);
            Assert.IsNotNull(state.Venues);
            Assert.IsNotNull(state.Flags);
            Assert.IsNotNull(state.LatestRankSnapshot);
            Assert.IsNotNull(state.LatestRankSnapshot.Entries);
        }

        [Test]
        public void Access_FlagsAndFeaturesAreIdempotent()
        {
            GameState state = GameStateFactory.CreateNewGame();

            Assert.IsTrue(GameStateAccess.GetFlagBool(state, "met_commissioner", true));
            Assert.IsFalse(GameStateAccess.GetFlagBool(state, "met_commissioner", false));
            GameStateAccess.SetFlag(state, "met_commissioner", true, 3);
            Assert.IsTrue(GameStateAccess.GetFlagBool(state, "met_commissioner", false));
            Assert.AreEqual(3, GameStateAccess.GetFlagInt(state, "met_commissioner", 0));

            GameStateAccess.SetFlag(state, "met_commissioner", false, 4);
            Assert.AreEqual(1, state.Flags.Count);
            Assert.IsFalse(GameStateAccess.GetFlagBool(state, "met_commissioner", true));
            Assert.AreEqual(4, GameStateAccess.GetFlagInt(state, "met_commissioner", 0));

            Assert.IsTrue(GameStateAccess.UnlockFeature(state, "city_map"));
            Assert.IsFalse(GameStateAccess.UnlockFeature(state, "city_map"));
            Assert.IsTrue(GameStateAccess.HasUnlockedFeature(state, "city_map"));
            Assert.AreEqual(1, state.UnlockedFeatureIds.Count);
        }

        [Test]
        public void ResourceEffects_ClampBoundedResourcesAndAllowNegativeCash()
        {
            GameState state = GameStateFactory.CreateNewGame();
            state.Resources.Cash = 100;
            ResourceEffectApplier applier = new ResourceEffectApplier();

            applier.ApplyDelta(state, ResourceKind.Cash, -250f);
            Assert.AreEqual(-150, state.Resources.Cash);

            applier.ApplyDelta(state, ResourceKind.Heat, 500f);
            Assert.AreEqual(100f, state.Resources.Heat);

            applier.ApplyDelta(state, ResourceKind.Reputation, -50f);
            Assert.AreEqual(0f, state.Resources.Reputation);

            applier.ApplyDelta(state, ResourceKind.Satisfaction, 10f);
            Assert.AreEqual(60f, state.Resources.TonightSatisfaction);
            Assert.AreEqual(50f, state.Resources.LastNightSatisfaction);

            applier.ApplyDelta(state, ResourceKind.CustomerTrust, 25f);
            Assert.AreEqual(75f, state.Resources.CustomerTrust);

            applier.ApplyDelta(state, ResourceKind.CommissionerRelation, -30f);
            Assert.AreEqual(0f, state.Secondary.CommissionerRelation);

            applier.ApplyDelta(state, ResourceKind.CreditScore, 80f);
            Assert.AreEqual(100, state.Secondary.CreditScore);

            applier.ApplyDelta(state, ResourceKind.Prestige, 120f);
            Assert.AreEqual(120, state.Secondary.Prestige);
            applier.ApplyDelta(state, ResourceKind.Prestige, -200f);
            Assert.AreEqual(0, state.Secondary.Prestige);

            List<ResourceEffectData> effects = new List<ResourceEffectData>
            {
                new ResourceEffectData { Resource = ResourceKind.Cash, Amount = 40f },
                new ResourceEffectData { Resource = ResourceKind.Heat, Amount = -100f }
            };
            applier.Apply(state, effects);
            Assert.AreEqual(-110, state.Resources.Cash);
            Assert.AreEqual(0f, state.Resources.Heat);
        }
    }

    // BUG-R2-01: yinelenen singleton yalnizca bilesenini yok eder;
    // paylasilan GameObject (orn. Systems) silinmez.
    [TestFixture]
    public class SingletonGuardTests
    {
        [Test]
        public void NoExistingInstance_KeepsCandidate()
        {
            var candidate = new object();
            Assert.AreEqual(DuplicateSingletonAction.Keep, SingletonGuard.Decide(null, candidate));
            Assert.IsFalse(SingletonGuard.IsDuplicate(null, candidate));
        }

        [Test]
        public void SameInstance_KeepsCandidate()
        {
            var only = new object();
            Assert.AreEqual(DuplicateSingletonAction.Keep, SingletonGuard.Decide(only, only));
        }

        [Test]
        public void DifferentExistingInstance_DestroysComponentOnly()
        {
            var existing = new object();
            var candidate = new object();
            Assert.AreEqual(DuplicateSingletonAction.DestroyComponentOnly,
                SingletonGuard.Decide(existing, candidate));
            Assert.IsTrue(SingletonGuard.IsDuplicate(existing, candidate));
        }
    }
}
