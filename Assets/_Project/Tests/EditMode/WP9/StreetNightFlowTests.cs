using System;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;

namespace HouseEdge.Tests.WP9
{
    [TestFixture]
    public class StreetNightFlowTests
    {
        private GameState NewStreetState(int cash, int cool, int night)
        {
            var state = new GameState();
            state.NightNumber = night;
            state.CurrentMode = NightMode.Street;
            state.Resources.Cash = cash;
            state.Player.Attributes.Cool = cool;
            state.Player.CheatSkill = 1;
            return state;
        }

        private MiniGameRoundResult Hand(GameKind kind, int bet, int gross)
        {
            var result = new MiniGameRoundResult();
            result.Kind = kind;
            result.Bet = bet;
            result.GrossPayout = gross;
            result.NetProfit = gross - bet;
            result.FinalMultiplier = bet > 0 ? gross / (float)bet : 0f;
            result.Outcome = gross > bet ? MiniGameOutcome.Won : (gross == bet ? MiniGameOutcome.Pushed : MiniGameOutcome.Lost);
            return result;
        }

        private StreetCheatInput CheatInput(GameKind kind, int bet, float quality)
        {
            var input = new StreetCheatInput();
            input.Kind = kind;
            input.Bet = bet;
            input.CheatSkill = 3;
            input.OpponentAttention = 0.5f;
            input.ReflexQuality = quality;
            input.GameDifficulty = StreetGameRules.GetDifficulty(kind);
            return input;
        }

