using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP8;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// Dalga 2a karar olayları: zamanlama (gece ortası dilimleri), onboarding
    /// muafiyeti (ilk 2 mekân gecesi), gereksinim kapısı + nedeni, etki
    /// önizlemesi ve seçimin gece raporuna veri olarak işlenmesi.
    /// </summary>
    public class DecisionW2aTests
    {
        private readonly Wp6FakeContentCatalog _catalog = new Wp6FakeContentCatalog();

        private static ExtendedEventChoiceData ChoiceByLabel(ExtendedEventDefinitionData definition, string label)
        {
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                if (definition.Choices[i].LabelEn == label)
                {
                    return definition.Choices[i];
                }
            }
            Assert.Fail("Seçenek bulunamadı: " + label);
            return null;
        }

        // --- Onboarding muafiyeti -------------------------------------------

        [Test]
        public void Onboarding_IlkIkiMekanGecesiMuaf_SonraPlanlanir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            Assert.AreEqual(0, DecisionNightScheduler.GetVenueNightsCompleted(state));
            Assert.IsTrue(DecisionNightScheduler.IsOnboardingExempt(state), "0 tamamlanan gece: muaf");
            Assert.IsFalse(DecisionNightScheduler.CanScheduleTonight(state));

            DecisionNightScheduler.MarkVenueNightCompleted(state);
            Assert.AreEqual(1, DecisionNightScheduler.GetVenueNightsCompleted(state));
            Assert.IsFalse(DecisionNightScheduler.CanScheduleTonight(state), "1 tamamlanan gece: hâlâ muaf");

            DecisionNightScheduler.MarkVenueNightCompleted(state);
            Assert.AreEqual(2, DecisionNightScheduler.GetVenueNightsCompleted(state));
            Assert.IsFalse(DecisionNightScheduler.IsOnboardingExempt(state));
            Assert.IsTrue(DecisionNightScheduler.CanScheduleTonight(state), "2 gece sonrası tier 1 mekânda planlanabilir");
        }

        [Test]
        public void Onboarding_SokaktaVeMekansizAslaPlanlanmaz()
        {
            GameState street = EventsTestHelpers.CreateState(VenueTier.Tier1, 9, false, false);
            EventsKeyMaps.SetFlag(street, DecisionNightScheduler.VenueNightsCompletedFlagKey, true, 9);
            Assert.IsFalse(DecisionNightScheduler.CanScheduleTonight(street), "sokak tier 0: hiç");
        }

        // --- Zamanlama ---------------------------------------------------------

        [Test]
        public void Zamanlama_TetikAraliklariSayiyaGore()
        {
            Assert.AreEqual(0, DecisionNightScheduler.TriggerIntervalsForCount(0).Count);
            Assert.AreEqual(new List<int> { 2 }, DecisionNightScheduler.TriggerIntervalsForCount(1),
                "tek kart gece ortasında (2. aralık sonu)");
            Assert.AreEqual(new List<int> { 1, 3 }, DecisionNightScheduler.TriggerIntervalsForCount(2),
                "iki kart geceye yayılır");
            Assert.AreEqual(2, DecisionNightScheduler.TriggerIntervalsForCount(5).Count, "gece başına en fazla 2");
        }

        [Test]
        public void Zamanlama_PlanVeVadeSirasi()
        {
            var first = EventsTestHelpers.MakeSyntheticDefinition("synthetic_a", EventKind.Decision, 10f, 2, 0);
            var second = EventsTestHelpers.MakeSyntheticDefinition("synthetic_b", EventKind.Decision, 10f, 2, 0);
            var scheduler = new DecisionNightScheduler();
            scheduler.PlanTonight(new List<ExtendedEventDefinitionData> { first, second });
            Assert.AreEqual(2, scheduler.RemainingCount);

            ExtendedEventDefinitionData due;
            Assert.IsFalse(scheduler.TryTakeDue(0, out due), "ilk aralık dolmadan açılmaz");
            Assert.IsTrue(scheduler.TryTakeDue(1, out due));
            Assert.AreSame(first, due);
            Assert.IsFalse(scheduler.TryTakeDue(2, out due), "ikinci kart 3. aralığa kadar bekler");
            Assert.IsTrue(scheduler.TryTakeDue(3, out due));
            Assert.AreSame(second, due);
            Assert.AreEqual(0, scheduler.RemainingCount);
        }

        [Test]
        public void Zamanlama_TekKartIkinciAraliktaAcilir()
        {
            var only = EventsTestHelpers.MakeSyntheticDefinition("synthetic_only", EventKind.Decision, 10f, 2, 0);
            var scheduler = new DecisionNightScheduler();
            scheduler.PlanTonight(new List<ExtendedEventDefinitionData> { only });

            ExtendedEventDefinitionData due;
            Assert.IsFalse(scheduler.TryTakeDue(1, out due));
            Assert.IsTrue(scheduler.TryTakeDue(2, out due));
            Assert.AreSame(only, due);
        }

        // --- Gereksinim kapısı ve nedeni --------------------------------------

        [Test]
        public void Gereksinim_KarizmaKapisiveNedeni()
        {
            ExtendedEventDefinitionData landlord = EventsTestHelpers.FindDefinition("decision_landlord_wants_rent_hike");
            ExtendedEventChoiceData negotiate = ChoiceByLabel(landlord, "Negotiate hard");
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier2, 5);
            state.Player.Attributes.Charisma = 1;

            Assert.IsFalse(DecisionEffectPreview.CanUse(negotiate, state, _catalog));
            Assert.AreEqual("Needs Charisma 2",
                DecisionEffectPreview.DescribeUnmetRequirement(negotiate, state, _catalog));

            state.Player.Attributes.Charisma = 2;
            Assert.IsTrue(DecisionEffectPreview.CanUse(negotiate, state, _catalog));
            Assert.AreEqual("", DecisionEffectPreview.DescribeUnmetRequirement(negotiate, state, _catalog));
        }

        [Test]
        public void Gereksinim_NakitKapisiveNedeni()
        {
            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            ExtendedEventChoiceData bribe = ChoiceByLabel(raid, "Bribe your way out with half the cash");
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 50;

            Assert.IsFalse(DecisionEffectPreview.CanUse(bribe, state, _catalog));
            Assert.AreEqual("Needs $100 cash",
                DecisionEffectPreview.DescribeUnmetRequirement(bribe, state, _catalog));

            state.Resources.Cash = 100;
            Assert.IsTrue(DecisionEffectPreview.CanUse(bribe, state, _catalog));
        }

        [Test]
        public void Gereksinim_PersonelVeOdaKapisiveNedeni()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);

            ExtendedEventDefinitionData tax = EventsTestHelpers.FindDefinition("decision_tax_inspector");
            ExtendedEventChoiceData fixBooks = ChoiceByLabel(tax, "Fix the books properly");
            Assert.IsFalse(DecisionEffectPreview.CanUse(fixBooks, state, _catalog));
            StringAssert.Contains("Accountant",
                DecisionEffectPreview.DescribeUnmetRequirement(fixBooks, state, _catalog));
            EventsTestHelpers.AddStaff(state, "acc1", StaffRoleKind.Accountant, "accountant");
            Assert.IsTrue(DecisionEffectPreview.CanUse(fixBooks, state, _catalog));

            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            ExtendedEventChoiceData slipOut = ChoiceByLabel(raid, "Slip the customers out the secret entrance");
            Assert.IsFalse(DecisionEffectPreview.CanUse(slipOut, state, _catalog));
            StringAssert.Contains("Secret Entrance",
                DecisionEffectPreview.DescribeUnmetRequirement(slipOut, state, _catalog));
        }

        [Test]
        public void Gereksinim_CozumeDeYansir_KosulsuzUygulanmaz()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.Resources.Cash = 50;
            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            ExtendedEventChoiceData bribe = ChoiceByLabel(raid, "Bribe your way out with half the cash");

            EventsResolutionResult blocked = EventsLifecycle.ResolveChoice(raid, bribe, state, new EventsEffectApplier(), _catalog);
            Assert.IsFalse(blocked.Success);
            Assert.AreEqual("choice_requirement_unmet", blocked.ReasonCode);
            Assert.AreEqual(50, state.Resources.Cash, "kapı tutmayınca etki uygulanmaz");
        }

        // --- Etki önizlemesi ---------------------------------------------------

        [Test]
        public void Onizleme_AltiKaynagiIsaretliListeler()
        {
            var bundle = new EventEffectBundleData();
            bundle.HasCash = true; bundle.Cash = -180f;
            bundle.HasHeat = true; bundle.Heat = 5f;
            bundle.HasReputation = true; bundle.Reputation = -3f;
            bundle.HasTrust = true; bundle.Trust = 6f;
            bundle.HasCommissionerRelation = true; bundle.CommissionerRelation = 12f;
            bundle.HasCreditScore = true; bundle.CreditScore = 2;

            List<DecisionEffectPreviewEntry> entries = DecisionEffectPreview.BuildEntries(bundle);
            Assert.AreEqual(6, entries.Count);
            string line = DecisionEffectPreview.FormatLine(bundle);
            StringAssert.Contains("Cash -$180", line);
            StringAssert.Contains("Heat +5%", line);
            StringAssert.Contains("Reputation -0.15", line);
            StringAssert.Contains("Customer Trust +6%", line);
            StringAssert.Contains("Commissioner relation +12", line);
            StringAssert.Contains("Credit score +2", line);

            string rich = DecisionEffectPreview.FormatRichLine(bundle);
            StringAssert.Contains("#7be495", rich, "pozitif yeşil");
            StringAssert.Contains("#ff8a7a", rich, "negatif kırmızı");
        }

        [Test]
        public void Onizleme_BosPaketBosVeYuzdeNakit()
        {
            Assert.AreEqual(0, DecisionEffectPreview.BuildEntries(new EventEffectBundleData()).Count);
            Assert.AreEqual("", DecisionEffectPreview.FormatLine(new EventEffectBundleData()));

            var percent = new EventEffectBundleData { HasCashPercent = true, CashPercent = -10f };
            StringAssert.Contains("Cash -10%", DecisionEffectPreview.FormatLine(percent));

            // COPY18-04: karar karti HUD/rapor olceginde gosterir (0-100 ham puan degil).
            var scaled = new EventEffectBundleData
            {
                HasReputation = true, Reputation = 2f,
                HasTrust = true, Trust = 6f,
                HasHeat = true, Heat = 3f,
                HasSatisfaction = true, Satisfaction = -8f
            };
            string scaledLine = DecisionEffectPreview.FormatLine(scaled);
            StringAssert.Contains("Reputation +0.1", scaledLine);
            StringAssert.Contains("Customer Trust +6%", scaledLine);
            StringAssert.Contains("Heat +3%", scaledLine);
            StringAssert.Contains("Guest satisfaction -8", scaledLine);
            StringAssert.DoesNotContain("Reputation +2", scaledLine);
        }

        // --- Etki uygulama + rapor verisi --------------------------------------

        [Test]
        public void Secim_EtkisiUygulanirVeRaporKaydiOlusur()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            ExtendedEventDefinitionData hasan = EventsTestHelpers.FindDefinition("decision_hasan_amca_again");
            ExtendedEventChoiceData letHimPlay = ChoiceByLabel(hasan, "Let him play");

            EventsResolutionResult result = EventsLifecycle.ResolveChoice(
                hasan, letHimPlay, state, new EventsEffectApplier(), _catalog);
            Assert.IsTrue(result.Success, result.ReasonCode);
            Assert.IsFalse(string.IsNullOrEmpty(result.OutcomeTextEn));
            Assert.AreEqual(1080, state.Resources.Cash, "+$80 uygulanır");
            Assert.AreEqual(42f, state.Resources.CustomerTrust, "güven -8 uygulanır");
            Assert.AreEqual(80, state.TonightPlan.EventCashDeltaTonight, "gece günlüğüne işlenir");

            DecisionResolutionState record = DecisionNightScheduler.RecordResolution(state, hasan, letHimPlay);
            Assert.IsNotNull(record);
            Assert.AreEqual("decision_hasan_amca_again", record.EventId);
            Assert.AreEqual(result.ChoiceId, record.ChoiceId);
            Assert.AreEqual(result.OutcomeTextEn, record.OutcomeTextEn);
            Assert.AreEqual(1, state.TonightPlan.DecisionResolutionsTonight.Count);
        }

        [Test]
        public void GeceKapanisi_RaporKararlariTasirVeMekanSayaciniArtirir()
        {
            GameState state = EventsTestHelpers.CreateState(VenueTier.Tier1, 5);
            state.CurrentPhase = NightPhase.Plan;
            var catalog = new Wp8FakeCatalog();
            var flow = new NightFlow(new NightFlowSettings { SliceSeconds = 15f, DecisionEventsEnabled = true });
            flow.Configure(state, catalog, new FakeNightSimulator(), delegate { return new StubRandom(); });

            string reason;
            Assert.IsTrue(flow.TryOpenNight(out reason), reason);
            ExtendedEventDefinitionData hasan = EventsTestHelpers.FindDefinition("decision_hasan_amca_again");
            DecisionNightScheduler.RecordResolution(state, hasan, ChoiceByLabel(hasan, "Let him play"));

            flow.Tick(60f);
            Assert.IsNotNull(flow.LastReport);
            Assert.AreEqual(1, flow.LastReport.DecisionResolutions.Count, "seçilen sonuç rapora veri olarak girer");
            Assert.AreEqual("decision_hasan_amca_again", flow.LastReport.DecisionResolutions[0].EventId);
            Assert.AreEqual(1, DecisionNightScheduler.GetVenueNightsCompleted(state),
                "mekân gecesi tamamlandı sayacı arttı");

            // Sayaç 1: hâlâ onboarding muafiyetinde; bir gece daha bitince kapı açılır.
            Assert.IsFalse(DecisionNightScheduler.CanScheduleTonight(state));
            DecisionNightScheduler.MarkVenueNightCompleted(state);
            Assert.IsTrue(DecisionNightScheduler.CanScheduleTonight(state));
        }

        [Test]
        public void Varsayilanlar_Dalga2aAktif()
        {
            Assert.IsTrue(new NightFlowSettings().DecisionEventsEnabled,
                "NightFlow faz kapısı Dalga 2a'da varsayılan açık");
        }
    }
}
