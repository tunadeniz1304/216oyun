using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Place = Casino.Tycoon.CityDrawing.Place;

namespace Casino.Tests
{
    /// Haritada mahallelerin blokları (#900): komşular birbirine benzemez, altı bina yerinde kalır.
    public class CityBlocksTests
    {
        [Test] public void The_six_buildings_did_not_move()
        {
            var was = new Dictionary<Place, Vector2>
            {
                [Place.BackRoom] = new(531.2f, 661.2f), [Place.Nightclub] = new(578.8f, 252.4f), [Place.Casino] = new(1228.4f, 491.8f),
                [Place.HarborRival] = new(371.6f, 441.4f), [Place.MarketRival] = new(1021.2f, 252.4f), [Place.CoastRival] = new(934.4f, 666.8f),
            };
            foreach (var (at, spot) in was) Assert.Less(Vector2.Distance(CityDrawing.Top(at), spot), 1, $"{at}: {CityDrawing.Top(at)}");
        }

        [TestCase(District.Harbor)] [TestCase(District.Market)] [TestCase(District.Coast)]
        public void Every_district_has_five_kinds_of_blocks_and_neighbours_differ(District home)
        {
            var mine = CityDrawing.Blocks().Where(b => b.home == home).ToList();
            Assert.AreEqual(5, mine.Select(b => b.look).Distinct().Count());
            foreach (var a in mine)
                foreach (var b in mine)
                    if (a.at != b.at && Mathf.Max(Mathf.Abs(a.at.x - b.at.x), Mathf.Abs(a.at.y - b.at.y)) < 5) Assert.AreNotEqual(a.look, b.look, $"{home}: {a.at} ile {b.at} aynı");
        }

        [Test] public void Nothing_is_built_on_the_blocks_of_the_six_buildings()
        {
            foreach (Place at in System.Enum.GetValues(typeof(Place)))
                foreach (var b in CityDrawing.Blocks())
                    Assert.Greater(Vector2.Distance(CityDrawing.At(b.at.x, b.at.y), Foot(at)), 30, $"{at}: {b.at}");
        }

        /// Binanın durduğu yerin ortası: tabelanın yeri eksi bina boyu.
        static Vector2 Foot(Place at) => CityDrawing.Top(at) + new Vector2(0, 28 * at switch { Place.BackRoom => 1.9f, Place.HarborRival => 2.1f, Place.Casino => 5.1f, Place.CoastRival => 4.1f, _ => 2.4f });
    }
}
