using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Jackpot, ünlü ve senet kartları doğruyu söylüyor mu (#549): 6.3, 6.4, 6.5, 6.6.
    public class GuestCardFactsTests
    {
        class Lucky : JackpotEvent { public override float Chance => 0; }

        Game g; Events events; SpecialGuests special; NightShift shift;
        World oldWorld; Crowd oldCrowd;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            World.I = null; Crowd.I = null;
        }
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        NightSim Night => shift.Sim;
        int Amount => special.JackpotAmount;

        /// Kulüpte slotlu bir gece. vip: VIP masasındaki yer sayısı.
        void Open(int seed = 7, int vip = 0)
        {
            events = new Events(new Lucky(), new EmptySafeEvent(), new StarEvent(), new CreditEvent());
            (special, shift) = (new SpecialGuests(), new NightShift());
            g = Make.Map(shift, special, events, new Debt(), new Press(), new Rooms(), new ReportScreen());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 9000, "test");
            for (int i = 0; i < 12; i++) Add("slot");
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            if (vip == 0) return;
            var d = Add("roulette"); // eşyası olmayan masa kapanır
            Night.Plan.tables.Add(new GameTable { id = d.id, type = "roulette", edge = .03f, seats = vip, vip = true });
        }
        ItemData Add(string type, float len = 1)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            if (type == "slot") d.len = len;
            g.Venue.hall.items.Add(d);
            return d;
        }
        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) g.Tick(.05f); }

        /// Birine jackpot çıkar; kasada bu kadar para vardır. Ödenene ya da kart açılana kadar sürer.
        void HitJackpot(int cash)
        {
            Run(14);
            Assert.IsNotNull(events.Start("6.3"));
            foreach (var x in Night.Inside) Night.Keep(x, 10); // kasa o arada değişmesin
            g.Set(Stat.Cash, cash, "test");
            for (int i = 0; i < 200 && events.Card == null && events.Lives.Count > 0; i++) g.Tick(.05f);
        }
        System.Collections.Generic.List<string> Solved => g.Core.today.solved;

        // ---------- 6.3 ve 6.4 ----------
        [TestCase("broken")] [TestCase("instalments")] [TestCase("borrow")]
        public void When_the_card_decides_the_jackpot_does_not_say_it_was_paid(string key)
        {
            Open();
            HitJackpot(1000);
            Assert.AreEqual("6.4", events.Card?.what.Id);
            events.Pick(key);
            string said = events.Card.result;
            events.Continue();
            Run(SpecialTuning.LightSeconds + 1);
            CollectionAssert.DoesNotContain(Solved, "Jackpot");
            CollectionAssert.Contains(Solved, "Big win, little cash");
            Assert.AreEqual(key == "borrow", said.Contains("paid in full"), said);
            Assert.AreEqual(key == "borrow", g.Core.today.lines.Exists(l => l.why == "Jackpot" && l.stat == Stat.Cash));
        }

        [Test] public void A_jackpot_you_could_pay_is_in_the_report()
        {
            Open();
            HitJackpot(5000);
            Run(SpecialTuning.LightSeconds + 1);
            Assert.IsNull(events.Card);
            CollectionAssert.Contains(Solved, "Jackpot");
        }

        /// Kart tam gerektiğinde gelir: kasa sınırın bir dolar altındaysa her seferinde, sınırdaysa hiç.
        [Test] public void The_card_comes_exactly_when_the_cash_is_too_little()
        {
            int limit = SpecialTuning.EmptySafeLimit(Amount);
            for (int seed = 0; seed < 12; seed++)
            {
                Open(seed);
                HitJackpot(limit - 1);
                Assert.AreEqual("6.4", events.Card?.what.Id, "tohum " + seed);
                Game.Close();
                Open(seed);
                HitJackpot(limit);
                Assert.IsNull(events.Card, "tohum " + seed);
                Assert.AreEqual(limit - Amount, g.Cash);
                Game.Close();
            }
        }

        /// Dört makine yan yana da ayrı ayrı da dursa aynı ihtimali verir.
        [Test] public void A_row_counts_every_machine_in_it()
        {
            float Chance(params float[] rows)
            {
                events = new Events();
                g = Make.Map(events, new NightShift());
                g.MoveIn(Make.Room(2), 0);
                foreach (float len in rows) Add("slot", len);
                return ((InstantEvent)events.Find("6.3")).Chance;
            }
            Assert.AreEqual(Chance(1, 1, 1, 1), Chance(4), 1e-4f);
            Assert.AreEqual(4 * SpecialTuning.JackpotPerSlot, Chance(4), 1e-4f);
            Assert.AreEqual(SpecialTuning.JackpotMost, Chance(4, 4, 4, 4, 4), 1e-4f);
        }

        // ---------- 6.5 ----------
        Choice Vip()
        {
            Run(1);
            Assert.IsNull(events.Try("6.5"));
            return events.Card.choices.Single(c => c.key == "vip");
        }

        [Test] public void Without_a_VIP_room_there_is_no_VIP_night()
        {
            Open();
            Assert.AreEqual("Needs a VIP room", Vip().why);
            int cash = g.Cash;
            events.Pick("vip");
            Assert.IsNull(events.Card.result, "kapalı seçenek seçilmez");
            Assert.AreEqual(cash, g.Cash);
            Assert.IsTrue(events.Card.choices.Where(c => c.key != "vip").All(c => c.why == null));
        }

        [Test] public void With_a_free_VIP_seat_the_star_really_sits_there()
        {
            Open(vip: 2);
            Assert.IsNull(Vip().why);
            events.Pick("vip");
            Assert.IsTrue(Night.Inside.Last().vip);
        }

        [Test] public void A_full_VIP_room_says_so()
        {
            Open();
            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Vip) });
            Assert.AreEqual("No free seat in the VIP room", Vip().why);
        }

        // ---------- 6.6 ----------
        [Test] public void The_note_says_how_much_when_and_how_likely()
        {
            Open();
            g.Set(Stat.Trust, 50, "test");
            Run(14);
            Assert.IsNull(events.Try("6.6"));
            var accept = events.Card.choices.Single(c => c.key == "accept");
            Assert.AreEqual("Take the signed note", accept.label);
            Assert.AreEqual("$407 back in 2 to 4 nights", accept.note);
            Assert.AreEqual(72, UnityEngine.Mathf.RoundToInt(accept.chance.Value * 100));
            Assert.AreEqual(370, accept.cost);

            events.Pick("accept");
            var note = special.Data.notes.Single();
            Assert.AreEqual(407, note.amount);
            Assert.AreEqual(accept.chance.Value, note.chance);
            Assert.That(note.due - g.Night, Is.InRange(2, 4));
            CollectionAssert.AreEqual(new[] { ($"$275 on night {note.due}", "72% chance") }, special.Waiting);
        }

        /// Kartta yazan ihtimal tutar: güven sonradan düşse de senedinki değişmez.
        [Test] public void The_chance_on_the_card_is_the_real_one()
        {
            int paid = 0;
            for (int seed = 0; seed < 150; seed++)
            {
                Open(seed);
                g.Set(Stat.Trust, 100, "test");
                special.Sign(300);
                g.Set(Stat.Trust, 0, "test");
                Assert.AreEqual("95% chance", special.Waiting.Single().odds);
                special.Data.notes[0].due = g.Night;
                g.SkipNight();
                if (g.Report.good.Contains(EventTexts.Get("6.6").Option("accept").result)) paid++;
                Assert.IsEmpty(special.Waiting);
                Game.Close();
            }
            Assert.AreEqual(.95f, paid / 150f, .06f);
        }

        [Test] public void Waiting_notes_are_saved_and_listed_by_night()
        {
            Open();
            special.Data.notes.Add(new SpecialGuests.Note { amount = 1200, due = 9, chance = .8f });
            special.Data.notes.Add(new SpecialGuests.Note { amount = 375, due = 6 }); // eski kayıt: ihtimali yazmıyor
            g.Set(Stat.Trust, 50, "test");
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            special = new SpecialGuests();
            g = Game.Open(new NightShift(), special);
            g.Load(file);
            CollectionAssert.AreEqual(new[] { ("$375 on night 6", "72% chance"), ("$1,200 on night 9", "80% chance") }, special.Waiting);
        }
    }
}
