using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    [TestFixture]
    public class CityMapDioramaTests
    {
        private static List<MilestoneDefinitionData> Wave1()
        {
            return MilestoneDefinitions.CreateWave1Milestones();
        }

        private static CityMapPin SyntheticPin(float nx, float ny, string name)
        {
            CityMapPin pin = new CityMapPin();
            pin.Kind = CityMapPinKind.Rival;
            pin.TitleEn = name;
            pin.ShortLabelEn = name;
            pin.NormalizedX = nx;
            pin.NormalizedY = ny;
            return pin;
        }

        private static bool RectsOverlap(CityMapPinMarker a, CityMapPinMarker b)
        {
            float aLeft = a.LabelCenterX - a.LabelWidth * 0.5f;
            float aRight = a.LabelCenterX + a.LabelWidth * 0.5f;
            float aTop = a.LabelCenterY - a.LabelHeight * 0.5f;
            float aBottom = a.LabelCenterY + a.LabelHeight * 0.5f;
            float bLeft = b.LabelCenterX - b.LabelWidth * 0.5f;
            float bRight = b.LabelCenterX + b.LabelWidth * 0.5f;
            float bTop = b.LabelCenterY - b.LabelHeight * 0.5f;
            float bBottom = b.LabelCenterY + b.LabelHeight * 0.5f;
            return aRight > bLeft + 0.01f && bRight > aLeft + 0.01f
                && aBottom > bTop + 0.01f && bBottom > aTop + 0.01f;
        }

        [Test]
        public void PinLayout_AllLabelsStayInMapAndDoNotOverlap()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            Assert.That(pins.Count, Is.GreaterThanOrEqualTo(6));

            IReadOnlyList<CityMapPinMarker> markers = CityMapPinLayout.Compute(
                pins, CityMapPanel.MapWidth, CityMapPanel.MapHeight);

            Assert.That(markers.Count, Is.EqualTo(pins.Count));
            for (int i = 0; i < markers.Count; i++)
            {
                CityMapPinMarker marker = markers[i];
                Assert.That(marker.LabelWidth, Is.GreaterThanOrEqualTo(CityMapPinLayout.MinLabelWidth));
                Assert.That(marker.LabelWidth, Is.LessThanOrEqualTo(CityMapPinLayout.MaxLabelWidth));
                Assert.That(marker.LabelCenterX - marker.LabelWidth * 0.5f, Is.GreaterThanOrEqualTo(-0.01f));
                Assert.That(marker.LabelCenterX + marker.LabelWidth * 0.5f, Is.LessThanOrEqualTo(CityMapPanel.MapWidth + 0.01f));
                Assert.That(marker.LabelCenterY - marker.LabelHeight * 0.5f, Is.GreaterThanOrEqualTo(-0.01f));
                Assert.That(marker.LabelCenterY + marker.LabelHeight * 0.5f, Is.LessThanOrEqualTo(CityMapPanel.MapHeight + 0.01f));
                for (int j = i + 1; j < markers.Count; j++)
                {
                    Assert.IsFalse(RectsOverlap(marker, markers[j]),
                        "Pin labels overlap: " + i + " / " + j);
                }
            }
        }

        [Test]
        public void PinLayout_AvoidsDetailCardObstacle()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            IReadOnlyList<CityMapPin> pins = CityMapPinCatalog.GetPins(state, catalog);
            List<CityMapPinRect> avoid = new List<CityMapPinRect>
            {
                new CityMapPinRect { X = 20f, Y = 484f, Width = 520f, Height = 268f }
            };
            IReadOnlyList<CityMapPinMarker> markers = CityMapPinLayout.Compute(
                pins, CityMapPanel.MapWidth, CityMapPanel.MapHeight,
                CityMapPinLayout.DefaultPinWidth, CityMapPinLayout.DefaultPinHeight,
                CityMapPinLayout.DefaultLabelHeight, avoid);

            for (int i = 0; i < markers.Count; i++)
            {
                CityMapPinMarker m = markers[i];
                Assert.IsFalse(RectOverlapsObstacle(
                    m.LabelCenterX - m.LabelWidth * 0.5f, m.LabelCenterY - m.LabelHeight * 0.5f,
                    m.LabelWidth, m.LabelHeight, avoid[0]), "Label " + i + " under detail card.");
                Assert.IsFalse(RectOverlapsObstacle(
                    m.PinCenterX - CityMapPinLayout.DefaultPinWidth * 0.5f,
                    m.PinCenterY - CityMapPinLayout.DefaultPinHeight * 0.5f,
                    CityMapPinLayout.DefaultPinWidth, CityMapPinLayout.DefaultPinHeight, avoid[0]),
                    "Pin " + i + " under detail card.");
            }
        }

        private static bool RectOverlapsObstacle(float x, float y, float w, float h, CityMapPinRect o)
        {
            return x + w > o.X + 0.01f && o.X + o.Width > x + 0.01f
                && y + h > o.Y + 0.01f && o.Y + o.Height > y + 0.01f;
        }

        [Test]
        public void PinLayout_DuplicateAnchors_SeparatesPinsAndLabels()
        {
            List<CityMapPin> pins = new List<CityMapPin>
            {
                SyntheticPin(0.5f, 0.5f, "Alpha Club"),
                SyntheticPin(0.5f, 0.5f, "Beta Dice"),
                SyntheticPin(0.5f, 0.5f, "Gamma Casino"),
                SyntheticPin(0.5f, 0.5f, "Delta Breeze")
            };
            IReadOnlyList<CityMapPinMarker> markers = CityMapPinLayout.Compute(
                pins, CityMapPanel.MapWidth, CityMapPanel.MapHeight);
            for (int i = 0; i < markers.Count; i++)
            {
                for (int j = i + 1; j < markers.Count; j++)
                {
                    float dx = markers[i].PinCenterX - markers[j].PinCenterX;
                    float dy = markers[i].PinCenterY - markers[j].PinCenterY;
                    Assert.That(dx * dx + dy * dy, Is.GreaterThan(16f * 16f),
                        "Pins with the same anchor must be separated.");
                    Assert.IsFalse(RectsOverlap(markers[i], markers[j]));
                }
            }
        }

        [Test]
        public void PinLayout_IsDeterministic()
        {
            List<CityMapPin> pins = new List<CityMapPin>
            {
                SyntheticPin(0.3f, 0.5f, "Harbor Points"),
                SyntheticPin(0.31f, 0.51f, "Harbor Points Two"),
                SyntheticPin(0.7f, 0.6f, "Seaside Spot")
            };
            IReadOnlyList<CityMapPinMarker> a = CityMapPinLayout.Compute(pins, 1380f, 776f);
            IReadOnlyList<CityMapPinMarker> b = CityMapPinLayout.Compute(pins, 1380f, 776f);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].PinCenterX, Is.EqualTo(b[i].PinCenterX));
                Assert.That(a[i].PinCenterY, Is.EqualTo(b[i].PinCenterY));
                Assert.That(a[i].LabelCenterX, Is.EqualTo(b[i].LabelCenterX));
                Assert.That(a[i].LabelCenterY, Is.EqualTo(b[i].LabelCenterY));
                Assert.That(a[i].LabelWidth, Is.EqualTo(b[i].LabelWidth));
            }
        }

        [Test]
        public void MilestoneNames_ResolveHumanReadable_NoRawIds()
        {
            foreach (MilestoneDefinitionData def in Wave1())
            {
                string name = MilestoneDefinitions.ResolveDisplayName(def.Id, null);
                string desc = MilestoneDefinitions.ResolveDescription(def.Id, null);
                string reward = MilestoneDefinitions.ResolveRewardLabel(def.Id, null);
                string badge = MilestoneDefinitions.ResolveBadgeLabel(def.Id, null);
                Assert.That(name, Is.EqualTo(def.DisplayNameEn));
                Assert.That(name, Does.Not.Contain("_"));
                Assert.That(desc, Is.EqualTo(def.DescriptionEn));
                Assert.That(desc, Is.Not.Empty);
                Assert.That(reward, Does.StartWith("Reward:"));
                Assert.That(reward, Does.Not.Contain("_"));
                Assert.That(badge, Is.Not.Empty);
                Assert.That(badge, Does.Not.Contain("_"));
            }
            Assert.That(MilestoneDefinitions.ResolveDisplayName("legacy_cash_500_start", null),
                Is.EqualTo("Legacy Cash 500 Start"));
            Assert.That(MilestoneDefinitions.ResolveDisplayName("cash_500_start", null),
                Is.EqualTo("Cash 500 Start"));
        }

        [Test]
        public void MilestoneManager_ResolveMilestoneNames_UsesCatalogOrFallback()
        {
            var ids = new List<string> { MilestoneDefinitions.IdFirstVenue, "unknown_test_id" };
            IReadOnlyList<string> names = MilestoneManager.ResolveMilestoneNames(ids, null);
            Assert.That(names.Count, Is.EqualTo(2));
            Assert.That(names[0], Is.EqualTo("Back Room Owner"));
            Assert.That(names[1], Is.EqualTo("Unknown Test Id"));
            Assert.That(MilestoneManager.ResolveMilestoneName(MilestoneDefinitions.IdFirstVenue, null),
                Is.EqualTo("Back Room Owner"));
        }

        [Test]
        public void CityMilestones_AreReadOnlyAndIncludeCompletedProgress()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            foreach (MilestoneDefinitionData def in Wave1()) catalog.MilestonesList.Add(def);
            GameState state = Wp4TestData.MakeStreetState(600, false);

            IReadOnlyList<MilestoneCardEntry> rows = MilestoneDefinitions.BuildCityMilestones(state, catalog, 3);
            Assert.That(rows.Count, Is.EqualTo(3));
            Assert.That(state.Milestones.Count, Is.EqualTo(0), "Builder must not mutate state.Milestones.");
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.That(rows[i].DisplayNameEn, Does.Not.Contain("_"));
                Assert.That(rows[i].DescriptionEn, Is.Not.Empty);
                Assert.That(rows[i].RewardLabelEn, Does.StartWith("Reward:"));
                Assert.That(rows[i].BadgeLabelEn, Is.Not.Empty);
                Assert.That(rows[i].Progress01, Is.InRange(0f, 1f));
            }

            MilestoneEvaluator.EnsureProgressEntries(state, catalog);
            state.Milestones[0].IsCompleted = true;
            state.Milestones[0].CompletedNight = 2;
            state.Milestones[0].CurrentValue = 500f;
            rows = MilestoneDefinitions.BuildCityMilestones(state, catalog, 3);
            Assert.That(rows.Count, Is.EqualTo(3));
            Assert.That(rows[0].Id, Is.EqualTo(MilestoneDefinitions.IdCash500));
            Assert.That(rows[0].IsCompleted, Is.True);
            Assert.That(rows[0].Progress01, Is.EqualTo(1f));
            Assert.That(rows[1].Id, Is.EqualTo(MilestoneDefinitions.IdStreetCheats3));
            Assert.That(rows[1].IsCompleted, Is.False);
        }

        [Test]
        public void Leaderboard_ReadOnly_RanksByVenueValueAndKeepsWeeklyIncome()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 10000);
            state.WeeklyPlayerIncome = 420;
            state.Resources.Reputation = 40f;
            state.Rivals = new List<RivalState>
            {
                new RivalState { RivalId = "golden_palace", DisplayName = "Golden Palace", VenueValue = 15000, WeeklyRevenue = 900, Reputation = 80f },
                new RivalState { RivalId = "velvet_club", DisplayName = "Velvet Club", VenueValue = 6000, WeeklyRevenue = 350, Reputation = 50f }
            };

            IReadOnlyList<RivalLeaderboardRow> rows = RivalLeaderboard.Build(state, catalog, 5);
            Assert.That(rows.Count, Is.EqualTo(3));
            Assert.That(rows[0].Rank, Is.EqualTo(1));
            Assert.That(rows[0].Name, Is.EqualTo("Golden Palace"));
            Assert.That(rows[0].WeeklyValue, Is.EqualTo(900));
            Assert.That(rows[1].Rank, Is.EqualTo(2));
            Assert.That(rows[1].Name, Is.EqualTo("Velvet Club"));
            Assert.That(rows[2].IsPlayer, Is.True);
            Assert.That(rows[2].WeeklyValue, Is.EqualTo(420));
            Assert.That(state.WeeklyPlayerIncome, Is.EqualTo(420));
            Assert.That(state.Rivals.Count, Is.EqualTo(2));

            IReadOnlyList<RivalLeaderboardRow> fromManager = RivalManager.BuildLeaderboard(state, catalog, 5);
            Assert.That(fromManager.Count, Is.EqualTo(rows.Count));
            Assert.That(fromManager[0].Name, Is.EqualTo("Golden Palace"));
        }

        [Test]
        public void Leaderboard_UsesLatestSnapshotWhenPresent_AndRespectsMaxRows()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStreetState(1000, true);
            WeeklyRankSnapshotState snapshot = new WeeklyRankSnapshotState();
            snapshot.NightNumber = 7;
            snapshot.Entries.Add(new RankEntryState { Rank = 2, Name = "Player", IsPlayer = true, Value = 5000, WeeklyIncome = 700, Reputation = 40f });
            snapshot.Entries.Add(new RankEntryState { Rank = 1, Name = "Golden Palace", Value = 15000, WeeklyIncome = 1200, Reputation = 80f });
            state.LatestRankSnapshot = snapshot;

            IReadOnlyList<RivalLeaderboardRow> rows = RivalLeaderboard.Build(state, catalog, 1);
            Assert.That(rows.Count, Is.EqualTo(1));
            Assert.That(rows[0].Rank, Is.EqualTo(1));
            Assert.That(rows[0].Name, Is.EqualTo("Golden Palace"));
            Assert.That(rows[0].WeeklyValue, Is.EqualTo(1200));

            IReadOnlyList<RivalLeaderboardRow> all = RivalLeaderboard.Build(state, catalog, 5);
            Assert.That(all.Count, Is.EqualTo(2));
            Assert.That(all[0].Rank, Is.EqualTo(1));
            Assert.That(all[1].Rank, Is.EqualTo(2));
            Assert.That(all[1].IsPlayer, Is.True);
            Assert.That(all[1].WeeklyValue, Is.EqualTo(700));
        }

        [Test]
        public void RightColumnCardTitlesSitInSafeArea_AndCardsFitColumn()
        {
            // HCI18-R4/08_citymap: 9-slice iç altın çizgi ~26..29 px'te biter; başlık ve
            // ikon güvenli üst paydan (>=32) başlar, kartın üst kenarına binmez.
            Assert.GreaterOrEqual(CityMapPanel.CardSafeTop, 32f);
            Assert.GreaterOrEqual(CityMapPanel.CardTitleTop, CityMapPanel.CardSafeTop);
            Assert.GreaterOrEqual(CityMapPanel.CardTitleTop, 29f + 3f, "başlık altın çizginin altında");
            Assert.LessOrEqual(CityMapPanel.CardTitleTop + CityMapPanel.CardTitleHeight,
                CityMapPanel.LeaderboardRowTop, "başlık ilk sıraya binmez");
            Assert.LessOrEqual(CityMapPanel.CardTitleTop + CityMapPanel.CardTitleHeight,
                CityMapPanel.MilestoneRowTop, "milestone başlığı ilk satıra binmez");
            Assert.GreaterOrEqual(CityMapPanel.CardIconTop, CityMapPanel.CardSafeTop);
            Assert.LessOrEqual(CityMapPanel.CardIconTop + CityMapPanel.CardIconSize,
                CityMapPanel.LeaderboardRowTop);
            Assert.GreaterOrEqual(CityMapPanel.LeaderboardRowTop, CityMapPanel.CardSafeTop);
            Assert.LessOrEqual(
                CityMapPanel.LeaderboardRowTop + 4f * CityMapPanel.LeaderboardRowPitch + CityMapPanel.LeaderboardRowHeight,
                CityMapPanel.LeaderboardFooterTop, "5 satır alt yazıya binmez");
            Assert.LessOrEqual(CityMapPanel.LeaderboardFooterTop + CityMapPanel.LeaderboardFooterHeight,
                CityMapPanel.LeaderboardHeight, "alt yazı kart içinde kalır");
            float milestonesTop = CityMapPanel.RightColumnTop + CityMapPanel.LeaderboardHeight
                + CityMapPanel.LeaderboardCardGap;
            Assert.AreEqual(CityMapPanel.RightColumnBottom, milestonesTop + CityMapPanel.MilestonesHeight, 0.01f,
                "sağ sütun kartları aksiyon çubuğunun üstünde biter");
            Assert.GreaterOrEqual(CityMapPanel.MilestoneRowTop, CityMapPanel.CardSafeTop);
            float milestoneLastRowBottom = CityMapPanel.MilestoneRowTop
                + 2f * CityMapPanel.MilestoneRowPitch + CityMapPanel.MilestoneRowHeight;
            Assert.LessOrEqual(milestoneLastRowBottom, CityMapPanel.MilestonesHeight,
                "3 milestone satırı kart içinde kalır");
            Assert.LessOrEqual(CityMapPanel.MilestonesHeight - milestoneLastRowBottom, 16f,
                "alt satır kart alt kenarına dengeli payla oturur");
        }
    }
}
