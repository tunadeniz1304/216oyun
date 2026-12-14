using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    public class EventsLifecycleTests
    {
        private readonly Wp6FakeContentCatalog _catalog = new Wp6FakeContentCatalog();
        private readonly EventsEffectApplier _applier = new EventsEffectApplier();

        private ExtendedEventDefinitionData Def(string id)
        {
            return EventsTestHelpers.FindDefinition(id);
        }

        [Test]
        public void TirmanmaZinciri_SarhosKavgaMasaKavgasi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5, true, true);
            ExtendedEventDefinitionData drunken = Def("instant_drunken_customer");
            ExtendedEventDefinitionData fight = Def("instant_fight_starting");
            ExtendedEventDefinitionData tableFight = Def("decision_table_fight");

            EventInstanceState drunkInstance = EventsLifecycle.CreateInstance(drunken, state, 0, "", "", "");
            Assert.AreEqual(30f, drunkInstance.SecondsToEscalate);

            EventsTickResult early = EventsLifecycle.Tick(drunkInstance, drunken, fight, state, _applier, _catalog, 29f);
            Assert.AreEqual(EventsTickOutcome.None, early.Outcome);
            Assert.AreEqual(1, state.ActiveInstantEvents.Count);
            Assert.AreEqual(50f, state.Resources.TonightSatisfaction);

            EventsTickResult escalated = EventsLifecycle.Tick(drunkInstance, drunken, fight, state, _applier, _catalog, 1f);
            Assert.AreEqual(EventsTickOutcome.EscalatedToInstant, escalated.Outcome);
            Assert.IsTrue(drunkInstance.IsResolved);
            Assert.AreEqual(46f, state.Resources.TonightSatisfaction, "ihmal -4");
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "drunken_customer_active"));
            Assert.IsNotNull(escalated.SpawnedInstance);
            Assert.AreEqual(fight.Id, escalated.SpawnedInstance.EventDefinitionId);
            Assert.AreEqual(20f, escalated.SpawnedInstance.SecondsToEscalate);
            Assert.AreEqual(1, state.ActiveInstantEvents.Count, "yalniz kavga aktif");

            EventsTickResult decision = EventsLifecycle.Tick(
                escalated.SpawnedInstance, fight, tableFight, state, _applier, _catalog, 20f);
            Assert.AreEqual(EventsTickOutcome.EscalatedToDecision, decision.Outcome);
            Assert.AreEqual(8f, state.Resources.Heat);
            Assert.AreEqual(36f, state.Resources.TonightSatisfaction, "46-10");
            Assert.AreEqual(17f, state.Resources.Reputation, "20-3");
            Assert.AreEqual(45f, state.Resources.CustomerTrust, "50-5");
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "fight_escalated"));
            Assert.AreEqual("decision_table_fight", state.PendingDecisionEventId);
            Assert.AreEqual(0, state.ActiveInstantEvents.Count);

            EventsResolutionResult resolved = EventsLifecycle.ResolveChoiceById(
                tableFight, "choice_2", state, _applier, _catalog);
            Assert.IsTrue(resolved.Success, resolved.ReasonCode);
            Assert.IsFalse(string.IsNullOrEmpty(resolved.OutcomeTextEn));
            Assert.AreEqual(880, state.Resources.Cash);
            Assert.AreEqual(51f, state.Resources.CustomerTrust);
            Assert.AreEqual(40f, state.Resources.TonightSatisfaction);
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "fight_settled_quietly"));
        }

        [Test]
        public void ErkenAksiyonTirmanmayiEngeller()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData fight = Def("instant_fight_starting");
            EventInstanceState instance = EventsLifecycle.CreateInstance(fight, state, 0, "", "", "");

            EventsResolutionResult result = EventsLifecycle.ResolveAction(instance, fight, state, _applier, _catalog);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(53f, state.Resources.TonightSatisfaction);
            Assert.AreEqual(21f, state.Resources.Reputation);
            Assert.AreEqual(0, state.ActiveInstantEvents.Count);

            EventsTickResult tick = EventsLifecycle.Tick(instance, fight, Def("decision_table_fight"), state, _applier, _catalog, 60f);
            Assert.AreEqual(EventsTickOutcome.None, tick.Outcome);
            Assert.AreEqual("", state.PendingDecisionEventId);
        }

        [Test]
        public void OtoCozumTeknisyen()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddStaff(state, "t1", StaffRoleKind.Technician, "technician");
            ItemPlacementState slot = EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 20, isBroken: true);
            ExtendedEventDefinitionData breakdown = Def("instant_machine_breakdown");
            EventInstanceState instance = EventsLifecycle.CreateInstance(breakdown, state, 0, "p_slot", "", "");

            Assert.IsTrue(EventsLifecycle.TryAutoResolve(instance, breakdown, state, _applier, _catalog));
            Assert.AreEqual("technician", instance.AutoHandledBy);
            Assert.IsFalse(slot.IsBroken);
            Assert.AreEqual(80, slot.Durability);
            Assert.AreEqual(0, state.ActiveInstantEvents.Count);
            Assert.AreEqual(1000, state.Resources.Cash, "auto tamirde repairCost yok");
        }

        [Test]
        public void OtoCozumPersonelsizYapilmaz()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 20, isBroken: true);
            ExtendedEventDefinitionData breakdown = Def("instant_machine_breakdown");
            EventInstanceState instance = EventsLifecycle.CreateInstance(breakdown, state, 0, "p_slot", "", "");

            Assert.IsFalse(EventsLifecycle.TryAutoResolve(instance, breakdown, state, _applier, _catalog));
            Assert.AreEqual(1, state.ActiveInstantEvents.Count);
        }

        [Test]
        public void OtoCozumFedaiKavgayiAyirir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddStaff(state, "b1", StaffRoleKind.Security, "bouncer");
            ExtendedEventDefinitionData fight = Def("instant_fight_starting");
            EventInstanceState instance = EventsLifecycle.CreateInstance(fight, state, 0, "", "", "");

            Assert.IsTrue(EventsLifecycle.TryAutoResolve(instance, fight, state, _applier, _catalog));
            Assert.AreEqual("bouncer", instance.AutoHandledBy);
            Assert.AreEqual(52f, state.Resources.TonightSatisfaction);
        }

        [Test]
        public void GeceTirmanmasiRuletUcGece()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 2);
            EventsTestHelpers.AddPlacement(state, "p_r", "roulette_table", GameKind.Roulette, 20);
            ExtendedEventDefinitionData drifting = Def("instant_roulette_wheel_drifting");
            EventInstanceState instance = EventsLifecycle.CreateInstance(drifting, state, 0, "p_r", "", "");

            EventsLifecycle.ResolveIgnored(instance, drifting, state, _applier, _catalog);
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "roulette_drift_uncalibrated"));
            Assert.AreEqual(2, EventsKeyMaps.FindFlag(state, "event_escalation_since_instant_roulette_wheel_drifting").IntValue);

            state.NightNumber = 4;
            List<EventInstanceState> early = EventsLifecycle.CollectNightEscalations(state, EventsTestHelpers.LoadDefinitions(), _catalog);
            Assert.AreEqual(0, early.Count, "fark 2 < 3 gece");

            state.NightNumber = 5;
            List<EventInstanceState> spawned = EventsLifecycle.CollectNightEscalations(state, EventsTestHelpers.LoadDefinitions(), _catalog);
            Assert.AreEqual(1, spawned.Count);
            Assert.AreEqual("decision_roulette_wheel_skewed", state.PendingDecisionEventId);
            Assert.IsNull(EventsKeyMaps.FindFlag(state, "event_escalation_since_instant_roulette_wheel_drifting"));
        }

        [Test]
        public void JackpotOdenemezseKasaKartinaTirmanir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 100;
            EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 100);
            ExtendedEventDefinitionData jackpot = Def("instant_jackpot");
            EventInstanceState instance = EventsLifecycle.CreateInstance(jackpot, state, 0, "p_slot", "", "");

            EventsResolutionResult result = EventsLifecycle.ResolveAction(instance, jackpot, state, _applier, _catalog, 600, true);
            Assert.IsFalse(result.Success);
            Assert.IsTrue(result.ShouldEscalateImmediate);
            Assert.AreEqual("decision_jackpot_cannot_pay", result.EscalationTargetId);
            Assert.AreEqual(100, state.Resources.Cash, "odeme yapilmadi");

            EventsLifecycle.SpawnDecision(Def("decision_jackpot_cannot_pay"), state);
            Assert.AreEqual("decision_jackpot_cannot_pay", state.PendingDecisionEventId);
        }

        [Test]
        public void JackpotYeterliKasaylaOdenir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 1000;
            EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 100);
            ExtendedEventDefinitionData jackpot = Def("instant_jackpot");
            EventInstanceState instance = EventsLifecycle.CreateInstance(jackpot, state, 0, "p_slot", "", "");

            EventsResolutionResult result = EventsLifecycle.ResolveAction(instance, jackpot, state, _applier, _catalog, 600, true);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(400, state.Resources.Cash);
            Assert.IsFalse(result.ShouldEscalateImmediate);
        }

        [Test]
        public void SecimKosulsuzsaUygulanmaz()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 50;
            ExtendedEventDefinitionData raid = Def("decision_raid");

            EventsResolutionResult bribe = EventsLifecycle.ResolveChoiceById(raid, "choice_1", state, _applier, _catalog);
            Assert.IsFalse(bribe.Success);
            Assert.AreEqual("choice_requirement_unmet", bribe.ReasonCode);
            Assert.AreEqual(50, state.Resources.Cash);

            EventsResolutionResult lawyer = EventsLifecycle.ResolveChoiceById(raid, "choice_3", state, _applier, _catalog);
            Assert.IsTrue(lawyer.Success);
            Assert.AreEqual(-950, state.Resources.Cash);
            Assert.AreEqual(0f, state.Resources.Heat, "0-25 clamp 0");
        }

        [Test]
        public void BekleyenKararTekilUstuneYazilmaz()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsLifecycle.SpawnDecision(Def("decision_table_fight"), state);
            EventsLifecycle.SpawnDecision(Def("decision_cheater_caught"), state);
            Assert.AreEqual("decision_table_fight", state.PendingDecisionEventId);
        }

        [Test]
        public void InstanceIdleriDeterministikVeBenzersiz()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData fight = Def("instant_fight_starting");
            EventInstanceState first = EventsLifecycle.CreateInstance(fight, state, 0, "", "", "");
            EventInstanceState second = EventsLifecycle.CreateInstance(fight, state, 0, "", "", "");
            Assert.AreEqual("instant_fight_starting_5_1", first.InstanceId);
            Assert.AreEqual("instant_fight_starting_5_2", second.InstanceId);
            Assert.AreEqual(5, first.SpawnedNight);
            Assert.AreEqual(IncidentKind.FightStarting, first.Incident);
        }
    }
}
