using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// HE-51: gelir dilimi → masadan HUD nakit çipine uçuş isteği eşlemesi (saf).
    /// </summary>
    public class CoinFlyPlanTests
    {
        private static VenueSeatSlot Table(string id, float x, float y, bool active = true, bool game = true)
        {
            return new VenueSeatSlot
            {
                PlacementId = id,
                IsGame = game,
                IsActiveGame = active,
                CenterX = x,
                CenterY = y
            };
        }

        private static NightSliceResult Slice(int index, int gross)
        {
            return new NightSliceResult { SliceIndex = index, GrossRevenueThisSlice = gross };
        }

        private static List<TableCoinFlight> Night(int[] grossBySlice, IList<VenueSeatSlot> tables)
        {
            var all = new List<TableCoinFlight>();
            for (int i = 0; i < grossBySlice.Length; i++)
            {
                all.AddRange(CoinFlyPlan.ForSlice(Slice(i, grossBySlice[i]), tables));
            }
            return all;
        }

        [Test]
        public void OneTable_EveryRevenueSliceMakesOneFlight_WithItsTableAndAmount()
        {
            var tables = new List<VenueSeatSlot> { Table("hilo", 1.5f, -2f) };
            int[] gross = { 24, 31, 18, 40 };

            List<TableCoinFlight> flights = Night(gross, tables);

            Assert.AreEqual(gross.Length, flights.Count, "N gelir dilimi N uçuş isteği üretmeli");
            for (int i = 0; i < gross.Length; i++)
            {
                Assert.AreEqual(i, flights[i].SliceIndex);
                Assert.AreEqual("hilo", flights[i].PlacementId);
                Assert.AreEqual(gross[i], flights[i].Amount);
                Assert.AreEqual(new Vector2(1.5f, -2f), flights[i].TableCenter);
            }
        }

        [Test]
        public void ManyTables_EachSliceFliesFromEveryTable_AndAmountsSumToTheSlice()
        {
            var tables = new List<VenueSeatSlot> { Table("a", 0f, 0f), Table("b", 1f, -1f), Table("c", 2f, -2f) };
            int[] gross = { 100, 7, 301, 50 };

            for (int s = 0; s < gross.Length; s++)
            {
                List<TableCoinFlight> flights = CoinFlyPlan.ForSlice(Slice(s, gross[s]), tables);
                Assert.AreEqual(tables.Count, flights.Count);
                int sum = 0;
                for (int i = 0; i < flights.Count; i++)
                {
                    Assert.AreEqual(tables[i].PlacementId, flights[i].PlacementId);
                    Assert.AreEqual(new Vector2(tables[i].CenterX, tables[i].CenterY), flights[i].TableCenter);
                    Assert.AreEqual(TableLifeMath.RevenueShare(i, tables.Count, gross[s]), flights[i].Amount,
                        "tutar masa üstündeki etiketle aynı olmalı");
                    sum += flights[i].Amount;
                }
                Assert.AreEqual(gross[s], sum, "masaların toplamı dilim gelirine eşit olmalı");
            }
        }

        [Test]
        public void SlicesWithoutRevenue_AndMissingInput_MakeNoFlight()
        {
            var tables = new List<VenueSeatSlot> { Table("a", 0f, 0f), Table("b", 1f, -1f) };
            Assert.AreEqual(0, CoinFlyPlan.ForSlice(Slice(0, 0), tables).Count);
            Assert.AreEqual(0, CoinFlyPlan.ForSlice(Slice(0, -20), tables).Count);
            Assert.AreEqual(0, CoinFlyPlan.ForSlice(null, tables).Count);
            Assert.AreEqual(0, CoinFlyPlan.ForSlice(Slice(0, 50), null).Count);
            Assert.AreEqual(0, CoinFlyPlan.ForSlice(Slice(0, 50), new List<VenueSeatSlot>()).Count);
            Assert.AreEqual(1, CoinFlyPlan.ForSlice(Slice(0, 1), tables).Count, "payı $0 olan masadan para uçmaz");
            Assert.AreEqual(0, CoinFlyPlan.TablesFor(null, null).Count);
        }

        [Test]
        public void OnlyTablesWorkingTonightAreSources_InTheSameOrder()
        {
            var slots = new List<VenueSeatSlot>
            {
                Table("krupiyesiz", 0f, 0f, active: false),
                Table("a", 1f, 0f),
                Table("bar", 2f, 0f, game: false),
                null,
                Table("b", 3f, 0f)
            };

            List<VenueSeatSlot> tables = CoinFlyPlan.ActiveTables(slots);

            Assert.AreEqual(2, tables.Count);
            Assert.AreEqual("a", tables[0].PlacementId);
            Assert.AreEqual("b", tables[1].PlacementId);
            Assert.AreEqual(0, CoinFlyPlan.ActiveTables(null).Count);
        }

        [Test]
        public void CoinCount_FollowsAmount_AndStaysUnderSliceLimit()
        {
            Assert.AreEqual(CoinFlyMath.CoinCountFor(40), CoinFlyPlan.CoinsFor(40, 1));
            Assert.AreEqual(0, CoinFlyPlan.CoinsFor(0, 3));
            Assert.AreEqual(0, CoinFlyPlan.CoinsFor(40, 0));
            for (int tables = 1; tables <= CoinFlyPlan.MaxSliceCoins; tables++)
            {
                int perTable = CoinFlyPlan.CoinsFor(5000, tables);
                Assert.GreaterOrEqual(perTable, 1, "her masadan en az bir jeton uçmalı");
                Assert.LessOrEqual(perTable * tables, CoinFlyPlan.MaxSliceCoins);
            }
        }

        [Test]
        public void GainLabel_RisesOnceAndStandsStillWithReduceMotion()
        {
            float previous = -1f;
            for (int i = 0; i <= 10; i++)
            {
                float rise = CoinFlyMath.GainLabelRiseAt(i / 10f, false);
                Assert.Greater(rise, previous);
                Assert.AreEqual(0f, CoinFlyMath.GainLabelRiseAt(i / 10f, true));
                previous = rise;
            }
            Assert.AreEqual(0f, CoinFlyMath.GainLabelRiseAt(0f, false), 0.0001f);
            Assert.AreEqual(CoinFlyMath.GainLabelRise, CoinFlyMath.GainLabelRiseAt(1f, false), 0.0001f);
        }
    }
}
