using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;
using HouseEdge.Tests.WP2;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP8
{
    public class NightFlowTests
    {
        private Wp8FakeCatalog _catalog;
        private FakeNightSimulator _simulator;
        private int _autosaves;

        [SetUp]
        public void SetUp()
        {
            _catalog = new Wp8FakeCatalog();
            _simulator = new FakeNightSimulator();
            _autosaves = 0;
        }

        private NightFlow MakeFlow(GameState state, NightFlowSettings settings = null)
        {
            var flow = new NightFlow(settings ?? NightFlowSettings.FromBalance(_catalog.Balance));
            flow.Configure(state, _catalog, _simulator, delegate { return new StubRandom(); });
            flow.AutosaveRequested += delegate { _autosaves++; };
            return flow;
        }

        private static GameState VenueState(int nightNumber, int nightsPlayed)
        {
            var state = new GameState();
            state.CurrentMode = NightMode.Venue;
            state.NightNumber = nightNumber;
            state.TotalNights = 60;
            state.CurrentPhase = NightPhase.Plan;
            state.Career.NightsPlayed = nightsPlayed;
            state.Resources.Cash = 1000;
            // D-29: gece yalniz aktif mekanla acilir (mekan oncesi durum gece acmaz).
            var venue = new VenueInstanceState { InstanceId = "v_test", Status = VenueStatus.Active, Tier = VenueTier.Tier1 };
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = venue.InstanceId;
            return state;
        }

        [Test]
        public void PreVenueState_CannotOpenNight()
        {
            var state = new GameState();
            state.CurrentPhase = NightPhase.Plan;
            NightFlow flow = MakeFlow(state);
            Assert.IsFalse(flow.TryOpenNight(out string reason));
            Assert.AreEqual("no_active_venue", reason);
            Assert.AreEqual(NightPhase.Plan, state.CurrentPhase);
        }

        [Test]
        public void VenueNight_PlanToReportToNextPlan_AutosavesOnceAndAdvancesNight()
        {
            GameState state = VenueState(3, 2);
            NightFlow flow = MakeFlow(state);
            NightReport captured = null;
            flow.NightCompleted += delegate (NightReport r) { captured = r; };

            Assert.IsTrue(flow.TryOpenNight(out string reason), reason);
            Assert.AreEqual(NightPhase.Open, state.CurrentPhase);

            flow.Tick(59f);
            Assert.IsNull(captured, "Gece 60 saniyeden önce bitmemeli.");
            flow.Tick(1f);

            Assert.IsNotNull(captured);
            Assert.AreEqual(42, captured.NetProfit);
            Assert.AreEqual(40, captured.Expenses.Total);
            Assert.AreEqual(NightPhase.Plan, state.CurrentPhase);
            Assert.AreEqual(4, state.NightNumber);
            Assert.AreEqual(3, state.Career.NightsPlayed);
            Assert.AreEqual(1042, state.Resources.Cash);
            Assert.AreEqual(1, _autosaves);
            Assert.AreEqual(NightFlowOutcome.ContinueNextNight, flow.Outcome);
        }

        // BUG-06 tam dongu (gercek NightSimulator ile): Plan -> Open (dis
        // duraklatma kalici takilmamali) -> 3x ile gercek-zaman dilimleri ->
        // Report (bes gider kalemi) -> Plan + sonraki gece + autosave; ikinci
        // gece de ayni akistan ayni sekilde kapanmali.
        [Test]
        public void VenueNight_RealSimulator_FullCycle_ReportNextNightAndAutosave()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(12345);
            state.CurrentPhase = NightPhase.Plan;
            int startingNight = state.NightNumber;
            int startingCash = state.Resources.Cash;

            NightFlow flow = new NightFlow(NightFlowSettings.FromBalance(catalog.Balance));
            flow.Configure(state, catalog, new NightSimulator(),
                delegate { return new SystemRandomSource(999); });
            NightReport captured = null;
            int autosaves = 0;
            var transitions = new List<string>();
            flow.NightCompleted += delegate (NightReport r) { captured = r; };
            flow.AutosaveRequested += delegate { autosaves++; };
            flow.PhaseChanged += delegate (NightPhase from, NightPhase to)
            {
                transitions.Add(from + "->" + to);
            };

            Assert.IsTrue(flow.TryOpenNight(out string reason), reason);
            Assert.AreEqual(NightPhase.Open, state.CurrentPhase);

            flow.SetExternalPause(true);
            flow.Tick(120f);
            Assert.IsNull(captured, "Dis duraklatmada gece raporu uretmemeli.");
            Assert.AreEqual(0, flow.Sim.SliceIndex);
            flow.SetExternalPause(false);

            flow.SetSpeedKey(3);
            flow.Tick(10f); // 3x ile 30 oyun saniyesi = 2 dilim
            Assert.IsNull(captured, "Gece 60 oyun saniyesinden once bitmemeli.");
            Assert.AreEqual(2, flow.Sim.SliceIndex);

            flow.Tick(10f);
            Assert.IsNotNull(captured, "60 oyun saniyesinde rapor uretilmeli.");
            Assert.AreEqual(startingNight, captured.NightNumber);
            Assert.IsNotNull(captured.Expenses);
            Assert.AreEqual(20, captured.Expenses.Rent, "Tier1 Harbor kirasi $20 olmali.");
            Assert.Greater(captured.Expenses.Wages, 0, "Iki krupiyenin maasi giderde olmali.");
            Assert.AreEqual(captured.CashAfter, state.Resources.Cash);
            Assert.AreNotEqual(startingCash, state.Resources.Cash);

            string body = NightReportPanel.FormatVenueReport(captured);
            StringAssert.Contains("Rent:", body);
            StringAssert.Contains("Wages:", body);
            StringAssert.Contains("Electricity:", body);
            StringAssert.Contains("Maintenance:", body);
            StringAssert.Contains("Agreements:", body);

            Assert.AreEqual(NightPhase.Plan, state.CurrentPhase);
            Assert.AreEqual(startingNight + 1, state.NightNumber);
            Assert.AreEqual(1, autosaves);
            Assert.AreEqual(NightFlowOutcome.ContinueNextNight, flow.Outcome);
            CollectionAssert.Contains(transitions, "Open->Report");
            CollectionAssert.Contains(transitions, "Report->Plan");

            // Sonraki gece ayni akistan acilip kapanmali (hiz korunur).
            captured = null;
            Assert.IsTrue(flow.TryOpenNight(out reason), reason);
            flow.Tick(20f); // 3x ile 60 oyun saniyesi
            Assert.IsNotNull(captured, "Ikinci gece de organik tamamlanmali.");
            Assert.AreEqual(startingNight + 1, captured.NightNumber);
            Assert.AreEqual(startingNight + 2, state.NightNumber);
            Assert.AreEqual(NightPhase.Plan, state.CurrentPhase);
            Assert.AreEqual(2, autosaves);
        }

        [Test]
        public void PauseAndSpeedKeys_SpaceToggles_AndDigitsSetMultiplier()
        {
            GameState state = VenueState(1, 0);
            NightFlow flow = MakeFlow(state);
            Assert.IsTrue(flow.TryOpenNight(out _));

            flow.SetSpeedKey(2);
            flow.Tick(7.5f);
            Assert.AreEqual(1, flow.Sim.SliceIndex, "2x hızda 7.5 sn bir dilimi bitirmeli.");

            flow.TogglePause();
            Assert.IsTrue(flow.IsPaused);
            flow.Tick(100f);
            Assert.AreEqual(1, flow.Sim.SliceIndex, "Duraklatmada dilim ilerlememeli.");

            flow.TogglePause();
            Assert.IsFalse(flow.IsPaused);
            Assert.AreEqual(NightSpeed.Double, flow.Speed, "Space devamı önceki hızı korumalı.");

            flow.SetSpeedKey(3);
            Assert.AreEqual(3f, NightFlow.GetSpeedMultiplier(flow.Speed));
            flow.SetSpeedKey(1);
            Assert.AreEqual(NightSpeed.Normal, flow.Speed);
        }

        [Test]
        public void DecisionEvent_FlagOffNeverOpens_AndFlagOnPausesFlows()
        {
            // Dalga 2a: varsayılan açık; kapı testi bayrağı açıkça kapatır.
            GameState offState = VenueState(1, 0);
            NightFlow offFlow = MakeFlow(offState,
                new NightFlowSettings { SliceSeconds = 15f, DecisionEventsEnabled = false });
            Assert.IsTrue(offFlow.TryOpenNight(out _));
            Assert.IsFalse(offFlow.TryEnterDecisionEvent());
            Assert.AreEqual(NightPhase.Open, offState.CurrentPhase);

            var settings = new NightFlowSettings { SliceSeconds = 15f, DecisionEventsEnabled = true };
            GameState onState = VenueState(1, 0);
            NightFlow onFlow = MakeFlow(onState, settings);
            Assert.IsTrue(onFlow.TryOpenNight(out _));
            Assert.IsTrue(onFlow.TryEnterDecisionEvent());
            Assert.AreEqual(NightPhase.DecisionEvent, onState.CurrentPhase);

            onFlow.Tick(60f);
            Assert.AreEqual(0, onFlow.Sim.SliceIndex, "Karar kartı açıkken gece akmamalı.");

            Assert.IsTrue(onFlow.ExitDecisionEvent());
            Assert.AreEqual(NightPhase.Open, onState.CurrentPhase);
        }

        [Test]
        public void SixtiethNight_CompletesCareer_AndSummaryShouldShow()
        {
            GameState state = VenueState(60, 59);
            NightFlow flow = MakeFlow(state);
            Assert.IsTrue(flow.TryOpenNight(out _));
            flow.Tick(60f);

            Assert.AreEqual(NightFlowOutcome.CareerComplete, flow.Outcome);
            Assert.AreEqual(61, state.NightNumber);
            Assert.IsTrue(GameEndChecker.IsCareerTimeComplete(state));
            Assert.IsTrue(GameEndChecker.ShouldShowCareerSummary(state));
        }

        [Test]
        public void Foreclosure_EndsGameWithoutAdvancingNight()
        {
            GameState state = VenueState(5, 4);
            NightFlow flow = MakeFlow(state);
            _simulator.ForceForeclosure = true;
            Assert.IsTrue(flow.TryOpenNight(out _));
            flow.Tick(60f);

            Assert.AreEqual(NightFlowOutcome.GameOver, flow.Outcome);
            Assert.IsTrue(state.IsGameOver);
            Assert.AreEqual(GameEndReason.Foreclosed, state.EndReason);
            Assert.AreEqual(5, state.NightNumber, "Kaybette gece ilerlememeli.");
            Assert.IsTrue(GameEndChecker.ShouldShowCareerSummary(state));
        }

        [Test]
        public void SixSlices_IsNinetySeconds_NotSixty()
        {
            _catalog.Balance.NightSliceCount = 6;
            GameState state = VenueState(1, 0);
            NightFlow flow = MakeFlow(state);
            NightReport captured = null;
            flow.NightCompleted += delegate (NightReport r) { captured = r; };

            Assert.IsTrue(flow.TryOpenNight(out _));
            Assert.AreEqual(90f, flow.RemainingOpenSeconds);
            flow.Tick(89f);
            Assert.IsNull(captured);
            flow.Tick(1f);
            Assert.IsNotNull(captured);
        }

        [Test]
        public void HudFormatting_CashNightAndReportExpensesAreSeparateLines()
        {
            Assert.AreEqual("$0", HudTextFormatter.FormatCash(0));
            Assert.AreEqual("$1,234,567", HudTextFormatter.FormatCash(1234567));
            Assert.AreEqual("-$250", HudTextFormatter.FormatCash(-250));
            Assert.AreEqual("+$42", HudTextFormatter.FormatSignedCash(42));
            Assert.AreEqual("Night 60 / 60", HudTextFormatter.FormatNight(60, 60));
            Assert.AreEqual("Night 61", HudTextFormatter.FormatNight(61, 60));

            var report = new NightReport();
            report.Expenses.Rent = 10;
            report.Expenses.Wages = 20;
            report.Expenses.Electricity = 5;
            report.Expenses.Maintenance = 3;
            report.Expenses.Agreements = 2;
            string text = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Rent: -$10", text);
            StringAssert.Contains("Wages: -$20", text);
            StringAssert.Contains("Electricity: -$5", text);
            StringAssert.Contains("Maintenance: -$3", text);
            StringAssert.Contains("Agreements: -$2", text);
        }

        private sealed class FakeSaveManager : ISaveManager
        {
            public int SaveNightEndCalls;
            public int LastSavedNightNumber;
            public NightPhase LastSavedPhase;

            public string AutosavePath { get { return "fake_autosave.json"; } }
            public bool HasAutosave() { return SaveNightEndCalls > 0; }

            public void SaveNightEnd(GameState state)
            {
                SaveNightEndCalls++;
                LastSavedNightNumber = state.NightNumber;
                LastSavedPhase = state.CurrentPhase;
            }

            public bool TryLoad(out GameState state) { state = null; return false; }
            public void DeleteAutosave() { }
        }

        // BUG-R2-02: konum etiketi aktif sahneden/mekandan gelir; mekan
        // yokken sahne adi (City Map) yazilir.
        [Test]
        public void HudLocation_UsesSceneAndActiveVenue()
        {
            Assert.AreEqual("City Map", HudTextFormatter.FormatLocation(null, "CityMap", NightMode.Venue));
            Assert.AreEqual("Venue", HudTextFormatter.FormatLocation(null, "Venue", NightMode.Venue));
            Assert.AreEqual("Venue", HudTextFormatter.FormatLocation(null, "", NightMode.Venue));

            var venue = new VenueInstanceState
            {
                Tier = VenueTier.Tier2,
                DisplayName = "The Velvet Ace",
                Neighborhood = Neighborhood.Market
            };
            Assert.AreEqual("Venue · Tier 2 · The Velvet Ace · Market",
                HudTextFormatter.FormatLocation(venue, "CityMap", NightMode.Venue));
        }
    }
}
