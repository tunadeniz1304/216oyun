using System.Globalization;
using System.Linq;
using System.Threading;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #682: Mekâna göre zemin/duvar fiyatı, bütün mekâna boyama, malzeme etkisi, Style yıldızı, tıklanabilir plan ve tr-TR nokta.
    public class DecorStyleUiTests
    {
        World oldWorld, world;
        BuildController oldBuild, build;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            oldWorld = World.I;
            oldBuild = BuildController.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
        }

        [TearDown] public void Down()
        {
            Decorating.Stop();
            Game.Close();
            if (build) Object.DestroyImmediate(build.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld;
            BuildController.I = oldBuild;
        }

        void SetupVenue(int tier, int cash = 500000)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(682);
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.SkipNight();
            g.NextDay();
            g.Set(Stat.Cash, cash, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            g.Find<Shop>().Loaded();
            world.Changed += () => { if (Game.I == g) { g.Venue.hall = world.data; g.Find<Shop>().Settle(); } };
        }

        static ItemData Put(Game game, string type, float x = 0, float z = 0)
        {
            var d = Catalog.Get(type).NewData();
            d.id = game.Venue.hall.nextId++;
            d.x = x;
            d.z = z;
            game.Venue.hall.items.Add(d);
            return d;
        }

        // ---------- 1. Mekâna göre zemin/duvar fiyatı ----------
        [Test] public void Floor_and_wall_unit_prices_scale_across_venues()
        {
            Assert.AreEqual(new[] { 1f, 4f, 8f }, VenueNumbers.DecorScale);
            Assert.AreEqual(10, Decor.WallPriceAt(1));
            Assert.AreEqual(40, Decor.WallPriceAt(2));
            Assert.AreEqual(80, Decor.WallPriceAt(3));
            Assert.AreEqual(15, Decor.FloorPrice(5, 1));
            Assert.AreEqual(60, Decor.FloorPrice(5, 2));
            Assert.AreEqual(120, Decor.FloorPrice(5, 3));
        }

        // ---------- 2. Bütün mekâna boyama ve tek adımda geri alma ----------
        [Test] public void Whole_venue_floor_and_wall_paint_cover_all_owned_areas_and_undo_in_one_step()
        {
            SetupVenue(2, 500000);
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Paint)));
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Bar)));
            Assert.IsTrue(g.Find<Rooms>().OpenOldSlotHall());
            Assert.AreEqual(3, Decor.Areas(world.data).Count());

            int cashBeforeFloor = g.Cash;
            Decorating.PickFloor(5);
            int expectedFloor = Decor.Areas(world.data).Sum(a => Decorating.WholePrice(a.room));
            Assert.Greater(expectedFloor, 0);
            Assert.AreEqual(expectedFloor, Decorating.WholeVenuePrice());
            Assert.IsTrue(Decorating.BuyWholeVenue());
            Assert.AreEqual(cashBeforeFloor - expectedFloor, g.Cash);
            foreach (var (room, area) in Decor.Areas(world.data))
                foreach (var c in Decor.AllCells(area))
                    Assert.AreEqual(5, Decor.FloorAt(world.data, room, c.x, c.y), $"Oda {room}");
            Assert.AreEqual(0, Decorating.WholeVenuePrice(), "zaten hepsi mermer");

            world.Undo();
            Assert.AreEqual(cashBeforeFloor, g.Cash, "tek geri alma bütün zemini ve parayı geri verir");
            Assert.IsEmpty(world.data.tiles);

            int cashBeforeWalls = g.Cash;
            Decorating.PickColor(2);
            int expectedWalls = Decor.Areas(world.data).Sum(a => Decorating.WholePrice(a.room));
            Assert.Greater(expectedWalls, 0);
            Assert.AreEqual(expectedWalls, Decorating.WholeVenuePrice());
            Assert.IsTrue(Decorating.BuyWholeVenue());
            Assert.AreEqual(cashBeforeWalls - expectedWalls, g.Cash);
            Assert.AreEqual(0, Decorating.WholeVenuePrice());

            world.Undo();
            Assert.AreEqual(cashBeforeWalls, g.Cash, "tek geri alma bütün duvar boyasını ve parayı geri verir");
            Assert.IsEmpty(world.data.paints);
        }

        // ---------- 3. Malzeme etkileri ve hijyen ----------
        [Test] public void Floor_and_wall_materials_scale_stats_with_coverage_and_washable_tiles_reduce_litter()
        {
            SetupVenue(1, 100000);
            float baseAppeal = g.Value(Mod.Appeal), baseComfort = g.Value(Mod.Comfort), basePrivacy = g.Value(Mod.Privacy);
            var litter = (LitterEvent)g.Find<Events>().Find("1.5");
            float baseLitter = litter.Chance;
            Assert.AreEqual(1f, g.Value(Decor.LitterTimes), 1e-4f);

            // Tamamı mermer (Appeal +3, Comfort +1, -15% litter)
            Decor.SetAllFloors(g.Venue.hall, 5, true, 1);
            Assert.AreEqual(baseAppeal + 3f, g.Value(Mod.Appeal), .11f);
            Assert.AreEqual(baseComfort + 1f, g.Value(Mod.Comfort), .11f);
            Assert.Less(litter.Chance, baseLitter);

            // Yalnız yarısı mermer -> yaklaşık yarı katkı
            g.Venue.hall.tiles.Clear();
            var hallArea = HallPlan.Hall(g.Venue.hall);
            var cells = Decor.AllCells(hallArea).ToList();
            Decor.SetFloor(g.Venue.hall, "", cells.Take(cells.Count / 2), 5, true, 1);
            Assert.That(g.Value(Mod.Appeal) - baseAppeal, Is.InRange(1.2f, 1.8f));

            // Yıkanabilir karo (index 6) çöp şansını daha çok düşürür
            g.Venue.hall.tiles.Clear();
            Decor.SetAllFloors(g.Venue.hall, 6, true, 1);
            Assert.AreEqual(.75f, g.Value(Decor.LitterTimes), .02f);
            Assert.AreEqual(baseLitter * .75f, litter.Chance, 1e-4f);

            // Koyu duvar boyası (Navy, index 1) Privacy +2 verir
            var spots = Decor.Walls(g.Venue.hall);
            Decor.SetWalls(g.Venue.hall, spots, 1, true, 1);
            Assert.AreEqual(basePrivacy + 2f, g.Value(Mod.Privacy), .11f);

            // Bütün zemin ve duvar yazıları İngilizce ve kısa
            for (int i = 0; i < Mats.FloorNames.Length; i++)
            {
                Assert.IsFalse(LangCheck.IsTurkish(Decor.FloorEffectText(i)), Decor.FloorEffectText(i));
                Assert.IsFalse(LangCheck.IsTurkish(Decor.FloorDetail(i)), Decor.FloorDetail(i));
            }
            for (int i = 0; i < Palette.RoomWalls.Length; i++)
            {
                Assert.IsFalse(LangCheck.IsTurkish(Decor.WallName(i)), Decor.WallName(i));
                Assert.IsFalse(LangCheck.IsTurkish(Decor.WallEffectText(i)), Decor.WallEffectText(i));
                Assert.IsFalse(LangCheck.IsTurkish(Decor.WallDetail(i)), Decor.WallDetail(i));
            }
        }

        // ---------- 4. Style yıldızı: çeşitlilik > tekrar, balina / ünlü / gazeteci sıklığı ----------
        [Test] public void Style_stars_reward_variety_over_duplicates_and_boost_special_visits()
        {
            SetupVenue(3, 500000);
            g.Venue.hall.items.Clear();
            g.Set(Stat.Trust, 60, "test");

            var whales = g.Find<Whales>();
            var star = (CardEvent)g.Find<Events>().Find("6.5");
            var reporter = (CardEvent)g.Find<Events>().Find("9.2");

            Assert.AreEqual(0, VenueStats.StyleStars(g));
            Assert.AreEqual(1f, VenueStats.StyleFactor(g), 1e-4f);
            float baseWhale = whales.Chance, baseStar = star.Weight, baseReporter = reporter.Weight;

            // Aynı süsten 8 kopya: azalan getiri yüzünden 2 farklı süse bile zor yetişir
            for (int i = 0; i < 8; i++) Put(g, "plant", -5 + i, 0);
            float spamScore = VenueStats.StyleScore(g);
            int spamStars = VenueStats.StyleStars(g);

            // 8 farklı süs: çok daha yüksek Style puanı ve yıldızı
            g.Venue.hall.items.Clear();
            string[] diverse = { "plant", "painting", "rug", "mirror", "clock", "poster", "lamp", "chandelier" };
            for (int i = 0; i < diverse.Length; i++) Put(g, diverse[i], -5 + i, 0);
            float diverseScore = VenueStats.StyleScore(g);
            int diverseStars = VenueStats.StyleStars(g);

            Assert.Greater(diverseScore, spamScore * 3f);
            Assert.Greater(diverseStars, spamStars);
            Assert.GreaterOrEqual(diverseStars, 3);
            Assert.Greater(VenueStats.StyleFactor(g), 1f);
            Assert.Greater(whales.Chance, baseWhale);
            Assert.Greater(star.Weight, baseStar);
            Assert.Greater(reporter.Weight, baseReporter);
        }

        // ---------- 5. Rooms tıklanabilir plan ve Venue rozetleri ----------
        [Test] public void Plan_hit_finds_owned_rooms_and_venue_values_have_icons_and_badges()
        {
            SetupVenue(2, 500000);
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Bar)));
            Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(RoomKind.Vip)));

            var box = new Rect(0, 0, 440, 390);
            var h = HallPlan.Hall(g.Venue.hall);
            const float road = 1.6f, pad = .35f;
            float bottom = h.yMin - HallPlan.Wall - HallPlan.Depth;
            float s = Mathf.Min(box.width / (h.width + road + pad * 2), box.height / (h.yMax - bottom + pad * 2));
            float x0 = (box.width - (h.width + road + pad * 2) * s) / 2 + (road + pad) * s;
            float y0 = (box.height - (h.yMax - bottom + pad * 2) * s) / 2 + pad * s;
            Vector2 ToLocal(Vector2 worldPos) => new(x0 + (worldPos.x - h.xMin) * s, y0 + (h.yMax - worldPos.y) * s);

            var barArea = Rooms.Area(RoomKind.Bar).Value;
            var vipArea = Rooms.Area(RoomKind.Vip).Value;
            Assert.AreEqual(RoomKind.Bar, Rooms.PlanHit(g.Venue.hall, Rooms.OnSale, box, ToLocal(barArea.center)));
            Assert.AreEqual(RoomKind.Vip, Rooms.PlanHit(g.Venue.hall, Rooms.OnSale, box, ToLocal(vipArea.center)));
            Assert.AreEqual(RoomKind.Front, Rooms.PlanHit(g.Venue.hall, Rooms.OnSale, box, ToLocal(new Vector2(h.xMin - .35f, 0))));
            Assert.IsNull(Rooms.PlanHit(g.Venue.hall, Rooms.OnSale, box, ToLocal(h.center)));

            Assert.AreEqual(5, VenueStats.Five.Length);
            foreach (var v in VenueStats.Five) Assert.IsFalse(string.IsNullOrEmpty(v.badge), v.name);
        }

        // ---------- 6. tr-TR kültüründe tüm ondalık sayılar noktalı ----------
        [Test] public void Turkish_locale_uses_dots_for_all_room_measurements_and_dev_decimals()
        {
            var prev = Thread.CurrentThread.CurrentCulture;
            var prevUi = Thread.CurrentThread.CurrentUICulture;
            try
            {
                var tr = CultureInfo.GetCultureInfo("tr-TR");
                Thread.CurrentThread.CurrentCulture = tr;
                Thread.CurrentThread.CurrentUICulture = tr;

                SetupVenue(3, 500000);
                string free = Rooms.FreeSpaceText(g.Venue.hall);
                StringAssert.DoesNotContain(",", free);
                StringAssert.Contains(".", free);
                Assert.AreEqual("27.0 of 27.0 m", free);

                string width = Rooms.WidthText(2.4f);
                StringAssert.DoesNotContain(",", width);
                Assert.AreEqual("2.4 m", width);

                string scale = $"x{Lang.Dec(RoomDefs.PriceScale[1], "0.#")}";
                Assert.AreEqual("x2.5", scale);
                StringAssert.DoesNotContain(",", scale);

                string frame = $"{Lang.Dec(16.7f, "0.0")} ms";
                Assert.AreEqual("16.7 ms", frame);
                StringAssert.DoesNotContain(",", frame);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = prev;
                Thread.CurrentThread.CurrentUICulture = prevUi;
            }
        }

        // ---------- 4. Oda ve dekor etkisinin UI görünürlüğü (#1286) ----------
        [Test] public void Room_behavior_tags_show_comfort_stay_mood_and_bets()
        {
            var toilet = Rooms.BehaviorTags(RoomKind.Toilet, 2, false).Select(t => t.text).ToList();
            CollectionAssert.Contains(toilet, "Comfort +8");
            CollectionAssert.Contains(toilet, "Mood +");

            var vip = Rooms.BehaviorTags(RoomKind.Vip, 2, false).Select(t => t.text).ToList();
            CollectionAssert.Contains(vip, "Big VIP bets");
            CollectionAssert.Contains(vip, "VIP guests");

            var terrace = Rooms.BehaviorTags(RoomKind.Terrace, 2, false).Select(t => t.text).ToList();
            CollectionAssert.Contains(terrace, $"Mood +{TerraceNumbers.Mood:0}");
            CollectionAssert.Contains(terrace, $"Stay +{TerraceNumbers.Stay:0}s");

            var kitchen = Rooms.BehaviorTags(RoomKind.Kitchen, 3, false).Select(t => t.text).ToList();
            CollectionAssert.Contains(kitchen, $"Food: stay +{KitchenNumbers.Stay:0}s");

            var front = Rooms.BehaviorTags(RoomKind.Front, 1, false).Select(t => t.text).ToList();
            CollectionAssert.Contains(front, "Bank limit +25%");
        }

        [Test] public void Samovar_and_camera_lines_match_actual_behavior()
        {
            SetupVenue(2, 500000);
            var samovar = Catalog.Get("samovar").NewData();
            Assert.AreEqual("Mood +2", ItemShop.BehaviorLine(samovar));

            var cam = Catalog.Get("camera").NewData();
            cam.id = 0;
            Assert.AreEqual($"Protects only what it sees. Press {Keymap.Hint(KeyAct.RotateRight)} to turn it.", Zones.Note(g, cam));
        }

        [Test] public void Decor_and_zone_lines_show_exact_mood_and_stay_effects()
        {
            SetupVenue(2, 500000);
            var sofa = Catalog.Get("sofa").NewData();
            Assert.AreEqual("Mood +3, Stay +10%", ItemShop.BehaviorLine(sofa));
            StringAssert.Contains("Mood +3, Stay +10%", Zones.Note(g, sofa));

            var aircon = Catalog.Get("aircon").NewData();
            StringAssert.Contains("Mood +4", ItemShop.BehaviorLine(aircon));
            StringAssert.Contains("Mood +4", Zones.Note(g, aircon));

            var painting = Catalog.Get("painting").NewData();
            StringAssert.Contains("Mood +", ItemShop.BehaviorLine(painting));
            StringAssert.Contains("Mood +", Zones.Note(g, painting));

            var placedSofa = Put(g, "sofa", 0, 0);
            var placedTable = Put(g, "hilo", 0.5f, 0.5f);
            string tableNote = Zones.Note(g, placedTable);
            StringAssert.Contains("Mood +3, Stay +10%", tableNote);
            StringAssert.Contains("Mood +3, Stay +10%", Zones.Note(g, placedSofa));
        }
    }
}
