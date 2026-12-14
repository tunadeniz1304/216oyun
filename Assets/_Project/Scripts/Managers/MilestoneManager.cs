using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Milestone / kariyer özeti iskeleti: saf MilestoneEvaluator + CareerSummaryBuilder
    /// sarmalayıcısı. Aktif hedef listesi HUD (WP8) tarafından buradan okunur.
    /// </summary>
    public class MilestoneManager : MonoBehaviour
    {
        private MilestoneEvaluator evaluator = new MilestoneEvaluator();

        public MilestoneEvaluator Evaluator
        {
            get { return evaluator; }
            set { evaluator = value ?? new MilestoneEvaluator(); }
        }

        public event Action<MilestoneCompletionInfo> MilestoneCompleted;
        public event Action<string> ToastRequested;

        public IReadOnlyList<MilestoneCompletionInfo> Evaluate(GameState state, IContentCatalog catalog)
        {
            IReadOnlyList<MilestoneCompletionInfo> completions = evaluator.Evaluate(state, catalog);
            foreach (MilestoneCompletionInfo info in completions)
            {
                if (MilestoneCompleted != null) MilestoneCompleted(info);
                MilestoneDefinitionData def;
                if (catalog != null && info != null && catalog.TryGetMilestone(info.MilestoneId, out def) && def != null)
                {
                    if (ToastRequested != null) ToastRequested("Milestone complete: " + def.DisplayNameEn);
                }
            }
            return completions;
        }

        public IReadOnlyList<MilestoneDefinitionData> GetActiveGoals(GameState state, IContentCatalog catalog)
        {
            return evaluator.SelectActiveGoals(state, catalog);
        }

        /// <summary>Şehir haritası CITY MILESTONES kartı için salt okunur özet (ham ID yok).</summary>
        public IReadOnlyList<MilestoneCardEntry> GetCityMilestones(GameState state, IContentCatalog catalog, int maxRows = 3)
        {
            return MilestoneDefinitions.BuildCityMilestones(state, catalog, maxRows);
        }

        /// <summary>Rapor/harita metinleri için ham milestone ID'sini insan-okur ada çevirir.</summary>
        public static string ResolveMilestoneName(string milestoneId, IContentCatalog catalog)
        {
            return MilestoneDefinitions.ResolveDisplayName(milestoneId, catalog);
        }

        public static string ResolveMilestoneDescription(string milestoneId, IContentCatalog catalog)
        {
            return MilestoneDefinitions.ResolveDescription(milestoneId, catalog);
        }

        public static IReadOnlyList<string> ResolveMilestoneNames(IReadOnlyList<string> milestoneIds, IContentCatalog catalog)
        {
            return MilestoneDefinitions.ResolveDisplayNames(milestoneIds, catalog);
        }

        public CareerSummaryData BuildCareerSummary(GameState state, IContentCatalog catalog)
        {
            return CareerSummaryBuilder.Build(state, catalog);
        }

        public bool ShouldShowCareerSummary(GameState state)
        {
            return GameEndChecker.ShouldShowCareerSummary(state);
        }

        public bool ContinueEndless(GameState state)
        {
            return GameEndChecker.ContinueEndless(state);
        }
    }
}
