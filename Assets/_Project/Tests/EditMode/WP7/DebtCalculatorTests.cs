using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP7
{
    public class DebtCalculatorTests
    {
        private Wp7TestCatalog catalog;
        private DebtCalculator calc;

        [SetUp]
        public void SetUp()
        {
            catalog = new Wp7TestCatalog();
            calc = new DebtCalculator();
        }

        private GameState StateWithVenue(int cash, int creditScore)
        {
            GameState state = Wp7Factory.MakeState(1, cash);
            state.Secondary.CreditScore = creditScore;
            VenueInstanceState venue = Wp7Factory.MakeVenue("venue_1", "venue_tier1", VenueTier.Tier1, Neighborhood.Harbor);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "venue_1";
            state.CurrentMode = NightMode.Venue;
            return state;
        }

        [Test]
        public void Installment_Bank1500_Total1650_Regular235_Last240()
        {
            Assert.AreEqual(1650, DebtCalculator.CalculateTotalRepayable(1500, DebtSource.Bank, catalog.Balance));
            Assert.AreEqual(235, calc.CalculateInstallment(1500, DebtSource.Bank, catalog.Balance));
        }

        [Test]
        public void Installment_Shark1000_Total1300_Regular260_AllEqual()
        {
            Assert.AreEqual(1300, DebtCalculator.CalculateTotalRepayable(1000, DebtSource.LoanShark, catalog.Balance));
            Assert.AreEqual(260, calc.CalculateInstallment(1000, DebtSource.LoanShark, catalog.Balance));
        }

        // D-26: Kara Necmi IOU borcu faizsiz ve 5 geceliktir.
        [Test]
        public void Installment_Iou_InterestFreeFiveNights()
        {
#pragma warning disable 618 // D-29: korunan enum degeri eski kayit borc hesaplarinin regresyon testinde kullanilir.
            Assert.AreEqual(0f, DebtCalculator.GetTotalInterestRate(DebtSource.IOU, catalog.Balance), 0.001f);
            Assert.AreEqual(5, DebtCalculator.GetTermNights(DebtSource.IOU, catalog.Balance));
            Assert.AreEqual(100, DebtCalculator.CalculateTotalRepayable(100, DebtSource.IOU, catalog.Balance));
            Assert.AreEqual(20, calc.CalculateInstallment(100, DebtSource.IOU, catalog.Balance));
            Assert.AreEqual(20, calc.CalculateInstallment(100, DebtSource.IOU, null));
#pragma warning restore 618
        }

        [Test]
        public void Installment_NullBalance_UsesMasterDefaults()
        {
            Assert.AreEqual(235, calc.CalculateInstallment(1500, DebtSource.Bank, null));
            Assert.AreEqual(260, calc.CalculateInstallment(1000, DebtSource.LoanShark, null));
            Assert.AreEqual(0, calc.CalculateInstallment(0, DebtSource.Bank, catalog.Balance));
        }

        [Test]
        public void PayoffSchedule_Bank700_SevenNights_Pays770AndClosesDebt()
        {
            GameState state = StateWithVenue(0, 50);
            // Uygunluk ayrı testte; burada takvim davranışı CreateDebt ile izole edilir.
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 700, "d1");
            Assert.AreEqual(700, state.Resources.Cash);
            Assert.AreEqual(110, debt.InstallmentAmount);
            Assert.AreEqual(1, debt.NextDueNight);
            state.Resources.Cash = 10000; // faiz anaparadan ödenemez; ödeme gücü ver

            int totalPaid = 0;
            for (int night = 1; night <= 7; night++)
            {
                state.NightNumber = night;
                DebtNightResult result = calc.ApplyNight(state, catalog, new StubRandom(1));
                totalPaid += result.PaidAmount;
            }
            Assert.AreEqual(770, totalPaid);
            Assert.AreEqual(DebtStatus.PaidOff, debt.Status);
            Assert.AreEqual(0, debt.RemainingPrincipal);
            Assert.AreEqual(-1, debt.NextDueNight);
            Assert.AreEqual(71, state.Secondary.CreditScore);
        }

        [Test]
        public void LastInstallment_Bank1500_FinalNightDueIs240()
        {
            GameState state = StateWithVenue(100000, 100);
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 1500, "d1");
            state.Resources.Cash = 100000;
            int lastPaid = 0;
            for (int night = 1; night <= 7; night++)
            {
                state.NightNumber = night;
                DebtNightResult result = calc.ApplyNight(state, catalog, null);
                if (night == 7) lastPaid = result.PaidAmount;
            }
            Assert.AreEqual(240, lastPaid);
            Assert.AreEqual(DebtStatus.PaidOff, debt.Status);
        }

        [Test]
        public void MissedInstallments_TwoMisses_ScoreDropsDebtStaysActive()
        {
            GameState state = StateWithVenue(0, 50);
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 700, "d1");
            state.Resources.Cash = 0;
            for (int night = 1; night <= 2; night++)
            {
                state.NightNumber = night;
                DebtNightResult result = calc.ApplyNight(state, catalog, null);
                Assert.AreEqual(1, result.MissedDebtIds.Count);
            }
            Assert.AreEqual(2, debt.ConsecutiveMissed);
            Assert.AreEqual(DebtStatus.Active, debt.Status);
            Assert.AreEqual(30, state.Secondary.CreditScore);
            Assert.IsFalse(state.IsGameOver);
        }

        private GameState StateWithValuedItems(int creditScore)
        {
            GameState state = StateWithVenue(0, creditScore);
            VenueInstanceState venue = state.Venues[0];
            // kasten sözlük sırasının tersi değer sırası: pahalı c, orta b, ucuz a
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p_a_cheap", "item_cheap", ItemQuality.Standard, GameKind.None));
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p_b_mid", "item_mid", ItemQuality.Standard, GameKind.None));
            venue.Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p_c_expensive", "item_expensive", ItemQuality.Standard, GameKind.None));
            return state;
        }

        [Test]
        public void OrderByValue_MostExpensiveFirst()
        {
            GameState state = StateWithValuedItems(100);
            List<ItemPlacementState> ordered = DebtCalculator.OrderPlacementsByValueDesc(
                DebtCalculator.CollectPlacements(state.Venues[0]), catalog);
            Assert.AreEqual("p_c_expensive", ordered[0].PlacementId);
            Assert.AreEqual("p_b_mid", ordered[1].PlacementId);
            Assert.AreEqual("p_a_cheap", ordered[2].PlacementId);
        }

        [Test]
        public void ThirdMiss_PartialForeclosure_SeizesMostExpensiveFirstAndResetsStreak()
        {
            GameState state = StateWithValuedItems(100);
            // banka 1000: taksit 157, 3 kaçırma hedefi 471 -> yalnız en pahalı (900) alınır
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 1000, "d1");
            state.Resources.Cash = 0;
            DebtNightResult result = null;
            for (int night = 1; night <= 3; night++)
            {
                state.NightNumber = night;
                result = calc.ApplyNight(state, catalog, null);
            }
            CollectionAssert.AreEqual(new[] { "p_c_expensive" }, result.SeizedPlacementIds);
            Assert.IsFalse(result.ForeclosureTriggered);
            Assert.AreEqual(0, debt.ConsecutiveMissed);
            Assert.AreEqual(DebtStatus.Active, debt.Status);
            Assert.AreEqual(100, debt.RemainingPrincipal); // 1000 - 900 el konan değer
            Assert.AreEqual(2, DebtCalculator.CollectPlacements(state.Venues[0]).Count);
            Assert.IsFalse(state.IsGameOver);
        }

        [Test]
        public void PartialForeclosure_RemainingScheduleContinuesWithoutDoubleCharging()
        {
            GameState state = StateWithValuedItems(100);
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 1000, "d1");
            state.Resources.Cash = 0;
            for (int night = 1; night <= 3; night++)
            {
                state.NightNumber = night;
                calc.ApplyNight(state, catalog, null);
            }
            // 900'lük eşya anaparadan düşüldü (1000 - 900 = 100); kalan bakiye 7 vadeye yapılandırıldı.
            Assert.AreEqual(100, debt.RemainingPrincipal);
            Assert.AreEqual(100, debt.Principal);
            Assert.AreEqual(7, debt.TermNights);
            Assert.AreEqual(0, debt.InstallmentsPaid);
            Assert.AreEqual(15, debt.InstallmentAmount); // 110 / 7
            Assert.AreEqual(4, debt.NextDueNight);

            state.Resources.Cash = 10000;
            int totalPaidAfterSeizure = 0;
            for (int night = 4; night <= 10; night++)
            {
                state.NightNumber = night;
                DebtNightResult result = calc.ApplyNight(state, catalog, null);
                totalPaidAfterSeizure += result.PaidAmount;
                if (night == 4)
                    Assert.AreEqual(86, debt.RemainingPrincipal); // 100 - round(100/7); eski anaparadan geri yükselmez
            }
            // Hacizde alınan 900 + sonrasında ödenen 110 = orijinal 1100 toplam; çift tahsilat yok.
            Assert.AreEqual(110, totalPaidAfterSeizure);
            Assert.AreEqual(DebtStatus.PaidOff, debt.Status);
            Assert.AreEqual(0, debt.RemainingPrincipal);
            Assert.AreEqual(2, DebtCalculator.CollectPlacements(state.Venues[0]).Count);
            Assert.IsFalse(state.IsGameOver);
        }

        [Test]
        public void ThirdMiss_AllItemsSeizedAndDebtUncovered_GameOverForeclosed()
        {
            GameState state = StateWithValuedItems(100);
            // banka 4000: taksit 628, hedef 1884 > toplam eşya 1500 -> hepsi alınır, oyun biter
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 4000, "d1");
            state.Resources.Cash = 0;
            DebtNightResult result = null;
            for (int night = 1; night <= 3; night++)
            {
                state.NightNumber = night;
                result = calc.ApplyNight(state, catalog, null);
            }
            CollectionAssert.AreEqual(new[] { "p_c_expensive", "p_b_mid", "p_a_cheap" }, result.SeizedPlacementIds);
            Assert.IsTrue(result.ForeclosureTriggered);
            Assert.AreEqual(DebtStatus.Seized, debt.Status);
            Assert.IsTrue(state.IsGameOver);
            Assert.AreEqual(GameEndReason.Foreclosed, state.EndReason);
            Assert.AreEqual(0, DebtCalculator.CollectPlacements(state.Venues[0]).Count);
        }

        [Test]
        public void StreetLoanShark_ThreeMisses_DefaultedButNoGameOver()
        {
            GameState state = Wp7Factory.MakeState(1, 0);
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.LoanShark, 500, "d1");
            Assert.AreEqual("", debt.CollateralVenueInstanceId);
            state.Resources.Cash = 0;
            for (int night = 1; night <= 3; night++)
            {
                state.NightNumber = night;
                calc.ApplyNight(state, catalog, null);
            }
            Assert.AreEqual(DebtStatus.Defaulted, debt.Status);
            Assert.IsFalse(state.IsGameOver);
        }

        [Test]
        public void CreditLimit_FormulaVenueHalfScoreFactorParavanBonus()
        {
            GameState state = StateWithVenue(0, 50);
            state.Venues[0].Rooms[0].Placements.Add(Wp7Factory.MakePlacement("p1", "item_table", ItemQuality.Standard, GameKind.HiLo));
            state.Venues[0].ParavanLevel = 1;
            // değer 1500+400=1900; limit floor(1900*0.5*0.5*1.1)=522
            Assert.AreEqual(522, calc.CalculateCreditLimit(state, catalog));
            Assert.AreEqual(522, state.Secondary.CreditLimit);
        }

        [Test]
        public void CreditLimit_NoVenueIsZero_PerfectScoreIsHalfVenueValue()
        {
            GameState street = Wp7Factory.MakeState(1, 0);
            Assert.AreEqual(0, calc.CalculateCreditLimit(street, catalog));

            GameState state = StateWithVenue(0, 100);
            Assert.AreEqual(750, calc.CalculateCreditLimit(state, catalog));
        }

        [Test]
        public void MaxBankLoan_SubtractsOutstandingBankPrincipal()
        {
            GameState state = StateWithVenue(0, 100);
            DebtState debt;
            string reason;
            Assert.IsTrue(calc.TryTakeDebt(state, catalog, DebtSource.Bank, 500, "d1", out debt, out reason), reason);
            Assert.AreEqual(250, calc.CalculateMaxBankLoan(state, catalog));
        }

        [Test]
        public void BankEligibility_NoVenueLowScoreAndExceededLimitRejected()
        {
            GameState street = Wp7Factory.MakeState(1, 0);
            DebtState debt;
            string reason;
            Assert.IsFalse(calc.TryTakeDebt(street, catalog, DebtSource.Bank, 100, "d1", out debt, out reason));
            Assert.AreEqual("no_venue", reason);

            GameState lowScore = StateWithVenue(0, 20);
            Assert.IsFalse(calc.TryTakeDebt(lowScore, catalog, DebtSource.Bank, 100, "d1", out debt, out reason));
            Assert.AreEqual("credit_score_too_low", reason);

            GameState state = StateWithVenue(0, 100);
            Assert.IsFalse(calc.TryTakeDebt(state, catalog, DebtSource.Bank, 751, "d1", out debt, out reason));
            Assert.AreEqual("amount_exceeds_limit", reason);
        }

        [Test]
        public void CreditScore_ClampedAt0And100()
        {
            GameState high = StateWithVenue(100000, 100);
            calc.CreateDebt(high, catalog, DebtSource.Bank, 700, "d1");
            high.Resources.Cash = 100000;
            high.NightNumber = 1;
            calc.ApplyNight(high, catalog, null);
            Assert.AreEqual(100, high.Secondary.CreditScore);

            GameState low = StateWithVenue(0, 4);
            calc.CreateDebt(low, catalog, DebtSource.Bank, 700, "d1");
            low.Resources.Cash = 0;
            low.NightNumber = 1;
            calc.ApplyNight(low, catalog, null);
            Assert.AreEqual(0, low.Secondary.CreditScore);
        }

        [Test]
        public void NegativeCash_NeedsBorrowingAndInstallmentIsMissed()
        {
            GameState state = StateWithVenue(-50, 50);
            Assert.IsTrue(DebtCalculator.NeedsEmergencyBorrowing(state));
            DebtState debt = calc.CreateDebt(state, catalog, DebtSource.Bank, 700, "d1");
            state.Resources.Cash = -50;
            state.NightNumber = 1;
            DebtNightResult result = calc.ApplyNight(state, catalog, null);
            Assert.AreEqual(1, result.MissedDebtIds.Count);
            Assert.AreEqual(1, debt.ConsecutiveMissed);
            Assert.IsFalse(DebtCalculator.NeedsEmergencyBorrowing(StateWithVenue(0, 50)));
        }

        [Test]
        public void ItemSaleValue_IsHalfOfCurrentValue()
        {
            ItemPlacementState luxury = Wp7Factory.MakePlacement("p1", "item_table", ItemQuality.Luxury, GameKind.HiLo);
            Assert.AreEqual(800, DebtCalculator.CalculatePlacementValue(luxury, catalog));
            Assert.AreEqual(400, calc.CalculateItemSaleValue(luxury, catalog));
        }

        [Test]
        public void CreateDebt_NoDebtId_GeneratesDeterministicUniqueIds()
        {
            GameState first = StateWithVenue(0, 50);
            GameState second = StateWithVenue(0, 50);
            DebtState a = calc.CreateDebt(first, catalog, DebtSource.Bank, 700, null);
            DebtState b = calc.CreateDebt(second, catalog, DebtSource.Bank, 700, null);
            Assert.AreEqual("debt_bank_1_1", a.DebtId);
            Assert.AreEqual(a.DebtId, b.DebtId); // aynı durum + aynı girdi = aynı kimlik

            DebtState c = calc.CreateDebt(first, catalog, DebtSource.Bank, 700, null);
            Assert.AreEqual("debt_bank_1_2", c.DebtId);
            Assert.AreNotEqual(a.DebtId, c.DebtId);
        }

        [Test]
        public void TryTakeDebt_NonPositivePrincipalRejectedForBothSources()
        {
            GameState state = StateWithVenue(0, 100);
            DebtState debt;
            string reason;
            Assert.IsFalse(calc.TryTakeDebt(state, catalog, DebtSource.Bank, 0, "x", out debt, out reason));
            Assert.AreEqual("invalid_principal", reason);
            Assert.IsFalse(calc.TryTakeDebt(state, catalog, DebtSource.LoanShark, -100, "y", out debt, out reason));
            Assert.AreEqual("invalid_principal", reason);
            Assert.AreEqual(0, state.Debts.Count);
        }

        [Test]
        public void TotalRepayable_HugePrincipalClampedNoOverflow()
        {
            Assert.AreEqual(int.MaxValue, DebtCalculator.CalculateTotalRepayable(int.MaxValue, DebtSource.LoanShark, catalog.Balance));
            Assert.AreEqual(int.MaxValue, DebtCalculator.CalculateTotalRepayable(int.MaxValue, DebtSource.Bank, catalog.Balance));
        }

        [Test]
        public void LoanShark_NoConditionsEvenOnStreet()
        {
            GameState state = Wp7Factory.MakeState(3, 10);
            DebtState debt;
            string reason;
            Assert.IsTrue(calc.TryTakeDebt(state, catalog, DebtSource.LoanShark, 250, "s1", out debt, out reason), reason);
            Assert.AreEqual(260, state.Resources.Cash);
            Assert.AreEqual(0.30f, debt.TotalInterestRate);
            Assert.AreEqual(5, debt.TermNights);
            Assert.AreEqual(3, debt.StartNight);
            Assert.AreEqual(3, debt.NextDueNight);
        }
    }
}
