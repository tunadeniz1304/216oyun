using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Her mekânın yalnız kendine ait oyunları (#1009).
    public class VenueDefsTests
    {
        Game g;
        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            ItemPacks.Reset();
            ItemNames.Register();
        }
        [TearDown] public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
            ItemPacks.Reset();
            ItemNames.Register();
        }

        void Open(int tier)
        {
            Game.Close();
            g = Game.Open(new ItemShop(), new NightShift(), new Storage());
            g.NewGame(1009);
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 50000, "test");
        }
        static string[] Sold() => HouseEdge.Games.Where(x => Catalog.Get(x.key) is { } d && GameMode.InShop(d) && !GameMode.Locked(d)).Select(x => x.name).ToArray();

        static readonly string[][] Only =
        {
            new[] { "High card", "Under and over 7", "Tombala" },
            new[] { "Sic Bo", "Three card poker", "Coin pusher", "Bingo" },
            new[] { "Baccarat", "Craps", "Electronic roulette" }
        };

        [Test] public void Each_venue_sells_its_own_games_and_the_others_do_not([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            var sold = Sold();
            for (int t = 1; t <= 3; t++)
                foreach (string name in Only[t - 1])
                {
                    if (t == tier) CollectionAssert.Contains(sold, name);
                    else CollectionAssert.DoesNotContain(sold, name, $"{t}. mekânın oyunu {tier}. mekânda");
                }
            var only = VenueDefs.Of(tier).only.Select(k => HouseEdge.Of(k).name).ToArray();
            CollectionAssert.IsSubsetOf(Only[tier - 1], only);
            Assert.GreaterOrEqual(only.Length, 2);
            CollectionAssert.IsSubsetOf(VenueDefs.Of(tier).only, VenueDefs.Of(tier).games, "açılanların içindedir");
        }

        [Test] public void The_old_games_open_where_they_always_did()
        {
            var first = new[] { "Hi-Lo", "Street craps" };
            var club = new[] { "Slots", "Wheel of fortune", "Roulette", "Blackjack", "Rocket", "Mines", "Plinko", "Derby machine" };
            var casino = new[] { "Video poker", "Poker" };
            Open(1);
            CollectionAssert.IsSubsetOf(first, Sold());
            CollectionAssert.IsNotSubsetOf(club, Sold());
            Open(2);
            CollectionAssert.IsSubsetOf(first.Concat(club), Sold());
            Assert.IsFalse(Sold().Intersect(casino).Any());
            Open(3);
            CollectionAssert.IsSubsetOf(first.Concat(club).Concat(casino), Sold());
        }

        [Test] public void The_next_venue_shows_as_locked_not_missing()
        {
            Open(1);
            var sicbo = Catalog.Get(SicBoPack.Id);
            Assert.IsTrue(GameMode.InShop(sicbo));
            Assert.IsTrue(GameMode.Locked(sicbo));
            Assert.AreEqual("Opens at venue 2", GameMode.LockReason(sicbo));
            Open(3);
            Assert.IsFalse(GameMode.InShop(sicbo), "geride kalan oyun kilitli bile görünmez");
        }

        [Test] public void A_table_brought_along_still_plays_but_cannot_be_copied()
        {
            Open(2);
            var d = Catalog.Get("highcard").NewData();
            d.id = 5;
            g.Venue.hall.items.Add(d);
            Assert.IsNull(g.OutOfUse(d));
            Assert.AreEqual(500, ItemStats.Price(d), "satış değeri durur");
            Assert.Greater(g.Find<NightShift>().Plan().tables.Single().seats, 0);
            Assert.AreEqual("Not sold in this venue", ItemShop.WhyNoCopy(d));
            Assert.IsNull(ItemShop.WhyNoCopy(Catalog.Get("hilo").NewData()));
            Open(1);
            Assert.IsNull(ItemShop.WhyNoCopy(d));
        }

        [Test] public void The_cheapest_table_is_one_that_is_really_sold([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            int cheapest = HouseEdge.Games.Where(x => HouseEdge.NeedsDealer(x.key) && Sold().Contains(x.name)).Min(x => ItemStats.Price(Catalog.Get(x.key).NewData(), tier));
            Assert.AreEqual(cheapest, ItemStats.CheapestTable(tier));
        }

        class LateGame : GamePack
        {
            public LateGame() { }
            public override string Key => "zzlate";
            public override string EnglishName => "Late game";
            public override int Venue => 3;
            public override HouseEdge.GameInfo MakeGame() => new()
            {
                pace = 2, stake = .1f, rules = new HouseEdge.Rule[] { new() { name = "Standard", edge = .05f } }, wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
            };
        }
        [Test] public void The_list_fills_itself_and_a_missing_game_is_no_error()
        {
            ItemPacks.Use();
            for (int t = 1; t <= 3; t++) Assert.IsEmpty(VenueDefs.Of(t).only, "paket yoksa liste boş");
            Assert.IsFalse(VenueDefs.LeftBehind("racebook", 3), "daha gelmemiş oyun");
            ItemPacks.Use(new LateGame());
            CollectionAssert.AreEqual(new[] { "zzlate" }, VenueDefs.Of(3).only);
            CollectionAssert.Contains(VenueDefs.Of(3).games, "zzlate");
            Assert.IsEmpty(VenueDefs.Of(2).only);
        }

        [Test] public void Old_modes_have_no_such_list()
        {
            GameMode.OldMenu = true;
            for (int t = 1; t <= 3; t++) Assert.IsEmpty(VenueDefs.Of(t).only);
        }
    }
}
