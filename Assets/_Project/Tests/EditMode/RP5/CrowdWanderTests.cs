using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FP-1b ambient kalabalık gezinme ve idle testleri: deterministik bekleme
    /// süresi (3–9 sn; Reduce Motion'da 2× → sıklık yarıya), aynı anda en fazla
    /// ~%40 yürüyen grup, deterministik hedef seçimi, oda sınırları içinde
    /// eşya/dekor/çöp hücrelerinden arındırılmış hedefler (masa/slot yanı
    /// işaretli) ve oturur pozdaki ambient sprite'ların ayakta karşılığa
    /// çevrilmesi (açık zeminde havada oturma yok).
    /// </summary>
    [TestFixture]
    public class CrowdWanderTests
    {
        [Test]
        public void WanderBudgetKeepsAtMostFortyPercentWalking()
        {
            Assert.AreEqual(0, CrowdWanderMath.MaxWalkers(0));
            Assert.AreEqual(1, CrowdWanderMath.MaxWalkers(1));
            Assert.AreEqual(1, CrowdWanderMath.MaxWalkers(3));
            Assert.AreEqual(4, CrowdWanderMath.MaxWalkers(10));
            Assert.AreEqual(8, CrowdWanderMath.MaxWalkers(20));
            Assert.AreEqual(10, CrowdWanderMath.MaxWalkers(25));
            for (int n = 3; n <= 200; n++)
            {
                int max = CrowdWanderMath.MaxWalkers(n);
                int limit = (int)Math.Floor(n * CrowdWanderMath.MaxWalkingFraction);
                Assert.GreaterOrEqual(max, 1, "kalabalık varsa en az 1 yürüyücü olmalı: " + n);
                Assert.LessOrEqual(max, limit, "yürüyen oranı ~%40'ı aşmamalı: " + n);
            }
        }

        [Test]
        public void IdleTimerIsDeterministicThreeToNineSeconds_AndHalvesFrequencyInReduceMotion()
        {
            bool sawLow = false;
            bool sawHigh = false;
            for (int seed = 0; seed < 60; seed++)
            {
                for (int cycle = 0; cycle < 12; cycle++)
                {
                    float normal = CrowdWanderMath.IdleSeconds(seed, cycle, false);
                    float reduced = CrowdWanderMath.IdleSeconds(seed, cycle, true);
                    Assert.AreEqual(normal, CrowdWanderMath.IdleSeconds(seed, cycle, false), 0f);
                    Assert.AreEqual(reduced, CrowdWanderMath.IdleSeconds(seed, cycle, true), 0f);
                    Assert.That(normal, Is.InRange(CrowdWanderMath.IdleMinSeconds, CrowdWanderMath.IdleMaxSeconds));
                    Assert.AreEqual(normal * 2f, reduced, 0.0001f,
                        "Reduce Motion bekleme süresini iki katına çıkarıp gezinme sıklığını yarıya indirmeli");
                    if (normal < 4.5f) sawLow = true;
                    if (normal > 7.5f) sawHigh = true;
                }
            }
            Assert.IsTrue(sawLow && sawHigh, "tohum/çevrim farklı bekleme süreleri üretmeli");
            Assert.AreNotEqual(CrowdWanderMath.IdleSeconds(3, 0, false), CrowdWanderMath.IdleSeconds(4, 0, false));
            Assert.AreNotEqual(CrowdWanderMath.IdleSeconds(3, 0, false), CrowdWanderMath.IdleSeconds(3, 1, false));
        }

        [Test]
        public void TargetSelectionIsDeterministicInRange_AndAvoidsStayingPut()
        {
            Assert.AreEqual(-1, CrowdWanderMath.PickTargetIndex(5, 0, -1, 0));
            Assert.AreEqual(0, CrowdWanderMath.PickTargetIndex(5, 0, -1, 1));
            Assert.AreEqual(0, CrowdWanderMath.PickTargetIndex(5, 0, 0, 1));
            bool sawChange = false;
            for (int seed = 0; seed < 30; seed++)
            {
                for (int cycle = 0; cycle < 20; cycle++)
                {
                    int current = (seed + cycle) % 7;
                    int first = CrowdWanderMath.PickTargetIndex(seed, cycle, current, 7);
                    int second = CrowdWanderMath.PickTargetIndex(seed, cycle, current, 7);
                    Assert.AreEqual(first, second, "aynı tohum/çevrim aynı hedefi seçmeli");
                    Assert.That(first, Is.InRange(0, 6));
                    Assert.AreNotEqual(current, first, "figür aynı hedefte kalıp saymamalı");
                    int other = CrowdWanderMath.PickTargetIndex(seed, cycle, -1, 7);
                    if (other != first) sawChange = true;
                }
            }
            Assert.IsTrue(sawChange, "mevcut hedef dışlama seçimi etkilemeli");
        }

        [Test]
        public void CanStartWalk_RespectsBudget()
        {
            Assert.IsFalse(CrowdWanderMath.CanStartWalk(0, 0));
            Assert.IsTrue(CrowdWanderMath.CanStartWalk(0, 10));
            Assert.IsTrue(CrowdWanderMath.CanStartWalk(3, 10));
            Assert.IsFalse(CrowdWanderMath.CanStartWalk(4, 10));
            Assert.AreEqual(CrowdWanderMath.RetrySeconds, 0.75f, 0.0001f);
        }

        [Test]
        public void WanderTargets_StayInsideWalkableRoomCells_AvoidItemFootprints_AndIncludeItemSide()
        {
            VenueNightSnapshot snap = MakeSnapshotWithPlacement(VenueTier.Tier1);
            List<VenueWanderTarget> first = VenueCrowdPlanner.BuildAmbientWanderTargets(snap, VenueTier.Tier1);
            List<VenueWanderTarget> second = VenueCrowdPlanner.BuildAmbientWanderTargets(snap, VenueTier.Tier1);
            Assert.Greater(first.Count, 0, "gezinme hedefleri üretilmeli");
            Assert.AreEqual(first.Count, second.Count, "hedef listesi deterministik olmalı");

            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            RoomLayout main;
            Assert.IsTrue(layout.TryGetRoom(RoomKind.MainHall, out main));
            bool sawNearItem = false;
            for (int i = 0; i < first.Count; i++)
            {
                VenueWanderTarget a = first[i];
                VenueWanderTarget b = second[i];
                Assert.AreEqual(a.RoomKind, b.RoomKind);
                Assert.AreEqual(a.CellX, b.CellX);
                Assert.AreEqual(a.CellY, b.CellY);
                Assert.AreEqual(a.NearItem, b.NearItem);
                Assert.AreEqual(a.SortingOrder, b.SortingOrder);
                Assert.AreEqual(a.WorldX, b.WorldX, 0.0001f);
                Assert.AreEqual(a.WorldY, b.WorldY, 0.0001f);
                Assert.AreEqual(RoomKind.MainHall, a.RoomKind);
                Assert.That(a.CellX, Is.InRange(0, main.Width - 1));
                Assert.That(a.CellY, Is.InRange(0, main.Height - 1));

                // Eşya footprint'i (2..3, 1..2) ve çöp hücresi (5,5) hedef olamaz.
                bool inPlacement = a.CellX >= 2 && a.CellX <= 3 && a.CellY >= 1 && a.CellY <= 2;
                Assert.IsFalse(inPlacement, "hedef eşyanın üstünde olmamalı: " + a.CellX + "," + a.CellY);
                Assert.IsFalse(a.CellX == 5 && a.CellY == 5, "çöp hücresine hedef seçilmemeli");

                // Jitter hücre merkezini aynı ızgara hücresinde bırakmalı.
                float gx, gy;
                IsometricGridMath.WorldToGrid(a.WorldX, a.WorldY, out gx, out gy);
                Assert.AreEqual(main.GridX + a.CellX, (int)Math.Round(gx));
                Assert.AreEqual(main.GridY + a.CellY, (int)Math.Round(gy));
                if (a.NearItem) sawNearItem = true;
            }
            Assert.IsTrue(sawNearItem, "oyun masası/slot yanındaki hedefler işaretlenmeli");
            Assert.IsTrue(CrowdWanderMath.CanStartWalk(0, first.Count));
        }

        [Test]
        public void SeatedPoseAmbientSprites_AreConvertedToStanding_NoFloatingSeatedOnOpenFloor()
        {
            string[] seatedKeys =
            {
                "chr_guest_p12_lean_01",
                "chr_guest_p12_cheer_01",
                "chr_guest_p12_sad_01",
                VenueCrowdPlanner.SeatedToastSpriteKey,
                VenueCrowdPlanner.SeatedLadySpriteKey,
                VenueCrowdPlanner.SeatedGuestP12SpriteKey,
                VenueCrowdPlanner.CustomerGamblerSitSpriteKey,
                VenueCrowdPlanner.CustomerTouristSitSpriteKey
            };
            for (int i = 0; i < seatedKeys.Length; i++)
            {
                string key = seatedKeys[i];
                Assert.IsTrue(VenueCrowdPlanner.IsSeatedPoseSpriteKey(key), "oturur poz tanınmalı: " + key);
                string standing = VenueCrowdPlanner.StandingGuestSpriteKeyFor(key, 5, VenueTier.Tier1, i);
                Assert.IsFalse(VenueCrowdPlanner.IsSeatedPoseSpriteKey(standing), "ayakta karşılık oturur poz olmamalı");
                Assert.IsTrue(standing.StartsWith("chr_customer_") || standing.StartsWith("chr_guest_"),
                    "ayakta karşılık misafir sprite'ı olmalı: " + standing);
                Assert.AreEqual(standing, VenueCrowdPlanner.StandingGuestSpriteKeyFor(key, 5, VenueTier.Tier1, i),
                    "dönüşüm deterministik olmalı");
            }
            Assert.AreEqual("chr_customer_gambler_01", VenueCrowdPlanner.StandingGuestSpriteKeyFor(
                VenueCrowdPlanner.CustomerGamblerSitSpriteKey, 5, VenueTier.Tier1, 0));
            Assert.AreEqual("chr_guest_p11_stand_chips_01", VenueCrowdPlanner.StandingGuestSpriteKeyFor(
                "chr_guest_p12_lean_01", 5, VenueTier.Tier1, 0));
            Assert.AreEqual("chr_customer_gambler_01", VenueCrowdPlanner.StandingGuestSpriteKeyFor(
                "chr_customer_gambler_01", 5, VenueTier.Tier1, 0), "ayakta sprite değişmeden kalmalı");

            VenueTier[] tiers = { VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3 };
            for (int t = 0; t < tiers.Length; t++)
            {
                VenueNightSnapshot snap = MakeSnapshotWithPlacement(tiers[t]);
                for (int night = 1; night <= 6; night++)
                {
                    List<VenueAmbientAssignment> list =
                        VenueCrowdPlanner.BuildAmbientAssignments(snap, tiers[t], night, 11);
                    // #171: ambient sayısı odadaki boş zemin kapasitesiyle sınırlanır (istenen üst sınırdır).
                    Assert.Greater(list.Count, 0, "ambient kalabalık boş olmamalı");
                    Assert.LessOrEqual(list.Count, 11, "ambient sayısı istenen değeri aşmamalı");
                    for (int i = 0; i < list.Count; i++)
                    {
                        VenueAmbientAssignment a = list[i];
                        Assert.IsFalse(VenueCrowdPlanner.IsSeatedPoseSpriteKey(a.SpriteKey),
                            "açık zeminde oturur poz ambient sprite olmamalı: " + a.SpriteKey);
                        Assert.AreNotEqual(RoomKind.None, a.RoomKind, "ambient ataması odasını taşımalı");
                    }
                }
            }
        }

        private static VenueNightSnapshot MakeSnapshotWithPlacement(VenueTier tier)
        {
            var venue = new VenueInstanceState();
            venue.Tier = tier;
            var room = new RoomInstanceState();
            room.RoomDefinitionId = VenueLayoutDefaults.MainHallId;
            room.Kind = RoomKind.MainHall;
            room.GridWidth = 10;
            room.GridHeight = 8;
            var placement = new ItemPlacementState();
            placement.PlacementId = "p_table";
            placement.ItemDefinitionId = "hilo_table";
            placement.GameKind = GameKind.HiLo;
            placement.GridX = 2;
            placement.GridY = 1;
            placement.WidthCells = 2;
            placement.HeightCells = 2;
            room.Placements.Add(placement);
            room.BlockedCells.Add(new GridCellState { X = 5, Y = 5 });
            venue.Rooms.Add(room);
            var snap = new VenueNightSnapshot();
            snap.Tier = tier;
            snap.Venue = venue;
            return snap;
        }
    }
}
