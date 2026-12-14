using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    public class EventsSelectorTests
    {
        private readonly Wp6FakeContentCatalog _catalog = new Wp6FakeContentCatalog();

        private EventsSelector Wave2Enabled()
        {
            EventsSelector selector = new EventsSelector();
            selector.DecisionEventsEnabled = true;
            selector.CurrentWave = 2;
            return selector;
        }

        [Test]
        public void KararFeatureKali_KapaliykenSecimYok()
        {
            EventsSelector selector = new EventsSelector();
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                state, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(1), null);
            Assert.IsNull(picked);
            Assert.AreEqual(0, selector.RollDecisionEvents(
                state, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(1), null).Count);
        }

        [Test]
        public void KararDalgaKapisi_Dalga1deHavuzaGiremez()
        {
            EventsSelector selector = new EventsSelector();
            selector.DecisionEventsEnabled = true;
            selector.CurrentWave = 1;
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                state, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(7), null);
            Assert.IsNull(picked);
        }

        [Test]
        public void KararSecimi_AcikkenVeDalga2deGecerli()
        {
            EventsSelector selector = Wave2Enabled();
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                state, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(42), null);
            Assert.IsNotNull(picked);
            Assert.AreEqual(EventKind.Decision, picked.Kind);
            Assert.Greater(picked.Weight, 0f);
            Assert.AreEqual(5, EventsSelector.GetLastShownNight(state, picked.Id), "secim cooldownu isaretlenir");
        }

        [Test]
        public void KararSecimiDeterminizmi_AyniSeedAyniDizi()
        {
            List<string> first = RunDecisionSequence(777);
            List<string> second = RunDecisionSequence(777);
            Assert.AreEqual(first, second);
            Assert.AreEqual(12, first.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(first[i]));
            }
        }

        private List<string> RunDecisionSequence(int seed)
        {
            EventsSelector selector = Wave2Enabled();
            SeededTestRandom rng = new SeededTestRandom(seed);
            List<string> result = new List<string>();
            for (int i = 0; i < 12; i++)
            {
                GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
                ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                    state, EventsTestHelpers.LoadDefinitions(), _catalog, rng, null);
                result.Add(picked == null ? "" : picked.Id);
            }
            return result;
        }

        [Test]
        public void Cooldown_PenceresiKilitlenir()
        {
            EventsSelector selector = Wave2Enabled();
            ExtendedEventDefinitionData hasan = EventsTestHelpers.FindDefinition("decision_hasan_amca_again");
            Assert.AreEqual(4, hasan.CooldownNights);

            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsSelector.MarkEventShown(state, hasan.Id);

            Assert.IsFalse(selector.CanTrigger(hasan, state, _catalog), "ayni gece");
            state.NightNumber = 8;
            Assert.IsFalse(selector.CanTrigger(hasan, state, _catalog), "fark 3 < 4");
            state.NightNumber = 9;
            Assert.IsTrue(selector.CanTrigger(hasan, state, _catalog), "fark 4: doldu");
        }

        [Test]
        public void AlreadyShown_HavuzdanDusurulur()
        {
            EventsSelector selector = Wave2Enabled();
            ExtendedEventDefinitionData hasan = EventsTestHelpers.FindDefinition("decision_hasan_amca_again");
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                state, new List<ExtendedEventDefinitionData> { hasan }, _catalog,
                new SeededTestRandom(3), new List<string> { hasan.Id });
            Assert.IsNull(picked);
        }

        [Test]
        public void WeightSifir_RastgeleHavuzaGiremezAmaKosuluTutar()
        {
            EventsSelector selector = Wave2Enabled();
            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            Assert.AreEqual(0f, raid.Weight);

            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Heat = 100f;
            Assert.IsTrue(selector.CanTrigger(raid, state, _catalog));
            ExtendedEventDefinitionData picked = selector.SelectDecisionEvent(
                state, new List<ExtendedEventDefinitionData> { raid }, _catalog, new SeededTestRandom(9), null);
            Assert.IsNull(picked);
        }

        [Test]
        public void RollDecision_GeceBasina0IkiVeBenzersiz()
        {
            EventsSelector selector = Wave2Enabled();
            for (int seed = 0; seed < 40; seed++)
            {
                GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
                IReadOnlyList<ExtendedEventDefinitionData> picks = selector.RollDecisionEvents(
                    state, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(seed), null);
                Assert.LessOrEqual(picks.Count, 2);
                HashSet<string> seen = new HashSet<string>();
                for (int i = 0; i < picks.Count; i++)
                {
                    Assert.IsTrue(seen.Add(picks[i].Id));
                    Assert.AreEqual(EventKind.Decision, picks[i].Kind);
                }
            }
        }

        [Test]
        public void AnlikZar_SifirIhtimalVeBireBir()
        {
            EventsSelector selector = new EventsSelector();
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 30);

            selector.InstantRollChance = 0f;
            Assert.AreEqual(0, selector.RollInstantEvents(state, null, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(5), null).Count);

            selector.InstantRollChance = 1f;
            IReadOnlyList<ExtendedEventDefinitionData> picks = selector.RollInstantEvents(
                state, null, EventsTestHelpers.LoadDefinitions(), _catalog, new SeededTestRandom(5), null);
            Assert.AreEqual(1, picks.Count);
            Assert.AreEqual(EventKind.Instant, picks[0].Kind);
            Assert.AreNotEqual("instant_vip_arrived", picks[0].Id, "2. basamak kosullu havuza giremez (tier 1)");
        }

        [Test]
        public void AnlikZarDeterminizmi_AyniSeedAyniDizi()
        {
            List<string> first = RunInstantSequence(2024);
            List<string> second = RunInstantSequence(2024);
            Assert.AreEqual(first, second);
        }

        private List<string> RunInstantSequence(int seed)
        {
            EventsSelector selector = new EventsSelector();
            selector.InstantRollChance = 1f;
            SeededTestRandom rng = new SeededTestRandom(seed);
            List<string> result = new List<string>();
            for (int i = 0; i < 10; i++)
            {
                GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
                EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 30);
                IReadOnlyList<ExtendedEventDefinitionData> picks = selector.RollInstantEvents(
                    state, null, EventsTestHelpers.LoadDefinitions(), _catalog, rng, null);
                result.Add(picks.Count == 0 ? "" : picks[0].Id);
            }
            return result;
        }

        [Test]
        public void AktifOrnekAyniOlayiTekrarSecmez()
        {
            ExtendedEventDefinitionData fight = EventsTestHelpers.MakeSyntheticDefinition("synthetic_fight", EventKind.Instant, 10f, 1, 0);
            EventsSelector selector = new EventsSelector();
            selector.InstantRollChance = 1f;

            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            IReadOnlyList<ExtendedEventDefinitionData> first = selector.RollInstantEvents(
                state, null, new List<ExtendedEventDefinitionData> { fight }, _catalog, new SeededTestRandom(11), null);
            Assert.AreEqual(1, first.Count);

            EventsLifecycle.CreateInstance(fight, state, 0, "", "", "");
            IReadOnlyList<ExtendedEventDefinitionData> second = selector.RollInstantEvents(
                state, null, new List<ExtendedEventDefinitionData> { fight }, _catalog, new SeededTestRandom(12), null);
            Assert.AreEqual(0, second.Count);
        }

        [Test]
        public void SozlesmeYolu_RegistryIleCalisir()
        {
            List<ExtendedEventDefinitionData> definitions = EventsTestHelpers.LoadDefinitions();
            EventsSelector selector = new EventsSelector(definitions);
            selector.DecisionEventsEnabled = true;
            selector.CurrentWave = 2;

            Wp6FakeContentCatalog catalog = new Wp6FakeContentCatalog();
            foreach (ExtendedEventDefinitionData definition in definitions)
            {
                catalog.EventList.Add(EventsDefinitionMapper.ToContractData(definition));
            }

            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventDefinitionData picked = selector.SelectDecisionEvent(state, catalog, new SeededTestRandom(21), null);
            Assert.IsNotNull(picked);
            Assert.AreEqual(EventKind.Decision, picked.Kind);
        }
    }
}
