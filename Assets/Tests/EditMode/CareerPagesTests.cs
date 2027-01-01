using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gecelerin geçmişi, özetteki insanlar, Haydar'ın hafızası ve rozetler (#672).
    public class CareerPagesTests
    {
        Game g;
        CareerBook book;
        [TearDown] public void Down() { Sim.Hold = false; Game.Close(); }

        /// Bütün sistemlerle 1. mekânda ilk gündüz.
        void Start()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame(7);
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(1).Make(), 1500));
            g.Find<FirstNight>().Again(false); // rehber borcu ve dükkânı kapatmasın
            book = g.Find<CareerBook>();
        }
        class Card : CardEvent
        {
            readonly string id;
            public Outcome outcome = Outcome.Done;
            public Card(string id) => this.id = id;
            public override string Id => id;
            public override Outcome Choose(string key) => outcome;
        }
        void Small(params GameEvent[] cards) { book = new CareerBook(); g = Make.Day(new Events(cards), book); }
        void Pick(string card, string option) { var e = g.Find<Events>(); Assert.IsNull(e.Try(card)); e.Pick(option); if (e.Card.result != null) e.Continue(); }
        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
        static NightPast Past(int night, int profit, int tier = 1, int guests = 10, bool raid = false) => new() { night = night, profit = profit, tier = tier, guests = guests, satisfaction = 50, heat = 5, raid = raid };

        /// Gecenin hesabı yerine: 12 müşteri, 500 gelir, 180 gider, istenirse baskın.
        class Till : GameSystem
        {
            public bool raid;
            public override void NightEnd(NightReport report)
            {
                G.Count("guests", 12);
                if (raid) G.Count(Police.Counter);
                G.Add(Stat.Cash, 500, "Tables");
                G.Add(Stat.Cash, -180, "Rent");
            }
        }

        // ---------- geceler ----------
        [Test] public void Every_night_is_written_down_once()
        {
            var till = new Till();
            book = new CareerBook();
            g = Make.Day(book, till);
            g.Add(Stat.Cash, -40, "Lamp");
            Make.PlayNight(g);
            Assert.AreEqual(Phase.Report, g.Phase);
            var n = book.Data.nights.Single();
            Assert.AreEqual((1, 1, 500, 180, 320, g.Cash), (n.night, n.tier, n.income, n.cost, n.profit, n.cash));
            Assert.AreEqual(g.Report.Profit, n.profit);
            Assert.AreEqual((12, false), (n.guests, n.raid));
            g.NextDay();
            till.raid = true;
            Make.PlayNight(g);
            Assert.AreEqual(2, book.Data.nights.Count);
            Assert.AreEqual((12, true), (book.Data.nights[1].guests, book.Data.nights[1].raid));
        }

        [Test] public void The_nights_are_in_the_save()
        {
            Small();
            Make.PlayNight(g);
            var kept = Copy(g);
            var again = new CareerBook();
            g = Game.Open(new Events(), again);
            g.Load(kept);
            Assert.AreEqual(1, again.Data.nights.Count);
            Assert.AreEqual(1, again.Data.since);
        }

        [Test] public void The_automatic_save_after_the_night_already_has_it()
        {
            SaveFile last = null;
            book = new CareerBook();
            g = Game.Open(book);
            g.OnSave = f => last = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(f));
            g.NewGame();
            g.MoveIn(Make.Room(), 1500);
            Make.PlayNight(g);
            Assert.AreEqual(Phase.Report.ToString(), last.core.phase);
            StringAssert.Contains("\"night\":1", last.systems.Single(s => s.id == book.Id).json);
        }

        [Test] public void An_old_save_shows_only_the_nights_it_knows()
        {
            Small();
            for (int i = 0; i < 3; i++) { Make.PlayNight(g); g.NextDay(); }
            var f = Copy(g);
            f.systems.RemoveAll(s => s.id == book.Id); // defterden önceki kayıt
            var again = new CareerBook();
            g = Game.Open(new Events(), again);
            g.Load(f);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, again.Data.nights.Select(n => n.night));
            Assert.IsTrue(again.Data.nights.All(n => !n.Known));
            Assert.IsFalse(again.WholeStory, "başını görmedi");
            StringAssert.DoesNotContain("guest", NightGraph.Tip(again.Data.nights[0]));
        }

        [Test] public void The_night_belongs_to_the_venue_of_that_time()
        {
            Start();
            g.Core.night = 12;
            g.Set(Stat.Cash, 60000, "test");
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
            Assert.AreEqual(1, NightLog.TierOn(g, 11));
            Assert.AreEqual(2, NightLog.TierOn(g, 12));
        }

        [Test] public void Filters_take_the_last_nights_of_a_venue()
        {
            var all = Enumerable.Range(1, 40).Select(n => Past(n, n, n < 20 ? 1 : 2)).ToList();
            Assert.AreEqual(40, NightLog.Pick(all, 0, 0).Count);
            CollectionAssert.AreEqual(new[] { 34, 35, 36, 37, 38, 39, 40 }, NightLog.Pick(all, 7, 0).Select(n => n.night));
            Assert.AreEqual((13, 19), (NightLog.Pick(all, 7, 1)[0].night, NightLog.Pick(all, 7, 1)[^1].night));
            Assert.IsEmpty(NightLog.Pick(all, 0, 3));
        }

        [Test] public void The_same_night_played_again_replaces_the_old_one()
        {
            var all = new List<NightPast> { Past(1, 10), Past(2, 20), Past(3, 30) };
            NightLog.Write(all, Past(2, 99)); // ikinci şans: gece 2'ye dönüldü
            CollectionAssert.AreEqual(new[] { 10, 99 }, all.Select(n => n.profit));
            for (int n = 3; n < NightLog.Most + 50; n++) NightLog.Write(all, Past(n, 1));
            Assert.AreEqual(NightLog.Most, all.Count);
        }

        [TestCase(0, 517)] [TestCase(-1200, 8400)] [TestCase(-90, -10)] [TestCase(0, 0)] [TestCase(12, 142)] [TestCase(-3, 350227)]
        public void The_axis_is_round_and_holds_everything(int min, int max)
        {
            var (low, high, step) = NightLog.Scale(min, max);
            Assert.LessOrEqual(low, Mathf.Min(0, min));
            Assert.GreaterOrEqual(high, Mathf.Max(0, max));
            Assert.LessOrEqual((high - low) / step, 4.01f);
            Assert.AreEqual(0, Mathf.Abs(low) % step, .01f, "sıfır bir çizgiye denk gelir");
            Assert.AreEqual(Mathf.Round(step), step);
        }

        [Test] public void A_night_says_what_happened()
        {
            Assert.AreEqual("Night 23, nightclub\nProfit $1,245\nCash $0\n64 guests\nPolice raid", NightGraph.Tip(Past(23, 1245, 2, 64, true)));
            StringAssert.EndsWith("\n1 guest", NightGraph.Tip(Past(1, 5, 1, 1)));
        }

        // ---------- insanlar ----------
        string Row(string who) => new CareerSheet(g).people.Find(p => p.name == who).value;

        [Test] public void The_sheet_remembers_the_people()
        {
            Start();
            Assert.IsNull(Row("Hasan Amca"), "daha tanışmadılar");
            Assert.AreEqual("You never took his money", Row("Rıza"));
            Assert.IsNull(Row("Haydar"));

            var hasan = g.Find<HasanMemory>().Data;
            hasan.last = "play";
            Assert.AreEqual("Played his savings here", Row("Hasan Amca"));
            (hasan.work, hasan.worked) = ("fired", true);
            g.Find<CoffeeHouse>().Data.paper = CoffeeHouse.Give;
            Assert.AreEqual("You let him go, has his old paper back", Row("Hasan Amca"));

            var debt = g.Find<Debt>();
            Assert.IsTrue(debt.Borrow(Lender.Shark, debt.Offers(Lender.Shark)[0]));
            StringAssert.StartsWith("You still owe him $", Row("Rıza"));
            debt.Data.shark = new Loan();
            Assert.AreEqual("You paid him back", Row("Rıza"));
            foreach (var (how, line) in new[] { (Debt.ByHand, "You won your debt back in one hand"), (Debt.BySmuggler, "The smuggler settled your debt"), ("", "You paid him back") })
            {
                debt.Data.shark = new Loan { owed = 100, principal = 100, left = 1 };
                debt.Forgive(Lender.Shark, how);
                Assert.AreEqual(line, Row("Rıza"));
            }

            (book.Data.haydarPaid, book.Data.haydarRefused) = (3, 1);
            Assert.AreEqual("Paid 3 times, refused once", Row("Haydar"));

            var rivals = g.Find<Rivals>();
            Assert.AreEqual(4, new CareerSheet(g).people.Count, "yakın rakip de yazar");
            rivals.Data.bet = new Bet { rival = "market", stake = 500, over = true, won = true };
            Assert.AreEqual("Lost a $500 bet to you", Row(rivals.NameOf("market")));
        }

        // ---------- Haydar ----------
        [Test] public void Haydar_counts_envelopes_and_refusals()
        {
            var raid = new Card("5.4");
            Small(new Card("5.1"), new Card("5.3"), raid, new Card("5.5"));
            Pick("5.1", "pay");
            Pick("5.3", "pay");
            Pick("5.5", "bribe");
            Assert.AreEqual((3, 2, 0, CareerBook.Paid), (book.Data.bribes, book.Data.haydarPaid, book.Data.haydarRefused, book.Data.haydar));
            raid.outcome = Outcome.Again; // zarfı geri itti
            Pick("5.4", "bribe");
            Assert.AreEqual(3, book.Data.bribes);
            raid.outcome = Outcome.Done;
            g.Find<Events>().Pick("lawyer");
            g.Find<Events>().Continue();
            Pick("5.1", "refuse");
            Assert.AreEqual((1, CareerBook.Refused), (book.Data.haydarRefused, book.Data.haydar));
        }

        [Test] public void Haydar_speaks_differently_after_your_answer()
        {
            Start();
            GameEvent visit = g.Find<Events>().Find("5.1"), raid = g.Find<Events>().Find("5.4");
            var plain = EventTexts.Get("5.1").intros;
            CollectionAssert.Contains(plain, ((CardEvent)visit).Intro(1));
            CollectionAssert.Contains(EventTexts.Get("5.4").intros, ((CardEvent)raid).Intro(0));
            book.Data.haydar = CareerBook.Paid;
            Assert.AreEqual(CommissionerEvent.PaidIntro, ((CardEvent)visit).Intro(1));
            Assert.AreEqual(RaidEvent.PaidIntro, ((CardEvent)raid).Intro(0));
            CollectionAssert.Contains(plain, ((CardEvent)visit).Intro(2), "her gelişinde aynı şeyi söylemez");
            book.Data.haydar = CareerBook.Refused;
            Assert.AreEqual(CommissionerEvent.RefusedIntro, ((CardEvent)visit).Intro(3));
            Assert.AreEqual(RaidEvent.RefusedIntro, ((CardEvent)raid).Intro(1));
            foreach (var s in new[] { CommissionerEvent.PaidIntro, CommissionerEvent.RefusedIntro }) StringAssert.Contains("{cost}", s);
        }

        // ---------- rozetler ----------
        [Test] public void The_list_is_whole()
        {
            Assert.AreEqual(12, Badges.All.Length);
            CollectionAssert.AllItemsAreUnique(Badges.All.Select(b => b.key));
            CollectionAssert.AllItemsAreUnique(Badges.All.Select(b => b.name));
            CollectionAssert.AllItemsAreUnique(Badges.All.Select(b => b.colour));
            foreach (var b in Badges.All) Assert.LessOrEqual(b.how.Length, 42, b.name);
        }

        [Test] public void Nothing_is_given_before_the_sixtieth_night()
        {
            Start();
            g.Set(Stat.Cash, Badges.Fortune, "test");
            Assert.IsEmpty(book.Award());
            Assert.IsNull(Trophies.Waiting(g));
        }

        [Test] public void Finishing_gives_what_was_earned()
        {
            Start();
            g.Core.night = Tuning.Nights;
            g.Set(Stat.Cash, Badges.Fortune, "test");
            g.Set(Stat.Trust, 90, "test");
            g.Find<CoffeeHouse>().Data.paper = CoffeeHouse.Give;
            book.Data.nights = Enumerable.Range(1, 59).Select(n => Past(n, 100, 1, n == 50 ? Badges.Crowd : 20)).ToList();
            g.GameOver(Game.NightsDone);
            CollectionAssert.AreEquivalent(new[] { "no-loan", "no-bribe", "no-raid", "back-room", "crowd", "fortune", "steady", "hasan", "trust" }, book.Data.badges);

            // sınırsız oyunda kazanılan kalır, yenisi eklenebilir
            g.KeepPlaying();
            g.Set(Stat.Cash, 10, "test");
            g.Find<Goals>().Data.whales = Badges.Whales;
            CollectionAssert.AreEqual(new[] { "whales" }, book.Award().Select(b => b.key));
            Assert.AreEqual(10, book.Data.badges.Count);
            Assert.AreEqual(Trophies.Board, Trophies.Waiting(g), "çerçeve asılmayı bekler");
        }

        [Test] public void Spoiled_badges_are_not_given()
        {
            Start();
            g.Core.night = Tuning.Nights;
            var debt = g.Find<Debt>();
            Assert.IsTrue(debt.Borrow(Lender.Bank, debt.Offers(Lender.Bank)[0]));
            book.Data.bribes = 1;
            g.Count(Police.Counter);
            g.GameOver(Game.NightsDone);
            foreach (var key in new[] { "no-loan", "no-bribe", "no-raid", "hot-summer", "first" }) CollectionAssert.DoesNotContain(book.Data.badges, key);
        }

        [Test] public void A_lost_game_gives_no_badges() { Start(); g.Core.night = 40; g.GameOver(Police.Ending); Assert.IsEmpty(book.Data.badges); }

        [Test] public void A_game_older_than_the_book_is_not_called_clean()
        {
            Start();
            g.Core.night = Tuning.Nights;
            book.Data.since = 30;
            g.GameOver(Game.NightsDone);
            CollectionAssert.DoesNotContain(book.Data.badges, "no-loan");
            CollectionAssert.DoesNotContain(book.Data.badges, "no-bribe");
            CollectionAssert.Contains(book.Data.badges, "no-raid", "baskınlar eskiden beri sayılıyor");
        }

        /// Satılan eski mekân kayıttan silinir, geceleri yine sayılır.
        [Test] public void Twenty_nights_in_the_back_room_count_after_it_is_sold()
        {
            foreach (var (move, earned) in new[] { (21, true), (20, false) })
            {
                foreach (int since in new[] { 1, 30 })
                {
                    Start();
                    book.Data.since = since;
                    if (since == 1) book.Data.nights = Enumerable.Range(1, 59).Select(n => Past(n, 5, n < move ? 1 : 2)).ToList();
                    g.Core.night = move;
                    g.Set(Stat.Cash, 60000, "test");
                    g.OpenMap();
                    Assert.IsTrue(g.MoveIn(VenueDefs.Of(2).Make(), 0));
                    book.Remember(CareerBook.Opening(2), move);
                    g.Core.past.Clear();
                    g.Core.night = Tuning.Nights;
                    g.GameOver(Game.NightsDone);
                    Assert.AreEqual(earned, book.Data.badges.Contains("back-room"), $"{move}. gecede taşındı, defter {since}. geceden beri");
                }
            }
        }

        [Test] public void The_hardest_level_has_its_badge()
        {
            Start();
            g.Core.difficulty = Level.HotSummer;
            g.Core.night = Tuning.Nights;
            g.GameOver(Game.NightsDone);
            CollectionAssert.Contains(book.Data.badges, "hot-summer");
        }

        [Test] public void Losing_streaks_break_the_run()
        {
            var all = Enumerable.Range(1, 30).Select(n => Past(n, n == 12 ? -5 : 50)).ToList();
            Assert.AreEqual(18, NightLog.BestRun(all));
            all.RemoveAt(20);
            Assert.AreEqual(11, NightLog.BestRun(all), "eksik gece de böler");
        }

        // ---------- duvardaki çerçeve ----------
        [Test] public void The_frame_is_a_gift_without_any_effect()
        {
            Start();
            var d = Catalog.Get(Trophies.Board).NewData();
            Assert.IsTrue(Trophies.Is(Trophies.Board));
            Assert.IsFalse(GameMode.InShop(Catalog.Get(Trophies.Board)));
            Assert.AreEqual(0, ItemStats.Price(d));
            foreach (var m in new[] { Mod.Appeal, Mod.Comfort, Mod.Security, Mod.Privacy }) Assert.AreEqual(0, ItemStats.Value(d, m));
        }

        [Test] public void The_frame_fills_up_with_medals()
        {
            Start();
            int Size() => Catalog.Build(Catalog.Get(Trophies.Board).NewData()).mesh.triangles.Length / 3;
            int empty = Size();
            Assert.AreEqual(0, Badges.Mask(g));
            book.Data.badges.Add(Badges.All[2].key);
            Assert.AreEqual(4, Badges.Mask(g));
            int one = Size();
            book.Data.badges = Badges.All.Select(b => b.key).ToList();
            Assert.Greater(one, empty);
            Assert.Greater(Size(), one);
            Assert.Less(Size(), 12000);
        }
    }
}
