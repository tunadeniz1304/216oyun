using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// WP2 adapter katsayıları. BalanceConfigData'da karşılığı olmayan sabitler burada
    /// tek noktada durur; değerler docs/BALANCE.md taslağıyla hizalıdır ve BALANCE.md /
    /// WP0 sözleşme güncellemesinde BalanceConfigData'ya taşınmaları önerilir (bkz. PR).
    /// Kod içine dağılmış denge sabiti yoktur.
    /// </summary>
    public static class EconomyBalanceDefaults
    {
        // Talep: çarpan = min(1 + cazibe * puanBaşı, tavan). Cazibe (Dekor) = cazibe puanı toplamı (D-04).
        // (1 + Dekor) doğrudan uygulanırsa ilk masada bile talep katlanır; BALANCE ölçeklemesi budur.
        public const float AttractionDemandPerPoint = 0.12f;
        public const float AttractionDemandFactorCap = 3.2f;

        // Mahalle bütçe çarpanları (Liman / Çarşı / Sahil).
        public static float NeighborhoodBudgetMultiplier(Neighborhood hood)
        {
            switch (hood)
            {
                case Neighborhood.Market: return 1.0f;
                case Neighborhood.Seaside: return 1.15f;
                default: return 0.9f;
            }
        }

        // Basamak kabuk değerleri: güvenlik / gizlilik tabanı (BALANCE Bölüm 1 ve 6).
        public static int VenueBaseSecurity(VenueTier tier)
        {
            switch (tier)
            {
                case VenueTier.Tier3: return 25;
                case VenueTier.Tier2: return 15;
                case VenueTier.Tier1: return 5;
                default: return 0;
            }
        }

        public static int VenueBasePrivacy(VenueTier tier)
        {
            switch (tier)
            {
                case VenueTier.Tier3: return 20;
                case VenueTier.Tier2: return 12;
                case VenueTier.Tier1: return 5;
                default: return 0;
            }
        }

        // Gizlilik ısı indirimi: puan başına %2, en fazla %50 (tavan BalanceConfigData'dadır).
        public const float PrivacyHeatReductionPerPoint = 0.02f;

        // Oyun başına müşteri hacmi: bahis = min(bütçe * mahalle * risk * handleFactor, handleCap).
        // BALANCE Bölüm 5 tablosu; ItemDefinitionData'ya alan önerisi PR'dadır.
        public static float HandleFactorFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return 1.8f; // D-27: 1,2 -> 1,8 (ilk mekân gecesi D-03)
                // BAL18-07 ROI dengesi: Barbut 2,2 -> 1,6 (fiyat $1.200; T1 geri ödeme
                // ~6,5-7,1 gece); Çark handle 3,6 kalır, fiyat $2.200 ile geri ödeme ~6,0.
                case GameKind.StreetCraps: return 1.6f;
                case GameKind.Slot: return 7.5f;
                case GameKind.Wheel: return 3.6f;
                case GameKind.Roulette: return 9.5f;
                case GameKind.Blackjack: return 11.0f;
                case GameKind.Crash: return 9.5f;
                case GameKind.Mines: return 7.5f;
                case GameKind.VideoPoker: return 9.0f;
                default: return 1.0f;
            }
        }

        public static int HandleCapPerCustomerFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return 800;
                case GameKind.StreetCraps: return 1500;
                case GameKind.Slot: return 2500;
                case GameKind.Wheel: return 2000;
                case GameKind.Roulette: return 5000;
                case GameKind.Blackjack: return 6000;
                case GameKind.Crash: return 4000;
                case GameKind.Mines: return 4000;
                case GameKind.VideoPoker: return 4000;
                default: return int.MaxValue;
            }
        }

        // Memnuniyet (BALANCE 2.5): taban, tavan/taban ve bonus katsayıları.
        public const float SatisfactionBase = 80f;
        public const float SatisfactionFloor = 5f;
        public const float SatisfactionCeiling = 95f;
        public const float ComfortBonusCap = 10f;
        public const float GenerosityBonusPerPercentPoint = 1.5f;
        public const float GenerosityBonusCap = 8f;
        public const float DealerSkillSatisfactionBonusPerPoint = 1.5f;
        public const float BarServiceSatisfactionBonus = 2f;

        // Hırsızlık (D-27): maaşın %15-35'i; yeni personelin ilk 2 çalışma gecesi muaf
        // (gizli özellik açıklanmadan ceza yok, BALANCE Bölüm 6).
        public const int TheftMinPercent = 15;
        public const int TheftMaxPercent = 35;
        public const int TheftExemptEmployedNights = 2;

        // Krupiye kaybı: (5 - Skill) * puan başına (BALANCE 2.2: yetenek 1..5 -> %4/%3/%2/%1/%0).
        public const float DealerLossPerMissingSkillPoint = 0.01f;

        // Dayanıklılık: standart kayıp ItemDefinitionData'dan gelir (BALANCE: ucuz 8, standart 4, lüks 2).
        public const float CheapDurabilityLossMultiplier = 2.0f;
        public const float LuxuryDurabilityLossMultiplier = 0.5f;
        public const int DurabilityRiskThreshold = 30;
        public const float BreakChanceAtZeroDurability = 0.5f;
        public const float TechnicianBreakChanceMultiplier = 0.4f;
        public const float TechnicianRepairCostMultiplier = 0.8f;

        // Bar: oda + tezgâh + barmen şartı; garson geliri %25 artırır (BAL18-09:
        // $14→$18 brüt harcama, garson 1,10→1,25; erken basamaklarda başabaş ~6,7 müşteri).
        public const float BarGrossSpendPerCustomer = 18f;
        public const float BarNetMarginFraction = 0.60f;
        public const float WaiterBarMultiplier = 1.25f;

        // Muhasebeci varsa kira + işletme giderinde indirim (BALANCE 2.3).
        public const float AccountantExpenseDiscountFraction = 0.05f;

        // Rüşvet etkinliğinde "ilişki iyi" sayılan komiser ilişkisi eşiği.
        public const float BribeGoodRelationThreshold = 50f;

        // Pasif mekân ısısı: BalanceConfigData'da 1. ve 2. basamak alanları var; 3. basamak türetilir.
        public const int PassiveHeatTier3 = 3;

        // Pasif mekân gider payları (BALANCE Bölüm 9): kira %100, işletme %30, iskelet maaş %40.
        // Verimlilik BalanceConfigData.PassiveVenueIncomeRatio'dadır (BALANCE 0,60; v2 ile DTO
        // varsayılanı da 0,60). Müdür maaşı bu paya girmez: WP5 merkezi
        // maaş hesabıyla ana giderde ayrıca yazılır (BALANCE Bölüm 9 notu).
        public const float PassiveVenueRentFraction = 1.0f;
        public const float PassiveVenueUpkeepFraction = 0.30f;
        public const float PassiveVenueWageFraction = 0.40f;

        // Sahne + sanatçı cazibe bonusu (BALANCE Bölüm 6).
        public const int PerformerAttractionBonus = 15;

        // Yedek personel ilerletmesi (WP5 gelene kadar): çalışılan gece başına yorgunluk.
        public const int FatiguePerNight = 12;

        // Olay başına ısı şiddeti puanı (MASTER kavga/polisl vakası +5..+15 aralığının alt ucu).
        public const int IncidentHeatSeverityPerIncident = 5;

        // Kural varyantı bulunamazsa kullanılan Hi-Lo ev avantajı (%5).
        public const float FallbackHouseEdge = 0.05f;

        /// <summary>
        /// Prestijin balina agirligina etkisi (MASTER: prestij VIP/balina
        /// gelme ihtimalini artirir; W2b). 0 prestijde x1,0; 300+ prestijde
        /// x2,0. CustomerSpawner balina agirliginda uygular; VIP oda kapisi
        /// ayni kalir (oda yoksa balina agirligi sifir).
        /// </summary>
        public static float PrestigeWhaleWeightMultiplier(int prestige)
        {
            int clamped = prestige < 0 ? 0 : prestige;
            if (clamped > 300) clamped = 300;
            return 1f + clamped / 300f;
        }

        /// <summary>
        /// Basamağa göre arşetip karışımı (BALANCE 2.4, archetypeMixByTier).
        /// Balina yalnızca VIP oda varken karışımda yer alır. Bilinmeyen basamakta
        /// arşetipin kendi Weight alanı yedek olarak kullanılır.
        /// </summary>
        public static float ArchetypeWeightFor(VenueTier tier, CustomerArchetypeKind kind, float fallbackWeight, bool hasVipRoom)
        {
            switch (tier)
            {
                case VenueTier.Tier1:
                    switch (kind)
                    {
                        case CustomerArchetypeKind.LocalRegular: return 35f;
                        case CustomerArchetypeKind.Tourist: return 25f;
                        case CustomerArchetypeKind.Gambler: return 40f;
                        default: return 0f;
                    }
                case VenueTier.Tier2:
                    switch (kind)
                    {
                        case CustomerArchetypeKind.LocalRegular: return 25f;
                        case CustomerArchetypeKind.Tourist: return 20f;
                        case CustomerArchetypeKind.Gambler: return 35f;
                        case CustomerArchetypeKind.Cheat: return 15f;
                        case CustomerArchetypeKind.UndercoverCop: return 5f;
                        case CustomerArchetypeKind.Whale: return hasVipRoom ? 4f : 0f;
                        default: return fallbackWeight;
                    }
                case VenueTier.Tier3:
                    switch (kind)
                    {
                        case CustomerArchetypeKind.LocalRegular: return 16f;
                        case CustomerArchetypeKind.Tourist: return 22f;
                        case CustomerArchetypeKind.Gambler: return 34f;
                        case CustomerArchetypeKind.Cheat: return 11f;
                        case CustomerArchetypeKind.UndercoverCop: return 9f;
                        case CustomerArchetypeKind.Whale: return hasVipRoom ? 8f : 0f;
                        default: return fallbackWeight;
                    }
                default:
                    return fallbackWeight;
            }
        }
    }
}
