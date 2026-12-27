using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Kalabalığın gövde tipleri (#443).
    public class PersonBuildTests
    {
        static readonly Build[] Builds = { Build.Thin, Build.Normal, Build.Wide };
        static readonly GuestType[] Types = (GuestType[])Enum.GetValues(typeof(GuestType));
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
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12; Rebuild();
        }
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        static Look Guest(int seed, Build b, GuestType t = GuestType.None) { Random.InitState(seed); var l = Look.For(t); l.build = b; return l; }
        PersonBody Body(Look l) { var b = new GameObject("Body").AddComponent<PersonBody>(); b.transform.SetParent(crowd.transform); b.Init(l); b.PoseAt(0); return b; }
        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);
        /// Eklemdeki modelin kendi eksenlerinde eni ve derinliği.
        static Vector3 Size(PersonBody b, string joint, string part) { var m = Joint(b, joint).Find(part); return Vector3.Scale(m.GetComponent<MeshFilter>().sharedMesh.bounds.size, m.localScale); }

        // ---------- kim hangi gövdede ----------
        [Test] public void House_edge_guests_come_in_three_builds_and_nothing_else_changes()
        {
            foreach (var t in Types)
            {
                var seen = new int[4];
                for (int i = 0; i < 300; i++)
                {
                    Game.Close(); Random.InitState(i); var old = Look.For(t); float next = Random.value;
                    Make.Map(); Random.InitState(i); var now = Look.For(t);
                    Assert.AreEqual(next, Random.value, "gövde fazladan zar attı");
                    seen[(int)now.build]++; now.build = Build.None; Assert.AreEqual(old, now);
                }
                Assert.AreEqual(0, seen[0], t.ToString()); foreach (var b in Builds) Assert.Greater(seen[(int)b], 50, $"{t} {b}");
            }
        }

        [Test] public void Old_modes_staff_and_known_characters_keep_the_old_body([Values] bool houseEdge)
        {
            if (houseEdge) Open();
            foreach (Who w in Enum.GetValues(typeof(Who))) Assert.AreEqual(Build.None, Look.Of(w).build, w.ToString());
            foreach (Face f in Enum.GetValues(typeof(Face))) Assert.AreEqual(Build.None, Look.Of(f).build, f.ToString());
            foreach (Speaker s in Enum.GetValues(typeof(Speaker))) Assert.AreEqual(Build.None, EventFaces.Of(s).build, s.ToString());
            for (int i = 0; i < 40; i++)
            {
                foreach (Role r in Enum.GetValues(typeof(Role))) if (r != Role.Guest) Assert.AreEqual(Build.None, Look.For(r).build, r.ToString());
                if (!houseEdge) foreach (var t in Types) Assert.AreEqual(Build.None, Look.For(t).build, t.ToString());
            }
        }

        // ---------- ölçüler ----------
        [Test] public void Builds_differ_in_width_but_not_in_leg_or_body_length()
        {
            foreach (var t in Types)
            {
                var (thin, normal, wide, old) = (Body(Guest(4, Build.Thin, t)), Body(Guest(4, Build.Normal, t)), Body(Guest(4, Build.Wide, t)), Body(Guest(4, Build.None, t)));
                foreach (var (joint, part) in new[] { ("Torso", "torso"), ("ShL", "uarm"), ("ShR", "uarm"), ("LegL", "thigh"), ("KnR", "shin") })
                {
                    Vector3 a = Size(thin, joint, part), b = Size(normal, joint, part), c = Size(wide, joint, part), o = Size(old, joint, part);
                    Assert.Less(a.x, b.x * .92f, $"{t} {part}"); Assert.Greater(c.x, b.x * 1.08f, $"{t} {part}"); Assert.Greater(c.z, b.z * 1.08f, $"{t} {part}");
                    Assert.AreEqual(b.y, a.y, 1e-4f); Assert.AreEqual(b.y, c.y, 1e-4f); Assert.AreEqual(o, b, $"{t} {part}: normal gövde eskisiyle aynı");
                }
                Assert.Greater(Size(wide, "Torso", "torso").x, Size(thin, "Torso", "torso").x * 1.35f);
                Assert.AreEqual(Joint(old, "Head").position, Joint(wide, "Head").position); Assert.AreEqual(Joint(old, "KnL").position.y, Joint(thin, "KnL").position.y, 1e-3f);
            }
        }

        /// Omuz gövdeye göre hep aynı yerdedir: kol ne içine gömülür ne de havada durur. Bacak bacağa değmez.
        [Test] public void Arms_and_legs_stay_attached_to_every_build()
        {
            foreach (var b in Builds)
            {
                var p = Body(Guest(1, b, GuestType.Local)); float half = Size(p, "Torso", "torso").x / 2, arm = Size(p, "ShR", "uarm").x / 2, leg = Size(p, "LegR", "thigh").x / 2;
                float x = Joint(p, "ShR").localPosition.x, hip = Joint(p, "LegR").localPosition.x;
                Assert.AreEqual(-x, Joint(p, "ShL").localPosition.x, 1e-5f);
                Assert.Less(x - arm, half, $"{b}: kol gövdeden kopuk"); Assert.Greater(x + arm, half + .02f, $"{b}: kol gövdenin içinde");
                Assert.Greater(hip, leg, $"{b}: bacaklar iç içe"); Assert.Less(hip + leg, half + .02f, $"{b}: bacak gövdeden taşıyor");
            }
        }

        // ---------- boy ve duruş ----------
        Agent Person(Look? look, Role role = Role.Guest)
        {
            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform); a.Init(role, Vector2.zero, true, look); a.Step(0); return a;
        }
        float[] Heights(Func<int, Look?> look, Role role = Role.Guest)
        {
            var all = new float[200];
            for (int i = 0; i < all.Length; i++) { Random.InitState(i * 77); var a = Person(look(i), role); all[i] = a.transform.localScale.y; Object.DestroyImmediate(a.gameObject); }
            return all;
        }

        [Test] public void Guests_differ_in_height_by_a_quarter_and_everybody_else_as_before()
        {
            void Old(float[] all, string who) { Assert.GreaterOrEqual(all.Min(), .93f, who); Assert.LessOrEqual(all.Max(), 1.05f, who); }
            Old(Heights(_ => null), "eski modlar");
            Open(); var now = Heights(_ => null);
            Assert.AreEqual(1.25f, now.Max() / now.Min(), .03f);
            Old(Heights(_ => Look.Of(Who.Hasan)), "Hasan Amca"); Old(Heights(_ => Look.For(Role.Dealer), Role.Dealer), "krupiye"); Old(Heights(_ => EventFaces.Of(Speaker.Celebrity)), "ünlü");
        }

        /// Boy zarı aynı sırada ve bir kere atılır: arkasından gelen hız ve bekleme zarları kaymaz.
        [Test] public void The_height_costs_one_roll_as_before()
        {
            float After(Look l) { Random.InitState(5); var a = Person(l); Object.DestroyImmediate(a.gameObject); return Random.value; }
            Assert.AreEqual(After(Guest(2, Build.None)), After(Guest(2, Build.Wide)));
        }

        static float Lean(PersonBody b) => Mathf.DeltaAngle(0, Joint(b, "Torso").localEulerAngles.x);
        [Test] public void Grey_haired_guests_stoop_a_little_and_still_look_ahead()
        {
            Look With(Build b, Pal hair) { var l = Guest(3, b); l.hair = hair; return l; }
            PersonBody At(Look l, Act act, float time, bool seated) { Random.InitState(1); var p = Body(l); p.act = act; p.seated = seated; p.PoseAt(time); return p; }
            foreach (var (act, seated) in new[] { (Act.Idle, false), (Act.Walk, false), (Act.Look, false), (Act.PlayTable, true), (Act.PlaySlot, true), (Act.Drink, true) })
                for (float t = 0; t < 8; t += .8f)
                {
                    var (old, young) = (At(With(Build.Normal, Pal.Hair6), act, t, seated), At(With(Build.Normal, Pal.Hair1), act, t, seated));
                    Assert.That(Lean(old) - Lean(young), Is.InRange(4f, 14f), $"{act} {t}");
                    Assert.Less(Vector3.Angle(Joint(old, "Head").forward, Joint(young, "Head").forward), 5, $"{act} {t}: önüne bakıyor");
                    foreach (var e in new[] { "ElL", "ElR" }) Assert.Less((Joint(old, e).position - Joint(young, e).position).magnitude, .07f, $"{act} {t}: eli yerinde");
                    Assert.AreEqual(Lean(At(With(Build.None, Pal.Hair1), act, t, seated)), Lean(At(With(Build.None, Pal.Hair6), act, t, seated)), 1e-3f, "kır saçlı karakterler dik durur");
                }
        }

        // ---------- yüz ve el ----------
        static Vector3[] Paint(Action<MeshKit, Look> part, Look l, Pal color)
        {
            var kit = new MeshKit(); part(kit, l); var m = kit.ToMesh("test", out _); var uv = m.uv; var c = Palette.UV(color);
            var v = m.vertices.Where((_, i) => (uv[i] - c).sqrMagnitude < 1e-9f).ToArray(); Object.DestroyImmediate(m); return v;
        }
        static Vector3 Extent(Vector3[] v) => new(v.Max(p => p.x) - v.Min(p => p.x), v.Max(p => p.y) - v.Min(p => p.y), v.Max(p => p.z) - v.Min(p => p.z));

        [Test] public void Mouth_brows_and_hands_are_easier_to_see_in_the_crowd()
        {
            var old = new Look { skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Bald, top = Pal.Teal, bottom = Pal.Navy, shoe = Pal.Black, accent = Pal.White, sleeves = true }; var now = old; now.build = Build.Normal;
            Vector3 a = Extent(Paint(PersonMesh.Head, old, Pal.RedDark)), b = Extent(Paint(PersonMesh.Head, now, Pal.RedDark)); Assert.Greater(b.x, a.x * 1.25f, "ağız"); Assert.Greater(b.y, a.y * 1.25f, "ağız");
            foreach (var v in Paint(PersonMesh.Head, now, Pal.RedDark)) { var q = v - new Vector3(0, .2f, 0); float r = new Vector3(q.x / .205f, q.y / .2f, q.z / .19f).magnitude; Assert.That(r, Is.InRange(.93f, 1.09f), "ağız yüzden kopuk ya da içine gömülü"); }
            Vector3[] Brow(Look l) => Paint(PersonMesh.Head, l, Pal.Hair2).Where(v => v.x > 0).ToArray();
            a = Extent(Brow(old)); b = Extent(Brow(now)); Assert.Greater(b.x, a.x * 1.1f, "kaş"); Assert.Greater(b.y, a.y * 1.25f, "kaş"); Assert.Greater(Brow(now).Min(v => v.y), .226f, "kaş gözlüğe girmesin");
            a = Extent(Paint(PersonMesh.Forearm, old, Pal.Skin2)); b = Extent(Paint(PersonMesh.Forearm, now, Pal.Skin2)); Assert.Greater(b.x, a.x * 1.15f, "el"); Assert.Greater(b.z, a.z * 1.15f, "el");
        }

        /// Hilecinin kartı kalabalığın büyük elinde de görünür.
        [Test] public void The_card_in_the_sleeve_is_not_swallowed_by_the_hand([ValueSource(nameof(Builds))] Build build)
        {
            var p = Body(Guest(2, build, GuestType.Cheat)); var card = Joint(p, "ElL").Find("Card"); var arm = Joint(p, "ElL").Find("farm");
            Vector3[] In(Transform t) => t.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => t.localPosition + Vector3.Scale(v, t.localScale)).ToArray();
            var hand = In(arm); int free = 0, all = 0;
            foreach (var v in In(card)) { all++; float front = hand.Where(h => Mathf.Abs(h.x - v.x) < .012f && Mathf.Abs(h.y - v.y) < .012f).Select(h => h.z).DefaultIfEmpty(-1).Max(); if (v.z > front) free++; }
            Assert.Greater(free, all * .5f);
        }

        /// Adı olan karakterlerin modeli bir nokta bile değişmez. Sayılar #443'ten önceki modellerden alındı.
        [Test] public void Known_characters_are_exactly_as_before()
        {
            Open(); var parts = new Action<MeshKit, Look>[] { PersonMesh.Head, PersonMesh.Torso, PersonMesh.UpperArm, PersonMesh.Forearm, PersonMesh.Thigh, PersonMesh.Shin };
            string Print(Who w)
            {
                double sum = 0; int n = 0;
                foreach (var part in parts) { var kit = new MeshKit(); part(kit, Look.Of(w)); var m = kit.ToMesh("test", out _); foreach (var v in m.vertices) { sum += v.x * 3.1 + v.y * 7.7 + v.z * 13.3; n++; } Object.DestroyImmediate(m); }
                foreach (var f in Body(Look.Of(w)).GetComponentsInChildren<MeshFilter>()) Assert.AreEqual(Vector3.one, f.transform.localScale, w.ToString());
                return $"{w} {n} {sum.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}";
            }
            Assert.AreEqual("Necmi 19566 36590.9, Haydar 19548 37640.1, Riza 14760 24335.3, Hasan 19134 35533.4", string.Join(", ", new[] { Who.Necmi, Who.Haydar, Who.Riza, Who.Hasan }.Select(Print)));
        }

        // ---------- salonda ----------
        [Test] public void Every_build_comes_through_the_door_sits_and_leaves([ValueSource(nameof(Builds))] Build build)
        {
            Open(); var seats = new[] { Put("slot", 1, 2, 3).seats[0], Put("bar", 2, 2, -3).seats.First(s => !s.IsStaff) };
            foreach (var seat in seats)
            {
                Random.InitState(8); var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
                a.Init(Role.Guest, crowd.DoorOutside, false, Guest(8, build)); a.brain = x => { if (x.seat == null) x.GoToSeat(seat); }; crowd.all.Add(a);
                bool walked = false; for (int i = 0; i < 1200 && !a.Seated; i++) { a.Step(.05f); walked |= a.body.act == Act.Walk; }
                Assert.IsTrue(walked && a.Seated, $"{build} {seat.item.data.type}: oturamadı ({a.StateName})");
                a.body.PoseAt(3); Assert.AreEqual(seat.Height + .07f * a.transform.localScale.y, Joint(a.body, "Hips").position.y, .03f, "kalça iskemlede değil");
                a.SendOut(); for (int i = 0; i < 1200 && a.StateName != "Exit"; i++) a.Step(.05f);
                Assert.AreEqual("Exit", a.StateName); crowd.all.Remove(a); Object.DestroyImmediate(a.gameObject);
            }
        }
    }
}
