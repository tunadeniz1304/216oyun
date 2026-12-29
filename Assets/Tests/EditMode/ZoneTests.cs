using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Eşyanın yeri (#447): kapalı odadaki süs sayılmaz, klima ve kanepe yakındaki masayı keyiflendirir, kamera gördüğünü korur.
    public class ZoneTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// 20 x 12 salon, ön kenarda kasa odası (-9..-6) ve VIP oda (-5..0).
        void Open(int tier = 2, params GameSystem[] more)
        {
            g = Make.Map(new GameSystem[] { new Rooms(), new VenueStats(), new NightShift(), new Staff() }.Concat(more).ToArray());
            var v = Make.Room(tier); v.hall.room.w = 20; v.hall.room.d = 12;
            v.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vault), x = -7.5f, z = -8.2f, w = 3, d = 4, door = -7.5f });
            v.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip), x = -2.5f, z = -8.2f, w = 5, d = 4, door = -2.5f });
            g.MoveIn(v, 0); g.Set(Stat.Cash, 9000, "test");
        }
        ItemData Put(string type, float x, float z) { var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); return Add(d); }
        /// Arka duvarda, soldan sağa u.
        ItemData Hang(string type, float u, int host = -1) { var d = Catalog.Get(type).NewData(); (d.host, d.u) = (host, u); return Add(d); }
        ItemData Add(ItemData d) { d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        GameTable Table(ItemData d) => g.Find<NightShift>().Plan().tables.Single(t => t.id == d.id);

        // ---------- kapalı oda ----------
        [Test] public void Decor_in_a_room_nobody_enters_adds_nothing()
        {
            Open(); float appeal = g.Value(Mod.Appeal), comfort = g.Value(Mod.Comfort); var box = Put("jukebox", 0, 0);
            Assert.AreEqual(appeal + 3, g.Value(Mod.Appeal)); Assert.AreEqual(comfort + 2, g.Value(Mod.Comfort)); Assert.AreEqual("Appeal +3, Comfort +2", VenueStats.Effects(box));
            (box.x, box.z) = (-7.5f, -8); Assert.AreEqual(appeal, g.Value(Mod.Appeal)); Assert.AreEqual(comfort, g.Value(Mod.Comfort)); Assert.AreEqual("", VenueStats.Effects(box)); StringAssert.Contains("never come in", Zones.Note(g, box));
            (box.x, box.z) = (-2.5f, -8); Assert.AreEqual(appeal + 3, g.Value(Mod.Appeal), "VIP odaya zengin müşteri girer");
        }
        [Test] public void Something_hidden_does_not_weaken_its_copy()
        {
            Open(); float none = g.Value(Mod.Appeal); Put("neon", 0, 0).host = -1; float one = g.Value(Mod.Appeal); var far = Put("jukebox", -7.5f, -8); Assert.AreEqual(one, g.Value(Mod.Appeal)); Put("jukebox", 3, 3); Assert.AreEqual(one + 3, g.Value(Mod.Appeal), "kasadaki kopya sayılmadığı için bu ilk kutudur"); Assert.Greater(one, none);
        }
        [Test] public void Security_and_privacy_still_count_in_the_vault() { Open(); float before = g.Value(Mod.Security); Put("register", -7.5f, -8); Assert.AreEqual(before + 2, g.Value(Mod.Security)); }

        // ---------- klima ve kanepe ----------
        [Test] public void Tables_close_to_the_air_conditioner_are_happier()
        {
            Open(); var near = Put("hilo", 0, 3); var far = Put("hilo", 8, 3); var cool = Hang("aircon", 0);
            Assert.AreEqual(4, Table(near).near); Assert.AreEqual(0, Table(far).near);
            Hang("aircon", 1); Assert.AreEqual(4, Table(near).near, "ikinci klima eklemez"); Put("sofa", 1, 1); Assert.AreEqual(7, Table(near).near); StringAssert.Contains(Lang.T(Catalog.Get("sofa").name), Zones.Note(g, near));
            cool.broken = true; g.Venue.hall.items.RemoveAll(i => i.type == "sofa"); Assert.AreEqual(4, Table(near).near, "öteki klima çalışıyor");
        }
        [Test] public void Guests_at_the_close_table_leave_happier()
        {
            float close = 0, away = 0; int a = 0, b = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                // konfor tavanındayken de fark kalır
                var p = new NightPlan { seed = seed, guests = 10, tier = 1, comfort = 200, tables = { new GameTable { id = 1, type = "hilo", edge = .05f, seats = 6, near = 4 }, new GameTable { id = 2, type = "hilo", edge = .05f, seats = 6 } } };
                var s = new NightSim(p); var last = new System.Collections.Generic.Dictionary<Guest, int>(); s.Played += (x, t, _) => last[x] = t.id; for (int i = 0; i < 400; i++) s.Run(.2f); s.Close();
                foreach (var (x, id) in last) if (x.why != Leave.NotPaid && x.hands > 4) { if (id == 1) { close += x.mood; a++; } else { away += x.mood; b++; } }
            }
            Assert.Greater(a, 50); Assert.Greater(b, 50); Assert.AreEqual(4, close / a - away / b, 1.2f);
        }
        [Test] public void The_zone_stops_at_the_wall()
        {
            Open(); var vip = Put("blackjack", -2.5f, -8); var hall = Put("hilo", -2.5f, -4.8f); var sofa = Put("sofa", -2.5f, -6.8f);
            Assert.IsTrue(Zones.Covers(g.Venue.hall, sofa, vip)); Assert.IsFalse(Zones.Covers(g.Venue.hall, sofa, hall), "arada duvar var"); Assert.AreEqual(3, Table(vip).near); Assert.AreEqual(0, Table(hall).near);
        }
        [Test] public void When_it_breaks_at_night_the_table_loses_it_at_once()
        {
            Open(2, new Wear()); g.Venue.hall.items.Clear(); var t = Put("slot", 0, 3); var cool = Hang("aircon", 0); g.Find<Staff>(); Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var table = g.Find<NightShift>().Sim.Plan.tables.Single(x => x.id == t.id); Assert.AreEqual(4, table.near); VenueStats.DuringNight(g, () => cool.broken = true); Assert.AreEqual(0, table.near); VenueStats.DuringNight(g, () => cool.broken = false); Assert.AreEqual(4, table.near);
        }

        // ---------- kamera ----------
        [Test] public void A_camera_protects_only_what_it_sees()
        {
            Open(); var seen = Put("slot", 2, 3); var unseen = Put("slot", -8, -4); Assert.IsFalse(Zones.Sees(g, seen.id)); var c = Hang("camera", 4);
            Assert.IsTrue(Zones.Sees(g, seen.id)); Assert.IsFalse(Zones.Sees(g, unseen.id)); Assert.IsTrue(Zones.Sees(g, 0), "yeri bilinmeyen için kamera olması yeter"); StringAssert.StartsWith("Watches 1 table", Zones.Note(g, c));
            c.broken = true; Assert.IsTrue(g.OutOfUse(c) == null || !Zones.Sees(g, seen.id));
        }
        [Test] public void The_cash_is_safer_when_a_camera_sees_it()
        {
            Open(); var c = Hang("camera", 6); float cash = RobberyEvent.Block(g); var safe = Put("safe", -7.5f, -8); Assert.AreEqual(cash - .1f, RobberyEvent.Block(g), .001f, "kasa odasını salondaki kamera görmez");
            (safe.x, safe.z) = (5, 3); Assert.AreEqual(cash, RobberyEvent.Block(g), .001f); StringAssert.Contains("and the cash", Zones.Note(g, c));
            (safe.x, safe.z) = (-7.5f, -8); (c.host, c.u) = (-3, 7.5f); Assert.AreEqual(cash, RobberyEvent.Block(g), .001f, "kasa odasının duvarındaki kamera görür");
        }

        /// Kasa varken de banko, yazar kasa ya da bar görülse yeter (#1166).
        [TestCase("cashier")] [TestCase("register")] [TestCase("bar")] public void Any_cash_point_in_sight_counts_even_with_a_safe(string type)
        {
            Open(); Put("safe", -7.5f, -8); var c = Hang("camera", 6); Assert.IsFalse(Zones.SeesCash(g), "yalnız kasa var, görünmüyor");
            if (type == "bar") g.Find<Staff>().ForceHire(Role.Bartender); // barmensiz bar çalışmaz
            var desk = Put(type, 5, 3); Assert.IsNull(g.OutOfUse(desk), type); Assert.IsTrue(Zones.SeesCash(g)); Assert.IsTrue(Zones.SeesCash(g, c)); Assert.AreEqual(RobberyEvent.CameraBonus, RobberyEvent.BonusLine(g, c));
            g.Venue.hall.items.Remove(c); Assert.IsFalse(Zones.SeesCash(g), "kamera yok");
        }

        // ---------- eşya kartı (#912) ----------
        [Test] public void The_camera_card_says_what_it_adds_to_stopping_a_robber()
        {
            Open();
            const string bonus = "Camera sees the cash: +10% to stop a robber.";
            Assert.AreEqual(bonus, RobberyEvent.CameraBonus);
            CollectionAssert.Contains(ItemShop.Details(Catalog.Get("camera").NewData()), RobberyEvent.CameraHalf, "masada kimse yok"); StringAssert.Contains("+5% to stop a robber, +10% with a bouncer", RobberyEvent.CameraHalf);
            foreach (var def in Catalog.All)
                if (def.key != "camera") Assert.IsFalse(ItemShop.Details(def.NewData()).Exists(x => x.StartsWith("Camera sees")), def.key);
            // Mevcut kurallar aynı: kamera +%10, kasa odası +%10, fedai +%25.
            Put("bar", 5, 3); float baseBlock = RobberyEvent.Block(g);
            Assert.AreEqual(PoliceNumbers.BlockChance(0, false, true), baseBlock, .001f, "kasa odası +%10");
            var c = Hang("camera", 6);
            Assert.AreEqual(baseBlock + .1f, RobberyEvent.Block(g), .001f, "kamera +%10");
            Assert.AreEqual(RobberyEvent.CameraBonus, RobberyEvent.BonusLine(g, c));
            var far = Catalog.Get("camera").NewData(); (far.host, far.u) = (-1, -9);
            Assert.IsFalse(Zones.SeesCash(g, far), "uzaktaki kamera parayı görmez");
            Assert.AreEqual(RobberyEvent.CameraNoCash, RobberyEvent.BonusLine(g, far));
            g.Venue.hall.items.Remove(c); Assert.AreEqual(baseBlock, RobberyEvent.Block(g), .001f);
            g.Find<Staff>().ForceHire(Role.Guard);
            Assert.AreEqual(baseBlock + .25f, RobberyEvent.Block(g), .001f, "fedai +%25");
        }

        // ---------- çizim ve yazı ----------
        [Test] public void The_outline_is_what_the_zone_covers()
        {
            Open();
            foreach (var d in new[] { Hang("aircon", 9), Put("sofa", -2.5f, -8), Hang("camera", 0), Put("sofa", 0, 0) })
            {
                var o = Zones.Outline(g.Venue.hall, d); var area = HallPlan.At(g.Venue.hall, o[0]); Assert.AreEqual(97, o.Count);
                foreach (var p in o.Skip(1))
                {
                    float r = (p - o[0]).magnitude; Assert.LessOrEqual(r, Zones.Radius(d.type) + .001f);
                    Assert.IsTrue(Zones.Covers(g.Venue.hall, d, Vector2.Lerp(o[0], p, .97f)), d.type);
                    if (r < Zones.Radius(d.type) - .01f) Assert.IsFalse(area.Contains(p + (p - o[0]) / r * .05f), "yalnız duvarda kesilir");
                }
            }
        }
        [Test] public void Items_with_a_zone() => CollectionAssert.AreEquivalent(new[] { "aircon", "sofa", "camera", "ceilingfan", StaffHelp.Air, StaffHelp.Cabinet, Service.Piano }, Catalog.All.Where(d => Zones.Radius(d.key) > 0).Select(d => d.key));
        [Test] public void The_panel_says_what_the_place_does()
        {
            Open(); var cool = Hang("aircon", 0); StringAssert.StartsWith("No table", Zones.Note(g, cool)); Put("hilo", 0, 3); StringAssert.Contains("1 table", Zones.Note(g, cool)); Put("hilo", 2, 3); StringAssert.Contains("2 tables", Zones.Note(g, cool));
            Assert.IsNotNull(Zones.Note(g, Catalog.Get("aircon").NewData()), "koyarken de yazar"); Assert.IsNull(Zones.Note(g, Put("plant", 3, 3)));
        }
    }
}
