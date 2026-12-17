using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using HouseEdge.Tests.WP7;

namespace HouseEdge.Tests.W2C
{
    [TestFixture]
    public class RankingSnapshotTests
    {
        private GameState PlayerStrongState()
        {
            GameState state = Wp7Factory.MakeState(1, 5000);
            VenueInstanceState venue = Wp7Factory.MakeVenue("pv", "venue_tier3", VenueTier.Tier3, Neighborhood.Harbor);
            venue.Metrics.Attraction = 60;
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = "pv";
            state.Resources.Reputation = 80f;
            return state;
        }

        private static RankEntryState FindEntry(WeeklyRankSnapshotState snapshot, string name, bool isPlayer)
        {
            foreach (RankEntryState entry in snapshot.Entries)
            {
                if (entry.IsPlayer == isPlayer && (isPlayer || entry.Name == name)) return entry;
            }
            return null;
        }

        [Test]
        public void WeeklySnapshots_CarryIncomeReputationPreviousRankAndResetAccumulators()
        {
            GameState state = PlayerStrongState();
            state.WeeklyPlayerIncome = 420;
            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            var rng = new StubRandom(42);

            for (int night = 1; night <= 7; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, new Wp7TestCatalog(), rng);
            }

            WeeklyRankSnapshotState first = state.LatestRankSnapshot;
            Assert.AreEqual(7, first.NightNumber);
            Assert.AreEqual(4, first.Entries.Count);
            RankEntryState player = FindEntry(first, null, true);
            Assert.IsNotNull(player);
            Assert.AreEqual(420, player.WeeklyIncome);
            Assert.AreEqual(80f, player.Reputation, 0.001f);
            Assert.AreEqual(0, player.PreviousRank);
            RankEntryState golden = FindEntry(first, "Golden Palace", false);
            Assert.IsNotNull(golden);
            Assert.Greater(golden.WeeklyIncome, 0);
            Assert.Greater(golden.Reputation, 0f);

            // Snapshot sonrası biriktiriciler sıfırlanır.
            Assert.AreEqual(0, state.WeeklyPlayerIncome);
            foreach (RivalState rival in state.Rivals) Assert.AreEqual(0, rival.WeeklyRevenue);

            for (int night = 8; night <= 14; night++)
            {
                state.NightNumber = night;
                sim.SimulateNight(state, new Wp7TestCatalog(), rng);
            }

            WeeklyRankSnapshotState second = state.LatestRankSnapshot;
            Assert.AreEqual(14, second.NightNumber);
            foreach (RankEntryState entry in second.Entries)
            {
                RankEntryState before = FindEntry(first, entry.Name, entry.IsPlayer);
                Assert.AreEqual(before.Rank, entry.PreviousRank, entry.Name);
            }
        }

        [Test]
        public void FormatRankLine_ArrowsAndColumns()
        {
            var up = new RankEntryState { Name = "Velvet Club", Value = 12000, Rank = 2, PreviousRank = 4, WeeklyIncome = 840, Reputation = 45f };
            string upLine = RankingPanel.FormatRankLine(up);
            StringAssert.Contains("#2 Velvet Club ^2", upLine);
            StringAssert.Contains("$12,000", upLine);
            StringAssert.Contains("$840/wk", upLine);
            Assert.That(upLine, Does.Not.Contain("Rep"));
            Assert.That(upLine, Does.Not.Contain("45"));

            var down = new RankEntryState { Name = "Harbor Coffee", Value = 2000, Rank = 4, PreviousRank = 3 };
            StringAssert.Contains("v1", RankingPanel.FormatRankLine(down));

            var same = new RankEntryState { Name = "Golden Palace", Value = 15000, Rank = 1, PreviousRank = 1, IsPlayer = true };
            string sameLine = RankingPanel.FormatRankLine(same);
            StringAssert.Contains("(you) =", sameLine);

            var fresh = new RankEntryState { Name = "Newcomer", Value = 1, Rank = 4, PreviousRank = 0 };
            StringAssert.Contains("new", RankingPanel.FormatRankLine(fresh));

            string body = RankingPanel.FormatSnapshot(new WeeklyRankSnapshotState
            {
                NightNumber = 7,
                Entries = new System.Collections.Generic.List<RankEntryState> { up, down }
            });
            StringAssert.Contains("Velvet Club", body);
            StringAssert.Contains("Harbor Coffee", body);
            StringAssert.Contains(RivalLeaderboard.FormulaLine, body);
            Assert.That(body, Does.Not.Contain("reputation"));
            Assert.That(body, Does.Not.Contain("Rep "));
        }

