using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Mekânın görünüşü (#683): kayıt, ad, amblem, fiş, ışık ve bina önü. Seçimler hiçbir sayıyı değiştirmez.
    public class BrandingTests
    {
        World world, oldWorld;
        Game g;

        [SetUp] public void Up() => oldWorld = World.I;
        [TearDown] public void Down()
        {
            Game.Close();
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
        }

        void Open(int tier = 1)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            if (tier > 1) Assert.IsNull(g.Find<Moving>().Jump(tier));
        }
        void Hall()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            world.Apply(g.Venue.hall, false);
        }
        static HouseStyle Now => Branding.Current;
        static Mesh Door(World w) => w.GetComponentsInChildren<Transform>(true).First(t => t.name == "Door").GetComponent<MeshFilter>().sharedMesh;
        static int Points(MeshKit k) => k.Empty ? 0 : k.ToMesh("test", out _).vertexCount;

        // ---------- kayıt ----------
        [Test] public void The_look_comes_back_from_the_save()
        {
            Open();
            Branding.Set(Branding.Sample);
            string before = JsonUtility.ToJson(Now);
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
            Assert.AreEqual(before, JsonUtility.ToJson(Now));
            Assert.AreEqual("Lucky Ace", g.Venue.Shown);
        }

        [Test] public void An_old_save_opens_with_the_plain_look()
        {
            var old = JsonUtility.FromJson<VenueData>("{\"tier\":2,\"name\":\"Nightclub\"}");
            Assert.AreEqual(JsonUtility.ToJson(new HouseStyle()), JsonUtility.ToJson(old.style));
            Assert.AreEqual("Nightclub", old.Shown);
            old.style = null;
            Assert.AreEqual("Nightclub", old.Shown);
        }

        [Test] public void A_choice_from_a_newer_version_does_not_break_the_game()
        {
            Open();
            Hall();
            Assert.DoesNotThrow(() => Branding.Set(s => { s.sign = "ACE"; s.neon = s.emblem = s.chips = s.light = s.awning = s.mat = s.font = s.rope = 99; s.pots = true; }));
            Assert.AreEqual(Emblem.Names[^1], Emblem.Name(99));
        }

        [Test] public void Old_modes_keep_their_look()
        {
            Game.Close();
            Branding.Set(Branding.Sample);
            Assert.AreEqual(JsonUtility.ToJson(new HouseStyle()), JsonUtility.ToJson(Now));
            Assert.AreEqual("", Branding.ShellKey);
            Assert.AreEqual("", Branding.ItemKey(Catalog.Get("blackjack").NewData()));
        }

        // ---------- ad ----------
        [TestCase("Lucky Ace", "Lucky Ace")]
        [TestCase("  Kadıköy  7 ", "Kadikoy 7 ")]
        [TestCase("ıİşŞğĞçÇöÖüÜ", "iIsSgGcCoOuU")]
        [TestCase("Café", "Cafe")]
        [TestCase("A<b>/|_x", "Abx")]
        [TestCase("Tom & Jo's!", "Tom & Jo's!")]
        [TestCase("ABCDEFGHIJKLMNOP", "ABCDEFGHIJKL")]
        [TestCase(null, "")]
        public void The_sign_takes_only_letters_it_can_draw(string typed, string kept) => Assert.AreEqual(kept, Branding.Clean(typed));

        [Test] public void Every_letter_and_number_is_drawn_inside_its_box()
        {
            foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789&'-.!")
            {
                Assert.IsTrue(Glyphs.Has(c), c.ToString());
                foreach (var line in Glyphs.Of(c))
                {
                    Assert.Greater(line.Length, 1, c.ToString());
                    foreach (var p in line) Assert.IsTrue(p.x is >= 0 and <= 1.13f && p.y is >= 0 and <= 1, $"{c}: {p}");
                }
            }
            Assert.IsEmpty(Glyphs.Of(' '));
        }

        [Test] public void A_new_name_is_shown_but_the_venue_stays_the_same()
        {
            Open();
            string name = g.Venue.name;
            Branding.Set(s => s.sign = "Lucky Ace ");
            Assert.AreEqual(name, g.Venue.name, "mekânı tanıyan ad değişmez");
            Assert.AreEqual("Lucky Ace", g.Venue.Shown);
            Assert.AreEqual("Lucky Ace", g.Find<Rivals>().NameOf(Rivals.Us));
            Branding.Set(s => s.sign = "   ");
            Assert.AreEqual(name, g.Venue.Shown, "boş ad eski hâline döner");
        }

        [Test] public void The_paper_writes_a_custom_name_without_the()
        {
            Assert.AreEqual("the nightclub", Branding.InText(VenueDefs.Of(2).name));
            Assert.AreEqual("the venue", Branding.InText(null));
            Assert.AreEqual("Lucky Ace", Branding.InText("Lucky Ace"));
        }

        // ---------- yalnız görüntü ----------
        [Test] public void The_look_changes_no_number([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            string Numbers() => string.Join(" ", System.Enum.GetValues(typeof(Stat)).Cast<Stat>().Select(s => g.Get(s)).Concat(VenueStats.Five.Select(v => g.Find<VenueStats>().Total(v))).Select(n => n.ToString("0.###")));
            string before = Numbers(), hall = JsonUtility.ToJson(g.Venue.hall);
            Branding.Set(Branding.Sample);
            Assert.AreEqual(before, Numbers());
            Assert.AreEqual(hall, JsonUtility.ToJson(g.Venue.hall));
        }

        // ---------- taşınma ----------
        [Test] public void The_emblem_and_chips_move_but_the_building_does_not()
        {
            Open();
            Branding.Set(Branding.Sample);
            var old = g.Venue;
            Assert.IsNull(g.Find<Moving>().Jump(2));
            Assert.AreNotSame(old, g.Venue);
            Assert.AreEqual((old.style.emblem, old.style.chips), (Now.emblem, Now.chips));
            Assert.AreEqual(("", 0, 0, 0, false, 0), (Now.sign, Now.light, Now.awning, Now.mat, Now.pots, Now.rope));
            Assert.AreEqual("Lucky Ace", old.Shown, "eski mekânın adı kalır");
        }

        // ---------- çizim ----------
        [Test] public void Every_emblem_is_convex_and_fits_its_box([NUnit.Framework.Range(1, 8)] int kind)
        {
            Assert.AreEqual(9, Emblem.Names.Length);
            var d = Emblem.Of(kind);
            Assert.IsNotEmpty(d.flats.Cast<object>().Concat(d.dots.Cast<object>()));
            foreach (var o in d.flats)
            {
                float turn = 0;
                for (int i = 0; i < o.Length; i++)
                {
                    Vector2 a = o[(i + 1) % o.Length] - o[i], b = o[(i + 2) % o.Length] - o[(i + 1) % o.Length];
                    float cross = a.x * b.y - a.y * b.x;
                    Assert.IsTrue(cross * turn >= -1e-6f, $"{Emblem.Name(kind)}: içbükey parça");
                    if (Mathf.Abs(cross) > 1e-6f) turn = cross;
                }
                foreach (var p in o) Assert.IsTrue(Mathf.Abs(p.x) <= 1.001f && Mathf.Abs(p.y) <= 1.001f, $"{Emblem.Name(kind)}: {p}");
            }
            foreach (var p in d.dots) Assert.IsTrue(Mathf.Abs(p.x) + p.z <= 1.001f && Mathf.Abs(p.y) + p.z <= 1.001f, $"{Emblem.Name(kind)}: {p}");
        }

        [Test] public void The_door_is_redrawn_when_the_look_changes([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            Hall();
            var plain = Door(world);
            int before = plain.vertexCount;
            Branding.Set(s => { s.sign = "ACE"; s.awning = 1; });
            Assert.Greater(Door(world).vertexCount, before, "tabela ve tente");
            Branding.Set(Branding.Reset);
            Assert.AreEqual(before, Door(world).vertexCount, "sade görünüş eskisiyle aynı");
        }

        [Test] public void The_doorstep_draws_only_what_was_chosen()
        {
            Open();
            var k = new MeshKit();
            Assert.IsFalse(Shapes.Doorstep(k, 0, 1, new HouseStyle()));
            Assert.IsTrue(k.Empty);
            int Draw(System.Action<HouseStyle> change, int look = 1) { var s = new HouseStyle(); change(s); var m = new MeshKit(); Assert.IsTrue(Shapes.Doorstep(m, 0, look, s)); return Points(m); }
            int rope = Draw(s => s.rope = 1), mat = Draw(s => s.mat = 1);
            Assert.Greater(rope, mat, "kahvehanede kordon yalnız istenince");
            Assert.Greater(Draw(s => { s.mat = 1; s.pots = true; }), mat);
            Assert.Greater(Draw(s => s.mat = 1, ClubVenue.Look), Draw(s => { s.mat = 1; s.rope = 2; }, ClubVenue.Look), "kulüpte kordon kaldırılabilir");
        }

        [Test] public void Chips_and_cards_carry_the_emblem()
        {
            Open();
            var table = Catalog.Get("blackjack").NewData();
            var plant = Catalog.Get("plant").NewData();
            string plainKey = Shapes.Local(table), plantKey = Shapes.Local(plant);
            int Points() => Catalog.Build(table).partMeshes.Sum(p => p.mesh.vertexCount);
            int before = Points();
            Branding.Set(s => { s.emblem = 1; s.chips = 2; });
            Assert.AreNotEqual(plainKey, Shapes.Local(table), "model önbelleği yenilenir");
            Assert.AreEqual(plantKey, Shapes.Local(plant), "fişsiz eşya aynı kalır");
            Assert.Greater(Points(), before);
        }

        [Test] public void Staff_with_a_vest_wear_the_badge()
        {
            Open();
            Hall();
            PersonBody Body(Role r) { var b = new GameObject("p").AddComponent<PersonBody>(); b.Init(Look.For(r)); return b; }
            var none = Body(Role.Dealer);
            Assert.IsNull(none.transform.Find("Rig/Hips/Torso/Badge"));
            Branding.Set(s => s.emblem = 5);
            var dealer = Body(Role.Dealer);
            var guest = Body(Role.Guest);
            Assert.IsNotNull(dealer.transform.Find("Rig/Hips/Torso/Badge"));
            Assert.IsNull(guest.transform.Find("Rig/Hips/Torso/Badge"));
            Branding.Set(s => s.emblem = 0);
            Branding.Badge(dealer);
            Assert.IsNull(dealer.transform.Find("Rig/Hips/Torso/Badge"), "amblem kaldırılınca rozet de gider");
            foreach (var b in new[] { none, dealer, guest }) Object.DestroyImmediate(b.gameObject);
        }

        // ---------- kapıdaki sıra ----------
        [Test] public void The_line_grows_with_reputation()
        {
            Assert.AreEqual(0, FrontQueue.Length(0));
            int last = 0;
            for (int rep = 0; rep <= 100; rep++) { int n = FrontQueue.Length(rep); Assert.GreaterOrEqual(n, last); last = n; }
            Assert.AreEqual(FrontQueue.Most, last);
        }

        [Test] public void The_line_stands_outside_only_at_night_and_leaves_the_dice_alone()
        {
            Open();
            Hall();
            g.Set(Stat.Reputation, 100, "test");
            Random.InitState(7);
            float next = Random.value;
            Random.InitState(7);
            var root = new GameObject("Around");
            var q = FrontQueue.Of(root, _ => { });
            Assert.AreEqual(next, Random.value, "süs oyunun zarlarını kaydırmaz");
            q.Tick(1);
            Assert.AreEqual(0, q.Count, "gündüz kimse yok");
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var staff = g.Find<Staff>();
            staff.Assign(staff.ForceHire(Role.Dealer), table.id);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            q.Tick(1);
            Assert.AreEqual(FrontQueue.Most, q.Count);
            foreach (Transform t in root.transform) Assert.Less(t.localPosition.x, -g.Venue.hall.room.w / 2 - .3f, "duvarın dışında");
            Object.DestroyImmediate(root);
        }

        // ---------- dükkân yüzü (#930) ----------
        void FixFront(int tier)
        {
            g.Venue.hall.works.AddRange(new[] { "Walls", "Floor", "Power", "Water", "Paint" });
            if (tier > 1) g.Venue.hall.works.Add(nameof(RoomKind.Front));
        }

        [Test] public void The_shop_front_comes_with_the_renewed_front_and_costs_nothing([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            g.Venue.hall.works.Clear();
            Hall();
            Assert.IsFalse(world.room.Front, "eski yüzde yok");
            float cash = g.Get(Stat.Cash), reputation = g.Get(Stat.Reputation);
            FixFront(tier);
            world.room.Build(world.data);
            var front = world.room.Front;
            Assert.IsTrue(front);
            Assert.AreEqual((tier, cash, reputation), (front.Tier, g.Get(Stat.Cash), g.Get(Stat.Reputation)));
            foreach (string part in new[] { "Canopy", "ShopWindow" })
            {
                var b = front.transform.Find(part).GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.Less(b.max.x, .12f, part + " salona taşmaz");
                Assert.Less(b.max.y, 2.6f, part + " alçak kalır");
                Assert.IsTrue(b.min.z > World.DoorWidth / 2 || b.max.z < -World.DoorWidth / 2, part + " kapının önünü kapatmaz");
            }
            Assert.Less(front.transform.Find("ShopWindow").GetComponent<MeshFilter>().sharedMesh.bounds.max.y, 1.6f);
        }

        [Test] public void The_line_stays_dry_under_the_canopy([Values(1, 2, 3)] int tier)
        {
            Open(tier);
            FixFront(tier);
            Hall();
            int covered = 0;
            for (int i = 0; i < FrontQueue.Most; i++)
            {
                var spot = FrontQueue.Spot(world.data, i);
                if (!world.room.Front.Covers(spot)) continue;
                covered++;
                Assert.Greater(spot.x, HallPlan.DoorX(world.data) - Shopfront.Deep(tier));
            }
            Assert.AreEqual(tier == 1 ? 4 : FrontQueue.Most, covered);
        }

        [Test] public void The_club_window_shows_the_poster_of_the_night()
        {
            Open(2);
            FixFront(2);
            Hall();
            var front = world.room.Front;
            Assert.AreEqual(Poster.None, front.Shown);
            g.Find<NightPoster>().Data.tonight = Poster.High;
            front.Step();
            Assert.AreEqual(Poster.High, front.Shown);
            Assert.AreEqual(1, front.GetComponentsInChildren<Transform>().Count(t => t.name == "WindowPoster"));
        }
    }
}
