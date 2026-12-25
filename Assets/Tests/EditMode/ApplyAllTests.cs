using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Seçili eşyanın rengi ve kuralı tek tıkla aynı türün hepsine verilir (#440).
    public class ApplyAllTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        BuildController oldBuild, build;
        Game g;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            ItemNames.Register();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            foreach (var o in new Component[] { build, crowd, world }) Object.DestroyImmediate(o.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        /// Kulüpte bir gündüz, salonda verilen eşyalar. Numaraları 1'den başlar.
        void Hall(params string[] types)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar: rengi değişen eşyanın eski şekli
            g = Game.Open(new ItemShop(), new Shop());
            g.NewGame();
            g.MoveIn(new VenueData { tier = 2, name = "Club", hall = Layout(types) }, 0);
            g.Set(Stat.Cash, 500, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
        }
        static LayoutData Layout(string[] types)
        {
            var l = new LayoutData();
            foreach (var t in types) { var d = Catalog.Get(t).NewData(); (d.id, d.x, d.z) = (l.nextId, l.nextId * 4 - 10, 0); l.nextId++; l.items.Add(d); }
            return l;
        }
        ItemData It(int id) => world.data.items.Find(i => i.id == id);
        void Pick(int id) => build.Select(world.items[id]);
        void Paint(int id, int a, int b) { Pick(id); build.Edit(d => (d.colA, d.colB) = (a, b), "a"); }
        void Rule(int id, int rule) { Pick(id); build.Edit(d => HouseEdge.SetRule(d, rule), "rule"); }
        List<(int, int, int)> Looks(string type) => world.data.items.Where(i => i.type == type).Select(i => (i.colA, i.colB, HouseEdge.RuleOf(i))).ToList();

        [Test] public void One_click_changes_every_roulette_and_one_undo_brings_them_back()
        {
            Hall("roulette", "roulette", "roulette");
            Paint(2, 1, 1); Paint(3, 3, 2); Paint(1, 2, 4); Rule(1, 1);
            var before = Looks("roulette");
            CollectionAssert.AreEqual(new[] { (2, 4, 1), (1, 1, 0), (3, 2, 0) }, before);

            Assert.IsTrue(build.HasTwins);
            Assert.AreEqual(2, build.ApplyToAll());
            CollectionAssert.AreEqual(new[] { (2, 4, 1), (2, 4, 1), (2, 4, 1) }, Looks("roulette"));
            Assert.AreEqual(HouseEdge.Edge(It(1)), HouseEdge.Edge(world.items[3].data), "salondaki masa da değişti");

            world.Undo(); CollectionAssert.AreEqual(before, Looks("roulette"));
            world.Redo(); CollectionAssert.AreEqual(new[] { (2, 4, 1), (2, 4, 1), (2, 4, 1) }, Looks("roulette"));
        }

        [Test] public void Only_colour_and_rule_change_and_only_on_the_same_type()
        {
            Hall("roulette", "roulette", "blackjack");
            var two = It(2); (two.rot, two.wear, two.broken, two.variant) = (90, 40, true, 1);
            Paint(1, 2, 4); Rule(1, 1);
            var want = It(2).Clone(); (want.colA, want.colB, want.variant) = (2, 4, It(1).variant); HouseEdge.SetRule(want, 1);
            string card = JsonUtility.ToJson(It(3));
            Assert.AreEqual(1, build.ApplyToAll());
            Assert.AreEqual(JsonUtility.ToJson(want), JsonUtility.ToJson(It(2)));
            Assert.AreEqual(card, JsonUtility.ToJson(It(3)));
        }

        [Test] public void Machines_share_their_payout()
        {
            Hall("rocket", "rocket");
            Pick(1); build.Edit(d => HouseEdge.SetPayout(d, 93), "rule");
            Assert.AreEqual(1, build.ApplyToAll());
            Assert.AreEqual(93, HouseEdge.PayoutOf(It(2)));
        }

        [Test] public void It_costs_nothing()
        {
            Hall("roulette", "roulette", "roulette");
            Paint(1, 2, 4); Rule(1, 1); Assert.AreEqual(2, build.ApplyToAll());
            g.Venue.hall = world.data; g.Find<Shop>().Settle(); Assert.AreEqual(500, g.Cash);
            world.Undo(); g.Venue.hall = world.data; g.Find<Shop>().Settle(); Assert.AreEqual(500, g.Cash);
        }

        [Test] public void Nothing_to_change_leaves_no_undo_step()
        {
            Hall("roulette", "roulette");
            Pick(1); HouseEdge.SetRule(It(2), HouseEdge.RuleOf(It(1))); // seçilmemiş kural ile aynısının seçilmişi birdir
            Assert.IsTrue(build.HasTwins); Assert.IsEmpty(build.Twins());
            Assert.AreEqual(0, build.ApplyToAll()); Assert.IsFalse(world.CanUndo);
        }

        /// Art arda renk denemek tek adım sayılır. Araya toplu değişiklik girince yeni renk ayrı adımdır.
        [Test] public void A_quick_recolour_afterwards_is_its_own_step()
        {
            Hall("roulette", "roulette");
            Paint(1, 2, 4); build.ApplyToAll(); Paint(1, 3, 4);
            world.Undo(); CollectionAssert.AreEqual(new[] { (2, 4, 0), (2, 4, 0) }, Looks("roulette"));
        }

        [Test] public void The_button_needs_a_twin_and_something_to_give()
        {
            Hall("roulette", "blackjack", "tv", "tv", "sofa", "sofa");
            Assert.IsFalse(build.HasTwins, "seçili eşya yok");
            Pick(1); Assert.IsFalse(build.HasTwins, "tek rulet");
            Pick(5); Assert.IsTrue(build.HasTwins, "kanepenin de rengi var");
            world.data.items.FindAll(i => i.type == "tv").ForEach(i => { Pick(i.id); Assert.IsFalse(build.HasTwins, "televizyonun ayarı yok"); });
        }

        [Test] public void Not_at_night_nor_with_an_item_in_hand()
        {
            Hall("roulette", "roulette");
            Paint(1, 2, 4);
            build.mode = BuildController.Mode.Move; Assert.IsFalse(build.HasTwins); Assert.AreEqual(0, build.ApplyToAll());
            build.mode = BuildController.Mode.Idle; Assert.IsTrue(build.HasTwins);
            g.OpenNight(); Assert.IsFalse(build.HasTwins); Assert.AreEqual(0, build.ApplyToAll());
            Assert.AreEqual(0, It(2).colA);
        }

        [Test] public void Old_modes_do_not_have_it()
        {
            world.Apply(Layout(new[] { "roulette", "roulette" }), false);
            Assert.IsFalse(GameMode.HouseEdge);
            Pick(1); It(1).colA = 3;
            Assert.IsFalse(build.HasTwins); Assert.AreEqual(0, build.ApplyToAll()); Assert.AreEqual(0, It(2).colA);
        }

        /// Karışık slotun rengi yoktur, paneli de göstermez: gizli renk öbürlerine geçmesin.
        [Test] public void Mixed_slots_do_not_give_a_colour()
        {
            Hall("slot", "slot");
            It(2).variant = 0; Pick(1); build.Edit(d => (d.colA, d.variant) = (3, 4), "var"); build.Edit(d => HouseEdge.SetPayout(d, 87), "rule");
            Assert.AreEqual(1, build.ApplyToAll());
            Assert.AreEqual((0, 87, 4), (It(2).colA, HouseEdge.PayoutOf(It(2)), It(2).variant));
        }

        /// Yalnız oyunu değişen slot da öbürlerine kopyalanır (#541). Klozet lavabo olmaz.
        [Test] public void Slots_share_their_game()
        {
            Hall("slot", "slot");
            It(1).variant = It(2).variant = 4; Pick(1); Assert.IsEmpty(build.Twins());
            build.Edit(d => d.variant = 1, "var"); Assert.AreEqual(1, build.Twins().Count);
            Assert.AreEqual(1, build.ApplyToAll()); Assert.AreEqual(1, It(2).variant); Assert.IsEmpty(build.Twins());
            world.Undo(); Assert.AreEqual((1, 4), (It(1).variant, It(2).variant));

            Hall("wc", "wc"); It(2).variant = 1 - It(1).variant;
            Pick(1); Assert.IsEmpty(build.Twins());
        }

        [TestCase("roulette", "roulette tables")] [TestCase("fortune", "wheels of fortune")] [TestCase("slot", "slot machines")] [TestCase("wc", "sinks and toilets")]
        [TestCase("barshelf", "bottle shelves")] [TestCase("jukebox", "jukeboxes")] [TestCase("dice", "giant dice")] [TestCase("suits", "card suits")] [TestCase("sofa", "sofas")]
        public void The_name_on_the_button_is_plural(string type, string name) => Assert.AreEqual(name, ItemNames.Plural(Catalog.Get(type).NewData()));
    }
}