        [Test]
        public void RankingMetric_SingleSourceIsVenueValue_AndWeeklyIncomeTiebreak()
        {
            // CityMap liderlik satiri + siralama onizleme satiri ayni ad/olcek/deger.
            Assert.AreEqual("Venue value $15,000", CityMapPanel.FormatLeaderboardMeta(15000));
            Assert.AreEqual("VENUE VALUE", RankingPanel.EmptyColumnHeaders[2]);
            Assert.That(RankingPanel.EmptyColumnHeaders.Length, Is.EqualTo(4));
            Assert.That(typeof(RankingPanel.RankingPreviewRow).GetField("Reputation"), Is.Null,
                "siralama satirinda ikinci bir REP/Rating metrigi yok");

            // Tek satirlik formul ve mekanikle uyumlu ipucu.
            Assert.AreEqual(RivalLeaderboard.FormulaLine, RankingPanel.EmptyTipTexts[0]);
            StringAssert.Contains("venue value", RankingPanel.EmptyTipTexts[1].ToLowerInvariant());
            Assert.That(RankingPanel.EmptyTipTexts[1].ToLowerInvariant(), Does.Not.Contain("reputation"));
            Assert.That(RankingPanel.EmptyTipTexts[0], Does.Not.Contain("\n"));

            // Canli tablo: once mekan degeri; esitlikte haftalik gelir; #1'in degeri #4'ten dusuk olamaz.
            var state = new GameState { NightNumber = 3 };
            state.Player.DisplayName = "Lucky Tony";
            state.Resources.Reputation = 20f;
            state.Rivals = new System.Collections.Generic.List<RivalState>
            {
                new RivalState { RivalId = "golden_palace", DisplayName = "Golden Palace", VenueValue = 15000, WeeklyRevenue = 300, Reputation = 55f },
                new RivalState { RivalId = "velvet_club", DisplayName = "Velvet Club", VenueValue = 6000, WeeklyRevenue = 500, Reputation = 45f },
                new RivalState { RivalId = "harbor_coffee", DisplayName = "Harbor Coffee", VenueValue = 6000, WeeklyRevenue = 250, Reputation = 35f }
            };
            System.Collections.Generic.IReadOnlyList<RivalLeaderboardRow> rows = RivalLeaderboard.Build(state, null, 5);
            Assert.AreEqual("Golden Palace", rows[0].Name);
            Assert.AreEqual("Velvet Club", rows[1].Name, "esit degerde haftalik gelir yuksek olan once");
            Assert.AreEqual("Harbor Coffee", rows[2].Name);
            Assert.IsTrue(rows[3].IsPlayer);
            for (int i = 0; i < rows.Count; i++)
            {
                if (i > 0)
                {
                    bool ordered = rows[i - 1].VenueValue > rows[i].VenueValue
                        || (rows[i - 1].VenueValue == rows[i].VenueValue
                            && rows[i - 1].WeeklyValue >= rows[i].WeeklyValue);
                    Assert.IsTrue(ordered, "satir " + i + " formul sirasinda");
                }
            }
            Assert.GreaterOrEqual(rows[0].VenueValue, rows[rows.Count - 1].VenueValue,
                "#1 oyuncu metrigi #4'ten dusuk degil");
            Assert.AreEqual(4, RivalSimulator.CalculateLivePlayerRank(state, null),
                "esitlik formulude canli sira tabloyla ayni");

            // Haftalik snapshot ayni formula ile siralanir.
            var snapState = new GameState { NightNumber = 7 };
            snapState.Player.DisplayName = "Lucky Tony";
            snapState.Rivals = new System.Collections.Generic.List<RivalState>
            {
                new RivalState { RivalId = "a", DisplayName = "Alpha", VenueValue = 6000, WeeklyRevenue = 200, Reputation = 90f },
                new RivalState { RivalId = "b", DisplayName = "Beta", VenueValue = 6000, WeeklyRevenue = 900, Reputation = 10f }
            };
            WeeklyRankSnapshotState snapshot = new RivalSimulator().TakeWeeklySnapshot(snapState, null, 7);
            Assert.AreEqual("Beta", snapshot.Entries[0].Name);
            Assert.AreEqual("Alpha", snapshot.Entries[1].Name);
            Assert.AreEqual(7, snapshot.NightNumber);
            string previewTitle = RankingPanel.FormatSnapshot(snapshot);
            StringAssert.Contains(RivalLeaderboard.FormulaLine, previewTitle);
            Assert.That(previewTitle, Does.Not.Contain("Rep"));
        }

        [Test]
        public void ReactionHook_HotRivalRaidIsExposedBySimulator()
        {
            GameState state = Wp7Factory.MakeState(5, 0);
            var rival = new RivalState();
            rival.RivalId = "hot";
            rival.DisplayName = "Hot";
            rival.Neighborhood = Neighborhood.Harbor;
            rival.Attraction = 20f;
            rival.Reputation = 60f;
            rival.VenueValue = 6000;
            rival.Cash = 1000;
            rival.Heat = 98;
            state.Rivals.Add(rival);

            RivalSimulator sim = RivalSimulator.CreateSharedMarket();
            sim.SimulateNight(state, new Wp7TestCatalog(), new StubRandom(11));

            bool found = false;
            foreach (RivalReaction reaction in sim.LastReactions)
            {
                if (reaction.ReactionCode == "rival_raid_setback") found = true;
            }
            Assert.IsTrue(found);
        }

        [Test]
        public void FormatReaction_KnownCodesReadAsToasts()
        {
            var priceWar = new RivalReaction { RivalId = "velvet_club", ReactionCode = "rival_price_war", NightNumber = 9 };
            StringAssert.Contains("Velvet Club", RankingPanel.FormatReaction(priceWar, "Velvet Club"));
            StringAssert.Contains("prices", RankingPanel.FormatReaction(priceWar, "Velvet Club"));

            var poaching = new RivalReaction { RivalId = "golden_palace", ReactionCode = "rival_staff_poaching", NightNumber = 9 };
            StringAssert.Contains("staff", RankingPanel.FormatReaction(poaching, "Golden Palace"));
        }

        [Test]
        public void CityMapRankSummaryLine_UsesLatestSnapshot()
        {
            GameState state = PlayerStrongState();
            Assert.AreEqual("", CityMapPanel.FormatRankSummaryLine(state));

            var snapshot = new WeeklyRankSnapshotState { NightNumber = 7 };
            snapshot.Entries.Add(new RankEntryState { Name = "Tester", IsPlayer = true, Rank = 2 });
            state.LatestRankSnapshot = snapshot;

            string line = CityMapPanel.FormatRankSummaryLine(state);
            StringAssert.Contains("#2", line);
            StringAssert.Contains("night 7", line);
        }
    }
}