        [Test]
        public void StreetReport_ExplainsEveryCashMovementAndResetsNextNight()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            var state = NewStreetState(400, 2, 1);
            var balance = new BalanceConfigData { StreetNightStipendCash = 30 };
            flow.BeginStreetNight(state, balance);
            for (int i = 0; i < 3; i++)
            {
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 10, 20));
                flow.RecordHandResult(state, GameKind.HighCard, Hand(GameKind.HighCard, 10, 0));
            }
            int penalty = flow.ApplyCaughtPenalty(state, GameKind.HiLo, 10);
            var report = flow.CompleteStreetNight(state);
            Assert.AreEqual(30, report.HandWinnings);
            Assert.AreEqual(30, report.HandLosses);
            Assert.AreEqual(penalty, report.Penalties);
            Assert.AreEqual(30 - penalty, report.NetChangeTonight);
            Assert.IsTrue(report.HasCashBaseline);
            Assert.AreEqual(400, report.CashAtNightStart);
            Assert.AreEqual(30 - penalty, report.ResolveNetChange());
            report.DebtPaid = 20;
            report.MilestoneCash = 50;
            report.CashAfter += 30;
            report.SyncNetChangeToCashDelta();
            Assert.AreEqual(60 - penalty, report.NetChangeTonight);
            NightReportPanel.BuildStreetRows(report, out var income, out var expenses);
            Assert.AreEqual(110, NightReportPanel.SumAmounts(income));
            Assert.AreEqual(50 + penalty, NightReportPanel.SumAmounts(expenses));
            Assert.AreEqual(report.NetChangeTonight,
                NightReportPanel.SumAmounts(income) - NightReportPanel.SumAmounts(expenses),
                "Gelir - gider satırları net sonucu vermeli");
            StringAssert.Contains("Loan payments: -$20", NightReportPanel.FormatStreetReport(report));
            state.NightNumber++;
            var next = flow.BeginStreetNight(state, balance);
            Assert.AreEqual(0, next.HandWinnings + next.HandLosses + next.Penalties);
        }

        [Test]
        public void BeginStreetNight_ResetsTotalsAndSetsMode()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(120, 2, 1);
            state.Street.CashEarnedTonight = 999;
            state.Street.HandsPlayedTonight = 7;
            state.CurrentMode = NightMode.Venue;
            flow.BeginStreetNight(state, new BalanceConfigData());
            Assert.AreEqual(NightMode.Street, state.CurrentMode);
            Assert.AreEqual(0, state.Street.CashEarnedTonight);
            Assert.AreEqual(0, state.Street.HandsPlayedTonight);
        }

        [Test]
        public void CanPlayGame_EnforcesBetLimitsByCool()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            // Kasa yüksek tutuldu: %15 kasa tavanı (D-27) soğukkanlılık tavanını gölgelesin.
            GameState state = NewStreetState(1000, 1, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            string reason;
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HiLo, 50, out reason));
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, 51, out reason));
            Assert.AreEqual("bet_above_limit", reason);
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, 9, out reason));
            Assert.AreEqual("bet_below_minimum", reason);

            state.Player.Attributes.Cool = 3;
            Assert.AreEqual(150, flow.GetMaxBet(state));
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HiLo, 150, out reason));
        }

        // D-27: bahis üst sınırı kasanın %15'i (BALANCE streetBetFractionOfBankroll).
        [Test]
        public void GetMaxBet_CappedAtFifteenPercentBankroll()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 5, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());

            Assert.AreEqual(30, flow.GetMaxBet(state));
            string reason;
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, 31, out reason));
            Assert.AreEqual("bet_above_limit", reason);
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HiLo, 30, out reason));

            state.Resources.Cash = 100;
            Assert.AreEqual(15, flow.GetMaxBet(state));
        }

        // D-26: sokak gecesi sonunda kasa min bahsin altındaysa Kara Necmi
        // bir kez/gece $100 faizsiz IOU verir; ertesi gece tekrar gerekirse
        // yeniden verebilir ama aynı gece ikinci kez veremez.
        [Test]
        public void CompleteStreetNight_CashBelowMin_GrantsKaraNecmiIouOncePerNight()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 1, 1);
            // Kademeli stipend (BAL18-03) IOU taban testini maskelemesin: stipend kapalı.
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            for (int i = 0; i < 4; i++)
            {
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 50, 0));
            }
            Assert.AreEqual(0, state.Resources.Cash);

            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.IsNotNull(report);
            Assert.AreEqual(100, report.LoanFromKaraNecmi);
            Assert.AreEqual(100, report.CashAfter);
            Assert.AreEqual(-100, report.NetChangeTonight);
            Assert.AreEqual(1, state.Debts.Count);
            DebtState loan = state.Debts[0];
            Assert.AreEqual(DebtSource.IOU, loan.Source);
            Assert.AreEqual(100, loan.Principal);
            Assert.AreEqual(100, loan.RemainingPrincipal);
            Assert.AreEqual(0f, loan.TotalInterestRate, 0.001f);
            Assert.AreEqual(5, loan.TermNights);
            Assert.AreEqual(20, loan.InstallmentAmount);
            Assert.AreEqual(1, loan.StartNight);
            Assert.AreEqual(2, loan.NextDueNight);

            // Aynı gece ikinci kapanış borç vermez (rapor zaten yok).
            Assert.IsNull(flow.CompleteStreetNight(state));
            Assert.AreEqual(1, state.Debts.Count);

            // Ertesi gece kasa yeterliyse borç yok.
            state.NightNumber = 2;
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            StreetNightReport night2 = flow.CompleteStreetNight(state);
            Assert.AreEqual(0, night2.LoanFromKaraNecmi);
            Assert.AreEqual(1, state.Debts.Count);

            // Gece 3'te kasa yine düşerse bile ilk IOU hâlâ açıkken Necmi
            // yenisini vermez (D-26 sınırı: en fazla bir açık IOU).
            state.NightNumber = 3;
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 100, 5));
            Assert.AreEqual(5, state.Resources.Cash);
            StreetNightReport night3 = flow.CompleteStreetNight(state);
            Assert.AreEqual(0, night3.LoanFromKaraNecmi);
            Assert.AreEqual(1, state.Debts.Count);

            // İlk IOU kapanınca (ödendi/temerrüde düştü) yeniden verebilir.
            loan.Status = DebtStatus.PaidOff;
            loan.RemainingPrincipal = 0;
            state.NightNumber = 4;
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            StreetNightReport night4 = flow.CompleteStreetNight(state);
            Assert.AreEqual(100, night4.LoanFromKaraNecmi);
            Assert.AreEqual(2, state.Debts.Count);
            Assert.AreEqual(4, state.Debts[1].StartNight);
        }

        // D-27: %15 tavanı, kasa min bahsi karşılarken min bahsin altına
        // inmez; $10-39 arası kasayla oyun oynanabilir kalır. Kasa min
        // bahsin altındaysa tavan tabana çekilmez (IOU bölgesi).
        [Test]
        public void GetMaxBet_FractionBelowMinBet_FloorsToMinBetWhenCashCoversMin()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(30, 5, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());

            Assert.AreEqual(StreetGameRules.MinBet, flow.GetMaxBet(state));
            string reason;
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HiLo, StreetGameRules.MinBet, out reason), reason);
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, StreetGameRules.MinBet + 1, out reason));
            Assert.AreEqual("bet_above_limit", reason);

            state.Resources.Cash = 39;
            Assert.AreEqual(StreetGameRules.MinBet, flow.GetMaxBet(state));

            state.Resources.Cash = 9;
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, StreetGameRules.MinBet, out reason));
        }

        [Test]
        public void CanPlayGame_LimitsHandsPerGamePerNight()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(500, 5, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            for (int i = 0; i < StreetGameRules.MaxHandsPerGamePerNight; i++)
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 50, 50));
            string reason;
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, 50, out reason));
            Assert.AreEqual("hand_limit_reached", reason);
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.StreetCraps, 50, out reason),
                "el sınırı oyun başına, diğer nokta açık kalır");
        }

        // Masa paneli START HAND'i bahisten bağımsız bu nedene göre önceden kilitler.
        [Test]
        public void HandBlockReason_ReportsTableAndNightLimitsWithoutBet()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(5000, 5, 1);
            Assert.AreEqual("", flow.HandBlockReason(state, GameKind.HiLo), "gece başlamadan engel yok");
            flow.BeginStreetNight(state, new BalanceConfigData());
            Assert.AreEqual("", flow.HandBlockReason(state, GameKind.HiLo));
            for (int i = 0; i < StreetGameRules.MaxHandsPerGamePerNight; i++)
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 10, 10));
            Assert.AreEqual("hand_limit_reached", flow.HandBlockReason(state, GameKind.HiLo));
            Assert.AreEqual("", flow.HandBlockReason(state, GameKind.ShellGame));
            GameKind[] rest = { GameKind.StreetCraps, GameKind.ShellGame };
            for (int k = 0; k < rest.Length; k++)
                for (int i = 0; i < StreetGameRules.MaxHandsPerGamePerNight; i++)
                    flow.RecordHandResult(state, rest[k], Hand(rest[k], 10, 10));
            Assert.AreEqual("night_hand_limit_reached", flow.HandBlockReason(state, GameKind.HighCard));
        }

        // D-27: StreetHandsPerNight toplam tavanı (12) oyun başına sınırdan
        // ayrı uygulanır; 3 nokta × 4 el dolunca dördüncü nokta da kapanır.
        [Test]
        public void CanPlayGame_LimitsTotalHandsPerNight()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(5000, 5, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.ShellGame };
            for (int k = 0; k < kinds.Length; k++)
            {
                for (int i = 0; i < StreetGameRules.MaxHandsPerGamePerNight; i++)
                    flow.RecordHandResult(state, kinds[k], Hand(kinds[k], 10, 10));
            }
            Assert.AreEqual(12, flow.GetTotalHandsPlayed());
            string reason;
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HighCard, 10, out reason));
            Assert.AreEqual("night_hand_limit_reached", reason);
        }

        [Test]
        public void RecordHandResult_AppliesCashAndPerGameLedger()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(100, 3, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 100, 300));
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 100, 0));
            Assert.AreEqual(200, state.Resources.Cash);
            Assert.AreEqual(2, state.Street.HandsPlayedTonight);
            Assert.AreEqual(100, flow.GetNetWon(GameKind.HiLo));
            Assert.AreEqual(100, state.Street.CashEarnedTonight);
        }

        [Test]
        public void Caught_ConfiscatesAllNightWinningsPlusQuarterStakeAndClosesPoint()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 5, 2);
            flow.BeginStreetNight(state, new BalanceConfigData());
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 100, 300));
            flow.RecordHandResult(state, GameKind.ShellGame, Hand(GameKind.ShellGame, 100, 150));
            // Kasa 450; HiLo +200, Shell +50 (toplam pozitif net 250).
            // BAL18-04: ceza = tüm gece kazancı 250 + %25*100 = 275.
            int penalty = flow.ApplyCaughtPenalty(state, GameKind.HiLo, 100);
            Assert.AreEqual(275, penalty);
            Assert.AreEqual(flow.LastCaughtPenalty, penalty);
            Assert.AreEqual(175, state.Resources.Cash);
            Assert.AreEqual(0, flow.GetNetWon(GameKind.HiLo));
            Assert.AreEqual(0, flow.GetNetWon(GameKind.ShellGame), "tüm gece neti sıfırlanır");
            Assert.AreEqual(0, state.Street.CashEarnedTonight);
            Assert.AreEqual(1, state.Career.StreetTimesCaught);
            string reason;
            Assert.IsFalse(flow.CanPlayGame(state, GameKind.HiLo, 50, out reason));
            Assert.AreEqual("game_closed_tonight", reason);
            // Kasa $175: %15 tavanı (D-27) $26; diğer nokta $10 ile açık kalır.
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HighCard, 10, out reason));
        }

        [Test]
        public void Caught_SecondCatchDoesNotDoubleChargeAlreadyConfiscatedWinnings()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 5, 2);
            flow.BeginStreetNight(state, new BalanceConfigData());
            flow.RecordHandResult(state, GameKind.ShellGame, Hand(GameKind.ShellGame, 100, 200));
            Assert.AreEqual(125, flow.ApplyCaughtPenalty(state, GameKind.ShellGame, 100));
            // 100 net + 25 bahis cezası; kasa 300-125=175.
            Assert.AreEqual(175, state.Resources.Cash);
            flow.RecordHandResult(state, GameKind.HighCard, Hand(GameKind.HighCard, 10, 30));
            // Yeni +20 kazanç; ikinci yakalanma 20 + %25*10 = 23 ceza (önceki 100 tekrar sayılmaz).
            Assert.AreEqual(23, flow.ApplyCaughtPenalty(state, GameKind.HighCard, 10));
        }

        [Test]
        public void SuccessfulCheats_CountAndSkillUpEveryThird()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(500, 3, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            var safeRng = new StubGameRandom();
            safeRng.EnqueueFloats(0.999f, 0.999f, 0.999f);
            for (int i = 0; i < 3; i++)
            {
                StreetCheatResolution res = flow.ResolveCheatAndApply(
                    state, GameKind.HiLo, CheatInput(GameKind.HiLo, 50, 0.9f), safeRng);
                Assert.IsFalse(res.Caught);
            }
            Assert.AreEqual(3, state.Career.SuccessfulStreetCheats);
            Assert.AreEqual(2, state.Player.CheatSkill);
            Assert.IsTrue(flow.LastCheatIncreasedSkill);
        }

        [Test]
        public void FiveNightStreetFlow_ClosesReopensAndUnlocksCityMapAt500()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            var balance = new BalanceConfigData();
            GameState state = NewStreetState(100, 5, 1);
            state.Player.CheatSkill = 3;

            // Gece 1: kazan, yakalan, nokta kapansın.
            flow.BeginStreetNight(state, balance);
            flow.RecordHandResult(state, GameKind.ShellGame, Hand(GameKind.ShellGame, 250, 500));
            int penalty = flow.ApplyCaughtPenalty(state, GameKind.ShellGame, 100);
            // BAL18-04: ceza = o gece shell kârı (250) + bahsin %25'i (25) = 275;
            // kasa 350-275=75; 1 el için kademeli Necmi $5 → kapanış 80.
            Assert.AreEqual(275, penalty);
            Assert.AreEqual(75, state.Resources.Cash);
            StreetNightReport night1 = flow.CompleteStreetNight(state);
            Assert.AreEqual(5, night1.NecmiOddJobCash);
            Assert.AreEqual(80, night1.CashAfter);
            Assert.IsFalse(night1.CityMapUnlockedNow);
            Assert.IsFalse(state.Street.IsCityMapUnlocked);

            // Gece 2: dünkü kapanma açılmış olmalı.
            state.NightNumber = 2;
            flow.BeginStreetNight(state, balance);
            CollectionAssert.IsEmpty(state.Street.ClosedGameIds);
            string reason;
            // Kasa $80: %15 tavanı (D-27) $12; $10 bahis açık noktada geçerlidir.
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.ShellGame, 10, out reason));

            // Geceler 2-4: dürüst kazanç + kademeli stipend; 5. gecede $500 aşılır.
            Action<int, int, int> grind = (bet, gross, hands) =>
            {
                for (int i = 0; i < hands; i++)
                    flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, bet, gross));
            };
            grind(100, 200, 2); // +200 → 280, stipend 2 el = $10 → 290
            flow.CompleteStreetNight(state);
            state.NightNumber = 3;
            flow.BeginStreetNight(state, balance);
            grind(100, 200, 1); // +100 → 390, stipend $5 → 395
            flow.CompleteStreetNight(state);
            Assert.IsFalse(state.Street.IsCityMapUnlocked);

            state.NightNumber = 4;
            flow.BeginStreetNight(state, balance);
            grind(50, 100, 1); // +50 → 445, stipend $5 → 450 (henüz açılmadı)
            StreetNightReport night4 = flow.CompleteStreetNight(state);
            Assert.IsFalse(night4.CityMapUnlockedNow);

            state.NightNumber = 5;
            flow.BeginStreetNight(state, balance);
            grind(50, 100, 1); // +50 → 500, stipend $5 → 505
            StreetNightReport night5 = flow.CompleteStreetNight(state);
            Assert.AreEqual(5, night5.NightNumber);
            Assert.AreEqual(505, night5.CashAfter);
            Assert.IsTrue(night5.CityMapUnlockedNow);
            Assert.IsTrue(state.Street.IsCityMapUnlocked);
            CollectionAssert.Contains(state.UnlockedFeatureIds, "city_map");

            // İkinci tamamlama özelliği tekillemez.
            flow.CompleteStreetNight(state);
            int count = 0;
            foreach (string id in state.UnlockedFeatureIds) if (id == "city_map") count++;
            Assert.AreEqual(1, count);
        }

        // D-28 + BAL18-03: Necmi'nin ufak işleri kademeli — el başına $5,
        // 6 elde tavan $30; 4 el $20; 0 el $0 (farm engellenir).
        [Test]
        public void CompleteStreetNight_PaysNecmiOddJobsAtSixHands()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 2, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            for (int i = 0; i < StreetGameRules.NecmiOddJobMinHands; i++)
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 10, 10));
            Assert.AreEqual(200, state.Resources.Cash);

            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.IsNotNull(report);
            Assert.AreEqual(30, report.NecmiOddJobCash);
            Assert.AreEqual(230, report.CashAfter);
            Assert.AreEqual(30, report.NetChangeTonight);
        }

        [Test]
        public void CompleteStreetNight_PaysNecmiOddJobsPerHandBelowSix()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 2, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            for (int i = 0; i < 4; i++)
                flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 10, 10));

            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.IsNotNull(report);
            Assert.AreEqual(20, report.NecmiOddJobCash);
            Assert.AreEqual(220, report.CashAfter);

            // 5 el → $25
            Assert.AreEqual(25, StreetGameRules.CalculateNecmiOddJobCash(5, 30));
            Assert.AreEqual(5, StreetGameRules.CalculateNecmiOddJobCash(1, 30));
            Assert.AreEqual(30, StreetGameRules.CalculateNecmiOddJobCash(20, 30));
        }

        [Test]
        public void CompleteStreetNight_NoNecmiOddJobsWithZeroHands()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 2, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());

            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.IsNotNull(report);
            Assert.AreEqual(0, report.NecmiOddJobCash);
            Assert.AreEqual(200, report.CashAfter);
            Assert.AreEqual(0, StreetGameRules.CalculateNecmiOddJobCash(0, 30));
            // İkinci kapanışta da ödeme yok (rapor zaten yok).
            Assert.IsNull(flow.CompleteStreetNight(state));
            Assert.AreEqual(200, state.Resources.Cash);
        }

        [Test]
        public void CompleteStreetNight_DoesNotUnlockBelowThreshold()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(499, 3, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.IsFalse(report.CityMapUnlockedNow);
            Assert.IsFalse(state.Street.IsCityMapUnlocked);
        }

        [Test]
        public void BeginStreetNight_SecondCallWhileBegun_DoesNotResetTonight()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(100, 3, 1);
            flow.BeginStreetNight(state, new BalanceConfigData());
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 50, 150));
            Assert.AreEqual(200, state.Resources.Cash);

            // Sahne acilisi + panelin el baslatmasi ust uste binebilir: ikinci
            // Begin gece basi kasayi/sayaclari sifirlarsa el ve rapor bozulur.
            flow.BeginStreetNight(state, new BalanceConfigData());
            Assert.IsTrue(flow.IsBegun);
            Assert.AreEqual(200, state.Resources.Cash);
            Assert.AreEqual(1, state.Street.HandsPlayedTonight);
            Assert.AreEqual(100, flow.GetNetWon(GameKind.HiLo));
            string reason;
            // Kasa $200, %15 tavanı (D-27) $30'dur.
            Assert.IsTrue(flow.CanPlayGame(state, GameKind.HiLo, 30, out reason), reason);
        }

        [Test]
        public void CompleteStreetNight_WhenNotBegun_ReturnsNull()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(100, 3, 1);
            Assert.IsFalse(flow.IsBegun);
            Assert.IsNull(flow.CompleteStreetNight(state),
                "Baslamamis gecede sahte rapor uretilmemeli (BUG-02).");
        }

        [Test]
        public void CompleteStreetNight_SecondCallReturnsNull()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(100, 3, 1);
            // BAL18-03 kademeli stipend bu neti maskelemesin: stipend kapalı.
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 50, 150));
            StreetNightReport first = flow.CompleteStreetNight(state);
            Assert.IsNotNull(first);
            Assert.AreEqual(100, first.NetChangeTonight);
            // Cift "End night": ikinci rapor yok, gece ikinci kez kapanamaz.
            Assert.IsNull(flow.CompleteStreetNight(state));
            Assert.IsFalse(flow.IsBegun);
        }

        // V54: rapor neti tek kaynaktan cash delta'dır; satır toplamları Income - Expenses = Net.
        [Test]
        public void StreetReport_NetIsCashDeltaAndRowsReconcile()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 1, 1);
            // BAL18-03 kademeli stipend satır/net eşleşmesini maskelemesin: stipend kapalı.
            flow.BeginStreetNight(state, new BalanceConfigData { StreetNightStipendCash = 0 });
            flow.RecordHandResult(state, GameKind.HiLo, Hand(GameKind.HiLo, 10, 0));
            flow.RecordHandResult(state, GameKind.HighCard, Hand(GameKind.HighCard, 10, 0));
            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.AreEqual(180, state.Resources.Cash);
            Assert.AreEqual(200, report.CashAtNightStart);
            Assert.AreEqual(180, report.CashAfter);
            Assert.AreEqual(-20, report.NetChangeTonight);
            Assert.AreEqual(-20, report.ResolveNetChange());
            Assert.IsTrue(report.HasCashBaseline);

            NightReportPanel.BuildStreetRows(report, out var income, out var expenses);
            int totalIncome = NightReportPanel.SumAmounts(income);
            int totalExpenses = NightReportPanel.SumAmounts(expenses);
            Assert.AreEqual(0, totalIncome);
            Assert.AreEqual(20, totalExpenses);
            Assert.AreEqual(report.ResolveNetChange(), totalIncome - totalExpenses,
                "Income - Expenses = Net");
            StringAssert.Contains("Net change: -$20", NightReportPanel.FormatStreetReport(report));

            // Bayat/çelişkili NetChange alanı UI'ı yanıltmaz: net yine cash delta'dan gelir.
            report.NetChangeTonight = -49;
            NightReportPanel.BuildStreetRows(report, out income, out expenses);
            Assert.AreEqual(0, NightReportPanel.SumAmounts(income));
            Assert.AreEqual(20, NightReportPanel.SumAmounts(expenses));
            Assert.AreEqual(-20, report.ResolveNetChange());
            StringAssert.DoesNotContain("-$49", NightReportPanel.FormatStreetReport(report));
        }

        // V54: Key Metrics placeholder tireleri yerine gerçek gece deltaları rapora yazılır.
        [Test]
        public void StreetReport_KeyMetricsCaptureActualDeltas()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = NewStreetState(200, 1, 1);
            state.Resources.Reputation = 20f;
            state.Resources.Heat = 10f;
            state.Resources.CustomerTrust = 50f;
            flow.BeginStreetNight(state, new BalanceConfigData());
            state.Resources.Reputation += 4f;
            state.Resources.Heat -= 2.5f;
            state.Resources.CustomerTrust += 1.2f;
            StreetNightReport report = flow.CompleteStreetNight(state);
            Assert.AreEqual(4f, report.ReputationDelta, 0.0001f);
            Assert.AreEqual(-2.5f, report.HeatDelta, 0.0001f);
            Assert.AreEqual(1.2f, report.CustomerTrustDelta, 0.0001f);
        }

        // V54: kapanan oyun ham anahtarı ("hi_lo") yerine görünen adla yazılır.
        [Test]
        public void StreetReport_ClosedGameIdsAreMappedToDisplayNames()
        {
            Assert.AreEqual("Hi-Lo case, Barbut wall, Shell box, High-card lamp",
                NightReportPanel.FormatClosedGameNames(new[]
                {
                    "hi_lo", "street_craps", "shell_game", "high_card"
                }));
            var report = new StreetNightReport { CashAfter = 200 };
            report.ClosedGameIds.Add("hi_lo");
            string body = NightReportPanel.FormatStreetReport(report);
            StringAssert.Contains("Closed tonight: Hi-Lo case", body);
            StringAssert.DoesNotContain("hi_lo", body);
            Assert.AreEqual("Hi-Lo case", StreetGameRules.GetDisplayNameById("hi_lo"));
            Assert.AreEqual("Hi-Lo case", StreetSceneController.GetDisplayName(GameKind.HiLo));
        }

        // V55: üst HUD ve alt panel aynı state.Resources.Cash değerini aynı anda gösterir.
        [Test]
        public void StreetCash_HudAndBottomPanelUseSameSourceAndFormat()
        {
            var state = NewStreetState(144, 1, 2);
            state.Street.HandsPlayedTonight = 3;
            string hud = HudTextFormatter.FormatCash(state.Resources.Cash);
            string line = StreetPlayPanel.FormatNightCashLine(state.Resources.Cash, state.Street.HandsPlayedTonight);
            Assert.AreEqual("$144", hud);
            Assert.AreEqual("Cash $144 · hands tonight 3", line);
            StringAssert.Contains(hud, line);
            Assert.IsTrue(HudController.ShouldSnapCashToState(NightMode.Street),
                "Sokakta HUD cash ara animasyon değeri göstermemeli");
            Assert.IsFalse(HudController.ShouldSnapCashToState(NightMode.Venue));
        }
    }
}
