using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Dayanıklılık: yıpranma, arıza ihtimali, tamir, bakım fonu, teknisyen ve bozuk eşyanın geceye etkisi.
    public class WearTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Wear wear; Events events;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        void Open(int tier = 1, params GameSystem[] more)
        {
            wear = new Wear();
            events = new Events(new BreakdownEvent(), new DriftEvent());
            g = Make.Map(new GameSystem[] { wear, events }.Concat(more).ToArray());
            g.Core.seed = 7;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, 5000, "test");
        }
        ItemData Put(string type, int left = 100, float len = 0)
        {
            var d = Catalog.Get(type).NewData();
            if (len > 0) d.len = len;
            d.id = g.Venue.hall.nextId++;
            d.wear = 100 - left;
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Pass(int nights) { for (int i = 0; i < nights; i++) { g.SkipNight(); g.NextDay(); } }
        /// Geceyi arıza çıkana kadar oynar. Çıkmazsa sabaha varır ve null döner.
        Live UntilBroken()
        {
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            while (g.Phase == Phase.Night) { g.Tick(.5f); if (events.Lives.Count > 0) return events.Lives[0]; }
            g.NextDay();
            return null;
        }
        void Finish() { while (g.Phase == Phase.Night) g.Tick(.5f); }

        // ---------- yıpranma ----------
        [Test] public void Only_things_that_break_wear_out_and_every_night()
        {
            Open();
            foreach (var r in ItemStats.All) if (r.venue > 0) Put(r.key);
            Pass(3);
            foreach (var d in g.Venue.hall.items) Assert.AreEqual(ItemStats.Breaks(d.type) ? 100 - 3 * WearNumbers.PerNight : 100, Wear.Durability(d), d.type);
            Pass(30);
            foreach (var d in g.Venue.hall.items) Assert.AreEqual(ItemStats.Breaks(d.type) ? 0 : 100, Wear.Durability(d), d.type + ": sıfırın altına inmez");
        }

        [Test] public void A_save_without_the_field_reads_as_new()
        {
            Open();
            var worn = Put("jukebox", 40);
            worn.broken = true;
            string json = JsonUtility.ToJson(g.ToSave());
            StringAssert.Contains(",\"wear\":60,\"broken\":true", json);
            Game Load(string text) { var h = Game.Open(new Wear()); h.Load(JsonUtility.FromJson<SaveFile>(text)); return h; }
            var same = Load(json).Venue.hall.items.Single();
            Assert.AreEqual(40, Wear.Durability(same)); Assert.AreEqual(Wear.Broken, Game.I.OutOfUse(same));
            var old = Load(json.Replace(",\"wear\":60,\"broken\":true", "")).Venue.hall.items.Single();
            Assert.AreEqual(100, Wear.Durability(old)); Assert.IsNull(Game.I.OutOfUse(old)); Assert.AreEqual("jukebox", old.type);
        }

        // ---------- arıza ihtimali ----------
        [Test] public void The_chance_is_small_until_30_and_then_grows()
        {
            Open();
            var d = Put("aircon");
            float Chance(int left) { d.wear = 100 - left; return wear.Chance(d); }
            foreach (int left in new[] { 100, 60, 31, 30 }) Assert.AreEqual(0, Chance(left), "ilk geceler, dayanıklılık " + left);
            g.Core.night = WearNumbers.SmallFromNight;
            foreach (int left in new[] { 100, 60, 31, 30 }) Assert.AreEqual(WearNumbers.SmallChance, Chance(left), 1e-5f, "dayanıklılık " + left);
            float before = WearNumbers.SmallChance;
            for (int left = 29; left >= 0; left--) { float c = Chance(left); Assert.Greater(c, before, "dayanıklılık " + left); before = c; }
            Assert.AreEqual(WearNumbers.ChanceAtZero, before, 1e-4f);
            var chair = Put("sofa"); chair.wear = 100; Assert.AreEqual(0, wear.Chance(chair), "koltuk bozulmaz");
        }

        [Test] public void Nothing_breaks_in_the_first_nights_above_30_and_much_breaks_at_zero()
        {
            int Broken(int left)
            {
                int n = 0;
                for (int seed = 0; seed < 100; seed++)
                {
                    Open();
                    g.Core.seed = seed;
                    var d = Put("aircon", left);
                    if (UntilBroken() == null) continue;
                    n++;
                    Assert.IsTrue(d.broken); Assert.AreEqual(d.id, events.Lives[0].item);
                    Assert.That(g.Clock, Is.InRange(WearNumbers.From, WearNumbers.LastStart + 1));
                }
                return n;
            }
            Assert.AreEqual(0, Broken(WearNumbers.BreaksUnder));
            Assert.That(Broken(0), Is.InRange(45, 75), "100 gecede yaklaşık 60");
        }

        [Test] public void The_fund_the_technician_and_the_parts_lower_it()
        {
            var staff = new Staff(); var parts = new StaffTrouble();
            Open(1, staff, parts);
            var d = Put("aircon", 0);
            float before = wear.Chance(d);
            Assert.IsNull(wear.SetFund(1)); Assert.AreEqual(before * .6f, wear.Chance(d), 1e-4f);
            wear.SetFund(2); Assert.AreEqual(before * .3f, wear.Chance(d), 1e-4f);
            var w = staff.ForceHire(Role.Technician); w.loyalty = 3; w.skill = 3; Assert.AreEqual(before * .3f * .64f, wear.Chance(d), 1e-4f);
            w.skill = 5; Assert.AreEqual(before * .3f * .4f, wear.Chance(d), 1e-4f, "usta daha çok azaltır");
            parts.GiveParts(); Assert.AreEqual(before * .3f * .4f * .5f, wear.Chance(d), 1e-4f, "3.5'in yedek parçası");
            CollectionAssert.AreEquivalent(new[] { "Maintenance fund", "Technician", "Spare parts" }, g.Explain(Mod.Breakdown).Select(l => l.why));
        }

        [Test] public void The_fund_row_is_one_short_line_and_the_numbers_are_on_hover()
        {
            Open(); Put("aircon");
            var row = new VisualElement();
            wear.SetFund(2); wear.FundRow(row);
            Assert.AreEqual("Items wear out every night", row.Q<Label>(className: "wear-fund-total").text);
            Assert.AreEqual(PickingMode.Position, row.pickingMode);
            StringAssert.Contains("% a night, breakdowns x", row.tooltip);
            StringAssert.Contains($"Maintenance fund x{VenueStats.Number(WearNumbers.Fund[2].times)}", row.tooltip);
        }

        [Test] public void The_fund_is_paid_every_night_and_is_free_when_off()
        {
            Open();
            Put("aircon"); Put("neon"); Put("jukebox"); Put("sofa"); // bozulanlar 2100
            int cash = g.Cash;
            Pass(1); Assert.AreEqual(cash, g.Cash);
            wear.SetFund(2); Assert.AreEqual(7, wear.FundTonight, "2100'ün on binde otuz beşi");
            Pass(1); Assert.AreEqual(cash - 7, g.Cash);
            Assert.AreEqual("Maintenance", g.Report.lines.Single(l => l.stat == Stat.Cash).why);
            wear.SetFund(1); Assert.AreEqual(2, wear.FundTonight);
            g.Venue.hall.items.Clear(); Assert.AreEqual(0, wear.FundTonight, "bozulacak bir şey yok");
            g.OpenNight(); Assert.AreEqual("Only by day", wear.SetFund(0)); Assert.AreEqual(1, wear.Level);
        }

        // ---------- tamir ----------
        /// Bozuk eşya fiyatının beşte biri, çalışan eşya onun yıpranan kadarı (#417).
        [TestCase("roulette", 96, false, 24)] [TestCase("roulette", 0, false, 600)] [TestCase("roulette", 96, true, 600)] [TestCase("aircon", 55, false, 63)] [TestCase("aircon", 100, true, 140)] [TestCase("aircon", 99, false, 2)] [TestCase("aircon", 100, false, 0)]
        public void A_repair_costs_only_what_is_worn_unless_it_is_broken(string type, int left, bool broken, int price)
        {
            Open(2);
            var d = Put(type, left); d.broken = broken;
            Assert.AreEqual(price, Wear.RepairPrice(d));
        }

        [Test] public void A_repair_is_paid_and_makes_it_new()
        {
            Open();
            var d = Put("aircon", 55);
            Assert.AreEqual(63, Wear.RepairPrice(d));
            Assert.IsNull(wear.WhyNot(d)); Assert.IsTrue(wear.Repair(d));
            Assert.AreEqual(100, Wear.Durability(d)); Assert.AreEqual(4937, g.Cash);
            Assert.AreEqual("Nothing to repair", wear.WhyNot(d)); Assert.IsFalse(wear.Repair(d)); Assert.AreEqual(4937, g.Cash);
            var line = g.Core.today.lines.Single(l => l.why == "Repairs"); Assert.AreEqual(-63, line.amount); Assert.IsTrue(line.day);

            d.broken = true; g.Set(Stat.Cash, 139, "test");
            Assert.AreEqual("$1 short", wear.WhyNot(d)); Assert.IsFalse(wear.Repair(d)); Assert.IsTrue(d.broken);
            g.Set(Stat.Cash, 140, "test"); Assert.IsTrue(wear.Repair(d.Clone()), "panel kopyasını sorabilir");
            Assert.IsFalse(d.broken); Assert.AreEqual(0, g.Cash);
            d.wear = 50; g.OpenNight(); Assert.AreEqual("Only by day", wear.WhyNot(d));
        }

        [Test] public void Shortening_a_row_does_not_make_its_repair_cheap()
        {
            Open(2, new Shop(), new ItemShop());
            var row = Put("slot", 40, 6);
            g.SkipNight(); g.NextDay();
            row.broken = true; // tam bedel
            Assert.AreEqual(960, Wear.RepairPrice(row));
            row.len = 1; Assert.AreEqual(960, Wear.RepairPrice(row), "dün gece altı makineydi");
            row.len = 8; Assert.AreEqual(1280, Wear.RepairPrice(row));
        }

        [Test] public void Nothing_is_spent_before_the_first_night()
        {
            Open(1, new FirstNight());
            var d = Put("aircon", 10);
            Assert.AreEqual(FirstNight.Later, wear.WhyNot(d)); Assert.IsFalse(wear.Repair(d));
            Assert.AreEqual(FirstNight.Later, wear.SetFund(2)); Assert.AreEqual(0, wear.Level); Assert.AreEqual(5000, g.Cash);
        }

        // ---------- bozuk eşyanın geceye etkisi ----------
        [Test] public void A_broken_machine_earns_nothing_and_takes_no_seats()
        {
            var shift = new NightShift(); var stats = new VenueStats();
            Open(2, shift, stats);
            g.Set(Stat.Reputation, 100, "test");
            var ok = Put("slot", 100, 3); var bad = Put("slot", 50, 4); bad.broken = true;
            Assert.AreEqual(3, stats.Total(VenueStats.Five[2])); Assert.AreEqual(NightNumbers.GameAppeal, g.Explain(Mod.Appeal).Single(l => l.why == "Games").add);
            Assert.AreEqual("Broken", g.OutOfUse(bad));
            g.SkipNight();
            GameTable Table(ItemData d) => shift.Sim.Plan.tables.Single(t => t.id == d.id);
            Assert.Greater(Table(ok).hands, 0); Assert.AreEqual(0, Table(bad).hands); Assert.AreEqual(0, Table(bad).take);
        }

        [Test] public void A_machine_that_stops_in_the_night_stays_shut_until_someone_repairs_it()
        {
            var shift = new NightShift();
            Open(2, shift);
            g.Set(Stat.Reputation, 100, "test");
            var d = Put("slot", 100, 6);
            g.OpenNight();
            for (float t = 0; t < 30; t += .1f) g.Tick(.1f);
            var table = shift.Sim.Plan.tables.Single();
            Assert.Greater(table.players.Count, 0);
            Assert.IsNull(events.Try("2.1"));
            Assert.IsFalse(table.open, "aynı anda kapanır"); int hands = table.hands;
            Finish();
            Assert.AreEqual(hands, table.hands); Assert.IsEmpty(table.players);
            Assert.AreEqual(Phase.Report, g.Phase); Assert.IsTrue(d.broken);
            g.NextDay(); Assert.AreEqual("Broken", g.OutOfUse(d), "sabah da bozuk"); Assert.IsNull(g.WhyClosed(), "parasız oyuncu kilitlenmez");
            Pass(1); Assert.AreEqual(0, shift.Sim.Plan.tables.Single().hands);
            Assert.IsTrue(wear.Repair(d)); g.SkipNight(); Assert.Greater(shift.Sim.Plan.tables.Single().hands, 0);
        }

        [Test] public void Comfort_leaves_with_the_air_conditioner_and_comes_back_once()
        {
            var shift = new NightShift();
            Open(1, shift, new VenueStats());
            Put("hilo"); Put("sofa"); var d = Put("aircon");
            g.OpenNight(); g.Tick(1);
            Assert.AreEqual(9, shift.Sim.Plan.comfort); Assert.AreEqual(9, g.Value(Mod.Comfort));
            Assert.IsNull(events.Try("2.1"));
            Assert.AreEqual(3, shift.Sim.Plan.comfort); Assert.AreEqual(3, g.Value(Mod.Comfort));
            g.Tick(2); Assert.AreEqual(3, shift.Sim.Plan.comfort, "bir kere düşer");
            int cash = g.Cash, played = shift.Sim.Take;
            events.Attend(events.Lives[0]);
            Assert.AreEqual(cash - 140, g.Cash); Assert.AreEqual(played, shift.Sim.Take); Assert.AreEqual(100, Wear.Durability(d));
            Assert.AreEqual(9, shift.Sim.Plan.comfort); Assert.AreEqual(9, g.Value(Mod.Comfort)); Assert.IsNull(g.OutOfUse(d));
        }

        [Test] public void Broken_and_dark_machines_say_what_to_do()
        {
            Open(2, new Renovation(), new Staff());
            var a = Put("slot", 50, 2); Put("slot", 100, 1);
            Assert.IsNull(g.WhyClosed()); a.broken = true;
            Assert.AreEqual("Your machines need power or a repair", g.WhyClosed());
        }

        [Test] public void A_thing_repaired_tonight_does_not_break_again_tonight()
        {
            int broke = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                Open(); g.Core.seed = seed; var d = Put("aircon", 0);
                g.OpenNight(); g.Tick(1); Assert.IsNull(events.Try("2.1")); events.Attend(events.Lives[0]);
                while (g.Phase == Phase.Night) { g.Tick(.5f); broke += events.Lives.Count; }
            }
            Assert.AreEqual(0, broke);
        }

        // ---------- atlanan gece ----------
        [Test] public void Skipped_nights_wear_things_out_but_break_nothing()
        {
            Open();
            var d = Put("aircon", 20);
            Pass(6);
            Assert.AreEqual(0, Wear.Durability(d)); Assert.IsFalse(d.broken); Assert.AreEqual(5000, g.Cash);
        }

        // ---------- eski modlar ----------
        [Test] public void Old_modes_know_no_wear()
        {
            Game.Close();
            foreach (var hall in new[] { SampleHall.Make(), StoryHall.BackRoom() }) foreach (var d in hall.items) { Assert.AreEqual(0, d.wear); Assert.IsFalse(d.broken); }
            var e = Catalog.Get("roulette").NewData(); Assert.AreEqual(100, Wear.Durability(e)); Assert.IsFalse(Wear.IsBroken(e));
        }

        // ---------- ekran ----------
        [Test] public void The_panel_shows_the_bar_only_for_things_that_break()
        {
            Open();
            VisualElement Panel(ItemData d) { var p = new VisualElement(); wear.ItemPanel(d, p); return p; }
            Assert.AreEqual(0, Panel(Put("sofa")).childCount);
            string Text(VisualElement p) => string.Join("|", p.Query<Label>().ToList().Select(l => l.text));
            var good = Panel(Put("jukebox")); StringAssert.Contains("100%", Text(good)); Assert.IsNull(good.Q(className: "wear-repair"), "yeni eşyaya düğme yok");
            var used = Panel(Put("jukebox", 60)); StringAssert.Contains("60%", Text(used)); StringAssert.Contains("Repair for $64", Text(used));
            var worn = Panel(Put("jukebox", 20)); Assert.IsNotNull(worn.Q(className: "worn")); StringAssert.Contains("Can break down tonight: 27%", Text(worn));
            var dead = Put("jukebox", 20); dead.broken = true; var broken = Panel(dead); Assert.IsNotNull(broken.Q(className: "broken")); StringAssert.Contains("Out of use", Text(broken));
            var fresh = Panel(Catalog.Get("jukebox").NewData()); Assert.IsNull(fresh.Q(className: "wear-repair"), "daha alınmadı");
            StringAssert.Contains("Drift: 43%", Text(Panel(Put("roulette", 10))));
        }

        /// Taze eşya da durabilir: panel hem %100 hem bozuk demesin (#680).
        [Test] public void A_broken_item_never_shows_a_percentage()
        {
            Open();
            var d = Put("jukebox"); d.broken = true;
            var p = new VisualElement(); wear.ItemPanel(d, p);
            Assert.AreEqual("Broken", p.Q<Label>(className: "wear-value").text);
            Assert.AreEqual(0, p.Q(className: "wear-fill").style.width.value.value);
            Assert.IsFalse(p.Query<Label>().ToList().Any(l => l.text.Contains("%")));
            Assert.IsNotNull(p.Q(className: "wear-repair"));
        }

        [Test] public void Every_breaking_item_has_a_short_name_for_its_text()
        {
            Open(2);
            foreach (var r in ItemStats.All.Where(r => r.breaks && r.key != "roulette"))
            {
                var d = Put(r.key);
                Make.StayAshore(g); g.OpenNight();
                Assert.IsNull(events.Try("2.1"), r.key);
                var t = EventTexts.Get("2.1");
                foreach (var text in new[] { t.hint, t.solved, t.missed }) StringAssert.Contains(ItemNames.InText(d), text);
                Assert.LessOrEqual(t.hint.Length, 60, t.hint); StringAssert.IsMatch("^[A-Za-z0-9 ,.-]+$", t.hint + t.solved + t.missed);
                g.SkipNight(); StringAssert.Contains("A machine has stopped", t.hint, "ortak yazı geri gelir"); g.NextDay(); g.Venue.hall.items.Clear();
            }
        }
    }

    /// Salonun kendisiyle: kopyalama, taşıma, geri alma ve yürüyen teknisyen.
    public class WearHallTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Wear wear; Events events; Staff staff; Shop shop; NightShift shift;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            wear = new Wear(); staff = new Staff(); shop = new Shop(); shift = new NightShift();
            events = new Events(new BreakdownEvent(), new DriftEvent(), new PipeEvent());
            g = Make.Map(wear, staff, shop, new ItemShop(), shift, new Rooms(), new Renovation(), new Building(), events);
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            g.Venue.hall.works.Add(nameof(RenovationKind.Electricity));
            g.Set(Stat.Cash, 9000, "test");
            world.Apply(g.Venue.hall, false); world.ClearUndo(); shop.Settle();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; shop.Settle(); }; // GameRunner.HallChanged
        }
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        ItemData Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); d.x = x; d.z = z; Assert.IsTrue(world.CanPlace(d, out var why), why); return world.Add(d).data; }
        ItemData Real(ItemData d) => g.Venue.hall.items.Find(i => i.id == d.id);
        void Night() { g.SkipNight(); g.NextDay(); world.ClearUndo(); } // GameRunner geceden sonra listeyi siler
        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) { g.Tick(.05f); foreach (var a in crowd.all.ToArray()) a.Step(.05f); } }

        [Test] public void A_copy_is_a_new_item_and_costs_its_price()
        {
            var d = Put("jukebox", 0, 0);
            for (int i = 0; i < 3; i++) Night();
            Assert.AreEqual(88, Wear.Durability(d));
            Real(d).broken = true;
            int cash = g.Cash;
            var copy = Real(d).Clone(); copy.x = 3; // Kopyala düğmesi kaydın kopyasını koyar
            var added = world.Add(copy).data;
            Assert.AreEqual(100, Wear.Durability(added)); Assert.IsFalse(Wear.IsBroken(added)); Assert.AreEqual(cash - 800, g.Cash);
            Assert.AreEqual(88, Wear.Durability(d)); Assert.IsTrue(Wear.IsBroken(d));
        }

        [Test] public void Turning_or_moving_is_no_repair()
        {
            var d = Put("jukebox", 0, 0);
            var stale = d.Clone(); // elde kalmış eski kopya
            Night();
            Real(d).broken = true;
            stale.x = 2; stale.rot = 90;
            world.Replace(stale);
            Assert.AreEqual(96, Wear.Durability(d)); Assert.IsTrue(Wear.IsBroken(d)); Assert.AreEqual(2, Real(d).x);
        }

        [Test] public void A_repair_cannot_be_undone_or_redone()
        {
            var d = Put("jukebox", 0, 0);
            Night(); Night();
            var moved = Real(d).Clone(); moved.x = 1; world.Replace(moved);
            world.Undo(); Assert.IsTrue(world.CanRedo); Assert.AreEqual(92, Wear.Durability(d));
            int cash = g.Cash, price = Wear.RepairPrice(d); Assert.AreEqual(13, price, "$800'ün beşte birinin %8'i");
            Assert.IsTrue(wear.Repair(d));
            Assert.IsFalse(world.CanUndo); Assert.IsFalse(world.CanRedo);
            world.Undo(); world.Redo();
            Assert.AreEqual(100, Wear.Durability(d)); Assert.AreEqual(cash - price, g.Cash);
            moved = Real(d).Clone(); moved.x = 1; world.Replace(moved); world.Undo(); world.Redo();
            Assert.AreEqual(100, Wear.Durability(d)); Assert.AreEqual(cash - price, g.Cash);
        }

        [Test] public void Selling_and_taking_it_back_keeps_the_wear_and_the_money()
        {
            var d = Put("jukebox", 0, 0);
            Night(); Night();
            Real(d).broken = true;
            int cash = g.Cash;
            world.Remove(d.id); Assert.AreEqual(cash + 400, g.Cash, "satış kuralı aynı: yarı fiyat");
            world.Undo(); Assert.AreEqual(cash, g.Cash); Assert.AreEqual(92, Wear.Durability(d)); Assert.IsTrue(Wear.IsBroken(d));
        }

        // ---------- teknisyen ----------
        void Hire() { foreach (var w in staff.All.ToArray()) staff.Fire(w); staff.ForceHire(Role.Technician).skill = 3; StaffFloor.Sync(true); }

        [Test] public void The_technician_walks_over_and_repairs_it_for_free()
        {
            var d = Put("jukebox", 3, 2);
            Hire();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Real(d).wear = 80;
            Assert.IsNull(events.Try("2.1"));
            int cash = g.Cash;
            Run(2); Assert.IsTrue(Wear.IsBroken(d));
            Run(2); Assert.IsNotNull(events.Lives.Single().helper, "tıklanmadan gitti");
            Run(16); Assert.IsEmpty(events.Lives); Assert.IsFalse(Wear.IsBroken(d)); Assert.AreEqual(100, Wear.Durability(d)); Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void Clicking_only_hurries_the_technician()
        {
            var d = Put("jukebox", 3, 2);
            Hire();
            g.OpenNight();
            events.Try("2.1");
            int cash = g.Cash;
            var e = events.Lives.Single();
            Assert.AreEqual(0, e.what.Cost(e));
            Assert.IsTrue(g.Click(world.items[d.id]), "eşyanın kendisine de tıklanır"); Assert.IsNotNull(e.helper);
            Run(16); Assert.IsFalse(Wear.IsBroken(d)); Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void A_click_on_the_machine_repairs_it_before_its_card_opens()
        {
            var d = Put("slot", 0, 0); Put("slot", 3, 0);
            foreach (var w in staff.All.ToArray()) staff.Fire(w);
            g.OpenNight();
            Assert.IsFalse(g.Click(world.items[d.id]));
            Real(d).wear = 90; events.Try("2.1");
            Assert.IsTrue(Wear.IsBroken(d)); int cash = g.Cash, price = Wear.RepairPrice(d);
            Assert.IsTrue(g.Click(world.items[d.id])); Assert.IsFalse(Wear.IsBroken(d)); Assert.AreEqual(cash - price, g.Cash);
        }

        [Test] public void What_is_left_broken_is_repaired_after_a_technicians_first_night()
        {
            var a = Put("jukebox", 0, 0); var b = Put("slot", 3, 0);
            Real(a).broken = Real(b).broken = true;
            Night(); Assert.IsTrue(Wear.IsBroken(a) && Wear.IsBroken(b), "teknisyen yok");
            Hire();
            int cash = g.Cash;
            Assert.IsTrue(g.OpenNight());
            Assert.IsTrue(Wear.IsBroken(a) && Wear.IsBroken(b), "aynı gün işe alınan teknisyen ilk geceden önce bedava tamir etmez");
            g.SkipNight(); g.NextDay();
            Assert.IsFalse(Wear.IsBroken(a) || Wear.IsBroken(b), "bir gece çalıştıktan sonra sabaha tamir eder");
            Assert.AreEqual(cash, g.Cash);
            Real(a).broken = true;
            Assert.IsTrue(g.OpenNight());
            Assert.IsFalse(Wear.IsBroken(a), "yerleşmiş teknisyen kapı açılmadan tamir eder");
            Assert.IsTrue(shift.Sim.Plan.tables.Single().open, "geceye yetişti");
        }
    }
}
