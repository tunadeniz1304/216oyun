using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public class EventsImportResult
    {
        public List<ExtendedEventDefinitionData> Definitions = new List<ExtendedEventDefinitionData>();
        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();

        public bool Success
        {
            get { return Errors.Count == 0; }
        }
    }

    // content/events/*.json -> ExtendedEventDefinitionData saf donusumu.
    // Editor importer'i (HouseEdge.Editor) bu cekirdegi kullanir; Unity olmadan
    // dotnet testlerinde dogrulanabilir. Semaniz: content/events/README.md.
    public static class EventsJsonImporter
    {
        public const string InstantEventsFileName = "instant_events.json";
        public const string DecisionEventsFileName = "decision_events.json";

        // Anlik olaylarda JSON cooldown tasimaz; BALANCE kalibrasyonuna kadar
        // motorun varsayilan beklemesi (README: sayilar yer tutucu).
        public const int DefaultInstantCooldownNights = 3;

        private static readonly HashSet<string> ConditionKeys = new HashSet<string>(new[]
        {
            "minTier", "maxTier", "nightMin", "nightMax",
            "cashMin", "cashMax", "reputationMin", "reputationMax",
            "heatMin", "heatMax", "trustMin", "trustMax",
            "satisfactionMin", "satisfactionMax",
            "commissionerRelationMin", "commissionerRelationMax",
            "creditScoreMin", "creditScoreMax", "hasDebt",
            "requiredItems", "requiredRooms", "requiredStaffRoles",
            "requiredItemTypes", "requiredFlags", "forbiddenFlags", "requiredAttributes"
        });

        private static readonly HashSet<string> InstantConditionKeys = new HashSet<string>(new[]
        {
            "weight", "requiredStaffRolesAbsent", "requiredAnyOf", "itemDurabilityMax",
            "requiresCapacityFull", "stormyNightChanceMultiplier",
            "requiresRiggedItemInPlay", "requiresHighAlcoholSales"
        });

        private static readonly HashSet<string> EffectKeys = new HashSet<string>(new[]
        {
            "cash", "cashPercent", "reputation", "heat", "satisfaction", "trust",
            "commissionerRelation", "creditScore", "prestige", "flagsSet", "flagsCleared",
            "staffEffects", "customerEffects", "itemEffects", "venueEffects",
            "debtEffects", "attributeEffects", "rivalEffects"
        });

        public static EventsImportResult ParseInstantEvents(string json)
        {
            EventsImportResult result = new EventsImportResult();
            List<EventsJsonValue> items = ParseArrayRoot(json, result);
            if (items == null)
            {
                return result;
            }

            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue node = items[i];
                string context = "instant_events[" + i + "]";
                if (node == null || node.Kind != EventsJsonKind.Object)
                {
                    result.Errors.Add(context + ": nesne bekleniyor.");
                    continue;
                }
                CheckUnknownKeys(node, context,
                    new[] { "id", "nameEn", "iconKey", "wave", "triggerConditions", "actionLabelEn", "resolutionEffects", "escalation", "descriptionEn", "designNote" },
                    result.Errors);
                ExtendedEventDefinitionData definition = MapInstant(node, context, result);
                if (definition != null)
                {
                    result.Definitions.Add(definition);
                }
            }

            ValidateDuplicates(result.Definitions, result.Errors);
            return result;
        }

        public static EventsImportResult ParseDecisionEvents(string json)
        {
            EventsImportResult result = new EventsImportResult();
            List<EventsJsonValue> items = ParseArrayRoot(json, result);
            if (items == null)
            {
                return result;
            }

            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue node = items[i];
                string context = "decision_events[" + i + "]";
                if (node == null || node.Kind != EventsJsonKind.Object)
                {
                    result.Errors.Add(context + ": nesne bekleniyor.");
                    continue;
                }
                CheckUnknownKeys(node, context,
                    new[] { "id", "category", "titleEn", "portraitKey", "wave", "bodyEn", "conditions", "weight", "cooldownNights", "choices", "designNote" },
                    result.Errors);
                ExtendedEventDefinitionData definition = MapDecision(node, context, result);
                if (definition != null)
                {
                    result.Definitions.Add(definition);
                }
            }

            ValidateDuplicates(result.Definitions, result.Errors);
            return result;
        }

        public static EventsImportResult ParseBoth(string instantJson, string decisionJson)
        {
            EventsImportResult instant = ParseInstantEvents(instantJson);
            EventsImportResult decision = ParseDecisionEvents(decisionJson);
            EventsImportResult combined = new EventsImportResult();
            combined.Errors.AddRange(instant.Errors);
            combined.Errors.AddRange(decision.Errors);
            combined.Warnings.AddRange(instant.Warnings);
            combined.Warnings.AddRange(decision.Warnings);
            combined.Definitions.AddRange(instant.Definitions);
            combined.Definitions.AddRange(decision.Definitions);
            ValidateDuplicates(combined.Definitions, combined.Errors);
            ValidateEscalationTargets(combined.Definitions, combined.Errors);
            return combined;
        }

        public static void ValidateDuplicates(IList<ExtendedEventDefinitionData> definitions, List<string> errors)
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition == null || string.IsNullOrEmpty(definition.Id))
                {
                    continue;
                }
                if (!seen.Add(definition.Id))
                {
                    errors.Add("Yinelenen olay id: '" + definition.Id + "'.");
                }
            }
        }

        public static void ValidateEscalationTargets(IList<ExtendedEventDefinitionData> definitions, List<string> errors)
        {
            Dictionary<string, ExtendedEventDefinitionData> byId = new Dictionary<string, ExtendedEventDefinitionData>();
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i] != null && !string.IsNullOrEmpty(definitions[i].Id) && !byId.ContainsKey(definitions[i].Id))
                {
                    byId[definitions[i].Id] = definitions[i];
                }
            }

            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition == null || string.IsNullOrEmpty(definition.EscalatesToEventId))
                {
                    continue;
                }
                ExtendedEventDefinitionData target;
                if (!byId.TryGetValue(definition.EscalatesToEventId, out target))
                {
                    errors.Add(definition.Id + ": escalatesTo hedefi bulunamadı: '" + definition.EscalatesToEventId + "'.");
                }
                // Hedef turu denetlenmez: jackpot (kasa yetersizse) ve hileci
                // (yakalaninca) gibi sartli tirmanmalar her turlu hedefe aciktir.
            }
        }

        private static List<EventsJsonValue> ParseArrayRoot(string json, EventsImportResult result)
        {
            EventsJsonParseResult parsed = EventsJsonParser.Parse(json);
            if (!parsed.Success)
            {
                result.Errors.AddRange(parsed.Errors);
                return null;
            }
            if (parsed.Root == null || parsed.Root.Kind != EventsJsonKind.Array)
            {
                result.Errors.Add("Kok dizi bekleniyor.");
                return null;
            }
            return parsed.Root.ArrayValue;
        }

        private static ExtendedEventDefinitionData MapInstant(EventsJsonValue node, string context, EventsImportResult result)
        {
            ExtendedEventDefinitionData definition = new ExtendedEventDefinitionData();
            definition.Kind = EventKind.Instant;
            definition.Timing = EventSpawnTiming.DuringOpen;
            definition.CooldownNights = DefaultInstantCooldownNights;

            definition.Id = ReadRequiredString(node, "id", context, result);
            context = ContextWithId(context, definition.Id);
            definition.TitleEn = ReadRequiredString(node, "nameEn", context, result);
            definition.DescriptionEn = ReadString(node, "descriptionEn");
            definition.IconId = ReadString(node, "iconKey");
            definition.Wave = ReadInt(node, "wave", 1);
            definition.DesignNote = ReadString(node, "designNote");
            definition.ActionLabelEn = ReadRequiredString(node, "actionLabelEn", context, result);
            definition.Incident = EventsDefinitionMapper.IncidentForEventId(definition.Id);

            EventsJsonValue conditionsNode = node.Get("triggerConditions");
            if (conditionsNode == null || conditionsNode.IsNull)
            {
                result.Errors.Add(context + ": triggerConditions eksik.");
                definition.Condition = new EventConditionData();
            }
            else
            {
                definition.Condition = MapCondition(conditionsNode, context + ".triggerConditions", true, result);
                EventsJsonValue weightNode = conditionsNode.Get("weight");
                if (weightNode != null && !weightNode.IsNull)
                {
                    definition.Weight = (float)weightNode.AsNumber(1.0);
                }
                else
                {
                    result.Warnings.Add(context + ": weight yok, varsayilan 1 kullanildi.");
                    definition.Weight = 1f;
                }
            }

            ApplyTierMirror(definition);

            EventsJsonValue resolutions = node.Get("resolutionEffects");
            if (resolutions == null || resolutions.IsNull || resolutions.Kind != EventsJsonKind.Object)
            {
                result.Errors.Add(context + ": resolutionEffects eksik.");
            }
            else
            {
                CheckUnknownKeys(resolutions, context + ".resolutionEffects", new[] { "action", "ignored", "auto" }, result.Errors);
                definition.ActionEffects = MapResolution(resolutions.Get("action"), context + ".resolutionEffects.action", result);
                definition.IgnoredEffects = MapResolution(resolutions.Get("ignored"), context + ".resolutionEffects.ignored", result);
                definition.AutoEffects = MapResolution(resolutions.Get("auto"), context + ".resolutionEffects.auto", result);
                if (definition.ActionEffects == null)
                {
                    result.Errors.Add(context + ": resolutionEffects.action zorunlu.");
                }
            }

            EventsJsonValue escalation = node.Get("escalation");
            if (escalation != null && !escalation.IsNull && escalation.Kind == EventsJsonKind.Object)
            {
                CheckUnknownKeys(escalation, context + ".escalation",
                    new[] { "ignoreSeconds", "escalatesAfterNights", "escalatesToDecisionId", "escalatesToInstantId", "noteEn" }, result.Errors);
                EventsJsonValue ignoreSeconds = escalation.Get("ignoreSeconds");
                definition.EscalationSeconds = (ignoreSeconds != null && !ignoreSeconds.IsNull)
                    ? (float)ignoreSeconds.AsNumber(-1.0)
                    : -1f;
                EventsJsonValue afterNights = escalation.Get("escalatesAfterNights");
                if (afterNights != null && !afterNights.IsNull)
                {
                    definition.HasEscalatesAfterNights = true;
                    definition.EscalatesAfterNights = afterNights.AsInt(0);
                }
                string toDecision = ReadString(escalation, "escalatesToDecisionId");
                string toInstant = ReadString(escalation, "escalatesToInstantId");
                definition.EscalatesToEventId = !string.IsNullOrEmpty(toDecision) ? toDecision : toInstant;
                definition.EscalationNoteEn = ReadString(escalation, "noteEn");
            }

            bool hasCategory;
            ItemCategory category;
            GameKind gameKind;
            EventsDefinitionMapper.TargetForEventId(definition.Id, out hasCategory, out category, out gameKind);
            definition.HasTargetItemCategory = hasCategory;
            definition.TargetItemCategory = category;
            definition.TargetGameKind = gameKind;

            if (definition.AutoEffects != null)
            {
                string roleKey;
                string itemKey;
                EventsDefinitionMapper.AutoResolveForEventId(definition.Id, out roleKey, out itemKey);
                definition.AutoResolveStaffRoleKey = roleKey;
                definition.AutoResolveItemKey = itemKey;
                StaffRoleKind kind;
                if (!string.IsNullOrEmpty(roleKey) && EventsKeyMaps.TryStaffRoleKind(roleKey, out kind))
                {
                    definition.HasAutoResolveStaffRole = true;
                    definition.AutoResolveStaffRoleKind = kind;
                }
            }

            ValidateDefinition(definition, context, result);
            return definition;
        }

        private static ExtendedEventDefinitionData MapDecision(EventsJsonValue node, string context, EventsImportResult result)
        {
            ExtendedEventDefinitionData definition = new ExtendedEventDefinitionData();
            definition.Kind = EventKind.Decision;
            definition.Timing = EventSpawnTiming.BetweenNights;
            definition.Incident = IncidentKind.None;

            definition.Id = ReadRequiredString(node, "id", context, result);
            context = ContextWithId(context, definition.Id);
            definition.Category = ReadString(node, "category");
            definition.TitleEn = ReadRequiredString(node, "titleEn", context, result);
            definition.BodyEn = ReadRequiredString(node, "bodyEn", context, result);
            definition.PortraitId = ReadString(node, "portraitKey");
            definition.SpeakerNameEn = EventsDefinitionMapper.SpeakerNameForPortrait(definition.PortraitId);
            definition.Wave = ReadInt(node, "wave", 2);
            definition.DesignNote = ReadString(node, "designNote");

            EventsJsonValue weightNode = node.Get("weight");
            definition.Weight = (weightNode != null && !weightNode.IsNull) ? (float)weightNode.AsNumber(1.0) : 1f;
            EventsJsonValue cooldownNode = node.Get("cooldownNights");
            definition.CooldownNights = (cooldownNode != null && !cooldownNode.IsNull) ? cooldownNode.AsInt(0) : 0;

            EventsJsonValue conditionsNode = node.Get("conditions");
            if (conditionsNode == null || conditionsNode.IsNull)
            {
                result.Errors.Add(context + ": conditions eksik.");
                definition.Condition = new EventConditionData();
            }
            else
            {
                definition.Condition = MapCondition(conditionsNode, context + ".conditions", false, result);
            }
            ApplyTierMirror(definition);

            EventsJsonValue choicesNode = node.Get("choices");
            if (choicesNode == null || choicesNode.Kind != EventsJsonKind.Array)
            {
                result.Errors.Add(context + ": choices dizisi zorunlu.");
            }
            else
            {
                for (int i = 0; i < choicesNode.ArrayValue.Count; i++)
                {
                    EventsJsonValue choiceNode = choicesNode.ArrayValue[i];
                    string choiceContext = context + ".choices[" + i + "]";
                    if (choiceNode == null || choiceNode.Kind != EventsJsonKind.Object)
                    {
                        result.Errors.Add(choiceContext + ": nesne bekleniyor.");
                        continue;
                    }
                    CheckUnknownKeys(choiceNode, choiceContext,
                        new[] { "labelEn", "effects", "outcomeTextEn", "requirements", "successChance" }, result.Errors);
                    ExtendedEventChoiceData choice = new ExtendedEventChoiceData();
                    choice.Id = "choice_" + (i + 1).ToString();
                    choice.LabelEn = ReadRequiredString(choiceNode, "labelEn", choiceContext, result);
                    choice.OutcomeTextEn = ReadString(choiceNode, "outcomeTextEn");
                    EventsJsonValue effectsNode = choiceNode.Get("effects");
                    choice.Effects = MapBundle(effectsNode, choiceContext + ".effects", result);
                    EventsJsonValue requirementsNode = choiceNode.Get("requirements");
                    if (requirementsNode != null && !requirementsNode.IsNull)
                    {
                        choice.Requirements = MapCondition(requirementsNode, choiceContext + ".requirements", false, result, true);
                    }
                    EventsJsonValue chanceNode = choiceNode.Get("successChance");
                    if (chanceNode != null && !chanceNode.IsNull)
                    {
                        choice.HasSuccessChance = true;
                        choice.SuccessChance = (float)chanceNode.AsNumber(1.0);
                    }
                    definition.Choices.Add(choice);
                }
                if (definition.Choices.Count < 2 || definition.Choices.Count > 3)
                {
                    result.Errors.Add(context + ": karar olayi 2-3 secenek tasimali, bulunan " + definition.Choices.Count + ".");
                }
            }

            ValidateDefinition(definition, context, result);
            return definition;
        }

        private static void ApplyTierMirror(ExtendedEventDefinitionData definition)
        {
            EventConditionData condition = definition.Condition;
            definition.MinTier = (condition != null && condition.HasMinTier) ? condition.MinTier : 1;
            definition.MaxTier = (condition != null && condition.HasMaxTier) ? condition.MaxTier : 3;
        }

        private static void ValidateDefinition(ExtendedEventDefinitionData definition, string context, EventsImportResult result)
        {
            if (!IsSnakeCase(definition.Id))
            {
                result.Errors.Add(context + ": id snake_case olmali: '" + definition.Id + "'.");
            }
            if (definition.Wave < 1)
            {
                result.Errors.Add(context + ": wave >= 1 olmali.");
            }
            if (definition.Weight < 0f)
            {
                result.Errors.Add(context + ": weight negatif olamaz.");
            }
            if (definition.Kind == EventKind.Decision && definition.Weight == 0f)
            {
                result.Warnings.Add(context + ": weight 0 (havuzdan cekilmez, dogrudan tetiklenir).");
            }
        }

        private static bool IsSnakeCase(string id)
        {
            if (string.IsNullOrEmpty(id) || id[0] < 'a' || id[0] > 'z')
            {
                return false;
            }
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_';
                if (!ok)
                {
                    return false;
                }
            }
            return true;
        }

        private static EventConditionData MapCondition(EventsJsonValue node, string context, bool isInstant, EventsImportResult result, bool isRequirements = false)
        {
            EventConditionData condition = new EventConditionData();
            if (node == null || node.Kind != EventsJsonKind.Object)
            {
                result.Errors.Add(context + ": nesne bekleniyor.");
                return condition;
            }

            List<string> allowed = new List<string>(ConditionKeys);
            if (isInstant)
            {
                allowed.AddRange(InstantConditionKeys);
            }
            if (isRequirements)
            {
                // Seçim requirements alt kümesi (README): tam koşul anahtarları
                // kabul edilir ama yalnızca alt küme alanları anlamlıdır.
                allowed = new List<string>(new[]
                {
                    "requiredItems", "requiredRooms", "requiredStaffRoles",
                    "requiredFlags", "requiredAttributes", "cashMin",
                    "minTier", "maxTier", "nightMin", "nightMax", "cashMax",
                    "reputationMin", "reputationMax", "heatMin", "heatMax",
                    "trustMin", "trustMax", "satisfactionMin", "satisfactionMax",
                    "commissionerRelationMin", "commissionerRelationMax",
                    "creditScoreMin", "creditScoreMax", "hasDebt",
                    "requiredItemTypes", "forbiddenFlags"
                });
            }
            CheckUnknownKeys(node, context, allowed.ToArray(), result.Errors);

            condition.HasMinTier = ReadNullableInt(node, "minTier", out condition.MinTier);
            condition.HasMaxTier = ReadNullableInt(node, "maxTier", out condition.MaxTier);
            condition.HasNightMin = ReadNullableInt(node, "nightMin", out condition.NightMin);
            condition.HasNightMax = ReadNullableInt(node, "nightMax", out condition.NightMax);

            condition.HasCashMin = ReadNullableFloat(node, "cashMin", out condition.CashMin);
            condition.HasCashMax = ReadNullableFloat(node, "cashMax", out condition.CashMax);
            condition.HasReputationMin = ReadNullableFloat(node, "reputationMin", out condition.ReputationMin);
            condition.HasReputationMax = ReadNullableFloat(node, "reputationMax", out condition.ReputationMax);
            condition.HasHeatMin = ReadNullableFloat(node, "heatMin", out condition.HeatMin);
            condition.HasHeatMax = ReadNullableFloat(node, "heatMax", out condition.HeatMax);
            condition.HasTrustMin = ReadNullableFloat(node, "trustMin", out condition.TrustMin);
            condition.HasTrustMax = ReadNullableFloat(node, "trustMax", out condition.TrustMax);
            condition.HasSatisfactionMin = ReadNullableFloat(node, "satisfactionMin", out condition.SatisfactionMin);
            condition.HasSatisfactionMax = ReadNullableFloat(node, "satisfactionMax", out condition.SatisfactionMax);
            condition.HasCommissionerRelationMin = ReadNullableFloat(node, "commissionerRelationMin", out condition.CommissionerRelationMin);
            condition.HasCommissionerRelationMax = ReadNullableFloat(node, "commissionerRelationMax", out condition.CommissionerRelationMax);
            condition.HasCreditScoreMin = ReadNullableInt(node, "creditScoreMin", out condition.CreditScoreMin);
            condition.HasCreditScoreMax = ReadNullableInt(node, "creditScoreMax", out condition.CreditScoreMax);

            EventsJsonValue hasDebt = node.Get("hasDebt");
            if (hasDebt != null && !hasDebt.IsNull)
            {
                condition.HasDebtCondition = true;
                condition.HasDebt = hasDebt.AsBool(false);
            }

            condition.RequiredItems = ReadStringList(node, "requiredItems");
            condition.RequiredRooms = ReadStringList(node, "requiredRooms");
            condition.RequiredStaffRoles = ReadStringList(node, "requiredStaffRoles");
            condition.RequiredItemTypes = ReadStringList(node, "requiredItemTypes");
            condition.RequiredFlags = ReadStringList(node, "requiredFlags");
            condition.ForbiddenFlags = ReadStringList(node, "forbiddenFlags");
            condition.RequiredAttributes = MapAttributes(node.Get("requiredAttributes"), context + ".requiredAttributes", result);

            if (isInstant)
            {
                condition.RequiredStaffRolesAbsent = ReadStringList(node, "requiredStaffRolesAbsent");
                EventsJsonValue anyOf = node.Get("requiredAnyOf");
                if (anyOf != null && !anyOf.IsNull && anyOf.Kind == EventsJsonKind.Object)
                {
                    CheckUnknownKeys(anyOf, context + ".requiredAnyOf",
                        new[] { "requiredItems", "requiredStaffRoles", "requiredAttributes", "requiredRooms", "requiredFlags" }, result.Errors);
                    condition.RequiredAnyOf.RequiredItems = ReadStringList(anyOf, "requiredItems");
                    condition.RequiredAnyOf.RequiredRooms = ReadStringList(anyOf, "requiredRooms");
                    condition.RequiredAnyOf.RequiredStaffRoles = ReadStringList(anyOf, "requiredStaffRoles");
                    condition.RequiredAnyOf.RequiredFlags = ReadStringList(anyOf, "requiredFlags");
                    condition.RequiredAnyOf.RequiredAttributes = MapAttributes(anyOf.Get("requiredAttributes"), context + ".requiredAnyOf.requiredAttributes", result);
                }
                condition.HasItemDurabilityMax = ReadNullableInt(node, "itemDurabilityMax", out condition.ItemDurabilityMax);
                EventsJsonValue capacity = node.Get("requiresCapacityFull");
                condition.RequiresCapacityFull = capacity != null && !capacity.IsNull && capacity.AsBool(false);
                condition.HasStormyNightChanceMultiplier = ReadNullableFloat(node, "stormyNightChanceMultiplier", out condition.StormyNightChanceMultiplier);
                EventsJsonValue rigged = node.Get("requiresRiggedItemInPlay");
                condition.RequiresRiggedItemInPlay = rigged != null && !rigged.IsNull && rigged.AsBool(false);
                EventsJsonValue alcohol = node.Get("requiresHighAlcoholSales");
                condition.RequiresHighAlcoholSales = alcohol != null && !alcohol.IsNull && alcohol.AsBool(false);
            }

            return condition;
        }

        private static List<EventAttributeRequirementData> MapAttributes(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventAttributeRequirementData> attributes = new List<EventAttributeRequirementData>();
            if (node == null || node.IsNull || node.Kind != EventsJsonKind.Object)
            {
                return attributes;
            }
            for (int i = 0; i < node.ObjectKeys.Count; i++)
            {
                string key = node.ObjectKeys[i];
                if (!EventsKeyMaps.IsKnownAttributeKey(key))
                {
                    result.Errors.Add(context + ": bilinmeyen ozellik anahtari '" + key + "'.");
                    continue;
                }
                EventAttributeRequirementData requirement = new EventAttributeRequirementData();
                requirement.AttributeKey = key;
                requirement.MinValue = node.Get(key).AsInt(0);
                attributes.Add(requirement);
            }
            return attributes;
        }

        private static EventEffectBundleData MapResolution(EventsJsonValue node, string context, EventsImportResult result)
        {
            if (node == null || node.IsNull)
            {
                return null;
            }
            if (node.Kind != EventsJsonKind.Object)
            {
                result.Errors.Add(context + ": nesne veya null bekleniyor.");
                return null;
            }
            CheckUnknownKeys(node, context, new[] { "effects", "noteEn", "repairCostPercentOfItemPrice", "jackpotPayoutAmount" }, result.Errors);
            EventEffectBundleData bundle = MapBundle(node.Get("effects"), context + ".effects", result);
            bundle.NoteEn = ReadString(node, "noteEn");
            EventsJsonValue repair = node.Get("repairCostPercentOfItemPrice");
            if (repair != null && !repair.IsNull)
            {
                bundle.HasRepairCostPercentOfItemPrice = true;
                bundle.RepairCostPercentOfItemPrice = (float)repair.AsNumber(0.0);
            }
            bundle.JackpotPayoutAmountKey = ReadString(node, "jackpotPayoutAmount");
            return bundle;
        }

        private static EventEffectBundleData MapBundle(EventsJsonValue node, string context, EventsImportResult result)
        {
            EventEffectBundleData bundle = new EventEffectBundleData();
            if (node == null || node.IsNull)
            {
                return bundle;
            }
            if (node.Kind != EventsJsonKind.Object)
            {
                result.Errors.Add(context + ": efekt nesnesi bekleniyor.");
                return bundle;
            }
            CheckUnknownKeys(node, context, EffectKeys, result.Errors);

            bundle.HasCash = ReadNullableFloat(node, "cash", out bundle.Cash);
            bundle.HasCashPercent = ReadNullableFloat(node, "cashPercent", out bundle.CashPercent);
            bundle.HasReputation = ReadNullableFloat(node, "reputation", out bundle.Reputation);
            bundle.HasHeat = ReadNullableFloat(node, "heat", out bundle.Heat);
            bundle.HasSatisfaction = ReadNullableFloat(node, "satisfaction", out bundle.Satisfaction);
            bundle.HasTrust = ReadNullableFloat(node, "trust", out bundle.Trust);
            bundle.HasCommissionerRelation = ReadNullableFloat(node, "commissionerRelation", out bundle.CommissionerRelation);
            bundle.HasCreditScore = ReadNullableInt(node, "creditScore", out bundle.CreditScore);
            bundle.HasPrestige = ReadNullableInt(node, "prestige", out bundle.Prestige);

            bundle.FlagsSet = ReadStringList(node, "flagsSet");
            bundle.FlagsCleared = ReadStringList(node, "flagsCleared");
            bundle.StaffEffects = MapStaffEffects(node.Get("staffEffects"), context + ".staffEffects", result);
            bundle.CustomerEffects = MapCustomerEffects(node.Get("customerEffects"), context + ".customerEffects", result);
            bundle.ItemEffects = MapItemEffects(node.Get("itemEffects"), context + ".itemEffects", result);
            bundle.VenueEffects = MapVenueEffects(node.Get("venueEffects"), context + ".venueEffects", result);

            EventsJsonValue debt = node.Get("debtEffects");
            if (debt != null && !debt.IsNull && debt.Kind == EventsJsonKind.Object)
            {
                CheckUnknownKeys(debt, context + ".debtEffects",
                    new[] { "lender", "amount", "interestRatePercent", "durationNights" }, result.Errors);
                EventDebtEffectData debtEffect = new EventDebtEffectData();
                debtEffect.LenderKey = ReadString(debt, "lender");
                debtEffect.Amount = debt.Get("amount") != null ? debt.Get("amount").AsInt(0) : 0;
                debtEffect.InterestRatePercent = (float)(debt.Get("interestRatePercent") != null ? debt.Get("interestRatePercent").AsNumber(0.0) : 0.0);
                debtEffect.DurationNights = debt.Get("durationNights") != null ? debt.Get("durationNights").AsInt(0) : 0;
                bundle.DebtEffects = debtEffect;
            }

            EventsJsonValue attributes = node.Get("attributeEffects");
            if (attributes != null && !attributes.IsNull && attributes.Kind == EventsJsonKind.Object)
            {
                CheckUnknownKeys(attributes, context + ".attributeEffects",
                    new[] { "charisma", "streetSmarts", "composure", "cool", "cheatSkill" }, result.Errors);
                EventAttributeEffectData attributeEffect = new EventAttributeEffectData();
                attributeEffect.HasCharismaDelta = ReadNullableInt(attributes, "charisma", out attributeEffect.CharismaDelta);
                attributeEffect.HasStreetSmartsDelta = ReadNullableInt(attributes, "streetSmarts", out attributeEffect.StreetSmartsDelta);
                bool hasComposure = ReadNullableInt(attributes, "composure", out attributeEffect.ComposureDelta);
                int coolDelta;
                bool hasCool = ReadNullableInt(attributes, "cool", out coolDelta);
                if (hasCool && !hasComposure)
                {
                    attributeEffect.HasComposureDelta = true;
                    attributeEffect.ComposureDelta = coolDelta;
                }
                attributeEffect.HasCheatSkillDelta = ReadNullableInt(attributes, "cheatSkill", out attributeEffect.CheatSkillDelta);
                bundle.AttributeEffects = attributeEffect;
            }

            bundle.RivalEffects = MapRivalEffects(node.Get("rivalEffects"), context + ".rivalEffects", result);
            return bundle;
        }

        private static List<EventStaffEffectData> MapStaffEffects(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventStaffEffectData> effects = new List<EventStaffEffectData>();
            List<EventsJsonValue> items = AsArray(node, context, result);
            if (items == null)
            {
                return effects;
            }
            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue item = items[i];
                string itemContext = context + "[" + i + "]";
                CheckUnknownKeys(item, itemContext,
                    new[] { "role", "morale", "loyalty", "skill", "salaryDeltaPerNight", "employment", "fatigueDelta", "hiddenTrait" }, result.Errors);
                EventStaffEffectData effect = new EventStaffEffectData();
                effect.RoleKey = ReadString(item, "role");
                effect.Employment = ReadString(item, "employment");
                effect.HasMoraleDelta = ReadNullableInt(item, "morale", out effect.MoraleDelta);
                effect.HasLoyaltyDelta = ReadNullableInt(item, "loyalty", out effect.LoyaltyDelta);
                effect.HasSkillDelta = ReadNullableInt(item, "skill", out effect.SkillDelta);
                effect.HasSalaryDeltaPerNight = ReadNullableInt(item, "salaryDeltaPerNight", out effect.SalaryDeltaPerNight);
                effect.HasFatigueDelta = ReadNullableInt(item, "fatigueDelta", out effect.FatigueDelta);
                effect.HiddenTraitKey = ReadString(item, "hiddenTrait");
                effects.Add(effect);
            }
            return effects;
        }

        private static List<EventCustomerEffectData> MapCustomerEffects(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventCustomerEffectData> effects = new List<EventCustomerEffectData>();
            List<EventsJsonValue> items = AsArray(node, context, result);
            if (items == null)
            {
                return effects;
            }
            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue item = items[i];
                string itemContext = context + "[" + i + "]";
                CheckUnknownKeys(item, itemContext,
                    new[] { "customerRef", "archetype", "banned", "becomesRegular", "vipStatus", "debtIouAmount" }, result.Errors);
                EventCustomerEffectData effect = new EventCustomerEffectData();
                effect.CustomerRef = ReadString(item, "customerRef");
                effect.ArchetypeKey = ReadString(item, "archetype");
                EventsJsonValue banned = item.Get("banned");
                if (banned != null && !banned.IsNull) { effect.HasBanned = true; effect.Banned = banned.AsBool(false); }
                EventsJsonValue regular = item.Get("becomesRegular");
                if (regular != null && !regular.IsNull) { effect.HasBecomesRegular = true; effect.BecomesRegular = regular.AsBool(false); }
                EventsJsonValue vip = item.Get("vipStatus");
                if (vip != null && !vip.IsNull) { effect.HasVipStatus = true; effect.VipStatus = vip.AsBool(false); }
                effect.HasDebtIouAmount = ReadNullableInt(item, "debtIouAmount", out effect.DebtIouAmount);
                effects.Add(effect);
            }
            return effects;
        }

        private static List<EventItemEffectData> MapItemEffects(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventItemEffectData> effects = new List<EventItemEffectData>();
            List<EventsJsonValue> items = AsArray(node, context, result);
            if (items == null)
            {
                return effects;
            }
            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue item = items[i];
                string itemContext = context + "[" + i + "]";
                CheckUnknownKeys(item, itemContext,
                    new[] { "itemKey", "itemType", "count", "quality", "durabilityDelta", "broken", "calibrated", "skewed", "stolenOrigin", "acquired" }, result.Errors);
                EventItemEffectData effect = new EventItemEffectData();
                effect.ItemKey = ReadString(item, "itemKey");
                effect.ItemTypeKey = ReadString(item, "itemType");
                effect.HasCount = ReadNullableInt(item, "count", out effect.Count);
                effect.QualityKey = ReadString(item, "quality");
                effect.HasDurabilityDelta = ReadNullableInt(item, "durabilityDelta", out effect.DurabilityDelta);
                ReadNullableBool(item, "broken", out effect.HasBroken, out effect.Broken);
                ReadNullableBool(item, "calibrated", out effect.HasCalibrated, out effect.Calibrated);
                ReadNullableBool(item, "skewed", out effect.HasSkewed, out effect.Skewed);
                ReadNullableBool(item, "stolenOrigin", out effect.HasStolenOrigin, out effect.StolenOrigin);
                ReadNullableBool(item, "acquired", out effect.HasAcquired, out effect.Acquired);
                effects.Add(effect);
            }
            return effects;
        }

        private static List<EventVenueEffectData> MapVenueEffects(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventVenueEffectData> effects = new List<EventVenueEffectData>();
            List<EventsJsonValue> items = AsArray(node, context, result);
            if (items == null)
            {
                return effects;
            }
            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue item = items[i];
                string itemContext = context + "[" + i + "]";
                CheckUnknownKeys(item, itemContext,
                    new[] { "roomKey", "venueKey", "attractionDelta", "comfortDelta", "cleanlinessDelta", "rentDeltaPerNight", "roomClosedTonight", "owned", "securityDelta" }, result.Errors);
                EventVenueEffectData effect = new EventVenueEffectData();
                effect.RoomKey = ReadString(item, "roomKey");
                effect.VenueKey = ReadString(item, "venueKey");
                effect.HasAttractionDelta = ReadNullableInt(item, "attractionDelta", out effect.AttractionDelta);
                effect.HasComfortDelta = ReadNullableInt(item, "comfortDelta", out effect.ComfortDelta);
                effect.HasSecurityDelta = ReadNullableInt(item, "securityDelta", out effect.SecurityDelta);
                effect.HasCleanlinessDelta = ReadNullableInt(item, "cleanlinessDelta", out effect.CleanlinessDelta);
                effect.HasRentDeltaPerNight = ReadNullableInt(item, "rentDeltaPerNight", out effect.RentDeltaPerNight);
                ReadNullableBool(item, "roomClosedTonight", out effect.HasRoomClosedTonight, out effect.RoomClosedTonight);
                ReadNullableBool(item, "owned", out effect.HasOwned, out effect.Owned);
                effects.Add(effect);
            }
            return effects;
        }

        private static List<EventRivalEffectData> MapRivalEffects(EventsJsonValue node, string context, EventsImportResult result)
        {
            List<EventRivalEffectData> effects = new List<EventRivalEffectData>();
            List<EventsJsonValue> items = AsArray(node, context, result);
            if (items == null)
            {
                return effects;
            }
            for (int i = 0; i < items.Count; i++)
            {
                EventsJsonValue item = items[i];
                string itemContext = context + "[" + i + "]";
                CheckUnknownKeys(item, itemContext,
                    new[] { "rivalKey", "reputationDelta", "attractionDelta", "relationDelta" }, result.Errors);
                EventRivalEffectData effect = new EventRivalEffectData();
                effect.RivalKey = ReadString(item, "rivalKey");
                effect.HasReputationDelta = ReadNullableFloat(item, "reputationDelta", out effect.ReputationDelta);
                effect.HasAttractionDelta = ReadNullableFloat(item, "attractionDelta", out effect.AttractionDelta);
                effect.HasRelationDelta = ReadNullableInt(item, "relationDelta", out effect.RelationDelta);
                effects.Add(effect);
            }
            return effects;
        }

        private static List<EventsJsonValue> AsArray(EventsJsonValue node, string context, EventsImportResult result)
        {
            if (node == null || node.IsNull)
            {
                return new List<EventsJsonValue>();
            }
            if (node.Kind != EventsJsonKind.Array)
            {
                result.Errors.Add(context + ": dizi bekleniyor.");
                return null;
            }
            return node.ArrayValue;
        }

        private static void CheckUnknownKeys(EventsJsonValue node, string context, IEnumerable<string> allowedKeys, List<string> errors)
        {
            if (node == null || node.Kind != EventsJsonKind.Object)
            {
                return;
            }
            HashSet<string> allowed = new HashSet<string>(allowedKeys);
            for (int i = 0; i < node.ObjectKeys.Count; i++)
            {
                string key = node.ObjectKeys[i];
                if (!allowed.Contains(key))
                {
                    errors.Add(context + ": bilinmeyen anahtar '" + key + "'.");
                }
            }
        }

        private static string ContextWithId(string context, string id)
        {
            return string.IsNullOrEmpty(id) ? context : context + "(" + id + ")";
        }

        private static string ReadString(EventsJsonValue node, string key)
        {
            EventsJsonValue value = node == null ? null : node.Get(key);
            if (value == null || value.IsNull)
            {
                return "";
            }
            return value.AsString("");
        }

        private static string ReadRequiredString(EventsJsonValue node, string key, string context, EventsImportResult result)
        {
            string value = ReadString(node, key);
            if (string.IsNullOrEmpty(value))
            {
                result.Errors.Add(context + ": '" + key + "' zorunlu ve bos olamaz.");
            }
            return value;
        }

        private static int ReadInt(EventsJsonValue node, string key, int fallback)
        {
            EventsJsonValue value = node == null ? null : node.Get(key);
            return (value != null && !value.IsNull) ? value.AsInt(fallback) : fallback;
        }

        private static bool ReadNullableInt(EventsJsonValue node, string key, out int value)
        {
            value = 0;
            EventsJsonValue raw = node == null ? null : node.Get(key);
            if (raw == null || raw.IsNull)
            {
                return false;
            }
            value = raw.AsInt(0);
            return true;
        }

        private static bool ReadNullableFloat(EventsJsonValue node, string key, out float value)
        {
            value = 0f;
            EventsJsonValue raw = node == null ? null : node.Get(key);
            if (raw == null || raw.IsNull)
            {
                return false;
            }
            value = (float)raw.AsNumber(0.0);
            return true;
        }

        private static void ReadNullableBool(EventsJsonValue node, string key, out bool has, out bool value)
        {
            has = false;
            value = false;
            EventsJsonValue raw = node == null ? null : node.Get(key);
            if (raw == null || raw.IsNull)
            {
                return;
            }
            has = true;
            value = raw.AsBool(false);
        }

        private static List<string> ReadStringList(EventsJsonValue node, string key)
        {
            EventsJsonValue value = node == null ? null : node.Get(key);
            if (value == null || value.IsNull)
            {
                return new List<string>();
            }
            return value.AsStringList();
        }
    }
}
