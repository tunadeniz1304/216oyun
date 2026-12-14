using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // IEventSelector uygulanisi (saf). Secim katmani: kosul + dalga + cooldown
    // + agirlikli RNG. Zamanlama/gosterim EventManager'dadir (§6.1, §1.2).
    //
    // Feature flag: DecisionEventsEnabled varsayilan false (saf katman sozlesmesi).
    // Kapaliyken Select/RollDecisionEvents RNG tuketmeden bos doner. Dalga 2a'da
    // EventManager bayragi acar ve dalgayi 2 yapar; tier/onboarding zamanlamasi
    // DecisionNightScheduler + EventManager'dadir. Tırmanmayla gelen
    // karar kartlari bu flag'e takilmaz (EventsLifecycle dogrudan dogurur).
    // CurrentWave: oyun dalgasi Gate'i (varsayilan 1). Karar olaylarinin
    // dalgasi 2 oldugu icin flag acilsa bile dalga ilerlemeden havuza girmezler.
    // Cooldown: GameState bayragi "event_last_night_<id>" (IntValue = gosterilen
    // gece) olarak kalici tutulur; boylece kayit yuklenince de korunur.
    // Bloklama: NightNumber - lastNight < CooldownNights (0 = bekleme yok).
    public class EventsSelector : IEventSelector
    {
        public const string CooldownFlagPrefix = "event_last_night_";
        public const float DefaultInstantRollChance = 0.35f;

        public bool DecisionEventsEnabled = false;
        public int CurrentWave = 1;
        public float InstantRollChance = DefaultInstantRollChance;

        private readonly Dictionary<string, ExtendedEventDefinitionData> _registry =
            new Dictionary<string, ExtendedEventDefinitionData>();

        public EventsSelector()
        {
        }

        public EventsSelector(IEnumerable<ExtendedEventDefinitionData> extendedDefinitions)
        {
            RegisterAll(extendedDefinitions);
        }

        public void Register(ExtendedEventDefinitionData definition)
        {
            if (definition != null && !string.IsNullOrEmpty(definition.Id))
            {
                _registry[definition.Id] = definition;
            }
        }

        public void RegisterAll(IEnumerable<ExtendedEventDefinitionData> definitions)
        {
            if (definitions == null)
            {
                return;
            }
            foreach (ExtendedEventDefinitionData definition in definitions)
            {
                Register(definition);
            }
        }

        public bool TryGetRegistered(string eventId, out ExtendedEventDefinitionData definition)
        {
            definition = null;
            return !string.IsNullOrEmpty(eventId) && _registry.TryGetValue(eventId, out definition);
        }

        // --- Cooldown yardimcilari -------------------------------------------

        public static string CooldownFlagKey(string eventId)
        {
            return CooldownFlagPrefix + (eventId ?? "");
        }

        public static int GetLastShownNight(GameState state, string eventId)
        {
            FlagState flag = EventsKeyMaps.FindFlag(state, CooldownFlagKey(eventId));
            return flag == null ? -1 : flag.IntValue;
        }

        public static void MarkEventShown(GameState state, string eventId)
        {
            if (state == null || string.IsNullOrEmpty(eventId))
            {
                return;
            }
            EventsKeyMaps.SetFlag(state, CooldownFlagKey(eventId), true, state.NightNumber);
        }

        public static bool IsOnCooldown(ExtendedEventDefinitionData definition, GameState state)
        {
            if (definition == null || state == null || definition.CooldownNights <= 0)
            {
                return false;
            }
            int last = GetLastShownNight(state, definition.Id);
            if (last < 0)
            {
                return false;
            }
            return state.NightNumber - last < definition.CooldownNights;
        }

        public static bool HasActiveInstance(GameState state, string eventId)
        {
            if (state == null || state.ActiveInstantEvents == null || string.IsNullOrEmpty(eventId))
            {
                return false;
            }
            for (int i = 0; i < state.ActiveInstantEvents.Count; i++)
            {
                EventInstanceState instance = state.ActiveInstantEvents[i];
                if (instance != null && !instance.IsResolved && instance.EventDefinitionId == eventId)
                {
                    return true;
                }
            }
            return false;
        }

        // --- IEventSelector (sozlesme) ----------------------------------------

        public bool CanTrigger(EventDefinitionData definition, GameState state, IContentCatalog catalog)
        {
            if (definition == null || state == null)
            {
                return false;
            }

            ExtendedEventDefinitionData ext;
            if (TryGetRegistered(definition.Id, out ext))
            {
                return CanTrigger(ext, state, catalog, null, null);
            }

            // Registry yoksa DTO alanlariyla en-iyi-caba degerlendirme.
            if (definition.Wave > CurrentWave)
            {
                return false;
            }
            int tier = EventsKeyMaps.GetActiveTier(state);
            if (tier < definition.MinTier || tier > definition.MaxTier)
            {
                return false;
            }
            if (definition.HasRequiredFlag && definition.RequiredFlagValue &&
                !EventsKeyMaps.GetFlag(state, definition.RequiredFlagKey))
            {
                return false;
            }
            ExtendedEventDefinitionData probe = EventsDefinitionMapper.FromContractData(definition);
            if (IsOnCooldown(probe, state))
            {
                return false;
            }
            if (definition.Kind == EventKind.Instant && HasActiveInstance(state, definition.Id))
            {
                return false;
            }
            return true;
        }

        public bool CanTrigger(ExtendedEventDefinitionData definition, GameState state, IContentCatalog catalog)
        {
            return CanTrigger(definition, state, catalog, null, null);
        }

        public bool CanTrigger(
            ExtendedEventDefinitionData definition,
            GameState state,
            IContentCatalog catalog,
            NightSimulationState sim,
            EventConditionContext context)
        {
            if (definition == null || state == null)
            {
                return false;
            }
            if (definition.Wave > CurrentWave)
            {
                return false;
            }
            if (IsOnCooldown(definition, state))
            {
                return false;
            }
            if (definition.Kind == EventKind.Instant && HasActiveInstance(state, definition.Id))
            {
                return false;
            }
            return EventsConditionEvaluator.CanTrigger(definition, state, catalog, sim, context);
        }

        public EventDefinitionData SelectDecisionEvent(
            GameState state,
            IContentCatalog catalog,
            IGameRandom rng,
            IReadOnlyList<string> alreadyShownTonight)
        {
            ExtendedEventDefinitionData picked = SelectDecisionEvent(
                state, BuildExtendedList(catalog), catalog, rng, alreadyShownTonight);
            if (picked == null)
            {
                return null;
            }
            EventDefinitionData original = FindContractDefinition(catalog, picked.Id);
            return original ?? EventsDefinitionMapper.ToContractData(picked);
        }

        public IReadOnlyList<EventDefinitionData> RollInstantEvents(
            GameState state,
            NightSimulationState sim,
            IContentCatalog catalog,
            IGameRandom rng)
        {
            IReadOnlyList<ExtendedEventDefinitionData> picked =
                RollInstantEvents(state, sim, BuildExtendedList(catalog), catalog, rng, null);
            List<EventDefinitionData> result = new List<EventDefinitionData>();
            for (int i = 0; i < picked.Count; i++)
            {
                EventDefinitionData original = FindContractDefinition(catalog, picked[i].Id);
                result.Add(original ?? EventsDefinitionMapper.ToContractData(picked[i]));
            }
            return result;
        }

        // --- Extended API ------------------------------------------------------

        public ExtendedEventDefinitionData SelectDecisionEvent(
            GameState state,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog,
            IGameRandom rng,
            IReadOnlyList<string> alreadyShownTonight)
        {
            if (!DecisionEventsEnabled || rng == null)
            {
                return null;
            }
            List<ExtendedEventDefinitionData> eligible = BuildDecisionPool(state, definitions, catalog, alreadyShownTonight);
            ExtendedEventDefinitionData picked = PickWeighted(eligible, state, catalog, null, null, rng);
            if (picked != null)
            {
                MarkEventShown(state, picked.Id);
            }
            return picked;
        }

        // Gece basina 0-2 karar olayi (MASTER 1d6: 1-2 yok, 3-5 bir, 6 iki).
        public IReadOnlyList<ExtendedEventDefinitionData> RollDecisionEvents(
            GameState state,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog,
            IGameRandom rng,
            IReadOnlyList<string> alreadyShownTonight)
        {
            List<ExtendedEventDefinitionData> result = new List<ExtendedEventDefinitionData>();
            if (!DecisionEventsEnabled || rng == null || state == null)
            {
                return result;
            }

            int die = rng.NextInt(1, 7);
            int count = die >= 6 ? 2 : (die >= 3 ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                List<ExtendedEventDefinitionData> pool = BuildDecisionPool(state, definitions, catalog, alreadyShownTonight);
                for (int r = 0; r < result.Count; r++)
                {
                    pool.RemoveAll(delegate (ExtendedEventDefinitionData d) { return d.Id == result[r].Id; });
                }
                ExtendedEventDefinitionData picked = PickWeighted(pool, state, catalog, null, null, rng);
                if (picked == null)
                {
                    break;
                }
                MarkEventShown(state, picked.Id);
                result.Add(picked);
            }
            return result;
        }

        public IReadOnlyList<ExtendedEventDefinitionData> RollInstantEvents(
            GameState state,
            NightSimulationState sim,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog,
            IGameRandom rng,
            EventConditionContext context)
        {
            List<ExtendedEventDefinitionData> result = new List<ExtendedEventDefinitionData>();
            if (rng == null || state == null || definitions == null)
            {
                return result;
            }

            float chance = InstantRollChance;
            if (chance <= 0f)
            {
                return result;
            }
            if (chance < 1f && !rng.NextBool(chance))
            {
                return result;
            }

            List<ExtendedEventDefinitionData> eligible = new List<ExtendedEventDefinitionData>();
            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition == null || definition.Kind != EventKind.Instant)
                {
                    continue;
                }
                if (!CanTrigger(definition, state, catalog, sim, context))
                {
                    continue;
                }
                if (EventsConditionEvaluator.GetEffectiveWeight(definition, state, sim, context) <= 0f)
                {
                    continue;
                }
                eligible.Add(definition);
            }

            ExtendedEventDefinitionData picked = PickWeighted(eligible, state, catalog, sim, context, rng);
            if (picked != null)
            {
                MarkEventShown(state, picked.Id);
                result.Add(picked);
            }
            return result;
        }

        public IReadOnlyList<ExtendedEventDefinitionData> RollInstantEvents(
            GameState state,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog,
            IGameRandom rng)
        {
            return RollInstantEvents(state, null, definitions, catalog, rng, null);
        }

        // --- Ic yardimcilar ---------------------------------------------------

        private List<ExtendedEventDefinitionData> BuildDecisionPool(
            GameState state,
            IReadOnlyList<ExtendedEventDefinitionData> definitions,
            IContentCatalog catalog,
            IReadOnlyList<string> alreadyShownTonight)
        {
            List<ExtendedEventDefinitionData> pool = new List<ExtendedEventDefinitionData>();
            if (definitions == null || state == null)
            {
                return pool;
            }
            HashSet<string> shown = alreadyShownTonight == null
                ? new HashSet<string>()
                : new HashSet<string>(alreadyShownTonight);

            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData definition = definitions[i];
                if (definition == null || definition.Kind != EventKind.Decision)
                {
                    continue;
                }
                if (shown.Contains(definition.Id))
                {
                    continue;
                }
                if (definition.Weight <= 0f)
                {
                    continue;
                }
                if (!CanTrigger(definition, state, catalog, null, null))
                {
                    continue;
                }
                pool.Add(definition);
            }
            return pool;
        }

        // Agirlikli secim: katalog sirasi korunur, tek NextFloat tuketilir.
        private static ExtendedEventDefinitionData PickWeighted(
            IList<ExtendedEventDefinitionData> eligible,
            GameState state,
            IContentCatalog catalog,
            NightSimulationState sim,
            EventConditionContext context,
            IGameRandom rng)
        {
            if (eligible == null || eligible.Count == 0 || rng == null)
            {
                return null;
            }

            float total = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                total += EventsConditionEvaluator.GetEffectiveWeight(eligible[i], state, sim, context);
            }
            if (total <= 0f)
            {
                return null;
            }

            float roll = rng.NextFloat() * total;
            float accumulated = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                accumulated += EventsConditionEvaluator.GetEffectiveWeight(eligible[i], state, sim, context);
                if (roll < accumulated)
                {
                    return eligible[i];
                }
            }
            return eligible[eligible.Count - 1];
        }

        private List<ExtendedEventDefinitionData> BuildExtendedList(IContentCatalog catalog)
        {
            List<ExtendedEventDefinitionData> list = new List<ExtendedEventDefinitionData>();
            if (_registry.Count > 0)
            {
                foreach (KeyValuePair<string, ExtendedEventDefinitionData> pair in _registry)
                {
                    list.Add(pair.Value);
                }
                // Determinizm icin id sirasina gore sabitle (sozluk sirasi degisken).
                list.Sort(delegate (ExtendedEventDefinitionData a, ExtendedEventDefinitionData b)
                {
                    return string.CompareOrdinal(a.Id, b.Id);
                });
                return list;
            }

            if (catalog == null || catalog.EventCards == null)
            {
                return list;
            }
            for (int i = 0; i < catalog.EventCards.Count; i++)
            {
                ExtendedEventDefinitionData ext = EventsDefinitionMapper.FromContractData(catalog.EventCards[i]);
                if (ext != null)
                {
                    list.Add(ext);
                }
            }
            return list;
        }

        private static EventDefinitionData FindContractDefinition(IContentCatalog catalog, string eventId)
        {
            if (catalog == null || catalog.EventCards == null)
            {
                return null;
            }
            for (int i = 0; i < catalog.EventCards.Count; i++)
            {
                if (catalog.EventCards[i] != null && catalog.EventCards[i].Id == eventId)
                {
                    return catalog.EventCards[i];
                }
            }
            return null;
        }
    }
}
