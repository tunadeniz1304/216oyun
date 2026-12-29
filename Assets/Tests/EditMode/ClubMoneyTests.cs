using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kulübün küçük gelir makineleri (#981).
    public class ClubMoneyTests
    {
        static readonly (string key, string name, int price)[] Machines =
        {
            ("cashmachine", "Cash machine", 600),
            ("photobooth", "Photo booth", 300),
            ("cigmachine", "Cigarette machine", 150),
            ("popcorn", "Popcorn cart", 120),
            ("karaoke", "Karaoke corner", 400),
        };

        [SetUp] public void Up()
        {
            Game.Close();
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemPacks.Reset();
            ItemNames.Register();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            GameMode.OldMenu = false;
            Lang.English = true;
            ItemPacks.Reset();
            ItemNames.Register();
        }

        static Game Club(params GameSystem[] systems)
        {
            var all = systems.Length == 0 ? new GameSystem[] { new ClubMoney() } : systems;
            var g = Make.Map(all);
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            return g;
        }

        /// Gecesi işleyen, müşterisi olan kulüp: gelir payı dolu gece gibi 1 olur.
        static Game NightClub(params GameSystem[] extra)
        {
            var all = new List<GameSystem> { new NightShift(), new ClubMoney() };
            all.AddRange(extra);
            var g = Make.Map(all.ToArray());
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            for (int i = 0; i < 3; i++) Put(g, "hilo", -3 + i * 3);
            return g;
        }

        static int ClubIncome(Game g) => Mathf.RoundToInt(g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == Vending.Income).Sum(l => l.amount));

        /// Parası biten müşteri para çektiyse makinenin aldığı ücret: tohuma göre bazı gecelerde olur.
        static int Fees(Game g) => g.Find<ClubMoney>().Withdrawals * ClubMoneyNumbers.CashFee;

        static ItemData Put(Game g, string type, float x = 0)
        {
            var d = Catalog.Get(type).NewData();
            (d.id, d.x, d.z) = (g.Venue.hall.nextId++, x, 0);
            g.Venue.hall.items.Add(d);
            return d;
        }

        static void Pass(Game g)
        {
            Assert.IsTrue(g.SkipNight());
            Assert.AreEqual(Phase.Report, g.Phase);
        }

        // ---------- eşya ----------
        [Test] public void The_five_machines_are_club_items_with_models()
        {
            var g = Club(new ClubMoney(), new ItemShop());
            foreach (var (key, name, price) in Machines)
            {
                var def = Catalog.Get(key);
                Assert.IsNotNull(def, key);
                Assert.AreEqual(name, def.name, key);
                Assert.IsTrue(GameMode.InShop(def), key);
                Assert.IsFalse(GameMode.Locked(def), key);
                var stat = ItemStats.Of(key);
                Assert.IsNotNull(stat, key);
                Assert.AreEqual(price, stat.price, key);
                Assert.AreEqual(2, stat.venue, key);
                Assert.AreEqual(ClubMoneyNumbers.Most, stat.most, key + " en çok iki tanesi sayılır");
                Assert.IsFalse(string.IsNullOrWhiteSpace(ItemPacks.Does(key)), key + " tek cümle yazar");

                var built = Catalog.Build(def.NewData());
                Assert.Greater(built.mesh.vertexCount, 0, key);
                var box = built.mesh.bounds;
                Assert.AreEqual(0, box.min.y, .01f, key + " yere basar");
                Assert.LessOrEqual(box.size.x, built.footS.x + .04f, key + " eni");
                Assert.LessOrEqual(box.size.z, built.footS.y + .04f, key + " boyu");
            }
            var one = Make.Map(new ClubMoney(), new ItemShop());
            Assert.IsTrue(one.MoveIn(VenueDefs.Of(1).Make(), 0));
            Assert.IsTrue(GameMode.Locked(Catalog.Get("cashmachine")), "1. mekânda satılmaz");
        }

        [Test] public void The_model_files_are_whole_and_face_out()
        {
            foreach (var (key, _, _) in Machines)
            {
                string file = key == "cashmachine" ? "atm" : key == "photobooth" ? "photobooth" : key == "cigmachine" ? "cigmachine" : key == "popcorn" ? "popcorn" : "karaoke";
                var m = ModelFile.Get(file);
                Assert.IsNotNull(m, file);
                Assert.AreEqual(m.corners.Length, m.colours.Length * 3, file);
                Assert.IsTrue(m.corners.All(c => c >= 0 && c < m.points.Length), file);
                Assert.IsTrue(m.colours.All(c => c < m.slots.Length), file);
                Assert.IsTrue(m.normals.All(n => Mathf.Abs(n.magnitude - 1) < .01f), file);
                foreach (var s in m.slots) if (s is not ("A" or "B" or "B2")) Assert.IsTrue(Enum.TryParse<Pal>(s, out _), file + ": " + s);
                int wrong = 0;
                for (int i = 0; i < m.corners.Length; i += 3)
                {
                    Vector3 a = m.points[m.corners[i]], b = m.points[m.corners[i + 1]], c = m.points[m.corners[i + 2]];
                    var light = m.normals[m.corners[i]] + m.normals[m.corners[i + 1]] + m.normals[m.corners[i + 2]];
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), light) < 0) wrong++;
                }
                Assert.Less(wrong, m.colours.Length / 200f, file + " ters yüz");
            }
        }

        [Test] public void Machines_are_saved_and_come_back_from_a_save()
        {
            var g = NightClub();
            foreach (var (key, _, _) in Machines) Put(g, key);
            string json = JsonUtility.ToJson(g.ToSave());

            var h = Game.Open(new NightShift(), new ClubMoney(), new ItemShop());
            h.Load(JsonUtility.FromJson<SaveFile>(json));
            Assert.IsTrue(Machines.All(m => h.Venue.hall.items.Any(i => i.type == m.key)));
            Pass(h);
            Assert.AreEqual(ClubMoneyNumbers.CashBase + ClubMoneyNumbers.PhotoBase + ClubMoneyNumbers.CigaretteIncome
                + ClubMoneyNumbers.PopcornIncome + ClubMoneyNumbers.KaraokeIncome + Fees(h), ClubIncome(h));
        }

        // ---------- gelir ----------
        [TestCase("cashmachine", 16)]
        [TestCase("photobooth", 20)]
        [TestCase("cigmachine", 10)]
        [TestCase("popcorn", 8)]
        [TestCase("karaoke", 26)]
        public void Each_machine_earns_its_income(string key, int expected)
        {
            var g = NightClub();
            Put(g, key);
            Pass(g);
            Assert.AreEqual(expected + Fees(g), ClubIncome(g), key);
        }

        [Test] public void All_income_is_one_line_under_income_in_the_report()
        {
            var g = NightClub();
            foreach (var (key, _, _) in Machines) Put(g, key);
            Pass(g);
            var expected = ClubMoneyNumbers.CashBase + ClubMoneyNumbers.PhotoBase + ClubMoneyNumbers.CigaretteIncome
                + ClubMoneyNumbers.PopcornIncome + ClubMoneyNumbers.KaraokeIncome + Fees(g);
            Assert.AreEqual(1, g.Report.lines.Count(l => l.stat == Stat.Cash && l.why == Vending.Income));
            Assert.AreEqual(expected, ClubIncome(g));
            var sheet = new ReportSheet(g.Report);
            Assert.IsTrue(sheet.income.Any(r => r.name == Vending.Income && r.amount == expected), "raporda gelirler arasında");
        }

        [Test] public void Two_of_each_count_and_guests_buy_them()
        {
            var g = NightClub();
            foreach (var (key, _, _) in Machines) { Put(g, key); Put(g, key); Put(g, key); }
            Pass(g);
            int two = 2 * (ClubMoneyNumbers.CashBase + ClubMoneyNumbers.PhotoBase + ClubMoneyNumbers.CigaretteIncome
                + ClubMoneyNumbers.PopcornIncome + ClubMoneyNumbers.KaraokeIncome);
            Assert.AreEqual(two + Fees(g), ClubIncome(g), "her türden iki tane sayılır, üçüncüsü dekor");
            Assert.AreEqual(ClubMoneyNumbers.PhotoReputationMost, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "Photo booth").amount, .001f);
            Assert.AreEqual(1 + ClubMoneyNumbers.LitterMost, g.Value(Decor.LitterTimes), .001f, "üçüncü araba çöpü artırmaz");
            var empty = Make.Map(new NightShift(), new ClubMoney());
            Assert.IsTrue(empty.MoveIn(VenueDefs.Of(2).Make(), 0));
            Put(empty, "cigmachine");
            Pass(empty);
            Assert.AreEqual(0, ClubIncome(empty), "müşteri yoksa satış yok");
        }

        [Test] public void The_five_machines_say_only_two_earn_cash_and_the_rest_are_decor()
        {
            var g = Club(new ClubMoney(), new ItemShop(), new VenueStats());
            foreach (var (key, _, _) in Machines)
            {
                var d = Catalog.Get(key).NewData();
                CollectionAssert.Contains(ItemShop.Details(d), ClubMoneyNumbers.ExtraDecorHint);
                Assert.AreEqual(ClubMoneyNumbers.ExtraDecorShort, ItemShop.Gist(d));
                Assert.LessOrEqual(ItemShop.Gist(d).Length, 26, key);
                Assert.IsFalse(LangCheck.IsTurkish(ItemShop.Gist(d)), key);
                Assert.IsFalse(LangCheck.IsTurkish(ClubMoneyNumbers.ExtraDecorHint));

                var first = Put(g, key); var second = Put(g, key);
                Assert.IsFalse(ItemShop.ExtraDecor(g, first), key + " birinci sayılır");
                Assert.IsFalse(ItemShop.ExtraDecor(g, second), key + " ikinci sayılır");
                var third = Put(g, key); var fourth = Put(g, key);
                Assert.IsTrue(ItemShop.ExtraDecor(g, third), key + " üçüncü dekor");
                Assert.IsTrue(ItemShop.ExtraDecor(g, fourth), key + " dördüncü dekor");
                g.Venue.hall.items.Remove(first);
                Assert.IsFalse(ItemShop.ExtraDecor(g, third), key + " biri kalkınca üçüncü çalışır");
                Assert.IsTrue(ItemShop.ExtraDecor(g, fourth), key + " dördüncü yine dekor");
                g.Venue.hall.items.RemoveAll(i => i.type == key);
            }
            var plant = Catalog.Get("plant").NewData();
            CollectionAssert.DoesNotContain(ItemShop.Details(plant), ClubMoneyNumbers.ExtraDecorHint);
            Assert.AreEqual("", ItemShop.Gist(plant));
            Assert.IsFalse(ItemShop.ExtraDecor(g, Catalog.Get("dummystock").NewData()));
        }

        // ---------- para çekme makinesi ----------
        static Game FullClub(int seed)
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(2));
            g.Core.seed = seed;
            g.Set(Stat.Cash, 50000, "test");
            g.Set(Stat.Reputation, 70, "test");
            g.Set(Stat.Trust, 50, "test");
            g.Set(Stat.Heat, 0, "test");
            g.Find<Events>().Data.waiting.Clear();
            return g;
        }

        static void OpenTables(Game g)
        {
            var staff = g.Find<Staff>();
            foreach (var type in new[] { "hilo", "blackjack" })
            {
                var d = Put(g, type, type == "hilo" ? -2 : 2);
                staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
        }

        static int Hands(Game g) => g.Find<NightShift>().Sim.Guests.Sum(x => x.hands);

        [Test] public void A_broke_guest_sometimes_withdraws_and_plays_on_and_trust_drops()
        {
            int hitSeed = -1, withHands = 0;
            for (int seed = 0; seed < 30 && hitSeed < 0; seed++)
            {
                Game.Close();
                var g = FullClub(seed);
                OpenTables(g);
                Put(g, "cashmachine");
                Pass(g);
                var club = g.Find<ClubMoney>();
                if (club.Withdrawals == 0) continue;
                hitSeed = seed;
                withHands = Hands(g);
                var line = g.Report.lines.Single(l => l.stat == Stat.Trust && l.why == "Cash machine");
                Assert.AreEqual(-ClubMoneyNumbers.WithdrawTrust * club.Withdrawals, line.amount, .01f);
                Assert.Less(line.amount, 0, "güven biraz düşer");
            }
            Assert.GreaterOrEqual(hitSeed, 0, "30 tohumda hiç müşteri para çekmedi");

            // Aynı tohum, para çekme makinesi yok: dönen müşteri daha çok el oynatır.
            Game.Close();
            var plain = FullClub(hitSeed);
            OpenTables(plain);
            Pass(plain);
            Assert.AreEqual(0, plain.Find<ClubMoney>().Withdrawals);
            Assert.Greater(withHands, Hands(plain), "para çeken müşteri oyuna döner");
            Assert.IsFalse(plain.Report.lines.Any(l => l.why == "Cash machine"));
        }

        [Test] public void Without_a_cash_machine_nobody_withdraws()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                Game.Close();
                var g = FullClub(seed);
                OpenTables(g);
                Pass(g);
                Assert.AreEqual(0, g.Find<ClubMoney>().Withdrawals);
                Assert.IsFalse(g.Report.lines.Any(l => l.why == "Cash machine"));
            }
        }

        // ---------- öbür etkiler ----------
        [Test] public void The_photo_booth_gives_a_little_reputation()
        {
            var g = NightClub();
            Put(g, "photobooth");
            Pass(g);
            Assert.AreEqual(ClubMoneyNumbers.PhotoReputation, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "Photo booth").amount, .001f);

            g.NextDay();
            Put(g, "photobooth"); Put(g, "photobooth");
            Pass(g);
            Assert.AreEqual(ClubMoneyNumbers.PhotoReputationMost, g.Report.lines.Single(l => l.stat == Stat.Reputation && l.why == "Photo booth").amount, .001f, "itibar en çok iki kabine kadar artar");
        }

        [Test] public void The_popcorn_cart_brings_a_little_litter()
        {
            var g = Club();
            Assert.AreEqual(1, g.Value(Decor.LitterTimes), .001f);
            Put(g, "popcorn");
            Assert.AreEqual(1 + ClubMoneyNumbers.LitterEach, g.Value(Decor.LitterTimes), .001f);
            Put(g, "popcorn"); Put(g, "popcorn");
            Assert.AreEqual(1 + ClubMoneyNumbers.LitterMost, g.Value(Decor.LitterTimes), .001f);
        }

        [Test] public void Karaoke_does_not_work_in_a_venue_with_a_stage()
        {
            var g = NightClub();
            var karaoke = Put(g, "karaoke");
            Assert.IsNull(g.OutOfUse(karaoke));
            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Stage), x = -2, z = -4, w = 4, d = 4, door = 0 });
            Assert.AreEqual(ClubMoney.KaraokeBlocked, g.OutOfUse(karaoke));
            Pass(g);
            Assert.AreEqual(0, ClubIncome(g), "sahne varken karaoke geliri yok");
        }
    }
}
