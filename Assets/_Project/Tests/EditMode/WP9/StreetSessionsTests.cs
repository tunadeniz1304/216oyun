using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP9
{
    [TestFixture]
    public class StreetSessionsTests
    {
        private MiniGameAction Roll(string guess)
        {
            var action = new MiniGameAction();
            action.ActionId = StreetCrapsSession.ActionRoll;
            action.StringValue = guess;
            return action;
        }

        private MiniGameAction Pick(int index)
        {
            var action = new MiniGameAction();
            action.ActionId = ShellGameSession.ActionPickPrefix + index;
            return action;
        }

        private MiniGameAction Guess(bool high)
        {
            var action = new MiniGameAction();
            action.ActionId = high ? HighCardSession.ActionGuessHigh : HighCardSession.ActionGuessLow;
            return action;
        }

        [Test]
        public void Craps_UnderAndOverWinPayDouble()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(1, 2);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_house_wins", 0f, rng);
            MiniGameRoundResult result = session.Act(Roll(StreetCrapsSession.GuessUnder));
            Assert.AreEqual(MiniGameOutcome.Won, result.Outcome);
            Assert.AreEqual(200, result.GrossPayout);
            Assert.AreEqual(100, result.NetProfit);
            Assert.AreEqual(MiniGameSessionState.Resolved, session.State);

            var rng2 = new StubGameRandom();
            rng2.EnqueueInts(5, 6);
            var session2 = new StreetCrapsSession(null);
            session2.StartRound(100, "seven_house_wins", 0f, rng2);
            Assert.AreEqual(MiniGameOutcome.Won,
                session2.Act(Roll(StreetCrapsSession.GuessOver)).Outcome);
        }

        [Test]
        public void Craps_SevenHouseWinsOrHalfRefund()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(3, 4);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_house_wins", 0f, rng);
            MiniGameRoundResult lost = session.Act(Roll(StreetCrapsSession.GuessUnder));
            Assert.AreEqual(MiniGameOutcome.Lost, lost.Outcome);
            Assert.AreEqual(0, lost.GrossPayout);

            var rng2 = new StubGameRandom();
            rng2.EnqueueInts(3, 4);
            var session2 = new StreetCrapsSession(null);
            session2.StartRound(100, "seven_half_refund", 0f, rng2);
            MiniGameRoundResult pushed = session2.Act(Roll(StreetCrapsSession.GuessOver));
            Assert.AreEqual(MiniGameOutcome.Pushed, pushed.Outcome);
            Assert.AreEqual(50, pushed.GrossPayout);
        }

        [Test]
        public void Craps_InvalidGuessDoesNotResolve()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(2, 2);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_house_wins", 0f, rng);
            Assert.IsNull(session.Act(Roll("sideways")));
            Assert.AreEqual(MiniGameSessionState.AwaitingAction, session.State);
        }

        // D-28: sokak ödemesi 3,15x (RTP %105); eski adil 3x yerine.
        [Test]
        public void Shell_CorrectPickPaysStreet105PercentOdds_WrongLoses()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(1);
            var session = new ShellGameSession(null);
            session.StartRound(100, "fair", 0f, rng);
            MiniGameRoundResult won = session.Act(Pick(1));
            Assert.AreEqual(MiniGameOutcome.Won, won.Outcome);
            Assert.AreEqual(315, won.GrossPayout);

            var rng2 = new StubGameRandom();
            rng2.EnqueueInts(2);
            var session2 = new ShellGameSession(null);
            session2.StartRound(100, "fair", 0f, rng2);
            MiniGameRoundResult lost = session2.Act(Pick(0));
            Assert.AreEqual(MiniGameOutcome.Lost, lost.Outcome);
            Assert.AreEqual(-100, lost.NetProfit);
            Assert.AreEqual(2, session2.RevealedPosition);
        }

        [Test]
        public void HighCard_WinPaysProbabilityOdds_TiePushes()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(10, 5);
            var session = new HighCardSession(null);
            session.StartRound(100, "standard", 0f, rng);
            MiniGameRoundResult won = session.Act(Guess(false));
            Assert.AreEqual(MiniGameOutcome.Won, won.Outcome);
            // D-28 kenar %5'ten −%5'e: p(alçak) = 8/13; çarpan = (1 + 0,05 - 1/13) / (8/13) = 1,58125 → 158
            Assert.AreEqual(158, won.GrossPayout);

            var rng2 = new StubGameRandom();
            rng2.EnqueueInts(10, 10);
            var session2 = new HighCardSession(null);
            session2.StartRound(100, "standard", 0f, rng2);
            MiniGameRoundResult tie = session2.Act(Guess(true));
            Assert.AreEqual(MiniGameOutcome.Pushed, tie.Outcome);
            Assert.AreEqual(100, tie.GrossPayout);
        }

        [Test]
        public void HighCard_ImpossibleGuessIsDisabled()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(14);
            var session = new HighCardSession(null);
            session.StartRound(100, "standard", 0f, rng);
            foreach (MiniGameActionDefinition def in session.AvailableActions)
            {
                if (def.ActionId == HighCardSession.ActionGuessHigh)
                    Assert.IsFalse(def.Enabled, "As varken yüksek tahmin edilemez");
                if (def.ActionId == HighCardSession.ActionGuessLow)
                    Assert.IsTrue(def.Enabled);
            }
            Assert.IsNull(session.Act(Guess(true)));
        }

        [Test]
        public void Factory_CreatesStreetSessions_OddsAndHiLoRules()
        {
            var noHiLo = new StreetMiniGameFactory(null);
            Assert.IsInstanceOf<StreetCrapsSession>(noHiLo.CreateSession(GameKind.StreetCraps, null));
            Assert.IsInstanceOf<ShellGameSession>(noHiLo.CreateSession(GameKind.ShellGame, null));
            Assert.IsInstanceOf<HighCardSession>(noHiLo.CreateSession(GameKind.HighCard, null));
            Assert.IsNull(noHiLo.CreateSession(GameKind.HiLo, null));
            Assert.IsNull(noHiLo.CreateSession(GameKind.Slot, null));
            Assert.IsNotNull(noHiLo.GetOddsModel(GameKind.StreetCraps, null));
            Assert.IsNotNull(noHiLo.GetOddsModel(GameKind.ShellGame, null));
            Assert.IsNotNull(noHiLo.GetOddsModel(GameKind.HighCard, null));

            var withHiLo = new StreetMiniGameFactory(new FakeHiLoFactory());
            IMiniGameSession wrapped = withHiLo.CreateSession(GameKind.HiLo, null);
            Assert.IsInstanceOf<StreetHiLoSession>(wrapped);
            var rng = new StubGameRandom();
            wrapped.StartRound(50, "standard", 0f, rng);
            Assert.IsTrue(((StreetHiLoSession)wrapped).HasCheatWindowOpen);
            Assert.AreEqual(GameKind.HiLo, wrapped.Kind);
        }

        [Test]
        public void CrapsOdds_HouseEdgeMatchesSevenVariants()
        {
            var odds = new StreetCrapsOddsModel(null);
            Assert.AreEqual(1f / 6f, odds.GetHouseEdge("seven_house_wins", 0f), 0.0001f);
            Assert.AreEqual(1f / 12f, odds.GetHouseEdge("seven_half_refund", 0f), 0.0001f);
            // D-28: sokak varsayılanı tam iade, kenar %0.
            Assert.AreEqual(0f, odds.GetHouseEdge("seven_full_refund", 0f), 0.0001f);
            Assert.AreEqual(0f, odds.GetCashOutProbabilityAtMultiplier(2f, new MiniGamePlayerPolicy()));
        }

        // D-28: sokak barbutunda yedi gelirse bahis tam iade (Pushed).
        [Test]
        public void Craps_SevenFullRefundPushesWholeStake()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(3, 4);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_full_refund", 0f, rng);
            MiniGameRoundResult pushed = session.Act(Roll(StreetCrapsSession.GuessUnder));
            Assert.AreEqual(MiniGameOutcome.Pushed, pushed.Outcome);
            Assert.AreEqual(100, pushed.GrossPayout);
            Assert.AreEqual(0, pushed.NetProfit);
        }

        // D-28: sokak oturumu varyantlari (StreetNightController bunlari secer).
        [Test]
        public void StreetDefaultVariants_AreD28StreetOdds()
        {
            Assert.AreEqual(MiniGameVariantIds.HiLoStreetStandard,
                StreetGameRules.GetDefaultVariantId(GameKind.HiLo));
            Assert.AreEqual(MiniGameVariantIds.CrapsSevenFullRefund,
                StreetGameRules.GetDefaultVariantId(GameKind.StreetCraps));
        }

        [Test]
        public void CrapsOdds_SimulationConvergesNearExpectedRtp()
        {
            var odds = new StreetCrapsOddsModel(null);
            var rng = new LcgGameRandom(12345u);
            var policy = new MiniGamePlayerPolicy();
            long total = 0;
            const int rounds = 12000;
            for (int i = 0; i < rounds; i++)
                total += odds.SimulateCustomerRoundPayout(100, "seven_house_wins", 0f, policy, rng);
            double rtp = total / (double)(rounds * 100);
            Assert.Greater(rtp, 0.80);
            Assert.Less(rtp, 0.87);
        }

        // D-28: sokak varyantı kenarı −%5 (RTP %105), eski adil %0 yerine.
        [Test]
        public void ShellOdds_StreetVariantHasMinusFiveEdgeAndPaysByChance()
        {
            var odds = new ShellGameOddsModel(null);
            Assert.AreEqual(-0.05f, odds.GetHouseEdge("fair", 0f), 0.0001f);
            var rng = new LcgGameRandom(777u);
            long total = 0;
            const int rounds = 9000;
            for (int i = 0; i < rounds; i++)
                total += odds.SimulateCustomerRoundPayout(100, "fair", 0f, new MiniGamePlayerPolicy(), rng);
            double rtp = total / (double)(rounds * 100);
            Assert.Greater(rtp, 0.99);
            Assert.Less(rtp, 1.11);
        }

        [Test]
        public void HighCardOdds_SimulationRtpMatchesExpectedRtp()
        {
            // D-28: oturumun gerçek ödemesi (beraberlik iadesi dahil) odds modelinin
            // ilan ettiği RTP'ye (1 - kenar = 1,05) yakınsamalı; DecisionSkill=1 optimal oyunu sürer.
            var odds = new HighCardOddsModel(null);
            var rng = new LcgGameRandom(4242u);
            var policy = new MiniGamePlayerPolicy();
            policy.DecisionSkill = 1f;
            long total = 0;
            const int rounds = 20000;
            for (int i = 0; i < rounds; i++)
                total += odds.SimulateCustomerRoundPayout(100, "standard", 0f, policy, rng);
            double rtp = total / (double)(rounds * 100);
            Assert.AreEqual(1.0 - HighCardSession.DefaultHouseEdge, odds.GetExpectedRtp("standard", 0f), 0.0001d);
            Assert.Greater(rtp, 1.00);
            Assert.Less(rtp, 1.10);
        }
    }
}
