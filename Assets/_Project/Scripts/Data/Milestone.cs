using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Milestone SO sınıfı (ARCH §3.7). Alanlar MilestoneDefinitionData ile bire bir;
    /// ToData() anlık DTO kopyası üretir. 14 Dalga 1 asset'i
    /// HouseEdge.Simulation.MilestoneDefinitions.CreateWave1Milestones() verisinden
    /// Editör'de üretilir (dosya sahipliği: bu paket yalnızca bu sınıfı teslim eder).
    /// </summary>
    [CreateAssetMenu(fileName = "Milestone", menuName = "House Edge/Milestone")]
    public class Milestone : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string DescriptionEn = "";
        public MilestoneMetric Metric = MilestoneMetric.CashOnHand;
        public float Threshold = 500f;
        public bool LowerIsBetter = false;
        public int RequiredTier = 0;
        public int Wave = 1;
        public bool IsSequential = true;
        public MilestoneRewardKind RewardKind = MilestoneRewardKind.None;
        public int RewardCash = 0;
        public int RewardCommissionerRelation = 0;
        public int RewardAttributePoints = 0;
        public int RewardCheatSkill = 0;
        public string RewardFeatureId = "";
        public string RewardTitleId = "";

        public MilestoneDefinitionData ToData()
        {
            MilestoneDefinitionData data = new MilestoneDefinitionData();
            data.Id = Id;
            data.DisplayNameEn = DisplayNameEn;
            data.DescriptionEn = DescriptionEn;
            data.Metric = Metric;
            data.Threshold = Threshold;
            data.LowerIsBetter = LowerIsBetter;
            data.RequiredTier = RequiredTier;
            data.Wave = Wave;
            data.IsSequential = IsSequential;
            data.RewardKind = RewardKind;
            data.RewardCash = RewardCash;
            data.RewardCommissionerRelation = RewardCommissionerRelation;
            data.RewardAttributePoints = RewardAttributePoints;
            data.RewardCheatSkill = RewardCheatSkill;
            data.RewardFeatureId = RewardFeatureId;
            data.RewardTitleId = RewardTitleId;
            return data;
        }

        private void OnValidate()
        {
            if (Wave < 1) Wave = 1;
            if (RequiredTier < 0) RequiredTier = 0;
            if (Threshold < 0f) Threshold = 0f;
            if (RewardAttributePoints < 0) RewardAttributePoints = 0;
            if (RewardCheatSkill < 0) RewardCheatSkill = 0;
        }

        public void CopyFromData(MilestoneDefinitionData data)
        {
            if (data == null) return;
            Id = data.Id;
            DisplayNameEn = data.DisplayNameEn;
            DescriptionEn = data.DescriptionEn;
            Metric = data.Metric;
            Threshold = data.Threshold;
            LowerIsBetter = data.LowerIsBetter;
            RequiredTier = data.RequiredTier;
            Wave = data.Wave;
            IsSequential = data.IsSequential;
            RewardKind = data.RewardKind;
            RewardCash = data.RewardCash;
            RewardCommissionerRelation = data.RewardCommissionerRelation;
            RewardAttributePoints = data.RewardAttributePoints;
            RewardCheatSkill = data.RewardCheatSkill;
            RewardFeatureId = data.RewardFeatureId;
            RewardTitleId = data.RewardTitleId;
        }
    }
}
