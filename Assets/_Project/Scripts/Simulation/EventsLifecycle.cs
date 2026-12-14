using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public enum EventsResolutionKind
    {
        Action = 0,
        Ignored = 1,
        Auto = 2,
        Choice = 3
    }

    public enum EventsTickOutcome
    {
        None = 0,
        EscalatedToInstant = 1,
        EscalatedToDecision = 2
    }

    public class EventsResolutionResult
    {
        public bool Success = false;
        public EventsResolutionKind Kind = EventsResolutionKind.Action;
        public string EventId = "";
        public string ChoiceId = "";
        public string OutcomeTextEn = "";
        public string ReasonCode = "";
        public bool ShouldEscalateImmediate = false;
        public string EscalationTargetId = "";
        public EventInstanceState Instance = null;
    }

    public class EventsTickResult
    {
        public EventsTickOutcome Outcome = EventsTickOutcome.None;
        public EventInstanceState SourceInstance = null;
        public ExtendedEventDefinitionData TargetDefinition = null;
        public EventInstanceState SpawnedInstance = null;
        public EventsResolutionResult Resolution = null;
    }

    // Saf olay yasam dongusu: dogurma, oto-cozum, aksiyon/ihmal/secim cozumu,
    // saniye ve gece bazli tirmanma. Zamanlama (tick surusu) ve UI EventManager'da.
    // InstanceId'ler deterministiktir: "<eventId>_<night>_<n>".
    public static class EventsLifecycle
    {
        public const string EscalationSinceFlagPrefix = "event_escalation_since_";

        public static EventInstanceState CreateInstance(
            ExtendedEventDefinitionData definition,
            GameState state,
            int sliceIndex,
            string targetPlacementId,
            string targetStaffId,
            string targetRoomInstanceId)
        {
            if (definition == null || state == null)
            {
                return null;
            }
            if (state.ActiveInstantEvents == null)
            {
                state.ActiveInstantEvents = new List<EventInstanceState>();
            }

            EventInstanceState instance = new EventInstanceState();
            instance.InstanceId = BuildInstanceId(state, definition.Id);
            instance.EventDefinitionId = definition.Id;
            instance.Kind = definition.Kind;
            instance.Incident = definition.Incident;
            instance.SpawnedNight = state.NightNumber;
            instance.SpawnedSliceIndex = sliceIndex;
            instance.SecondsToEscalate = definition.EscalationSeconds;
            instance.EscalatesToEventId = definition.EscalatesToEventId ?? "";
            instance.TargetPlacementId = targetPlacementId ?? "";
            instance.TargetStaffId = targetStaffId ?? "";
            instance.TargetRoomInstanceId = targetRoomInstanceId ?? "";
            instance.IsResolved = false;
            instance.AutoHandledBy = "";

            if (definition.Kind == EventKind.Instant)
            {
                state.ActiveInstantEvents.Add(instance);
            }
            else
            {
                SpawnDecision(definition, state, instance);
            }
            return instance;
        }

        public static EventInstanceState SpawnDecision(ExtendedEventDefinitionData definition, GameState state)
        {
            if (definition == null || state == null)
            {
                return null;
            }
            EventInstanceState instance = new EventInstanceState();
            instance.InstanceId = BuildInstanceId(state, definition.Id);
            instance.EventDefinitionId = definition.Id;
            instance.Kind = EventKind.Decision;
            instance.Incident = definition.Incident;
            instance.SpawnedNight = state.NightNumber;
            instance.SpawnedSliceIndex = 0;
            instance.SecondsToEscalate = -1f;
            instance.EscalatesToEventId = "";
            instance.IsResolved = false;
            SpawnDecision(definition, state, instance);
            return instance;
        }

        private static void SpawnDecision(ExtendedEventDefinitionData definition, GameState state, EventInstanceState instance)
        {
            // Bekleyen kart tekildir (Contracts). Doluysa cagiran (manager)
            // kuyruga alir; burada ustune yazilmaz.
            if (string.IsNullOrEmpty(state.PendingDecisionEventId))
            {
                state.PendingDecisionEventId = definition.Id;
                state.PendingDecisionEventInstanceId = instance.InstanceId;
            }
        }

        public static string BuildInstanceId(GameState state, string eventId)
        {
            string prefix = (eventId ?? "") + "_" + (state == null ? 0 : state.NightNumber) + "_";
            int suffix = 1;
            string candidate = prefix + suffix;
            while (InstanceIdExists(state, candidate))
            {
                suffix++;
                candidate = prefix + suffix;
            }
            return candidate;
        }

        private static bool InstanceIdExists(GameState state, string instanceId)
        {
            if (state == null)
            {
                return false;
            }
            if (state.PendingDecisionEventInstanceId == instanceId)
            {
                return true;
            }
            if (state.ActiveInstantEvents != null)
            {
                for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
                {
                    EventInstanceState instance = state.ActiveInstantEvents[i];
                    if (instance != null && instance.InstanceId == instanceId)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool IsResolved(EventInstanceState instance)
        {
            return instance == null || instance.IsResolved;
        }

        public static void RemoveFromActive(GameState state, EventInstanceState instance)
        {
            if (state == null || instance == null || state.ActiveInstantEvents == null)
            {
                return;
            }
            state.ActiveInstantEvents.Remove(instance);
        }

        private static EventsEffectContext BuildContext(GameState state, EventInstanceState instance, IContentCatalog catalog)
        {
            EventsEffectContext context = new EventsEffectContext();
            context.Catalog = catalog;
            if (instance != null)
            {
                context.TargetPlacementId = instance.TargetPlacementId ?? "";
                context.TargetStaffId = instance.TargetStaffId ?? "";
                context.TargetRoomInstanceId = instance.TargetRoomInstanceId ?? "";
            }
            return context;
        }

        public static bool TryAutoResolve(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog)
        {
            if (instance == null || definition == null || state == null || applier == null ||
                instance.IsResolved || definition.AutoEffects == null)
            {
                return false;
            }

            string handledBy = "";
            bool hasStaffCriterion = definition.HasAutoResolveStaffRole || !string.IsNullOrEmpty(definition.AutoResolveStaffRoleKey);
            bool hasItemCriterion = !string.IsNullOrEmpty(definition.AutoResolveItemKey);

            if (hasStaffCriterion)
            {
                string roleKey = !string.IsNullOrEmpty(definition.AutoResolveStaffRoleKey)
                    ? definition.AutoResolveStaffRoleKey
                    : EventsKeyMaps.StaffRoleKey(definition.AutoResolveStaffRoleKind);
                if (EventsKeyMaps.FindStaffOnDuty(state, roleKey) != null)
                {
                    handledBy = roleKey;
                }
            }
            if (string.IsNullOrEmpty(handledBy) && hasItemCriterion)
            {
                if (HasItemByKeyFuzzy(state, definition.AutoResolveItemKey, catalog))
                {
                    handledBy = definition.AutoResolveItemKey;
                }
            }
            if (string.IsNullOrEmpty(handledBy))
            {
                return false;
            }

            applier.ApplyBundle(state, definition.AutoEffects, BuildContext(state, instance, catalog));
            instance.AutoHandledBy = handledBy;
            instance.IsResolved = true;
            RemoveFromActive(state, instance);
            return true;
        }

        private static bool HasItemByKeyFuzzy(GameState state, string itemKey, IContentCatalog catalog)
        {
            foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
            {
                if (EventsKeyMaps.ItemKeyMatches(placement, itemKey, catalog))
                {
                    return true;
                }
                if (!string.IsNullOrEmpty(placement.ItemDefinitionId) &&
                    placement.ItemDefinitionId.IndexOf(itemKey, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static EventsResolutionResult ResolveAction(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog)
        {
            return ResolveAction(instance, definition, state, applier, catalog, 0, false);
        }

        public static EventsResolutionResult ResolveAction(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog,
            int jackpotPayoutAmount,
            bool hasJackpotPayoutAmount)
        {
            EventsResolutionResult result = new EventsResolutionResult();
            result.Kind = EventsResolutionKind.Action;
            if (instance == null || definition == null || state == null || applier == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }
            result.EventId = definition.Id;
            result.Instance = instance;
            if (instance.IsResolved)
            {
                result.ReasonCode = "already_resolved";
                return result;
            }

            bool bundleHasJackpot = definition.ActionEffects != null &&
                                     !string.IsNullOrWhiteSpace(definition.ActionEffects.JackpotPayoutAmountKey);
            if (bundleHasJackpot && hasJackpotPayoutAmount &&
                state.Resources.Cash < jackpotPayoutAmount &&
                !string.IsNullOrEmpty(definition.EscalatesToEventId))
            {
                instance.IsResolved = true;
                RemoveFromActive(state, instance);
                result.Success = false;
                result.ShouldEscalateImmediate = true;
                result.EscalationTargetId = definition.EscalatesToEventId;
                result.ReasonCode = "jackpot_cannot_pay";
                return result;
            }

            EventsEffectContext context = BuildContext(state, instance, catalog);
            context.HasJackpotPayoutAmount = hasJackpotPayoutAmount;
            context.JackpotPayoutAmount = jackpotPayoutAmount;
            if (definition.ActionEffects != null)
            {
                applier.ApplyBundle(state, definition.ActionEffects, context);
            }
            instance.IsResolved = true;
            RemoveFromActive(state, instance);
            EventsSelector.MarkEventShown(state, definition.Id);
            result.Success = true;
            return result;
        }

        public static EventsResolutionResult ResolveIgnored(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog)
        {
            EventsResolutionResult result = new EventsResolutionResult();
            result.Kind = EventsResolutionKind.Ignored;
            if (instance == null || definition == null || state == null || applier == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }
            result.EventId = definition.Id;
            result.Instance = instance;
            if (instance.IsResolved)
            {
                result.ReasonCode = "already_resolved";
                return result;
            }

            if (definition.IgnoredEffects != null)
            {
                applier.ApplyBundle(state, definition.IgnoredEffects, BuildContext(state, instance, catalog));
            }
            if (definition.HasEscalatesAfterNights)
            {
                MarkIgnoredForEscalation(state, definition);
            }
            instance.IsResolved = true;
            RemoveFromActive(state, instance);
            EventsSelector.MarkEventShown(state, definition.Id);
            result.Success = true;
            return result;
        }

        public static void MarkIgnoredForEscalation(GameState state, ExtendedEventDefinitionData definition)
        {
            if (state == null || definition == null)
            {
                return;
            }
            EventsKeyMaps.SetFlag(state, EscalationSinceFlagPrefix + definition.Id, true, state.NightNumber);
        }

        // Anlik sigortasi dolan olayi tirmandirir: once ihmal efektleri,
        // sonra hedef instance (anlik -> aktif liste, karar -> bekleyen kart).
        public static EventsTickResult Tick(
            EventInstanceState instance,
            ExtendedEventDefinitionData definition,
            ExtendedEventDefinitionData escalationTarget,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog,
            float deltaSeconds)
        {
            EventsTickResult result = new EventsTickResult();
            result.SourceInstance = instance;
            if (instance == null || definition == null || state == null || applier == null ||
                instance.IsResolved || instance.SecondsToEscalate < 0f)
            {
                return result;
            }

            instance.SecondsToEscalate -= deltaSeconds;
            if (instance.SecondsToEscalate > 0f)
            {
                return result;
            }

            result.Resolution = ResolveIgnored(instance, definition, state, applier, catalog);
            result.TargetDefinition = escalationTarget;
            if (escalationTarget == null || string.IsNullOrEmpty(definition.EscalatesToEventId))
            {
                return result;
            }

            if (escalationTarget.Kind == EventKind.Instant)
            {
                result.SpawnedInstance = CreateInstance(
                    escalationTarget, state, instance.SpawnedSliceIndex,
                    instance.TargetPlacementId, instance.TargetStaffId, instance.TargetRoomInstanceId);
                result.Outcome = EventsTickOutcome.EscalatedToInstant;
            }
            else
            {
                result.SpawnedInstance = SpawnDecision(escalationTarget, state);
                result.SpawnedInstance.TargetPlacementId = instance.TargetPlacementId ?? "";
                result.SpawnedInstance.TargetStaffId = instance.TargetStaffId ?? "";
                result.SpawnedInstance.TargetRoomInstanceId = instance.TargetRoomInstanceId ?? "";
                result.Outcome = EventsTickOutcome.EscalatedToDecision;
            }
            return result;
        }

        // Gece bazli tirmanma (or. instant_roulette_wheel_drifting -> 3 gece
        // sonra decision_roulette_wheel_skewed). Hedefin kosullari tutmazsa
        // izleme bayragi korunur, sonraki gecede yeniden denenir.
        public static List<EventInstanceState> CollectNightEscalations(
            GameState state,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog)
        {
            List<EventInstanceState> spawned = new List<EventInstanceState>();
            if (state == null || definitions == null)
            {
                return spawned;
            }

            Dictionary<string, ExtendedEventDefinitionData> byId = new Dictionary<string, ExtendedEventDefinitionData>();
            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition != null && !string.IsNullOrEmpty(definition.Id) && !byId.ContainsKey(definition.Id))
                {
                    byId[definition.Id] = definition;
                }
            }

            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition == null || !definition.HasEscalatesAfterNights ||
                    string.IsNullOrEmpty(definition.EscalatesToEventId))
                {
                    continue;
                }
                string sinceKey = EscalationSinceFlagPrefix + definition.Id;
                FlagState since = EventsKeyMaps.FindFlag(state, sinceKey);
                if (since == null || !since.BoolValue)
                {
                    continue;
                }
                if (state.NightNumber - since.IntValue < definition.EscalatesAfterNights)
                {
                    continue;
                }

                ExtendedEventDefinitionData target;
                if (!byId.TryGetValue(definition.EscalatesToEventId, out target))
                {
                    continue;
                }
                if (!EventsConditionEvaluator.CanTrigger(target, state, catalog, null, null))
                {
                    continue;
                }

                EventsKeyMaps.ClearFlag(state, sinceKey);
                EventInstanceState instance = target.Kind == EventKind.Instant
                    ? CreateInstance(target, state, 0, "", "", "")
                    : SpawnDecision(target, state);
                if (instance != null)
                {
                    spawned.Add(instance);
                }
            }
            return spawned;
        }

        public static ExtendedEventChoiceData FindChoice(ExtendedEventDefinitionData definition, string choiceId)
        {
            if (definition == null || definition.Choices == null || string.IsNullOrEmpty(choiceId))
            {
                return null;
            }
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                ExtendedEventChoiceData choice = definition.Choices[i];
                if (choice != null && choice.Id == choiceId)
                {
                    return choice;
                }
            }
            return null;
        }

        public static EventsResolutionResult ResolveChoice(
            ExtendedEventDefinitionData definition,
            ExtendedEventChoiceData choice,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog)
        {
            EventsResolutionResult result = new EventsResolutionResult();
            result.Kind = EventsResolutionKind.Choice;
            if (definition == null || choice == null || state == null || applier == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }
            result.EventId = definition.Id;
            result.ChoiceId = choice.Id ?? "";
            result.OutcomeTextEn = choice.OutcomeTextEn ?? "";

            if (!EventsConditionEvaluator.CanUseChoice(choice, state, catalog))
            {
                result.ReasonCode = "choice_requirement_unmet";
                return result;
            }

            EventsEffectContext context = new EventsEffectContext();
            context.Catalog = catalog;
            applier.ApplyBundle(state, choice.Effects, context);
            EventsSelector.MarkEventShown(state, definition.Id);
            result.Success = true;
            return result;
        }

        public static EventsResolutionResult ResolveChoiceById(
            ExtendedEventDefinitionData definition,
            string choiceId,
            GameState state,
            EventsEffectApplier applier,
            IContentCatalog catalog)
        {
            ExtendedEventChoiceData choice = FindChoice(definition, choiceId);
            if (choice == null)
            {
                EventsResolutionResult result = new EventsResolutionResult();
                result.Kind = EventsResolutionKind.Choice;
                result.EventId = definition == null ? "" : definition.Id;
                result.ChoiceId = choiceId ?? "";
                result.ReasonCode = "choice_not_found";
                return result;
            }
            return ResolveChoice(definition, choice, state, applier, catalog);
        }
    }
}
