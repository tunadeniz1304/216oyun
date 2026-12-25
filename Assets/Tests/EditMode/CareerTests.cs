using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kariyer özeti: seçimlerden kişilik, en büyük an, oyun sonu ve 60. geceden sonrası.
    public class CareerTests
    {
        Game g;
        [TearDown] public void Down() { Sim.Hold = false; Game.Close(); }

        class Card : CardEvent
        {
            readonly string id; public Func<string, Outcome> choose = _ => Outcome.Done; public Func<string, int> cost = _ => 0;
            public Card(string id) => this.id = id;
            public override string Id => id; public override int Cost(string key) => cost(key); public override Outcome Choose(string key) => choose(key);
        }
        static Trait[] Traits => (Trait[])Enum.GetValues(typeof(Trait));

        CareerBook Open(params GameEvent[] list) { var book = new CareerBook(); g = Make.Day(new Events(list), book); return book; }
        void Pick(string card, string option) { var e = g.Find<Events>(); Assert.IsNull(e.Try(card)); e.Pick(option); e.Continue(); }
        static SaveFile Copy(Game g) => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));

        // ---------- seçimler ----------
        /// Yeni kart yazan, seçeneklerinin hangi huyu gösterdiğini de yazar.
        [Test] public void Every_option_of_every_card_says_something_about_the_boss()
        {
            var missing = new List<string>();
            foreach (var e in EventTexts.All.Where(e => !e.instant && e.id != Career5_4)) foreach (var o in e.options) if (CareerNumbers.Of(e.id, o.key) == null) missing.Add(e.id + " " + o.key);
            Assert.IsEmpty(missing, string.Join(", ", missing));
            foreach (var (card, option, _) in CareerNumbers.Choices) Assert.IsNotNull(EventTexts.Get(card).Option(option));
            Assert.AreEqual(CareerNumbers.Choices.Length, CareerNumbers.Choices.Select(c => c.card + c.option).Distinct().Count());
        }
        const string Career5_4 = "5.4"; // baskında seçen değil, kurtulan vardır

        [Test] public void A_choice_counts_for_what_was_picked_and_what_was_left()
        {
            var b = Open(new Card("2.6")); Pick("2.6", "gift");
            Assert.AreEqual(1, b.Picked(Trait.Generous)); Assert.AreEqual(1, b.Offered(Trait.Generous)); Assert.AreEqual(0, b.Picked(Trait.Fair)); Assert.AreEqual(1, b.Offered(Trait.Fair)); Assert.AreEqual(0, b.Offered(Trait.Greedy));
        }
        [Test] public void What_you_could_not_afford_was_no_choice() { var b = Open(new Card("2.6") { cost = k => k == "soundproof" ? 99999 : 0 }); Pick("2.6", "gift"); Assert.AreEqual(0, b.Offered(Trait.Fair)); Assert.AreEqual(1, b.Picked(Trait.Generous)); }
        [Test] public void The_only_way_out_was_no_choice_either() { var b = Open(new Card("2.6") { cost = k => k == "ignore" ? 0 : 99999 }); Pick("2.6", "ignore"); foreach (var t in Traits) Assert.AreEqual(0, b.Offered(t)); }
        [Test] public void An_option_that_did_not_work_is_not_counted() { var c = new Card("7.1"); var b = Open(c); c.choose = k => k == "haggle" ? Outcome.Again : Outcome.Done; var e = g.Find<Events>(); e.Try("7.1"); e.Pick("haggle"); Assert.AreEqual(0, b.Picked(Trait.Bold)); e.Pick("pay"); Assert.AreEqual(1, b.Picked(Trait.Careful)); }
        [Test] public void The_choice_that_ends_the_game_counts_too() { var c = new Card("7.3"); var b = Open(c); c.choose = _ => { g.GameOver("raid"); return Outcome.Done; }; g.Find<Events>().Try("7.3"); g.Find<Events>().Pick("accept"); Assert.AreEqual(1, b.Picked(Trait.Greedy)); }
        [Test] public void Choosing_who_gets_the_lesson_is_one_choice() { g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 0); var e = g.Find<Events>(); Clear(e); Assert.IsNull(e.Try("9.3")); var b = g.Find<CareerBook>(); int before = b.Picked(Trait.Generous); e.Pick("pay"); e.Pick(e.Card.choices[0].key); Assert.IsNotNull(e.Card.result); Assert.AreEqual(before + 1, b.Picked(Trait.Generous)); }
        [Test] public void Choices_survive_a_save_and_are_counted_once_after_it()
        {
            Open(new Card("2.6")); Pick("2.6", "gift"); var f = Copy(g); var b = new CareerBook(); g = Game.Open(new Events(new Card("2.6")), b); g.Load(f); Assert.AreEqual(1, b.Picked(Trait.Generous)); Pick("2.6", "gift"); Assert.AreEqual(2, b.Picked(Trait.Generous));
        }

        // ---------- kişilik ----------
        /// Ekransız kariyer: rastgele kartlar gelir. likes varsa ve kartta duruyorsa hep onu seçer, yoksa rastgele.
        static Trait? Life(System.Random dice, Trait? likes, int cards)
        {
            var b = new CareerBook(); Game.Open(b).NewGame(); var ids = CareerNumbers.Choices.Select(c => c.card).Distinct().ToArray();
            for (int i = 0; i < cards; i++) { string id = ids[dice.Next(ids.Length)]; var options = CareerNumbers.Choices.Where(c => c.card == id).Select(c => c.trait).ToList(); if (options.Count < 2) continue; b.Count(options, likes is { } l && options.Contains(l) ? l : options[dice.Next(options.Count)]); }
            return b.Nature;
        }
        [Test] public void Whoever_keeps_choosing_one_way_is_known_for_it()
        {
            var dice = new System.Random(5); foreach (var t in Traits) { int right = 0; for (int i = 0; i < 100; i++) if (Life(dice, t, 50) == t) right++; Assert.GreaterOrEqual(right, 95, t.ToString()); }
        }
        [Test] public void A_boss_without_a_habit_can_turn_out_anything()
        {
            var dice = new System.Random(9); var seen = new Dictionary<Trait, int>(); for (int i = 0; i < 400; i++) if (Life(dice, null, 50) is { } t) seen[t] = seen.GetValueOrDefault(t) + 1;
            Debug.Log("HUYLAR rastgele: " + string.Join(", ", seen.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / 4f:0}%")));
            Assert.AreEqual(Traits.Length, seen.Count); foreach (var (t, n) in seen) Assert.That(n, Is.InRange(400 * .05f, 400 * .4f), t.ToString());
        }
        [Test] public void Too_few_choices_say_nothing() { var b = Open(); b.Count(new List<Trait> { Trait.Bold, Trait.Fair }, Trait.Bold); Assert.IsNull(b.Nature); Assert.IsNotEmpty(new CareerSheet(g).boss); }
        [TestCase(90, Trait.Fair)] [TestCase(10, Trait.Greedy)]
        public void The_trust_of_the_guests_tips_the_scale(float trust, Trait want)
        {
            var b = Open(); foreach (var t in new[] { Trait.Fair, Trait.Greedy }) for (int i = 0; i < 3; i++) b.Count(new List<Trait> { Trait.Fair, Trait.Greedy }, t); g.Set(Stat.Trust, trust, "test"); Assert.AreEqual(want, b.Nature);
        }
        [TestCase(90)] [TestCase(10)]
        public void Trust_alone_does_not_make_a_habit(float trust)
        {
            var b = Open(); var two = new List<Trait> { Trait.Careful, Trait.Bold }; for (int i = 0; i < 5; i++) b.Count(two, i < 3 ? Trait.Careful : Trait.Bold); g.Set(Stat.Trust, trust, "test"); Assert.AreEqual(Trait.Careful, b.Nature); StringAssert.StartsWith("Careful", Sheet.choices);
        }
        [Test] public void Every_boss_has_an_own_short_English_sentence()
        {
            var all = Traits.Select(t => CareerNumbers.Boss(t)).Append(CareerNumbers.Boss(null)).ToList(); CollectionAssert.AllItemsAreUnique(all.Select(x => x.name)); CollectionAssert.AllItemsAreUnique(all.Select(x => x.words));
            foreach (var (name, words) in all) { Assert.LessOrEqual(words.Length, 90, words); Assert.IsFalse(LangCheck.IsTurkish(words), words); Assert.IsFalse(LangCheck.IsTurkish(name), name); StringAssert.EndsWith(".", words); }
        }

        // ---------- en büyük an ----------
        (CareerBook b, Goals goals) Big(int tier) { var b = new CareerBook(); var goals = new Goals(); g = Make.Map(goals, new Moving(), b); g.MoveIn(Make.Room(), 0); for (int t = 2; t <= tier; t++) { g.SkipNight(); g.NextDay(); g.OpenMap(); g.MoveIn(Make.Room(t), 0); } return (b, goals); }
        CareerSheet Sheet => new(g);

        [Test] public void The_first_opening_is_the_first_moment() { Big(1); StringAssert.Contains("first", Sheet.moment); Assert.AreEqual(1, Sheet.momentNight); }
        [Test] public void A_good_night_is_bigger_than_the_opening() { var p = new Probe { onEnd = _ => { if (g.Night == 2) g.Add(Stat.Cash, 850, "Hi-Lo"); } }; g = Make.Day(p, new CareerBook()); for (int i = 0; i < 3; i++) { g.SkipNight(); g.NextDay(); } StringAssert.Contains("$850", Sheet.moment); Assert.AreEqual(2, Sheet.momentNight); }
        [Test] public void A_bigger_house_is_bigger_than_a_good_night() { Big(2); g.SkipNight(); string club = Sheet.moment; StringAssert.Contains("nightclub", club); Assert.AreEqual(2, Sheet.momentNight); Big(3); g.SkipNight(); StringAssert.Contains("casino", Sheet.moment); Assert.AreEqual(3, Sheet.momentNight); }
        [Test] public void Nothing_beats_being_number_one() { var (_, goals) = Big(3); g.SkipNight(); g.NextDay(); goals.Reach(Goals.FirstWhale); g.SkipNight(); g.NextDay(); goals.Reach(Goals.NumberOne); StringAssert.Contains("number one", Sheet.moment); Assert.AreEqual(5, Sheet.momentNight); }
        [Test] public void Getting_through_a_raid_is_remembered_but_losing_to_one_is_not()
        {
            var b = new CareerBook(); var p = new Probe(); g = Make.Day(p, b); g.OpenNight(); g.Count(Police.Counter); while (g.Phase == Phase.Night) g.Tick(1); Assert.IsTrue(b.Data.moments.Exists(m => m.key == CareerBook.Raid && m.night == 1)); StringAssert.Contains("raid", Sheet.moment);
            b = new CareerBook(); g = Make.Day(b); g.OpenNight(); g.Count(Police.Counter); g.GameOver(Police.Ending); Assert.AreEqual(0, b.NightOf(CareerBook.Raid));
        }
        [Test] public void A_goal_from_before_this_book_counts_without_a_night() { var (_, goals) = Big(3); goals.Data.done.Add(Goals.NumberOne); StringAssert.Contains("number one", Sheet.moment); Assert.AreEqual(0, Sheet.momentNight); }

        // ---------- özet ----------
        static string Value(List<(string name, string value)> rows, string name) => rows.Find(r => r.name == name).value;

        [Test] public void The_sheet_adds_up_every_night()
        {
            var dice = new System.Random(3); int sum = 0, best = int.MinValue; var p = new Probe { onEnd = _ => g.Add(Stat.Cash, dice.Next(-300, 900), "Hi-Lo") }; g = Make.Day(p, new CareerBook());
            for (int i = 0; i < 20; i++) { g.SkipNight(); sum += g.Report.Profit; best = Mathf.Max(best, g.Report.Profit); g.NextDay(); }
            Assert.AreEqual(sum, Sheet.profit); Assert.AreEqual(Lang.Money(best), Sheet.money.Find(r => r.name.StartsWith("Best night")).value); Assert.AreEqual(Lang.Money(g.Cash), Value(Sheet.money, "Cash"));
        }
        [Test] public void Old_venues_are_listed_with_what_became_of_them()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 0); var old = g.Find<OldVenues>();
            CollectionAssert.AreEqual(new[] { ("Back room", "Your place") }, Sheet.venues); Next(2); Assert.AreEqual(2, Sheet.venues.Count); Assert.AreEqual("Sold", Sheet.venues[0].value); Assert.AreEqual("Your place", Sheet.venues[1].value);
            void Next(int tier) { g.SkipNight(); g.NextDay(); Clear(g.Find<Events>()); g.OpenMap(); Assert.IsTrue(g.MoveIn(VenueDefs.Of(tier).Make(), 0)); }
            Assert.IsNotNull(old);
        }
        [Test] public void Debts_are_only_there_when_there_are_any()
        {
            var debt = new Debt(); g = Make.Day(debt, new CareerBook()); Assert.IsNull(Value(Sheet.money, "Still owed")); debt.Borrow(Lender.Shark, 1000); Assert.AreEqual(Lang.Money(1300), Value(Sheet.money, "Still owed"));
        }
        [Test] public void Trust_and_reputation_are_written_plainly() { Open(); g.Set(Stat.Trust, 80, "test"); g.Set(Stat.Reputation, 63, "test"); Assert.AreEqual("High (80)", Value(Sheet.city, "Customer trust")); Assert.AreEqual("63", Value(Sheet.city, "Reputation")); }
        [Test] public void The_place_in_the_city_is_todays()
        {
            var rivals = new Rivals(); g = Make.Day(rivals, new CareerBook()); Assert.AreEqual(4, rivals.Standing); rivals.Data.ourDays.Add(1000000); Assert.AreEqual(1, rivals.Standing); Assert.AreEqual("1 of 4", Value(Sheet.city, "City ranking"));
        }
        [Test] public void Without_the_other_systems_the_sheet_still_opens() { g = Make.Day(new CareerBook()); var s = Sheet; Assert.IsNotEmpty(s.title); Assert.IsNotEmpty(s.venues); Assert.IsNull(s.reason); }

        // ---------- oyunun sonu ----------
        [TestCase("raid", "raided")] [TestCase("debt", "debts")] [TestCase(Game.NightsDone, "60 nights")]
        public void Every_ending_opens_the_same_sheet_with_its_reason(string ending, string word)
        {
            Open(new Card("2.6")); Pick("2.6", "gift"); g.SkipNight(); g.GameOver(ending); var s = Sheet; StringAssert.Contains(word, s.reason); Assert.AreEqual(g.Core.career.profit, s.profit);
            var f = Copy(g); g = Game.Open(new Events(new Card("2.6")), new CareerBook()); g.Load(f); Assert.AreEqual(Phase.Over, g.Phase); var t = Sheet; Assert.AreEqual(s.reason, t.reason); Assert.AreEqual(s.moment, t.moment); Assert.AreEqual(s.choices, t.choices); CollectionAssert.AreEqual(s.money, t.money);
        }
        /// Az çıkan huy hep seçilmişse patron odur; satır da onunla başlar, yoksa cümleyle çelişir.
        [Test] public void The_choices_start_with_what_the_boss_is_known_for()
        {
            var b = Open(); var both = new List<Trait> { Trait.Fair, Trait.Bold }; for (int i = 0; i < 12; i++) b.Count(both, i < 7 ? Trait.Fair : Trait.Bold); for (int i = 0; i < 6; i++) b.Count(new List<Trait> { Trait.Generous, Trait.Bold }, Trait.Generous);
            Assert.AreEqual(Trait.Generous, b.Nature); Assert.AreEqual("Generous 6 of 6, fair 7 of 12, bold 5 of 18", Sheet.choices);
        }
        [TestCase("raid", "Sealed")] [TestCase("debt", "Seized")] [TestCase(Game.NightsDone, "Your place")]
        public void A_lost_place_is_not_yours_any_more(string ending, string status)
        {
            Open(); g.GameOver(ending); Assert.AreEqual(status, Sheet.venues[^1].value); bool lost = ending != Game.NightsDone; Assert.AreEqual(lost, Sheet.money.Exists(r => r.name == "Your venues were worth")); Assert.AreEqual(!lost, Sheet.money.Exists(r => r.name == "Your venues are worth"));
        }
        [Test] public void The_menu_says_that_a_lost_game_is_over()
        {
            Open(); StringAssert.StartsWith("Continue", CareerSheet.MenuLine(Copy(g))); g.GameOver("raid"); StringAssert.StartsWith("How it ended", CareerSheet.MenuLine(Copy(g)));
            Open(); g.GameOver(Game.NightsDone); StringAssert.StartsWith("Continue", CareerSheet.MenuLine(Copy(g)));
        }
        [Test] public void Only_the_last_page_is_drawn_here() { var b = Open(); foreach (var p in new[] { Phase.Map, Phase.Report, Phase.Day }) Assert.IsFalse(b.DrawPage(p, new UnityEngine.UIElements.VisualElement())); }

        // ---------- bütün oyunla ----------
        static void Clear(Events e) { while (e.Card != null) { var c = e.Card; if (c.result == null && !c.stuck) e.Pick(c.choices.First(x => x.why == null).key); e.Continue(); } }

        [Test] public void The_jump_goes_to_the_last_night_and_the_next_one_opens()
        {
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 0); g.SkipNight(); g.NextDay(); var events = g.Find<Events>(); Clear(events); g.Set(Stat.Cash, 20000, "test");
            g.Find<CareerBook>().JumpTo(Tuning.Nights); Assert.AreEqual(60, g.Night); g.SkipNight(); Assert.AreEqual(60, g.Report.night); g.NextDay(); Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual(Game.NightsDone, g.Ending); StringAssert.Contains("60 nights", Sheet.reason);

            // kayıttan açılınca da sürer
            var f = Copy(g); g = Game.Open(Game.FindSystems()); g.Load(f); Assert.AreEqual(Phase.Over, g.Phase); g.KeepPlaying(); Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(61, g.Night); Assert.IsNull(Sheet.reason);

            // hedefler sürer
            var goals = g.Find<Goals>(); Assert.IsFalse(goals.IsDone(VenueDefs.SecondTable)); foreach (var t in new[] { "hilo", "barbut" }) { var d = Catalog.Get(t).NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle(); } Assert.IsTrue(goals.IsDone(VenueDefs.SecondTable));

            // olaylar sürer
            var staff = g.Find<Staff>(); foreach (var d in g.Venue.hall.items) if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            events = g.Find<Events>(); int seen = events.Data.seen.Sum(s => s.times); for (int n = 61; n < 68; n++) { for (int i = 0; i < 5; i++) { events.Step(); Clear(events); } g.Set(Stat.Cash, 20000, "test"); foreach (var d in g.Venue.hall.items) if (Staff.NeedsDealer(d) && staff.DealerOf(d.id) == null) staff.Assign(staff.ForceHire(Role.Dealer), d.id); /* kartın ilk seçeneği krupiyeyi kovmuş olabilir */ Assert.AreEqual(n, g.Night); Assert.IsTrue(g.OpenNight(), $"gece {n}: {g.WhyClosed()}"); for (int i = 0; i < 1000 && g.Phase == Phase.Night; i++) { Clear(events); g.Tick(.1f); g.Set(Stat.Heat, 0, "test"); } Assert.AreEqual(Phase.Report, g.Phase); g.NextDay(); }
            Assert.Greater(events.Data.seen.Sum(s => s.times), seen + 2); Assert.AreEqual(Phase.Day, g.Phase);
        }
        [Test] public void A_save_from_before_this_book_opens()
        {
            Open(new Card("2.6")); g.SkipNight(); g.NextDay(); var f = Copy(g); f.systems.RemoveAll(s => s.id == nameof(CareerBook)); var b = new CareerBook(); g = Game.Open(new Events(new Card("2.6")), b); g.Load(f); Assert.IsNull(b.Nature); Assert.IsNotEmpty(Sheet.moment); Pick("2.6", "gift"); Assert.AreEqual(1, b.Picked(Trait.Generous));
        }
    }
}
