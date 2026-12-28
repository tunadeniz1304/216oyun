using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Ünlü şarkıcı gecesi (#427): ücret, etki, bekleme, kayıt, rapor. Ekransız, oyunun bütün sistemleriyle.
    public class StarNightTests
    {
        Game g;
        StarNight Star => g.Find<StarNight>();
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        /// Döşenmiş, sahnesi olan kumarhane. stage false: boş salon, odasız.
        void Open(bool stage = true)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.Core.seed = 427;
            Assert.IsNull(g.Find<Moving>().Jump(3));
            g.Find<CarRaffle>().Data.asked = true; // araba çekilişinin kartı sabahı kapatmasın (#987)
            if (stage)
            {
                g.Find<Renovation>().DoAll();
                g.Find<Rooms>().OpenAll();
                var staff = g.Find<Staff>();
                foreach (var type in new[] { "roulette", "roulette", "roulette", "blackjack", "blackjack", "blackjack", "barbut", "hilo", "slot" })
                {
                    var d = Catalog.Get(type).NewData();
                    d.id = g.Venue.hall.nextId++;
                    g.Venue.hall.items.Add(d);
                    if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
                }
                g.Find<Shop>().Settle();
            }
            g.Set(Stat.Cash, 100000, "test");
            g.Set(Stat.Reputation, 60, "test");
        }
        /// Geceyi oynatır, sabaha geçer. Baskın ve kart geceyi durdurursa cevaplar.
        void Night()
        {
            g.Set(Stat.Heat, 0, "test");
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) { var e = g.Find<Events>(); if (e.Card?.choices.Find(c => c.why == null) is { } c) e.Pick(c.key); e.Continue(); }
            Assert.AreEqual(Phase.Report, g.Phase);
        }
        ItemData Mic => g.Venue.hall.items.Single(i => i.type == "mic");
        static float Line(NightReport r, Stat s, string why) => r.lines.Where(l => l.stat == s && l.why == why).Sum(l => l.amount);

        // ---------- tutma ----------
        [Test] public void The_fee_is_paid_at_once_and_only_once()
        {
            Open();
            Assert.IsNull(Star.WhyNot());
            Assert.IsTrue(Star.Book());
            Assert.AreEqual(100000 - StarNumbers.Fee, g.Cash);
            Assert.IsTrue(Star.Booked && StarNight.On);
            Assert.IsFalse(Star.Book());
            Assert.AreEqual(100000 - StarNumbers.Fee, g.Cash);
        }

        [Test] public void Not_enough_cash_changes_nothing()
        {
            Open();
            g.Set(Stat.Cash, StarNumbers.Fee - 1, "test");
            Assert.AreEqual("Not enough cash", Star.WhyNot());
            Assert.IsFalse(Star.Book());
            Assert.AreEqual(StarNumbers.Fee - 1, g.Cash);
            Assert.IsFalse(Star.Booked);
        }

        [Test] public void Nobody_comes_without_a_stage()
        {
            Open(false);
            Assert.AreEqual("Needs a stage", Star.WhyNot());
            Assert.IsFalse(Star.Book());
            Assert.IsNull(StarNight.Star);
            Assert.AreEqual(100000, g.Cash);
        }

        [Test] public void Only_by_day()
        {
            Open();
            Assert.IsTrue(g.OpenNight());
            Assert.AreEqual("Only by day", Star.WhyNot());
            Assert.IsFalse(Star.Book());
        }

        [Test] public void Cancelling_by_day_gives_everything_back()
        {
            Open();
            Star.Book();
            Assert.IsTrue(Star.Cancel());
            Assert.AreEqual(100000, g.Cash);
            Assert.AreEqual(0, Line(g.Core.today, Stat.Cash, StarNight.Fee));
            Assert.IsNull(Star.WhyNot(), "iptal bekleme başlatmaz");
            Star.Book();
            Assert.IsTrue(g.OpenNight());
            Assert.IsFalse(Star.Cancel(), "kapılar açıldı");
        }

        [Test] public void A_paid_show_waits_for_the_stage()
        {
            Open();
            Star.Book();
            var mic = Mic;
            g.Venue.hall.items.Remove(mic);
            Assert.IsFalse(StarNight.On);
            Assert.IsFalse(g.OpenNight());
            StringAssert.Contains("stage", g.WhyClosed());
            g.Venue.hall.items.Add(mic);
            Assert.IsNull(g.WhyClosed());
            g.Venue.hall.items.Remove(mic);
            Star.Cancel();
            Assert.IsNull(g.WhyClosed(), "iptal edince kapı açılır");
            Assert.AreEqual("The stage is not ready", Star.WhyNot());
        }

        // ---------- gece ----------
        /// Dolu ve ünlü kumarhanede de belirgin artmalı: orada müşteriyi yer sayısı sınırlar.
        [Test] public void The_house_is_fuller_even_when_it_is_already_famous([Values(20, 60, 95)] int reputation)
        {
            Open();
            g.Set(Stat.Reputation, reputation, "test");
            var shift = g.Find<NightShift>();
            int before = shift.Plan().guests;
            Star.Book();
            int with = shift.Plan().guests;
            Debug.Log($"UNLU itibar {reputation}: {before} -> {with}");
            Assert.GreaterOrEqual(with, before * 1.25f);
        }

        [Test] public void The_report_has_the_fee_the_tickets_and_the_reputation()
        {
            Open();
            Star.Book();
            Night();
            var r = g.Report;
            int guests = g.Find<NightShift>().Sim.Guests.Count;
            var sheet = new ReportSheet(r);
            Assert.AreEqual(-StarNumbers.Fee, sheet.costs.Single(c => c.name == StarNight.Fee).amount);
            Assert.AreEqual(guests * StarNumbers.Ticket, sheet.income.Single(c => c.name == StarNight.Tickets).amount);
            Assert.AreEqual(StarNumbers.Reputation, Line(r, Stat.Reputation, StarNight.Fee), .01f);
            Assert.AreEqual(sheet.Night, r.Profit, "ücret gecenin gideridir, alışveriş değil");
            Assert.IsTrue(r.good.Any(x => x.Contains(StarNight.Name)));
            Debug.Log($"UNLU gece: {guests} müşteri, kâr {r.Profit}, keyif {g.Get(Stat.Satisfaction)}");

            g.NextDay();
            Night();
            sheet = new ReportSheet(g.Report);
            Assert.IsFalse(sheet.costs.Concat(sheet.income).Any(x => x.name is StarNight.Fee or StarNight.Tickets), "ertesi gece satır yok");
            Debug.Log($"UNLU sonraki gece: {g.Find<NightShift>().Sim.Guests.Count} müşteri, kâr {g.Report.Profit}");
        }

        [Test] public void Whoever_finds_no_seat_watches_the_show()
        {
            Leave Why(bool show)
            {
                var sim = new NightSim(new NightPlan { seed = 1, guests = 1, tier = 3, show = show });
                sim.Run(Tuning.NightLength);
                return sim.Guests.Single().why;
            }
            Assert.AreEqual(Leave.NoSeat, Why(false));
            Assert.AreEqual(Leave.Done, Why(true));
        }

        // ---------- bekleme ve kayıt ----------
        [Test] public void Five_nights_pass_between_two_shows_even_after_a_reload()
        {
            Open();
            Star.Book();
            int first = g.Night;
            Night();
            g.NextDay();
            for (int i = 0; i < StarNumbers.Rest; i++)
            {
                Assert.AreEqual(StarNumbers.Rest - i, Star.Wait);
                Assert.IsNotNull(Star.WhyNot(), $"{g.Night}. gece erken");
                Assert.IsFalse(Star.Book());
                Assert.IsNull(StarNight.Star);
                Reload();
                g.Core.night++; // aradaki geceleri oynamadan geçer
            }
            g.Set(Stat.Cash, 100000, "test");
            Assert.AreEqual(first + StarNumbers.Rest + 1, g.Night);
            Assert.IsNull(Star.WhyNot());
            Assert.IsTrue(Star.Book());
        }

        [Test] public void A_booking_survives_a_reload()
        {
            Open();
            Star.Book();
            Reload();
            Assert.IsTrue(Star.Booked && StarNight.On);
            Assert.AreEqual(100000 - StarNumbers.Fee, g.Cash);
        }

        [Test] public void An_older_save_opens_and_the_star_is_free()
        {
            Open();
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            Assert.AreEqual(1, file.systems.RemoveAll(s => s.id == nameof(StarNight)));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
            Assert.IsFalse(Star.Booked);
            Assert.AreEqual(0, Star.Wait);
            Assert.IsNull(Star.WhyNot());
        }

        void Reload()
        {
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(Game.FindSystems());
            g.Load(file);
        }

        // ---------- F1 ----------
        [Test] public void The_dev_button_builds_the_stage_and_books()
        {
            Open(false);
            g.Set(Stat.Cash, 100, "test");
            Assert.IsNull(Star.BookNow());
            Assert.IsTrue(StarNight.On);
        }
    }

    /// Salonda: ünlü mikrofona çıkar, mekânın şarkıcısı o gece yerini ona bırakır.
    public class StarHallTests
    {
        World oldWorld, world;
        Crowd oldCrowd, crowd;
        Game g;

        [SetUp] public void Up()
        {
            Game.Close();
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>();
            world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(g.Find<Moving>().Jump(3));
            world.Apply(g.Venue.hall, false);
            Assert.IsTrue(g.Find<Rooms>().OpenStage());
            g.Set(Stat.Cash, 50000, "test");
        }
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            Object.DestroyImmediate(crowd.gameObject);
            Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

        [Test] public void The_star_takes_the_microphone_from_the_singer()
        {
            var own = g.Find<Staff>().ForceHire(Role.Singer);
            StaffFloor.Sync(true);
            Agent Body(Worker w) => crowd.all.SingleOrDefault(a => a.worker == w && !a.wantsOut);
            Assert.AreEqual(SeatKind.Singer, Body(own).seat.spec.kind);

            Assert.IsTrue(g.Find<StarNight>().Book());
            StaffFloor.Sync(true);
            Assert.AreEqual(SeatKind.Singer, Body(StarNight.Person).seat.spec.kind);
            Assert.IsNull(Body(own).seat);

            g.Find<StarNight>().Cancel();
            StaffFloor.Sync(true);
            Assert.IsNull(Body(StarNight.Person));
            Assert.IsNotNull(Body(own));
        }
    }
}
