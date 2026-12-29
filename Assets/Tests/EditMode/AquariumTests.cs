using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Akvaryum (#1208): oyun tarafındaki ince cam kenarları, yüzen balıklar ve kabarcıklar.
    public class AquariumTests
    {
        class Outage : GameSystem
        {
            public ItemData off;
            public override string OutOfUse(ItemData d) => d == off ? "Off" : null;
        }

        World old, world; Game g; Outage outage; bool effects;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; ItemPacks.Reset(); ItemNames.Register();
            effects = Effects.Fewer; Effects.Fewer = false;
            outage = new Outage();
            g = Game.Open(new ItemShop(), outage); g.NewGame(1208);
            Assert.IsTrue(g.MoveIn(Make.Room(3), 0));
            old = World.I; world = World.I = new GameObject("AquariumWorld").AddComponent<World>();
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Effects.Fewer = effects;
            Object.DestroyImmediate(world.gameObject); World.I = old;
            ItemPacks.Reset(); ItemNames.Register();
        }

        (PlacedItem item, AquariumMotion motion) Put(float x = 0, float z = 0)
        {
            var d = Catalog.Get(Lobby.Aquarium).NewData(); d.id = world.data.nextId++; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(Lobby.Aquarium).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[d.id] = p;
            return (p, p.GetComponentInChildren<AquariumMotion>());
        }

        static void Run(AquariumMotion m, float seconds) { for (float t = 0; t < seconds; t += .05f) m.Step(.05f); }
        static Transform[] Parts(AquariumMotion m, string name) => m.transform.Cast<Transform>().Where(t => t.name == name).ToArray();
        static Vector3[] Places(Transform[] parts) => parts.Select(t => t.localPosition).ToArray();
        static bool AnyMoved(Vector3[] a, Vector3[] b)
        {
            Assert.AreEqual(a.Length, b.Length);
            for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > 1e-6f) return true;
            return false;
        }

        /// Parçanın ana modele göre sınırları: konum, dönüş ve ölçek mesh kutusuna uygulanır.
        static Bounds PartBounds(Transform t)
        {
            var mb = t.GetComponent<MeshFilter>().sharedMesh.bounds;
            var mat = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);
            var b = new Bounds(mat.MultiplyPoint3x4(mb.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                b.Encapsulate(mat.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            return b;
        }

        [Test] public void Aquarium_keeps_its_size_price_and_purpose()
        {
            var def = Catalog.Get(Lobby.Aquarium);
            Assert.IsTrue(def.houseEdge && def.partition);
            Assert.IsTrue(GameMode.InShop(def)); Assert.IsFalse(GameMode.Locked(def));
            Assert.AreEqual(PackWords.Divider, def.cat);
            Assert.AreEqual(3, ItemStats.Of(Lobby.Aquarium).venue);
            Assert.AreEqual(1800, ItemStats.Price(def.NewData()));
            Assert.AreEqual(5f, ItemStats.Of(Lobby.Aquarium).appeal);
            Assert.AreEqual(1f, ItemStats.Of(Lobby.Aquarium).comfort);
            Assert.AreEqual("Stands as a glass divider and blocks the way through.", ItemPacks.Does(Lobby.Aquarium));

            var d = def.NewData(); d.id = 7; var b = Catalog.Build(d);
            Assert.AreEqual(1.9f, b.footS.x, .001f); Assert.AreEqual(.6f, b.footS.y, .001f); Assert.AreEqual(1.6f, b.height, .001f);
            Assert.IsNotNull(b.nav); Assert.AreEqual(1, b.nav.Count);
            Assert.AreEqual(new Vector2(-.95f, -.3f), b.nav[0].position);
            Assert.AreEqual(new Vector2(1.9f, .6f), b.nav[0].size);
            Assert.IsNotEmpty(PlacedItem.NavBlocksOf(d, b));

            var box = b.mesh.bounds;
            Assert.AreEqual(0, box.min.y, .01f);
            Assert.AreEqual(b.height, box.max.y, .05f);
            Assert.LessOrEqual(box.size.x, b.footS.x + .04f);
            Assert.LessOrEqual(box.size.z, b.footS.y + .04f);
            foreach (var part in b.partMeshes) { box.Encapsulate(part.pos + part.mesh.bounds.min); box.Encapsulate(part.pos + part.mesh.bounds.max); }
            Assert.GreaterOrEqual(box.min.x, -.95f); Assert.LessOrEqual(box.max.x, .95f);
            Assert.GreaterOrEqual(box.min.z, -.3f); Assert.LessOrEqual(box.max.z, .3f);
            Assert.GreaterOrEqual(box.min.y, -.001f); Assert.LessOrEqual(box.max.y, 1.6f + .01f);
        }

        /// Tam cam duvarı arkayı soluklaştırıyordu (#1171): yalnız ince cam kenarlar ve parıltılar kalır.
        [Test] public void Big_glass_panes_give_way_to_thin_edges_and_glints()
        {
            var b = Catalog.Build(Catalog.Get(Lobby.Aquarium).NewData());
            var verts = b.mesh.vertices; float area = 0; int tris = 0;
            for (int s = 0; s < b.subs.Length; s++)
            {
                if (b.subs[s] != (int)Sub.Glass) continue;
                var idx = b.mesh.GetTriangles(s);
                for (int i = 0; i < idx.Length; i += 3)
                {
                    var a = verts[idx[i]]; var n = Vector3.Cross(verts[idx[i + 1]] - a, verts[idx[i + 2]] - a);
                    if (n.sqrMagnitude < 1e-12f || Mathf.Abs(n.normalized.y) > .5f) continue;
                    area += n.magnitude * .5f; tris++;
                }
            }
            Assert.Greater(tris, 0, "ince cam kenarları görünmeli");
            Assert.Less(area, 1f, "tam cam duvarı kalmadı");
        }

        [Test] public void Fish_and_bubbles_move_inside_the_tank()
        {
            var (_, m) = Put();
            Assert.IsNotNull(m);
            Assert.AreEqual(3, m.FishCount);
            Assert.AreEqual(5, m.BubbleCount);
            var fish = Parts(m, Shapes.AquariumFish); var bubbles = Parts(m, Shapes.Bubbles);
            Assert.AreEqual(m.FishCount, fish.Length); Assert.AreEqual(m.BubbleCount, bubbles.Length);
            var fishAt = Places(fish); var bubbleAt = Places(bubbles);
            var limit = new Bounds(new Vector3(0, .8f, 0), new Vector3(1.9f, 1.6f, .6f));
            for (int i = 0; i < 80; i++)
            {
                m.Step(.5f);
                foreach (var t in fish.Concat(bubbles))
                {
                    var b = PartBounds(t);
                    Assert.IsTrue(limit.Contains(b.min) && limit.Contains(b.max), $"{t.name} {b.min} {b.max}");
                }
            }
            Assert.IsTrue(AnyMoved(fishAt, Places(fish)), "balıklar yüzer");
            Assert.IsTrue(AnyMoved(bubbleAt, Places(bubbles)), "kabarcıklar yükselir");
            float prev = bubbles[0].localPosition.y; int wraps = 0;
            for (int i = 0; i < 150; i++)
            {
                m.Step(.1f); float y = bubbles[0].localPosition.y;
                if (y < prev - .01f) wraps++;
                prev = y;
            }
            Assert.GreaterOrEqual(wraps, 1, "kabarcık yükselip başa döner");
        }

        [Test] public void Fewer_effects_stops_the_fish_and_bubbles()
        {
            var (_, m) = Put();
            var fish = Parts(m, Shapes.AquariumFish); var bubbles = Parts(m, Shapes.Bubbles);
            Run(m, 2f);
            Assert.Greater(m.Clock, 0);
            Effects.Fewer = true;
            m.Step(.01f);
            float clock = m.Clock;
            var f0 = Places(fish); var b0 = Places(bubbles);
            Run(m, 3f);
            Assert.AreEqual(clock, m.Clock, 1e-5f);
            Assert.IsFalse(AnyMoved(f0, Places(fish)));
            Assert.IsFalse(AnyMoved(b0, Places(bubbles)));
            Effects.Fewer = false;
            Run(m, 1f);
            Assert.Greater(m.Clock, clock);
            Assert.IsTrue(AnyMoved(f0, Places(fish)));
            Assert.IsTrue(AnyMoved(b0, Places(bubbles)));
        }

        [Test] public void Paused_broken_or_out_of_use_aquarium_holds_still()
        {
            var (p, m) = Put();
            Run(m, 1f);
            float clock = m.Clock;
            m.Step(0);
            Assert.AreEqual(clock, m.Clock, "oyun dururken");

            p.data.broken = true;
            var f0 = Places(Parts(m, Shapes.AquariumFish));
            Run(m, 2f);
            Assert.AreEqual(clock, m.Clock, "bozukken");
            Assert.IsFalse(AnyMoved(f0, Places(Parts(m, Shapes.AquariumFish))));
            p.data.broken = false;
            Run(m, 1f);
            Assert.Greater(m.Clock, clock);
            Assert.IsTrue(AnyMoved(f0, Places(Parts(m, Shapes.AquariumFish))));

            clock = m.Clock; outage.off = p.data;
            Run(m, 2f);
            Assert.AreEqual(clock, m.Clock, "kullanılamazken");
            outage.off = null;
            Run(m, 1f);
            Assert.Greater(m.Clock, clock);
        }

        [Test] public void Rebuilt_and_loaded_aquarium_comes_back_alive()
        {
            var (p, m) = Put();
            Run(m, 1f);
            var d = p.data;
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            var h = Game.Open(new ItemShop());
            h.Load(file);
            var loaded = h.Venue.hall.items.Single(i => i.id == d.id);
            Assert.IsTrue(d.Same(loaded));

            // Kayıttan gelen eşya yeni bir PlacedItem olarak kurulunca hareket yeniden bağlanır.
            var again = new GameObject(Lobby.Aquarium).AddComponent<PlacedItem>(); again.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(loaded); again.Set(loaded, pos, rot, false);
            var fresh = again.GetComponentInChildren<AquariumMotion>();
            Assert.IsNotNull(fresh, "kayıttan kurulunca hareket bağlanır");
            Assert.AreEqual(1, again.GetComponentsInChildren<AquariumMotion>().Length);
            Assert.AreEqual(m.FishCount, fresh.FishCount);
            Assert.AreEqual(m.BubbleCount, fresh.BubbleCount);
            var fish = Parts(fresh, Shapes.AquariumFish); var bubbles = Parts(fresh, Shapes.Bubbles);
            var f0 = Places(fish); var b0 = Places(bubbles);
            Run(fresh, 1f);
            Assert.Greater(fresh.Clock, 0);
            Assert.IsTrue(AnyMoved(f0, Places(Parts(fresh, Shapes.AquariumFish))));
            Assert.IsTrue(AnyMoved(b0, Places(Parts(fresh, Shapes.Bubbles))));
            Object.DestroyImmediate(again.gameObject);
        }

        [Test] public void Aquarium_is_not_heavier_than_the_piano()
        {
            var b = Catalog.Build(Catalog.Get(Lobby.Aquarium).NewData());
            int Count(Mesh mesh) { int n = 0; for (int i = 0; i < mesh.subMeshCount; i++) n += (int)mesh.GetIndexCount(i) / 3; return n; }
            int tris = Count(b.mesh) + b.partMeshes.Sum(p => Count(p.mesh));
            Assert.LessOrEqual(tris, 9210, $"akvaryum {tris} üçgen");
        }
    }
}
