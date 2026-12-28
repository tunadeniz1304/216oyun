using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Üç kart pokeri (#968): 2. mekânda krupiyeli, hızlı kart masası; kural, kart, canlandırma, gece ve kayıt.
    public class ThreeCardTests
    {
        World oldWorld; World world; Game g; bool? fewer;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemNames.Register();
            fewer = Effects.Fewer;
        }

        [TearDown] public void Down()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            Sim.Hold = false;
            if (fewer is { } f) Effects.Fewer = f;
            if (world) Object.DestroyImmediate(world.gameObject);
            world = null; g = null;
        }

        static ItemData Data() => Catalog.Get("threecard").NewData();

        [Test] public void Card_and_rules_match_the_issue()
        {
            var def = Catalog.Get("threecard");
            Assert.IsNotNull(def);
            Assert.AreEqual("Three card poker", def.name);
            Assert.AreEqual("Masalar", def.cat);
            var info = HouseEdge.Of("threecard");
            Assert.IsNotNull(info);
            Assert.AreEqual("Three card poker", info.name);
            Assert.IsFalse(info.machine);
            Assert.IsTrue(HouseEdge.NeedsDealer("threecard"));
            Assert.AreEqual(1, info.rules.Length);
            Assert.AreEqual("Ante + Play", info.rules[0].name);
            Assert.AreEqual(.0337f, info.rules[0].edge, 1e-6f);
            var d = Data();
            Assert.AreEqual(.0337f, HouseEdge.Edge(d), 1e-6f);
            Assert.AreEqual(1700, ItemStats.Price(d));
            Assert.AreEqual(2, ItemStats.Of("threecard").venue);
            Assert.IsTrue(ItemStats.Breaks("threecard"));
            CollectionAssert.Contains(VenueDefs.Of(2).games, "threecard");
            CollectionAssert.DoesNotContain(VenueDefs.Of(1).games, "threecard");
            StringAssert.Contains("House keeps 3.4%", EdgePanel.Say(d, 2));
        }

        [Test] public void House_share_matches_the_card_over_100000_hands()
        {
            var game = HouseEdge.Of("threecard");
            float edge = HouseEdge.Edge(Data());
            var dice = new System.Random(968);
            int take = 0; const int hands = 100000;
            for (int i = 0; i < hands; i++) take += HouseEdge.Deal(game, 10, edge, dice);
            float measured = take / (hands * 10f);
            Assert.AreEqual(edge, measured, .006f);
            Assert.AreEqual("3.4%", EdgePanel.Percent(edge), "kartta yazan pay");
        }

        [Test] public void Table_fits_its_box_and_has_live_parts()
        {
            var def = Catalog.Get("threecard");
            foreach (float len in new[] { def.len.min, def.len.def, def.len.max })
                foreach (float wid in new[] { def.wid.min, def.wid.def, def.wid.max })
                    foreach (int variant in new[] { 0, 1 })
                    {
                        var d = Data(); (d.len, d.wid, d.variant, d.seats) = (len, wid, variant, FixedSize.AllSeats);
                        var b = Catalog.Build(d);
                        var m = b.mesh.bounds;
                        float minX = b.footC.x - b.footS.x / 2f, maxX = b.footC.x + b.footS.x / 2f;
                        float minZ = b.footC.y - b.footS.y / 2f, maxZ = b.footC.y + b.footS.y / 2f;
                        string at = $"L={len:0.0} W={wid:0.0} v={variant}";
                        Assert.GreaterOrEqual(m.min.x, minX - .005f, "sol taşma " + at);
                        Assert.LessOrEqual(m.max.x, maxX + .005f, "sağ taşma " + at);
                        Assert.GreaterOrEqual(m.min.z, minZ - .005f, "ön taşma " + at);
                        Assert.LessOrEqual(m.max.z, maxZ + .005f, "arka taşma " + at);
                        Assert.LessOrEqual(m.max.y, b.height + .02f, "yükseklik " + at);
                        Assert.AreEqual(3, b.seats.Count(s => s.kind == SeatKind.Table), at);
                        Assert.AreEqual(1, b.seats.Count(s => s.kind == SeatKind.Dealer), at);
                        Assert.IsNotNull(b.nav, at); Assert.AreEqual(1, b.nav.Count, at);
                        Assert.AreEqual(len, b.nav[0].width, .001f, at);
                        Assert.AreEqual(wid, b.nav[0].height, .001f, at);
                        for (int i = 0; i < 3; i++)
                        {
                            Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableBets.Stack(i)), at);
                            Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableBets.Bet(i)), at);
                            for (int c = 0; c < 3; c++) Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableBets.Cards(i, c)), $"{at} kart {i},{c}");
                        }
                        for (int f = 0; f < TableCards.Faces; f++) Assert.IsTrue(b.partMeshes.Exists(p => p.kind == TableCards.Face(f)), at);
                    }
        }

        static GameObject MakeTable(out Built built, out TableBets bets)
        {
            built = Catalog.Build(Data());
            var root = new GameObject("ThreeCardBets");
            foreach (var p in built.partMeshes)
            {
                var go = new GameObject(p.kind); go.transform.SetParent(root.transform, false); go.transform.localPosition = p.pos;
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
            }
            bets = TableBets.Of(root.transform, built, 968, pack: new ThreeCard());
            return root;
        }

        static void Run(TableBets b, bool[] taken, float seconds, float dt = .02f)
        {
            for (float t = 0; t < seconds; t += dt) b.Step(dt, taken);
        }

        [Test] public void Cards_are_dealt_flipped_and_paid_after_the_result()
        {
            var root = MakeTable(out var built, out var b);
            try
            {
                Assert.IsNotNull(b); Assert.AreEqual(3, b.Count);
                var taken = new[] { true, true, true }; Run(b, taken, .1f);
                Transform Part(string name) => root.transform.Find(name);
                Assert.IsFalse(Part(TableBets.Cards(0, 0)).gameObject.activeSelf, "el başlamadan kart yok");

                int before = b.Chips(0), lost = b.Chips(1);
                b.Played(0, -9); b.Played(1, 9);
                Run(b, taken, .08f);
                Assert.IsTrue(b.HandPlaying, "el sürüyor");
                Assert.IsFalse(b.Told(0), "sonuç henüz görünmedi");
                Assert.IsTrue(Part(TableBets.Cards(0, 0)).gameObject.activeSelf || Part(TableBets.Cards(1, 0)).gameObject.activeSelf);
                Run(b, taken, ThreeCardRound.Land);
                Assert.IsTrue(b.Told(0));
                for (int i = 0; i < 2; i++)
                {
                    Assert.IsTrue(b.Won(i) == (i == 0));
                    for (int c = 0; c < 3; c++)
                    {
                        var part = Part(TableBets.Cards(i, c)); var at = built.partMeshes.Find(p => p.kind == TableBets.Cards(i, c)).pos;
                        Assert.IsTrue(part.gameObject.activeSelf, $"kart {i},{c}");
                        Assert.Less((part.localPosition - at).magnitude, .002f, "kart yerinde");
                        Assert.Greater((part.localRotation * Vector3.up).y, .99f, "kart açık");
                    }
                }
                for (int c = 0; c < 3; c++) Assert.IsFalse(Part(TableBets.Cards(2, c)).gameObject.activeSelf, "oynamayana kart gelmez");
                Run(b, taken, ThreeCardRound.Seconds);
                Assert.AreEqual(Mathf.Clamp(before + 2, TableBets.Least, TableBets.Most), b.Chips(0), "kazananın fişi arttı");
                Assert.AreEqual(Mathf.Clamp(lost - 1, TableBets.Least, TableBets.Most), b.Chips(1), "kaybedenin fişi azaldı");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void Fewer_effects_skips_the_flight_and_flips_in_place()
        {
            var root = MakeTable(out var built, out var b);
            try
            {
                var taken = new[] { true, true, true };
                Effects.Fewer = false;
                Run(b, taken, .1f);
                b.Played(0, -9);
                Run(b, taken, .08f);
                var card = root.transform.Find(TableBets.Cards(0, 0));
                var at = built.partMeshes.Find(p => p.kind == TableBets.Cards(0, 0)).pos;
                Assert.Greater((card.localPosition - at).magnitude, .01f, "kart yolda");
                Run(b, taken, ThreeCardRound.Seconds + ThreeCardRound.Rest);

                Effects.Fewer = true;
                b.Played(0, -9);
                Run(b, taken, .06f);
                Assert.IsTrue(card.gameObject.activeSelf);
                Assert.Less((card.localPosition - at).magnitude, .002f, "az efektte kart uçmaz");
                Assert.Greater((card.localRotation * Vector3.up).y, .99f, "az efektte açık gelir");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void Night_report_and_save_work_with_its_own_name()
        {
            var shift = new NightShift(); var staff = new Staff();
            g = Game.Open(shift, new Wear(), new ItemShop(), new Machines(), staff);
            g.NewGame(968);
            g.MoveIn(Make.Room(2), 1500);
            var def = Catalog.Get("threecard");
            Assert.IsTrue(GameMode.InShop(def));
            Assert.IsFalse(GameMode.Locked(def));
            world = World.I = new GameObject("ThreeCardWorld").AddComponent<World>();
            world.room = new GameObject("ThreeCardRoom").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
            var d = def.NewData();
            Assert.IsTrue(ItemShop.FindSpot(world, d));
            var item = world.Add(d);
            Assert.AreEqual("No dealer", staff.OutOfUse(item.data));
            var dealer = staff.ForceHire(Role.Dealer);
            staff.Assign(dealer, item.data.id);
            Assert.IsNull(staff.OutOfUse(item.data));
            Assert.IsNotNull(item.Bets);
            Assert.IsTrue(Machines.Preview("threecard"));
            Make.PlayNight(g);
            var table = shift.Sim.Plan.tables.Single(t => t.type == "threecard");
            Assert.Greater(table.hands, 0);
            Assert.AreEqual(table.take, g.Report.lines.Single(r => r.why == "Three card poker" && !r.day && r.stat == Stat.Cash).amount);
            var sheet = new ReportSheet(g.Report);
            Assert.IsTrue(sheet.income.Any(r => r.name == "Three card poker" && r.amount != 0), "raporda kendi adıyla");
            Assert.Greater(item.data.wear, 0);

            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var loaded = Game.Open(new NightShift(), new Wear(), new ItemShop(), new Staff());
            loaded.Load(save);
            var again = loaded.Venue.hall.items.Single(i => i.type == "threecard");
            Assert.AreEqual("threecard", again.type);
            Assert.AreEqual(item.data.wear, again.wear);
            Assert.AreEqual(HouseEdge.Edge(item.data), HouseEdge.Edge(again));
            Assert.IsNull(loaded.OutOfUse(again));
            Game.Close();
            GameMode.OldMenu = true;
            Assert.IsNull(HouseEdge.Of("threecard"));
            Assert.IsFalse(Catalog.All.Exists(card => card.key == "threecard"));
        }
    }
}
