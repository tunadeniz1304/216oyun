using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP8
{
    /// <summary>
    /// INT-VENUE (WP-10 / V05, V06): P11C/P12 gece mekânı sanat entegrasyonunun
    /// saf planlayıcı testleri — misafir/personel poz havuzları, oturma pozu
    /// anahtarları, bar/podyum arka plan dekoru ve gece VFX planı.
    /// </summary>
    [TestFixture]
    public class VenueArtIntegrationTests
    {
        private static VenueNightSnapshot MakeSnapshot()
        {
            var snap = new VenueNightSnapshot();
            snap.Tier = VenueTier.Tier1;
            return snap;
        }

        // ---------------------------------------------------------------- karakter poz havuzları

        [Test]
        public void SeatedSpritePool_ContainsP11CP12AndExistingSitRefs()
        {
            CollectionAssert.AllItemsAreUnique(VenueCrowdPlanner.SeatedGuestSpriteKeys);
            CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, "chr_guest_p11_seated_toast_01");
            CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, "chr_guest_p11_seated_lady_01");
            CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, "chr_guest_p12_seated_01");
            CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, "chr_customer_gambler_sit_01");
            CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, "chr_customer_tourist_sit_01");
            for (int i = 0; i < VenueCrowdPlanner.SeatedGuestSpriteKeys.Length; i++)
            {
                string key = VenueCrowdPlanner.SeatedGuestSpriteKeys[i];
                Assert.IsTrue(key.StartsWith("chr_guest_") || key.StartsWith("chr_customer_"),
                    "Oturma sprite anahtarı: " + key);
            }
        }

        [Test]
        public void SeatedSpriteSelection_IsDeterministicAndCoversWholePool()
        {
            var seen = new HashSet<string>();
            for (int night = 1; night <= 6; night++)
            {
                for (int index = 0; index < 30; index++)
                {
                    string first = VenueCrowdPlanner.PickSeatedSpriteKey(index, night);
                    string second = VenueCrowdPlanner.PickSeatedSpriteKey(index, night);
                    Assert.AreEqual(first, second);
                    Assert.IsFalse(string.IsNullOrEmpty(first));
                    seen.Add(first);
                }
            }
            Assert.AreEqual(VenueCrowdPlanner.SeatedGuestSpriteKeys.Length, seen.Count,
                "Deterministik seçim oturma havuzunun tüm pozlarını kullanmalı.");
        }

        [Test]
        public void CustomerAssignment_CarriesSeatedPoseWithoutBreakingWalkingFallback()
        {
            var snap = new VenueNightSnapshot();
            snap.Tier = VenueTier.Tier1;
            var item = new ItemDefinitionData
            {
                Id = "roulette_table", Category = ItemCategory.Game, GameKind = GameKind.Roulette,
                Capacity = 6, RequiresDealer = false
            };
            var placement = new ItemPlacementState
            {
                PlacementId = "p_roulette", ItemDefinitionId = "roulette_table", GameKind = GameKind.Roulette,
                GridX = 1, GridY = 1, WidthCells = 2, HeightCells = 2
            };
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                new VenuePlacementSnapshot { Placement = placement, Item = item, GameKind = GameKind.Roulette, IsActiveGame = true }
            };
            snap.ActiveGamePlacements = snap.AllPlacements;

            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(snap, 6, 4, nightOpen: true);
            Assert.AreEqual(6, plan.Customers.Count);
            for (int i = 0; i < plan.Customers.Count; i++)
            {
                VenueCustomerAssignment c = plan.Customers[i];
                Assert.IsTrue(c.SpriteKey.StartsWith("chr_customer_"), "Yürüyüş fallback hattı korunur: " + c.SpriteKey);
                CollectionAssert.Contains(VenueCrowdPlanner.SeatedGuestSpriteKeys, c.SeatedSpriteKey);
                Assert.AreEqual(VenueCrowdPlanner.PickSeatedSpriteKey(c.CustomerIndex, 4), c.SeatedSpriteKey);
            }
        }

        [Test]
        public void AmbientGuestPool_UsesNewGuestPoses_AndWhaleOnlyInTier3()
        {
            var seen = new HashSet<string>();
            for (int night = 1; night <= 6; night++)
            {
                for (int index = 0; index < 40; index++)
                {
                    string tier1 = VenueCrowdPlanner.PickAmbientGuestSpriteKey(night, VenueTier.Tier1, index);
                    string tier2 = VenueCrowdPlanner.PickAmbientGuestSpriteKey(night, VenueTier.Tier2, index);
                    Assert.AreEqual(tier1, VenueCrowdPlanner.PickAmbientGuestSpriteKey(night, VenueTier.Tier1, index));
                    Assert.IsTrue(tier1.StartsWith("chr_customer_") || tier1.StartsWith("chr_guest_"), tier1);
                    Assert.IsTrue(tier2.StartsWith("chr_customer_") || tier2.StartsWith("chr_guest_"), tier2);
                    Assert.AreNotEqual(VenueCrowdPlanner.WhaleGuestSpriteKey, tier1, "Balina Tier1'de görünmez.");
                    Assert.AreNotEqual(VenueCrowdPlanner.WhaleGuestSpriteKey, tier2, "Balina Tier2'de görünmez.");
                    seen.Add(tier1);
                    seen.Add(tier2);
                    seen.Add(VenueCrowdPlanner.PickAmbientGuestSpriteKey(night, VenueTier.Tier3, index));
                }
            }
            CollectionAssert.Contains(seen, "chr_guest_p11_stand_chips_01");
            CollectionAssert.Contains(seen, "chr_guest_p11_react_win_01");
            CollectionAssert.Contains(seen, "chr_guest_p11_react_lose_01");
            CollectionAssert.Contains(seen, "chr_guest_p12_lean_01");
            CollectionAssert.Contains(seen, "chr_guest_p12_cheer_01");
            CollectionAssert.Contains(seen, "chr_guest_p12_sad_01");
            CollectionAssert.Contains(seen, VenueCrowdPlanner.WhaleGuestSpriteKey);
            CollectionAssert.Contains(seen, "chr_customer_shopkeeper_01");
        }

        [Test]
        public void StaffPosePools_IncludeP11CP12DealerBartenderPerformer_AndKeepLegacyFallback()
        {
            CollectionAssert.AllItemsAreUnique(VenueCrowdPlanner.DealerCrowdSpriteKeys);
            CollectionAssert.AllItemsAreUnique(VenueCrowdPlanner.BartenderCrowdSpriteKeys);
            CollectionAssert.AllItemsAreUnique(VenueCrowdPlanner.ArtistCrowdSpriteKeys);
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_dealer_01");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_dealer_02");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_p11_dealer_stand_01");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_p12_dealer_idle_01");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_p12_dealer_deal_01");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_p12_dealer_cheer_01");
            CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, "chr_staff_p12_dealer_sad_01");
            CollectionAssert.Contains(VenueCrowdPlanner.BartenderCrowdSpriteKeys, "chr_staff_bartender_01");
            CollectionAssert.Contains(VenueCrowdPlanner.BartenderCrowdSpriteKeys, "chr_staff_p11_bartender_stand_01");
            CollectionAssert.Contains(VenueCrowdPlanner.ArtistCrowdSpriteKeys, "chr_staff_performer_01");
            CollectionAssert.Contains(VenueCrowdPlanner.ArtistCrowdSpriteKeys, "chr_staff_p11_performer_stand_01");

            var seenDealer = new HashSet<string>();
            for (int i = 0; i < 80; i++)
            {
                string id = "staff_" + i;
                string key = VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Dealer, 1);
                Assert.AreEqual(key, VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Dealer, 1));
                CollectionAssert.Contains(VenueCrowdPlanner.DealerCrowdSpriteKeys, key);
                seenDealer.Add(key);
                string bartender = VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Bartender, 1);
                CollectionAssert.Contains(VenueCrowdPlanner.BartenderCrowdSpriteKeys, bartender);
                string artist = VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Artist, 1);
                CollectionAssert.Contains(VenueCrowdPlanner.ArtistCrowdSpriteKeys, artist);
                // Havuzu olmayan roller eski _01/_02 kuralını korur.
                Assert.AreEqual("chr_staff_waiter_02", VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Waiter, 2));
                Assert.AreEqual("chr_staff_security_01", VenueCrowdPlanner.PickCrowdStaffSpriteKey(id, StaffRoleKind.Security, 1));
            }
            Assert.AreEqual(VenueCrowdPlanner.DealerCrowdSpriteKeys.Length, seenDealer.Count,
                "Deterministik seçim tüm krupiye pozlarını kullanmalı.");
        }

        [Test]
        public void LegacyStaffVariantApi_StillMatchesExistingVariantFileNames()
        {
            for (int i = 0; i < 20; i++)
            {
                string id = "staff_" + i;
                int variant = VenueCrowdPlanner.PickStaffVariantIndex(id, StaffRoleKind.Dealer);
                Assert.That(variant, Is.InRange(1, 2));
                Assert.AreEqual("chr_staff_dealer_0" + variant, VenueCrowdPlanner.PickStaffSpriteKey(id, StaffRoleKind.Dealer));
            }
            Assert.AreEqual("chr_staff_performer_01", VenueCrowdPlanner.PickStaffSpriteKey("any", StaffRoleKind.Artist));
            Assert.AreEqual("chr_staff_doorkeeper_01", VenueCrowdPlanner.PickStaffSpriteKey("any", StaffRoleKind.Doorman));
        }

        // ---------------------------------------------------------------- bar/podyum dekoru

        [Test]
        public void BackdropDecor_BarShelfAndStagePodium_PlacedInsideRooms()
        {
            Assert.AreEqual("itm_bar_shelf_bottles_a", VenueDecorPlanner.BarShelfSpriteKey);
            Assert.AreEqual("itm_stage_podium_decor_a", VenueDecorPlanner.StagePodiumSpriteKey);

            Assert.AreEqual(0, VenueDecorPlanner.DecorFor(VenueTier.Tier1, RoomKind.Bar).Count, "Tier1 barı sade kalır.");
            Assert.AreEqual(0, VenueDecorPlanner.DecorFor(VenueTier.Tier1, RoomKind.Stage).Count);

            for (int tierIndex = 2; tierIndex <= 3; tierIndex++)
            {
                VenueTier tier = (VenueTier)tierIndex;
                List<VenueBackdropDecorSpec> barSpecs = VenueDecorPlanner.DecorFor(tier, RoomKind.Bar);
                Assert.AreEqual(1, barSpecs.Count, "Bar rafı Tier2/Tier3'te tanımlı.");
                Assert.AreEqual(VenueDecorPlanner.BarShelfSpriteKey, barSpecs[0].SpriteKey);
                RoomLayout bar;
                Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(tier, RoomKind.Bar, out bar));
                Assert.IsTrue(VenueDecorPlanner.FitsRoom(barSpecs[0], bar.Width, bar.Height));
                IsoWorldPosition barPos = VenueDecorPlanner.WorldPosition(barSpecs[0], bar.GridX, bar.GridY);
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                Assert.That(barPos.X, Is.InRange(layout.MinX, layout.MaxX));
                Assert.That(barPos.Y, Is.InRange(layout.MinY, layout.MaxY));
                Assert.GreaterOrEqual(barSpecs[0].Scale, 0.7f, "Raf okunur boyda.");
                Assert.LessOrEqual(barSpecs[0].Scale, 1.2f, "Raf abartılı boyda değil.");
                Assert.Less(VenueDecorPlanner.SortingOrder(barSpecs[0], bar.GridX, bar.GridY), VenueSorting.UiCanvasOrder);
            }

            Assert.AreEqual(0, VenueDecorPlanner.DecorFor(VenueTier.Tier2, RoomKind.Stage).Count, "Tier2'de sahne odası yok.");
            List<VenueBackdropDecorSpec> stageSpecs = VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.Stage);
            Assert.AreEqual(1, stageSpecs.Count);
            Assert.AreEqual(VenueDecorPlanner.StagePodiumSpriteKey, stageSpecs[0].SpriteKey);
            RoomLayout stage;
            Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Stage, out stage));
            Assert.IsTrue(VenueDecorPlanner.FitsRoom(stageSpecs[0], stage.Width, stage.Height));
            Assert.GreaterOrEqual(stageSpecs[0].Scale, 0.7f);
            Assert.LessOrEqual(stageSpecs[0].Scale, 1.2f);
            Assert.AreEqual(0, VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.MainHall).Count);
        }

        [Test]
        public void BackdropDecor_SortingStaysBehindBarCounterAndStagePlatform()
        {
            RoomLayout bar;
            VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Bar, out bar);
            VenueBackdropDecorSpec shelf = VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.Bar)[0];
            int counterOrder = VenueSorting.ItemOrder(
                IsometricGridMath.GetSortingOrder(2, 1, 2, 1) + IsometricGridMath.RoomSortingOffset(bar.GridX, bar.GridY));
            Assert.Less(VenueDecorPlanner.SortingOrder(shelf, bar.GridX, bar.GridY), counterOrder,
                "Bar rafı tezgahın arkasında çizilmeli.");

            RoomLayout stage;
            VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Stage, out stage);
            VenueBackdropDecorSpec podium = VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.Stage)[0];
            int platformOrder = VenueSorting.ItemOrder(
                IsometricGridMath.GetSortingOrder(3, 2, 2, 2) + IsometricGridMath.RoomSortingOffset(stage.GridX, stage.GridY));
            Assert.Less(VenueDecorPlanner.SortingOrder(podium, stage.GridX, stage.GridY), platformOrder,
                "Sahne podyumu/perdesi platformun arkasında çizilmeli.");
        }

        // ---------------------------------------------------------------- gece VFX planı

        [Test]
        public void NightFxFrameRects_CoverSheetGridWithoutOverlap()
        {
            Assert.AreEqual(336, VenueNightFxPlanner.FrameWidth);
            Assert.AreEqual(378, VenueNightFxPlanner.FrameHeight);
            var cells = new HashSet<string>();
            for (int i = 0; i < VenueNightFxPlanner.FrameCount; i++)
            {
                int x, y, w, h;
                Assert.IsTrue(VenueNightFxPlanner.TryGetFrameRect(i, out x, out y, out w, out h));
                Assert.AreEqual(336, w);
                Assert.AreEqual(378, h);
                Assert.That(x, Is.InRange(0, 1344 - w));
                Assert.That(y, Is.InRange(0, 756 - h));
                Assert.IsTrue(cells.Add(x + "|" + y), "Kare dikdörtgenleri çakışmamalı.");
            }
            Assert.AreEqual(8, cells.Count);
            int bx, by, bw, bh;
            Assert.IsFalse(VenueNightFxPlanner.TryGetFrameRect(-1, out bx, out by, out bw, out bh));
            Assert.IsFalse(VenueNightFxPlanner.TryGetFrameRect(8, out bx, out by, out bw, out bh));
            Assert.IsTrue(VenueNightFxPlanner.TryGetFrameRect(0, out bx, out by, out bw, out bh));
            Assert.IsTrue(cells.Contains(bx + "|" + by));
        }

        [Test]
        public void NightFxFrameIndex_ClampsAndMapsDuration()
        {
            Assert.AreEqual(0, VenueNightFxPlanner.FrameIndexAt(-1f, 0.8f));
            Assert.AreEqual(0, VenueNightFxPlanner.FrameIndexAt(0f, 0.8f));
            Assert.AreEqual(7, VenueNightFxPlanner.FrameIndexAt(0.8f, 0.8f));
            Assert.AreEqual(7, VenueNightFxPlanner.FrameIndexAt(5f, 0.8f));
            Assert.AreEqual(7, VenueNightFxPlanner.FrameIndexAt(0.1f, 0f));
            int previous = -1;
            for (int step = 0; step <= 20; step++)
            {
                int frame = VenueNightFxPlanner.FrameIndexAt(0.8f * step / 20f, 0.8f);
                Assert.GreaterOrEqual(frame, previous, "Kare indeksi ileri gitmeli.");
                Assert.That(frame, Is.InRange(0, 7));
                previous = frame;
            }
            Assert.AreEqual(7, previous);
        }

        [Test]
        public void NightFxIntervals_AreDeterministicAndWithinBounds()
        {
            for (int night = 1; night <= 5; night++)
            {
                for (int seq = 0; seq < 12; seq++)
                {
                    float pulse = VenueNightFxPlanner.NextInterval(true, night, seq);
                    float token = VenueNightFxPlanner.NextInterval(false, night, seq);
                    Assert.AreEqual(pulse, VenueNightFxPlanner.NextInterval(true, night, seq));
                    Assert.AreEqual(token, VenueNightFxPlanner.NextInterval(false, night, seq));
                    Assert.That(pulse, Is.InRange(VenueNightFxPlanner.PulseIntervalMin, VenueNightFxPlanner.PulseIntervalMax));
                    Assert.That(token, Is.InRange(VenueNightFxPlanner.TokenIntervalMin, VenueNightFxPlanner.TokenIntervalMax));
                }
                Assert.That(VenueNightFxPlanner.FirstDelay(true, night), Is.InRange(1.0f, 2.5f));
                Assert.That(VenueNightFxPlanner.FirstDelay(false, night), Is.InRange(1.5f, 3.2f));
            }
            Assert.That(VenueNightFxPlanner.PulseDuration, Is.InRange(0.3f, 1.5f));
            Assert.That(VenueNightFxPlanner.TokenDuration, Is.InRange(0.3f, 1.5f));
        }

        [Test]
        public void NightFxCyclePlacements_AreDeterministicReadableAndInsideLayout()
        {
            Assert.Less(VenueNightFxPlanner.PulseSortingOrder, VenueSorting.ItemOrder(0),
                "Işık nabzı zeminde kalır, eşyaların altında çizilir.");
            Assert.Less(VenueNightFxPlanner.TokenSortingOrder, VenueSorting.UiCanvasOrder,
                "Jeton VFX'i UI tuvalinin altında kalır.");
            Assert.That(VenueNightFxPlanner.PulseAlpha, Is.InRange(0.25f, 0.7f), "Işık nabzı okunur ama baskın değil.");
            Assert.That(VenueNightFxPlanner.TokenAlpha, Is.InRange(0.7f, 1.0f));

            for (int tierIndex = 1; tierIndex <= 3; tierIndex++)
            {
                VenueTier tier = (VenueTier)tierIndex;
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                for (int night = 1; night <= 4; night++)
                {
                    bool sawCoin = false;
                    bool sawBetslip = false;
                    for (int cycle = 0; cycle < 8; cycle++)
                    {
                        List<VenueNightFxPlacement> first = VenueNightFxPlanner.BuildCyclePlacements(tier, night, cycle);
                        List<VenueNightFxPlacement> second = VenueNightFxPlanner.BuildCyclePlacements(tier, night, cycle);
                        Assert.AreEqual(2, first.Count);
                        Assert.AreEqual(first.Count, second.Count);
                        int pulseCount = 0;
                        int tokenCount = 0;
                        for (int i = 0; i < first.Count; i++)
                        {
                            VenueNightFxPlacement a = first[i];
                            VenueNightFxPlacement b = second[i];
                            Assert.AreEqual(a.Kind, b.Kind);
                            Assert.AreEqual(a.WorldX, b.WorldX, 0.0001f);
                            Assert.AreEqual(a.WorldY, b.WorldY, 0.0001f);
                            Assert.AreEqual(a.Scale, b.Scale, 0.0001f);
                            Assert.AreEqual(a.Alpha, b.Alpha, 0.0001f);
                            Assert.AreEqual(a.SortingOrder, b.SortingOrder);
                            Assert.Less(a.SortingOrder, VenueSorting.UiCanvasOrder);
                            Assert.That(a.WorldX, Is.InRange(layout.MinX - 0.1f, layout.MaxX + 0.1f),
                                "VFX dünya X'i mekân sınırında: " + tier + " cycle " + cycle);
                            Assert.That(a.WorldY, Is.InRange(layout.MinY - 0.1f, layout.MaxY + VenueNightFxPlanner.TokenLift + 0.1f),
                                "VFX dünya Y'si mekân sınırında: " + tier + " cycle " + cycle);
                            if (a.Kind == VenueNightFxKind.LightPulse)
                            {
                                pulseCount++;
                                Assert.AreEqual(VenueNightFxPlanner.PulseSortingOrder, a.SortingOrder);
                                Assert.AreEqual(VenueNightFxPlanner.PulseScale, a.Scale, 0.0001f);
                            }
                            else
                            {
                                tokenCount++;
                                Assert.AreEqual(VenueNightFxPlanner.TokenSortingOrder, a.SortingOrder);
                                if (a.Kind == VenueNightFxKind.Coin)
                                {
                                    sawCoin = true;
                                    Assert.AreEqual(VenueNightFxPlanner.CoinScale, a.Scale, 0.0001f);
                                }
                                else
                                {
                                    sawBetslip = true;
                                    Assert.AreEqual(VenueNightFxPlanner.BetslipScale, a.Scale, 0.0001f);
                                }
                            }
                        }
                        Assert.AreEqual(1, pulseCount, "Her döngüde tek ışık nabzı.");
                        Assert.AreEqual(1, tokenCount, "Her döngüde tek jeton.");
                    }
                    Assert.IsTrue(sawCoin && sawBetslip, "Para ve bahis fişi dönüşümlü kullanılmalı.");
                }
            }
        }
    }
}
