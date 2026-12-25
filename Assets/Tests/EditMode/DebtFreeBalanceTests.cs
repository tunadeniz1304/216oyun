using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.EditorTools;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Borçsuz oynanabilirlik, ilk gece talebi ve geç hedef/gala ölçümleri.
    public class DebtFreeBalanceTests
    {
        string dir;

        [SetUp] public void Up() => Saves.Dir = dir = Path.Combine(Path.GetTempPath(), "HouseEdgeDebtFree_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void Down()
        {
            Game.Close();
            Sim.Hold = false;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Saves.Dir = null;
        }

        [Test]
        public void Debt_free_player_can_afford_barbut_on_day_two_without_borrowing()
        {
            var g = Game.Open(Game.FindSystems());
            g.NewGame(1);
            Assert.IsTrue(g.Find<CityMap>().Buy(VenueDefs.Of(1)));
            // 1. gün: tek masayı kur, çırağı masaya ver, ilk geceyi oyna
            var d = Catalog.Get("hilo").NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            g.Find<Shop>().Settle();
            var staff = g.Find<Staff>();
            staff.Assign(staff.All[0], d.id);
            g.SkipNight();
            g.NextDay();

            // Kötü bir ilk gece kaybını (-$80) taklit et
            g.Set(Stat.Cash, 1020, "test");

            // Paint and sign tadilatı $200
            Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Paint)));

            int barbut = ItemStats.Price(Catalog.Get("barbut").NewData()) + g.Find<Costs>().Tonight;
            Assert.LessOrEqual(barbut, g.Cash);

            var debt = g.Find<Debt>();
            Assert.AreEqual(0, debt.Of(Lender.Bank).left);
            Assert.AreEqual(0, debt.Of(Lender.Shark).left);
        }

        [Test]
        public void First_night_demand_stays_seat_capped_while_two_tables_grow()
        {
            // Tek Hi-Lo 4 koltuk → 6 müşteri sınırı korunur
            Assert.AreEqual(6, NightNumbers.Demand(1, Tuning.StartReputation, NightNumbers.GameAppeal, 1, 4));
            // 2 masa + boya ile 8 koltuk tam dolar
            Assert.AreEqual(12, NightNumbers.Demand(1, 30, 7, 1, 8));
        }

        [Test]
        public void Nodebt_bot_never_takes_a_loan_and_plays_cleanly()
        {
            var style = BotPlayer.Style("nodebt");
            Assert.IsNotNull(style);
            Assert.IsFalse(style.loans);
            Assert.AreEqual(0f, style.invest);

            var bot = new BotPlayer(style, 3, 25);
            bool borrowed = false;
            bot.begin += g => g.Changed += (s, _, why) =>
            {
                if (s == Stat.Cash && (why == Debt.BankLoan || why == Debt.SharkLoan)) borrowed = true;
            };
            var r = bot.Play();
            Assert.IsFalse(borrowed, "borçsuz bot hiç kredi çekmemeli");
            Assert.Greater(r.at.Sum(), 0);
        }

        [Test]
        public void Nodebt_bot_reaches_second_venue_without_stalling()
        {
            int reached = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var r = new BotPlayer(BotPlayer.Style("nodebt"), seed, 35).Play();
                if (r.entered[2] > 0 && r.entered[2] <= 30) reached++;
            }
            // 24 oyunda dörtte üçü yetişiyor (#686). Üç oyunla ölçmek kart sırasına bağlı kalıyordu: sekizin yarısı aranır
            Assert.GreaterOrEqual(reached, 4);
        }

        [Test]
        public void Balance_report_tracks_late_goals_and_gala_nights()
        {
            var style = BotPlayer.Style("balanced");
            int nights = LateGoalNumbers.OpenNight + 8;
            var bot = new BotPlayer(style, 4, nights)
            {
                begin = g =>
                {
                    g.Add(Stat.Cash, 160000, "Test");
                    Assert.IsNull(g.Find<Moving>().Jump(3));
                    g.Set(Stat.Cash, 120000, "Test");
                    g.Set(Stat.Reputation, 90, "Test");
                    g.Set(Stat.Trust, 90, "Test");
                    g.Core.night = LateGoalNumbers.OpenNight;
                    foreach (var v in g.Core.past.ToArray()) g.Find<OldVenues>().Sell(v);
                },
            };
            var r = bot.Play();
            Assert.IsTrue(r.lateActive, "son 15 gecede geç hedef açılmalı");
            Assert.Greater(r.lateSteps, 0, "kumarhanede geç hedef tamamlanmalı");
            Assert.Greater(r.lateLast15, 0, "son 15 gecede geç hedef sayılmalı");

            string table = BalanceReport.Table(style, new List<BotResult> { r });
            StringAssert.Contains("Gala gecesi (son 15 gece)", table);
            StringAssert.Contains("Geç hedef (son 15 gece)", table);
        }
    }
}
