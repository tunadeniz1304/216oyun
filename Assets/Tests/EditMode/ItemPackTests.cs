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
        // ---------- slot adası (#1000) ----------
        [TestCase("ticketkiosk", "Ticket kiosk", 2500)]
        [TestCase("changemachine", "Change machine", 800)]
        [TestCase("jackpottotem", "Jackpot tower", 2200)]
        public void Slot_floor_items_unlock_in_the_casino_and_survive_a_save(string key, string name, int price)
        {
            var g = Make.Day(new Shop(), new ItemShop());
            var def = Catalog.Get(key);
            var d = def.NewData();
            Assert.AreEqual((name, price, 3), (def.name, ItemStats.Price(d, 3), ItemStats.Of(key).venue));
            Assert.IsTrue(GameMode.Locked(def));
            g.Venue.tier = 3;
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            var b = Catalog.Build(d);
            Assert.Greater(b.mesh.vertexCount, 0);
            Assert.AreEqual(b.height, b.mesh.bounds.max.y, .05f);
            Assert.LessOrEqual(b.mesh.bounds.size.x, b.footS.x + .01f);
            Assert.LessOrEqual(b.mesh.bounds.size.z, b.footS.y + .01f);
            d.id = 7;
            g.Venue.hall.items.Add(d);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(file);
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        [Test] public void Only_machine_players_skip_the_line_and_devices_do_not_stack()
        {
            var shift = new NightShift();
            var g = Make.Day(shift);
            g.Venue.tier = 3;
            NightSim Crowd(string type, params string[] devices)
            {
                g.Venue.hall.items.Clear();
                foreach (var key in devices)
                {
                    var d = Catalog.Get(key).NewData();
                    d.id = g.Venue.hall.items.Count + 1;
                    g.Venue.hall.items.Add(d);
                }
                var plan = new NightPlan { seed = 1000, tier = 3, machineCash = shift.Plan().machineCash };
                plan.tellers.Add(1);
                plan.tables.Add(new GameTable { id = 10, type = type, seats = 30, edge = .03f });
                var sim = new NightSim(plan);
                var guests = sim.Bring(GuestType.Local, 30, gap: 0);
                sim.Run(10);
                foreach (var guest in guests) sim.SendAway(guest, Leave.Done);
                return sim;
            }

            var plain = Crowd("slot");
            Assert.Greater(plain.Line.Joined, 1);
            Assert.IsTrue(plain.Guests.Any(x => x.lineShare > 0));
            foreach (var key in new[] { SlotFloor.Kiosk, SlotFloor.Change })
            {
                var one = Crowd("slot", key);
                if (key == SlotFloor.Kiosk) Assert.AreEqual(0, one.Line.Joined); else Assert.That(one.Line.Joined, Is.InRange(plain.Line.Joined / 2 - 1, plain.Line.Joined / 2 + 1), "yarısı");
                Assert.IsTrue(one.Guests.Any(x => x.paidAtMachine));
                Assert.AreEqual(plain.Take, one.Take);
                CollectionAssert.AreEqual(plain.Guests.Select(x => (x.hands, x.wallet)), one.Guests.Select(x => (x.hands, x.wallet)));
                Assert.AreEqual(one.Mood, Crowd("slot", key, key).Mood);
                Assert.Greater(one.Mood, plain.Mood);
                Assert.AreEqual(0, Crowd("slot", key, key == SlotFloor.Kiosk ? SlotFloor.Change : SlotFloor.Kiosk).Line.Joined, "ikisi birlikte kiosk kadar");
                Assert.AreEqual(SlotFloor.Kiosk, SlotFloor.Cashier(g).type);
            }
            var table = Crowd("roulette");
            var both = Crowd("roulette", SlotFloor.Kiosk, SlotFloor.Change);
            Assert.Greater(table.Line.Joined, 0);
            Assert.AreEqual((table.Line.Joined, table.Mood), (both.Line.Joined, both.Mood));
            g.Venue.hall.items[0].broken = true;
            Assert.AreEqual(SlotFloor.Change, SlotFloor.Cashier(g).type);
            g.Venue.hall.items[1].broken = true;
            Assert.AreEqual(0, shift.Plan().machineCash);
            g.Venue.hall.items[0].broken = false;
            Assert.AreEqual(SlotFloor.KioskEvery, shift.Plan().machineCash);
            g.LightsOff = true;
            Assert.AreEqual(0, shift.Plan().machineCash);
        }

        [Test] public void The_tower_matches_the_wall_sign_as_the_jackpot_falls()
        {
            var pot = new BigPot();
            var shift = new NightShift();
            var g = Make.Day(shift, pot);
            world = World.I = new GameObject("TowerWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.data = g.Venue.hall;
            (world.data.room.w, world.data.room.d) = (14, 12);
            world.room.Build(world.data);
            var slot = Catalog.Get("slot").NewData();
            slot.z = 4;
            world.Add(slot);
            var tower = world.Add(Catalog.Get(SlotFloor.Tower).NewData()).GetComponentInChildren<JackpotTower>();
            var sign = world.gameObject.AddComponent<PotSign>();
            void Match()
            {
                sign.Step();
                tower.Step();
                Assert.AreEqual(pot.Shown, tower.Amount);
                var wall = world.transform.Find("Jackpot/JackpotNumber").GetComponent<MeshFilter>().sharedMesh;
                var faces = tower.GetComponentsInChildren<MeshFilter>().Where(f => f.name == "JackpotNumber").ToArray();
                Assert.AreEqual(4, faces.Length);
                Assert.IsTrue(faces.All(f => f.sharedMesh == faces[0].sharedMesh));
                CollectionAssert.AreEqual(wall.vertices, faces[0].sharedMesh.vertices);
            }
            (pot.Data.amount, pot.Data.tonight) = (7000, true);
            Match();
            Assert.IsTrue(g.OpenNight());
            for (float t = 0; t < PotNumbers.Latest + 5 && pot.Data.tonight; t += .05f)
            {
                if (t > 5 && shift.Sim.Inside.Count == 0) shift.Sim.Bring(GuestType.Local, 3);
                g.Tick(.05f);
            }
            Assert.That(pot.Shown, Is.InRange(1, 6999));
            for (int i = 0; i <= PotNumbers.FlowSteps; i++)
            {
                Match();
                g.Tick(PotNumbers.FlowSeconds / PotNumbers.FlowSteps);
            }
            Assert.AreEqual(0, tower.Amount);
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

        // ---------- kumarhanenin lobi süsleri (#982) ----------
        static readonly (string key, string name, int price)[] LobbyItems =
        {
            ("fountain", "Fountain", 3500), ("aquarium", "Aquarium", 1800), ("goldpalm", "Gold palm", 1100),
            ("crystalcurtain", "Crystal curtain", 1500), ("telex", "Telex desk", 350), ("pitstand", "Pit stand", 600), ("changecart", "Change cart", 500)
        };

        /// Beşi de kumarhanede satılır, kartı adı ve fiyatıyla doğrudur; etkisi olanın cümlesi vardır.
        [Test] public void The_lobby_ornaments_are_sold_in_the_casino_with_a_card_sentence([ValueSource(nameof(LobbyItems))] (string key, string name, int price) item)
        {
            var g = Make.Day(new Shop(), new ItemShop(), new VenueStats());
            var def = Catalog.Get(item.key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsTrue(GameMode.Locked(def), "kumarhanede açılır");
            Assert.AreEqual(3, ItemStats.Of(item.key).venue);
            Assert.AreEqual((item.name, item.price), (def.name, ItemStats.Price(def.NewData())));

            string does = ItemPacks.Does(item.key);
            if (item.key == "fountain")
            {
                Assert.AreEqual("Guests toss in coins. You get them each morning.", does);
                Assert.AreEqual(does, ItemShop.Details(def.NewData())[0]);
            }
            else if (item.key is "aquarium" or "crystalcurtain")
            {
                Assert.IsNotNull(does);
                Assert.AreEqual(1, does.Count(c => c == '.'), does);
                StringAssert.EndsWith(".", does);
                Assert.AreEqual(does, ItemShop.Details(def.NewData())[0]);
            }
            else Assert.IsNull(does, "yalnız süs");
        }

        /// Modele yere basar, boyu doğru; kapladığı yerin içinde kalır ve kayıttan aynı döner.
        [Test] public void The_lobby_ornaments_keep_their_size_and_come_back_from_a_save([ValueSource(nameof(LobbyItems))] (string key, string name, int price) item)
        {
            var g = Make.Day(new Shop(), new ItemShop(), new Lobby());
            var def = Catalog.Get(item.key);
            var d = def.NewData(); d.id = 7;
            var b = Catalog.Build(d);
            Assert.Greater(b.mesh.vertexCount, 0);
            var box = b.mesh.bounds;
            Assert.AreEqual(0, box.min.y, .01f, "yere basar");
            Assert.AreEqual(b.height, box.max.y, .05f, "boyu");
            Assert.LessOrEqual(box.size.x, b.footS.x + .04f, "kapladığı yerin içinde");
            Assert.LessOrEqual(box.size.z, b.footS.y + .04f, "kapladığı yerin içinde");

            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop(), new Lobby());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        /// Akvaryum 'bölmeler' sekmesindedir, bölme gibi durur, duvarlarla alçalır ve içinden yürünmez;
        /// kristal perde de bölmedir ama yolu kapatmaz. Yol denemesi gerçek ızgarada çizilir.
        [Test] public void Aquarium_blocks_its_place_and_crystal_curtain_keeps_the_way_open()
        {
            Make.Day(new Shop(), new ItemShop());
            foreach (var key in new[] { Lobby.Aquarium, Lobby.CrystalCurtain })
            {
                var def = Catalog.Get(key);
                Assert.IsTrue(def.partition, key);
                Assert.AreEqual(PackWords.Divider, def.cat);
            }

            var aq = Catalog.Get(Lobby.Aquarium).NewData(); aq.id = 7; var ab = Catalog.Build(aq);
            Assert.IsNotNull(ab.nav);
            Assert.IsNotEmpty(ab.nav);
            Assert.IsNotEmpty(PlacedItem.NavBlocksOf(aq, ab));
            var nav = new NavGrid(); nav.Rebuild(new Rect(-6, -5, 12, 10), PlacedItem.NavBlocksOf(aq, ab));
            Assert.IsFalse(nav.IsFree(Vector2.zero), "akvaryumun içi kapalı");
            var path = new List<Vector2>();
            Assert.IsTrue(nav.FindPath(new Vector2(-5, 0), new Vector2(5, 0), path), "akvaryumun çevresinden geçilmeli");
            for (int i = 1; i < path.Count; i++) for (float t = 0; t <= 1; t += .02f) foreach (var o in PlacedItem.NavBlocksOf(aq, ab))
                Assert.IsFalse(o.Contains(Vector2.Lerp(path[i - 1], path[i], t)), "akvaryumun içinden geçiyor");

            var cc = Catalog.Get(Lobby.CrystalCurtain).NewData(); cc.id = 8; var cb = Catalog.Build(cc);
            Assert.IsNotNull(cb.nav);
            Assert.IsEmpty(cb.nav);
            Assert.IsEmpty(PlacedItem.NavBlocksOf(cc, cb));
            nav.Rebuild(new Rect(-6, -5, 12, 10), PlacedItem.NavBlocksOf(cc, cb));
            Assert.IsTrue(nav.IsFree(Vector2.zero), "perdenin durduğu yer yürünebilir");
            path.Clear();
            Assert.IsTrue(nav.FindPath(new Vector2(-5, 0), new Vector2(5, 0), path), "perdenin içinden karşıya geçilmeli");
            Assert.AreEqual(nav.Region(new Vector2(-5, 0)), nav.Region(Vector2.zero));
            Assert.AreEqual(nav.Region(new Vector2(-5, 0)), nav.Region(new Vector2(5, 0)));

            foreach (var key in new[] { Lobby.Fountain, Lobby.GoldPalm, Lobby.Telex, Lobby.PitStand, Lobby.ChangeCart })
            {
                var def = Catalog.Get(key);
                Assert.IsFalse(def.partition, key);
                Assert.IsNotEmpty(PlacedItem.NavBlocksOf(def.NewData(), Catalog.Build(def.NewData())), key);
            }
        }

        /// Çeşmeye atılan paralar gece sonunda kasaya gelir; gece atlanınca da aynı sonuç çıkar.
        [Test] public void Fountain_coins_are_collected_in_the_morning()
        {
            int seen = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var g = Make.Day(new NightShift(), new Lobby());
                g.Core.seed = seed;
                var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table);
                var f = Catalog.Get(Lobby.Fountain).NewData(); f.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(f);
                Make.PlayNight(g);
                var lobby = g.Find<Lobby>();
                Assert.AreEqual(lobby.CoinsTonight * Lobby.CoinValue, lobby.CashTonight);
                var line = g.Report.lines.Find(l => l.stat == Stat.Cash && l.why == Lobby.Income);
                if (lobby.CoinsTonight > 0)
                {
                    seen++;
                    Assert.IsNotNull(line);
                    Assert.AreEqual(lobby.CashTonight, line.amount, .001f);
                    Assert.IsTrue(new ReportSheet(g.Report).income.Any(x => x.name == Lobby.Income), "gelir satırı");
                }
                else Assert.IsNull(line);
            }
            Assert.Greater(seen, 0, "yirmi tohumdan hiçbirinde para atılmadı");

            var watched = Make.Day(new NightShift(), new Lobby());
            watched.Core.seed = 7;
            var t = Catalog.Get("hilo").NewData(); t.id = watched.Venue.hall.nextId++; watched.Venue.hall.items.Add(t);
            var wf = Catalog.Get(Lobby.Fountain).NewData(); wf.id = watched.Venue.hall.nextId++; watched.Venue.hall.items.Add(wf);
            Make.PlayNight(watched);
            var skipped = Make.Day(new NightShift(), new Lobby());
            skipped.Core.seed = 7;
            t = Catalog.Get("hilo").NewData(); t.id = skipped.Venue.hall.nextId++; skipped.Venue.hall.items.Add(t);
            wf = Catalog.Get(Lobby.Fountain).NewData(); wf.id = skipped.Venue.hall.nextId++; skipped.Venue.hall.items.Add(wf);
            skipped.SkipNight();
            Assert.AreEqual(watched.Find<Lobby>().CashTonight, skipped.Find<Lobby>().CashTonight);
            Assert.AreEqual(watched.Find<Lobby>().CoinsTonight, skipped.Find<Lobby>().CoinsTonight);
        }

        [Test] public void No_fountain_no_coins()
        {
            var g = Make.Day(new NightShift(), new Lobby());
            g.Core.seed = 5;
            var table = Catalog.Get("hilo").NewData(); table.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(table);
            Make.PlayNight(g);
            Assert.AreEqual(0, g.Find<Lobby>().CoinsTonight);
            Assert.IsFalse(g.Report.lines.Exists(l => l.why == Lobby.Income));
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
                if (key is "shipwheel" or "fishnet" or "boombox" or "modelship") Assert.IsNull(note, key + " yalnız süs");
                else
                {
                    Assert.IsFalse(string.IsNullOrEmpty(note), key);
                    Assert.IsFalse(LangCheck.IsTurkish(note), note);
                    Assert.AreEqual(1, note.Count(c => c == '.'), key + ": tek cümle");
                    StringAssert.EndsWith(".", note);
                    Assert.AreEqual(note, ItemShop.Details(d)[0], key + ": dükkân kartı etkisini yazmalı");
                }
            }
        }

        [Test] public void The_umbrella_stand_makes_the_door_dirtier_less_in_rain()
        {
            var harbor = new HarborAtmosphere();
            var g = Make.Day(harbor);
            try
            {
                Rain.Force = Sky.Clear;
                Assert.AreEqual(1f, g.Value(Decor.LitterTimes), .0001f);
                var stand = Catalog.Get(UmbrellaStandPack.Id).NewData(); stand.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(stand);
                Assert.AreEqual(1f, g.Value(Decor.LitterTimes), .0001f, "kuru gecede etkisi yok");
                Rain.Force = Sky.Rain;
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

        [Test] public void The_wall_calendar_page_shows_the_night()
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
        }

        /// Hediye gemi: kasa hiç değişmez, defterde "Dev menu" yazmaz, salona dokunmak, geceye geçmek ve kayıttan açmak da para kesmez.
        [Test] public void The_model_ship_gift_leaves_the_cash_untouched_in_every_flow()
        {
            var harbor = new HarborAtmosphere();
            var g = Make.Day(harbor, new Shop(), new ItemShop());
            world = World.I = new GameObject("HarborGiftWorld").AddComponent<World>();
            if (world.room) Object.DestroyImmediate(world.room.gameObject);
            world.room = new GameObject("HarborGiftRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            // GameRunner.HallChanged gibi: salon değişince dükkân yalnız gündüz çağrılır.
            world.Changed += () => { if (Game.I != g || g.Phase != Phase.Day) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };

            harbor.Data.giftDue = true;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f);
            Assert.AreEqual(Phase.Report, g.Phase);
            int before = g.Cash;
            g.NextDay(); // DayStart burada, faz hâlâ Report iken çalışır
            Assert.AreEqual(before, g.Cash, "hediye verilmeden önce/sonra kasa aynı");
            Assert.IsTrue(g.Venue.hall.items.Any(i => i.type == ModelShipPack.Id), "maket gemi hediye gelir");
            Assert.IsFalse(harbor.GiftDue);
            Assert.IsFalse(g.Core.today.lines.Any(l => l.why == "Dev menu"), "defterde Dev menu yazmaz");
            Assert.IsTrue(g.Core.today.lines.Any(l => l.why == "Gift"), "hediye kendi adıyla yazılır");

            // Salona dokununca (dükkân tazelenince) sonradan para kesilmez.
            world.TouchPeople();
            g.Find<Shop>().Settle();
            Assert.AreEqual(before, g.Cash, "salona dokunmak para kesmez");

            // Salona hiç dokunmadan geceye geçince de kasa aynı kalır.
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f);
            Assert.AreEqual(before, g.Cash, "geceye geçince kasa değişmez");

            // Kayıttan açınca da gemi yerinde, kasa aynı.
            g.NextDay();
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close();
            var h = Game.Open(new HarborAtmosphere(), new Shop(), new ItemShop());
            h.Load(file);
            Assert.AreEqual(before, h.Cash, "kayıttan açınca kasa aynı");
            Assert.IsTrue(h.Venue.hall.items.Any(i => i.type == ModelShipPack.Id), "gemi kayıtta durur");
            h.Find<Shop>().Settle();
            Assert.AreEqual(before, h.Cash, "kayıttan sonra dükkân tazelemek para kesmez");
        }

        // ---------- kahvehanenin küçük süsleri (#979) ----------
        /// Ucuz ve yalnız süs: ilk mekânda satılır, gideri yoktur, bozulmaz, kaydedilip açılır.
        [Test] public void A_cafe_piece_is_cheap_decoration([Values("transistorradio", "beadcurtain", "beadhooks", "newsstand", "backgammonbox", "coalbucket", "fishcrate", "doortray")] string key)
        {
            var g = Make.Day(new Shop(), new ItemShop());
            var (def, stat) = (Catalog.Get(key), ItemStats.Of(key));
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            Assert.LessOrEqual(stat.price, 100);
            Assert.IsTrue(stat is { nightly: 0, venue: 1, appeal: 1, comfort: 0, breaks: false });

            var d = def.NewData(); d.id = 7;
            var b = Catalog.Build(d); var box = b.mesh.bounds;
            Assert.IsEmpty(b.seats, "oturulmaz");
            if (def.wall) Assert.LessOrEqual(box.max.z, .005f, "duvarın içine girmez"); else Assert.AreEqual(0, box.min.y, .002f, "yere basar");
            Assert.LessOrEqual(box.size.x, b.footS.x + .02f); Assert.LessOrEqual(def.wall ? box.size.y : box.size.z, b.footS.y + .02f);

            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        // ---------- kahvehanenin arka odası (#977) ----------
        static readonly (string key, string name, int price)[] Back =
        {
            (BackRoom.Bell, "Warning bell", 250), (BackRoom.Counter, "Money counter", 500), (BackRoom.Stock, "Dummy stock", 120), (BackRoom.Phone, "Desk phone", 130)
        };
        static void Give(Game g, string key, int id) { var d = Catalog.Get(key).NewData(); d.id = id; g.Venue.hall.items.Add(d); }

        /// Dükkânda, fiyatı ve tek cümlesiyle; yere basar, kapladığı yerin içinde kalır, kayıttan aynı döner.
        [Test] public void A_back_room_item_is_sold_says_what_it_does_and_is_saved([ValueSource(nameof(Back))] (string key, string name, int price) item)
        {
            var g = Make.Day(new Shop(), new ItemShop(), new BackRoom(), new VenueStats());
            var def = Catalog.Get(item.key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            Assert.AreEqual((item.name, item.price), (def.name, ItemStats.Price(def.NewData())));
            string does = ItemShop.Details(def.NewData())[0];
            Assert.AreEqual(ItemPacks.Does(item.key), does);
            Assert.AreEqual(1, does.Count(c => c == '.'), does);
            StringAssert.EndsWith(".", does);

            var d = def.NewData(); d.id = 7;
            var b = Catalog.Build(d);
            var box = b.mesh.bounds;
            foreach (var p in b.partMeshes) box.Encapsulate(new Bounds(p.mesh.bounds.center + p.pos, p.mesh.bounds.size));
            Assert.AreEqual(0, box.min.y, .015f, "yere basar");
            Assert.Less(Mathf.Abs(box.center.x) * 2 + box.size.x, b.footS.x + .12f, "kapladığı yerin içinde");
            Assert.Less(Mathf.Abs(box.center.z) * 2 + box.size.z, b.footS.y + .12f, "kapladığı yerin içinde");
            Assert.AreEqual(box.max.y, b.height, .03f);

            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop(), new BackRoom());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        [Test] public void The_fourth_stack_of_dummy_stock_adds_nothing()
        {
            var g = Make.Day(new Shop(), new ItemShop(), new BackRoom(), new VenueStats());
            float before = g.Value(Mod.Privacy);
            for (int n = 1; n <= 5; n++)
            {
                Assert.AreEqual(n <= BackRoom.MostStock ? "Privacy +1" : "", VenueStats.Effects(Catalog.Get(BackRoom.Stock).NewData()), "dükkândaki " + n + ". yığın");
                Give(g, BackRoom.Stock, 100 + n);
                Assert.AreEqual(before + Mathf.Min(n, BackRoom.MostStock), g.Value(Mod.Privacy), .001f, n + " yığın");
            }
            Assert.AreEqual("Privacy +1", VenueStats.Effects(g.Venue.hall.items.Single(i => i.id == 101)), "ilk konan sayılır");
        }

        [Test] public void The_bell_warns_four_seconds_before_the_patrol([Values(false, true)] bool bell)
        {
            var patrol = new Patrol();
            var g = Make.Map(patrol, new BackRoom());
            g.MoveIn(Make.Room(), 0);
            g.Core.night = PoliceNumbers.FirstPatrol;
            if (bell) Give(g, BackRoom.Bell, 100);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            float at = patrol.Plan[0].at;
            Assert.IsTrue(patrol.Plan[0].cop);
            while (g.Clock < at - BackRoom.Early - .2f) { g.Tick(.1f); patrol.Listen(); Assert.IsFalse(patrol.Soon, "erken çaldı"); }
            while (g.Clock < at - BackRoom.Early + .2f) { g.Tick(.1f); patrol.Listen(); }
            Assert.AreEqual(bell, patrol.Soon);
            patrol.NightEnd(null);
            Assert.IsFalse(patrol.Soon);
        }

        /// Aynı 200 zarla: makine varken çalınan gece sayısı yarıya yakın iner, hiç bitmez.
        [Test] public void The_money_counter_halves_missing_cash()
        {
            int Nights(bool counter)
            {
                int stolen = 0;
                for (int seed = 1; seed <= 200; seed++)
                {
                    var staff = new Staff();
                    var g = Make.Day(staff, new StaffTrouble());
                    var table = Catalog.Get("blackjack").NewData(); table.id = 50; g.Venue.hall.items.Add(table);
                    if (counter) Give(g, BackRoom.Counter, 100);
                    var w = staff.ForceHire(Role.Dealer);
                    staff.Assign(w, 50);
                    (w.loyalty, w.hired, g.Core.night, g.Core.seed) = (1, 1, 5, seed * 7919);
                    int before = g.Cash;
                    Assert.IsTrue(g.Find<StaffTrouble>().CanSteal(w));
                    Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                    while (g.Clock < StaffEventTuning.TheftUntil + 1 && g.Phase == Phase.Night) g.Tick(1);
                    if (g.Cash < before) stolen++;
                }
                return stolen;
            }
            Assert.That(Nights(false), Is.InRange(70, 110), "sadakati 1 olan %45 çalar");
            Assert.That(Nights(true), Is.InRange(30, 62), "makineyle %22");
        }

        [Test] public void The_bell_is_only_sold_where_patrols_pass()
        {
            var g = Make.Map(new Shop(), new ItemShop(), new BackRoom());
            g.MoveIn(Make.Room(2), 0);
            Assert.IsFalse(GameMode.InShop(Catalog.Get(BackRoom.Bell)));
            Assert.IsTrue(GameMode.InShop(Catalog.Get(BackRoom.Phone)));
        }

        /// Gece olayı telefonla gelir; gündüz, bozukken ve acil işte telefon susar.
        [Test] public void Night_events_ring_the_desk_phone()
        {
            var events = new Events(new RaidEvent(), new CommissionerEvent(), new RobberyEvent());
            var g = Make.Map(events, new Police(), new BackRoom());
            g.MoveIn(Make.Room(), 0);
            g.Core.night = 10;
            var calm = events.Find("5.1"); var raid = events.Find("5.4");
            Give(g, BackRoom.Phone, 100);
            Assert.IsFalse(BackRoom.Calls(calm), "gündüz");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Assert.IsTrue(BackRoom.Calls(calm));
            Assert.IsFalse(BackRoom.Calls(raid), "baskın aramaz");
            Assert.IsFalse(BackRoom.Calls(events.Find("4.3")), "soyguncu içeride");
            g.Venue.hall.items.RemoveAll(i => i.type == BackRoom.Phone);
            Assert.IsFalse(BackRoom.Calls(calm), "telefon yok");
        }

        // ---------- kumarhanenin heykelleri (#983) ----------
        [Test] public void A_statue_is_sold_in_the_casino_and_saved([Values("goldenlion", "flowertower", "marblebust", "grandclock", "iceswan")] string key)
        {
            var g = Make.Day(new Shop(), new ItemShop());
            var def = Catalog.Get(key);
            Assert.IsTrue(GameMode.InShop(def));
            Assert.AreEqual(3, ItemStats.Of(key).venue);
            Assert.Greater(ItemStats.Of(key).appeal, 0);
            var d = def.NewData(); d.id = 7;
            var b = Catalog.Build(d);
            var box = b.mesh.bounds;
            Assert.AreEqual(0, box.min.y, .01f, "yere basar");
            Assert.LessOrEqual(box.size.x, b.footS.x + .04f, "kapladığı yerin içinde");
            Assert.LessOrEqual(box.size.z, b.footS.y + .04f, "kapladığı yerin içinde");

            g.Venue.hall.items.Add(d);
            var h = Game.Open(new Shop(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())));
            Assert.IsTrue(d.Same(h.Venue.hall.items.Single(i => i.id == 7)));
        }

        static (Game g, ShortLived s, ItemData d) With(string key, params GameSystem[] more)
        {
            var s = new ShortLived();
            var g = Make.Day(more.Append(s).ToArray());
            var d = Catalog.Get(key).NewData(); d.id = 7;
            g.Venue.hall.items.Add(d);
            return (g, s, d);
        }

        [Test] public void The_flower_tower_wilts_after_seven_nights_and_can_be_renewed()
        {
            var (g, s, d) = With("flowertower");
            string fresh = d.ShapeKey + Shapes.Local(d);
            var report = new NightReport();
            for (int i = 0; i < ShortLived.FreshNights - 1; i++) s.NightEnd(report);
            Assert.IsNull(g.OutOfUse(d));
            Assert.IsNotNull(s.WhyNot(d), "taze çiçek yenilenmez");
            s.NightEnd(report);
            Assert.AreEqual(ShortLived.Dry, g.OutOfUse(d));
            Assert.AreNotEqual(fresh, d.ShapeKey + Shapes.Local(d), "kurumuş görünür");
            Assert.AreEqual(1, report.notes.Count);
            s.NightEnd(report);
            Assert.AreEqual(1, report.notes.Count, "her gece yeniden söylemez");

            int cash = g.Cash;
            Assert.IsTrue(s.Refresh(d));
            Assert.AreEqual(cash - ShortLived.FreshPrice, g.Cash);
            Assert.IsNull(g.OutOfUse(d));
            Assert.IsFalse(s.Refresh(d));
        }

        [Test] public void The_flower_tower_refresh_button_requires_two_clicks()
        {
            var (g, s, d) = With("flowertower");
            d.wear = ShortLived.FreshNights;
            var panel = new VisualElement();
            s.ItemPanel(d, panel);
            var btn = panel.Q(className: "wear-repair");
            Assert.IsNotNull(btn);
            int cash = g.Cash;

            ((System.Action)btn.userData)();
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(ShortLived.Dry, g.OutOfUse(d));
            Assert.IsTrue(btn.ClassListContains("ask"));
            Assert.AreEqual($"Sure? {Lang.Money(ShortLived.FreshPrice)}", btn.Q<Label>().text);

            ((System.Action)btn.userData)();
            Assert.AreEqual(cash - ShortLived.FreshPrice, g.Cash);
            Assert.IsNull(g.OutOfUse(d));
        }

        [Test] public void Wilted_flower_towers_are_renewed_together_after_a_second_press()
        {
            var (g, s, d) = With("flowertower");
            VisualElement Panel() { var p = new VisualElement(); s.ItemPanel(d, p); return p; }
            d.wear = ShortLived.FreshNights;
            Assert.IsNull(Panel().Q(className: "flowers-all"), "tek solan için kendi düğmesi yeter");
            for (int id = 8; id <= 10; id++) { var more = Catalog.Get("flowertower").NewData(); more.id = id; more.wear = id == 10 ? 2 : ShortLived.FreshNights; g.Venue.hall.items.Add(more); }
            int price = 3 * ShortLived.FreshPrice, cash = g.Cash;
            var all = Panel().Q(className: "flowers-all");
            Assert.AreEqual($"Refresh all 3 for {Lang.Money(price)}", all.Q<Label>().text);
            ((System.Action)all.userData)();
            Assert.AreEqual((cash, 3), (g.Cash, ShortLived.AllWilted.Count), "ilk basış yalnız sorar");
            Assert.AreEqual($"Sure? {Lang.Money(price)}", all.Q<Label>().text);
            ((System.Action)all.userData)();
            Assert.AreEqual(cash - price, g.Cash);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 2 }, g.Venue.hall.items.Select(i => i.wear), "taze olana dokunulmaz");

            foreach (var i in g.Venue.hall.items) i.wear = ShortLived.FreshNights;
            g.Set(Stat.Cash, 4 * ShortLived.FreshPrice - 1, "test");
            Assert.AreEqual(0, s.RefreshAll(), "para yetmezse hiçbiri yenilenmez");
            Assert.AreEqual((4, $"{Lang.Money(1)} short"), (ShortLived.AllWilted.Count, s.WhyNotAll()));
        }

        [Test] public void The_ice_swan_melts_by_morning_and_pays_nothing_back()
        {
            var shop = new Shop();
            var (g, s, d) = With("iceswan", shop);
            shop.Settle();
            int cash = g.Cash;
            var report = new NightReport();
            s.NightEnd(report);
            shop.Settle();
            Assert.IsEmpty(g.Venue.hall.items);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(1, report.notes.Count);
        }

        [Test] public void The_grand_clock_has_hands_and_brings_the_clock_hint()
        {
            var shop = new ItemShop();
            Make.Day(new Shop(), shop);
            var d = Catalog.Get("grandclock").NewData();
            CollectionAssert.AreEquivalent(new[] { "hour", "minute" }, Catalog.Build(d).partMeshes.Select(p => p.kind));
            CollectionAssert.Contains(ItemShop.Details(d), ItemShop.ClockHint);
            Assert.IsTrue(shop.TakeClockHint("grandclock"));
            Assert.IsFalse(shop.TakeClockHint("clock"));
        }

        [Test] public void An_item_that_does_something_says_so_on_its_card([Values("flowertower", "grandclock", "iceswan")] string key)
        {
            Make.Day(new Shop(), new ItemShop());
            CollectionAssert.Contains(ItemShop.Details(Catalog.Get(key).NewData()), ItemPacks.Does(key));
        }
    }
}
