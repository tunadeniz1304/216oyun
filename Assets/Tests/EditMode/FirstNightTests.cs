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
    /// Yönlendirmeli ilk gece. Asıl kural: ilk geceye kadar ne yapılırsa yapılsın gece açılabilir.
    public class FirstNightTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        FirstNight First => g.Find<FirstNight>();
        Staff Staff => g.Find<Staff>();
        LayoutData Hall => g.Venue.hall;
        List<ItemData> Tables => Hall.items.FindAll(i => HouseEdge.Of(i.type) != null);
        static ItemDef D(string key) => Catalog.Get(key);

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            World.I = null; Crowd.I = null;
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        // ---------- oyuncunun eli: BuildController ile aynı kurallar ----------
        /// Gerçek oyunun bütün sistemleriyle, 1. mekân haritadan alınmış.
        void Buy1() { g = Game.Open(Game.FindSystems()); g.NewGame(); Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1))); }

        string Save() => JsonUtility.ToJson(g.ToSave());
        void Load(string json)
        {
            g = Game.Open(Game.FindSystems());
            g.Load(JsonUtility.FromJson<SaveFile>(json));
            if (world) { Wipe(); world.Apply(Hall, false); world.ClearUndo(); }
        }

        void Settle() { if (world) g.Venue.hall = world.data; g.Find<Shop>().Settle(); }

        /// size -1: en küçük, 0: ilk boy, 1: en büyük.
        static ItemData Sized(ItemData d, int size)
        {
            var def = D(d.type);
            var n = d.Clone();
            float Pick(Dim m) => size < 0 ? m.min : size > 0 ? m.max : m.def;
            if (def.len != null) n.len = Pick(def.len);
            if (def.wid != null) n.wid = Pick(def.wid);
            n.scale = size < 0 ? .7f : size > 0 ? 1.5f : 1;
            return n;
        }

        bool Buy(string key, int size = 0, Vector2? at = null)
        {
            var d = Sized(D(key).NewData(), size);
            if (GameMode.Locked(D(key)) || FirstNight.WhyNot(null, d) != null || !GameMode.Afford(null, d)) return false;
            if (!world) { d.id = Hall.nextId++; Hall.items.Add(d); Settle(); return true; }
            if (at is { } p) { d.x = p.x; d.z = p.y; world.ClampToRoom(d); if (!world.CanPlace(d, out _)) return false; }
            else if (GuideView.FreeSpot(world, d) is { } spot) d = spot;
            else return false;
            world.Add(d);
            Settle();
            return true;
        }

        bool Resize(ItemData old, int size)
        {
            var n = Sized(old, size);
            if (world) { world.ClampToRoom(n); if (!world.CanPlace(n, out _) && world.CanPlace(old, out _)) return false; }
            if (n.Same(old) || FirstNight.WhyNot(old, n) != null || !GameMode.Afford(old, n)) return false;
            if (world) { Wipe(); world.Replace(n); Whole(); }
            else Hall.items[Hall.items.IndexOf(old)] = n;
            Settle();
            return true;
        }

        void Sell(ItemData d)
        {
            if (world) world.Remove(d.id); else Hall.items.Remove(d);
            Settle();
        }

        /// Gündüz haritaya gidip dönmek.
        void Map() { g.OpenMap(); g.CloseMap(); }

        /// Yalnız yönlendirmenin söylediğini yaparak geceyi açar. Açamazsa test düşer.
        void Follow(string how)
        {
            for (int i = 0; i < 12; i++)
            {
                First.Advance();
                var step = First.Step;
                Assert.AreEqual(step == GuideStep.Open, g.WhyClosed() == null, $"{how}: {step}, neden: {g.WhyClosed()}");
                if (step == GuideStep.Table) Assert.IsTrue(Buy(First.Cheapest.key), $"{how}: masa alınamadı, kasa {g.Cash}");
                else if (step == GuideStep.Dealer)
                {
                    if (Staff.All.FirstOrDefault(w => w.Role == Role.Dealer) is { } dealer) Staff.Assign(dealer, First.Problem.id);
                    else Assert.AreNotEqual(0, Staff.Hire(Role.Dealer, 0).table, $"{how}: yeni krupiye masaya oturmadı"); // işe alınan kendiliğinden oturur (#412)
                }
                else if (step == GuideStep.Reach) Carry(First.Problem, how);
                else { Assert.IsTrue(g.OpenNight(), how); Assert.AreEqual(Phase.Night, g.Phase, how); return; }
            }
            Assert.Fail($"{how}: gece açılamadı, adım {First.Step}, kasa {g.Cash}");
        }

        void Carry(ItemData d, string how)
        {
            var spot = GuideView.FreeSpot(world, d);
            Assert.IsNotNull(spot, $"{how}: masaya yer yok");
            world.Replace(spot);
            Settle();
        }

        // ---------- salon ----------
        void Stage()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(Hall, false);
            world.ClearUndo();
        }
        /// Test oyun açılmadan çalışır: boyu değişen eşya yeniden kurulsun diye önce kaldırılır.
        void Wipe() { foreach (var p in world.items.Values) Object.DestroyImmediate(p.gameObject); world.items.Clear(); }
        void Whole() { Wipe(); world.Apply(world.data, false); }

        // ---------- kilitlenme yok ----------
        /// Bir hamle: adı ve yapılabildiyse true dönen işi.
        IEnumerable<(string name, Func<bool> go)> Moves()
        {
            foreach (var key in new[] { "hilo", "barbut" })
                foreach (int size in new[] { -1, 0, 1 })
                    yield return ($"buy {key} {size}", () => Buy(key, size));
            for (int i = 0; i < Math.Min(Tables.Count, 3); i++)
            {
                int k = i;
                yield return ($"sell table {k}", () => { Sell(Tables[k]); return true; });
                foreach (int size in new[] { -1, 1 }) yield return ($"resize {k} to {size}", () => Resize(Tables[k], size));
                yield return ($"assign to {k}", () => { if (Staff.All.Count == 0) return false; Staff.Assign(Staff.All[0], Tables[k].id); return true; });
            }
            yield return ("no table", () => { if (Staff.All.Count == 0) return false; Staff.Assign(Staff.All[0], 0); return true; });
            yield return ("fire", () => { if (Staff.All.Count == 0) return false; Staff.Fire(Staff.All[0]); return true; });
            yield return ("hire", () => Staff.All.Count < 2 && Staff.Hire(Role.Dealer, 0) != null);
            yield return ("sell the furniture", () => { var old = Hall.items.Find(i => HouseEdge.Of(i.type) == null); if (old == null) return false; Sell(old); return true; });
            yield return ("job ads until broke", () => { bool any = false; while (Staff.Refresh(Role.Dealer)) any = true; return any; });
            yield return ("a card takes $500", () => { if (g.Cash < 500) return false; g.Add(Stat.Cash, -500, "Card"); return true; });
            yield return ("map and back", () => { Map(); return true; });
        }

        /// Durumu belirleyen her şey. Aynı duruma iki yoldan gelinirse bir kere denenir.
        string Key() => $"{g.Cash}|{string.Join(",", Hall.items.Select(i => $"{i.type}{ItemStats.Price(i)}{(Staff.DealerOf(i.id) != null ? "*" : "")}").OrderBy(x => x))}|{Staff.All.Count}|{Staff.All.Count(w => w.table == 0)}";

        [Test] public void No_order_of_spending_locks_the_player_out()
        {
            Buy1();
            var seen = new HashSet<string> { Key() };
            var now = new List<(string save, string path)> { (Save(), "start") };
            int tried = 0;
            for (int depth = 0; depth < 5; depth++)
            {
                var next = new List<(string, string)>();
                foreach (var (save, path) in now)
                {
                    Load(save); // hamleden önce kayıt açılır: arada kapatıp açmak da denenmiş olur
                    int count = Moves().Count();
                    bool changed = false;
                    for (int m = 0; m < count; m++)
                    {
                        if (changed) Load(save);
                        var (name, go) = Moves().ElementAt(m);
                        if (!(changed = go()) || !seen.Add(Key())) continue;
                        Assert.GreaterOrEqual(g.Cash, 0, path + " > " + name);
                        var after = Save();
                        next.Add((after, path + " > " + name));
                        Follow(path + " > " + name);
                        tried++;
                    }
                }
                now = next;
            }
            TestContext.Out.WriteLine($"{tried} ayrı durum denendi");
            Assert.Greater(tried, 350); // 437-474 arası çıkıyor; #728 öncesi her yüklemede değişen satış değeri sayıyı şişiriyordu
        }

        /// Gerçek salonda rastgele yürüyüş: yer seçme, taşıma, çevirme, geri alma, ileri alma ve kayıttan açma da var.
        [Test] public void Nothing_done_in_the_real_hall_locks_the_player_out([NUnit.Framework.Range(1, 20)] int seed)
        {
            Buy1();
            Stage();
            var dice = new System.Random(seed);
            float R(float half) => (float)(dice.NextDouble() * 2 - 1) * half;
            var path = "start";
            for (int i = 0; i < 25; i++)
            {
                var all = Moves().ToList();
                string name;
                int pick = dice.Next(12);
                if (pick < 3) { name = "buy anywhere"; Buy(dice.Next(3) == 0 ? "barbut" : "hilo", dice.Next(3) - 1, new Vector2(R(4), R(3.5f))); }
                else if (pick < 6)
                {
                    name = "move or turn";
                    var floor = Hall.items.FindAll(x => !D(x.type).wall && !D(x.type).flat);
                    if (floor.Count > 0)
                    {
                        var n = floor[dice.Next(floor.Count)].Clone();
                        n.x = R(4.5f); n.z = R(4); n.rot = dice.Next(8) * 45;
                        world.ClampToRoom(n);
                        if (world.CanPlace(n, out _)) { world.Replace(n); Settle(); }
                    }
                }
                else if (pick == 6) { name = "undo"; Wipe(); world.Undo(); Whole(); Settle(); }
                else if (pick == 7) { name = "redo"; Wipe(); world.Redo(); Whole(); Settle(); }
                else if (pick == 8) { name = "save and load"; Load(Save()); }
                else { var (n, go) = all[dice.Next(all.Count)]; name = n; go(); }
                path += " > " + name;

                var here = Save();
                Follow(path);
                Load(here);
            }
        }

        [Test] public void A_table_nobody_can_reach_is_pointed_out_and_can_be_moved()
        {
            Buy1();
            Stage();
            // köşedeki masanın çevresi sandıklarla kapalı
            void Put(string type, float x, float z, float rot = 0) { var d = D(type).NewData(); d.x = x; d.z = z; d.rot = rot; world.ClampToRoom(d); world.Add(d); }
            foreach (var i in Hall.items.ToList()) Sell(i);
            Assert.IsTrue(Buy("hilo", 0, new Vector2(3.2f, 3)));
            g.Add(Stat.Cash, 5000, "Test");
            for (float x = -.4f; x <= 4.4f; x += .4f) Put("crate", x, .1f);
            for (float z = .1f; z <= 3.9f; z += .4f) Put("crate", -.4f, z);
            Settle();
            Staff.Assign(Staff.All[0], Tables[0].id);
            Assert.AreEqual(GuideStep.Reach, First.Step);
            Assert.AreEqual("Guests cannot reach your table", g.WhyClosed());
            Assert.AreSame(Tables[0], First.Problem);
            Assert.IsFalse(g.OpenNight());
            Follow("kapalı köşe");
        }

        [Test] public void An_expensive_card_in_the_morning_does_not_lock_the_player_out()
        {
            var events = new Events(new DearCard());
            g = Game.Open(new FirstNight(), new Staff(), new Shop(), new ItemShop(), new NightShift(), events, new CityMap());
            g.NewGame();
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1)));
            Assert.IsTrue(events.Open("3.1"));
            events.Pick("bonus");
            events.Continue();
            Assert.AreEqual(50, g.Cash);
            Follow("sabah kartı");
        }
        class DearCard : CardEvent
        {
            public override string Id => "3.1";
            public override string SpeakerName => "Test";
            public override int Cost(string key) => key == "bonus" ? 1450 : 0;
            public override Outcome Choose(string key) => Outcome.Done;
        }

        // ---------- açılış avansı ----------
        [Test] public void The_advance_only_fills_the_gap_and_only_without_a_table()
        {
            Buy1();
            Assert.AreEqual(0, First.Advance(), "para varken avans yok");
            g.Set(Stat.Cash, 150, "Test");
            Assert.AreEqual(250, First.Advance());
            Assert.AreEqual(400, g.Cash);
            Assert.AreEqual(0, First.Advance(), "ikinci kez verilmez");
            Assert.IsTrue(g.Core.today.lines.Exists(l => l.why == "Opening advance" && l.amount == 250));
            Assert.IsTrue(Buy("hilo"));
            Assert.AreEqual(0, g.Cash);
            Assert.AreEqual(0, First.Advance(), "masa varken avans yok");
            Sell(Tables[0]);
            Assert.AreEqual(400, g.Cash);
            Assert.AreEqual(0, First.Advance(), "masayı satmak para kazandırmaz");
        }

        [Test] public void After_the_first_night_there_is_no_advance()
        {
            Buy1();
            Follow("ilk gece");
            g.SkipNight(); g.NextDay();
            foreach (var t in Tables) Sell(t);
            g.Set(Stat.Cash, 0, "Test");
            Assert.AreEqual(0, First.Advance());
            Assert.AreEqual(0, g.Cash);
        }

        // ---------- diğer harcamalar ----------
        [Test] public void Only_game_tables_are_sold_before_the_first_night()
        {
            Buy1();
            foreach (var def in Catalog.All)
            {
                var d = def.NewData();
                bool game = HouseEdge.Of(def.key) != null;
                Assert.AreEqual(game && ItemStats.Of(def.key).venue > 0, GameMode.InShop(def), def.key);
                Assert.AreEqual(game ? null : FirstNight.Later, FirstNight.WhyNot(null, d), def.key);
            }
            int cash = g.Cash;
            foreach (var key in new[] { "bar", "chair", "plant", "poster", "aircon" }) Assert.IsFalse(Buy(key), key);
            Assert.AreEqual(cash, g.Cash);

            Follow("ilk gece");
            g.SkipNight(); g.NextDay();
            foreach (var r in ItemStats.All)
            {
                Assert.AreEqual(r.venue > 0 && !ItemShop.Removed(r.key), GameMode.InShop(D(r.key)), r.key);
                Assert.IsNull(FirstNight.WhyNot(null, D(r.key).NewData()), r.key);
            }
            Assert.IsTrue(Buy("chair"));
        }

        [Test] public void The_old_furniture_can_be_sold_or_painted()
        {
            Buy1();
            var tea = Hall.items.Find(i => i.type == "tea");
            var other = tea.Clone(); other.colB = 2;
            Assert.IsNull(FirstNight.WhyNot(tea, other), "renk bedava");
            Sell(tea);
            Assert.Greater(g.Cash, 1500);
        }

        /// Hi-Lo ile barbut başta birlikte alınamaz (DECISIONS D-30 Ek 4): hangisiyle açacağı oyuncunun ilk kararıdır.
        [TestCase("hilo", "barbut")] [TestCase("barbut", "hilo")] [TestCase("hilo", "hilo")]
        public void The_second_table_waits_for_the_first_night(string first, string second)
        {
            Buy1();
            Assert.IsTrue(Buy(first));
            g.Add(Stat.Cash, 5000, "test"); // parası yetse de
            Assert.AreEqual(FirstNight.Later, FirstNight.WhyNot(null, D(second).NewData()));
            Assert.IsFalse(Buy(second));

            Sell(Tables[0]);
            Assert.IsTrue(Buy(second), "ilk masasını değiştirebilmeli");
            Assert.IsNull(FirstNight.WhyNot(Tables[0], Sized(Tables[0], 1)), "masasını büyütebilmeli");

            Follow("ikinci masa");
            g.SkipNight(); g.NextDay();
            Assert.IsTrue(Buy(first), "ilk geceden sonra serbest");
        }

        // ---------- adımlar ----------
        [Test] public void The_reason_on_the_closed_button_matches_the_step()
        {
            Buy1();
            void Is(GuideStep step, string why) { Assert.AreEqual(step, First.Step); Assert.AreEqual(why, g.WhyClosed()); Assert.AreEqual(why == null, g.WhyClosed() == null); }
            Is(GuideStep.Table, "Buy a game table first"); Assert.IsFalse(g.OpenNight());
            Assert.IsTrue(Buy("barbut"));
            Is(GuideStep.Dealer, "Your table needs a dealer"); Assert.IsFalse(g.OpenNight());
            Assert.AreSame(Tables[0], First.Problem);
            Staff.Assign(Staff.All[0], Tables[0].id);
            Is(GuideStep.Open, null);
            Staff.Assign(Staff.All[0], 0);
            Is(GuideStep.Dealer, "Your table needs a dealer");
            Sell(Tables[0]);
            Is(GuideStep.Table, "Buy a game table first");
        }

        [Test] public void Closing_the_game_halfway_keeps_the_step()
        {
            Buy1();
            void Again(GuideStep step) { Assert.AreEqual(step, First.Step); int cash = g.Cash; Load(Save()); Assert.AreEqual(step, First.Step); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(Phase.Day, g.Phase); }
            Again(GuideStep.Table);
            Assert.IsTrue(Buy("hilo")); Again(GuideStep.Dealer);
            Staff.Assign(Staff.All[0], Tables[0].id); Again(GuideStep.Open);

            // gece kapatan o akşama döner, yönlendirme de öyle
            string evening = null;
            g.OnSave = f => evening = JsonUtility.ToJson(f);
            Assert.IsTrue(g.OpenNight());
            g.Tick(20);
            Assert.AreEqual(GuideStep.None, First.Step);
            Load(evening);
            Assert.AreEqual(GuideStep.Open, First.Step);
        }

        [Test] public void A_save_past_the_first_night_shows_no_guide()
        {
            Buy1();
            Follow("ilk gece");
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            void Without(string when) // bu sistemden önce alınmış kayıt
            {
                var f = JsonUtility.FromJson<SaveFile>(Save());
                f.systems.RemoveAll(s => s.id == nameof(FirstNight));
                Load(JsonUtility.ToJson(f));
                Assert.AreEqual(GuideStep.None, First.Step, when);
                Assert.IsFalse(First.Guiding, when);
                Assert.IsTrue(GameMode.InShop(D("bar")), when);
            }
            Without("ilk gecenin raporu");
            g.NextDay();
            Without("ikinci sabah");
            foreach (var t in Tables) Sell(t);
            Load(Save());
            Assert.AreEqual(GuideStep.None, First.Step, "masasız kalsa da geri dönmez");
        }

        [Test] public void An_old_save_from_the_first_morning_is_guided_even_when_the_money_is_gone()
        {
            Buy1();
            var bar = D("bar").NewData(); bar.id = Hall.nextId++; Hall.items.Add(bar); Settle(); // eskiden alınabiliyordu
            g.Add(Stat.Cash, -500, "Old shopping");
            var f = JsonUtility.FromJson<SaveFile>(Save());
            f.systems.RemoveAll(s => s.id == nameof(FirstNight));
            Load(JsonUtility.ToJson(f));
            Assert.AreEqual(100, g.Cash);
            Assert.AreEqual(GuideStep.Table, First.Step);
            Assert.IsTrue(Hall.items.Exists(i => i.type == "bar"));
            Follow("eski kayıt");
        }

        /// Dükkândaki ilk gün notu kısadır ve yalnız ilk geceden önce geçerlidir (#896).
        [Test] public void The_shop_note_is_short_and_only_for_the_first_night()
        {
            Assert.AreEqual("More opens after night 1", FirstNight.LaterItems);
            Assert.IsFalse(FirstNight.LaterItems.Contains('\n'));
            Buy1();
            Assert.IsTrue(First.Guiding);
            var chair = D("chair").NewData();
            Assert.AreEqual(FirstNight.Later, FirstNight.WhyNot(null, chair));
            Follow("ilk gece");
            g.SkipNight(); g.NextDay();
            Assert.IsFalse(First.Guiding);
            Assert.IsNull(FirstNight.WhyNot(null, chair), "ilk geceden sonra notun dediği şey açılmalı");
        }

        [Test] public void The_second_venue_is_not_guided()
        {
            Buy1();
            Follow("ilk gece");
            g.SkipNight(); g.NextDay(); g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            Assert.AreEqual(GuideStep.None, First.Step);
            Assert.IsTrue(GameMode.InShop(D("bar")));
        }

        [Test] public void On_the_map_before_the_first_venue_nothing_is_guided()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame();
            Assert.AreEqual(GuideStep.None, First.Step);
            Assert.AreEqual(0, First.Advance());
        }

        // ---------- dükkân ----------
        [Test] public void A_locked_item_names_its_venue()
        {
            Buy1();
            for (int day = 0; day < 2; day++)
            {
                int locked = 0;
                foreach (var def in Catalog.All)
                {
                    if (!GameMode.InShop(def) || !GameMode.Locked(def)) continue;
                    locked++;
                    int venue = ItemStats.Of(def.key).venue;
                    Assert.AreEqual($"Venue {venue}", GameMode.LockLabel(def), def.key);
                    Assert.AreEqual($"Opens at venue {venue}", GameMode.LockReason(def), def.key);
                }
                Assert.AreEqual(ItemStats.All.Count(r => r.venue > 1 && (day > 0 || HouseEdge.Of(r.key) != null)), locked);
                if (day == 0) { Follow("ilk gece"); g.SkipNight(); g.NextDay(); }
            }
        }

        [Test] public void Every_price_the_player_sees_comes_from_the_table()
        {
            Buy1();
            foreach (var def in Catalog.All)
                foreach (int size in new[] { -1, 0, 1 })
                {
                    var d = Sized(def.NewData(), size);
                    Assert.AreEqual(ItemStats.Price(d), Economy.Price(d), def.key);
                    Assert.AreEqual(ItemStats.Price(d), Economy.Worth(d), def.key + " bugün alınan tam fiyatına döner");
                }
            Assert.AreEqual("hilo", First.Cheapest.key);
            Assert.IsTrue(Buy("hilo", 1));
            Assert.AreEqual(1500 - ItemStats.Price(Tables[0]), g.Cash);
        }

        // ---------- mekân ----------
        [Test] public void The_first_venue_is_the_back_room_without_tables()
        {
            Buy1();
            Assert.AreEqual(1, Hall.room.look);
            Assert.IsFalse(Hall.items.Exists(i => HouseEdge.Of(i.type) != null || i.type is "round" or "coffee"));
            Assert.IsTrue(Hall.items.Exists(i => i.type == "tea"));
            Assert.IsTrue(StoryHall.BackRoom().items.Exists(i => i.type == "round"), "eski modun odası değişmedi");
        }

        [Test] public void The_owner_gets_a_title()
        {
            Assert.AreEqual("Back Room Owner", VenueDefs.Of(1).title);
            Buy1();
            g.OpenMap();
            var page = new VisualElement();
            var map = g.Find<CityMap>();
            Assert.IsTrue(map.DrawPage(Phase.Map, page));
            map.Select(CityDrawing.Place.BackRoom);
            Assert.IsTrue(map.Card.Query<Label>().ToList().Exists(l => l.text == "Back Room Owner"));
        }

        [Test] public void Old_modes_never_hear_about_the_guide()
        {
            Game.Close();
            foreach (var def in Catalog.All) Assert.IsNull(FirstNight.WhyNot(null, def.NewData()), def.key);
        }

        // ---------- ok ----------
        /// Cümle hiçbir yerde gösterdiğinin üstüne gelmez, ekrandan taşmaz ve okundan kopmaz.
        [Test] public void The_sentence_never_covers_what_it_points_at()
        {
            foreach (var screen in new[] { new Rect(0, 0, 1920, 1080), new Rect(0, 0, 1662, 1247), new Rect(0, 0, 2520, 1080) })
                foreach (var target in new[] { new Vector2(75, 40), new Vector2(160, 150), new Vector2(260, 70), new Vector2(420, 260) })
                    foreach (float words in new[] { 180f, 330f, 560f })
                        for (float x = 14; x + target.x < screen.width - 14; x += 97)
                            for (float y = 14; y + target.y < screen.height - 14; y += 83)
                            {
                                var at = new Rect(new Vector2(x, y), target);
                                var keep = new[] { new Rect(20, 780, screen.width - 40, 200), new Rect(screen.width - 346, 104, 326, 700) };
                                var (side, say, arrow) = GuideView.Fit(at, new Vector2(words, 62), screen, keep);
                                string how = $"{screen.size} {at} {side} {say}";
                                Assert.IsFalse(say.Overlaps(at), how);
                                Assert.IsFalse(arrow.Overlaps(at), how);
                                Assert.IsTrue(say.xMin >= 0 && say.yMin >= 0 && say.xMax <= screen.width && say.yMax <= screen.height, how);
                                bool upright = side is GuideView.Side.Up or GuideView.Side.Down;
                                Assert.IsTrue(upright ? arrow.xMin >= say.xMin - 1 && arrow.xMax <= say.xMax + 1 : arrow.yMin >= say.yMin - 1 && arrow.yMax <= say.yMax + 1, how);
                            }
        }
    }
}
