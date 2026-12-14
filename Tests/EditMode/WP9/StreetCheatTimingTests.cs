using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP9
{
    [TestFixture]
    public class StreetCheatTimingTests
    {
        [Test]
        public void Windows_WidenWithCheatSkill()
        {
            Assert.AreEqual(StreetCheatTiming.GetGoodWindow(5),
                StreetCheatTiming.GetGoodWindow(1) * 2f, 0.0001f);
            Assert.Greater(StreetCheatTiming.GetPerfectWindow(5),
                StreetCheatTiming.GetPerfectWindow(1));
            Assert.AreEqual(StreetCheatTiming.GetGoodWindow(99),
                StreetCheatTiming.GetGoodWindow(5), 0.0001f,
                "beceri 5 üstünde kırpılır");
        }

        [Test]
        public void Evaluate_GradesByErrorBands()
        {
            ReflexResult perfect = StreetCheatTiming.Evaluate(0f, 1);
            Assert.AreEqual(ReflexGrade.Perfect, perfect.Grade);
            Assert.AreEqual(1f, perfect.Quality, 0.0001f);
            Assert.IsTrue(perfect.IsSuccess);

            ReflexResult good = StreetCheatTiming.Evaluate(StreetCheatTiming.GetGoodWindow(1), 1);
            Assert.AreEqual(ReflexGrade.Good, good.Grade);
            Assert.IsTrue(good.IsSuccess);
            Assert.GreaterOrEqual(good.Quality, 0.6f);

            ReflexResult miss = StreetCheatTiming.Evaluate(10f, 1);
            Assert.AreEqual(ReflexGrade.Miss, miss.Grade);
            Assert.AreEqual(0f, miss.Quality, 0.0001f);
            Assert.IsFalse(miss.IsSuccess);
        }

        [Test]
        public void Evaluate_QualityDecreasesMonotonically()
        {
            float previous = 2f;
            for (float error = 0f; error <= 1.2f; error += 0.05f)
            {
                float quality = StreetCheatTiming.Evaluate(error, 2).Quality;
                Assert.LessOrEqual(quality, previous + 0.0001f,
                    "hata büyüdükçe kalite artmamalı, hata=" + error);
                previous = quality;
            }
        }

        [Test]
        public void EvaluateBarPosition_TargetIsPerfect()
        {
            ReflexResult atTarget = StreetCheatTiming.EvaluateBarPosition(
                StreetCheatTiming.HiLoBarTargetPosition, StreetCheatTiming.HiLoBarPeriodSeconds, 3);
            Assert.AreEqual(ReflexGrade.Perfect, atTarget.Grade);

            ReflexResult far = StreetCheatTiming.EvaluateBarPosition(
                0f, StreetCheatTiming.HiLoBarPeriodSeconds, 3);
            Assert.Less(far.Quality, atTarget.Quality);
        }

        [Test]
        public void BuildReflexConfig_MapsKindsAndWindows()
        {
            ReflexChallengeConfig hiLo = StreetGameRules.BuildReflexConfig(GameKind.HiLo, 3);
            Assert.AreEqual(ReflexKind.TimingBar, hiLo.Kind);
            Assert.AreEqual(StreetCheatTiming.GetGoodWindow(3), hiLo.GoodWindowSeconds, 0.0001f);

            Assert.AreEqual(ReflexKind.TimingStopwatch,
                StreetGameRules.BuildReflexConfig(GameKind.StreetCraps, 1).Kind);
            ReflexChallengeConfig shell = StreetGameRules.BuildReflexConfig(GameKind.ShellGame, 1);
            Assert.AreEqual(ReflexKind.SequenceKeys, shell.Kind);
            Assert.GreaterOrEqual(shell.SequenceLength, 1);
            Assert.AreEqual(ReflexKind.ReflexWindow,
                StreetGameRules.BuildReflexConfig(GameKind.HighCard, 1).Kind);
            Assert.AreEqual(0f, shell.Difficulty, 0.0001f, "en kolay oyun zorluk 8");
            Assert.AreEqual(1f, StreetGameRules.BuildReflexConfig(GameKind.StreetCraps, 1).Difficulty, 0.0001f);
        }
    }
}
