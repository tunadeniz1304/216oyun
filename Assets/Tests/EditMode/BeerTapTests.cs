using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.Tests
{
    /// Kulüp ve kumarhane barındaki üçlü pirinç bira muslukları ile barmenin doldurma hareketi (#825).
    public class BeerTapTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; StoryUI oldUI; Game g; Random.State dice;

        [SetUp] public void Up()
        {
            Game.Close(); GameMode.OldMenu = false; PersonCast.Off = false; StaffFloor.DropErrands();
            dice = Random.state;
            (oldWorld, oldCrowd, oldUI) = (World.I, Crowd.I, StoryUI.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            StoryUI.I = world.gameObject.AddComponent<StoryUI>();
            Random.InitState(1);
        }

        [TearDown] public void Down()
        {
            Game.Close(); GameMode.OldMenu = false; PersonCast.Off = false; StaffFloor.DropErrands();
            Random.state = dice;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I, StoryUI.I) = (oldWorld, oldCrowd, oldUI);
        }

        void Open(int tier)
        {
            Game.Close();
            g = Make.Map();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(tier).Make(), 0), $"{tier}. mekâna girilemedi");
            world.data = g.Venue.hall;
        }

        PlacedItem Put(string type, int id, float len, float x, float z, float rot)
        {
            var d = Catalog.Get(type).NewData();
            d.id = id; d.len = len; d.x = x; d.z = z; d.rot = rot;
            world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>();
            p.transform.SetParent(world.transform);
            var (pos, yaw) = world.Pose(d);
            p.Set(d, pos, yaw, false);
            world.items[id] = p;
            return p;
        }

        static Look LookFor(Role role, string figure)
        {
            var l = Look.For(role);
            l.role = role; l.figure = figure; l.build = Build.Normal;
            l.style = Hair.Short; l.beard = false; l.mustache = false; l.glasses = false; l.hat = Hat.None; l.skirt = false;
            return l;
        }

        static Transform Joint(PersonBody b, string name) => b.GetComponentsInChildren<Transform>().First(t => t.name == name);
        static Vector3 PalmAt(PersonBody b, bool right) => (right ? Joint(b, "ElR") : Joint(b, "ElL")).TransformPoint(new Vector3(0, -.175f, .012f));

        PersonBody Bartender(string figure, Seat seat)
        {
            var go = new GameObject("Bartender");
            go.transform.SetParent(crowd.transform);
            var b = go.AddComponent<PersonBody>();
            b.transform.SetPositionAndRotation(seat.Pos, Quaternion.Euler(0, seat.Yaw, 0));
            b.Init(LookFor(Role.Bartender, figure));
            b.act = Act.Tend; b.counter = Shapes.BarTop;
            b.PoseAt(0f);
            return b;
        }

        /// Verilen renkteki üçgenlerin ağırlık merkezleri. Palette UV'si üç köşede de aynı olmalı.
        static IEnumerable<Vector3> Centroids(Built b, Pal color)
        {
            var mesh = b.mesh; var v = mesh.vertices; var uv = mesh.uv; var tri = mesh.triangles; var want = Palette.UV(color);
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                int i = tri[t], j = tri[t + 1], k = tri[t + 2];
                if ((uv[i] - want).sqrMagnitude > 1e-6f || (uv[j] - want).sqrMagnitude > 1e-6f || (uv[k] - want).sqrMagnitude > 1e-6f) continue;
                yield return (v[i] + v[j] + v[k]) / 3f;
            }
        }

        [Test] public void Beer_taps_appear_only_in_club_and_casino()
        {
            var d = Catalog.Get("bar").NewData();

            Open(1);
            Assert.IsFalse(Shapes.HasBeerTaps, "kahvehanede musluk yok");
            Assert.IsFalse(Shapes.Local(d).Contains("|taps"), "kahvehane barı eski model");
            var plain = Catalog.Build(d);

            Open(2);
            Assert.IsTrue(Shapes.HasBeerTaps, "kulüpte musluk var");
            Assert.IsTrue(Shapes.Local(d).Contains("|taps"), "kulüp barında musluklar var");
            var club = Catalog.Build(d);
            Assert.AreNotSame(plain.mesh, club.mesh, "kulüp barı kahvehane barından farklı");

            Open(3);
            Assert.IsTrue(Shapes.HasBeerTaps, "kumarhanede musluk var");
            Assert.IsTrue(Shapes.Local(d).Contains("|taps"), "kumarhane barında musluklar var");
            var casino = Catalog.Build(d);
            Assert.AreNotSame(plain.mesh, casino.mesh, "kumarhane barı kahvehane barından farklı");
            Assert.AreSame(club.mesh, casino.mesh, "kulüp ve kumarhane aynı musluklu modeli paylaşır");

            Open(1);
            Assert.AreSame(plain.mesh, Catalog.Build(d).mesh, "kahvehaneye dönünce eski model");

            Game.Close();
            GameMode.OldMenu = true;
            Assert.IsFalse(Shapes.HasBeerTaps, "eski modlarda musluk yok");
            Assert.IsFalse(Shapes.Local(d).Contains("|taps"), "eski modlarda bar eski model");
        }

        [Test] public void Bar_has_three_brass_taps_facing_bartender_and_drip_tray(
            [Values(2, 3)] int tier, [Values(1.6f, 2.8f, 3.2f, 5.0f)] float len)
        {
            Open(tier);
            var d = Catalog.Get("bar").NewData(); d.len = len;
            var b = Catalog.Build(d);

            Assert.AreEqual(3, Shapes.BeerTapCount, "üç musluk");
            var bartender = b.seats.Single(s => s.kind == SeatKind.Bartender);
            Assert.AreEqual(.72f, bartender.pos.z, .001f, "barmen koltuğu tezgâhın arkasında");
            for (int i = 0; i < Shapes.BeerTapCount; i++)
            {
                var spout = Shapes.BeerTapSpout(len, Shapes.BarTop, i);
                Assert.Greater(spout.z, Shapes.BeerTapZ, $"{i}. musluk ucu kulenin önünde");
                Assert.Less(spout.z, bartender.pos.z, $"{i}. musluk barmene bakar");
            }

            Assert.IsTrue(Centroids(b, Pal.Gold).Concat(Centroids(b, Pal.GoldDark)).Any(p => p.y > Shapes.BarTop + .1f && p.z > Shapes.BeerTapZ - .08f), "pirinç musluk kulesi");
            Assert.IsTrue(Centroids(b, Pal.Steel).Any(p => p.y >= Shapes.BarTop && p.y <= Shapes.BarTop + Shapes.BeerTapTrayTop + .01f && Mathf.Abs(p.z - Shapes.BeerTapTrayZ) < Shapes.BeerTapTrayD), "çelik damlalık ızgarası");
            foreach (var c in new[] { Pal.Yellow, Pal.Orange, Pal.Red })
                Assert.IsTrue(Centroids(b, c).Any(p => p.y > Shapes.BarTop + .25f), $"{c} madalyonu musluk kulesinde");

            var m = b.mesh.bounds;
            Assert.GreaterOrEqual(m.min.y, -.001f, "yerin altına inmez");
            Assert.LessOrEqual(m.max.x, b.footS.x / 2 + .03f, "sağdan taşmaz");
            Assert.GreaterOrEqual(m.min.x, -b.footS.x / 2 - .03f, "soldan taşmaz");
            Assert.LessOrEqual(m.max.z, b.footS.y / 2 + b.footC.y + .06f, "arkadan taşmaz");
            foreach (var v in b.mesh.vertices)
                Assert.IsTrue(float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z), "bozuk nokta");
            Assert.Less(b.mesh.triangles.Length / 3, 18000, "model ağır değil");
        }

        [Test] public void Bartender_reaches_each_beer_tap_and_pours_into_glass_under_spout([Values(2, 3)] int tier)
        {
            Open(tier);
            const float len = 2.8f;
            var bar = Put("bar", 1, len, 0, 0, 0);
            var seat = bar.seats.Single(s => s.spec.kind == SeatKind.Bartender);

            foreach (var fig in PersonCast.Pool("bartender"))
            {
                for (int color = 0; color < 3; color++)
                {
                    var b = Bartender(fig, seat);
                    string why = $"{tier}. mekân {fig} renk {color}";
                    Assert.IsTrue(b.HasBeerTaps, why + ": barda bira musluğu var");
                    Assert.IsTrue(b.Mix(color), why + ": içki başladı");
                    Assert.AreEqual(color % 3, b.ActiveBeerTap, why + ": doldurulan musluk");

                    b.Advance(1.9f); b.PoseAt(1.9f);
                    var handle = bar.transform.TransformPoint(Shapes.BeerTapHandle(len, Shapes.BarTop, color % 3));
                    var spout = bar.transform.TransformPoint(Shapes.BeerTapSpout(len, Shapes.BarTop, color % 3));
                    Assert.LessOrEqual((PalmAt(b, false) - handle).magnitude, .15f, why + ": sol el kolun üstünde");
                    var glass = b.GlassAt;
                    Vector3 flatGlass = new(glass.x, 0f, glass.z), flatSpout = new(spout.x, 0f, spout.z);
                    Assert.LessOrEqual((flatGlass - flatSpout).magnitude, .03f, why + ": bardak musluğun altında");
                    Assert.AreEqual(Shapes.BarTop + Shapes.BeerTapTrayTop, glass.y, .02f, why + ": bardak damlalıkta");

                    for (float t = 1.9f; t < PersonBody.MixSeconds;)
                    {
                        float dt = Mathf.Min(.05f, PersonBody.MixSeconds - t);
                        b.Advance(dt); t += dt; b.PoseAt(t);
                    }
                    b.PoseAt(PersonBody.MixSeconds);
                    Assert.AreEqual(-1, b.ActiveBeerTap, why + ": doldurma bitti");
                    Assert.IsTrue(b.GlassShown, why + ": bardak tezgâhta");
                    Assert.AreEqual(Shapes.BarTop, b.GlassAt.y, .02f, why + ": bardak tezgâhın üstünde");

                    Object.DestroyImmediate(b.gameObject);
                }
            }
        }

        [Test] public void Rotated_bar_keeps_taps_facing_bartender_and_hand_on_handle([Values(2, 3)] int tier)
        {
            Open(tier);
            const float len = 2.8f, rot = 90f;
            var bar = Put("bar", 1, len, 0, 0, rot);
            var seat = bar.seats.Single(s => s.spec.kind == SeatKind.Bartender);
            Vector3 towerBase = bar.transform.TransformPoint(new Vector3(Shapes.BeerTapCenterX(len), Shapes.BarTop, Shapes.BeerTapZ));
            Vector3 spout = bar.transform.TransformPoint(Shapes.BeerTapSpout(len, Shapes.BarTop, 1));
            Vector3 toSpout = spout - towerBase; toSpout.y = 0f;
            Vector3 toSeat = seat.Pos - towerBase; toSeat.y = 0f;
            Assert.Greater(Vector3.Dot(toSpout.normalized, toSeat.normalized), .9f, "musluk barmene bakar");

            var b = Bartender(PersonCast.Pool("bartender")[0], seat);
            Assert.IsTrue(b.Mix(1), "orta musluktan doldurma başladı");
            b.Advance(1.9f); b.PoseAt(1.9f);
            Vector3 handle = bar.transform.TransformPoint(Shapes.BeerTapHandle(len, Shapes.BarTop, 1));
            Assert.LessOrEqual((PalmAt(b, false) - handle).magnitude, .15f, "sol el döndürülmüş orta kolda");
        }

        [Test] public void Old_modes_and_coffee_house_keep_original_pouring()
        {
            Open(1);
            var bar = Put("bar", 1, 2.8f, 0, 0, 0);
            var seat = bar.seats.Single(s => s.spec.kind == SeatKind.Bartender);
            var b = Bartender(PersonCast.Pool("bartender")[0], seat);
            Assert.IsFalse(b.HasBeerTaps, "kahvehanede bira musluğu yok");
            Assert.IsTrue(b.Mix(1), "eski çalkalama sürer");
            Assert.AreEqual(-1, b.ActiveBeerTap, "kahvehanede musluk doldurmaz");
            b.Advance(1.9f); b.PoseAt(1.9f);
            Assert.AreEqual(-1, b.ActiveBeerTap, "kahvehanede doldurma musluğu seçilmez");
            Object.DestroyImmediate(b.gameObject);

            Game.Close(); GameMode.OldMenu = true;
            var old = Bartender(PersonCast.Pool("bartender")[0], seat);
            Assert.IsFalse(old.HasBeerTaps, "eski modda bira musluğu yok");
            Assert.IsFalse(old.Mix(1), "eski modda musluk doldurması yok");
            Assert.AreEqual(-1, old.ActiveBeerTap, "eski modda musluk seçilmez");
        }
    }
}
