using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Mekâna göre tuvalet, VIP odanın ve kasa odasının mobilyası (#554): görünüş değişir, yollar ve eski kayıtlar bozulmaz.
    public class RoomLooksTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; Game g;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
        }
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false; Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Open(int tier)
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(554);
            if (tier > 1) Assert.IsNull(g.Find<Moving>().Jump(tier)); else g.MoveIn(VenueDefs.Of(1).Make(), 0);
            g.Set(Stat.Cash, 200000, "test"); Show();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }
        void Show() { foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject); world.items.Clear(); world.Apply(g.Venue.hall, false); world.ClearUndo(); }
        void Buy(RoomKind k) { Assert.IsNull(g.Find<Rooms>().WhyNot(Rooms.Def(k)), k.ToString()); Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(k))); }
        RoomZone Zone(RoomKind k) => world.data.rooms.Find(z => z.Is(k));
        bool Walk(Vector2 to) => world.nav.IsFree(to) && world.nav.Region(to) == world.nav.Region(crowd.DoorInside);
        static ItemData New(string type, Vector2 at, float rot = 0) { var d = Catalog.Get(type).NewData(); (d.x, d.z, d.rot) = (at.x, at.y, rot); return d; }

        // ---------- tuvalet ----------
        [Test] public void Each_venue_has_its_own_toilet()
        {
            var room = Enumerable.Range(1, 3).Select(look => RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Toilet), look)).ToList();
            Assert.AreEqual(3, room.Select(r => r.floor).Distinct().Count()); Assert.AreEqual(3, room.Select(r => r.paint).Distinct().Count());
            Assert.AreSame(RoomDefs.Of(RoomKind.Bar), RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Bar), 3), "öbür odalar aynı");
            foreach (int variant in new[] { 0, 1 })
            {
                var seen = new System.Collections.Generic.HashSet<Mesh>(); var d = Catalog.Get("wc").NewData(); d.variant = variant; Built first = null;
                foreach (int tier in new[] { 1, 2, 3 })
                {
                    Open(tier); var b = Catalog.Build(d); Assert.IsTrue(seen.Add(b.mesh), $"mekân {tier} aynı modeli çiziyor");
                    first ??= b; Assert.AreEqual(first.footS, b.footS); Assert.AreEqual(first.footC, b.footC); Assert.AreEqual(first.seats.Count, b.seats.Count);
                }
            }
        }

        /// Zemin boyama ekranı da mekânın kendi zeminini bilir: tek kare boyanınca kalanı değişmez.
        [Test] public void Painting_one_tile_keeps_the_rest_of_the_toilet()
        {
            Open(3); g.Find<Renovation>().DoAll(); Buy(RoomKind.Toilet);
            Assert.AreEqual(RoomFixtures.Dressed(RoomDefs.Of(RoomKind.Toilet), 3).floor, Decor.FloorAt(world.data, nameof(RoomKind.Toilet), 0, 0));
        }

        // ---------- VIP ve kasa odası ----------
        [TestCase(2)] [TestCase(3)] public void A_furnished_house_keeps_every_way_open(int tier)
        {
            Open(tier); g.Find<Renovation>().DoAll();
            Assert.AreEqual(0, tier == 2 ? ClubVenue.Furnish(g) : CasinoVenue.Furnish(g), "sığmayan eşya");
            Assert.IsNotNull(RoomFixtures.Sofa(Zone(RoomKind.Vip))); Assert.IsNotNull(RoomFixtures.Drinks(Zone(RoomKind.Vip))); Assert.IsNotNull(RoomFixtures.CountingTable(Zone(RoomKind.Vault)));
            foreach (var p in world.items.Values) foreach (var s in p.seats) Assert.IsTrue(Agent.Reachable(s), $"{p.data.type} ({p.data.x}, {p.data.z}) {s.spec.kind}");
            foreach (var k in new[] { RoomKind.Vip, RoomKind.Vault, RoomKind.Toilet }) Assert.IsTrue(Walk(new Vector2(Zone(k).door, HallPlan.Of(Zone(k)).yMax + .1f)), k + " kapısı");
            var boxes = RoomFixtures.Boxes(Zone(RoomKind.Vault));
            foreach (float z in new[] { .3f, 1.5f, 2.4f }) Assert.IsTrue(Walk(new Vector2(boxes.xMin - .35f, boxes.yMin + z)), "muhasebecinin yeri " + z);
        }

        /// Odanın küçük ve büyük boyunda mobilya odanın içinde, kapının ve direklerin dışında kalır.
        [Test] public void The_furniture_stays_clear_of_the_door([Values(2, 3)] int tier)
        {
            foreach (var lot in RoomDefs.Lots(tier).Where(l => l.room is RoomKind.Vip or RoomKind.Vault))
                foreach (float w in new[] { lot.width, lot.small, lot.large }.Where(w => w > 0))
                {
                    var z = new RoomZone { room = lot.room.ToString(), x = 0, z = -10, w = w, d = HallPlan.Depth, door = 0 }; var r = HallPlan.Of(z);
                    var all = RoomFixtures.Of(z).Select(f => f.area).ToList();
                    foreach (var a in all) Assert.IsTrue(a.xMin >= r.xMin - .01f && a.xMax <= r.xMax + .01f && a.yMin >= r.yMin - .01f && a.yMax <= r.yMax + .01f, $"{lot.room} {w} m: {a}");
                    for (int i = 0; i < all.Count; i++) for (int j = i + 1; j < all.Count; j++) Assert.IsFalse(all[i].Overlaps(all[j]), $"{lot.room} {w} m: {all[i]} {all[j]}");
                    var way = new Rect(-.5f, r.yMax - 1.2f, 1, 1.2f); foreach (var a in all) Assert.IsFalse(a.Overlaps(way), $"{lot.room} {w} m kapının önü: {a}");
                }
        }

        /// Mobilyadan önceki kayıtta oyuncunun eşyası oradaysa mobilya konmaz, eşya da yerinde kalır; eşya kalkınca gelir.
        [Test] public void An_old_save_keeps_its_own_things()
        {
            Open(3); g.Find<Renovation>().DoAll(); Buy(RoomKind.Vip); Buy(RoomKind.Vault);
            var sofa = RoomFixtures.Sofa(Zone(RoomKind.Vip)).Value; var table = RoomFixtures.CountingTable(Zone(RoomKind.Vault)).Value;
            Assert.IsFalse(world.CanPlace(New("plant", sofa.center), out _), "koltuğun üstüne eşya konmaz");
            var hall = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(world.data));
            foreach (var at in new[] { sofa.center, table.center }) { var d = New("plant", at); d.id = hall.nextId++; hall.items.Add(d); }
            g.Venue.hall = hall; Object.DestroyImmediate(world.room.gameObject); world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform); Show();
            Assert.AreEqual(2, world.items.Values.Count(p => p.data.type == "plant"));
            Assert.IsNull(RoomFixtures.Sofa(Zone(RoomKind.Vip))); Assert.IsNull(RoomFixtures.CountingTable(Zone(RoomKind.Vault))); Assert.IsNotNull(RoomFixtures.Drinks(Zone(RoomKind.Vip)), "yeri boş olan durur");
            foreach (var p in world.items.Values) Assert.IsTrue(world.CanPlace(p.data, out var why), why);
        }
    }
}
