using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Tadilatların tablosu ve ekransız kuralları.
    public class RenovationTests
    {
        [TearDown] public void Down() => Game.Close();

        static readonly RenovationKind[] Kinds = VenueNumbers.Renovations.Select(r => r.kind).ToArray();
        static RenovationDef Def(RenovationKind k) => Renovation.Of(k);
        static ItemData Put(Game g, string type, float len = 0) { var d = Catalog.Get(type)?.NewData() ?? new ItemData { type = type }; if (len > 0) d.len = len; d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }

        static Game Day(out Renovation works, params GameSystem[] more)
        {
            works = new Renovation();
            var g = Game.Open(new GameSystem[] { works }.Concat(more));
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            g.Set(Stat.Cash, 3000, "test");
            return g;
        }

        // ---------- tablo ----------
        [Test] public void The_table_is_the_one_in_the_document()
        {
            void Row(RenovationKind k, int price, int appeal, int comfort) { var r = Def(k); Assert.AreEqual((price, appeal, comfort), (r.price, r.appeal, r.comfort), k.ToString()); }
            Row(RenovationKind.Walls, 300, 0, 5); Row(RenovationKind.Floor, 400, 4, 0); Row(RenovationKind.Electricity, 600, 0, 0); Row(RenovationKind.Water, 500, 0, 0); Row(RenovationKind.Paint, 200, 3, 0);
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(RenovationKind)), Kinds); Assert.AreEqual(2, VenueNumbers.MachineLimit); StringAssert.Contains($"only {VenueNumbers.MachineLimit} machines", Def(RenovationKind.Electricity).about);
        }

        // ---------- satın alma ----------
        [Test] public void Each_one_costs_its_price_works_at_once_and_is_sold_once([ValueSource(nameof(Kinds))] RenovationKind kind)
        {
            var g = Day(out var works); var r = Def(kind); float appeal = g.Value(Mod.Appeal), comfort = g.Value(Mod.Comfort);
            Assert.IsFalse(Renovation.Has(kind)); Assert.IsNull(works.WhyNot(r)); Assert.IsTrue(works.Buy(r));
            Assert.IsTrue(Renovation.Has(kind)); Assert.AreEqual(1, Renovation.Done); Assert.AreEqual(3000 - r.price, g.Cash); Assert.AreEqual(appeal + r.appeal, g.Value(Mod.Appeal)); Assert.AreEqual(comfort + r.comfort, g.Value(Mod.Comfort));
            Assert.AreEqual("Already done", works.WhyNot(r)); Assert.IsFalse(works.Buy(r)); Assert.AreEqual(3000 - r.price, g.Cash); Assert.AreEqual(1, g.Venue.hall.works.Count); Assert.AreEqual(comfort + r.comfort, g.Value(Mod.Comfort));
            var line = g.Core.today.lines.Single(l => l.why == r.name); Assert.AreEqual(-r.price, line.amount); Assert.IsTrue(line.day, "gündüz harcaması");
        }
        [Test] public void Paint_gives_appeal_and_nothing_else() { var g = Day(out var works); var before = All(g); works.Buy(Def(RenovationKind.Paint)); var after = All(g); before[0] += 3; CollectionAssert.AreEqual(before, after); }
        static float[] All(Game g) => new[] { Mod.Appeal, Mod.Comfort, Mod.Security, Mod.Privacy, Mod.Demand, Mod.HeatGain, Mod.Costs, Renovation.PipeBurst, Renovation.Complaints }.Select(g.Value).ToArray();

        [Test] public void What_cannot_be_bought_says_why_and_changes_nothing()
        {
            var g = Day(out var works); string before = JsonUtility.ToJson(g.Venue.hall); void No(string part) { int cash = g.Cash; foreach (var r in VenueNumbers.Renovations) { StringAssert.Contains(part, works.WhyNot(r)); Assert.IsFalse(works.Buy(r)); } Assert.AreEqual(cash, g.Cash); Assert.AreEqual(before, JsonUtility.ToJson(g.Venue.hall)); }
            g.Set(Stat.Cash, 199, "test"); No("short"); Assert.AreEqual("$1 short", works.WhyNot(Def(RenovationKind.Paint))); g.Set(Stat.Cash, 9000, "test"); g.OpenNight(); No("by day");
            Game.Close(); Assert.IsFalse(Renovation.Has(RenovationKind.Walls), "oyun yokken"); Assert.AreEqual(0, Renovation.Done); var map = Make.Map(works = new Renovation()); Assert.IsNotNull(works.WhyNot(Def(RenovationKind.Walls)), "mekân yokken");
        }

        [Test] public void Nothing_is_sold_before_the_first_night_has_opened()
        {
            var g = Day(out var works, new FirstNight()); string before = JsonUtility.ToJson(g.Venue.hall);
            foreach (var r in VenueNumbers.Renovations) { Assert.AreEqual(FirstNight.Later, works.WhyNot(r)); Assert.IsFalse(works.Buy(r)); }
            Assert.AreEqual(3000, g.Cash); Assert.AreEqual(before, JsonUtility.ToJson(g.Venue.hall)); Assert.AreEqual(0, g.CountOf(Renovation.Counter));
            g.SkipNight(); g.NextDay(); foreach (var r in VenueNumbers.Renovations) Assert.IsTrue(works.Buy(r), r.name); Assert.AreEqual(1000, g.Cash);
        }

        [Test] public void A_new_venue_starts_with_its_own_old_building()
        {
            var g = Day(out var works); foreach (var r in VenueNumbers.Renovations) works.Buy(r); var first = g.Venue.hall; g.OpenMap(); g.Set(Stat.Cash, 9000, "test"); g.MoveIn(VenueDefs.Of(2).Make(), 6000);
            Assert.AreEqual(0, Renovation.Done); Assert.IsFalse(works.HasPlumbing); Assert.IsTrue(works.Buy(Def(RenovationKind.Walls))); Assert.AreEqual(1, Renovation.Done); Assert.AreEqual(5, first.works.Count, "eski mekânın tadilatı kendinde kalır");
        }

        /// #326: ilk tadilat hedefi sayacı, ödülü çarpanı kullanır.
        [Test] public void Goals_can_see_the_first_renovation_and_halve_the_next_price()
        {
            var goal = new Probe(); var g = Day(out var works, goal); goal.mods = m => { if (g.CountOf(Renovation.Counter) == 1) m.Times(Renovation.PriceTimes, .5f, "First renovation"); };
            Assert.AreEqual(0, g.CountOf(Renovation.Counter)); works.Buy(Def(RenovationKind.Walls)); Assert.AreEqual(2700, g.Cash); Assert.AreEqual(1, g.CountOf(Renovation.Counter));
            Assert.AreEqual(300, works.Price(Def(RenovationKind.Electricity))); works.Buy(Def(RenovationKind.Electricity)); Assert.AreEqual(2400, g.Cash); works.Buy(Def(RenovationKind.Water)); Assert.AreEqual(1900, g.Cash, "indirim bir kere");
        }

        // ---------- #324'ün okuyacağı iki değer ----------
        [Test] public void Old_pipes_burst_more_and_repaired_walls_calm_the_neighbours()
        {
            var g = Day(out var works); Assert.AreEqual(2, g.Value(Renovation.PipeBurst)); Assert.AreEqual(1, g.Value(Renovation.Complaints));
            works.Buy(Def(RenovationKind.Water)); Assert.AreEqual(1, g.Value(Renovation.PipeBurst)); Assert.AreEqual(1, g.Value(Renovation.Complaints)); works.Buy(Def(RenovationKind.Walls)); Assert.AreEqual(.5f, g.Value(Renovation.Complaints)); Assert.AreEqual(1, g.Value(Renovation.PipeBurst));
        }

        // ---------- su ----------
        [Test] public void A_toilet_needs_the_plumbing()
        {
            var rooms = new Rooms(); var g = Day(out var works, rooms); var toilet = RoomDefs.Of(RoomKind.Toilet);
            Assert.AreEqual("Needs plumbing first", rooms.WhyNot(toilet)); Assert.IsFalse(rooms.Buy(toilet)); Assert.IsNull(rooms.WhyNot(RoomDefs.Of(RoomKind.Bar))); works.Buy(Def(RenovationKind.Water)); Assert.IsTrue(rooms.Buy(toilet)); Assert.AreEqual(3000 - 500 - 600, g.Cash);
        }
        [Test] public void Without_water_a_sink_does_nothing_and_says_so()
        {
            var g = Day(out var works); var sink = Put(g, "wc"); Assert.AreEqual("No water", g.OutOfUse(sink)); StringAssert.StartsWith("No water", Renovation.Trouble(sink)); works.Buy(Def(RenovationKind.Water)); Assert.IsNull(g.OutOfUse(sink)); Assert.IsNull(Renovation.Trouble(sink)); foreach (var d in g.Venue.hall.items) if (d != sink) Assert.IsNull(g.OutOfUse(d), d.type);
        }
        /// Tadilattan önce tuvalet susuz satılıyordu.
        [Test] public void A_toilet_from_an_older_save_keeps_its_room_and_gets_its_water()
        {
            var rooms = new Rooms(); var old = Make.Map(rooms); old.MoveIn(VenueDefs.Of(1).Make(), 1500); old.Set(Stat.Cash, 3000, "test"); Assert.IsTrue(rooms.Buy(RoomDefs.Of(RoomKind.Toilet))); var sink = Put(old, "wc"); int cash = old.Cash; string json = JsonUtility.ToJson(old.ToSave()); StringAssert.Contains(",\"works\":[]", json);
            var works = new Renovation(); var g = Game.Open(new Rooms(), works, new VenueStats()); g.Load(JsonUtility.FromJson<SaveFile>(json.Replace(",\"works\":[]", "")));
            Assert.IsTrue(Rooms.Has(RoomKind.Toilet)); Assert.IsTrue(works.HasPlumbing); Assert.AreEqual(1, Renovation.Done); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(0, g.CountOf(Renovation.Counter), "oyuncu almadı, sayılmaz"); Assert.IsNull(g.OutOfUse(g.Venue.hall.items.Find(i => i.id == sink.id)));
            Assert.IsTrue(g.Explain(Mod.Comfort).Exists(l => l.why == "Toilet" && l.add == 4)); Assert.AreEqual("Already done", works.WhyNot(Def(RenovationKind.Water)));
        }

        // ---------- elektrik ----------
        [Test] public void Every_game_without_a_dealer_is_a_machine() { Make.Day(); foreach (var g in HouseEdge.Games) Assert.AreEqual(GamePacks.Of(g.key)?.Machine ?? !HouseEdge.NeedsDealer(g.key), Renovation.IsMachine(g.key), g.key); var tab = Catalog.All.Where(d => d.Machine).Select(d => d.key).ToArray(); CollectionAssert.AreEquivalent(new[] { "slot", "rocket", "mines", "videopoker", "plinko" }.Concat(ItemPacks.All.OfType<GamePack>().Where(p => p.Machine).Select(p => p.Key)), tab); CollectionAssert.AreEquivalent(tab.Append("fortune"), Catalog.All.Where(d => Renovation.IsMachine(d.key)).Select(d => d.key), "dükkânın makineleri ve çark (BALANCE 2.1)"); foreach (var key in new[] { "hilo", "barbut", "tombala", "bar", "aircon", "jukebox", "neon", "tv", "autoroulette" }) Assert.IsFalse(Renovation.IsMachine(key), key); }

        [Test] public void The_old_wiring_runs_the_first_two_machines()
        {
            var g = Day(out var works); var a = Put(g, "fortune"); var table = Put(g, "hilo"); var b = Put(g, "slot", 1); Assert.IsNull(g.OutOfUse(a)); Assert.IsNull(g.OutOfUse(b)); var c = Put(g, "rocket"); var d = Put(g, "slot", 1);
            Assert.IsNull(g.OutOfUse(a)); Assert.IsNull(g.OutOfUse(b)); Assert.AreEqual("No power", g.OutOfUse(c)); Assert.AreEqual("No power", g.OutOfUse(d)); Assert.IsNull(g.OutOfUse(table), "masaya elektrik gerekmez"); StringAssert.Contains("already runs 2", Renovation.Trouble(c));
            g.Venue.hall.items.Remove(a); Assert.IsNull(g.OutOfUse(c), "biri gidince sıradaki açılır"); Assert.AreEqual("No power", g.OutOfUse(d)); works.Buy(Def(RenovationKind.Electricity)); foreach (var i in g.Venue.hall.items) Assert.IsNull(g.OutOfUse(i), i.type);
        }
        [Test] public void A_slot_row_counts_every_machine_in_it()
        {
            var g = Day(out var works); var row = Put(g, "slot", 3); Assert.AreEqual(3, Renovation.Machines(row)); Assert.AreEqual("No power", g.OutOfUse(row)); StringAssert.Contains("this row has 3 machines", Renovation.Trouble(row)); var wheel = Put(g, "fortune"); Assert.AreEqual(1, Renovation.Machines(wheel), "çarkın boyu makine sayısı değildir"); Assert.IsNull(g.OutOfUse(wheel), "sığmayan sıra öbürünü engellemez");
            row.len = 1; Assert.IsNull(g.OutOfUse(row)); Assert.IsNull(g.OutOfUse(wheel)); row.len = 2; Assert.IsNull(g.OutOfUse(row)); Assert.AreEqual("No power", g.OutOfUse(wheel), "ilk konan önce");
            var copy = wheel.Clone(); Assert.AreEqual("No power", g.OutOfUse(copy), "panel kopyasını sorar"); copy = row.Clone(); copy.len = 3; Assert.AreEqual("No power", g.OutOfUse(copy));
        }
        [Test] public void The_shop_can_ask_before_buying() { var g = Day(out _); ItemData New(int len) { var d = Catalog.Get("slot").NewData(); d.len = len; return d; } Assert.IsNull(Renovation.Trouble(New(2))); Assert.IsNotNull(Renovation.Trouble(New(3))); Put(g, "fortune"); Assert.IsNull(Renovation.Trouble(New(1))); Assert.IsNotNull(Renovation.Trouble(New(2))); Assert.AreEqual(1, g.Venue.hall.items.Count(i => i.type is "slot" or "fortune")); }

        [Test] public void A_machine_without_power_takes_no_players_and_no_seats()
        {
            var g = Day(out var works, new NightShift(), new VenueStats()); g.Set(Stat.Reputation, 100, "test"); var on = Put(g, "slot", 2); var off = Put(g, "slot", 4); var stats = g.Find<VenueStats>(); var seats = VenueStats.Five[2]; Assert.AreEqual(2, stats.Total(seats)); Assert.AreEqual(NightNumbers.GameAppeal, g.Explain(Mod.Appeal).Single(l => l.why == "Games").add);
            Make.PlayNight(g); var sim = g.Find<NightShift>().Sim; Assert.Greater(sim.Plan.tables.Single(t => t.id == on.id).hands, 0); Assert.AreEqual(0, sim.Plan.tables.Single(t => t.id == off.id).hands); g.NextDay(); g.Set(Stat.Cash, 3000, "test"); works.Buy(Def(RenovationKind.Electricity)); Assert.AreEqual(6, stats.Total(seats)); Make.PlayNight(g); Assert.Greater(g.Find<NightShift>().Sim.Plan.tables.Single(t => t.id == off.id).hands, 0);
        }

        [Test] public void The_doors_stay_shut_when_nothing_can_be_played()
        {
            var g = Day(out var works, new Staff()); Assert.IsNull(g.WhyClosed()); var row = Put(g, "slot", 3); Assert.AreEqual("Your machines have no power", g.WhyClosed()); Assert.IsFalse(g.OpenNight()); Put(g, "hilo"); Assert.AreEqual("Your games need power or a dealer", g.WhyClosed()); g.Find<Staff>().Assign(g.Find<Staff>().All[0], g.Venue.hall.items[^1].id); Assert.IsNull(g.WhyClosed());
            g.Venue.hall.items.RemoveAt(g.Venue.hall.items.Count - 1); row.len = 2; Assert.IsNull(g.WhyClosed(), "sırayı kısaltmak da yeter: parasız kalan kilitlenmez"); row.len = 3; works.Buy(Def(RenovationKind.Electricity)); Assert.IsNull(g.WhyClosed());
        }

        [Test] public void Wiring_is_not_sold_where_there_are_no_machines()
        {
            var g = Day(out var works, new ItemShop()); var wiring = Def(RenovationKind.Electricity);
            Assert.AreEqual("Useful from venue 2", works.WhyNot(wiring)); Assert.IsFalse(works.Buy(wiring)); Assert.AreEqual(3000, g.Cash); Assert.IsNull(works.WhyNot(Def(RenovationKind.Water)));
            var gift = Put(g, "slot", 3); Assert.IsNull(works.WhyNot(wiring), "makine bir yoldan geldiyse işe yarar"); g.Venue.hall.items.Remove(gift);
            g.OpenMap(); g.Set(Stat.Cash, 9000, "test"); g.MoveIn(VenueDefs.Of(2).Make(), 6000); Assert.IsNull(works.WhyNot(wiring)); Assert.IsTrue(works.Buy(wiring));
        }

        [Test] public void The_card_says_which_machines_are_off_or_that_there_are_none()
        {
            var g = Day(out var works, new ItemShop()); StringAssert.Contains("Not needed here: no gaming machines", Renovation.PowerNote()); g.OpenMap(); g.Set(Stat.Cash, 9000, "test"); g.MoveIn(VenueDefs.Of(2).Make(), 6000); Assert.IsNull(Renovation.PowerNote(), "burada satılıyor, henüz sorun yok");
            Put(g, "fortune"); Put(g, "slot", 1); Assert.IsNull(Renovation.PowerNote()); Put(g, "slot", 3); Put(g, "fortune"); Assert.AreEqual("2 of 6 machines run. No power: Slots x3, Wheel of fortune.", Renovation.PowerNote()); works.Buy(Def(RenovationKind.Electricity)); Assert.IsNull(Renovation.PowerNote());
        }

        // ---------- kayıt ----------
        [Test] public void Renovations_are_saved_with_the_hall()
        {
            var g = Day(out var works); works.Buy(Def(RenovationKind.Floor)); works.Buy(Def(RenovationKind.Water)); var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave())); string hall = JsonUtility.ToJson(g.Venue.hall);
            var h = Game.Open(works = new Renovation()); h.Load(file); Assert.AreEqual(hall, JsonUtility.ToJson(h.Venue.hall)); foreach (var k in Kinds) Assert.AreEqual(k is RenovationKind.Floor or RenovationKind.Water, Renovation.Has(k), k.ToString()); Assert.AreEqual(2, h.CountOf(Renovation.Counter));
        }
        [Test] public void A_save_from_before_renovations_still_opens()
        {
            var g = Day(out _); Put(g, "hilo"); string json = JsonUtility.ToJson(g.ToSave()); StringAssert.Contains(",\"works\":[]", json); var h = Game.Open(new Renovation(), new VenueStats()); h.Load(JsonUtility.FromJson<SaveFile>(json.Replace(",\"works\":[]", "")));
            Assert.IsNotNull(h.Venue.hall.works); Assert.AreEqual(0, Renovation.Done); Assert.IsTrue(h.Venue.hall.items.Exists(i => i.type == "hilo")); Assert.Greater(h.Value(Mod.Comfort), 0); Assert.IsTrue(h.Find<Renovation>().Buy(Def(RenovationKind.Walls)));
        }
        [Test] public void A_renovation_this_version_does_not_know_is_harmless() { var g = Day(out var works); g.Venue.hall.works.Add("Aquarium"); Assert.AreEqual(0, Renovation.Done); Assert.AreEqual(0, g.Value(Mod.Appeal)); Assert.IsTrue(works.Buy(Def(RenovationKind.Paint))); }
    }

    /// Tadilat gerçek salonda: yalnız kendi izini siler, eşyalara dokunmaz, geri alınmaz.
    public class RenovationHallTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; Renovation works; Shop shop;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; oldWorld = World.I; oldCrowd = Crowd.I; world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            g = Game.Open(works = new Renovation(), shop = new Shop(), new ItemShop(), new Rooms()); g.NewGame(); Enter(1);
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down() { Game.Close(); GameMode.OldMenu = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject); World.I = oldWorld; Crowd.I = oldCrowd; }

        void Enter(int tier) { if (g.Phase != Phase.Map) g.OpenMap(); g.Set(Stat.Cash, 30000, "test"); g.MoveIn(VenueDefs.Of(tier).Make(), VenueDefs.Of(tier).price); Clear(); world.Apply(g.Venue.hall, false); world.ClearUndo(); shop.Settle(); }
        void Clear() { foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear(); }

        /// Kabuğun her parçası: köşe sayısı, renkleri ve yeri.
        Dictionary<string, string> Shell()
        {
            var parts = new Dictionary<string, string>();
            foreach (var f in world.room.GetComponentsInChildren<MeshFilter>(true)) { var m = f.sharedMesh; double sum = 0, uv = 0; foreach (var v in m.vertices) sum += v.x * 3.1 + v.y * 7.7 + v.z * 13.3; foreach (var t in m.uv) uv += t.x * 17 + t.y * 29; string mat = string.Join(",", f.GetComponent<MeshRenderer>().sharedMaterials.Select(x => x ? x.name : "")); parts[f.name + parts.Count(p => p.Key.StartsWith(f.name))] = $"{m.vertexCount} {sum:F3} {uv:F3} {mat}"; }
            return parts;
        }
        static string[] Changed(Dictionary<string, string> a, Dictionary<string, string> b) => a.Keys.Union(b.Keys).Where(k => !a.TryGetValue(k, out var x) || !b.TryGetValue(k, out var y) || x != y).ToArray();
        bool Exists(string name) => world.room.GetComponentsInChildren<Transform>(true).Any(t => t.name == name);
        string Things() => string.Join("\n", world.data.items.Select(i => JsonUtility.ToJson(i) + world.items[i.id].transform.position.ToString("F4")));

        [Test] public void Each_renovation_changes_what_it_repairs_and_moves_nothing([Values(1, 2)] int tier)
        {
            if (tier == 2) Enter(2); var plant = Catalog.Get("plant").NewData(); Assert.IsTrue(ItemShop.FindSpot(world, plant)); world.Add(plant); var door = crowd.DoorInside;
            foreach (var r in VenueNumbers.Renovations)
            {
                if (tier == 1 && r.kind == RenovationKind.Electricity) { Assert.IsFalse(works.Buy(r), "makine yokken satılmaz"); continue; }
                string things = Things(); var before = Shell(); int cash = g.Cash; Assert.IsTrue(works.Buy(r), r.name); works.DayStart(); /* bitmiş hâli (#962) */ Assert.AreEqual(cash - works.FullPrice(r), g.Cash); var changed = Changed(before, Shell());
                Assert.IsNotEmpty(changed, r.name + ": görünmüyor"); Assert.AreEqual(things, Things(), "eşyalar yerinde"); Assert.AreEqual(door, crowd.DoorInside); Assert.IsTrue(world.CanUndo, "önceki hamle geri alınabilir kalır (#503)");
                bool Hit(string part) => changed.Any(c => c.StartsWith(part)); Assert.AreEqual(r.kind == RenovationKind.Floor, Hit("Boards") || Hit("Grime"), r.name + " zemin"); if (r.kind is RenovationKind.Walls or RenovationKind.Paint) Assert.IsTrue(Hit("High0") && Hit("High1"), r.name + " duvar"); if (r.kind == RenovationKind.Electricity) Assert.IsTrue(Hit("High0") && !Hit("High1")); if (r.kind == RenovationKind.Water) Assert.IsTrue(Hit("High1") && !Hit("High0")); Assert.AreEqual(r.kind == RenovationKind.Paint, Hit("Door"), r.name + " kapı ve tabela");
            }
            Assert.IsEmpty(world.room.GetComponentsInChildren<Collider>(true), "fareyle seçilecek bir şey yok");
        }

        // ---------- yarım iş (#962) ----------
        void Morning() { g.SkipNight(); g.NextDay(); g.Set(Stat.Cash, 30000, "test"); }
        bool Tools => world.GetComponentsInChildren<Transform>(true).Any(t => t.name == "WorkTools");
        static readonly RenovationKind[] All = VenueNumbers.Renovations.Select(r => r.kind).ToArray();

        [Test] public void The_work_looks_half_done_until_the_next_morning([Values(1, 2, 3)] int tier)
        {
            if (tier > 1) Enter(tier);
            world.Changed += works.PlaceTools;
            foreach (var k in new[] { RenovationKind.Walls, RenovationKind.Paint, RenovationKind.Floor, RenovationKind.Water }) Assert.IsTrue(works.Buy(Renovation.Of(k)), k.ToString());
            var half = Shell();
            Assert.IsTrue(Renovation.Half(RenovationKind.Walls)); Assert.IsTrue(Tools); Assert.IsNotEmpty(works.ToolSpots);
            Morning();
            Assert.IsFalse(All.Any(Renovation.Half)); Assert.IsFalse(Tools); Assert.IsEmpty(works.ToolSpots); Assert.IsTrue(Renovation.Has(RenovationKind.Walls));
            var done = Shell(); Assert.IsNotEmpty(Changed(half, done).Where(c => c.StartsWith("High")), "duvar ertesi gün değişmedi");
            world.Rebuild(); CollectionAssert.IsEmpty(Changed(done, Shell()), "sabahki salon bitmiş salonla aynı");
        }

        [Test] public void The_points_and_the_goal_do_not_wait_for_the_morning()
        {
            float appeal = g.Value(Mod.Appeal); works.Buy(Renovation.Of(RenovationKind.Paint)); Assert.IsTrue(Renovation.Half(RenovationKind.Paint));
            float now = g.Value(Mod.Appeal); Assert.AreEqual(appeal + works.Gives(Renovation.Of(RenovationKind.Paint)).appeal, now); Assert.AreEqual(1, g.CountOf(Renovation.Counter)); Assert.AreEqual(1, Renovation.Done);
            works.DayStart(); Assert.AreEqual(now, g.Value(Mod.Appeal), "sabah puan değiştirmez");
        }

        [Test] public void The_half_done_wall_is_kept_in_the_save_and_dropped_by_moving()
        {
            works.Buy(Renovation.Of(RenovationKind.Walls)); var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Game.Close(); g = Game.Open(works = new Renovation(), shop = new Shop(), new ItemShop(), new Rooms()); g.Load(file); Assert.IsTrue(Renovation.Half(RenovationKind.Walls));
            Assert.IsNotNull(JsonUtility.FromJson<PaidList>("{\"lines\":[]}").half, "eski kayıt");
            Enter(2); Assert.IsFalse(Renovation.Half(RenovationKind.Walls)); works.DoAll(); Assert.IsFalse(All.Any(Renovation.Half), "hazır yapılan bina bitmiştir");
        }

        [Test] public void The_tools_stand_by_the_wall_and_never_shut_a_path([Values(1, 2, 3)] int tier)
        {
            if (tier > 1) Enter(tier);
            g.Set(Stat.Cash, 500000, "test"); works.DoAll(); g.Find<Rooms>().OpenAll(); if (tier == 2) ClubVenue.Furnish(g); if (tier == 3) CasinoVenue.Furnish(g);
            Clear(); world.Apply(g.Venue.hall, false);
            var hall = HallPlan.All(world.data); var open = new List<bool>(); void Read(List<bool> to) { for (float x = hall.xMin + .1f; x < hall.xMax; x += .2f) for (float z = hall.yMin + .1f; z < hall.yMax; z += .2f) to.Add(world.nav.IsFree(new Vector2(x, z))); } Read(open);
            world.Changed += works.PlaceTools; works.HalfAll(); var after = new List<bool>(); Read(after); CollectionAssert.AreEqual(open, after, "yürüme haritası");
            Assert.IsNotEmpty(works.ToolSpots, "hiç takım konmadı");
            foreach (var s in works.ToolSpots)
            {
                foreach (var p in world.items.Values.Where(p => !p.def.wall && !p.def.flat)) { Assert.IsFalse(s.Overlaps(p.Footprint, 0), $"{p.data.type} üstünde"); foreach (var seat in p.seats) Assert.IsFalse(s.Contains(new Vector2(seat.Pos.x, seat.Pos.z)) || s.Contains(seat.Behind), $"{p.data.type} koltuğunda"); }
                var h = HallPlan.Hall(world.data); Assert.IsTrue(h.yMax - s.c.y < .4f || h.xMax - s.c.x < .4f, "duvar dibinde değil"); Assert.IsTrue(world.nav.IsFree(s.c - s.ay * (s.h.y + .3f)), "önünden geçilmiyor");
                Assert.IsFalse(works.ToolSpots.Any(o => o.c != s.c && o.Overlaps(s, 0)), "takımlar üst üste");
            }
        }

        [Test] public void A_rivals_hall_is_never_half_done() { works.Buy(Renovation.Of(RenovationKind.Walls)); var ours = g.Core.venue; g.Core.venue = new VenueData { tier = 1, hall = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(ours.hall)) }; bool half = Renovation.Half(RenovationKind.Walls); g.Core.venue = ours; Assert.IsFalse(half); Assert.IsTrue(Renovation.Half(RenovationKind.Walls)); }

        [Test] public void The_hall_after_the_opening_scene_still_needs_every_renovation() { Assert.IsTrue(Exists("WornFloor")); Assert.AreEqual(7, world.data.room.floor, "eski tahta"); Assert.AreEqual(1, world.data.room.look); works.Buy(Renovation.Of(RenovationKind.Floor)); Assert.IsFalse(Exists("WornFloor")); Assert.AreEqual(4, world.data.room.floor, "parke"); Assert.AreEqual(1, world.data.room.look, "sokak ve oda ölçüsü değişmez"); }
        [Test] public void The_screen_of_a_machine_without_power_is_dark_by_day()
        {
            Game.Close(); g = Game.Open(works = new Renovation(), shop = new Shop(), new ItemShop(), new Rooms(), new Machines()); g.NewGame(); Enter(2); g.Find<Machines>().BuildUI(null);
            PlacedItem New(string type) { var d = Catalog.Get(type).NewData(); Assert.IsTrue(ItemShop.FindSpot(world, d), type); return world.Add(d); } var a = New("rocket"); var b = New("mines"); var c = New("rocket"); Assert.IsTrue(a.Screen.On && b.Screen.On); Assert.IsFalse(c.Screen.On);
            world.Remove(a.data.id); Assert.IsTrue(c.Screen.On, "biri gidince sıradaki açılır"); var d = New("mines"); Assert.IsFalse(d.Screen.On); works.Buy(Renovation.Of(RenovationKind.Electricity)); Assert.IsTrue(d.Screen.On);
        }
        [Test] public void A_floor_the_player_chose_is_kept_and_only_mended() { var r = world.data.room; world.SetRoom(new RoomData { w = r.w, d = r.d, look = r.look, wall = r.wall, wood = r.wood, floor = 5 }, true); Assert.IsTrue(Exists("WornFloor"), "bedava renk seçmek zemini onarmaz"); works.Buy(Renovation.Of(RenovationKind.Floor)); Assert.AreEqual(5, world.data.room.floor); Assert.IsFalse(Exists("WornFloor")); }
        [Test] public void Undoing_an_item_never_takes_back_a_renovation() { works.Buy(Renovation.Of(RenovationKind.Walls)); var d = Catalog.Get("plant").NewData(); Assert.IsTrue(ItemShop.FindSpot(world, d)); int cash = g.Cash; world.Add(d); Assert.Less(g.Cash, cash); while (world.CanUndo) world.Undo(); Assert.AreEqual(cash, g.Cash); Assert.IsTrue(Renovation.Has(RenovationKind.Walls)); while (world.CanRedo) world.Redo(); Assert.IsTrue(Renovation.Has(RenovationKind.Walls)); }
        [Test] public void The_wear_stays_flat_enough_to_walk_on_and_lay_a_rug_over() { foreach (var f in world.room.GetComponentsInChildren<MeshFilter>().Where(f => f.transform.parent.name == "WornFloor")) Assert.Less(f.sharedMesh.bounds.max.y, .0085f, f.name); }

        /// Eski modlarda tadilat yoktur: salon, kayıtta ne yazarsa yazsın eskisi gibi çizilir.
        [Test] public void Old_modes_look_and_play_as_before()
        {
            Game.Close();
            foreach (var make in new System.Func<LayoutData>[] { SampleHall.Make, StoryHall.Make, StoryHall.BackRoom })
            {
                Clear(); var l = make(); world.Apply(l, false); Assert.IsNull(HallState.Of(l)); Assert.IsFalse(Exists("WornFloor")); var plain = Shell(); Clear(); l = make(); l.works.AddRange(RenovationNames); l.room.book += 1; world.Apply(l, false); CollectionAssert.IsEmpty(Changed(plain, Shell())); Assert.IsFalse(Renovation.Has(RenovationKind.Walls)); foreach (var i in l.items) Assert.IsTrue(Renovation.Powered(i));
            }
        }
        static IEnumerable<string> RenovationNames => VenueNumbers.Renovations.Select(r => r.kind.ToString());

        /// Oyundan çıkıp aynı ölçüdeki eski salona geçince kabuk yeniden çizilir.
        [Test] public void Leaving_the_game_redraws_the_same_back_room_the_old_way() { Clear(); world.Apply(StoryHall.BackRoom(), false); Assert.IsTrue(Exists("WornFloor")); Game.Close(); Clear(); world.Apply(StoryHall.BackRoom(), false); Assert.IsFalse(Exists("WornFloor")); }
    }
}
