using System.Collections.Generic;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;

namespace HouseEdge.Tests.WP9
{
    // HB paketi: H-11 koltuk kapısı (yerleşim + krupiye), H-16 sonuç rengi,
    // H-05 kalanı (Good penceresi + sokak barbut varsayılanı).
    [TestFixture]
    public class MiniGameSeatPlannerTests
    {
        private static GameState VenueState(params ItemPlacementState[] placements)
        {
            var venue = new VenueInstanceState
            {
                InstanceId = "venue1",
                VenueDefinitionId = "venue_tier1_harbor",
                Tier = VenueTier.Tier1,
                Status = VenueStatus.Active,
                Rooms = new List<RoomInstanceState>
                {
                    new RoomInstanceState
                    {
                        RoomInstanceId = "room1",
                        RoomDefinitionId = "main_hall",
                        Kind = RoomKind.MainHall,
                        Placements = new List<ItemPlacementState>(placements),
                    }
                },
            };
            var state = new GameState
            {
                CurrentMode = NightMode.Venue,
                ActiveVenueInstanceId = venue.InstanceId,
            };
            state.Venues.Add(venue);
            return state;
        }

        private static ItemPlacementState Placement(string id, string itemId, GameKind kind)
        {
            return new ItemPlacementState
            {
                PlacementId = id,
                ItemDefinitionId = itemId,
                GameKind = kind,
            };
        }

        private static StaffMemberState Dealer(string staffId, string placementId)
        {
            return new StaffMemberState
            {
                StaffId = staffId,
                RoleKind = StaffRoleKind.Dealer,
                AssignedPlacementId = placementId,
                AssignedVenueInstanceId = "venue1",
            };
        }

        [Test]
        public void PlayablePlacements_DealerTableWithoutDealerIsBlocked()
        {
            var catalog = new FakeContentCatalog();
            GameState state = VenueState(Placement("p_hilo", "hi_lo_table", GameKind.HiLo));

            Assert.AreEqual("dealer", MiniGameVisualPlanner.PlacementBlockReason(state, catalog, "p_hilo"));
            Assert.IsNull(MiniGameVisualPlanner.FindPlayablePlacement(state, catalog, "p_hilo"));

            state.Staff.Add(Dealer("d1", "p_hilo"));
            Assert.AreEqual("", MiniGameVisualPlanner.PlacementBlockReason(state, catalog, "p_hilo"));
            Assert.IsNotNull(MiniGameVisualPlanner.FindPlayablePlacement(state, catalog, "p_hilo"));
        }

        [Test]
        public void PlayablePlacements_MachineNeedsNoDealer()
        {
            var catalog = new FakeContentCatalog();
            GameState state = VenueState(Placement("p_slot", "slot_machine", GameKind.Slot));

            Assert.AreEqual("", MiniGameVisualPlanner.PlacementBlockReason(state, catalog, "p_slot"));
            var playable = MiniGameVisualPlanner.FindPlayablePlacements(state, catalog);
            Assert.AreEqual(1, playable.Count);
            Assert.AreEqual("p_slot", playable[0].PlacementId);
        }

        [Test]
        public void PlayablePlacements_BrokenAndDecorAreBlocked()
        {
            var catalog = new FakeContentCatalog();
            ItemPlacementState brokenSlot = Placement("p_broken", "slot_machine", GameKind.Slot);
            brokenSlot.IsBroken = true;
            GameState state = VenueState(
                brokenSlot,
                Placement("p_plant", "plant", GameKind.None),
                Placement("p_hilo", "hi_lo_table", GameKind.HiLo));
            state.Staff.Add(Dealer("d1", "p_hilo"));

            Assert.AreEqual("broken", MiniGameVisualPlanner.PlacementBlockReason(state, catalog, "p_broken"));
            Assert.AreEqual("not_game", MiniGameVisualPlanner.PlacementBlockReason(state, catalog, "p_plant"));
            var playable = MiniGameVisualPlanner.FindPlayablePlacements(state, catalog);
            Assert.AreEqual(1, playable.Count);
            Assert.AreEqual("p_hilo", playable[0].PlacementId);
        }

