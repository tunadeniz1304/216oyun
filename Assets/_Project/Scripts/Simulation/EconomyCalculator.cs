using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Saf ekonomi formülleri (D-04, ARCH §4.2). Hiçbir denge sayısı burada gömülü değildir;
    /// katsayılar BalanceConfigData'dan, BalanceConfigData'da karşılığı olmayanlar
    /// EconomyBalanceDefaults adapter'ından okunur.
    /// </summary>
    public class EconomyCalculator : IEconomyCalculator
    {
        /// <summary>
        /// Müşteri sayısı = min(round(Taban * (0,5 + İtibar/100) * cazibeÇarpanı), toplam kapasite).
        /// Tabanlar: 8/14/22 (D-04). Cazibe (Dekor) = cazibe puanı toplamı (D-04);
        /// çarpan = min(1 + cazibe * 0,12, 3,2) ölçeklemesidir (BALANCE 2.1, adapter sabitleri).
        /// Toplam kapasite, makine dahil tüm aktif oyun eşyalarının kapasiteleri toplamıdır.
        /// </summary>
        public int CalculateCustomerCount(VenueTier tier, float reputation, int attraction, int totalCapacity, BalanceConfigData balance)
        {
            if (totalCapacity <= 0 || tier == VenueTier.Street)
            {
                return 0;
            }

            BalanceConfigData b = balance ?? new BalanceConfigData();
            int baseCustomers = BaseCustomersForTier(tier, b);
            float rep = Clamp(reputation, 0f, 100f);
            float decorFactor = Math.Min(
                1f + Math.Max(0, attraction) * EconomyBalanceDefaults.AttractionDemandPerPoint,
                EconomyBalanceDefaults.AttractionDemandFactorCap);
            float raw = baseCustomers * (0.5f + rep / 100f) * decorFactor;
            if (raw <= 0f || float.IsNaN(raw))
            {
                return 0;
            }
            int count = (int)Math.Round(raw);
            return Math.Min(Math.Max(0, count), totalCapacity);
        }

        /// <summary>Gelir = toplam bahis * ev avantajı * (1 - krupiye kaybı). Yuvarlama tekil noktadadır.</summary>
        public int CalculateGamingRevenue(int totalBet, float houseEdge, float dealerLossRatio)
        {
            if (totalBet <= 0)
            {
                return 0;
            }
            float edge = Clamp(houseEdge, 0f, 0.95f);
            float loss = Clamp(dealerLossRatio, 0f, 0.9f);
            float revenue = totalBet * edge * (1f - loss);
            if (revenue <= 0f || float.IsNaN(revenue))
            {
                return 0;
            }
            return (int)Math.Round(revenue);
        }

        /// <summary>
        /// Memnuniyet (BALANCE 2.5): taban 80; ev avantajı toleransı aşarsa aşım puanı başına
        /// arşetipin SatisfactionSensitivity değerinde düşüş; avantaj toleransın altındaysa
        /// cömertlik bonusu; konfor ve güvenlik bonusları eklenir. Sonuç [5, 95] aralığındadır.
        /// SatisfactionSensitivity'nin "puan başına düşüş" yorumu BALANCE'dakidir (yerli esnaf 3,5,
        /// turist 5,0, kumarbaz 2,5 vb.); sözleşme alanının bu yorumu PR'da önerilir.
        /// </summary>
        public float CalculateSatisfaction(CustomerArchetypeData archetype, float houseEdge, int comfort, int security, BalanceConfigData balance)
        {
            return CalculateSatisfaction(archetype, houseEdge, comfort, security, balance, -1, false);
        }

        /// <summary>Sözleşme dışı aşırı yükleme: krupiye yeteneği ve bar hizmeti bonusları masalarda eklenir.</summary>
        public float CalculateSatisfaction(CustomerArchetypeData archetype, float houseEdge, int comfort, int security, BalanceConfigData balance, int dealerSkill, bool hasBarService)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            float tolerance = archetype != null ? archetype.HouseEdgeTolerance : 0.08f;
            float dropPerPoint = archetype != null ? Math.Max(0f, archetype.SatisfactionSensitivity) : 1f;
            if (float.IsNaN(dropPerPoint))
            {
                dropPerPoint = 1f;
            }

            float excessPoints = Math.Max(0f, (houseEdge - tolerance) * 100f);
            float generosityPoints = Math.Max(0f, (tolerance - houseEdge) * 100f);
            float drop = excessPoints * dropPerPoint;
            float generosityBonus = Math.Min(
                generosityPoints * EconomyBalanceDefaults.GenerosityBonusPerPercentPoint,
                EconomyBalanceDefaults.GenerosityBonusCap);
            float comfortBonus = Math.Min(
                Math.Max(0, comfort) * b.SatisfactionComfortBonusPerPoint,
                EconomyBalanceDefaults.ComfortBonusCap);
            float securityBonus = Math.Max(0, security) * b.SatisfactionSecurityBonusPerPoint;
            float dealerBonus = dealerSkill >= 1
                ? (dealerSkill - 3) * EconomyBalanceDefaults.DealerSkillSatisfactionBonusPerPoint
                : 0f;
            float serviceBonus = hasBarService ? EconomyBalanceDefaults.BarServiceSatisfactionBonus : 0f;

            float satisfaction = EconomyBalanceDefaults.SatisfactionBase
                + comfortBonus + generosityBonus + securityBonus + dealerBonus + serviceBonus - drop;
            return Clamp(satisfaction, EconomyBalanceDefaults.SatisfactionFloor, EconomyBalanceDefaults.SatisfactionCeiling);
        }

        /// <summary>
        /// Gece ısı değişimi (ARCH §4.2 tablosu):
        /// (basamak tabanı + hileli masa başına + $1000 kâr başına + olay şiddeti) * mahalle çarpanı,
        /// gizlilik freni ve rüşvet indirimi uygulanır; hilesiz ve olaysız gecede sakin-gece bonusu düşülür.
        /// Negatif dönebilir; 0-100 kısılması çağıranın sorumluluğudur.
        /// Basamak/mahalle/gizlilik aktif mekândan, rüşvet TonightPlan'dan okunur.
        /// </summary>
        public float CalculateHeatDelta(GameState state, BalanceConfigData balance, float nightlyProfit, int riggedTableCount, int incidentSeverity)
        {
            VenueInstanceState venue = FindActiveVenue(state);
            int concealment = venue != null && venue.Metrics != null ? venue.Metrics.Concealment : 0;
            return CalculateHeatDelta(state, balance, nightlyProfit, riggedTableCount, incidentSeverity, concealment);
        }

        /// <summary>Sözleşme imzası dışındaki aşırı yükleme: gizlilik puanı gece snapshot'ından verilir.</summary>
        public float CalculateHeatDelta(GameState state, BalanceConfigData balance, float nightlyProfit, int riggedTableCount, int incidentSeverity, int concealment)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            VenueInstanceState venue = FindActiveVenue(state);
            VenueTier tier = venue != null ? venue.Tier : VenueTier.Street;
            Neighborhood hood = venue != null ? venue.Neighborhood
                : (state != null ? state.CurrentNeighborhood : Neighborhood.Harbor);

            float positive = BaseHeatForTier(tier, b)
                           + Math.Max(0, riggedTableCount) * b.HeatPerRiggedTable
                           + Math.Max(0f, nightlyProfit) / 1000f * b.HeatPerThousandProfit
                           + Math.Max(0, incidentSeverity);
            positive *= NeighborhoodMultiplier(hood, b);

            // Gizlilik indirimi: puan başına %2, en fazla %50 (BALANCE Bölüm 7).
            // Negatif gizlilik (ör. neon tabela) indirimi eksiye çevirir, ısıyı artırır.
            float concealReduction = Clamp(
                concealment * EconomyBalanceDefaults.PrivacyHeatReductionPerPoint,
                -0.5f, Clamp(b.ConcealmentMaxHeatReductionRatio, 0f, 1f));
            positive *= (1f - concealReduction);

            float delta = positive - BribeHeatReduction(state, b);

            if (riggedTableCount <= 0 && incidentSeverity <= 0)
            {
                delta -= b.HeatReductionCalmNight;
            }
            return float.IsNaN(delta) ? 0f : delta;
        }

        /// <summary>
        /// Her adım (BribeCashPerHeatReductionPoint * BribeHeatReductionPerStep = $40*5 = $200),
        /// komiser ilişkisi iyiyse BribeHeatReductionGoodRelation kadar ısı düşürür.
        /// </summary>
        private static float BribeHeatReduction(GameState state, BalanceConfigData b)
        {
            if (state == null || state.TonightPlan == null || state.TonightPlan.BribePaidTonight <= 0)
            {
                return 0f;
            }
            float stepCash = Math.Max(1f, b.BribeCashPerHeatReductionPoint * b.BribeHeatReductionPerStep);
            float steps = state.TonightPlan.BribePaidTonight / stepCash;
            float perStep = state.Secondary != null
                && state.Secondary.CommissionerRelation >= EconomyBalanceDefaults.BribeGoodRelationThreshold
                ? b.BribeHeatReductionGoodRelation
                : b.BribeHeatReductionPerStep;
            return steps * Math.Max(0f, perStep);
        }

        public static int BaseCustomersForTier(VenueTier tier, BalanceConfigData balance)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            switch (tier)
            {
                case VenueTier.Tier2: return Math.Max(0, b.BaseCustomersTier2);
                case VenueTier.Tier3: return Math.Max(0, b.BaseCustomersTier3);
                case VenueTier.Tier1: return Math.Max(0, b.BaseCustomersTier1);
                default: return 0;
            }
        }

        public static float BaseHeatForTier(VenueTier tier, BalanceConfigData balance)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            switch (tier)
            {
                case VenueTier.Tier2: return b.BaseHeatTier2;
                case VenueTier.Tier3: return b.BaseHeatTier3;
                case VenueTier.Tier1: return b.BaseHeatTier1;
                default: return 0f;
            }
        }

        public static float NeighborhoodMultiplier(Neighborhood hood, BalanceConfigData balance)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            switch (hood)
            {
                case Neighborhood.Market: return b.HeatMultiplierMarket;
                case Neighborhood.Seaside: return b.HeatMultiplierSeaside;
                default: return b.HeatMultiplierHarbor;
            }
        }

        private static VenueInstanceState FindActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null)
            {
                return null;
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState v = state.Venues[i];
                if (v != null && v.Status == VenueStatus.Active
                    && !string.IsNullOrEmpty(state.ActiveVenueInstanceId)
                    && v.InstanceId == state.ActiveVenueInstanceId)
                {
                    return v;
                }
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState v = state.Venues[i];
                if (v != null && v.Status == VenueStatus.Active)
                {
                    return v;
                }
            }
            return null;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v))
            {
                return min;
            }
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
