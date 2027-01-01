using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Polis ve soygun: 5.4 baskın, 5.1 komiser, 4.3 soygun, devriye.
    public class PoliceTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police; Patrol patrol; Staff staff; SecurityNotes notes;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        void Open(int tier = 1, int night = 10, int seed = 7, int cash = 4000, float heat = 50)
        {
            events = new Events(new RaidEvent(), new CommissionerEvent(), new RobberyEvent());
            police = new Police(); patrol = new Patrol(); staff = new Staff(); notes = new SecurityNotes();
            g = Make.Map(events, police, patrol, staff, notes);
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Core.night = night;
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, heat, "test");
        }
        void Night() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1); }
        /// F1'den baskın. Isı 0 iken kendiliğinden baskın planlanmaz, testi bozmaz.
        void Raid(float heat)
        {
            g.Set(Stat.Heat, 0, "test");
            Night();
            g.Set(Stat.Heat, heat, "test");
            Assert.IsNull(events.Try("5.4"));
        }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);

        // ---------- baskının gelişi ----------
        /// Bin ayrı gece. Yalnız baskının sistemleri açılır, saat ikişer saniye ilerler.
        int Raids(float heat, int night = 10, int nights = 1000)
        {
            int raids = 0;
            for (int seed = 0; seed < nights; seed++)
            {
                events = new Events(new RaidEvent());
                g = Make.Map(events, new Police());
                g.Core.seed = seed * 7919;
                g.MoveIn(Make.Room(), 0);
                g.Core.night = night;
                g.Set(Stat.Heat, heat, "test");
                g.OpenNight();
                while (g.Phase == Phase.Night && events.Card == null) g.Tick(2);
                if (events.Card?.what is RaidEvent) raids++;
                Sim.Hold = false;
            }
            return raids;
        }
        [Test] public void At_heat_20_there_is_no_raid_in_a_thousand_nights() => Assert.AreEqual(0, Raids(20));
        [Test] public void At_heat_90_there_are_about_180_raids_in_a_thousand_nights() => Assert.That(Raids(90), Is.InRange(145, 215));
        [TestCase(1)] [TestCase(3)] public void The_first_three_nights_are_safe(int night) => Assert.AreEqual(0, Raids(100, night, 200));
        [Test] public void The_fourth_night_is_not() => Assert.That(Raids(100, 4, 300), Is.InRange(80, 130));

        [Test] public void The_same_evening_brings_the_same_raid_again()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                float When()
                {
                    Open(seed: seed, heat: 100); g.OpenNight();
                    while (g.Phase == Phase.Night && events.Card == null) g.Tick(.5f);
                    float at = events.Card == null ? -1 : g.Clock; Sim.Hold = false; return at;
                }
                Assert.AreEqual(When(), When());
            }
        }
        // ---------- şans gece içinde ısıyla değişir (#1161) ----------
        /// Isı gecenin 10. saniyesinde değişir. Gelen baskınlar yeni şansa uyar, göstergede de o yazar.
        int Raids(float from, float to, out float shown)
        {
            int raids = 0; shown = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                events = new Events(new RaidEvent()); g = Make.Map(events, new Police()); g.Core.seed = seed * 7919; g.MoveIn(Make.Room(), 0); g.Core.night = 10;
                g.Set(Stat.Heat, from, "test"); g.OpenNight(); while (g.Clock < 10) g.Tick(1);
                g.Set(Stat.Heat, to, "test"); shown = RaidRisk.Chance(g);
                while (g.Phase == Phase.Night && events.Card == null) g.Tick(1);
                if (events.Card?.what is RaidEvent) raids++;
                Sim.Hold = false;
            }
            return raids;
        }
        [TestCase(100, 20)] [TestCase(100, 60)] [TestCase(0, 100)] [TestCase(60, 90)]
        public void Raids_follow_the_heat_of_the_moment(float from, float to)
        {
            float real = Raids(from, to, out float shown) / 600f;
            Assert.AreEqual(PoliceNumbers.RaidChance(to), shown); Assert.AreEqual(shown, real, .06f);
        }
        /// Saati geçtiği halde gelmeyen polis, ısı sonradan yükselince aynı gece gelebilir.
        [Test] public void Late_heat_can_still_bring_them()
        {
            int raids = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                Open(seed: seed, heat: 0); g.OpenNight(); while (g.Clock < 56) g.Tick(1);
                Assert.IsNull(events.Card); g.Set(Stat.Heat, 100, "test"); g.Tick(1); g.Tick(1);
                if (events.Card?.what is RaidEvent) raids++;
                Sim.Hold = false;
            }
            Assert.That(raids, Is.InRange(10, 33));
        }
        /// Gözcünün indirimi kapıda, ısı ipucunda ve kartta aynıdır.
        [Test] public void The_lookout_lowers_the_bribe_everywhere()
        {
            Open(2, cash: 20000, heat: 90); int full = RaidRisk.Bribe(g);
            var look = new Stub { mods = m => m.Times(Rooms.RaidBribe, .8f, "Test") };
            events = new Events(new RaidEvent()); g = Make.Map(events, new Police(), look); g.MoveIn(Make.Room(2), 0); g.Core.night = 10; g.Set(Stat.Cash, 20000, "test"); g.Set(Stat.Heat, 90, "test");
            int less = RaidRisk.Bribe(g); Assert.AreEqual(Mathf.RoundToInt(full * .8f), less);
            StringAssert.Contains(Lang.Money(less), RaidRisk.Tip(g)); g.Set(Stat.Heat, 0, "test"); g.OpenNight(); g.Tick(1); g.Set(Stat.Heat, 90, "test"); Assert.IsNull(events.Try("5.4")); Assert.AreEqual(less, Option("bribe").cost);
        }
        class Stub : GameSystem { public System.Action<ModSheet> mods; public override void Mods(ModSheet m) => mods(m); }

        [Test] public void It_never_comes_as_an_ordinary_card() => Assert.AreEqual(0, new RaidEvent().Weight);
        [Test] public void It_cannot_be_called_by_day() { Open(); Assert.AreEqual("This cannot happen now", events.Try("5.4")); Assert.IsNull(events.Card); }
        [Test] public void The_lights_come_on_when_the_police_enter() { Open(); Night(); g.LightsOff = true; events.Try("5.4"); Assert.IsFalse(g.LightsOff); }

        // ---------- rüşvet ----------
        /// Avukat ücretinin üçte biri, ısı 80'den sonra yarısı (#414).
        [TestCase(1, 30, 600)] [TestCase(1, 79, 600)] [TestCase(1, 80, 900)] [TestCase(2, 60, 2700)] [TestCase(2, 100, 4050)] [TestCase(3, 60, 13500)] [TestCase(3, 90, 20250)]
        public void The_bribe_is_a_fixed_price_that_does_not_look_at_the_cash(int tier, float heat, int price)
        {
            foreach (int cash in new[] { 200, 200000 })
            {
                Open(tier, cash: cash); Raid(heat);
                Assert.AreEqual(price, Option("bribe").cost); Assert.Less(price, Option("lawyer").cost);
                Assert.AreEqual(cash < price ? "Not enough cash" : null, Option("bribe").why);
                Sim.Hold = false;
            }
            Open(tier, cash: price); Raid(heat); Assert.IsNull(Option("bribe").why, "tam parası varken açık");
        }
        [TestCase(50, "90%")] [TestCase(70, "70%")] [TestCase(90, "50%")]
        public void The_button_says_how_often_the_bribe_works(float heat, string chance) { Open(); Raid(heat); Assert.AreEqual(chance, $"{Option("bribe").chance.Value * 100:0}%"); }

        [Test] public void An_accepted_bribe_is_paid_and_ends_the_raid()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Open(seed: seed, cash: 4000); Raid(50);
                events.Pick("bribe");
                if (events.Card.result == null) continue;
                Assert.AreEqual(4000 - PoliceNumbers.Bribe(1, 50), g.Cash);
                events.Continue(); g.Tick(1);
                Assert.AreEqual(Phase.Night, g.Phase); Assert.IsNull(events.Card);
                return;
            }
            Assert.Fail("rüşvet hiç tutmadı");
        }
        [Test] public void A_refused_bribe_gives_the_money_back_and_the_others_stay_open()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Open(tier: 2, seed: seed, cash: 20000); police.TestDoor = true; Raid(90);
                events.Pick("bribe");
                if (events.Card.result != null) { Sim.Hold = false; continue; }
                Assert.AreEqual(20000, g.Cash); StringAssert.Contains("pushes the envelope back", events.Card.line);
                Assert.AreEqual("Already tried", Option("bribe").why); Assert.IsNull(Option("backdoor").why); Assert.IsNull(Option("lawyer").why);
                events.Pick("lawyer"); events.Continue(); g.Tick(1); Assert.AreEqual(Phase.Night, g.Phase);
                return;
            }
            Assert.Fail("rüşvet hep tuttu");
        }
        [TestCase(50, .9f)] [TestCase(70, .7f)] [TestCase(90, .5f)]
        public void The_bribe_works_as_often_as_the_table_says(float heat, float chance)
        {
            int ok = 0; const int runs = 400;
            for (int seed = 0; seed < runs; seed++) { Open(seed: seed * 31); Raid(heat); events.Pick("bribe"); if (events.Card.result != null) ok++; Sim.Hold = false; }
            Assert.AreEqual(chance, ok / (float)runs, .07f);
        }
        [Test] public void With_no_cash_there_is_no_bribe() { Open(cash: 0); Raid(50); Assert.IsNotNull(Option("bribe").why); g.Set(Stat.Cash, -300, "test"); }

        // ---------- gizli çıkış ----------
        [Test] public void Without_the_room_the_hidden_exit_is_shut() { Open(2); Raid(50); Assert.AreEqual("You need the secret entrance.", Option("backdoor").why); }
        [Test] public void The_secret_entrance_room_opens_the_hidden_exit()
        {
            Open(2); g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.SecretEntrance), x = 0, z = -8, w = 4, d = 4, door = 0 });
            Raid(50); Assert.IsNull(Option("backdoor").why);
        }
        [Test] public void The_hidden_exit_saves_most_nights_but_costs_some_reputation()
        {
            int ok = 0; const int runs = 300;
            for (int seed = 0; seed < runs; seed++)
            {
                Open(2, seed: seed * 31); police.TestDoor = true; g.Set(Stat.Reputation, 50, "test"); Raid(90); events.Pick("backdoor");
                bool saved = events.Card.result != null; if (saved) ok++;
                Assert.AreEqual(50 - (saved ? PoliceNumbers.DoorReputation : PoliceNumbers.FailedReputation), g.Get(Stat.Reputation)); Assert.AreEqual(4000, g.Cash); Sim.Hold = false;
            }
            Assert.AreEqual(PoliceNumbers.DoorChance, ok / (float)runs, .08f);
        }

        // ---------- avukat ----------
        [TestCase(1)] [TestCase(2)] [TestCase(3)] public void A_lawyer_always_works_but_is_expensive(int tier)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Open(tier, seed: seed, cash: 50000); Raid(100); int price = Option("lawyer").cost; Assert.AreEqual(PoliceNumbers.Lawyer[tier - 1], price); events.Pick("lawyer");
                Assert.IsNotNull(events.Card.result); Assert.AreEqual(50000 - price, g.Cash); events.Continue(); g.Tick(1); Assert.AreEqual(Phase.Night, g.Phase);
            }
        }
        [Test] public void A_lawyer_you_cannot_pay_is_shut() { Open(cash: PoliceNumbers.Lawyer[0] - 1); Raid(50); Assert.AreEqual("Not enough cash", Option("lawyer").why); }

        // ---------- sonrası ----------
        [Test] public void After_a_raid_the_heat_falls() { Open(cash: 20000); Raid(100); events.Pick("lawyer"); Assert.AreEqual(PoliceNumbers.HeatAfterLawyer, g.Get(Stat.Heat)); }
        [Test] public void A_raid_never_makes_a_cool_place_hotter() { Open(cash: 20000); Raid(35); events.Pick("lawyer"); Assert.AreEqual(35, g.Get(Stat.Heat)); }
        [Test] public void Raids_are_counted_for_the_career() { Open(cash: 20000); Raid(50); Assert.AreEqual(1, g.CountOf(Police.Counter)); }

        [Test] public void When_nothing_works_the_game_ends()
        {
            Open(cash: 0); Raid(90);
            Assert.IsTrue(events.Card.stuck); Assert.AreEqual(Phase.Night, g.Phase, "oyuncu önce kartı okur");
            events.Continue(); g.Tick(.02f);
            Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual("raid", g.Ending); Assert.IsNull(events.Card);
        }
        [Test] public void A_refused_bribe_without_money_for_a_lawyer_ends_the_game()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Open(seed: seed, cash: 500); Raid(90); events.Pick("bribe");
                if (events.Card.result != null) { Sim.Hold = false; continue; }
                Assert.AreEqual(500, g.Cash, "zarf geri geldi"); Assert.IsTrue(events.Card.stuck); events.Continue(); g.Tick(.02f); Assert.AreEqual("raid", g.Ending);
                return;
            }
            Assert.Fail("rüşvet hep tuttu");
        }
        [Test] public void The_night_cannot_run_out_on_an_open_raid() { Open(); Raid(50); while (g.Phase is Phase.Night or Phase.Closing) g.Tick(1); Assert.AreEqual(Phase.Over, g.Phase); Assert.AreEqual("raid", g.Ending); }
        [Test] public void Another_card_waiting_behind_it_does_not_hide_the_end()
        {
            Open(cash: 0); Raid(90); Assert.IsNull(events.Try("5.1")); events.Continue();
            Assert.IsInstanceOf<CommissionerEvent>(events.Card.what); g.Tick(.02f); Assert.AreEqual("raid", g.Ending);
        }

        // ---------- kayıt ----------
        [Test] public void Quitting_in_the_middle_of_a_raid_returns_to_that_evening()
        {
            Open(heat: 0); SaveFile last = null; g.OnSave = f => last = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(f));
            Raid(90); g.Save(); // gece kayıt alınmaz
            events = new Events(new RaidEvent()); police = new Police(); g = Game.Open(events, police, new Staff()); g.Load(last);
            Assert.AreEqual(Phase.Day, g.Phase); Assert.IsNull(g.Ending); Night(); for (int i = 0; i < 10; i++) g.Tick(1); Assert.AreEqual(Phase.Night, g.Phase);
        }

        // ---------- hızlı geçiş ----------
        [Test] public void Skipping_nights_stops_at_a_raid()
        {
            Open(heat: 100); int nights = 0;
            for (; nights < 40; nights++)
            {
                g.Set(Stat.Heat, 100, "test");
                if (!g.SkipNight()) break;
                g.NextDay();
            }
            Assert.Less(nights, 40, "kırk gecede baskın gelmedi"); Assert.IsFalse(g.Skipping);
            Assert.AreEqual(Phase.Night, g.Phase); Assert.IsInstanceOf<RaidEvent>(events.Card.what);
            Assert.IsFalse(g.SkipNight(), "cevaplanmadan geçilmez"); Assert.IsInstanceOf<RaidEvent>(events.Card.what);
            g.Set(Stat.Cash, 20000, "test"); events.Pick("lawyer"); events.Continue(); Assert.IsTrue(g.SkipNight()); Assert.AreEqual(Phase.Report, g.Phase);
        }
        [Test] public void Without_a_raid_a_skipped_night_ends() { Open(heat: 0); Assert.IsTrue(g.SkipNight()); Assert.AreEqual(Phase.Report, g.Phase); }

        // ---------- 5.1 komiser ----------
        [TestCase(1, 5)] [TestCase(2, 10)] [TestCase(3, 20)] public void Paying_Haydar_cools_the_place_down(int tier, int cooler)
        {
            Open(tier); Assert.IsNull(events.Try("5.1")); int price = Option("pay").cost;
            Assert.AreEqual(PoliceNumbers.Haydar[tier - 1], price); StringAssert.Contains(Lang.Money(price), events.Card.line);
            events.Pick("pay"); Assert.AreEqual(4000 - price, g.Cash); Assert.AreEqual(50 - cooler, g.Get(Stat.Heat)); // bedel artsa da etkisi aynı (#439)
        }
        [Test] public void Refusing_him_brings_heat_and_trust()
        {
            Open(); float trust = g.Get(Stat.Trust); events.Try("5.1"); events.Pick("refuse");
            Assert.AreEqual(50 + PoliceNumbers.RefuseHeat, g.Get(Stat.Heat)); Assert.AreEqual(trust + PoliceNumbers.RefuseTrust, g.Get(Stat.Trust)); Assert.AreEqual(4000, g.Cash);
        }
        [Test] public void Without_money_he_can_still_be_refused() { Open(cash: 50); events.Try("5.1"); Assert.AreEqual("Not enough cash", Option("pay").why); Assert.IsNull(Option("refuse").why); }
        [Test] public void He_comes_on_the_third_night() { Open(night: 3, heat: 0); g.OpenNight(); while (g.Clock < 12 && events.Card == null) g.Tick(1); Assert.IsInstanceOf<CommissionerEvent>(events.Card?.what); }

        // ---------- 4.3 soygun ----------
        /// Olayı çözer, giden parayı döndürür.
        int Robbed() { int before = g.Cash; Assert.IsNull(events.Try("4.3")); events.Attend(events.Lives.Single()); Assert.IsEmpty(events.Lives); return before - g.Cash; }

        [TestCase(0, .1f)] [TestCase(1, .35f)] [TestCase(3, .85f)]
        public void Guards_block_some_robberies_but_never_all(int guards, float chance)
        {
            int blocked = 0; const int runs = 400;
            for (int seed = 0; seed < runs; seed++)
            {
                Open(seed: seed * 31, heat: 0); for (int i = 0; i < guards; i++) staff.ForceHire(Role.Guard); g.Set(Stat.Cash, 4000, "test"); Night();
                int lost = Robbed(); Assert.That(lost, Is.EqualTo(0).Or.EqualTo(1200)); if (lost == 0) blocked++;
            }
            Assert.AreEqual(chance, blocked / (float)runs, .07f); Assert.Less(blocked, runs);
        }
        [Test] public void Ten_robberies_in_one_night_do_not_all_end_the_same_way()
        {
            Open(heat: 0); staff.ForceHire(Role.Guard); staff.ForceHire(Role.Guard); Night(); int blocked = 0;
            for (int i = 0; i < 30; i++) { g.Set(Stat.Cash, 4000, "test"); if (Robbed() == 0) blocked++; }
            Assert.That(blocked, Is.InRange(8, 27));
        }
        [Test] public void An_ignored_robber_always_gets_away()
        {
            Open(heat: 0); for (int i = 0; i < 5; i++) staff.ForceHire(Role.Guard); g.Set(Stat.Cash, 4000, "test"); Night(); events.Try("4.3");
            for (int i = 0; i < 30; i++) g.Tick(1); Assert.IsEmpty(events.Lives); Assert.AreEqual(2800, g.Cash); Assert.AreEqual(-1200, g.Core.today.lines.Single(l => l.why == "Robbery").amount);
        }
        [Test] public void A_steel_safe_halves_the_loss() { Open(heat: 0); g.Venue.hall.items.Add(new ItemData { id = 5, type = "safe" }); Night(); events.Try("4.3"); for (int i = 0; i < 30; i++) g.Tick(1); Assert.AreEqual(3400, g.Cash); }
        [Test] public void With_an_empty_till_nobody_comes() { Open(cash: 0, heat: 0); Night(); Assert.AreEqual("This cannot happen now", events.Try("4.3")); }
        [Test] public void Robbers_come_less_for_a_thin_till_and_like_weak_security()
        {
            Open(cash: 0); var e = (RobberyEvent)events.Find("4.3"); Assert.IsFalse(e.CanHappen()); g.Set(Stat.Cash, PoliceNumbers.RobberyCash / 2, "test"); Assert.IsTrue(e.CanHappen()); float thin = e.Chance; g.Set(Stat.Cash, PoliceNumbers.RobberyCash, "test"); Assert.AreEqual(thin * 2, e.Chance, .0001f);
            float alone = e.Chance; staff.ForceHire(Role.Guard); Assert.Less(e.Chance, alone); for (int i = 0; i < 9; i++) staff.ForceHire(Role.Guard); Assert.Greater(e.Chance, 0);
        }
        [Test] public void The_first_three_nights_have_no_robber() { Open(night: 3); Assert.IsFalse(events.Find("4.3").CanHappen()); Open(night: 4); Assert.IsTrue(events.Find("4.3").CanHappen()); }
        /// Eşyanın önü yerel -z. Soyguncu kasayla duvarın arasında kalırsa oyuncu onu göremez.
        [TestCase(0, 2f, 1.3f)] [TestCase(90, .3f, 3f)] [TestCase(180, 2f, 4.7f)] [TestCase(270, 3.7f, 3f)]
        public void The_robber_stands_in_front_of_the_safe(float yaw, float x, float z)
        {
            var at = RobberyEvent.Front(Obb.Of(new Vector2(2, 3), yaw, Vector2.zero, new Vector2(1.4f, 2.6f)));
            Assert.AreEqual(x, at.x, .001f); Assert.AreEqual(z, at.y, .001f);
        }
        [Test] public void The_shared_texts_return_after_the_night()
        {
            var t = EventTexts.Get("4.3"); var (solved, missed) = (t.solved, t.missed); Open(heat: 0); Night(); events.Try("4.3"); for (int i = 0; i < 30; i++) g.Tick(1);
            StringAssert.Contains("$1,200", t.missed); g.SkipNight(); Assert.AreEqual(solved, t.solved); Assert.AreEqual(missed, t.missed);
        }

        // ---------- hırsızın notları (#912) ----------
        /// Fedai ve kamera varsa soygun çoğunlukla püskürtülür; notlar o geceki raporda kalır ve kayda girer.
        [Test] public void A_blocked_robbery_leaves_at_most_two_thief_notes_in_the_report()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                Open(seed: seed, heat: 0);
                for (int i = 0; i < 3; i++) staff.ForceHire(Role.Guard);
                Night();
                int before = g.Cash;
                Assert.IsNull(events.Try("4.3"));
                events.Attend(events.Lives.Single());
                if (g.Cash != before) continue; // soyguncu kaçtı, not yok

                var lines = notes.Lines();
                Assert.That(lines.Count, Is.InRange(1, SecurityNotes.Most));
                foreach (var line in lines) StringAssert.StartsWith(SecurityNotes.Prefix, line);
                Assert.AreEqual(lines.Count, g.Core.today.notes.Count(SecurityNotes.IsNote));
                g.SkipNight();
                CollectionAssert.AreEqual(lines, g.Report.notes.Where(SecurityNotes.IsNote).ToArray());
                Assert.AreEqual(SecurityNotes.Hint, g.Report.thiefHint);

                var saved = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
                Assert.AreEqual(1, saved.systems.Count(s => s.id == "SecurityNotes"));
                events = new Events(new RaidEvent(), new RobberyEvent()); police = new Police(); staff = new Staff(); notes = new SecurityNotes();
                g = Game.Open(events, police, staff, notes);
                g.Load(saved);
                Assert.IsNotEmpty(notes.Data.notes);
                foreach (var line in lines) CollectionAssert.Contains(notes.Lines(), line);
                return;
            }
            Assert.Fail("soygun hiç püskürtülmedi");
        }

        [Test] public void A_robbery_that_gets_away_leaves_no_thief_notes()
        {
            Open(heat: 0); Night(); Assert.IsNull(events.Try("4.3"));
            for (int i = 0; i < 30; i++) g.Tick(1);
            Assert.IsEmpty(notes.Lines()); Assert.IsEmpty(g.Core.today.notes);
        }

        /// Açık notlar mevcut açığı söyler; önlem alınınca yerleri boşalır, yeni soygun eskileri değiştirir.
        [Test] public void Thief_notes_name_current_gaps_and_close_when_the_measure_is_taken()
        {
            Open(heat: 0);
            g.Venue.hall.room.w = 20; g.Venue.hall.room.d = 12;
            var bar = Catalog.Get("bar").NewData(); (bar.id, bar.x, bar.z) = (g.Venue.hall.nextId++, 5, 3); g.Venue.hall.items.Add(bar);
            notes.Repelled();
            Assert.AreEqual(SecurityNotes.Most, notes.Data.notes.Count);
            CollectionAssert.AreEqual(new[] { SecurityNotes.Guard, SecurityNotes.Camera }, notes.Data.notes);
            var lines = notes.Lines();
            StringAssert.Contains("bouncer", lines.Single(l => l.Contains("bouncer")));
            string cameraLine = lines.Single(l => l.Contains("camera"));
            StringAssert.Contains("cash", cameraLine); StringAssert.Contains("bar counter", cameraLine);

            staff.ForceHire(Role.Guard);
            notes.Prune();
            Assert.AreEqual(SecurityNotes.Camera, notes.Data.notes.Single(), "fedai notu kapandı");

            notes.Repelled();
            CollectionAssert.AreEqual(new[] { SecurityNotes.Camera, SecurityNotes.Vault }, notes.Data.notes, "yeni notlar eskilerin yerine geçti");
            police.TestVault = true;
            notes.Prune();
            Assert.AreEqual(SecurityNotes.Camera, notes.Data.notes.Single(), "kasa odası notu kapandı");

            var camera = Catalog.Get("camera").NewData(); (camera.id, camera.host, camera.u) = (g.Venue.hall.nextId++, -1, 6);
            g.Venue.hall.items.Add(camera);
            Assert.IsTrue(Zones.SeesCash(g));
            notes.Prune();
            Assert.IsEmpty(notes.Data.notes, "kamera parayı görünce not kapandı");
            notes.Repelled();
            Assert.IsEmpty(notes.Data.notes, "açık yoksa not da yok");
        }

        // ---------- devriye ----------
        /// Araba kapıdan geçer. dark: ışık kapalı.
        void Pass(bool dark, float seconds = 2) { g.LightsOff = dark; for (float t = 0; t < seconds; t += .05f) patrol.Watch(.05f, true, false); patrol.Watch(.05f, false, true); }

        [Test] public void A_patrol_that_sees_light_brings_heat_once() { Open(); Night(); Pass(false, 5); Assert.AreEqual(50 + PoliceNumbers.PatrolHeat, g.Get(Stat.Heat)); Assert.AreEqual(1, g.Core.today.lines.Single(l => l.stat == Stat.Heat && !l.day).times); }
        [Test] public void A_patrol_that_passes_a_dark_room_leaves_a_little_calmer() { Open(); Night(); Pass(true); Assert.AreEqual(50 - PoliceNumbers.PatrolMissed, g.Get(Stat.Heat)); }
        [Test] public void Turning_the_light_off_in_time_is_enough()
        {
            Open(); Night(); g.LightsOff = false; patrol.Watch(.5f, true, false); Assert.That(patrol.Seen, Is.InRange(.1f, .99f)); g.LightsOff = true; for (int i = 0; i < 30; i++) patrol.Watch(.05f, true, false); patrol.Watch(.05f, false, true);
            Assert.AreEqual(50 - PoliceNumbers.PatrolMissed, g.Get(Stat.Heat)); Assert.AreEqual(0, patrol.Seen);
        }
        [Test] public void Every_patrol_looks_again() { Open(); Night(); Pass(false); Pass(false); Assert.AreEqual(50 + 2 * PoliceNumbers.PatrolHeat, g.Get(Stat.Heat)); }

        [Test] public void Patrols_drive_past_the_first_venue_only()
        {
            for (int tier = 1; tier <= 3; tier++) { Open(tier); g.OpenNight(); if (tier == 1) Assert.IsNotEmpty(patrol.Plan); else Assert.IsEmpty(patrol.Plan); }
        }
        [Test] public void The_guided_first_night_has_no_patrol() { Open(night: 1, heat: 0); g.OpenNight(); Assert.IsEmpty(patrol.Plan); }
        [Test] public void The_light_button_waits_for_the_first_patrol_night()
        {
            Open(night: 1, heat: 0); g.OpenNight(); Assert.IsFalse(patrol.Needed, "ilk gece devriye gelmez");
            patrol.Switch(); Assert.IsTrue(g.LightsOff && patrol.Needed, "L ile kapatan düğmeyle açabilir");
            Open(night: PoliceNumbers.FirstPatrol, heat: 0); g.OpenNight(); Assert.IsTrue(patrol.Needed);
            Open(tier: 2); g.OpenNight(); Assert.IsFalse(patrol.Needed, "ışık düğmesi yalnız 1. mekânda");
        }
        [Test] public void Patrols_come_after_the_doors_open_and_leave_before_closing()
        {
            for (int seed = 0; seed < 200; seed++) { Open(seed: seed); g.OpenNight(); Assert.IsTrue(patrol.Plan.Any(p => p.cop)); foreach (var p in patrol.Plan) Assert.That(p.at, Is.InRange(8, Tuning.NightLength - 13)); }
        }
        [Test] public void The_light_switch_works_only_at_night_in_the_first_venue()
        {
            Open(); patrol.Switch(); Assert.IsFalse(g.LightsOff); Night(); patrol.Switch(); Assert.IsTrue(g.LightsOff); patrol.Switch(); Assert.IsFalse(g.LightsOff);
            Open(2); Night(); patrol.Switch(); Assert.IsFalse(g.LightsOff);
        }
        [Test] public void The_switch_is_locked_while_a_card_is_open() { Open(); Night(); events.Try("5.1"); patrol.Switch(); Assert.IsFalse(g.LightsOff); }
    }
}
