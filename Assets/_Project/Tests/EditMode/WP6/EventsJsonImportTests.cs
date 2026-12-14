using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    public class EventsJsonImportTests
    {
        [Test]
        public void ParseBoth_47OlayHatasizVeBenzersiz()
        {
            EventsImportResult result = EventsJsonImporter.ParseBoth(
                EventsTestHelpers.InstantJson, EventsTestHelpers.DecisionJson);

            Assert.AreEqual(0, result.Errors.Count, string.Join(" | ", result.Errors));
            Assert.AreEqual(47, result.Definitions.Count);

            HashSet<string> ids = new HashSet<string>();
            int instant = 0;
            int decision = 0;
            for (int i = 0; i < result.Definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = result.Definitions[i];
                Assert.IsTrue(ids.Add(definition.Id), "Yinelenen id: " + definition.Id);
                Assert.IsFalse(string.IsNullOrEmpty(definition.TitleEn), definition.Id);
                if (definition.Kind == EventKind.Instant) { instant++; }
                if (definition.Kind == EventKind.Decision) { decision++; }
            }
            Assert.AreEqual(13, instant);
            Assert.AreEqual(34, decision);
        }

        [Test]
        public void KararKategorileri_Dagilimi()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                if (definition.Kind != EventKind.Decision)
                {
                    continue;
                }
                counts.TryGetValue(definition.Category, out int count);
                counts[definition.Category] = count + 1;
            }

            Assert.AreEqual(6, counts["staff"]);
            Assert.AreEqual(7, counts["customer"]);
            Assert.AreEqual(4, counts["venue"]);
            Assert.AreEqual(5, counts["police"]);
            Assert.AreEqual(4, counts["underworld"]);
            Assert.AreEqual(4, counts["rival"]);
            Assert.AreEqual(4, counts["opportunity"]);
        }

        [Test]
        public void KararSecenekleri_IkiUcArasiVeOutcomeVar()
        {
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                if (definition.Kind != EventKind.Decision)
                {
                    continue;
                }
                Assert.GreaterOrEqual(definition.Choices.Count, 2, definition.Id);
                Assert.LessOrEqual(definition.Choices.Count, 3, definition.Id);
                for (int i = 0; i < definition.Choices.Count; i++)
                {
                    Assert.AreEqual("choice_" + (i + 1), definition.Choices[i].Id, definition.Id);
                    Assert.IsFalse(string.IsNullOrEmpty(definition.Choices[i].LabelEn), definition.Id);
                    Assert.IsFalse(string.IsNullOrEmpty(definition.Choices[i].OutcomeTextEn), definition.Id);
                }
                Assert.IsFalse(string.IsNullOrEmpty(definition.BodyEn), definition.Id);
                Assert.GreaterOrEqual(definition.CooldownNights, 0, definition.Id);
            }
        }

        [Test]
        public void AnlikOlaylar_AksiyonVeTirmanmaAlanlari()
        {
            ExtendedEventDefinitionData drunken = EventsTestHelpers.FindDefinition("instant_drunken_customer");
            Assert.AreEqual(30f, drunken.EscalationSeconds);
            Assert.AreEqual("instant_fight_starting", drunken.EscalatesToEventId);
            Assert.IsNotNull(drunken.ActionEffects);
            Assert.IsNotNull(drunken.IgnoredEffects);
            Assert.IsNotNull(drunken.AutoEffects);

            ExtendedEventDefinitionData fight = EventsTestHelpers.FindDefinition("instant_fight_starting");
            Assert.AreEqual(20f, fight.EscalationSeconds);
            Assert.AreEqual("decision_table_fight", fight.EscalatesToEventId);

            ExtendedEventDefinitionData roulette = EventsTestHelpers.FindDefinition("instant_roulette_wheel_drifting");
            Assert.AreEqual(-1f, roulette.EscalationSeconds);
            Assert.IsTrue(roulette.HasEscalatesAfterNights);
            Assert.AreEqual(3, roulette.EscalatesAfterNights);
            Assert.AreEqual("decision_roulette_wheel_skewed", roulette.EscalatesToEventId);

            ExtendedEventDefinitionData breakdown = EventsTestHelpers.FindDefinition("instant_machine_breakdown");
            Assert.IsTrue(breakdown.ActionEffects.HasRepairCostPercentOfItemPrice);
            Assert.AreEqual(20f, breakdown.ActionEffects.RepairCostPercentOfItemPrice);
            Assert.IsTrue(breakdown.HasAutoResolveStaffRole);
            Assert.AreEqual(StaffRoleKind.Technician, breakdown.AutoResolveStaffRoleKind);
            Assert.AreEqual("technician", breakdown.AutoResolveStaffRoleKey);

            ExtendedEventDefinitionData jackpot = EventsTestHelpers.FindDefinition("instant_jackpot");
            Assert.AreEqual("machine_jackpot_amount", jackpot.ActionEffects.JackpotPayoutAmountKey);
            Assert.AreEqual("decision_jackpot_cannot_pay", jackpot.EscalatesToEventId);
        }

        [Test]
        public void TumEfektAltTurleriMaplenmis()
        {
            int staff = 0, customer = 0, item = 0, venue = 0, debt = 0, attribute = 0, rival = 0;
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                List<EventEffectBundleData> bundles = new List<EventEffectBundleData>();
                if (definition.ActionEffects != null) { bundles.Add(definition.ActionEffects); }
                if (definition.IgnoredEffects != null) { bundles.Add(definition.IgnoredEffects); }
                if (definition.AutoEffects != null) { bundles.Add(definition.AutoEffects); }
                for (int i = 0; i < definition.Choices.Count; i++)
                {
                    bundles.Add(definition.Choices[i].Effects);
                }
                for (int b = 0; b < bundles.Count; b++)
                {
                    EventEffectBundleData bundle = bundles[b];
                    staff += bundle.StaffEffects.Count;
                    customer += bundle.CustomerEffects.Count;
                    item += bundle.ItemEffects.Count;
                    venue += bundle.VenueEffects.Count;
                    debt += bundle.DebtEffects == null ? 0 : 1;
                    attribute += bundle.AttributeEffects == null ? 0 : 1;
                    rival += bundle.RivalEffects.Count;
                }
            }

            Assert.Greater(staff, 0);
            Assert.Greater(customer, 0);
            Assert.Greater(item, 0);
            Assert.Greater(venue, 0);
            Assert.Greater(debt, 0);
            Assert.Greater(attribute, 0);
            // RivalEffects izinli listede; mevcut 47 olayda kullanilmiyor.
            Assert.AreEqual(0, rival);
        }

        [Test]
        public void SozlesmeDounusumu_TumOlaylar()
        {
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                EventDefinitionData data = EventsDefinitionMapper.ToContractData(definition);
                Assert.IsNotNull(data);
                Assert.AreEqual(definition.Id, data.Id);
                Assert.AreEqual(definition.Kind, data.Kind);
                Assert.AreEqual(definition.Wave, data.Wave);
                Assert.IsNotNull(data.Choices);
                if (definition.Kind == EventKind.Decision)
                {
                    Assert.GreaterOrEqual(data.Choices.Count, 2, definition.Id);
                }
                if (definition.Kind == EventKind.Instant)
                {
                    Assert.AreEqual(1, data.Choices.Count, definition.Id);
                    Assert.AreEqual(definition.ActionLabelEn, data.Choices[0].LabelEn);
                }
            }
        }

        [Test]
        public void SozlesmeDounusumu_SkalerEfektlerTasinirCashPercentTasinir()
        {
            ExtendedEventDefinitionData bribe = EventsTestHelpers.FindDefinition("decision_bribable_commissioner");
            EventDefinitionData data = EventsDefinitionMapper.ToContractData(bribe);
            bool hasCash = false;
            bool hasCommissioner = false;
            for (int i = 0; i < data.Choices[0].Effects.Count; i++)
            {
                ResourceEffectData effect = data.Choices[0].Effects[i];
                if (effect.Resource == ResourceKind.Cash && effect.Amount == -300f) { hasCash = true; }
                if (effect.Resource == ResourceKind.CommissionerRelation && effect.Amount == 12f) { hasCommissioner = true; }
            }
            Assert.IsTrue(hasCash);
            Assert.IsTrue(hasCommissioner);

            ExtendedEventDefinitionData raid = EventsTestHelpers.FindDefinition("decision_raid");
            Assert.IsTrue(raid.Choices[0].Effects.HasCashPercent);
            Assert.AreEqual(-50f, raid.Choices[0].Effects.CashPercent);
            EventDefinitionData raidData = EventsDefinitionMapper.ToContractData(raid);
            bool hasCashPercent = false;
            for (int i = 0; i < raidData.Choices[0].Effects.Count; i++)
            {
                ResourceEffectData effect = raidData.Choices[0].Effects[i];
                if (effect.Resource == ResourceKind.Cash && effect.CashPercent == -50f) { hasCashPercent = true; }
            }
            Assert.IsTrue(hasCashPercent, "cashPercent v2 DTO'suna CashPercent alaniyla tasinir");
        }

        [Test]
        public void BilinmeyenEfektAnahtariReddedilir()
        {
            string json = "[{\"id\":\"decision_bad\",\"category\":\"staff\",\"titleEn\":\"T\",\"portraitKey\":\"x\",\"wave\":2," +
                          "\"bodyEn\":\"B.\",\"conditions\":{},\"weight\":1,\"cooldownNights\":1," +
                          "\"choices\":[{\"labelEn\":\"A\",\"effects\":{\"bogusEffect\":1},\"outcomeTextEn\":\"O\"}," +
                          "{\"labelEn\":\"B\",\"effects\":{},\"outcomeTextEn\":\"O\"}],\"designNote\":\"n\"}]";
            EventsImportResult result = EventsJsonImporter.ParseDecisionEvents(json);
            Assert.IsTrue(result.Errors.Exists(delegate (string e) { return e.Contains("bogusEffect"); }),
                string.Join(" | ", result.Errors));
        }

        [Test]
        public void YinelenenIdVeKotuSnakeCaseReddedilir()
        {
            string one = "{\"id\":\"decision_bad_id\",\"category\":\"staff\",\"titleEn\":\"T\",\"portraitKey\":\"x\",\"wave\":2," +
                         "\"bodyEn\":\"B.\",\"conditions\":{},\"weight\":1,\"cooldownNights\":1," +
                         "\"choices\":[{\"labelEn\":\"A\",\"effects\":{},\"outcomeTextEn\":\"O\"}," +
                         "{\"labelEn\":\"B\",\"effects\":{},\"outcomeTextEn\":\"O\"}],\"designNote\":\"n\"}";
            EventsImportResult duplicate = EventsJsonImporter.ParseDecisionEvents("[" + one + "," + one + "]");
            Assert.IsTrue(duplicate.Errors.Exists(delegate (string e) { return e.Contains("Yinelenen"); }));

            string badCase = one.Replace("decision_bad_id", "Bad Id");
            EventsImportResult snake = EventsJsonImporter.ParseDecisionEvents("[" + badCase + "]");
            Assert.IsTrue(snake.Errors.Exists(delegate (string e) { return e.Contains("snake_case"); }));
        }

        [Test]
        public void BozukJsonReddedilir()
        {
            EventsJsonParseResult parsed = EventsJsonParser.Parse("{ not json");
            Assert.IsFalse(parsed.Success);
            Assert.Greater(parsed.Errors.Count, 0);
        }

        [Test]
        public void YinelenenJsonAnahtariReddedilir()
        {
            EventsJsonParseResult parsed = EventsJsonParser.Parse("{\"a\":1,\"a\":2}");
            Assert.IsFalse(parsed.Success);
            Assert.IsTrue(parsed.Errors.Exists(delegate (string e) { return e.Contains("Yinelenen anahtar"); }),
                string.Join(" | ", parsed.Errors));
        }

        [Test]
        public void DerinIcIceJsonReddedilirCokmeYok()
        {
            System.Text.StringBuilder deep = new System.Text.StringBuilder();
            for (int i = 0; i < 5000; i++) { deep.Append('['); }
            EventsJsonParseResult parsed = EventsJsonParser.Parse(deep.ToString());
            Assert.IsFalse(parsed.Success);
            Assert.IsTrue(parsed.Errors.Exists(delegate (string e) { return e.Contains("derin"); }),
                string.Join(" | ", parsed.Errors));
        }

        [Test]
        public void IzinliListeDisiAnahtarlarReddedilir()
        {
            // README attributeEffects izinli listesinde "cool" yok (dogru ad: composure).
            string coolJson = "[{\"id\":\"decision_bad\",\"category\":\"staff\",\"titleEn\":\"T\",\"portraitKey\":\"x\",\"wave\":2," +
                              "\"bodyEn\":\"B.\",\"conditions\":{},\"weight\":1,\"cooldownNights\":1," +
                              "\"choices\":[{\"labelEn\":\"A\",\"effects\":{\"attributeEffects\":{\"cool\":1}},\"outcomeTextEn\":\"O\"}," +
                              "{\"labelEn\":\"B\",\"effects\":{},\"outcomeTextEn\":\"O\"}],\"designNote\":\"n\"}]";
            EventsImportResult cool = EventsJsonImporter.ParseDecisionEvents(coolJson);
            Assert.IsTrue(cool.Errors.Exists(delegate (string e) { return e.Contains("cool"); }),
                string.Join(" | ", cool.Errors));

            // README requirements alt kumesi disinda anahtar (heatMin) reddedilir.
            string reqJson = "[{\"id\":\"decision_bad\",\"category\":\"staff\",\"titleEn\":\"T\",\"portraitKey\":\"x\",\"wave\":2," +
                             "\"bodyEn\":\"B.\",\"conditions\":{},\"weight\":1,\"cooldownNights\":1," +
                             "\"choices\":[{\"labelEn\":\"A\",\"effects\":{},\"outcomeTextEn\":\"O\",\"requirements\":{\"heatMin\":10}}," +
                             "{\"labelEn\":\"B\",\"effects\":{},\"outcomeTextEn\":\"O\"}],\"designNote\":\"n\"}]";
            EventsImportResult req = EventsJsonImporter.ParseDecisionEvents(reqJson);
            Assert.IsTrue(req.Errors.Exists(delegate (string e) { return e.Contains("heatMin"); }),
                string.Join(" | ", req.Errors));
        }

        [Test]
        public void TirmanmaHedefleriMevcutIdlereIsaretEder()
        {
            Dictionary<string, ExtendedEventDefinitionData> byId = new Dictionary<string, ExtendedEventDefinitionData>();
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                byId[definition.Id] = definition;
            }
            foreach (ExtendedEventDefinitionData definition in EventsTestHelpers.LoadDefinitions())
            {
                if (!string.IsNullOrEmpty(definition.EscalatesToEventId))
                {
                    Assert.IsTrue(byId.ContainsKey(definition.EscalatesToEventId),
                        definition.Id + " -> " + definition.EscalatesToEventId);
                }
            }
        }
    }
}
