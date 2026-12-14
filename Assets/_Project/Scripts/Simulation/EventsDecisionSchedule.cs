using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Gece içinde belirli bir tamamlanmış aralık (dilim) sonunda açılması planlanan karar kartı.</summary>
    public class ScheduledDecisionCard
    {
        public ExtendedEventDefinitionData Definition = null;
        public int TriggerInterval = 0;
    }

    /// <summary>
    /// Dalga 2a karar kartı zamanlaması (saf). Gece başında 0-2 kart seçilir
    /// (zar <see cref="EventsSelector.RollDecisionEvents"/>'tedir); her kart
    /// gece ortasına yayılmış dilim aralıklarında açılır: tek kart 2. aralığın
    /// sonunda (4 dilimlik gecede tam ortası), iki kart 1. ve 3. aralığın
    /// sonunda. Aralık süresi EventManager'da gece dilimi süresidir; gece
    /// seçim anında durur, kart seçilince kaldığı yerden sürer.
    ///
    /// Onboarding muafiyeti: oyuncunun ilk 2 mekân gecesinde karar kartı
    /// planlanmaz (yalnızca tier &gt;= 1 mekânda, sokakta hiç). Tamamlanan
    /// mekân gecesi sayısı kalıcı bir bayrakta tutulur; NightFlow mekân
    /// gecesini kapatırken artırır. Özellik öncesi kayıtlarda bayrak yoktur:
    /// sayı 0 sayılır, yani oyuncu iki muafiyet gecesi daha görür (güvenli taraf).
    /// </summary>
    public class DecisionNightScheduler
    {
        public const int OnboardingVenueNights = 2;
        public const string VenueNightsCompletedFlagKey = "venue_nights_completed";

        private readonly List<ScheduledDecisionCard> _planned = new List<ScheduledDecisionCard>();

        public IReadOnlyList<ScheduledDecisionCard> Planned
        {
            get { return _planned; }
        }

        public int RemainingCount
        {
            get { return _planned.Count; }
        }

        public void Clear()
        {
            _planned.Clear();
        }

        /// <summary>Seçilen kartları gece aralıklarına yerleştirir (en fazla 2).</summary>
        public void PlanTonight(IReadOnlyList<ExtendedEventDefinitionData> picks)
        {
            _planned.Clear();
            if (picks == null)
            {
                return;
            }
            List<int> triggers = TriggerIntervalsForCount(picks.Count);
            for (int i = 0; i < picks.Count && i < triggers.Count; i++)
            {
                if (picks[i] == null)
                {
                    continue;
                }
                ScheduledDecisionCard card = new ScheduledDecisionCard();
                card.Definition = picks[i];
                card.TriggerInterval = triggers[i];
                _planned.Add(card);
            }
        }

        /// <summary>Tetik aralığı dolmuş sıradaki kartı çıkarır; yoksa false döner.</summary>
        public bool TryTakeDue(int completedIntervals, out ExtendedEventDefinitionData definition)
        {
            definition = null;
            if (_planned.Count == 0 || _planned[0].TriggerInterval > completedIntervals)
            {
                return false;
            }
            definition = _planned[0].Definition;
            _planned.RemoveAt(0);
            return definition != null;
        }

        /// <summary>Gece başına kart sayısı → açılış aralıkları (MASTER 1d6: 0/1/2 kart).</summary>
        public static List<int> TriggerIntervalsForCount(int count)
        {
            List<int> triggers = new List<int>();
            if (count >= 2)
            {
                triggers.Add(1);
                triggers.Add(3);
            }
            else if (count == 1)
            {
                triggers.Add(2);
            }
            return triggers;
        }

        // --- Onboarding / mekân gecesi sayacı --------------------------------

        public static int GetVenueNightsCompleted(GameState state)
        {
            FlagState flag = EventsKeyMaps.FindFlag(state, VenueNightsCompletedFlagKey);
            return flag == null ? 0 : Math.Max(0, flag.IntValue);
        }

        public static void MarkVenueNightCompleted(GameState state)
        {
            if (state == null)
            {
                return;
            }
            EventsKeyMaps.SetFlag(state, VenueNightsCompletedFlagKey, true, GetVenueNightsCompleted(state) + 1);
        }

        /// <summary>İlk 2 mekân gecesi tamamlanmadıysa karar kartı planlanmaz.</summary>
        public static bool IsOnboardingExempt(GameState state)
        {
            return GetVenueNightsCompleted(state) < OnboardingVenueNights;
        }

        /// <summary>Bu gece karar kartı planlanabilir mi: tier &gt;= 1 mekân ve onboarding sonrası.</summary>
        public static bool CanScheduleTonight(GameState state)
        {
            if (state == null)
            {
                return false;
            }
            if (EventsKeyMaps.GetActiveTier(state) < 1)
            {
                return false;
            }
            return !IsOnboardingExempt(state);
        }

        // --- Gece raporu verisi ------------------------------------------------

        /// <summary>
        /// Çözülen bir karar seçimini gece raporuna gidecek veriye işler
        /// (HC rapor satırını bu kayıtlardan basar; HUD/Toast bu paketin dışında).
        /// </summary>
        public static DecisionResolutionState RecordResolution(
            GameState state,
            ExtendedEventDefinitionData definition,
            ExtendedEventChoiceData choice)
        {
            if (state == null || definition == null || choice == null)
            {
                return null;
            }
            if (state.TonightPlan == null)
            {
                state.TonightPlan = new NightPlanState();
            }
            if (state.TonightPlan.DecisionResolutionsTonight == null)
            {
                state.TonightPlan.DecisionResolutionsTonight = new List<DecisionResolutionState>();
            }
            DecisionResolutionState record = new DecisionResolutionState();
            record.EventId = definition.Id ?? "";
            record.ChoiceId = choice.Id ?? "";
            record.TitleEn = definition.TitleEn ?? "";
            record.ChoiceLabelEn = choice.LabelEn ?? "";
            record.OutcomeTextEn = choice.OutcomeTextEn ?? "";
            state.TonightPlan.DecisionResolutionsTonight.Add(record);
            return record;
        }

        /// <summary>Bu gecenin karar kayıtlarını kesinleşen gece raporuna kopyalar.</summary>
        public static void CopyResolutionsToReport(GameState state, NightReport report)
        {
            if (state == null || report == null)
            {
                return;
            }
            report.DecisionResolutions = new List<DecisionResolutionState>();
            NightPlanState plan = state.TonightPlan;
            if (plan == null || plan.DecisionResolutionsTonight == null)
            {
                return;
            }
            for (int i = 0; i < plan.DecisionResolutionsTonight.Count; i++)
            {
                DecisionResolutionState record = plan.DecisionResolutionsTonight[i];
                if (record != null)
                {
                    report.DecisionResolutions.Add(record);
                }
            }
        }
    }
}
