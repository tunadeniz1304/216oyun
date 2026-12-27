using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Karakter görünüşü: baş ölçüsü, yüz ifadeleri, saç, yaka/el, oturuş ve kalabalık siluetleri (#512).
    public class PersonVisualTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Random.State dice;

        [SetUp] public void Up()
        {
            PersonCast.Off = true; Game.Close(); dice = Random.state; oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
        }

        [TearDown] public void Down()
        {
            PersonCast.Off = false; Game.Close(); Random.state = dice;
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        void Open()
        {
            var g = Make.Day(new Staff());
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
        }

        static Look Guest(int seed, Build b, GuestType t = GuestType.None)
        {
            Random.InitState(seed);
            var l = Look.For(t);
            l.build = b;
            return l;
        }

        PersonBody Body(Look l)
        {
            var b = new GameObject("Body").AddComponent<PersonBody>();
            b.transform.SetParent(crowd.transform);
            b.Init(l);
            b.PoseAt(0);
            return b;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);

        static Mesh MakeMesh(Action<MeshKit> make)
        {
            var kit = new MeshKit();
            make(kit);
            return kit.ToMesh("test", out _);
        }

        static string BoundsKey(Bounds b)
        {
            var f = CultureInfo.InvariantCulture;
            return string.Format(f, "{0:0.000}|{1:0.000}|{2:0.000}|{3:0.000}|{4:0.000}|{5:0.000}",
                b.size.x, b.size.y, b.size.z, b.center.x, b.center.y, b.center.z);
        }

        /// Sıra ve renkten bağımsız ölçüm: aynı nokta kümesi aynı anahtarı verir.
        static string GeometryKey(Mesh m)
        {
            var f = CultureInfo.InvariantCulture; var vs = m.vertices;
            var pts = new string[vs.Length];
            for (int i = 0; i < vs.Length; i++) pts[i] = string.Format(f, "{0:0.000},{1:0.000},{2:0.000}", vs[i].x, vs[i].y, vs[i].z);
            Array.Sort(pts, StringComparer.Ordinal);
            return vs.Length + "|" + string.Join(";", pts);
        }

        static float MeanY(Mesh m, Pal p)
        {
            var v = m.vertices; var uv = m.uv; var c = Palette.UV(p);
            float sum = 0f; int n = 0;
            for (int i = 0; i < v.Length; i++)
                if ((uv[i] - c).sqrMagnitude < 1e-9f) { sum += v[i].y; n++; }
            Assert.Greater(n, 0, $"{p} rengi mesh içinde yok");
            return sum / n;
        }

        [Test] public void Crowd_heads_are_10_to_15_percent_smaller_with_defined_neck()
        {
            foreach (var b in new[] { Build.Thin, Build.Normal, Build.Wide })
            {
                var body = Body(Guest(1, b, GuestType.Local));
                var part = Joint(body, "Head").Find("head");
                Assert.IsNotNull(part, $"{b}: baş parçası yok");
                Assert.That(part.localScale.x, Is.InRange(.82f, .92f), $"{b}: baş eni {part.localScale.x}");
                Assert.That(part.localScale.y, Is.InRange(.82f, .92f), $"{b}: baş boyu {part.localScale.y}");
            }
            var mesh = MakeMesh(k => PersonMesh.Head(k, Guest(2, Build.Normal, GuestType.Local)));
            Assert.Less(mesh.vertices.Min(v => v.y), 0f, "boyun geometrisi yok");
            Object.DestroyImmediate(mesh);
        }

        static Mesh[] FaceMeshes(PersonBody b)
        {
            var head = Joint(b, "Head").Find("head").GetComponent<MeshFilter>();
            Assert.IsNotNull(head, "baş mesh filtresi yok");
            var states = new (Act act, MoodFace face)[]
            {
                (Act.Idle, MoodFace.Neutral),
                (Act.Cheer, MoodFace.Happy),
                (Act.Sad, MoodFace.Sad),
                (Act.Fight, MoodFace.Angry),
            };
            var meshes = new Mesh[states.Length];
            for (int i = 0; i < states.Length; i++)
            {
                b.act = states[i].act;
                b.PoseAt(.5f);
                Assert.AreEqual(states[i].face, b.CurrentFace, $"{states[i].act}: yüz ifadesi");
                meshes[i] = head.sharedMesh;
                Assert.IsNotNull(meshes[i], $"{states[i].act}: baş meshı yok");
            }
            Assert.AreEqual(4, meshes.Distinct().Count(), "dört ifade aynı baş meshını paylaşıyor");
            return meshes;
        }

        [Test] public void Expressions_change_head_mesh_for_happy_sad_and_angry()
        {
            var guestLook = Guest(10, Build.Normal);
            guestLook.style = Hair.Bald; guestLook.hair = Pal.Hair2; guestLook.hat = Hat.None;
            guestLook.beard = false; guestLook.mustache = false; guestLook.glasses = false; guestLook.gear = Gear.None;
            var guest = Body(guestLook);

            Random.InitState(11);
            var staffLook = Look.For(Role.Dealer);
            staffLook.build = Build.Normal; staffLook.style = Hair.Bald; staffLook.hair = Pal.Hair2; staffLook.hat = Hat.None;
            staffLook.beard = false; staffLook.mustache = false; staffLook.glasses = false; staffLook.gear = Gear.None;
            var staff = Body(staffLook);

            var guestMeshes = FaceMeshes(guest);
            FaceMeshes(staff);

            // Kel ve ak saçlı olmayan başta kaş rengi Hair2'dir; saç kabuğu olmadığı için bu rengi yalnız kaşlar taşır.
            var mouth = new[] { MeanY(guestMeshes[1], Pal.RedDark), MeanY(guestMeshes[2], Pal.RedDark), MeanY(guestMeshes[3], Pal.RedDark) };
            var brow = new[] { MeanY(guestMeshes[1], guestLook.hair), MeanY(guestMeshes[2], guestLook.hair), MeanY(guestMeshes[3], guestLook.hair) };
            Assert.Greater(mouth.Max() - mouth.Min(), .004f, "ağız ortalama yüksekliği ifadeyle değişmiyor");
            Assert.Greater(brow.Max() - brow.Min(), .004f, "kaş ortalama yüksekliği ifadeyle değişmiyor");
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                {
                    Assert.Greater(Mathf.Abs(mouth[i] - mouth[j]), .002f, $"ağız {i}-{j} aynı yükseklikte");
                    Assert.Greater(Mathf.Abs(brow[i] - brow[j]), .002f, $"kaş {i}-{j} aynı yükseklikte");
                }
        }

        [Test] public void Hair_styles_produce_distinct_silhouettes()
        {
            var baseLook = Guest(20, Build.Normal);
            baseLook.hat = Hat.None; baseLook.beard = false; baseLook.mustache = false; baseLook.glasses = false; baseLook.gear = Gear.None;
            baseLook.hair = Pal.Hair1; baseLook.skin = Pal.Skin2;
            var styles = (Hair[])Enum.GetValues(typeof(Hair));
            var bounds = new Dictionary<Hair, Bounds>();
            var shapes = new HashSet<string>();
            foreach (var style in styles)
            {
                var look = baseLook; look.style = style;
                var mesh = MakeMesh(k => PersonMesh.Head(k, look));
                var b = mesh.bounds;
                bounds[style] = b;
                shapes.Add(BoundsKey(b));
                Object.DestroyImmediate(mesh);
            }
            Assert.AreEqual(9, styles.Length, "dokuz saç stili bekleniyor");
            Assert.GreaterOrEqual(shapes.Count, 6, $"yalnız {shapes.Count} farklı saç silueti var");
            Assert.Greater(bounds[Hair.Afro].size.x, bounds[Hair.Short].size.x + .02f, "afro kısa saçtan geniş değil");
            Assert.Greater(bounds[Hair.Bun].size.y, bounds[Hair.Short].size.y + .02f, "topuz kısa saçtan yüksek değil");
            Assert.Less(bounds[Hair.Long].min.y, bounds[Hair.Short].min.y - .02f, "uzun saç aşağı uzanmıyor");
        }

        [Test] public void Collars_and_hands_differ_by_outfit_and_are_detailed()
        {
            Look Base(int seed)
            {
                var l = Guest(seed, Build.Normal);
                l.role = Role.Guest; l.guest = GuestType.None; l.gear = Gear.None;
                l.jacket = false; l.skirt = false; l.sleeves = true; l.hat = Hat.None;
                l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false;
                l.top = Pal.Teal; l.bottom = Pal.Navy; l.accent = Pal.White;
                return l;
            }
            var daily = Base(30);
            var jacket = daily; jacket.jacket = true;
            var vest = daily; vest.gear = Gear.Vest;
            var tourist = Base(31); tourist.guest = GuestType.Tourist; tourist.gear = Gear.Camera; tourist.sleeves = false; tourist.top = Pal.Orange; tourist.bottom = Pal.Beige;
            var skirt = daily; skirt.skirt = true;
            var looks = new[] { jacket, vest, tourist, skirt, daily };
            var shapes = new HashSet<string>();
            foreach (var l in looks)
            {
                var mesh = MakeMesh(k => PersonMesh.Torso(k, l));
                Assert.Greater(mesh.vertexCount, 0, "gövde meshı boş");
                shapes.Add(GeometryKey(mesh));
                Object.DestroyImmediate(mesh);
            }
            Assert.AreEqual(looks.Length, shapes.Count, $"beş kıyafetten yalnız {shapes.Count} farklı gövde çıktı");

            var old = daily; old.build = Build.None;
            var crowdArm = MakeMesh(k => PersonMesh.Forearm(k, daily));
            var oldArm = MakeMesh(k => PersonMesh.Forearm(k, old));
            Assert.Greater(crowdArm.vertexCount, oldArm.vertexCount, "kalabalık eli eski elden daha az vertexli");
            Object.DestroyImmediate(crowdArm); Object.DestroyImmediate(oldArm);
        }

        [Test] public void Seated_guest_leans_forward_to_table_instead_of_sinking_back()
        {
            var look = Guest(40, Build.Normal);
            look.hair = Pal.Hair1; look.style = Hair.Short; // yaşlı eğilmesi devreye girmesin
            Random.InitState(41);
            var b = Body(look);
            b.act = Act.PlayTable; b.seated = true; b.seatHeight = .45f;
            b.PoseAt(1f);

            Assert.Greater(Joint(b, "Hips").localPosition.z, .01f, "oturunca sandalyenin arkasına gömülüyor");
            Assert.Less(Mathf.DeltaAngle(0f, Joint(b, "ShL").localEulerAngles.x), -45f, "sol omuz masaya kalkmıyor");
            Assert.Less(Mathf.DeltaAngle(0f, Joint(b, "ShR").localEulerAngles.x), -45f, "sağ omuz masaya kalkmıyor");
            foreach (var name in new[] { "ElL", "ElR" })
            {
                float z = b.transform.InverseTransformPoint(Joint(b, name).position).z;
                Assert.Greater(z, .12f, $"{name} gövdenin önüne uzanmıyor");
            }
        }

        static string Silhouette(Look l)
        {
            string head = l.hat != Hat.None ? "hat:" + l.hat : "hair:" + l.style;
            return $"{l.build}|{head}|jacket:{l.jacket}|skirt:{l.skirt}|gear:{(int)l.gear}";
        }

        [Test] public void Ten_guests_show_at_least_four_distinct_silhouettes()
        {
            Open();
            Assert.IsTrue(GameMode.HouseEdge, "House Edge açılmadı");
            var types = new[]
            {
                GuestType.Local, GuestType.Tourist, GuestType.Gambler, GuestType.Whale, GuestType.None,
                GuestType.Gambler, GuestType.Local, GuestType.Whale, GuestType.Tourist, GuestType.None
            };
            var classes = new HashSet<string>();
            for (int i = 0; i < types.Length; i++)
            {
                Random.InitState(512 + i * 37);
                var look = Look.For(types[i]);
                Assert.AreNotEqual(Build.None, look.build, $"{types[i]} tohum {i}: gövde tipi yok");
                var body = Body(look);
                Assert.IsNotNull(body, "karakter oluşmadı");
                classes.Add(Silhouette(look));
            }
            Assert.GreaterOrEqual(classes.Count, 4, $"on misafirde yalnız {classes.Count} siluet sınıfı var");
        }
    }
}
