using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>Müşteri arşetipi SO'su (ARCH §3.4). Alanlar CustomerArchetypeData ile bire birdir.</summary>
    [CreateAssetMenu(fileName = "CustomerArchetype", menuName = "House Edge/Customer Archetype")]
    public class CustomerArchetype : ScriptableObject
    {
        [Tooltip("Kararlı kimlik (snake_case). Bir kez yayımlanırsa değiştirilemez.")]
        public string Id = "";
        public CustomerArchetypeKind Kind = CustomerArchetypeKind.LocalRegular;
        public string DisplayNameEn = "";
        public int BudgetMin = 50;
        public int BudgetMax = 150;
        public float RiskAppetite = 1.0f;
        public float HouseEdgeTolerance = 0.08f;
        public float SatisfactionSensitivity = 3.5f;
        public int Weight = 10;
        public int MinTier = 1;
        public string SpecialBehaviorCode = "";

        public CustomerArchetypeData ToData()
        {
            CustomerArchetypeData data = new CustomerArchetypeData();
            data.Id = Id;
            data.Kind = Kind;
            data.DisplayNameEn = DisplayNameEn;
            data.BudgetMin = BudgetMin;
            data.BudgetMax = BudgetMax;
            data.RiskAppetite = RiskAppetite;
            data.HouseEdgeTolerance = HouseEdgeTolerance;
            data.SatisfactionSensitivity = SatisfactionSensitivity;
            data.Weight = Weight;
            data.MinTier = MinTier;
            data.SpecialBehaviorCode = SpecialBehaviorCode;
            return data;
        }

        private void OnValidate()
        {
            if (BudgetMax < BudgetMin) BudgetMax = BudgetMin;
            if (BudgetMin < 0) BudgetMin = 0;
            if (RiskAppetite < 0f) RiskAppetite = 0f;
            if (HouseEdgeTolerance < 0f) HouseEdgeTolerance = 0f;
            if (HouseEdgeTolerance > 1f) HouseEdgeTolerance = 1f;
            if (SatisfactionSensitivity < 0f) SatisfactionSensitivity = 0f;
            if (Weight < 0) Weight = 0;
            if (MinTier < 1) MinTier = 1;
            if (MinTier > 3) MinTier = 3;
        }
    }
}
