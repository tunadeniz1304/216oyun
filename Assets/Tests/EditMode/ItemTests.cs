using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class ItemCatalogTests
    {
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; ItemNames.Register(); }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Lang.English = true; }

        const string Felt = "FeltGreen,FeltBlue,FeltRed,FeltPurple,FeltTeal,FeltBlack", Wood = "WoodDark,WoodMid,WoodLight,WoodRed,WoodBlack,WoodWhite", Cloth = "Red,Navy,GreenDark,Purple,Teal,Orange,Cream,Charcoal,Leather";
        const string Metal = "Gold,Steel,WoodDark,WoodBlack,WoodWhite", Glow = "GlowWarm,GlowWhite,GlowRed,GlowPink,GlowBlue,GlowGreen", Paint = "WallRed,WallNavy,WallGreen,WallPurple,WallTeal,WallBlush,WallCream,WallCharcoal";

        /// #310'dan önceki katalog: anahtar, eski fiyat, birinci renkler, ikinci renkler, seçenekler. Kayıtlar buradaki sırayı tutuyor.
        static readonly (string key, int price, string a, string b, string v)[] Before =
        {
            ("roulette", 800, Felt, Wood, "Tabure,Sandalye"), ("blackjack", 550, Felt, Wood, "Tabure,Sandalye"), ("poker", 600, Felt, Wood, "Sandalye,Tabure"), ("hilo", 400, Felt, Wood, "Sandalye,Tabure"), ("barbut", 1200, Felt, Wood, ""), ("fortune", 900, Felt, Wood, "Tabure,Sandalye"),
            ("slot", 570, "Blue,Purple,Orange,Red,Teal,Green,Charcoal", "", "Lucky 7,Joker,Gold Rush,Diamond,Karışık"),
            ("stool", 20, Cloth, "", ""), ("chair", 25, Cloth, Wood, ""), ("armchair", 80, Cloth, Wood, ""), ("sofa", 140, Cloth, Wood, ""), ("round", 90, Cloth, Wood, "Tabure,Sandalye"), ("coffee", 60, Felt, Wood, ""),
            ("bar", 545, Cloth, Wood, ""), ("tea", 145, "", Wood, ""), ("barshelf", 160, "", Wood, ""), ("cashier", 350, "", Wood, ""), ("safe", 180, "Steel,SteelDark,GreenDark,Navy,Gold", "", ""), ("chips", 90, "", Wood, ""),
            ("stage", 330, "", Wood, ""), ("curtain", 360, Cloth, Metal, ""), ("piano", 420, Cloth, Wood, ""), ("mic", 60, "", "", ""),
            ("plant", 40, "White,Gold,Red,Navy,Charcoal,WoodMid", "", "Palmiye,Yuvarlak,Sivri"), ("lamp", 60, Glow, Metal, ""), ("pendant", 45, "GreenDark,Red,Navy,Charcoal,Cream", "", ""), ("soba", 110, "Charcoal,GreenDark,RedDark,SteelDark", "", ""), ("crate", 25, "", Wood, "Tek,Yığın,Fıçı"), ("rope", 50, Cloth, "", ""),
            ("rug", 65, Cloth, "Gold,Cream,RedDark,Navy,GreenDark,Charcoal", "Köşeli,Yuvarlak"), ("column", 90, "", "Cream,WoodWhite,WallRed,WoodDark,Charcoal", ""), ("dice", 140, Cloth, "", ""),
            ("sconce", 35, Glow, Metal, ""), ("painting", 90, "", Metal, "Gün batımı,Soyut,Gece,Kupa ası,Deniz,Çiçek,Kedi,Art deco"), ("poster", 30, "", "", "Derbi,Vapur,Gazoz"), ("mirror", 85, "", Metal, "Köşeli,Oval"), ("clock", 30, "", Metal, ""), ("neon", 190, "", Metal, "Casino,Jackpot,VIP,Bar,Poker,Hoş geldin"),
            ("suits", 90, "Red,Gold,White,Steel", "Gold,Black,White,Steel", ""), ("tv", 155, "", "", ""), ("drape", 70, Cloth, Metal, "Kapalı,Açık"), ("pilaster", 50, Wood, Metal, ""), ("led", 60, Glow, Metal, ""),
            ("wall", 75, Paint, Wood, ""), ("glass", 120, "", Metal, ""), ("arch", 100, Paint, Wood, ""),
        };
        /// #310 ile gelenler. Bundan sonra bunların da sırası değişmez.
        static readonly (string key, string a, string b, string v)[] Added =
        {
            ("aircon", "White,Cream,LightGray,Charcoal", "", ""), ("camera", "White,LightGray,Charcoal,Black", "", "Düz,Sola,Sağa"), ("payphone", "Orange,Yellow,Blue,Red,Charcoal", "", ""), ("wc", "Teal,WallBlush,Navy,GreenDark,White", "", "Lavabo,Klozet"), ("coats", "", Wood, ""),
            ("register", "Cream,RedDark,Navy,GreenDark,Charcoal", Wood, ""), ("chandelier", Glow, Metal, ""), ("jukebox", Glow, Wood, ""), ("radio", "Charcoal,LightGray,Red,Blue,Yellow", Wood, ""),
            ("rocket", Glow, Wood, ""), ("mines", "GreenDark,Navy,Charcoal,RedDark,Teal", "", ""), ("videopoker", "RedDark,Navy,GreenDark,Purple,Charcoal", "", ""), // #330
            ("trophycup", "", "", ""), ("trophywhale", "", "", ""), ("trophykey", "", "", ""), // #421
            ("dancepad", Glow, "", ""), ("dj", Glow, "", ""), ("loca", Cloth, Wood, ""), // #555
            ("badgeboard", "", "", ""), // #672
            ("memories", "", "", ""), // #824
            ("plinko", Glow, Wood, ""), // #837
        };

        static string Join(Swatch s) => s == null ? "" : string.Join(",", s.options); static string Join(string[] v) => v == null ? "" : string.Join(",", v);
        static void Same(string key, string a, string b, string v) { var d = Catalog.Get(key); Assert.IsNotNull(d, key); StringAssert.StartsWith(a, Join(d.a), key); StringAssert.StartsWith(b, Join(d.b), key); StringAssert.StartsWith(v, Join(d.variants), key); }

        // ---------- eski modlar ----------
        [Test] public void Old_modes_show_and_sell_exactly_what_they_did()
        {
            GameMode.OldMenu = true; Assert.IsFalse(GameMode.HouseEdge); CollectionAssert.AreEqual(Before.Select(x => x.key), Catalog.All.Select(d => d.key));
            foreach (var x in Before) Assert.AreEqual(x.price, Economy.Price(Catalog.Get(x.key).NewData()), x.key);
            Assert.IsFalse(Catalog.All.Exists(d => d.cat == "Donanım"), "yeni sekme eski modlarda boş kalmalı, Hud boş sekmeyi gizler");
        }
        [Test] public void House_Edge_shows_the_new_items_too() { Make.Day(); // paketler sona eklenir (ItemPackTests)
            CollectionAssert.AreEqual(Before.Select(x => x.key).Concat(Added.Select(x => x.key)), Catalog.All.Select(d => d.key).Where(k => !ItemPacks.All.Any(p => p.Key == k))); }
        [Test] public void Options_keep_their_order() { foreach (var x in Before) Same(x.key, x.a, x.b, x.v); foreach (var x in Added) Same(x.key, x.a, x.b, x.v); }
        [Test] public void Every_item_sits_in_a_known_tab() { foreach (var d in Catalog.All) CollectionAssert.Contains(Catalog.Categories, d.cat, d.key); }

        // ---------- adlar ----------
        static IEnumerable<string> Texts(ItemDef d) => new[] { d.name, d.cat, d.len?.label, d.wid?.label, d.a?.label, d.b?.label, d.variantLabel }.Concat(d.variants ?? new string[0]).Where(t => t != null);

        [Test] public void Every_name_size_and_option_has_an_English_text()
        {
            var words = ItemNames.Words.ToDictionary(w => w.tr, w => w.en); // aynı söz iki kere yazılmışsa burada patlar
            foreach (var d in Catalog.All) foreach (var t in Texts(d)) Assert.IsTrue(words.ContainsKey(t) || Lang.T(t) != t, $"{d.key}: \"{t}\" ItemNames'te yok");
            foreach (var t in Mats.FloorNames) Assert.IsTrue(words.ContainsKey(t), t);
            foreach (var (tr, en) in ItemNames.Words) { Assert.AreEqual(en, Lang.T(tr)); StringAssert.IsMatch("^[A-Za-z0-9 -]+$", en); }
        }
        [Test] public void Old_modes_keep_the_Turkish_names() { Lang.English = false; foreach (var d in Catalog.All) foreach (var t in Texts(d)) Assert.AreEqual(t, Lang.T(t)); }
        [Test] public void No_two_items_share_an_English_name() => CollectionAssert.AllItemsAreUnique(Catalog.All.Select(d => Lang.T(d.name)));
    }

    public class ItemStatsTests
    {
        [TearDown] public void Down() => Game.Close();
        static ItemData D(string key) => Catalog.Get(key).NewData();

        [Test] public void Every_item_has_exactly_one_row() => CollectionAssert.AreEquivalent(Catalog.All.Select(d => d.key), ItemStats.All.Select(r => r.key));

        // MASTER "Eşya kataloğu": fiyat, gecelik gider, cazibe, konfor, güvenlik, gizlilik, bozulur mu. Barbut ($1.200) ile video pokerin ($900) fiyatını denge işi indirdi (#391, #562, docs/DENGE.md)
        [TestCase("hilo", 400, 0, 2, 0, 0, 0, false)] [TestCase("barbut", 600, 0, 2, 0, 0, 0, false)] [TestCase("fortune", 1000, 5, 3, 0, 0, 0, true)] [TestCase("roulette", 3000, 0, 6, 0, 0, 0, true)] [TestCase("blackjack", 1500, 0, 4, 0, 0, 0, false)]
        [TestCase("bar", 900, 10, 0, 5, 0, 0, false)] [TestCase("aircon", 700, 25, 0, 6, 0, 0, true)] [TestCase("sofa", 400, 0, 0, 3, 0, 0, false)] [TestCase("chandelier", 1200, 10, 5, 0, 0, 0, false)] [TestCase("neon", 600, 10, 6, 0, 0, -4, true)]
        [TestCase("camera", 900, 10, 0, 0, 5, 0, true)] [TestCase("safe", 1500, 0, 0, 0, 0, 0, false)] [TestCase("jukebox", 800, 10, 3, 2, 0, 0, true)]
        [TestCase("rocket", 1200, 20, 4, 0, 0, 0, true)] [TestCase("mines", 1000, 15, 3, 0, 0, 0, true)] [TestCase("videopoker", 700, 15, 2, 0, 0, 0, true)] [TestCase("plinko", 1100, 15, 5, 0, 0, 0, true)]
        public void Numbers_match_the_MASTER_table(string key, int price, int nightly, int appeal, int comfort, int security, int privacy, bool breaks)
        {
            var d = D(key); Assert.AreEqual(price, ItemStats.Price(d)); Assert.AreEqual(nightly, ItemStats.Nightly(d)); Assert.AreEqual(breaks, ItemStats.Breaks(key));
            Assert.AreEqual(appeal, ItemStats.Value(d, Mod.Appeal)); Assert.AreEqual(comfort, ItemStats.Value(d, Mod.Comfort)); Assert.AreEqual(security, ItemStats.Value(d, Mod.Security)); Assert.AreEqual(privacy, ItemStats.Value(d, Mod.Privacy));
        }
        [Test] public void Slots_are_counted_one_by_one() { var d = D("slot"); foreach (int n in new[] { 1, 3, 8 }) { d.len = n; Assert.AreEqual(800 * n, ItemStats.Price(d)); Assert.AreEqual(15 * n, ItemStats.Nightly(d)); Assert.AreEqual(2 * n, ItemStats.Value(d, Mod.Appeal)); } Assert.IsTrue(ItemStats.Breaks("slot")); }
        [TestCase("plant")] [TestCase("painting")] [TestCase("rug")] public void Small_decor_costs_100_to_500_and_gives_1_to_3(string key) { var d = D(key); Assert.That(ItemStats.Price(d), Is.InRange(100, 500)); Assert.That(ItemStats.Value(d, Mod.Appeal), Is.InRange(1, 3)); }
        /// Boy fiyatı, gideri ve etkiyi değiştirmez (#411).
        [Test] public void Size_changes_no_number()
        {
            foreach (var r in ItemStats.All.Where(r => r.key != "slot")) foreach (bool big in new[] { false, true })
            {
                var def = Catalog.Get(r.key); var d = D(r.key); d.scale = big ? 1.5f : .7f; if (def.len != null) d.len = big ? def.len.max : def.len.min; if (def.wid != null) d.wid = big ? def.wid.max : def.wid.min;
                Assert.AreEqual(r.price, ItemStats.Price(d), r.key); Assert.AreEqual(r.nightly, ItemStats.Nightly(d), r.key); foreach (var m in new[] { Mod.Appeal, Mod.Comfort, Mod.Security, Mod.Privacy }) Assert.AreEqual(ItemStats.Value(D(r.key), m), ItemStats.Value(d, m), r.key);
            }
        }
        [Test] public void Hanging_height_is_free() { foreach (var key in new[] { "chandelier", "pendant" }) { var d = D(key); int p = ItemStats.Price(d); d.len = Catalog.Get(key).len.max; Assert.AreEqual(p, ItemStats.Price(d), key); } }
        [Test] public void Everything_for_sale_has_a_price_and_the_rest_is_free() { foreach (var r in ItemStats.All) { Assert.That(r.venue, Is.InRange(0, 3), r.key); Assert.AreEqual(r.venue > 0, r.price > 0, r.key); Assert.GreaterOrEqual(r.nightly, 0, r.key); } }

        // ---------- dükkân ----------
        [Test] public void The_shop_uses_the_table()
        {
            var shop = new Shop(); var g = Make.Day(shop, new ItemShop());
            foreach (var r in ItemStats.All) { var def = Catalog.Get(r.key); Assert.AreEqual(ItemStats.Price(def.NewData()), Economy.Price(def.NewData()), r.key); Assert.AreEqual(r.venue > 0 && !ItemShop.Removed(r.key), GameMode.InShop(def), r.key); Assert.AreEqual(r.venue > 1, GameMode.Locked(def), r.key); }
            var d = D("aircon"); d.id = 1; d.len = .8f; g.Venue.hall.items.Add(d); shop.Settle(); Assert.AreEqual(1500 - ItemStats.Price(d), g.Cash); Assert.AreEqual(700, ItemStats.Price(d));
        }
        [Test] public void The_back_room_sells_two_games_and_what_can_break_there()
        {
            Make.Day(new ItemShop()); foreach (var k in new[] { "hilo", "barbut", "bar", "aircon", "jukebox", "neon", "wc", "coats" }) Assert.IsFalse(GameMode.Locked(Catalog.Get(k)), k);
            foreach (var k in new[] { "slot", "fortune", "roulette", "blackjack", "stage", "rocket", "mines", "videopoker" }) Assert.IsTrue(GameMode.Locked(Catalog.Get(k)), k);
        }
        /// Harita kartında "bu mekânla açılır" yazan oyun, dükkânda da o mekânda açılmalı (#312).
        [Test] public void Games_open_at_the_venue_the_map_promises()
        {
            foreach (var v in VenueDefs.All) foreach (var key in v.games) Assert.AreEqual(v.tier, ItemStats.Of(key).venue, key);
            foreach (var r in ItemStats.All) if (r.venue > 0 && HouseEdge.Of(r.key) != null) CollectionAssert.Contains(VenueDefs.Of(r.venue).games, r.key, "haritada yazmıyor");
            CollectionAssert.Contains(VenueDefs.Of(ItemStats.Of("stage").venue).extras, "Stage"); Assert.AreEqual(1, ItemStats.Of("bar").venue, "bar odası 1. mekânda (#317)");
        }
        [Test] public void Room_walls_cost_nothing_because_the_room_was_paid_for() { var shop = new Shop(); var g = Make.Day(shop, new ItemShop()); var d = D("wall"); d.id = 1; g.Venue.hall.items.Add(d); shop.Settle(); Assert.AreEqual(1500, g.Cash); }
        [Test] public void A_saved_hall_with_new_items_comes_back_whole()
        {
            var shop = new Shop(); var g = Make.Day(shop, new ItemShop()); g.Add(Stat.Cash, 19000, "x"); var hall = g.Venue.hall.items; int id = 1;
            foreach (var def in Catalog.All.Where(x => x.houseEdge)) { var d = def.NewData(); d.id = id++; d.x = id; d.colA = def.a == null ? 0 : def.a.options.Length - 1; d.variant = def.variants == null ? 0 : def.variants.Length - 1; hall.Add(d); }
            shop.Settle(); int cash = g.Cash; Assert.Less(cash, 20500); var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); var again = new Shop(); var h = Game.Open(again, new ItemShop()); h.Load(f); again.Settle();
            Assert.AreEqual(cash, h.Cash); Assert.AreEqual(hall.Count, h.Venue.hall.items.Count); for (int i = 0; i < hall.Count; i++) Assert.IsTrue(hall[i].Same(h.Venue.hall.items[i]), hall[i].type);
        }
    }

    /// Eşyalar gerçek salonda: konur, döner, yanından yürünür, silinir.
    public class ItemHallTests
    {
        World oldWorld, world;
        [SetUp] public void Up() { Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); world.data.room.w = 12; world.data.room.d = 10; NewRoom(); }
        [TearDown] public void Down() { GameMode.OldMenu = false; Litter.Clear(); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; }
        void NewRoom() { if (world.room) Object.DestroyImmediate(world.room.gameObject); world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); }

        static IEnumerable<string> New => Catalog.All.Where(d => d.houseEdge).Select(d => d.key);
        static IEnumerable<string> ForSale => ItemStats.All.Where(r => r.venue > 0).Select(r => r.key);

        /// Kart karıştırıcı yalnız masanın üstüne konur: onu StaffHelpTests dener (#999).
        static IEnumerable<string> Standing => ForSale.Where(k => k != StaffHelp.Shuffler);
        [TestCaseSource(nameof(Standing))] public void It_can_be_placed_turned_and_removed(string key)
        {
            var def = Catalog.Get(key);
            if (key == "bingo") { world.data.room.w = 16; world.data.room.d = 14; NewRoom(); } // salon ister: 12x10'da çapraz dönünce kapıyı kapatır
            for (int variant = 0; variant < (def.variants?.Length ?? 1); variant++)
            {
                var d = def.NewData(); d.variant = variant; Assert.IsTrue(ItemShop.FindSpot(world, d), "boş salonda yer yok"); var p = world.Add(d); Assert.AreSame(p, world.items[p.data.id]); Assert.Greater(p.built.mesh.vertexCount, 0);
                for (int i = 1; i <= 8; i++)
                {
                    var n = p.data.Clone(); n.rot = Mathf.Repeat(i * (def.wall ? 15 : 45), 360);
                    if (def.wall) { var h = World.WallHalf(n); if (h.y * 2 > World.WallH) continue; /* perde yan yatınca duvardan uzun */ float side = world.WallLength(-n.host - 1) / 2 - h.x; n.h = Mathf.Clamp(n.h, h.y, World.WallH - h.y); n.u = Mathf.Clamp(n.u, -side, side); } else world.ClampToRoom(n);
                    Assert.IsTrue(world.CanPlace(n, out var why), why); world.Replace(n); Assert.AreEqual(n.rot, world.items[n.id].data.rot); Assert.Less(Quaternion.Angle(world.Pose(n).Item2, p.transform.rotation), .1f);
                }
                world.Remove(p.data.id); Assert.IsTrue(!p); Assert.IsEmpty(world.items); Assert.IsEmpty(world.data.items);
            }
        }

        [TestCaseSource(nameof(ForSale))] public void People_walk_around_it(string key)
        {
            var def = Catalog.Get(key);
            foreach (float rot in new[] { 0f, 90f, 45f })
            {
                var d = def.NewData(); if (def.wall) Assert.IsTrue(ItemShop.FindSpot(world, d)); else d.rot = rot; var p = world.Add(d); var path = new List<Vector2>(); Vector2 a = new(-5.5f, 0), b = new(5.5f, .1f); Assert.IsTrue(world.nav.FindPath(a, b, path), "karşıya geçilemiyor");
                for (int i = 1; i < path.Count; i++) for (float t = 0; t <= 1; t += .02f) foreach (var o in p.NavBlocks()) Assert.IsFalse(o.Contains(Vector2.Lerp(path[i - 1], path[i], t)), "eşyanın içinden geçiyor");
                if (!def.wall && !def.flat && p.built.nav == null)
                {
                    var o = p.Footprint; Assert.IsFalse(world.nav.IsFree(o.c)); foreach (var (dir, half) in new[] { (o.ax, o.h.x), (-o.ax, o.h.x), (o.ay, o.h.y), (-o.ay, o.h.y) }) Assert.IsTrue(world.nav.Nearest(o.c + dir * (half + .3f), .45f, out _, world.nav.Region(a)), "yanına gidilemiyor");
                }
                world.Remove(p.data.id);
            }
        }
        [Test] public void A_chandelier_hangs_over_a_table() { world.Add(Catalog.Get("roulette").NewData()); var d = Catalog.Get("chandelier").NewData(); Assert.IsTrue(world.CanPlace(d, out _)); var p = world.Add(d); Assert.IsEmpty(p.NavBlocks()); Assert.Greater(p.built.mesh.bounds.min.y, 1.35f); }

        /// Model yere basar, ayak izinden taşmaz; duvardaki duvarın içine girmez.
        [TestCaseSource(nameof(New))] public void The_model_fits_its_footprint(string key)
        {
            var def = Catalog.Get(key);
            for (int v = 0; v < (def.variants?.Length ?? 1); v++) foreach (float len in def.len == null ? new[] { 0f } : new[] { def.len.min, def.len.def, def.len.max })
            {
                var d = def.NewData(); d.variant = v; d.len = len; var b = Catalog.Build(d); var m = b.mesh.bounds; string at = $"{key} {v} {len}: {m.min} {m.max}";
                foreach (var n in b.mesh.normals) if (n.sqrMagnitude is < .9f or > 1.1f) Assert.Fail("bozuk normal " + at);
                if (def.wall) { Assert.LessOrEqual(m.max.z, .001f, at); Assert.LessOrEqual(Mathf.Max(m.max.x, -m.min.x), b.footS.x / 2 + .06f, at); Assert.LessOrEqual(m.size.y, b.footS.y + .12f, at); Assert.LessOrEqual(def.hDef + b.footS.y / 2, World.WallH, at); continue; }
                float x = Mathf.Max(m.max.x - b.footC.x, b.footC.x - m.min.x), z = Mathf.Max(m.max.z - b.footC.y, b.footC.y - m.min.z); Assert.LessOrEqual(x, b.footS.x / 2 + .08f, at); Assert.LessOrEqual(z, b.footS.y / 2 + .08f, at);
                Assert.LessOrEqual(m.max.y, def.flat ? 3.06f : b.height + .02f, at); if (!def.flat) Assert.That(m.min.y, Is.InRange(-.001f, .01f), at);
            }
        }

        // ---------- eski kayıt ----------
        /// Bu işten önceki bir salon.json.
        const string OldSave = "{\"nextId\":12,\"room\":{\"w\":14,\"d\":11,\"wall\":2,\"wood\":0,\"floor\":4,\"look\":0,\"book\":0,\"basis\":0},\"people\":{\"guests\":14,\"waiters\":1,\"guards\":2,\"speed\":1.1,\"step\":1,\"arms\":1,\"bounce\":1,\"height\":1,\"head\":1},\"items\":[" +
            "{\"id\":1,\"type\":\"roulette\",\"x\":-2.5,\"z\":2.5,\"rot\":0,\"len\":2.8,\"wid\":1.3,\"scale\":1,\"colA\":2,\"colB\":3,\"variant\":1,\"seats\":-1,\"host\":0,\"side\":0,\"u\":0,\"h\":1.7,\"rig\":true,\"rule\":0,\"book\":400,\"basis\":800}," +
            "{\"id\":3,\"type\":\"slot\",\"x\":3.5,\"z\":4.5,\"rot\":0,\"len\":2,\"wid\":0,\"scale\":1,\"colA\":1,\"colB\":0,\"variant\":3,\"seats\":-1,\"host\":0,\"side\":0,\"u\":0,\"h\":1.7}," +
            "{\"id\":4,\"type\":\"wall\",\"x\":1,\"z\":-1.5,\"rot\":90,\"len\":3,\"wid\":0,\"scale\":1,\"colA\":4,\"colB\":0,\"variant\":0,\"seats\":-1,\"host\":0,\"side\":0,\"u\":0,\"h\":1.7}," +
            "{\"id\":7,\"type\":\"painting\",\"x\":0,\"z\":0,\"rot\":0,\"len\":1,\"wid\":0.8,\"scale\":1,\"colA\":0,\"colB\":1,\"variant\":6,\"seats\":-1,\"host\":-2,\"side\":0,\"u\":1.5,\"h\":1.8}," +
            "{\"id\":9,\"type\":\"neon\",\"x\":0,\"z\":0,\"rot\":0,\"len\":1.6,\"wid\":0,\"scale\":1,\"colA\":0,\"colB\":0,\"variant\":3,\"seats\":-1,\"host\":4,\"side\":1,\"u\":0.2,\"h\":1.5}," +
            "{\"id\":11,\"type\":\"plant\",\"x\":-6.1,\"z\":4.6,\"rot\":45,\"len\":0,\"wid\":0,\"scale\":1.2,\"colA\":3,\"colB\":0,\"variant\":2,\"seats\":-1,\"host\":0,\"side\":0,\"u\":0,\"h\":1.7}]}";

        [Test] public void An_old_save_opens_with_everything_in_its_place()
        {
            var want = JsonUtility.FromJson<LayoutData>(OldSave); world.Apply(JsonUtility.FromJson<LayoutData>(OldSave), false); Assert.AreEqual(6, world.items.Count); Assert.AreEqual(12, world.data.nextId);
            foreach (var d in want.items) { var p = world.items[d.id]; Assert.IsTrue(d.Same(p.data), d.type); if (!p.def.wall) Assert.Less(Vector3.Distance(new Vector3(d.x, 0, d.z), p.transform.position), .001f, d.type); }
            string Option(int id) => world.items[id].def.variants[world.items[id].data.variant]; Assert.AreEqual("Kedi", Option(7)); Assert.AreEqual("Bar", Option(9)); Assert.AreEqual("Diamond", Option(3)); Assert.AreEqual(Pal.FeltRed, world.items[1].def.a.options[world.items[1].data.colA]);
            Assert.AreEqual(.075f, world.items[4].transform.InverseTransformPoint(world.items[9].transform.position).z, .001f, "neon, bölme duvarın arka yüzünde kalmalı");
        }
        [Test] public void Old_halls_still_open_in_the_old_modes()
        {
            GameMode.OldMenu = true;
            foreach (var l in new[] { SampleHall.Make(), StoryHall.Make(), StoryHall.BackRoom() }) { foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear(); NewRoom(); int n = l.items.Count; world.Apply(l, false); Assert.AreEqual(n, world.items.Count); }
        }

        // ---------- çöp ----------
        [Test] public void Litter_is_on_the_floor_but_not_in_the_shop()
        {
            Assert.IsNull(Catalog.Get("litter")); world.nav.Rebuild(world.data.room, new Obb[0]);
            for (int i = 0; i < Litter.Kinds; i++) { var b = Litter.Drop(new Vector2(i, 1), i, 30).GetComponent<MeshRenderer>().bounds; Assert.That(b.min.y, Is.InRange(-.02f, .02f)); Assert.Less(b.max.y, .25f); Assert.Less(b.size.x, 1.2f); Assert.Less(b.size.z, 1.2f); }
            Assert.IsNotNull(Litter.Drop(1)); Assert.AreEqual(4, Litter.Count); Assert.IsEmpty(world.items); Assert.IsTrue(world.nav.IsFree(new Vector2(0, 1)));
            var one = Litter.Drop(Vector2.zero, 0); Litter.Remove(one); Litter.Remove(one); Assert.AreEqual(4, Litter.Count); Litter.Clear(); Assert.AreEqual(0, Litter.Count);
        }
        [Test] public void Litter_does_not_follow_you_to_another_hall() { world.Apply(new LayoutData(), false); Litter.Drop(Vector2.zero, 2); world.Apply(new LayoutData(), false); Assert.AreEqual(0, Litter.Count); }
    }
}
