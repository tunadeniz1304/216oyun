using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    public class EventsConditionTests
    {
        private readonly Wp6FakeContentCatalog _catalog = new Wp6FakeContentCatalog();

        private bool Can(string eventId, GameState state)
        {
            return EventsConditionEvaluator.CanTrigger(EventsTestHelpers.FindDefinition(eventId), state, _catalog, null, null);
        }

        private bool Can(string eventId, GameState state, NightSimulationState sim, EventConditionContext context)
        {
            return EventsConditionEvaluator.CanTrigger(EventsTestHelpers.FindDefinition(eventId), state, _catalog, sim, context);
        }

        [Test]
        public void Vip_BasamakVeItibarEsigi()
        {
            GameState tier1 = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            tier1.Resources.Reputation = 60f;
            Assert.IsFalse(Can("instant_vip_arrived", tier1));

            GameState tier2 = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            tier2.Resources.Reputation = 49f;
            Assert.IsFalse(Can("instant_vip_arrived", tier2));

            tier2.Resources.Reputation = 50f;
            Assert.IsTrue(Can("instant_vip_arrived", tier2));
        }

        [Test]
        public void Soygun_NakitEsigi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 999;
            Assert.IsFalse(Can("instant_robbery_attempt", state));
            state.Resources.Cash = 1000;
            Assert.IsTrue(Can("instant_robbery_attempt", state));
        }

        [Test]
        public void KaraNecmi_SokakVeGeceAraligi()
        {
            GameState street = EventsTestHelpers.CreateState(VenueTier.Street, 10, false, false);
            Assert.IsTrue(Can("decision_kara_necmis_lesson", street));

            street.NightNumber = 11;
            Assert.IsFalse(Can("decision_kara_necmis_lesson", street));

            GameState venue = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.IsFalse(Can("decision_kara_necmis_lesson", venue));
        }

        [Test]
        public void MasaKavgasi_BayrakSarti()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.IsFalse(Can("decision_table_fight", state));
            EventsKeyMaps.SetFlag(state, "fight_escalated", true, 1);
            Assert.IsTrue(Can("decision_table_fight", state));
        }

        [Test]
        public void KaymisRulet_EsyaBayrakBasamakBirlikte()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            EventsKeyMaps.SetFlag(state, "roulette_drift_uncalibrated", true, 1);
            Assert.IsFalse(Can("decision_roulette_wheel_skewed", state), "rulet masasi yok");

            EventsTestHelpers.AddPlacement(state, "p_roulette", "roulette_table", GameKind.Roulette, 90);
            Assert.IsTrue(Can("decision_roulette_wheel_skewed", state));

            GameState tier1 = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsKeyMaps.SetFlag(tier1, "roulette_drift_uncalibrated", true, 1);
            EventsTestHelpers.AddPlacement(tier1, "p_roulette", "roulette_table", GameKind.Roulette, 90);
            Assert.IsFalse(Can("decision_roulette_wheel_skewed", tier1), "karar olayinda 2+ basamak");
        }

        [Test]
        public void HileciSuphesi_AnyOfKameraVeyaFedai()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.IsFalse(Can("instant_cheater_suspected", state));

            EventsTestHelpers.AddPlacement(state, "p_cam", "security_camera", GameKind.None, 100);
            Assert.IsTrue(Can("instant_cheater_suspected", state));

            GameState withBouncer = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddStaff(withBouncer, "s_bouncer", StaffRoleKind.Security, "bouncer");
            Assert.IsTrue(Can("instant_cheater_suspected", withBouncer));
        }

        [Test]
        public void SivilPolis_AnyOfKapiciVeyaSokakZekasi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            state.Player.Attributes.StreetSmarts = 2;
            Assert.IsFalse(Can("instant_plainclothes_officer_spotted", state));

            state.Player.Attributes.StreetSmarts = 3;
            Assert.IsTrue(Can("instant_plainclothes_officer_spotted", state));

            GameState withDoorman = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            EventsTestHelpers.AddStaff(withDoorman, "s_door", StaffRoleKind.Doorman, "door_attendant");
            Assert.IsTrue(Can("instant_plainclothes_officer_spotted", withDoorman));

            GameState notOnDuty = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            EventsTestHelpers.AddStaff(notOnDuty, "s_door", StaffRoleKind.Doorman, "door_attendant", onLeave: true);
            Assert.IsFalse(Can("instant_plainclothes_officer_spotted", notOnDuty), "izinli kapici sayilmaz");
        }

        [Test]
        public void Kirlilik_TemizlikciYoksa()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.IsTrue(Can("instant_mess_on_the_floor", state));

            EventsTestHelpers.AddStaff(state, "s_clean", StaffRoleKind.Cleaner, "cleaner");
            Assert.IsFalse(Can("instant_mess_on_the_floor", state));
        }

        [Test]
        public void Kuyruk_KapasiteDoluluguBaglami()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            NightSimulationState sim = EventsTestHelpers.MakeSim(0, 0);
            EventConditionContext empty = new EventConditionContext();
            empty.HasIsCapacityFull = true;
            empty.IsCapacityFull = false;
            Assert.IsFalse(Can("instant_queue_at_the_door", state, sim, empty));

            EventConditionContext full = new EventConditionContext();
            full.HasIsCapacityFull = true;
            full.IsCapacityFull = true;
            Assert.IsTrue(Can("instant_queue_at_the_door", state, sim, full));
        }

        [Test]
        public void Sarhos_BarVeYuksekAlkol()
        {
            GameState noBar = EventsTestHelpers.CreateState(VenueTier.Tier1, 5, true, false);
            EventConditionContext ctx = new EventConditionContext();
            ctx.HasHighAlcoholSalesFlag = true;
            ctx.HighAlcoholSales = true;
            Assert.IsFalse(Can("instant_drunken_customer", noBar, EventsTestHelpers.MakeSim(0, 100), ctx));

            GameState bar = EventsTestHelpers.CreateState(VenueTier.Tier1, 5, true, true);
            EventConditionContext sober = new EventConditionContext();
            sober.HasHighAlcoholSalesFlag = true;
            sober.HighAlcoholSales = false;
            Assert.IsFalse(Can("instant_drunken_customer", bar, EventsTestHelpers.MakeSim(0, 0), sober));
            Assert.IsTrue(Can("instant_drunken_customer", bar, EventsTestHelpers.MakeSim(0, 100), null), "sim geliri turetilir");
            Assert.IsTrue(Can("instant_drunken_customer", bar, EventsTestHelpers.MakeSim(0, 0), ctx));
        }

        [Test]
        public void Ariza_DayaniklilikEsici()
        {
            GameState none = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.IsFalse(Can("instant_machine_breakdown", none));

            GameState fresh = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddPlacement(fresh, "p_slot", "slot_machine", GameKind.Slot, 50);
            Assert.IsFalse(Can("instant_machine_breakdown", fresh));

            GameState worn = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddPlacement(worn, "p_slot", "slot_machine", GameKind.Slot, 30);
            Assert.IsTrue(Can("instant_machine_breakdown", worn));
        }

        [Test]
        public void BaskinSoylentisi_IsiEsigi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            state.Resources.Heat = 59f;
            Assert.IsFalse(Can("decision_raid_rumor", state));
            state.Resources.Heat = 60f;
            Assert.IsTrue(Can("decision_raid_rumor", state));
        }

        [Test]
        public void Tefeci_BorcVeBayrak()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsKeyMaps.SetFlag(state, "debt_overdue", true, 1);
            Assert.IsFalse(Can("decision_loan_shark_collectors_at_door", state), "aktif borc yok");

            DebtState debt = new DebtState();
            debt.Status = DebtStatus.Active;
            debt.RemainingPrincipal = 600;
            state.Debts.Add(debt);
            Assert.IsTrue(Can("decision_loan_shark_collectors_at_door", state));

            debt.Status = DebtStatus.PaidOff;
            debt.RemainingPrincipal = 0;
            Assert.IsFalse(Can("decision_loan_shark_collectors_at_door", state));
        }

        [Test]
        public void SecimKosullari_KarizmaVeNakit()
        {
            ExtendedEventDefinitionData landlord = EventsTestHelpers.FindDefinition("decision_landlord_wants_rent_hike");
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            state.Player.Attributes.Charisma = 1;
            Assert.IsFalse(EventsConditionEvaluator.CanUseChoice(landlord.Choices[1], state, _catalog));
            state.Player.Attributes.Charisma = 2;
            Assert.IsTrue(EventsConditionEvaluator.CanUseChoice(landlord.Choices[1], state, _catalog));

            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            GameState poor = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            poor.Resources.Cash = 99;
            Assert.IsFalse(EventsConditionEvaluator.CanUseChoice(raid.Choices[0], poor, _catalog));
            poor.Resources.Cash = 100;
            Assert.IsTrue(EventsConditionEvaluator.CanUseChoice(raid.Choices[0], poor, _catalog));
            Assert.IsFalse(EventsConditionEvaluator.CanUseChoice(raid.Choices[1], poor, _catalog), "gizli giris odasi yok");
        }

        [Test]
        public void YasakBayrakVeAralikSentetik()
        {
            ExtendedEventDefinitionData definition = EventsTestHelpers.MakeSyntheticDefinition("synthetic_probe", EventKind.Decision, 1f, 1, 0);
            definition.Condition.HasTrustMax = true;
            definition.Condition.TrustMax = 30f;
            definition.Condition.ForbiddenFlags.Add("blocked_flag");

            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.CustomerTrust = 50f;
            Assert.IsFalse(EventsConditionEvaluator.CanTrigger(definition, state, _catalog, null, null));

            state.Resources.CustomerTrust = 20f;
            Assert.IsTrue(EventsConditionEvaluator.CanTrigger(definition, state, _catalog, null, null));

            EventsKeyMaps.SetFlag(state, "blocked_flag", true, 1);
            Assert.IsFalse(EventsConditionEvaluator.CanTrigger(definition, state, _catalog, null, null));
        }

        [Test]
        public void FirtinaAgirlikCarpani()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData outage = EventsTestHelpers.FindDefinition("instant_power_outage");
            float calm = EventsConditionEvaluator.GetEffectiveWeight(outage, state, null, null);
            EventConditionContext stormy = new EventConditionContext();
            stormy.HasIsStormyNight = true;
            stormy.IsStormyNight = true;
            float storm = EventsConditionEvaluator.GetEffectiveWeight(outage, state, null, stormy);
            Assert.AreEqual(5f, calm);
            Assert.AreEqual(20f, storm);
        }
    }
}
