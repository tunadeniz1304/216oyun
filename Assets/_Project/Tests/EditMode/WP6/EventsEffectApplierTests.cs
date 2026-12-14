using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    public class EventsEffectApplierTests
    {
        private readonly Wp6FakeContentCatalog _catalog = new Wp6FakeContentCatalog();
        private readonly EventsEffectApplier _applier = new EventsEffectApplier();

        private EventsEffectContext Context(GameState state, string placementId = "", string roomId = "")
        {
            EventsEffectContext context = new EventsEffectContext();
            context.Catalog = _catalog;
            context.TargetPlacementId = placementId;
            context.TargetRoomInstanceId = roomId;
            return context;
        }

        [Test]
        public void SkalerClampVeNakitSerbestligi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Reputation = 95f;
            state.Resources.Heat = 5f;
            state.Resources.CustomerTrust = 98f;
            state.Resources.TonightSatisfaction = 95f;
            state.Resources.Cash = 100;
            state.Secondary.CommissionerRelation = 95f;
            state.Secondary.CreditScore = 96;
            state.Secondary.Prestige = 3;

            EventEffectBundleData bundle = new EventEffectBundleData();
            bundle.HasReputation = true; bundle.Reputation = 10f;
            bundle.HasHeat = true; bundle.Heat = -10f;
            bundle.HasTrust = true; bundle.Trust = 10f;
            bundle.HasSatisfaction = true; bundle.Satisfaction = 20f;
            bundle.HasCash = true; bundle.Cash = -2000f;
            bundle.HasCommissionerRelation = true; bundle.CommissionerRelation = 20f;
            bundle.HasCreditScore = true; bundle.CreditScore = 20;
            bundle.HasPrestige = true; bundle.Prestige = -10;
            _applier.ApplyBundle(state, bundle, Context(state));

            Assert.AreEqual(100f, state.Resources.Reputation);
            Assert.AreEqual(0f, state.Resources.Heat);
            Assert.AreEqual(100f, state.Resources.CustomerTrust);
            Assert.AreEqual(100f, state.Resources.TonightSatisfaction);
            Assert.AreEqual(-1900, state.Resources.Cash);
            Assert.AreEqual(100f, state.Secondary.CommissionerRelation);
            Assert.AreEqual(100, state.Secondary.CreditScore);
            Assert.AreEqual(0, state.Secondary.Prestige);
        }

        [Test]
        public void CashPercentAnlikNakdeGore()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 1000;
            EventEffectBundleData bundle = new EventEffectBundleData();
            bundle.HasCashPercent = true;
            bundle.CashPercent = -50f;
            _applier.ApplyBundle(state, bundle, Context(state));
            Assert.AreEqual(500, state.Resources.Cash);

            // Duz nakit + yuzde: yuzde baslangic nakdinden hesaplanir (800).
            state.Resources.Cash = 1000;
            bundle.HasCash = true;
            bundle.Cash = -100f;
            bundle.CashPercent = -10f;
            _applier.ApplyBundle(state, bundle, Context(state));
            Assert.AreEqual(800, state.Resources.Cash);
        }

        [Test]
        public void BayrakSetVeTemizle()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsKeyMaps.SetFlag(state, "old_flag", true, 1);
            EventEffectBundleData bundle = new EventEffectBundleData();
            bundle.FlagsSet.Add("new_flag");
            bundle.FlagsCleared.Add("old_flag");
            _applier.ApplyBundle(state, bundle, Context(state));

            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "new_flag"));
            Assert.IsFalse(EventsKeyMaps.GetFlag(state, "old_flag"));
            Assert.IsNull(EventsKeyMaps.FindFlag(state, "old_flag"));
        }

        [Test]
        public void PersonelKovmaVeMorale()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            EventsTestHelpers.AddStaff(state, "d1", StaffRoleKind.Dealer, "dealer");
            EventsTestHelpers.AddStaff(state, "w1", StaffRoleKind.Waiter, "waiter", morale: 50);

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("decision_dealer_stealing_from_till");
            _applier.ApplyBundle(state, definition.Choices[0].Effects, Context(state));

            Assert.AreEqual(1, state.Staff.Count);
            Assert.AreEqual("w1", state.Staff[0].StaffId);
            Assert.AreEqual(47, state.Staff[0].Morale, "any morale -3 tum personele");
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "dealer_fired_for_theft"));
        }

        [Test]
        public void PersonelZamVeSadakat()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            StaffMemberState dealer = EventsTestHelpers.AddStaff(state, "d1", StaffRoleKind.Dealer, "dealer", loyalty: 3, morale: 60, wage: 50);

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("decision_dealer_stealing_from_till");
            _applier.ApplyBundle(state, definition.Choices[1].Effects, Context(state));

            Assert.AreEqual(5, dealer.Loyalty);
            Assert.AreEqual(70, dealer.Morale);
            Assert.AreEqual(65, dealer.WagePerNight);
            Assert.AreEqual(46f, state.Resources.CustomerTrust);
        }

        [Test]
        public void AnyMaasZamEnIyiEle()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            StaffMemberState dealer = EventsTestHelpers.AddStaff(state, "d1", StaffRoleKind.Dealer, "dealer", skill: 5, wage: 50);
            StaffMemberState waiter = EventsTestHelpers.AddStaff(state, "w1", StaffRoleKind.Waiter, "waiter", skill: 2, wage: 40);

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("decision_staff_raise_demand");
            _applier.ApplyBundle(state, definition.Choices[0].Effects, Context(state));

            Assert.AreEqual(60, dealer.WagePerNight);
            Assert.AreEqual(40, waiter.WagePerNight);
        }

        [Test]
        public void PersonelIseAlmaYeniKayit()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("decision_hasan_amca_again");
            _applier.ApplyBundle(state, definition.Choices[2].Effects, Context(state));

            Assert.AreEqual(1, state.Staff.Count);
            Assert.AreEqual(StaffRoleKind.Cleaner, state.Staff[0].RoleKind);
            Assert.AreEqual(15, state.Staff[0].WagePerNight, "yeni kayitta maas butunu");
            Assert.AreEqual("event_hired_cleaner_5_1", state.Staff[0].StaffId);
        }

        [Test]
        public void TamirHedefMakineVeBedel()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ItemPlacementState slot = EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 50, isBroken: true);
            state.Resources.Cash = 1000;

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("instant_machine_breakdown");
            _applier.ApplyBundle(state, definition.ActionEffects, Context(state, "p_slot"));

            Assert.AreEqual(100, slot.Durability);
            Assert.IsFalse(slot.IsBroken);
            Assert.AreEqual(920, state.Resources.Cash, "fiyat %20 = $80");
        }

        [Test]
        public void IhmalMakineyiKapaliBirakir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ItemPlacementState slot = EventsTestHelpers.AddPlacement(state, "p_slot", "slot_machine", GameKind.Slot, 20);

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("instant_machine_breakdown");
            _applier.ApplyBundle(state, definition.IgnoredEffects, Context(state, "p_slot"));

            Assert.IsTrue(slot.IsBroken);
            Assert.AreEqual(45f, state.Resources.TonightSatisfaction);
        }

        [Test]
        public void RuletKalibrasyonuKaymayiTemizler()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ItemPlacementState roulette = EventsTestHelpers.AddPlacement(state, "p_r", "roulette_table", GameKind.Roulette, 40);
            EventsKeyMaps.SetFlag(state, "roulette_drift_uncalibrated", true, 1);

            ExtendedEventDefinitionData definition = EventsTestHelpers.FindDefinition("instant_roulette_wheel_drifting");
            _applier.ApplyBundle(state, definition.ActionEffects, Context(state, "p_r"));

            Assert.AreEqual(60, roulette.Durability);
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "item_calibrated_p_r"));
            Assert.IsFalse(EventsKeyMaps.GetFlag(state, "roulette_drift_uncalibrated"));
        }

        [Test]
        public void MekanEtkisiKiraVeKonfor()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            VenueInstanceState venue = EventsKeyMaps.GetActiveVenue(state);
            venue.Metrics.Comfort = 10;

            ExtendedEventDefinitionData noise = EventsTestHelpers.FindDefinition("decision_neighbors_noise_complaints");
            _applier.ApplyBundle(state, noise.Choices[0].Effects, Context(state));
            Assert.AreEqual(13, venue.Metrics.Comfort);

            ExtendedEventDefinitionData landlord = EventsTestHelpers.FindDefinition("decision_landlord_wants_rent_hike");
            _applier.ApplyBundle(state, landlord.Choices[0].Effects, Context(state));
            FlagState rent = EventsKeyMaps.FindFlag(state, "rent_delta_per_night");
            Assert.IsNotNull(rent);
            Assert.AreEqual(25, rent.IntValue);
            _applier.ApplyBundle(state, landlord.Choices[0].Effects, Context(state));
            Assert.AreEqual(50, EventsKeyMaps.FindFlag(state, "rent_delta_per_night").IntValue, "birikimli");
        }

        [Test]
        public void OdaKapanisiVeTemizlikAdapteri()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData plumbing = EventsTestHelpers.FindDefinition("instant_plumbing_burst");
            _applier.ApplyBundle(state, plumbing.IgnoredEffects, Context(state));
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "room_closed_room_main"));
            Assert.AreEqual(42f, state.Resources.TonightSatisfaction);

            _applier.ApplyBundle(state, plumbing.ActionEffects, Context(state));
            Assert.IsFalse(EventsKeyMaps.GetFlag(state, "room_closed_room_main"));
            Assert.AreEqual(850, state.Resources.Cash, "nakit -$150 (plumber)");

            GameState messState = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData mess = EventsTestHelpers.FindDefinition("instant_mess_on_the_floor");
            _applier.ApplyBundle(messState, mess.ActionEffects, Context(messState));
            Assert.AreEqual(10, EventsKeyMaps.FindFlag(messState, "room_cleanliness_room_main").IntValue);
        }

        [Test]
        public void BankaBorcuTaksitiHesaplanir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData jackpot = EventsTestHelpers.FindDefinition("decision_jackpot_cannot_pay");
            _applier.ApplyBundle(state, jackpot.Choices[0].Effects, Context(state));

            Assert.AreEqual(1, state.Debts.Count);
            DebtState debt = state.Debts[0];
            Assert.AreEqual(DebtSource.Bank, debt.Source);
            Assert.AreEqual(900, debt.Principal);
            Assert.AreEqual(0.10f, debt.TotalInterestRate);
            Assert.AreEqual(7, debt.TermNights);
            Assert.AreEqual(141, debt.InstallmentAmount, "990/7 taban bolme (WP7 DebtCalculator semantiği)");
            Assert.AreEqual(5, debt.NextDueNight, "ilk taksit alindigi gecenin sonunda (WP7 semantiği)");
        }

        [Test]
        public void IkramiyeIOUBorçDegilBayrak()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData jackpot = EventsTestHelpers.FindDefinition("decision_jackpot_cannot_pay");
            _applier.ApplyBundle(state, jackpot.Choices[2].Effects, Context(state));

            Assert.AreEqual(0, state.Debts.Count);
            Assert.AreEqual(1100, EventsKeyMaps.FindFlag(state, "debt_iou_jackpot_winner").IntValue);
            Assert.AreEqual(1100, EventsKeyMaps.FindFlag(state, "customer_iou_jackpot_winner").IntValue);
        }

        [Test]
        public void MusteriYasakBayragi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData cheater = EventsTestHelpers.FindDefinition("decision_cheater_caught");
            _applier.ApplyBundle(state, cheater.Choices[0].Effects, Context(state));
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "customer_banned_caught_cheater"));
            Assert.AreEqual(1250, state.Resources.Cash);
        }

        [Test]
        public void OzellikEtkisiVeTavan()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Street, 3, false, false);
            state.Player.Attributes.StreetSmarts = 5;
            ExtendedEventDefinitionData kara = EventsTestHelpers.FindDefinition("decision_kara_necmis_lesson");
            _applier.ApplyBundle(state, kara.Choices[0].Effects, Context(state));
            Assert.AreEqual(5, state.Player.Attributes.StreetSmarts, "1-5 tavani");
            Assert.AreEqual(950, state.Resources.Cash);

            GameState fresh = EventsTestHelpers.CreateState(VenueTier.Street, 3, false, false);
            fresh.Player.Attributes.StreetSmarts = 1;
            _applier.ApplyBundle(fresh, kara.Choices[0].Effects, Context(fresh));
            Assert.AreEqual(2, fresh.Player.Attributes.StreetSmarts);
        }

        [Test]
        public void RakipEtkisi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            RivalState rival = new RivalState();
            rival.RivalId = "rival_1";
            rival.Reputation = 40f;
            rival.Attraction = 10f;
            state.Rivals.Add(rival);

            EventEffectBundleData bundle = new EventEffectBundleData();
            EventRivalEffectData effect = new EventRivalEffectData();
            effect.RivalKey = "rival_1";
            effect.HasReputationDelta = true; effect.ReputationDelta = 5f;
            effect.HasAttractionDelta = true; effect.AttractionDelta = -3f;
            effect.HasRelationDelta = true; effect.RelationDelta = 2;
            bundle.RivalEffects.Add(effect);
            _applier.ApplyBundle(state, bundle, Context(state));

            Assert.AreEqual(45f, rival.Reputation);
            Assert.AreEqual(7f, rival.Attraction);
            Assert.AreEqual(2, EventsKeyMaps.FindFlag(state, "rival_relation_rival_1").IntValue);
        }

        [Test]
        public void SozlesmeApplyDeltaYolu()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            List<ResourceEffectData> effects = new List<ResourceEffectData>();
            ResourceEffectData cash = new ResourceEffectData();
            cash.Resource = ResourceKind.Cash;
            cash.Amount = -250f;
            effects.Add(cash);
            ResourceEffectData trust = new ResourceEffectData();
            trust.Resource = ResourceKind.CustomerTrust;
            trust.Amount = 5f;
            effects.Add(trust);
            _applier.Apply(state, effects);

            Assert.AreEqual(750, state.Resources.Cash);
            Assert.AreEqual(55f, state.Resources.CustomerTrust);
        }

        [Test]
        public void EdinilenEsyaBayragi()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData stolen = EventsTestHelpers.FindDefinition("decision_stolen_slot_machines_cheap");
            _applier.ApplyBundle(state, stolen.Choices[0].Effects, Context(state));

            FlagState acquired = EventsKeyMaps.FindFlag(state, "item_acquired_slot_machine");
            Assert.IsNotNull(acquired);
            Assert.AreEqual(2, acquired.IntValue);
            Assert.IsTrue(EventsKeyMaps.GetFlag(state, "item_stolen_origin_slot_machine"));
        }
    }
}