        [Test]
        public void FindSeatForKind_PicksFirstPlayableOfKind()
        {
            var catalog = new FakeContentCatalog();
            GameState state = VenueState(
                Placement("p_hilo1", "hi_lo_table", GameKind.HiLo),
                Placement("p_hilo2", "hi_lo_table", GameKind.HiLo),
                Placement("p_slot", "slot_machine", GameKind.Slot));
            state.Staff.Add(Dealer("d1", "p_hilo1"));
            state.Staff.Add(Dealer("d2", "p_hilo2"));

            var playable = MiniGameVisualPlanner.FindPlayablePlacements(state, catalog);
            Assert.AreEqual("p_hilo1", MiniGameVisualPlanner.FindSeatForKind(playable, GameKind.HiLo, catalog).PlacementId);
            Assert.AreEqual("p_slot", MiniGameVisualPlanner.FindSeatForKind(playable, GameKind.Slot, catalog).PlacementId);
            Assert.IsNull(MiniGameVisualPlanner.FindSeatForKind(playable, GameKind.Roulette, catalog));
        }

        [Test]
        public void ResolveSeatRule_PrefersPlacementVariantAndRtp()
        {
            var catalog = new FakeContentCatalog();
            GameDefinitionData definition;
            Assert.IsTrue(catalog.TryGetGameByKind(GameKind.Roulette, out definition));

            var placement = Placement("p_rou", "roulette_table", GameKind.Roulette);
            placement.RuleVariantId = "american";
            placement.TargetRtp = 0.9474f;
            string variantId;
            float targetRtp;
            MiniGameVisualPlanner.ResolveSeatRule(placement, definition, out variantId, out targetRtp);
            Assert.AreEqual("american", variantId);
            Assert.AreEqual(0.9474f, targetRtp, 0.0001f);

            var plain = Placement("p_rou2", "roulette_table", GameKind.Roulette);
            MiniGameVisualPlanner.ResolveSeatRule(plain, definition, out variantId, out targetRtp);
            Assert.AreEqual("european", variantId);
            Assert.AreEqual(definition.DefaultRtp, targetRtp, 0.0001f);
        }

        [Test]
        public void ResultColorToken_WinLossAndJackpot()
        {
            Assert.AreEqual("gold", MiniGameVisualPlanner.ResultColorToken(400, 100));
            Assert.AreEqual("green", MiniGameVisualPlanner.ResultColorToken(399, 100));
            Assert.AreEqual("green", MiniGameVisualPlanner.ResultColorToken(50, 100));
            Assert.AreEqual("red", MiniGameVisualPlanner.ResultColorToken(-50, 100));
            Assert.AreEqual("neutral", MiniGameVisualPlanner.ResultColorToken(0, 100));
            Assert.IsTrue(MiniGameVisualPlanner.IsJackpotWin(400, 100));
            Assert.IsFalse(MiniGameVisualPlanner.IsJackpotWin(399, 100));
            Assert.IsFalse(MiniGameVisualPlanner.IsJackpotWin(400, 0));
        }

        // D-28: sokak barbut varsayılanı tam iade (eski yarı iade D-27'deydi).
        [Test]
        public void StreetDefaultVariant_IsFullRefund()
        {
            Assert.AreEqual("seven_full_refund",
                StreetGameRules.GetDefaultVariantId(GameKind.StreetCraps));
        }

        [Test]
        public void GoodWindowBase_IsWidened()
        {
            Assert.AreEqual(0.35f, StreetCheatTiming.GoodBaseSeconds, 0.0001f);
            Assert.AreEqual(0.35f, StreetCheatTiming.GetGoodWindow(1), 0.0001f);
            Assert.AreEqual(0.05f, StreetCheatTiming.GetPerfectWindow(1), 0.0001f);
            Assert.AreEqual(0.70f, StreetCheatTiming.GetGoodWindow(5), 0.0001f);
        }
    }
}
