using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Casino.Tests
{
    /// Sic Bo (#967): küçük/büyük bahsi, üç zarlı fanus, kısa canlandırma, gece ve kayıt.
    public class SicBoTests
    {
        bool oldFewer;
        GameObject root;
        Built built;
        SicBoRound round;

        [SetUp] public void Up()
        {
            oldFewer = Effects.Fewer;
            Effects.Fewer = false;
            ItemPacks.Reset();
            ItemNames.Register();
            Game.Close();
            GameMode.OldMenu = false;
        }

        [TearDown] public void Down()
        {
            if (root) Object.DestroyImmediate(root);
            (Effects.Fewer, GameMode.OldMenu) = (oldFewer, false);
            Game.Close();
            ItemPacks.Reset();
            ItemNames.Register();
        }

        void Table()
        {
            var d = Catalog.Get("sicbo").NewData();
            built = Catalog.Build(d);
            root = new GameObject("sicbo");
            foreach (var p in built.partMeshes)
            {
                var g = new GameObject(p.kind);
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = p.pos;
            }
            round = (SicBoRound)new SicBoPack().MakeRound(root.transform, built, built.seats.Count(s => s.kind == SeatKind.Table));
        }

        static ItemData Item(string key) { var d = Catalog.Get(key).NewData(); d.id = 1; return d; }

        // ---------- oyunun yeri ve kartı ----------
        [Test] public void It_is_a_dealer_table_at_the_nightclub()
        {
            var info = HouseEdge.Of("sicbo"); var def = Catalog.Get("sicbo"); var stat = ItemStats.Of("sicbo");
            Assert.IsNotNull(info); Assert.AreEqual("Sic Bo", info.name); Assert.AreEqual("Sic Bo", def.name);
            Assert.IsInstanceOf<SicBoPack>(GamePacks.Of("sicbo"));
            Assert.IsTrue(HouseEdge.NeedsDealer("sicbo")); Assert.IsFalse(info.machine);
            Assert.AreEqual(2, stat.venue); Assert.AreEqual(900, stat.price); Assert.IsTrue(stat.breaks);
            CollectionAssert.Contains(VenueDefs.Of(2).games, "sicbo");
            CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, "sicbo");
            CollectionAssert.DoesNotContain(VenueDefs.Of(3).games, "sicbo");
            var g = Make.Map(new ItemShop()); g.MoveIn(Make.Room(1), 0); Assert.IsTrue(GameMode.Locked(def)); Game.Close();
            g = Make.Map(new ItemShop()); g.MoveIn(Make.Room(2), 0); Assert.IsFalse(GameMode.Locked(def)); Assert.IsTrue(GameMode.InShop(def)); Game.Close();
            GameMode.OldMenu = true; Assert.IsNull(HouseEdge.Of("sicbo")); CollectionAssert.DoesNotContain(Catalog.All, def);
            GameMode.OldMenu = false;
            Assert.AreEqual("sicbodice", HallSounds.SoundOf("sicbo")); Assert.AreEqual("sicbodice", TableSounds.Of("sicbo"));
            Assert.IsTrue(TableSounds.Main("sicbodice"));
            Assert.AreEqual("chips", WinSignature.Sound("sicbo"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == HallSounds.SoundOf("sicbo")));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == WinSignature.Sound("sicbo")));
        }

        [Test] public void Sic_bo_dice_sound_is_heard_in_the_round()
        {
            Assert.AreEqual("sicbodice", GamePacks.Of("sicbo").HandSound);
            Assert.AreEqual("sicbodice", HallSounds.SoundOf("sicbo"));
            Assert.AreEqual("sicbodice", TableSounds.Of("sicbo"));
            Assert.IsTrue(TableSounds.Main("sicbodice"));
            Assert.AreEqual("chips", WinSignature.Sound("sicbo"));
            Assert.IsTrue(SoundKit.All.Any(s => s.name == "sicbodice"));
            Table();
            var said = new List<string>();
            round.Sounded = (sound, _) => said.Add(sound);
            round.Begin(new int?[] { -1, 1 }, new Random(3));
            while (!round.Ready) round.Step(.015f);
            foreach (var sound in said) CollectionAssert.Contains(TableSounds.All, sound);
            CollectionAssert.Contains(said, "sicbodice", "zarlar sonuca varınca kendi sesi duyulur");
            CollectionAssert.DoesNotContain(said, "dice");
        }

        [Test] public void The_card_shows_the_house_edge_of_small_and_big()
        {
            var info = HouseEdge.Of("sicbo");
            Assert.AreEqual(1, info.rules.Length); Assert.AreEqual("Small or big", info.rules[0].name);
            Assert.AreEqual(1f / 12f, info.rules[0].edge, 1e-6f);
            var d = Item("sicbo");
            foreach (int rule in new[] { 0, 1, 2, 8 }) { d.rule = rule; Assert.AreEqual(1f / 12f, HouseEdge.Edge(d), 1e-6f); }
            Assert.AreEqual("8.3%", EdgePanel.Percent(HouseEdge.Edge(d)));
            StringAssert.Contains("House keeps 8.3%", EdgePanel.Say(d, 2));
            StringAssert.Contains("3 seats", ItemShop.Gist(d));
            StringAssert.Contains("keeps 8.3%", ItemShop.Gist(d));
            Assert.AreEqual(1, CostNumbers.BigPay(info));
        }

        /// Yüz bin el: kasanın payı kartta yazan 1/12'ye yakın kalır.
        [Test] public void A_hundred_thousand_hands_keep_the_edge_on_the_card()
        {
            var info = HouseEdge.Of("sicbo"); var dice = new Random(967);
            long take = 0; const int hands = 100000, bet = 10;
            for (int i = 0; i < hands; i++) take += HouseEdge.Deal(info, bet, HouseEdge.Edge(Item("sicbo")), dice);
            float kept = take / (hands * (float)bet);
            Assert.AreEqual(1f / 12f, kept, .01f);
            Assert.AreEqual("8.3%", EdgePanel.Percent(HouseEdge.Edge(Item("sicbo"))));
        }

        // ---------- masadaki el ----------
        [Test] public void The_table_has_three_seats_a_dealer_and_three_dice()
        {
            var d = Catalog.Get("sicbo").NewData();
            foreach (int variant in new[] { 0, 1 })
            {
                d.variant = variant;
                var b = Catalog.Build(d);
                Assert.AreEqual(4, b.seats.Count);
                Assert.AreEqual(3, b.seats.Count(s => s.kind == SeatKind.Table));
                Assert.AreEqual(1, b.seats.Count(s => s.kind == SeatKind.Dealer));
                for (int i = 0; i < 3; i++) Assert.IsNotNull(b.partMeshes.Find(p => p.kind == SicBoTable.DiePart(i)));
                Assert.IsNotNull(b.partMeshes.Find(p => p.kind == SicBoTable.DomePart));
                Assert.AreEqual(3, b.partMeshes.Count(p => p.kind.StartsWith("seat") && p.kind.EndsWith("stack")));
                Assert.Greater(b.mesh.vertexCount, 0);
                var m = b.mesh.bounds;
                Assert.That(m.min.y, Is.InRange(-.001f, .01f));
                Assert.LessOrEqual(m.max.y, b.height + .02f);
                float x = Mathf.Max(m.max.x - b.footC.x, b.footC.x - m.min.x), z = Mathf.Max(m.max.z - b.footC.y, b.footC.y - m.min.z);
                Assert.LessOrEqual(x, b.footS.x / 2f + .08f); Assert.LessOrEqual(z, b.footS.y / 2f + .08f);
                foreach (var n in b.mesh.normals) Assert.That(n.sqrMagnitude, Is.InRange(.9f, 1.1f));
            }
        }

        [Test] public void The_dice_always_show_a_true_result_for_the_players()
        {
            Table();
            var dice = new Random(9);
            for (int n = 0; n < 400; n++)
            {
                int seats = dice.Next(1, 4);
                var results = new int?[seats];
                for (int i = 0; i < seats; i++) results[i] = dice.Next(4) == 0 ? null : dice.Next(3) - 1;
                bool winner = results.Any(r => r > 0);
                var one = new SicBoRound(root.transform, built, seats);
                one.Begin(results, dice);
                for (int i = 0; i < 3; i++) Assert.That(one.Face(i), Is.InRange(1, 6));
                Assert.That(one.Total, Is.InRange(3, 18));
                Assert.AreEqual(one.Total, one.Face(0) + one.Face(1) + one.Face(2));
                if (winner) Assert.IsTrue(one.Small || one.Big, "kazanan varken üçlü ya da boş taraf olamaz");
                else Assert.IsTrue(one.Small || one.Big || one.Triple);
                Assert.IsFalse(one.Small && one.Big);
            }
        }

        /// Masada görünen zarlar gerçekten ödenen sonucu gösterir.
        [Test] public void Dice_land_on_the_paid_side_and_show_their_faces()
        {
            Table();
            var r = round;
            r.Begin(new int?[] { -1, 1 }, new Random(3));
            for (int i = 0; i < 40; i++) r.Step(.015f);
            Assert.IsTrue(r.Small || r.Big);
            for (int i = 0; i < 3; i++)
            {
                Assert.Less((SicBoTable.DieHome(i) - root.transform.Find(SicBoTable.DiePart(i)).localPosition).magnitude, .0001f);
                Assert.AreEqual(r.Face(i), TopPips(i), "zarın üstündeki nokta sayısı");
            }
        }

        [Test] public void The_table_pays_at_landing_and_bets_can_be_played()
        {
            Table();
            var bets = TableBets.Of(root.transform, built, 5, pack: new SicBoPack());
            Assert.AreEqual(3, bets.Count); Assert.IsNull(bets.Toss); Assert.IsNull(bets.Deal); Assert.IsNull(bets.Poker); Assert.IsNull(bets.Wheel);
            Assert.AreEqual(SicBoTable.Land, bets.ResultAt);
            var taken = new[] { true, true, true };
            for (int i = 0; i < 20; i++) bets.Step(.02f, taken);
            int cash = bets.Chips(0);
            bets.Played(0, -10); bets.Played(1, 10);
            for (int i = 0; i < 30; i++) bets.Step(.02f, taken);
            Assert.IsTrue(bets.Told(0), "sonuç göründü");
            int total = 0;
            for (int i = 0; i < 3; i++) total += TopPips(i);
            Assert.That(total, Is.InRange(3, 18), "zarlar geçerli bir sonuç gösteriyor");
            for (int i = 0; i < 80; i++) bets.Step(.02f, taken);
            Assert.Greater(bets.Chips(0), cash, "kazanan ödendi");
        }

        /// Zarlardan birinin üstünde kaç nokta var? (TableThrowTests.Pips gibi.)
        int TopPips(int die)
        {
            string part = SicBoTable.DiePart(die);
            var m = built.partMeshes.Find(p => p.kind == part).mesh; var black = Palette.UV(Pal.Black);
            var q = root.transform.Find(part).localRotation; var v = m.vertices; var uv = m.uv;
            var spots = new List<Vector3>();
            for (int i = 0; i < v.Length; i++)
                if ((uv[i] - black).sqrMagnitude < 1e-8f)
                {
                    var p = q * v[i];
                    if (p.y > SicBoTable.DiceHalf * .95f && !spots.Exists(s => (s - p).magnitude < SicBoTable.DiceHalf * .45f)) spots.Add(p);
                }
            return spots.Count;
        }

        [Test] public void Fewer_effects_calms_the_dome_and_the_dice()
        {
            Table();
            var dome = root.transform.Find(SicBoTable.DomePart);
            var die = root.transform.Find(SicBoTable.DiePart(0));
            float Move(bool calm)
            {
                Effects.Fewer = calm;
                var r = new SicBoRound(root.transform, built, 3);
                r.Begin(new int?[] { -1 }, new Random(4));
                float domeLift = 0, dieHop = 0, spin = 0; Quaternion last = die.localRotation;
                for (int i = 0; i < 40; i++)
                {
                    r.Step(.015f);
                    domeLift = Mathf.Max(domeLift, dome.localPosition.y - SicBoTable.DomeHome.y);
                    dieHop = Mathf.Max(dieHop, die.localPosition.y - SicBoTable.DieHome(0).y);
                    spin += Quaternion.Angle(last, die.localRotation); last = die.localRotation;
                }
                Assert.Greater(spin, 0f);
                if (!calm)
                {
                    Assert.That(SicBoTable.Land, Is.InRange(.3f, .8f), "kısa el");
                    Assert.Greater(domeLift, .005f); Assert.Greater(dieHop, .02f);
                    Assert.Less((SicBoTable.DomeHome - dome.localPosition).magnitude, .0001f, "fanus yerine döndü");
                    for (int i = 0; i < 3; i++) Assert.Less((SicBoTable.DieHome(i) - root.transform.Find(SicBoTable.DiePart(i)).localPosition).magnitude, .0001f);
                }
                return domeLift * 100f + dieHop * 100f + spin * .01f;
            }
            float full = Move(false), calmMove = Move(true);
            Assert.Less(calmMove, full * .75f, "az efekt hareketi azaltmalı");
        }

        // ---------- gece, rapor, kayıt ----------
        [Test] public void A_night_plays_it_and_the_report_names_sic_bo()
        {
            var shift = new NightShift(); var staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(967);
            g.MoveIn(Make.Room(2), 1500);
            g.Add(Stat.Cash, 5000, "test");
            var d = Catalog.Get("sicbo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
            staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            Assert.IsNull(g.WhyClosed());
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single();
            Assert.AreEqual("sicbo", table.type); Assert.Greater(table.hands, 0);
            var line = g.Report.lines.Single(r => r.why == "Sic Bo" && !r.day && r.stat == Stat.Cash);
            Assert.AreEqual(table.take, line.amount); Assert.Greater(line.times, 0);
            var income = new ReportSheet(g.Report).income;
            Assert.AreEqual(table.take, income.SingleOrDefault(r => r.name == "Sic Bo")?.amount ?? 0);
        }

        [Test] public void It_is_found_in_place_played_and_returns_from_save()
        {
            Table(); // modeli kurar
            var oldWorld = World.I;
            var shift = new NightShift(); var staff = new Staff();
            var g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(967);
            g.MoveIn(Make.Room(2), 1500);
            var def = Catalog.Get("sicbo");
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            var world = World.I = new GameObject("SicBoWorld").AddComponent<World>();
            try
            {
                world.data.room.w = 12; world.data.room.d = 10;
                world.room = new GameObject("SicBoRoom").AddComponent<RoomView>();
                world.room.transform.SetParent(world.transform);
                world.Apply(g.Venue.hall, false);
                Assert.IsTrue(g.Find<ItemShop>().Gift(def), "F1 place");
                var p = world.items.Values.Single(i => i.data.type == "sicbo");
                staff.Assign(staff.ForceHire(Role.Dealer), p.data.id);
                Assert.IsNull(staff.OutOfUse(p.data));
                Assert.IsNotNull(p.Bets); Assert.IsNull(p.Bets.Toss);
                Assert.AreEqual(SicBoTable.Land, p.Bets.ResultAt);
                Assert.IsTrue(Machines.Preview("sicbo"), "F1 play");
                var taken = new[] { true, true, true };
                for (int i = 0; i < 45; i++) p.Bets.Step(.02f, taken);
                Assert.IsTrue(p.Bets.Told(0), "deneme eli oynandı");
                p.Bets.StopSignature();
                Make.PlayNight(g);
                var table = shift.Sim.Plan.tables.Single();
                Assert.Greater(table.hands, 0);
                Assert.Greater(p.data.wear, 0);
                var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
                var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
                loaded.Load(save);
                var again = loaded.Venue.hall.items.Single(i => i.type == "sicbo");
                Assert.AreEqual(p.data.wear, again.wear);
                Assert.AreEqual(HouseEdge.Edge(p.data), HouseEdge.Edge(again));
                Assert.IsNull(loaded.OutOfUse(again));
                Game.Close();
            }
            finally
            {
                if (world) Object.DestroyImmediate(world.gameObject);
                World.I = oldWorld;
                Game.Close();
            }
        }
    }
}
