using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// On hedef, ödülleri, unvanlar ve haritadaki kilit (#326).
    public class GoalsTests
    {
        const string Renovate = VenueDefs.FirstRenovation, Table = VenueDefs.SecondTable, Quiet = VenueDefs.FiveQuietNights;

        World oldWorld; Crowd oldCrowd;
        Game g; Goals goals; CityMap map; Renovation works; Events events; List<string> reached;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        GameSystem[] Systems() => new GameSystem[] { goals = new Goals(), map = new CityMap(), works = new Renovation(), new ItemShop(), new Shop(), events = new Events(new RaidEvent(), new CommissionerEvent()), new Police() };
        void Listen() { reached = new List<string>(); goals.Reached += x => reached.Add(x.key); }

        /// Gündüzde bekleyen, kasası dolu oyun. Onuncu gece: baskın gelebilir.
        void Start(int tier = 1)
        {
            g = Make.Map(Systems());
            Listen();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0);
            g.Core.night = 10;
            g.Set(Stat.Cash, 9000, "test");
        }
        /// Kaydeder, yeni bir oyunda açar. without: bu sistemin kaydı dosyadan çıkarılır.
        void Reload(string without = null)
        {
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            f.systems.RemoveAll(s => s.id == without);
            g = Game.Open(Systems());
            Listen();
            g.Load(f);
        }

        ItemData Put(string type) { var d = Catalog.Get(type).NewData(); d.id = 100 + g.Venue.hall.items.Count; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); return d; }
        void Remove(ItemData d) { g.Venue.hall.items.RemoveAll(i => i.id == d.id); g.Find<Shop>().Settle(); }
        static RenovationDef Def(RenovationKind k) => Renovation.Of(k);
        /// Isı sıfırken baskın zarı atılmaz.
        void Night(bool raid = false)
        {
            g.Set(Stat.Heat, 0, "test");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            g.Tick(1);
            if (raid)
            {
                g.Set(Stat.Cash, 50000, "test");
                Assert.IsNull(events.Try("5.4"));
                Assert.AreEqual(0, goals.QuietNights, "baskın gelir gelmez sıfır");
                events.Pick("lawyer");
                events.Continue();
            }
            g.SkipNight();
            Assert.AreEqual(Phase.Report, g.Phase);
            g.NextDay();
        }
        static List<string> Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToList();

        // ---------- liste ----------
        [Test] public void There_are_eight_goals_and_nothing_from_the_shelf()
        {
            CollectionAssert.AreEqual(new[] { Renovate, Table, Quiet, Goals.FirstWhale, Goals.NumberOne, Goals.StayFirst, Goals.ThreeWhales, Goals.EveryRoom }, Goals.All.Select(x => x.key));
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 3, 3, 3, 3, 3 }, Goals.All.Select(x => x.tier));
            CollectionAssert.AreEqual(new[] { "King of the Harbor" }, Goals.All.Where(x => x.title != null).Select(x => x.title));
            foreach (var x in Goals.All) { Assert.IsNotEmpty(x.text); Assert.IsNotEmpty(x.reward); Assert.LessOrEqual(x.text.Length, 41, x.text); StringAssert.IsMatch("^[A-Za-z0-9 +,]+$", x.text + x.reward); }
            foreach (var v in VenueDefs.All) foreach (var x in v.goals) Assert.AreEqual(x.text, Goals.Of(x.key).text, "haritayla aynı cümle");
        }
        [Test] public void The_real_game_finds_the_goals() { var all = Game.FindSystems(); Assert.AreEqual(1, all.Count(s => s is IVenueGoals)); Assert.AreEqual("Goals", all.Single(s => s is IVenueGoals).Id); }
        [Test] public void Without_a_game_nothing_is_done() { Game.Close(); Assert.IsFalse(Goals.Has(Renovate)); }

        // ---------- 1: ilk tadilat ----------
        [Test] public void The_first_renovation_halves_the_next_one_once()
        {
            Start();
            var next = Def(RenovationKind.Floor);
            Assert.AreEqual(next.price, works.Price(next));
            Assert.IsTrue(works.Buy(Def(RenovationKind.Walls)));
            Assert.IsTrue(goals.IsDone(Renovate)); Assert.AreEqual(9000 - Def(RenovationKind.Walls).price, g.Cash, "ilki tam fiyatına");
            Assert.AreEqual(next.price / 2, works.Price(next));
            Reload();
            Assert.IsTrue(goals.IsDone(Renovate)); Assert.AreEqual(next.price / 2, works.Price(next), "indirim kayıtta durur");
            int cash = g.Cash; Assert.IsTrue(works.Buy(next)); Assert.AreEqual(cash - next.price / 2, g.Cash);
            var last = Def(RenovationKind.Water); Assert.AreEqual(last.price, works.Price(last), "indirim bir kere");
            Reload(); Assert.AreEqual(last.price, works.Price(last)); works.Buy(last); Assert.AreEqual(Def(RenovationKind.Paint).price, works.Price(Def(RenovationKind.Paint)));
            CollectionAssert.IsEmpty(reached);
        }
        [Test] public void The_half_price_waits_for_the_next_venue() { Start(); works.Buy(Def(RenovationKind.Walls)); g.OpenMap(); g.MoveIn(VenueDefs.Of(2).Make(), 0); Assert.AreEqual(VenueNumbers.RenovationPrice(Def(RenovationKind.Floor), 2) / 2, works.Price(Def(RenovationKind.Floor))); }

        // ---------- 3: ikinci masa ----------
        [Test] public void The_second_table_brings_three_reputation_once()
        {
            Start(); float rep = g.Get(Stat.Reputation);
            Put("hilo"); Put("bar"); Put("slot"); Assert.IsFalse(goals.IsDone(Table), "bar ve makine masa değil"); Assert.AreEqual(rep, g.Get(Stat.Reputation));
            var second = Put("barbut"); Assert.IsTrue(goals.IsDone(Table)); Assert.AreEqual(rep + 3, g.Get(Stat.Reputation));
            Remove(second); Put("hilo"); Put("hilo"); Assert.AreEqual(rep + 3, g.Get(Stat.Reputation)); Assert.IsTrue(goals.IsDone(Table));
            Reload(); Put("hilo"); Assert.IsFalse(goals.Reach(Table)); Assert.AreEqual(rep + 3, g.Get(Stat.Reputation)); CollectionAssert.IsEmpty(reached);
        }
        [Test] public void Each_goal_is_told_once_and_written_in_the_report()
        {
            Start(); Put("hilo"); Put("hilo"); works.Buy(Def(RenovationKind.Paint)); works.Buy(Def(RenovationKind.Walls));
            CollectionAssert.AreEqual(new[] { Table, Renovate }, reached);
            g.SkipNight(); CollectionAssert.AreEqual(new[] { "Goal: Place a second game table", "Goal: Do your first renovation" }, g.Report.solved);
            g.NextDay(); g.SkipNight(); CollectionAssert.IsEmpty(g.Report.solved);
        }

        // ---------- 6, 10, 11: unvanlar ----------
        [Test] public void Titles_grow_with_the_venues()
        {
            g = Make.Map(Systems()); Listen(); Assert.IsNull(goals.Title);
            for (int tier = 1; tier <= 3; tier++)
            {
                g.MoveIn(VenueDefs.Of(tier).Make(), 0); string title = new[] { "Back Room Owner", "Club Boss", "Casino Baron" }[tier - 1];
                Assert.AreEqual(title, goals.Title); Assert.AreEqual(title, VenueDefs.Of(tier).title, "açılış sahnesi de aynısını yazar");
                g.OpenMap();
            }
            CollectionAssert.IsEmpty(reached);
            Assert.IsTrue(goals.Reach(Goals.NumberOne)); Assert.AreEqual("King of the Harbor", goals.Title); Assert.IsFalse(goals.Reach(Goals.NumberOne));
            Assert.IsTrue(map.DrawPage(Phase.Map, new VisualElement())); CollectionAssert.DoesNotContain(Texts(map.Card), "Your title", "unvan haritada yazmaz (#895)");
            g.CloseMap(); Reload(); Assert.AreEqual("King of the Harbor", goals.Title); CollectionAssert.IsEmpty(reached);
        }

        // ---------- 9: balina ve ötekilerin çağrısı ----------
        [Test] public void Another_system_finishes_a_goal_but_not_before_its_venue()
        {
            Start(2); Assert.IsFalse(goals.Reach(Goals.FirstWhale)); Assert.IsFalse(goals.Reach(Goals.NumberOne)); Assert.IsFalse(Goals.Has(Goals.FirstWhale));
            g.OpenMap(); g.MoveIn(VenueDefs.Of(3).Make(), 0); Assert.IsTrue(goals.Reach(Goals.FirstWhale)); Assert.IsFalse(goals.Reach(Goals.FirstWhale)); Assert.IsTrue(Goals.Has(Goals.FirstWhale));
            Reload(); Assert.IsTrue(Goals.Has(Goals.FirstWhale)); Assert.IsFalse(goals.Reach(Goals.FirstWhale));
        }
        [Test] public void A_misspelled_goal_is_an_error() { Start(); UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "Böyle bir hedef yok: whale"); Assert.IsFalse(goals.Reach("whale")); }

        // ---------- 7: baskınsız geceler ----------
        [Test] public void Quiet_nights_are_not_counted_in_the_first_venue()
        {
            Start(); for (int i = 0; i < 7; i++) Night(); Assert.AreEqual(0, goals.QuietNights); Assert.IsFalse(goals.IsDone(Quiet));
            g.OpenMap(); g.MoveIn(VenueDefs.Of(2).Make(), 0); Assert.AreEqual(0, goals.QuietNights); Night(); Assert.AreEqual(1, goals.QuietNights);
        }
        [Test] public void Five_quiet_nights_in_the_club_make_a_friend_of_Haydar()
        {
            Start(2);
            for (int i = 1; i <= 5; i++) { Assert.IsFalse(goals.IsDone(Quiet), $"{i}. gece"); Night(); if (i == 3) Reload(); if (i < 5) Assert.AreEqual(i, goals.QuietNights); }
            Assert.IsTrue(goals.IsDone(Quiet)); CollectionAssert.AreEqual(new[] { Quiet }, reached); CollectionAssert.Contains(g.Report.solved, "Goal: 5 nights in a row without a raid");
            Night(true); Assert.IsTrue(goals.IsDone(Quiet), "sonraki baskın hedefi geri almaz"); Night(); CollectionAssert.AreEqual(new[] { Quiet }, reached);

            // rüşvet: 5 yerine 7 (BALANCE bölüm 7)
            g.Set(Stat.Heat, 50, "test"); g.Set(Stat.Cash, 9000, "test"); Assert.IsNull(events.Try("5.1")); events.Pick("pay"); int paid = PoliceNumbers.Haydar[1];
            Assert.AreEqual(9000 - paid, g.Cash); Assert.AreEqual(50 - 14, g.Get(Stat.Heat), .01f); Assert.AreEqual(10, PoliceNumbers.BribeHeat(2));
        }
        [Test] public void A_raid_starts_the_count_again_even_if_you_get_out()
        {
            Start(2); for (int i = 0; i < 4; i++) Night(); Assert.AreEqual(4, goals.QuietNights);
            Night(true); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(0, goals.QuietNights); Assert.IsFalse(goals.IsDone(Quiet));
            for (int i = 0; i < 4; i++) Night(); Assert.IsFalse(goals.IsDone(Quiet)); Night(); Assert.IsTrue(goals.IsDone(Quiet));
        }
        [Test] public void The_count_works_in_the_whole_game_with_skipped_nights()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = 11; g.MoveIn(VenueDefs.Of(2).Make(), 0); goals = g.Find<Goals>();
            for (int i = 1; i <= 5; i++)
            {
                g.Set(Stat.Heat, 0, "test"); g.Set(Stat.Cash, 5000, "test"); Assert.IsTrue(g.SkipNight()); Assert.AreEqual(i == 5, goals.IsDone(Quiet)); g.NextDay();
            }
        }

        // ---------- haritadaki kilit ----------
        [Test] public void The_club_opens_when_all_four_terms_are_met([Values(Renovate, Table, "reputation", "cash", null)] string missing)
        {
            Start();
            if (missing != Renovate) works.Buy(Def(RenovationKind.Paint));
            Put("hilo"); if (missing != Table) Put("hilo");
            g.Set(Stat.Reputation, missing == "reputation" ? 44 : 45, "test"); g.Set(Stat.Cash, missing == "cash" ? 5999 : 6000, "test");
            g.OpenMap(); var two = VenueDefs.Of(2);
            Assert.AreEqual(missing == null, map.CanBuy(two).Ok); Assert.AreEqual(missing == null, map.Buy(two)); Assert.AreEqual(missing == null ? 2 : 1, g.Venue.tier);
        }
        [Test] public void The_casino_asks_for_the_quiet_nights_and_not_for_a_whale([Values(Quiet, "reputation", "cash", null)] string missing)
        {
            Start(2); for (int i = 0; i < (missing == Quiet ? 4 : 5); i++) Night();
            g.Set(Stat.Reputation, missing == "reputation" ? 69 : 70, "test"); g.Set(Stat.Cash, missing == "cash" ? 14999 : 15000, "test"); Assert.IsFalse(goals.IsDone(Goals.FirstWhale));
            g.OpenMap(); var three = VenueDefs.Of(3); Assert.AreEqual(missing == null, map.CanBuy(three).Ok); Assert.AreEqual(missing == null, map.Buy(three));
        }
        [Test] public void The_dev_button_meets_every_term() { Start(); g.Set(Stat.Cash, 0, "test"); goals.ReadyForNext(); g.OpenMap(); Assert.IsTrue(map.Buy(VenueDefs.Of(2))); goals.ReadyForNext(); g.OpenMap(); Assert.IsTrue(map.Buy(VenueDefs.Of(3))); goals.ReadyForNext(); }

        // ---------- hangi hedefler açık ----------
        [Test] public void Open_goals_follow_the_venue()
        {
            Start(); CollectionAssert.AreEqual(new[] { Renovate, Table }, goals.Open.Select(x => x.key)); works.Buy(Def(RenovationKind.Paint)); CollectionAssert.AreEqual(new[] { Table }, goals.Open.Select(x => x.key));
            g.OpenMap(); g.MoveIn(VenueDefs.Of(2).Make(), 0); CollectionAssert.AreEqual(new[] { Table, Quiet }, goals.Open.Select(x => x.key));
            g.OpenMap(); g.MoveIn(VenueDefs.Of(3).Make(), 0); CollectionAssert.AreEqual(new[] { Table, Quiet, Goals.FirstWhale, Goals.NumberOne, Goals.EveryRoom }, goals.Open.Select(x => x.key));
        }

        // ---------- #421: birinci olduktan sonra ----------
        [Test] public void Staying_first_is_counted_after_becoming_first_and_a_lost_night_starts_again()
        {
            Start(3); CollectionAssert.DoesNotContain(goals.Open.Select(x => x.key), Goals.StayFirst);
            goals.FirstTonight(true); Assert.AreEqual("0 / 7", goals.Progress(Goals.StayFirst), "daha birinci değildik");
            goals.Reach(Goals.NumberOne); CollectionAssert.Contains(goals.Open.Select(x => x.key), Goals.StayFirst);
            for (int i = 0; i < 6; i++) goals.FirstTonight(true); Reload(); Assert.AreEqual("6 / 7", goals.Progress(Goals.StayFirst));
            goals.FirstTonight(false); Assert.AreEqual("0 / 7", goals.Progress(Goals.StayFirst));
            for (int i = 0; i < 7; i++) { Assert.IsFalse(goals.IsDone(Goals.StayFirst)); goals.FirstTonight(true); }
            Assert.IsTrue(goals.IsDone(Goals.StayFirst)); Assert.AreEqual("King of the Harbor", goals.Title); Assert.AreEqual(Trophies.Cup, Trophies.Waiting(g));
        }
        [Test] public void The_rivals_report_every_night_whether_you_are_first()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(3).Make(), 0); goals = g.Find<Goals>(); goals.Force(Goals.NumberOne); var rivals = g.Find<Rivals>();
            for (int i = 1; i <= 3; i++) { g.Set(Stat.Heat, 0, "test"); g.Set(Stat.Cash, 90000, "test"); foreach (var r in rivals.Data.list) r.days = new List<int> { -900000 }; Assert.IsTrue(g.SkipNight()); Assert.AreEqual($"{i} / 7", goals.Progress(Goals.StayFirst)); g.NextDay(); }
            foreach (var r in rivals.Data.list) r.days = new List<int> { 90000000 }; g.Set(Stat.Heat, 0, "test"); Assert.IsTrue(g.SkipNight()); Assert.AreEqual("0 / 7", goals.Progress(Goals.StayFirst));
        }
        [Test] public void The_third_whale_finishes_the_goal_and_an_older_save_keeps_its_first()
        {
            Start(3); Assert.IsTrue(goals.HostWhale()); Assert.IsFalse(goals.HostWhale()); Assert.IsFalse(goals.IsDone(Goals.ThreeWhales)); goals.HostWhale(); Assert.IsTrue(goals.IsDone(Goals.ThreeWhales)); Assert.AreEqual(Trophies.Whale, Trophies.Waiting(g));
            Game.Close(); Start(3); goals.Reach(Goals.FirstWhale); Assert.AreEqual("1 / 3", goals.Progress(Goals.ThreeWhales)); goals.HostWhale(); Assert.AreEqual("2 / 3", goals.Progress(Goals.ThreeWhales)); Reload(); Assert.AreEqual(2, goals.Whales);
        }
        [Test] public void Every_room_finishes_with_the_last_one()
        {
            var rooms = new Rooms(); g = Make.Map(Systems().Append(rooms).ToArray()); Listen(); g.MoveIn(VenueDefs.Of(3).Make(), 0); g.Set(Stat.Cash, 90000, "test");
            works.Buy(Def(RenovationKind.Water)); var goal = Rooms.OnSale.Where(r => r.kind is not (RoomKind.Restaurant or RoomKind.Kitchen or RoomKind.Terrace)).ToList(); int all = goal.Count; Assert.AreEqual($"0 / {all}", goals.Progress(Goals.EveryRoom));
            foreach (var r in goal.OrderBy(r => r.outside)) { Assert.IsFalse(goals.IsDone(Goals.EveryRoom), r.name); float w = r.outside ? 0 : Rooms.Sizes(r.kind)[0]; if (rooms.WhyNot(r, w) == RoomOrder.NoSpace && RoomDefs.Extra(r.kind)) continue; /* en sondaki küçük odalara yer kalmayabilir (#1007) */ Assert.IsTrue(rooms.Buy(r, w), $"{r.name}: {rooms.WhyNot(r, w)}"); } // küçük boylar: müdür odası (#845) ve güvenlik odası (#993) da sığsın
            Assert.IsTrue(goals.IsDone(Goals.EveryRoom)); Assert.AreEqual(Trophies.Key, Trophies.Waiting(g));
        }
        /// Büyük odalar binayı doldurunca hedef imkânsız kalmaz.
        [Test] public void Big_rooms_that_leave_no_space_finish_it_too()
        {
            var rooms = new Rooms(); g = Make.Map(Systems().Append(rooms).ToArray()); Listen(); g.MoveIn(VenueDefs.Of(3).Make(), 0); g.Set(Stat.Cash, 900000, "test");
            for (bool more = true; more;) { more = false; foreach (var r in Rooms.OnSale.Where(r => !r.outside)) foreach (float w in Rooms.Sizes(r.kind).Reverse()) if (rooms.Buy(r, w)) { more = true; break; } }
            Assert.Less(Rooms.Opened, Rooms.OnSale.Count(r => r.kind is not (RoomKind.Restaurant or RoomKind.Terrace)) - 1); Assert.IsFalse(goals.IsDone(Goals.EveryRoom), "ön yüz kaldı"); Assert.IsTrue(rooms.Buy(Rooms.OnSale[0])); Assert.IsTrue(goals.IsDone(Goals.EveryRoom));
        }
        [Test] public void Trophies_are_not_for_sale_and_cost_nothing()
        {
            Start(3); foreach (var t in new[] { Trophies.Cup, Trophies.Whale, Trophies.Key }) { Assert.IsTrue(Trophies.Is(t)); Assert.IsFalse(GameMode.InShop(Catalog.Get(t))); int cash = g.Cash; Put(t); Assert.AreEqual(cash, g.Cash); }
            Assert.IsFalse(Trophies.Is("clock")); Assert.IsFalse(Trophies.Is(null)); goals.Force(Goals.EveryRoom); Assert.IsNull(Trophies.Waiting(g), "duvarda zaten var");
        }

        // ---------- eski kayıt ----------
        [Test] public void An_older_save_gets_what_it_has_already_done_and_one_reward()
        {
            Start(); Put("hilo"); Put("hilo"); foreach (var k in new[] { RenovationKind.Walls, RenovationKind.Paint }) works.Buy(Def(k)); g.Set(Stat.Reputation, 30, "test");
            Reload("Goals");
            Assert.IsTrue(goals.IsDone(Renovate)); Assert.IsTrue(goals.IsDone(Table)); CollectionAssert.AreEquivalent(new[] { Renovate, Table }, reached);
            Assert.AreEqual(33, g.Get(Stat.Reputation)); Assert.AreEqual(Def(RenovationKind.Floor).price / 2, works.Price(Def(RenovationKind.Floor)));
            Reload(); CollectionAssert.IsEmpty(reached); Assert.AreEqual(33, g.Get(Stat.Reputation)); Put("hilo"); Assert.AreEqual(33, g.Get(Stat.Reputation));
            works.Buy(Def(RenovationKind.Floor)); Reload(); Assert.AreEqual(Def(RenovationKind.Water).price, works.Price(Def(RenovationKind.Water)));
        }
        [Test] public void An_older_save_with_nothing_done_starts_open() { Start(); Put("hilo"); Reload("Goals"); CollectionAssert.IsEmpty(reached); CollectionAssert.AreEqual(new[] { Renovate, Table }, goals.Open.Select(x => x.key)); Assert.AreEqual("Back Room Owner", goals.Title); }
        [Test] public void An_older_save_in_the_club_has_its_title_and_counts_from_zero() { Start(2); Reload("Goals"); Assert.AreEqual("Club Boss", goals.Title); Assert.AreEqual(0, goals.QuietNights); Night(); Assert.AreEqual(1, goals.QuietNights); }
        /// Eski kaydın bedava bağlanan suyu tadilat sayılmaz: oyuncu almadı.
        [Test] public void Pipes_given_to_an_older_save_are_not_a_renovation() { Start(); g.Venue.hall.works.Add(nameof(RenovationKind.Water)); Reload("Goals"); Assert.IsFalse(goals.IsDone(Renovate)); }
        [Test] public void A_goal_reached_in_an_unfinished_night_is_forgotten_with_its_reward()
        {
            Start(3); SaveFile last = null; g.OnSave = f => last = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(f)); g.OpenNight(); g.Tick(1); Assert.IsTrue(goals.Reach(Goals.FirstWhale)); g.Save();
            g = Game.Open(Systems()); Listen(); g.Load(last); Assert.IsFalse(goals.IsDone(Goals.FirstWhale)); Assert.IsTrue(goals.Reach(Goals.FirstWhale));
        }
    }
}
