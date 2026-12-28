using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Issue #511: tuvalet kabinleri arasında görünür boşluk, lavaboyu ayıran ara bölme,
    /// kabin modelinin gösterge detayı ve eski sıkı kayıtların hâlâ sığması.
    public class ToiletLayoutTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; Game g;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false;
            oldWorld = World.I; oldCrowd = Crowd.I; oldUI = StoryUI.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame(); g.Core.seed = 511;
            Assert.IsNull(g.Find<Moving>().Jump(1), "1. mekâna geçilir");
            g.Set(Stat.Cash, 90000, "test");
            Show();
            world.Changed += () => { if (Game.I != g) return; g.Venue.hall = world.data; g.Find<Shop>().Settle(); };
        }

        [TearDown] public void Down()
        {
            Game.Close(); GameMode.OldMenu = false;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd; StoryUI.I = oldUI;
        }

        /// İstenen mekâna geçip boş salonu sahneye kurar.
        void Jump(int tier)
        {
            Game.Close();
            g = Game.Open(Game.FindSystems());
            g.NewGame(); g.Core.seed = 511;
            Assert.IsNull(g.Find<Moving>().Jump(tier), $"{tier}. mekâna geçilir");
            g.Set(Stat.Cash, 90000, "test");
            Show();
        }

        void Show()
        {
            foreach (var p in world.items.Values.ToArray()) Object.DestroyImmediate(p.gameObject);
            world.items.Clear();
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            g.Find<Shop>().Settle();
        }

        int Furnish(Game game)
        {
            if (game.Venue.tier == 2) return ClubVenue.Furnish(game);
            if (game.Venue.tier == 3) return CasinoVenue.Furnish(game);
            Assert.Fail("Tuvalet düzeni bilinmeyen mekânda: " + game.Venue.tier);
            return -1;
        }

        /// Tuvalet odasının içindeki eşyalar.
        List<PlacedItem> ToiletItems()
        {
            var r = Rooms.Area(RoomKind.Toilet).Value;
            return world.items.Values.Where(p => r.Contains(new Vector2(p.data.x, p.data.z))).ToList();
        }

        /// Lavabo tarafından uzağa doğru sıralı klozet kabinleri.
        List<PlacedItem> Cabins() => ToiletItems().Where(p => p.data.type == "wc" && p.data.variant == 1).OrderBy(p => p.data.z).ToList();
        List<PlacedItem> Sinks() => ToiletItems().Where(p => p.data.type == "wc" && p.data.variant == 0).ToList();
        List<PlacedItem> Walls() => ToiletItems().Where(p => p.data.type == "wall").ToList();

        Agent Guest()
        {
            var a = new GameObject("Guest").AddComponent<Agent>();
            a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, crowd.DoorInside, true);
            crowd.all.Add(a);
            a.brain = x => x.Halt(Act.Idle, 1);
            return a;
        }

        static bool Inside(PlacedItem p, Agent a) => p.Footprint.Contains(new Vector2(a.transform.position.x, a.transform.position.z), 0);

        static void Run(Agent a, Func<bool> until)
        {
            for (int i = 0; i < 1200 && !until(); i++) a.Step(.05f);
            Assert.IsTrue(until(), "misafir zamanında varamadı");
        }

        /// Palet UV'sini renk sırasına çevirir; UV bir palet hücresinin tam ortası değilse false.
        static bool TryPal(Vector2 uv, out Pal pal)
        {
            pal = default;
            if (uv.x < 0 || uv.x >= 1 || uv.y < 0 || uv.y >= 1) return false;
            int x = Mathf.FloorToInt(uv.x * Palette.Size), y = Mathf.FloorToInt(uv.y * Palette.Size);
            int i = y * Palette.Size + x;
            if (i < 0 || i >= (int)Pal.Count) return false;
            pal = (Pal)i;
            var center = Palette.UV(pal);
            return Mathf.Abs(uv.x - center.x) < .002f && Mathf.Abs(uv.y - center.y) < .002f;
        }

        /// Mesh'in belirli bir submesh'inde kullanılan palet renkleri.
        static HashSet<Pal> PaletteColors(Mesh mesh, int[] subs, Sub sub)
        {
            var colors = new HashSet<Pal>();
            var uv = mesh.uv;
            for (int i = 0; i < subs.Length && i < mesh.subMeshCount; i++)
            {
                if (subs[i] != (int)sub) continue;
                foreach (int v in mesh.GetIndices(i))
                    if (TryPal(uv[v], out var p)) colors.Add(p);
            }
            return colors;
        }

        /// Mesh'in herhangi bir vertex'i verilen palet renginin UV'sini taşıyor mu?
        static bool HasPaletteColor(Mesh mesh, params Pal[] want)
        {
            foreach (var u in mesh.uv)
                if (TryPal(u, out var p) && Array.IndexOf(want, p) >= 0) return true;
            return false;
        }

        [TestCase(2)]
        [TestCase(3)]
        public void Cabins_have_visible_gap_and_sink_is_separated_by_partition(int tier)
        {
            Jump(tier);
            Assert.AreEqual(0, Furnish(g), "bütün eşya yerine sığar");

            var cabins = Cabins();
            var sinks = Sinks();
            var walls = Walls();
            Assert.AreEqual(2, cabins.Count, "iki klozet kabini var");
            Assert.AreEqual(1, sinks.Count, "bir lavabo var");
            Assert.AreEqual(1, walls.Count, "lavaboyu kabinlerden ayıran ara bölme var");

            Assert.GreaterOrEqual(cabins[1].data.z - cabins[0].data.z, 1.0f, "kabin merkezleri arasında en az 1 m var");
            var a = cabins[0].Footprint;
            var b = cabins[1].Footprint;
            float gap = (b.c.y - b.Extents.y) - (a.c.y + a.Extents.y);
            Assert.GreaterOrEqual(gap, .15f, "kabinlerin footprint sınırları arasında en az 0.15 m boşluk var");

            var wall = walls[0];
            var sink = sinks[0];
            Assert.Less(cabins[1].data.z, wall.data.z, "bölme üstteki kabin ile lavabo arasında");
            Assert.Less(wall.data.z, sink.data.z, "bölme lavabodan önce");
            // bölme, tuvaletin o mekândaki görünüşüne uyar (#554, #555)
            Assert.AreEqual(tier == 2 ? Pal.WallCharcoal : Pal.WallCream, Palette.Walls[wall.data.colA]);
            Assert.AreEqual(tier == 2 ? Pal.WoodBlack : Pal.WoodDark, Palette.Woods[wall.data.colB]);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void Guest_can_reach_both_cabins_and_the_sink_in_both_venues(int tier)
        {
            Jump(tier);
            Assert.AreEqual(0, Furnish(g), "bütün eşya yerine sığar");

            var cabins = Cabins();
            var sinks = Sinks();
            Assert.AreEqual(2, cabins.Count, "iki klozet kabini var");
            Assert.AreEqual(1, sinks.Count, "bir lavabo var");
            foreach (var c in cabins)
            {
                Assert.Greater(c.seats.Count, 0, "kabinde koltuk var");
                Assert.IsTrue(Agent.Reachable(c.seats[0]), "kabin koltuğuna yürünür");
            }

            var sink = sinks[0];
            var o = sink.Footprint;
            var front = o.c - o.ay * (o.h.y + .25f);
            Assert.IsTrue(world.nav.IsFree(front), "lavabonun önü boş");
            Assert.AreEqual(world.nav.Region(crowd.DoorInside), world.nav.Region(front), "lavabonun önüne kapıdan yürünür");

            var a = Guest();
            Assert.IsTrue(a.GoToSeat(cabins[0].seats[0]), "uzak kabine gidebilir");
            Run(a, () => a.Using);
            Assert.IsTrue(Inside(cabins[0], a), "kabinin içinde");
            a.StandUp();
            Run(a, () => a.StateName != "StandUp");
            Assert.IsTrue(a.GoNear(front, Act.Idle, 1f), "lavabonun önüne yürüyebilir");
            Run(a, () => a.StateName == "Think");
            Assert.LessOrEqual(Vector2.Distance(a.Pos, front), 2.7f, "lavabonun önüne varır");
        }

        [Test]
        public void Stall_door_has_occupancy_indicator_and_panels_have_detail()
        {
            var d = Catalog.Get("wc").NewData();
            d.variant = 1; // klozet kabini
            var built = Catalog.Build(d);
            Assert.Greater(built.mesh.vertexCount, 0, "kabin gövdesi çizilir");

            var door = built.partMeshes.Find(p => p.kind == "door");
            Assert.IsNotNull(door.mesh, "kapı ayrı parça olarak var");
            Assert.Greater(door.mesh.vertexCount, 0, "kapı çizilir");
            var doorColors = PaletteColors(door.mesh, door.subs, Sub.Palette);
            Assert.GreaterOrEqual(doorColors.Count, 2, "kapıda birden fazla renk var");
            Assert.IsTrue(door.subs.Length >= 2 || HasPaletteColor(door.mesh, Pal.GlowGreen, Pal.Green), "kapıda gösterge submesh'i ya da yeşil gösterge rengi var");
            Assert.IsTrue(HasPaletteColor(door.mesh, Pal.GlowGreen, Pal.Green), "kapının dolu/boş göstergesi yeşil");

            var bodyColors = PaletteColors(built.mesh, built.subs, Sub.Palette);
            Assert.GreaterOrEqual(bodyColors.Count, 2, "kabin panellerinde en az iki farklı renk var");
            Assert.LessOrEqual(built.footS.x, .81f, "kabin footprint genişliği 0.81 m'yi geçmez");
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Old_save_tight_toilet_layout_still_places_without_overlap(int tier)
        {
            Jump(tier);
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water)), "su tesisatı yapılır");
            Assert.IsTrue(g.Find<Rooms>().Buy(Rooms.Def(RoomKind.Toilet)), "tuvalet odası açılır");
            var zone = world.data.rooms.Find(q => q.Is(RoomKind.Toilet)); var r = HallPlan.Of(HallPlan.Plain(zone)); // ön kenardaymış gibi, sonra odayla döner (#986)
            var placed = new List<PlacedItem>();
            foreach (var (variant, z) in new[] { (1, .5f), (1, 1.35f), (0, 2.4f) })
            {
                var d = Catalog.Get("wc").NewData();
                var at = HallPlan.Out(zone.edge, new Vector2(r.xMax - .4f, r.yMin + z)); d.variant = variant; (d.x, d.z) = (at.x, at.y); d.rot = Mathf.Repeat(90 + HallPlan.Yaw(zone.edge), 360);
                world.ClampToRoom(d);
                Assert.IsTrue(world.CanPlace(d, out var why), $"eski sıkı dizilim ({variant}, {z}) sığar: {why}");
                placed.Add(world.Add(d));
            }
            for (int i = 0; i < placed.Count; i++)
                for (int j = i + 1; j < placed.Count; j++)
                    Assert.IsFalse(placed[i].Footprint.Overlaps(placed[j].Footprint, 0f), $"{i}. ve {j}. eşya çakışmaz");
            var cabins = placed.Where(p => p.data.variant == 1).ToList();
            Assert.AreEqual(2, cabins.Count, "iki kabin yerleşti");
            foreach (var p in cabins) Assert.IsTrue(Agent.Reachable(p.seats[0]), "eski yerleşimde kabin koltuğuna yürünür");
        }
    }
}
