using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// #598: Apply to all görsel türleri, son oyun masası silme koruması, toplu tamir ve bakım fonu maliyeti.
    public class ApplyAllAndWearTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        BuildController oldBuild, build;
        Game g;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd, oldBuild) = (World.I, Crowd.I, BuildController.I);
            ItemNames.Register();
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            build = BuildController.I = new GameObject("TestBuild").AddComponent<BuildController>();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            foreach (var o in new Component[] { build, crowd, world }) if (o) Object.DestroyImmediate(o.gameObject);
            (World.I, Crowd.I, BuildController.I) = (oldWorld, oldCrowd, oldBuild);
        }

        void SetupHall(int tier, string[] types, params GameSystem[] more)
        {
            LogAssert.ignoreFailingMessages = true; // EditMode'da Destroy hata yazar: değişen eşyanın eski şekli
            var all = new GameSystem[] { new ItemShop(), new Shop(), new TableWarnings(), new Wear(), new Renovation(), new Staff() }.Concat(more).ToArray();
            g = Game.Open(all);
            g.NewGame();
            var l = new LayoutData();
            foreach (var t in types)
            {
                var d = Catalog.Get(t).NewData();
                d.id = l.nextId++;
                if (Catalog.Get(t).wall) (d.host, d.u) = (-1, d.id * 3 - 7.5f);
                else (d.x, d.z) = (d.id * 3 - 8, 0);
                l.items.Add(d);
            }
            g.MoveIn(new VenueData { tier = tier, name = "Club", hall = l }, 0);
            g.Set(Stat.Cash, 5000, "test");
            world.Apply(g.Venue.hall, false);
            world.ClearUndo();
            g.Venue.hall = world.data;
            world.Changed += () => { if (Game.I == g) g.Venue.hall = world.data; };
        }

        ItemData It(int id) => world.data.items.Find(i => i.id == id);
        void Pick(int id) => build.Select(world.items[id]);

        // ---------- 1. Apply to all görsel tür ve oturma ----------
        [TestCase("plant", 1)]
        [TestCase("plant", 2)]
        [TestCase("crate", 1)]
        [TestCase("crate", 2)]
        [TestCase("roulette", 1)]
        [TestCase("blackjack", 1)]
        [TestCase("poker", 1)]
        [TestCase("hilo", 1)]
        [TestCase("fortune", 1)]
        [TestCase("round", 1)]
        public void Visual_type_and_table_seating_copy_even_when_only_variant_differs(string type, int variant)
        {
            SetupHall(2, new[] { type, type });
            int old = It(2).variant;
            Pick(1);
            Assert.IsEmpty(build.Twins(), "başlangıçta ikisi de aynı");

            build.Edit(d => d.variant = variant, "var");
            Assert.AreEqual(variant, It(1).variant);
            Assert.IsTrue(build.HasTwins);
            Assert.AreEqual(1, build.Twins().Count, "yalnız Tür/Oturma değişince düğme açılmalı");
            Assert.AreEqual(1, build.ApplyToAll());
            Assert.AreEqual(variant, It(2).variant);
            Assert.IsEmpty(build.Twins());

            world.Undo();
            Assert.AreEqual((variant, old), (It(1).variant, It(2).variant), "tek geri alma adımı");
        }

        [TestCase("wc", 1)]
        [TestCase("camera", 2)]
        public void Wc_and_camera_variants_stay_excluded_from_apply_to_all(string type, int variant)
        {
            SetupHall(2, new[] { type, type });
            int old = It(2).variant;
            Pick(1);
            build.Edit(d => d.variant = variant, "var");
            Assert.IsEmpty(build.Twins(), "yalnız wc/kamera varyantı değişince Apply to all boş kalmalı");
            Assert.AreEqual(0, build.ApplyToAll());
            Assert.AreEqual(old, It(2).variant);
        }

        // ---------- 2. Son çalışan oyun masası silme koruması ----------
        [Test] public void Last_working_game_cannot_be_deleted_and_explains_why()
        {
            SetupHall(1, new[] { "hilo", "sofa" });
            Assert.AreEqual(TableWarnings.LastGame, TableWarnings.WhyNotDelete(It(1), world.data));
            Assert.IsNull(TableWarnings.WhyNotDelete(It(2), world.data), "oyun olmayan eşya silinebilir");

            Pick(1);
            build.Delete();
            Assert.IsNotNull(It(1), "son çalışan oyun Delete ile silinemez");
            Assert.AreEqual(2, world.data.items.Count);

            Pick(2);
            build.Delete(); build.Delete();
            Assert.IsNull(It(2), "kanepe silinebilir");
            Assert.AreEqual(1, world.data.items.Count);
        }

        [Test] public void Deleting_one_of_two_working_games_succeeds_then_the_last_is_protected()
        {
            SetupHall(1, new[] { "hilo", "barbut" });
            Assert.IsNull(TableWarnings.WhyNotDelete(It(1), world.data));
            Assert.IsNull(TableWarnings.WhyNotDelete(It(2), world.data));

            Pick(1);
            build.Delete(); build.Delete();
            Assert.IsNull(It(1));
            Assert.AreEqual(1, world.data.items.Count);

            Assert.AreEqual(TableWarnings.LastGame, TableWarnings.WhyNotDelete(It(2), world.data));
            Pick(2);
            build.Delete(); build.Delete();
            Assert.IsNotNull(It(2), "kalan son oyun silinemez");
        }

        [Test] public void Broken_machine_does_not_count_as_backup_for_the_last_working_game()
        {
            SetupHall(2, new[] { "hilo", "slot" });
            It(2).broken = true;
            Assert.AreEqual(TableWarnings.LastGame, TableWarnings.WhyNotDelete(It(1), world.data), "bozuk makine yedek sayılmaz");
            Assert.IsNull(TableWarnings.WhyNotDelete(It(2), world.data), "bozuk makinenin kendisi silinebilir");

            Pick(1);
            build.Delete(); build.Delete();
            Assert.IsNotNull(It(1));

            Pick(2);
            build.Delete(); build.Delete();
            Assert.IsNull(It(2));
        }

        [Test] public void Old_modes_still_delete_the_last_game_table()
        {
            Game.Close();
            var l = new LayoutData();
            var d = Catalog.Get("hilo").NewData(); d.id = l.nextId++; l.items.Add(d);
            world.Apply(l, false);
            Assert.IsFalse(GameMode.HouseEdge);
            Assert.IsNull(TableWarnings.WhyNotDelete(It(1), world.data));
            Pick(1);
            build.Delete();
            Assert.IsEmpty(world.data.items);
        }

        // ---------- 3. Toplu tamir (Repair all) ----------
        [Test] public void Repair_all_confirms_with_two_clicks_repairs_broken_and_worn_and_preserves_undo()
        {
            SetupHall(2, new[] { "aircon", "jukebox", "slot", "sofa" });
            var wear = g.Find<Wear>();
            var aircon = It(1); var jukebox = It(2); var slot = It(3);
            // önce geri alınabilir bir taşıma yap
            var moved = It(4).Clone(); moved.z = 2; world.Replace(moved);
            Assert.IsTrue(world.CanUndo);

            aircon.broken = true; // $140
            jukebox.wear = 50;    // $80
            slot.wear = 0;        // yeni, tamir gerekmez

            var list = wear.Repairable();
            Assert.AreEqual(2, list.Count);
            int expected = Wear.RepairPrice(aircon) + Wear.RepairPrice(jukebox);
            Assert.AreEqual(expected, wear.RepairAllPrice());
            Assert.IsNull(wear.WhyNotRepairAll());

            int cash = g.Cash;
            Assert.AreEqual(0, wear.PressAll(), "ilk tık yalnız sorar");
            Assert.IsTrue(wear.AskedAll);
            Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(Wear.IsBroken(aircon));

            Assert.AreEqual(2, wear.PressAll(), "ikinci tık hepsini tamir eder");
            Assert.IsFalse(wear.AskedAll);
            Assert.AreEqual(cash - expected, g.Cash);
            Assert.IsFalse(Wear.IsBroken(aircon));
            Assert.AreEqual(100, Wear.Durability(aircon));
            Assert.AreEqual(100, Wear.Durability(jukebox));
            Assert.IsEmpty(wear.Repairable());
            Assert.AreEqual(-expected, g.Core.today.lines.Single(l => l.why == "Repairs").amount);

            // önceki hamle geri alınabilir ama parası ödenen toplu tamir bozulmaz
            Assert.IsTrue(world.CanUndo);
            world.Undo();
            Assert.AreEqual(0, It(4).z, "önceki taşıma geri alındı");
            Assert.IsFalse(Wear.IsBroken(It(1)), "tamir geri alınmadı");
            Assert.AreEqual(100, Wear.Durability(It(2)), "tamir geri alınmadı");
        }

        [Test] public void Repair_all_reasks_when_total_changes_and_blocks_when_short_or_night()
        {
            SetupHall(2, new[] { "aircon", "jukebox" });
            var wear = g.Find<Wear>();
            It(1).broken = true;
            Assert.AreEqual(0, wear.PressAll());
            Assert.IsTrue(wear.AskedAll);

            It(2).wear = 40; // toplam bedel ve sayı değişti
            Assert.IsFalse(wear.AskedAll, "bedel değişince onay sıfırlanmalı");

            int total = wear.RepairAllPrice();
            g.Set(Stat.Cash, total - 1, "test");
            Assert.AreEqual("$1 short", wear.WhyNotRepairAll());
            Assert.AreEqual(0, wear.PressAll());
            Assert.IsFalse(wear.AskedAll);

            g.Set(Stat.Cash, total + 100, "test");
            g.OpenNight();
            Assert.AreEqual("Only by day", wear.WhyNotRepairAll());
            Assert.AreEqual(0, wear.RepairAll());
        }

        [Test] public void Repair_bar_ui_shows_total_confirms_and_stays_with_settled_technician()
        {
            SetupHall(2, new[] { "aircon", "jukebox" });
            var wear = g.Find<Wear>();
            var staff = g.Find<Staff>();
            It(1).broken = true;
            It(2).wear = 50;
            int price = wear.RepairAllPrice();

            var bar = new VisualElement();
            wear.RepairBar(bar);
            Assert.AreEqual(DisplayStyle.Flex, bar.style.display.value);
            var btn = bar.Q(className: "wear-repair-all");
            Assert.IsNotNull(btn);
            Assert.AreEqual($"Repair all ({Lang.Money(price)})", btn.Q<Label>().text);
            Assert.IsFalse(btn.ClassListContains("ask"));

            // ilk tık: onay ister
            ((Action)btn.userData)();
            btn = bar.Q(className: "wear-repair-all");
            Assert.AreEqual($"Pay {Lang.Money(price)}?", btn.Q<Label>().text);
            Assert.IsTrue(btn.ClassListContains("ask"));

            // ikinci tık: tamir eder ve çubuk gizlenir
            ((Action)btn.userData)();
            Assert.AreEqual(DisplayStyle.None, bar.style.display.value);
            Assert.IsEmpty(wear.Repairable());

            // bugün yeni alınan (yerleşmemiş) teknisyen varken bozuklar da çubukta; yerleşince yalnız yıpranmışlar kalır (#680)
            var tech = staff.ForceHire(Role.Technician);
            It(1).broken = true;
            It(2).wear = 40;
            wear.RepairBar(bar);
            Assert.AreEqual(DisplayStyle.Flex, bar.style.display.value, "yeni alınan teknisyen henüz yerleşmediği için çubuk açık");

            tech.hired = g.Night - 1;
            wear.RepairBar(bar);
            Assert.AreEqual(DisplayStyle.Flex, bar.style.display.value, "yıpranmış eşya varken çubuk teknisyenle de durur");
            Assert.AreEqual("1 worn item", bar.Q<Label>(className: "wear-repair-info").text, "bozuğu teknisyen onarır");
            int before = g.Cash; price = Wear.RepairPrice(It(2));
            for (int i = 0; i < 2; i++) ((Action)bar.Q(className: "wear-repair-all").userData)();
            Assert.AreEqual(before - price, g.Cash, "yalnız yıpranmışın bedeli ödendi");
            Assert.AreEqual(100, Wear.Durability(It(2)));
            Assert.IsTrue(Wear.IsBroken(It(1)), "bozuk teknisyene kalır");
            Assert.AreEqual(DisplayStyle.None, bar.style.display.value, "yalnız bozuk kaldı, çubuk gizli");
        }

        // ---------- 4. Bakım fonu maliyeti ----------
        [Test] public void Maintenance_fund_cost_per_prevented_point_is_below_single_repair_rate()
        {
            float repairPerPoint = WearNumbers.RepairShare / 100f; // 0.0020
            for (int i = 1; i < WearNumbers.Fund.Length; i++)
            {
                var f = WearNumbers.Fund[i];
                int savedPoints = WearNumbers.PerNight - f.wear;
                Assert.Greater(savedPoints, 0, f.name);
                float fundPerPoint = f.share / savedPoints;
                Assert.Less(fundPerPoint, repairPerPoint, $"{f.name}: fon puan başına ({fundPerPoint:P3}) tekil tamirden ({repairPerPoint:P3}) ucuz olmalı");
            }
        }

        /// Dolu bir salonda on gecenin fonu ve sonundaki toplu tamir: Basic en ucuzu, Full biraz pahalısı, fonsuz en pahalısı (#638).
        [TestCase(1, "aircon", "neon", "jukebox")]
        [TestCase(2, "slot", "slot", "roulette", "aircon")]
        [TestCase(3, "roulette", "roulette", "slot", "rocket", "aircon")]
        public void Basic_is_the_cheapest_fund_and_full_still_beats_none(int tier, params string[] types)
        {
            int TotalOverTenNights(int level)
            {
                SetupHall(tier, types);
                var wear = g.Find<Wear>();
                wear.SetFund(level);
                int fundPaid = 0;
                for (int n = 0; n < 10; n++)
                {
                    fundPaid += wear.FundTonight;
                    g.SkipNight();
                    g.NextDay();
                }
                return fundPaid + wear.RepairAllPrice();
            }

            int none = TotalOverTenNights(0), basic = TotalOverTenNights(1), full = TotalOverTenNights(2);
            Assert.Less(basic, full, $"Basic ({basic}) Full'dan ({full}) ucuz olmalı");
            Assert.Less(full, none, $"Full ({full}) fonsuzdan ({none}) ucuz olmalı");
            Assert.Less(WearNumbers.Fund[2].times, WearNumbers.Fund[1].times, "Full daha çok korur");
        }
    }
}
