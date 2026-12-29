using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #547: Üç mekânda oda fiyatları/kiraları, personel bedelleri ve sabit olay cezalarının gecelik kârla orantılı büyümesi.
    public class VenueScalingTests
    {
        /// #547/#652 ölçümlerinin kârı; bu turda dokunulmayan dış tablolar hâlâ bu eski tabloya göre sınanıyor.
        static readonly float[] NightlyProfit = { 559f, 2788f, 10996f };
        /// docs/DENGE.md #1010 dengeli bot gecelik kârı (1., 2. ve 3. mekân). #1162'nin ölçeği bu.
        static readonly float[] MeasuredProfit = { 850f, 4122f, 18918f };

        World oldWorld;
        Crowd oldCrowd;

        [SetUp]
        public void Up()
        {
            oldWorld = World.I;
            oldCrowd = Crowd.I;
            World.I = null;
            Crowd.I = null;
        }

        [TearDown]
        public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            World.I = oldWorld;
            Crowd.I = oldCrowd;
        }

        static Game Venue(int tier, int cash = 100000, params GameSystem[] more)
        {
            var g = Make.Map(more);
            g.Core.seed = 547;
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Set(Stat.Cash, cash, "test");
            return g;
        }

        // ---------- odalar ----------
        [Test]
        public void Rooms_scale_price_and_rent_across_venues()
        {
            var bar = RoomDefs.Of(RoomKind.Bar);
            var toilet = RoomDefs.Of(RoomKind.Toilet);
            var vip = RoomDefs.Of(RoomKind.Vip);
            var stage = RoomDefs.Of(RoomKind.Stage);

            Assert.AreEqual((1200, 40), (RoomDefs.PriceAt(bar, 1), RoomDefs.RentAt(bar, 1)));
            Assert.AreEqual((600, 15), (RoomDefs.PriceAt(toilet, 1), RoomDefs.RentAt(toilet, 1)));
            Assert.AreEqual((500, 10), (RoomDefs.FrontOf(1).price, RoomDefs.FrontOf(1).rent));

            Assert.AreEqual((3000, 120), (RoomDefs.PriceAt(bar, 2), RoomDefs.RentAt(bar, 2)));
            Assert.AreEqual((1500, 45), (RoomDefs.PriceAt(toilet, 2), RoomDefs.RentAt(toilet, 2)));
            Assert.AreEqual((2500, 60), (RoomDefs.FrontOf(2).price, RoomDefs.FrontOf(2).rent));
            Assert.AreEqual((6000, 200), (RoomDefs.PriceAt(vip, 2), RoomDefs.RentAt(vip, 2)));

            Assert.AreEqual((7200, 320), (RoomDefs.PriceAt(bar, 3), RoomDefs.RentAt(bar, 3)));
            Assert.AreEqual((3600, 120), (RoomDefs.PriceAt(toilet, 3), RoomDefs.RentAt(toilet, 3)));
            Assert.AreEqual((9000, 200), (RoomDefs.FrontOf(3).price, RoomDefs.FrontOf(3).rent));
            Assert.AreEqual((15000, 600), (RoomDefs.PriceAt(vip, 3), RoomDefs.RentAt(vip, 3)));
            Assert.AreEqual((9500, 350), (RoomDefs.PriceAt(stage, 3), RoomDefs.RentAt(stage, 3)));

            // Bedel üst sınırı sayım odasıyla 7,5 geceden 8,5 geceye (#1004), yükleme kapısı ve terasla 9 geceye çıktı (#1007, #1006): odaların hepsi birden zaten sığmaz
            // Toplam oda kirası / gecelik kâr her mekânda %11-%25 arasında; üst sınır mutfak (#1005), yükleme kapısı (#1007) ve terasla (#1006) %22'den çıktı, odaların hepsi birden zaten sığmaz (1. mekânın kârı arttı, kirası aynı: #652)
            for (int tier = 1; tier <= 3; tier++)
            {
                var g = Venue(tier);
                int totalPrice = 0, totalRent = 0;
                foreach (var r in Rooms.OnSale)
                {
                    totalPrice += Rooms.PriceOf(r, 0, tier);
                    totalRent += Rooms.RentOf(r, 0, tier);
                }
                float rentRatio = totalRent / NightlyProfit[tier - 1];
                float priceNights = totalPrice / NightlyProfit[tier - 1];
                TestContext.Out.WriteLine($"Rooms T{tier}: price=${totalPrice} ({priceNights:0.0} nights), rent=${totalRent} ({rentRatio * 100:0.0}%)");
                Assert.That(rentRatio, Is.InRange(.11f, .25f), $"T{tier} oda kirası / kâr");
                Assert.That(priceNights, Is.InRange(4f, 9f), $"T{tier} toplam oda bedeli / kâr");
                Game.Close();
            }

            // Küçük ve büyük boylar 3. mekânda da ölçekli tabandan hesaplanır
            var g3 = Venue(3, 200000, new Rooms());
            var sizes = Rooms.Sizes(RoomKind.Vip);
            Assert.AreEqual(2, sizes.Length);
            Assert.Less(Rooms.PriceOf(vip, sizes[0], 3), Rooms.PriceOf(vip, 0, 3));
            Assert.Greater(Rooms.PriceOf(vip, sizes[1], 3), Rooms.PriceOf(vip, 0, 3));
            Assert.Less(Rooms.RentOf(vip, sizes[0], 3), Rooms.RentOf(vip, 0, 3));
            Assert.Greater(Rooms.RentOf(vip, sizes[1], 3), Rooms.RentOf(vip, 0, 3));
            Game.Close();
        }

        [Test]
        public void Old_venue_keeps_the_room_rent_of_its_own_tier()
        {
            var old = new OldVenues();
            var staff = new Staff();
            var rooms = new Rooms();
            var g = Venue(2, 100000, old, staff, rooms, new Building());
            Assert.IsTrue(rooms.Buy(Rooms.Def(RoomKind.Bar)));
            Assert.AreEqual(120, Rooms.Rent);

            g.SkipNight();
            g.NextDay();
            old.Chosen = new Worker { id = 901, name = "Ada", role = Role.Manager.ToString(), skill = 3, loyalty = 3, wage = StaffTuning.Wage(Role.Manager, 3, 2) };
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(3).Make(), 0));

            var club = Moving.PastOf(2);
            Assert.IsNotNull(club);
            // Eski kulübün bar kirası 2. mekândaki 120 olmalı (3. mekândaki 320 değil)
            Assert.AreEqual(CostNumbers.Rent[1] + 120, old.CostOf(club, null));
        }

        // ---------- personel ----------
        [Test]
        public void Staff_wages_fees_and_ads_scale_with_venue()
        {
            Assert.AreEqual(90, StaffTuning.Wage(Role.Guard, 5, 1));
            Assert.AreEqual(270, StaffTuning.Wage(Role.Guard, 5, 2));
            Assert.AreEqual(540, StaffTuning.Wage(Role.Guard, 5, 3));

            // #1162: masa ve bar rolleri eski ölçekte kalır (gelirleri o kadar büyümez); öteki roller güncel kâra göre.
            Assert.AreEqual(80, StaffTuning.Wage(Role.Dealer, 5, 1));
            Assert.AreEqual(160, StaffTuning.Wage(Role.Dealer, 5, 2));
            Assert.AreEqual(320, StaffTuning.Wage(Role.Dealer, 5, 3));
            Assert.AreEqual(60, StaffTuning.Wage(Role.Bartender, 5, 1));
            Assert.AreEqual(120, StaffTuning.Wage(Role.Bartender, 5, 2));
            Assert.AreEqual(240, StaffTuning.Wage(Role.Bartender, 5, 3));

            float fullGuardsCasino = StaffTuning.Wage(Role.Guard, 5, 3) * StaffTuning.Max(Role.Guard) / MeasuredProfit[2];
            TestContext.Out.WriteLine($"Max Guards in Casino: {fullGuardsCasino * 100:0.0}%");
            Assert.GreaterOrEqual(fullGuardsCasino, .1f, "dolu fedai kadrosu (#593: 4 kişi) kumarhanede kârın yanında erimemeli");

            int acc2 = StaffTuning.Wage(Role.Accountant, 5, 2);
            int acc3 = StaffTuning.Wage(Role.Accountant, 5, 3);
            Assert.Greater(acc3, acc2);
            Assert.GreaterOrEqual(acc3 / MeasuredProfit[2], .03f, "muhasebeci kumarhanede anlamlı olmalı");

            Assert.AreEqual(20, StaffTuning.RefreshPriceOf(1));
            Assert.AreEqual(100, StaffTuning.RefreshPriceOf(2));
            Assert.AreEqual(400, StaffTuning.RefreshPriceOf(3));

            Assert.Less(StaffTuning.HireFee(Role.Guard, 3, 1), StaffTuning.HireFee(Role.Guard, 3, 2));
            Assert.Less(StaffTuning.HireFee(Role.Guard, 3, 2), StaffTuning.HireFee(Role.Guard, 3, 3));
            Assert.Less(StaffTuning.TrainPrice(Role.Guard, 2, 1), StaffTuning.TrainPrice(Role.Guard, 2, 2));
            Assert.Less(StaffTuning.TrainPrice(Role.Guard, 2, 2), StaffTuning.TrainPrice(Role.Guard, 2, 3));

            // Refresh her mekânda kendi bedelini keser
            for (int tier = 1; tier <= 3; tier++)
            {
                var staff = new Staff();
                var g = Venue(tier, 5000, staff);
                int before = g.Cash;
                Assert.IsTrue(staff.Refresh(Role.Dealer));
                Assert.AreEqual(before - StaffTuning.RefreshPriceOf(tier), g.Cash, $"T{tier} Refresh");
                Game.Close();
            }
        }

        [Test]
        public void Moving_updates_coming_staff_wages_and_leaves_staying_staff_unchanged()
        {
            var staff = new Staff();
            var g = Venue(1, 50000, staff);
            var coming = staff.ForceHire(Role.Guard);
            var staying = staff.ForceHire(Role.Technician);
            int stayBefore = staying.wage;
            Assert.AreEqual(StaffTuning.Wage(Role.Guard, coming.skill, 1), coming.wage);

            staff.Bring(new[] { coming });
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));

            Assert.AreEqual(StaffTuning.Wage(Role.Guard, coming.skill, 2), coming.wage, "gelen çalışanın maaşı yeni mekâna göre güncellenir");
            Assert.AreEqual(stayBefore, staying.wage, "eski mekânda kalanın maaşı değişmez");
            Assert.AreEqual(stayBefore, Moving.PastOf(1).people.Single(w => w.id == staying.id).wage);
        }

        // ---------- sabit olay cezaları ----------
        static void CheckThree(string name, int[] costs, float[] profit, float maxSpread = 1.20f)
        {
            Assert.AreEqual(3, costs.Length, name);
            var ratios = new float[3];
            for (int i = 0; i < 3; i++) ratios[i] = costs[i] / profit[i];
            float spread = ratios.Max() / ratios.Min();
            TestContext.Out.WriteLine($"{name,-18}: ${costs[0],4} ({ratios[0] * 100,4:0.0}%) | ${costs[1],5} ({ratios[1] * 100,4:0.0}%) | ${costs[2],5} ({ratios[2] * 100,4:0.0}%) | spread {spread:0.00}");
            Assert.Less(ratios[0], .50f, $"{name}: 1. mekânda tek gece kârının yarısını aşmamalı");
            Assert.GreaterOrEqual(ratios[2], .08f, $"{name}: 3. mekânda önemsizleşmemeli");
            Assert.LessOrEqual(spread, maxSpread, $"{name}: üç mekân arası oran yayılımı");
        }

        [Test]
        public void Fixed_event_penalties_stay_proportional_across_venues()
        {
            // #1162: bu turda güncellenen kendi kalemlerimiz güncel kâra göre.
            CheckThree("2.5 Plumber", BuildingNumbers.Plumber, MeasuredProfit);
            CheckThree("2.6 Soundproofing", BuildingNumbers.Soundproofing, MeasuredProfit);
            CheckThree("2.6 Gift", BuildingNumbers.Gift, MeasuredProfit);
            CheckThree("3.4 Doctor", StaffEventTuning.Doctor, MeasuredProfit);
            CheckThree("3.5 Parts", StaffEventTuning.Parts, MeasuredProfit);
            CheckThree("5.1 Haydar", PoliceNumbers.Haydar, MeasuredProfit);
            // Dış dosyalardaki tablolar bu işin kapsamı dışında; kendi eski ölçüm tablolarıyla sınanmayı sürdürür.
            CheckThree("1.3 Damage", HallTuning.Damage, NightlyProfit);
            CheckThree("8.1 Cut", RivalNumbers.Cut, NightlyProfit);
            CheckThree("8.1 Advertise", RivalNumbers.Advertise, NightlyProfit);
            CheckThree("8.2 Notice", RivalNumbers.Notice, NightlyProfit);
            CheckThree("8.4 Stake", RivalNumbers.Stake, NightlyProfit);
            CheckThree("9.1 Screen", CityTuning.Screen, NightlyProfit);
            CheckThree("9.2 Hush", CityTuning.Hush, NightlyProfit);
            // 9.3 dersi artık sabit değil, eğitim bedelinden gelir: FairPricesTests

            // 8.5 Bedava çay yalnız 1. ve 2. mekânda
            Assert.AreEqual(2, RivalNumbers.Treat.Length);
            float t1 = RivalNumbers.Treat[0] / NightlyProfit[0];
            float t2 = RivalNumbers.Treat[1] / NightlyProfit[1];
            TestContext.Out.WriteLine($"{"8.5 Treat",-18}: ${RivalNumbers.Treat[0],4} ({t1 * 100,4:0.0}%) | ${RivalNumbers.Treat[1],5} ({t2 * 100,4:0.0}%)");
            Assert.LessOrEqual(Mathf.Max(t1, t2) / Mathf.Min(t1, t2), 1.20f);
        }

        /// #1162: kumarhane kârı büyüdükten sonra maaş ve cezalar yine hissedilir payda kalmalı.
        [Test]
        public void Casino_fixed_penalties_and_wages_keep_their_share_of_the_measured_profit()
        {
            float profit = MeasuredProfit[2];
            Assert.That(PoliceNumbers.Haydar[2] / profit, Is.InRange(.18f, .25f));
            Assert.That(PoliceNumbers.TaxFine[2] / profit, Is.InRange(.18f, .25f));
            Assert.That(PoliceNumbers.Lawyer[2] / profit, Is.InRange(1.85f, 2.20f));
            Assert.That(PoliceNumbers.RobberyMost[2] / profit, Is.InRange(2.7f, 3.3f), "soyguncu üç gecelik kârdan fazlasını taşımamalı");
            Assert.That(StaffTuning.Wage(Role.Guard, 5, 3) * StaffTuning.Max(Role.Guard) / profit, Is.GreaterThanOrEqualTo(.10f));
            Assert.That(StaffTuning.Wage(Role.Accountant, 5, 3) / profit, Is.GreaterThanOrEqualTo(.03f));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Event_cards_charge_scaled_costs_in_each_venue(int tier)
        {
            var events = new Events(new BrawlCard(), new NoiseEvent(), new CommissionerEvent());
            var g = Venue(tier, 50000, new Building(), new Police(), new Staff(), events);

            // 1.3 Kavga hasarı
            Assert.IsNull(events.Try("1.3"));
            int before = g.Cash;
            events.Pick("pay");
            Assert.AreEqual(before - HallTuning.Damage[tier - 1], g.Cash, $"1.3 T{tier}");
            events.Continue();

            // 2.6 Komşu yalıtımı
            Assert.IsNull(events.Try("2.6"));
            before = g.Cash;
            events.Pick("soundproof");
            Assert.AreEqual(before - BuildingNumbers.Soundproofing[tier - 1], g.Cash, $"2.6 T{tier}");
            events.Continue();

            // 5.1 Haydar
            g.Set(Stat.Heat, 30, "test"); // ısı yokken ödenmez (#1167)
            Assert.IsNull(events.Try("5.1"));
            before = g.Cash;
            events.Pick("pay");
            Assert.AreEqual(before - PoliceNumbers.Haydar[tier - 1], g.Cash, $"5.1 T{tier}");
            events.Continue();
        }
    }
}
