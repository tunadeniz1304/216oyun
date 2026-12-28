using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Yeni mekânın ilk günündeki üç adımlık rehber (#438). Ekransız, oyunun bütün sistemleriyle.
    public class VenueGuideTests
    {
        Game g;
        FirstNight First => g.Find<FirstNight>();
        Staff Staff => g.Find<Staff>();
        LayoutData Hall => g.Venue.hall;

        [SetUp] public void Up() => ItemNames.Register();
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        // ---------- oyuncunun eli ----------
        /// O mekâna haritadan, oyuncunun gittiği yoldan taşınılmış ilk gün.
        void Arrive(int tier, int cash, bool people = true)
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.Core.seed = 438;
            Assert.IsNull(g.Find<Moving>().Jump(tier - 1));
            g.OpenMap();
            g.Find<Goals>().ReadyForNext();
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(tier), people ? Staff.All : null));
            g.Set(Stat.Cash, cash, "test");
        }
        void Reload(System.Action<SaveFile> change = null)
        {
            var file = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            change?.Invoke(file);
            g = Game.Open(Game.FindSystems());
            g.Load(file);
        }
        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            Assert.IsTrue(GameMode.InShop(Catalog.Get(type)) && !GameMode.Locked(Catalog.Get(type)) && GameMode.Afford(null, d) && FirstNight.WhyNot(null, d) == null, type);
            d.id = Hall.nextId++;
            Hall.items.Add(d);
            g.Find<Shop>().Settle();
            return d;
        }
        void Wire() => Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Electricity)));
        void Open(RoomDef r) => Assert.IsTrue(g.Find<Rooms>().Buy(r, Rooms.Sizes(r.kind)[0]));
        void Is(TourStep step, string when = null) => Assert.AreEqual(step, First.Tour, when);

        /// Rehberin söylediğini yapar.
        void Follow()
        {
            switch (First.Tour)
            {
                case TourStep.Table:
                    var table = First.NoDealer ?? Put(First.Cheapest.key);
                    if (Staff.All.FirstOrDefault(w => w.Role == Role.Dealer) is { } dealer) Staff.Assign(dealer, table.id);
                    else Assert.IsNotNull(Staff.Hire(Role.Dealer, 0));
                    break;
                case TourStep.Wiring: Wire(); break;
                case TourStep.Room: Open(First.FirstRoom); break;
                case TourStep.Machine: Put(FirstNight.Machine); break;
                case TourStep.Stage: Open(Rooms.Def(RoomKind.Stage)); break;
                case TourStep.Singer: Assert.IsNotNull(Staff.Hire(Role.Singer, 0)); break;
                default: Assert.Fail("yapılacak adım yok: " + First.Tour); break;
            }
        }

        // ---------- baştan sona ----------
        [Test] public void Three_steps_from_start_to_end([Values(2, 3)] int tier, [Values] bool people)
        {
            Arrive(tier, 9000, people);
            Assert.AreEqual(GuideStep.None, First.Step, "ilk gecenin rehberi geri gelmez");
            var steps = FirstNight.StepsOf(tier);
            Assert.AreEqual(3, steps.Length);
            foreach (var s in steps) { Is(s); Follow(); Assert.IsTrue(First.Did(s), s.ToString()); }
            Is(TourStep.Done);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Is(TourStep.None, "gece");
            g.SkipNight(); g.NextDay();
            Is(TourStep.None, "ikinci gün");
        }

        [Test] public void The_guide_closes_nothing()
        {
            Arrive(2, 9000);
            Assert.IsFalse(First.Guiding);
            Assert.IsNull(FirstNight.WhyNot(null, Catalog.Get("bar").NewData()));
            Assert.IsNull(g.Find<Rooms>().WhyNot(Rooms.Def(RoomKind.Vault)));
            Assert.IsNull(g.WhyClosed(), "rehber geceyi kapatmaz");
        }

        [Test] public void Skipping_ends_it_for_good([Values(2, 3)] int tier, [Values(0, 1, 2)] int done)
        {
            Arrive(tier, 9000);
            for (int i = 0; i < done; i++) Follow();
            First.EndTour();
            Is(TourStep.None);
            Reload();
            Is(TourStep.None, "kayıttan sonra");
        }

        [Test] public void Skipping_in_the_club_does_not_skip_the_casino()
        {
            Arrive(2, 9000);
            First.EndTour();
            g.OpenMap();
            g.Find<Goals>().ReadyForNext();
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(3), Staff.All));
            g.Set(Stat.Cash, 9000, "test");
            Is(TourStep.Machine);
        }

        // ---------- sıra ve para ----------
        [Test] public void Steps_done_out_of_order_are_not_asked_again()
        {
            Arrive(2, 9000);
            Open(Rooms.Def(RoomKind.Vault));
            Is(TourStep.Table);
            Wire();
            Is(TourStep.Table);
            Follow();
            Is(TourStep.Done);

            Arrive(3, 9000);
            Open(Rooms.Def(RoomKind.Stage));
            Is(TourStep.Machine);
            Follow();
            Is(TourStep.Singer);
        }

        [Test] public void A_step_the_player_cannot_pay_for_waits()
        {
            Arrive(2, 2700); // en ucuz oda artık $1.200'lük yükleme kapısı (#1007)
            Follow();
            Assert.AreEqual(2300, g.Cash);
            Is(TourStep.Wiring);
            Follow();
            Is(TourStep.Rest, "odaya para kalmadı");
            Assert.IsNull(g.WhyClosed());
            g.Set(Stat.Cash, 5000, "test");
            Is(TourStep.Room, "para gelince döner");

            Arrive(3, 700);
            Follow();
            Is(TourStep.Rest);
            Assert.IsTrue(g.OpenNight());
        }

        [Test] public void Nobody_is_stuck_without_cash([Values(2, 3)] int tier, [Values(-200, 0, 399)] int cash)
        {
            Arrive(tier, cash);
            Is(TourStep.Rest);
            Assert.IsTrue(First.NeedsLoan);
            Assert.IsTrue(g.Find<Debt>().Borrow(Lender.Bank, g.Find<Debt>().BankLimit));
            Is(FirstNight.StepsOf(tier)[0]);
        }

        [Test] public void Losing_the_dealer_or_the_table_brings_the_step_back()
        {
            Arrive(2, 9000);
            Follow();
            Is(TourStep.Wiring);
            Staff.Assign(Staff.All.First(w => w.table != 0), 0);
            Is(TourStep.Table);
            Assert.AreSame(Hall.items[0], First.NoDealer);
            Hall.items.Clear(); g.Find<Shop>().Settle();
            Is(TourStep.Table);
            Assert.IsNull(First.NoDealer);
        }

        [Test] public void Wiring_can_be_bought_before_there_is_a_machine()
        {
            Arrive(2, 9000);
            Assert.IsNull(g.Find<Renovation>().WhyNot(Renovation.Of(RenovationKind.Electricity)));
        }

        // ---------- kayıt ----------
        [Test] public void Closing_the_game_halfway_keeps_the_step([Values(2, 3)] int tier)
        {
            Arrive(tier, 9000);
            foreach (var s in FirstNight.StepsOf(tier)) { Reload(); Is(s); Follow(); }
            Reload();
            Is(TourStep.Done);

            // gece kapatan o akşama döner, rehber de öyle
            string evening = null;
            g.OnSave = f => evening = JsonUtility.ToJson(f);
            Assert.IsTrue(g.OpenNight());
            g = Game.Open(Game.FindSystems());
            g.Load(JsonUtility.FromJson<SaveFile>(evening));
            Is(TourStep.Done);
        }

        /// Bu alandan önceki kayıt: {"done":true}.
        [Test] public void An_old_save_in_a_new_venue_shows_no_guide([Values(2, 3)] int tier, [Values] bool missing)
        {
            Arrive(tier, 9000);
            Reload(f =>
            {
                var mine = f.systems.Find(s => s.id == nameof(FirstNight));
                if (missing) f.systems.Remove(mine); else mine.json = "{\"done\":true}";
            });
            Is(TourStep.None);
            Assert.AreEqual(missing ? g.Night == 1 : false, First.Guiding, "ilk gecenin rehberi eskisi gibi");
        }

        // ---------- ilk mekân ve deneme ----------
        [Test] public void The_first_venue_has_only_its_own_guide()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Is(TourStep.None, "harita");
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1)));
            Is(TourStep.None);
            Assert.AreEqual(GuideStep.Table, First.Step);
            Assert.IsTrue(First.Guiding);
        }

        [Test] public void Both_guides_start_from_the_dev_menu()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            Assert.IsNull(First.TryTour(2));
            Assert.AreEqual(2, g.Venue.tier);
            Is(TourStep.Table);
            First.EndTour();
            Assert.IsNull(First.TryTour(2), "aynı mekânda yeniden");
            Is(TourStep.Table);
            Assert.IsNull(First.TryTour(3));
            Is(TourStep.Machine);
            Assert.IsNotNull(First.TryTour(2));
            Assert.IsNull(g.Find<Moving>().Jump(3));
            Is(TourStep.None, "düz taşıma düğmesi rehbersizdir");
        }
    }
}
