using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Deneme paketi: dükkânda çıkan, konabilen ve kaydedilen küçük bir eşya.
    public class TrialStoolPack : ItemPack
    {
        public const string Id = "trialstool";
        public const string En = "Trial stool";
        public const int Tier = 1, Cost = 100, Comfort = 1;
        public override string Key => Id;
        public override string EnglishName => En;
        public override int Venue => Tier;
        public override ItemDef MakeCard() => new()
        {
            cat = "Oturma",
            a = new Swatch("Kumaş", Palette.Fabrics),
            build = Shapes.StoolItem
        };
        public override ItemStat MakeStats() => new() { price = Cost, nightly = 0, appeal = 0, comfort = Comfort };
    }

    /// İkinci deneme paketi: 2. mekânda açılır, sıranın anahtara göre olduğunu da sınar.
    public class TrialMatPack : ItemPack
    {
        public const string Id = "aatrial";
        public const string En = "Trial mat";
        public const int Tier = 2, Cost = 50;
        public override string Key => Id;
        public override string EnglishName => En;
        public override int Venue => Tier;
        public override ItemDef MakeCard() => new()
        {
            cat = "Oturma",
            a = new Swatch("Kumaş", Palette.Fabrics),
            build = Shapes.StoolItem
        };
        public override ItemStat MakeStats() => new() { price = Cost, nightly = 0, comfort = 1 };
    }

    /// Yalnız sıralama denemesi için: parametresiz kurucusu yok, kendiliğinden bulunmaz.
    public class KeyedPack : ItemPack
    {
        readonly string key;
        public KeyedPack(string key) => this.key = key;
        public override string Key => key;
        public override string EnglishName => "Keyed " + key;
        public override int Venue => 0;
        public override ItemDef MakeCard() => new() { cat = "Oturma", build = Shapes.StoolItem };
        public override ItemStat MakeStats() => new() { price = 0 };
    }

    public class ItemPackTests
    {
        World oldWorld, world;

        [SetUp] public void Up()
        {
            oldWorld = World.I;
            ItemPacks.Reset();
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            world = null;
            World.I = oldWorld;
            ItemPacks.Reset();
            ItemNames.Register();
            GameMode.OldMenu = false;
            Lang.English = true;
        }

        [Test] public void Packs_are_found_and_sorted_the_same_way_on_every_machine()
        {
            var found = ItemPacks.Discover(typeof(ItemPackTests).Assembly);
            var keys = found.Select(p => p.Key).ToList();
            CollectionAssert.Contains(keys, TrialStoolPack.Id);
            CollectionAssert.Contains(keys, TrialMatPack.Id);
            CollectionAssert.AreEqual(keys.OrderBy(k => k, StringComparer.Ordinal).ToList(), keys);
            CollectionAssert.AreEqual(keys, ItemPacks.Discover(typeof(ItemPackTests).Assembly).Select(p => p.Key).ToList());

            var shuffled = new ItemPack[] { new KeyedPack("z"), new KeyedPack("a"), new KeyedPack("m") };
            var first = ItemPacks.Sort(shuffled).Select(p => p.Key).ToArray();
            var second = ItemPacks.Sort(shuffled.Reverse()).Select(p => p.Key).ToArray();
            CollectionAssert.AreEqual(new[] { "a", "m", "z" }, first);
            CollectionAssert.AreEqual(first, second);
            Assert.Throws<InvalidOperationException>(() => ItemPacks.Sort(new ItemPack[] { new KeyedPack("same"), new KeyedPack("same") }));
        }

        [Test] public void Catalog_ItemStats_and_ItemNames_find_a_pack_themselves()
        {
            ItemPacks.Use();
            var before = Catalog.All.Select(d => d.key).ToList();
            var beforeStats = ItemStats.All.Select(r => r.key).ToList();
            ItemPacks.Use(new TrialStoolPack(), new TrialMatPack());
            ItemNames.Register();

            var def = Catalog.Get(TrialStoolPack.Id);
            Assert.IsNotNull(def);
            Assert.AreEqual(TrialStoolPack.En, def.name);
            Assert.AreEqual("Oturma", def.cat);
            Assert.IsTrue(def.houseEdge);
            var stat = ItemStats.Of(TrialStoolPack.Id);
            Assert.IsNotNull(stat);
            Assert.AreEqual(TrialStoolPack.Cost, stat.price);
            Assert.AreEqual(TrialStoolPack.Tier, stat.venue);
            Assert.AreEqual(TrialStoolPack.Cost, ItemStats.Price(def.NewData()));
            Assert.AreEqual(TrialStoolPack.Comfort, ItemStats.Value(def.NewData(), Mod.Comfort));
            Assert.AreEqual(TrialMatPack.Tier, ItemStats.Of(TrialMatPack.Id).venue);

            Assert.IsTrue(ItemNames.Words.Any(w => w.tr == TrialStoolPack.En && w.en == TrialStoolPack.En));
            Assert.AreEqual(TrialStoolPack.En, Lang.T(def.name));
            Assert.AreEqual("trial stool", ItemNames.InText(def.NewData()));

            // Var olan eşyalar yerinde kalır, paketler sona eklenir ve anahtara göre sıralanır.
            CollectionAssert.AreEqual(before, Catalog.All.Take(before.Count).Select(d => d.key).ToList());
            CollectionAssert.AreEqual(beforeStats, ItemStats.All.Take(beforeStats.Count).Select(r => r.key).ToList());
            CollectionAssert.AreEqual(new[] { TrialMatPack.Id, TrialStoolPack.Id }, Catalog.All.Skip(before.Count).Select(d => d.key).ToArray());
        }

        [Test] public void Old_modes_never_see_pack_items()
        {
            ItemPacks.Use(new TrialStoolPack());
            GameMode.OldMenu = true;
            CollectionAssert.DoesNotContain(Catalog.All.Select(d => d.key).ToList(), TrialStoolPack.Id);
            Assert.IsFalse(Catalog.All.Exists(d => d.houseEdge));
        }

        [Test] public void Trial_pack_item_shows_in_the_shop_can_be_placed_and_comes_back_from_a_save()
        {
            ItemPacks.Use(new TrialStoolPack(), new TrialMatPack());
            var shop = new Shop();
            var g = Make.Day(shop, new ItemShop());
            var def = Catalog.Get(TrialStoolPack.Id);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            var locked = Catalog.Get(TrialMatPack.Id);
            Assert.IsTrue(GameMode.InShop(locked));
            Assert.IsTrue(GameMode.Locked(locked), "2. mekânda açılan paket eşyası 1. mekânda kilitli");

            world = World.I = new GameObject("PackWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("PackRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); };

            var d = def.NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d), "boş salonda yer yok");
            var placed = world.Add(d);
            Assert.AreEqual(TrialStoolPack.Id, placed.data.type);
            Assert.Greater(placed.built.mesh.vertexCount, 0);
            Assert.AreEqual(1, g.Venue.hall.items.Count);
            Assert.AreEqual(1500 - TrialStoolPack.Cost, g.Cash);

            int cash = g.Cash;
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var againShop = new Shop();
            var h = Game.Open(againShop, new ItemShop());
            h.Load(f);
            againShop.Settle();
            Assert.AreEqual(cash, h.Cash);
            Assert.AreEqual(1, h.Venue.hall.items.Count);
            Assert.AreEqual(TrialStoolPack.Id, h.Venue.hall.items[0].type);
            Assert.IsTrue(placed.data.Same(h.Venue.hall.items[0]));
        }
        // ---------- küçük parçaların yeni çeşitleri (#958) ----------
        static readonly (string key, string old)[] Small =
        {
            ("tulipsconce", "sconce"), ("marbletable", "round"), ("redrug", "rug"), ("sunsetpainting", "painting"), ("sunburstclock", "clock"),
            ("zigzagled", "led"), ("retromic", "mic"), ("traveltrunk", "crate"), ("glassscreen", "glass")
        };

        /// Yeni parça eskisinin yanında durur: ayrı kart, aynı sayılar, aynı mekân.
        [Test] public void A_small_piece_is_sold_beside_the_old_one([ValueSource(nameof(Small))] (string key, string old) pair)
        {
            var g = Make.Day(new Shop(), new ItemShop());
            var (def, stat, was) = (Catalog.Get(pair.key), ItemStats.Of(pair.key), ItemStats.Of(pair.old));
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsNotNull(Catalog.Get(pair.old));
            if (pair.old != "glass") Assert.AreEqual((was.price, was.nightly, was.venue, was.appeal, was.comfort), (stat.price, stat.nightly, stat.venue, stat.appeal, stat.comfort));

            var d = def.NewData(); d.id = 7;
            var b = Catalog.Build(d);
            Assert.Greater(b.mesh.vertexCount, 0);
            var box = b.mesh.bounds;
            if (def.wall) Assert.LessOrEqual(box.max.z, .005f, "duvarın içine girmez");
            else Assert.AreEqual(0, box.min.y, .01f, "yere basar");
            float deep = def.wall ? box.size.y : box.size.z;
            Assert.LessOrEqual(box.size.x, b.footS.x + .04f, "kapladığı yerin içinde");
            Assert.LessOrEqual(deep, b.footS.y + .04f, "kapladığı yerin içinde");

            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        [Test] public void The_sunburst_clock_has_hands_and_the_marble_table_has_chairs()
        {
            Make.Day(new Shop(), new ItemShop());
            CollectionAssert.AreEquivalent(new[] { "hour", "minute" }, Catalog.Build(Catalog.Get("sunburstclock").NewData()).partMeshes.Select(p => p.kind));
            Assert.GreaterOrEqual(Catalog.Build(Catalog.Get("marbletable").NewData()).seats.Count, 3);
        }

        // ---------- kahvehanenin liman ve duvar süsleri (#975) ----------
        static readonly (string key, string name, int price)[] Harbor =
        {
            ("umbrella", "Umbrella stand", 60), ("dartboard", "Dartboard", 100), ("birdcage", "Canary cage", 90), ("shipwheel", "Ship wheel", 120),
            ("fishnet", "Fishing net", 70), ("modelship", "Model ship", 110), ("boombox", "Boombox", 160), ("wallcal", "Wall calendar", 20)
        };

        [Test] public void Harbor_items_are_sold_built_fitted_and_come_back_from_a_save()
        {
            var g = Make.Day(new Shop(), new ItemShop());
            g.Set(Stat.Cash, 5000, "test");
            foreach (var (key, name, price) in Harbor)
            {
                var def = Catalog.Get(key); var stat = ItemStats.Of(key);
                Assert.IsNotNull(def, key); Assert.IsNotNull(stat, key);
                Assert.AreEqual(name, def.name);
                Assert.AreEqual(price, stat.price, key);
                Assert.AreEqual(1, stat.venue, key);
                Assert.IsTrue(GameMode.InShop(def), key);
                Assert.IsFalse(GameMode.Locked(def), key);

                var d = def.NewData(); d.id = 7;
                var b = Catalog.Build(d);
                Assert.Greater(b.mesh.vertexCount, 0, key);
                var box = b.mesh.bounds;
                if (def.wall) Assert.LessOrEqual(box.max.z, .005f, key + ": duvarın içine girer");
                else Assert.AreEqual(0, box.min.y, .01f, key + ": yere basar");
                Assert.LessOrEqual(box.size.x, b.footS.x + .04f, key + ": x kapladığı yerin içinde");
                float deep = def.wall ? box.size.y : box.size.z;
                Assert.LessOrEqual(deep, b.footS.y + .04f, key + ": derinlik kapladığı yerin içinde");
                if (key == WallCalendarPack.Id) Assert.IsTrue(b.partMeshes.Any(p => p.kind == HarborPage.Part));
                g.Venue.hall.items.Add(d);
            }

            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            CollectionAssert.AreEquivalent(Harbor.Select(x => x.key).ToList(), h.Venue.hall.items.Select(x => x.type).ToList());
            Assert.AreEqual(1, h.Venue.hall.items.Count(i => i.type == WallCalendarPack.Id));
        }

        [Test] public void Harbor_cards_say_in_one_sentence_what_the_item_does()
        {
            foreach (var (key, _, _) in Harbor)
            {
                var def = Catalog.Get(key); var d = def.NewData(); d.id = 7;
                string note = ItemPacks.All.Single(p => p.Key == key).Does;
                if (key is "shipwheel" or "fishnet" or "boombox") Assert.IsNull(note, key + " yalnız süs");
                else
                {
                    Assert.IsFalse(string.IsNullOrEmpty(note), key);
                    Assert.IsFalse(LangCheck.IsTurkish(note), note);
                    CollectionAssert.Contains(ItemShop.Details(d), note, key + ": dükkân kartı etkisini yazmalı");
                    var panel = new VisualElement();
                    new HarborAtmosphere().ItemPanel(d, panel);
                    var labels = panel.Query<Label>().ToList();
                    Assert.AreEqual(1, labels.Count, key);
                    Assert.AreEqual(note, labels[0].text, key + ": eşya kartı etkisini yazmalı");
                }
            }
        }

        [Test] public void The_umbrella_stand_makes_the_door_dirtier_less_in_rain()
        {
            var harbor = new HarborAtmosphere();
            var g = Make.Day(harbor);
            try
            {
                Rain.Force = false;
                Assert.AreEqual(1f, g.Value(Decor.LitterTimes), .0001f);
                var stand = Catalog.Get(UmbrellaStandPack.Id).NewData(); stand.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(stand);
                Assert.AreEqual(1f, g.Value(Decor.LitterTimes), .0001f, "kuru gecede etkisi yok");
                Rain.Force = true;
                Assert.AreEqual(HarborAtmosphere.UmbrellaLitter, g.Value(Decor.LitterTimes), .0001f, "yağmurda kapı daha az kirlenir");
            }
            finally { Rain.Force = null; }
        }

        [Test] public void The_canary_sings_only_in_calm_and_goes_quiet_at_a_siren()
        {
            var harbor = new HarborAtmosphere();
            var g = Make.Day(harbor);
            var cage = Catalog.Get(CanaryCagePack.Id).NewData(); cage.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(cage);
            g.Set(Stat.Heat, 10, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 60; i++) g.Tick(.05f); // ilk ötüş 2. saniyede
            Assert.Greater(harbor.Chirps, 0, "sakin gecede öter");

            Sfx.Play("siren");
            g.Tick(.05f);
            Assert.IsTrue(harbor.CanarySilent, "siren gelince susar");
            int before = harbor.Chirps;
            for (int i = 0; i < 240; i++) g.Tick(.05f);
            Assert.AreEqual(before, harbor.Chirps, "gecenin kalanında susar");

            // Ertesi gece siren yoksa ama ısı sakin değilse de ötmez.
            harbor.NightStart();
            g.Set(Stat.Heat, 55, "test");
            for (int i = 0; i < 200; i++) g.Tick(.05f);
            Assert.AreEqual(0, harbor.Chirps, "sakin olmayan gecede ötmez");
        }

        [Test] public void An_idle_guest_throws_a_dart_at_the_board_without_touching_the_money()
        {
            var oldCrowd = Crowd.I;
            Crowd crowd = null;
            try
            {
                var harbor = new HarborAtmosphere();
                var g = Make.Day(harbor, new Shop(), new ItemShop());
                world = World.I = new GameObject("HarborWorld").AddComponent<World>();
                if (world.room) Object.DestroyImmediate(world.room.gameObject);
                world.room = new GameObject("HarborRoom").AddComponent<RoomView>();
                world.room.transform.SetParent(world.transform);
                world.Apply(g.Venue.hall, false);
                var d = Catalog.Get(DartboardPack.Id).NewData(); d.host = -1; d.side = 0; d.u = 0; d.h = 1.65f;
                world.Add(d);
                Assert.IsTrue(world.items.Values.Any(p => p.data.type == DartboardPack.Id));

                crowd = Crowd.I = new GameObject("HarborCrowd").AddComponent<Crowd>();
                var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
                a.Init(Role.Guest, new Vector2(0, 4), true); a.Halt(Act.Look, 60); crowd.all.Add(a);
                Assert.AreEqual("Think", a.StateName);

                int cash = g.Cash; float heat = g.Get(Stat.Heat);
                Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                for (int i = 0; i < 150; i++) g.Tick(.05f);
                Assert.Greater(harbor.DartsThrown, 0, "boşta gezen müşteri ok atar");
                Assert.AreEqual(cash, g.Cash); Assert.AreEqual(heat, g.Get(Stat.Heat), .001f, "ok atmak yalnız görüntüdür");
            }
            finally
            {
                if (crowd) Object.DestroyImmediate(crowd.gameObject);
                Crowd.I = oldCrowd;
            }
        }

        [Test] public void The_wall_calendar_page_shows_the_night_and_the_model_ship_can_arrive_as_a_gift()
        {
            var harbor = new HarborAtmosphere();
            var g = Make.Day(harbor, new Shop(), new ItemShop());
            world = World.I = new GameObject("HarborCalWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("HarborCalRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
            var cal = Catalog.Get(WallCalendarPack.Id).NewData(); cal.host = -1; cal.side = 0; cal.u = 0; cal.h = 1.72f;
            var placed = world.Add(cal);
            var page = placed.GetComponentInChildren<HarborPage>();
            Assert.IsNotNull(page, "takvim yaprağı ayrı parça");
            Assert.AreEqual(g.Night, page.ShownNight);
            page.Show(12);
            Assert.AreEqual(12, page.ShownNight);
            var mesh = page.GetComponent<MeshFilter>().sharedMesh;
            Assert.Greater(mesh.vertexCount, 0);
            Assert.Greater(mesh.bounds.size.x, .2f);
            Assert.Greater(mesh.bounds.size.y, .3f);

            // Hediye: gemi gecesinden sonra ertesi sabah maket gemi ücretsiz gelir.
            harbor.Data.giftDue = true;
            int cash = g.Cash;
            harbor.DayStart();
            Assert.IsTrue(g.Venue.hall.items.Any(i => i.type == ModelShipPack.Id), "maket gemi hediye gelir");
            Assert.AreEqual(cash, g.Cash, "hediye para almaz");
            Assert.IsFalse(harbor.GiftDue);
        }
    }
}
