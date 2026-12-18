using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    /// <summary>
    /// Çözülen bir karar olayının gece raporuna giden kaydı (Dalga 2a): hangi
    /// olay, hangi seçim ve sonucun oyuncuya gösterilen metni. Rapor satırını
    /// HC basar; bu kayıt verinin tek kaynağıdır.
    /// </summary>
    [Serializable]
    public class DecisionResolutionState
    {
        public string EventId = "";
        public string ChoiceId = "";
        public string TitleEn = "";
        public string ChoiceLabelEn = "";
        public string OutcomeTextEn = "";
    }

    [Serializable]
    public class NightPlanState
    {
        public NightMode Mode = NightMode.Street;
        public List<string> StaffOnLeaveIds = new List<string>();

        /// <summary>
        /// Bu gece rüşvet tutarı ($); plan fazında nakitten ayrıca düşülmez,
        /// CompleteNight'ta Agreements gideri olarak tek noktada düşülür.
        /// </summary>
        public int BribePaidTonight = 0;
        public bool DisableRiggingTonight = false;
        public List<string> SpecialModifierFlagKeys = new List<string>();

        /// <summary>
        /// Bu gece olay efektleriyle uygulanan kaynak değişimlerinin günlüğü
        /// (BUG-R3-04). EventsEffectApplier yazar; NightSimulator.BeginNight
        /// sıfırlar, gece raporu "Events" satırını buradan okur.
        /// </summary>
        public int EventCashDeltaTonight = 0;
        public float EventHeatDeltaTonight = 0f;
        public float EventReputationDeltaTonight = 0f;
        public float EventTrustDeltaTonight = 0f;

        /// <summary>Bu gece çözülen karar olayları (Dalga 2a); gece sonunda rapora kopyalanır.</summary>
        public List<DecisionResolutionState> DecisionResolutionsTonight = new List<DecisionResolutionState>();
    }

    [Serializable]
    public class ArchetypeCountState
    {
        public CustomerArchetypeKind Kind = CustomerArchetypeKind.LocalRegular;
        public int CustomerCount = 0;
        public int TotalBet = 0;
    }

    [Serializable]
    public class NightSimulationState
    {
        public int NightNumber = 0;
        public NightMode Mode = NightMode.Street;
        public int SliceIndex = 0;
        public int TotalSlicesPlanned = 4;
        public int CustomersArrived = 0;
        public int TotalBetAmount = 0;
        public int GrossGamingRevenue = 0;
        public int DrinkRevenue = 0;
        public int TheftAmount = 0;
        public int IncidentCount = 0;
        public float SatisfactionSum = 0f;
        public int SatisfactionSamples = 0;
        public List<ArchetypeCountState> ArchetypeCounts = new List<ArchetypeCountState>();
    }

    [Serializable]
    public class NightSliceResult
    {
        public int SliceIndex = 0;
        public int CustomersArrivedThisSlice = 0;
        public int GrossRevenueThisSlice = 0;
        public float SatisfactionAverageThisSlice = 50f;
        public int IncidentCountThisSlice = 0;
        public List<string> IncidentEventIdsSpawned = new List<string>();
        public List<string> MessageCodes = new List<string>();
        public bool IsLastSlice = false;
    }

    [Serializable]
    public class ExpenseBreakdown
    {
        public int Rent = 0;
        public int Wages = 0;
        public int Electricity = 0;
        public int Maintenance = 0;
        public int Agreements = 0;

        public int Total
        {
            get { return Rent + Wages + Electricity + Maintenance + Agreements; }
        }
    }

    [Serializable]
    public class NightReport
    {
        public int NightNumber = 0;
        public NightMode Mode = NightMode.Street;
        public int CustomersServed = 0;
        public int TotalBet = 0;
        public int GrossGamingRevenue = 0;
        public int DrinkRevenue = 0;
        public int TheftAmount = 0;
        public int IncidentCount = 0;
        public ExpenseBreakdown Expenses = new ExpenseBreakdown();
        /// <summary>
        /// FIX-24 (BUG-R11-07): gecenin maas borcu (odenen + odenmeyen). Nakit
        /// yetmediginde Expenses.Wages 0 kalir; rapor Wages satirini yine de
        /// listeler ve odenmeyen kismi not olarak yazar.
        /// </summary>
        public int WagesDue = 0;
        /// <summary>Gece planındaki maaş borcu (gece içi karar zamları öncesi); R10-04 fark açıklaması.</summary>
        public int WagesPlanned = 0;
        public int PassiveNetTotal = 0;

        /// <summary>Bu gece çalışan pasif (müdürlü) mekânların tek tek sonuçları; toplamı PassiveNetTotal'dır. Rapor UI satırları buradan çizer (HC).</summary>
        public List<PassiveVenueResult> PassiveVenues = new List<PassiveVenueResult>();
        public int NetProfit = 0;

        /// <summary>
        /// Gece başı kasası ve gece içindeki olay nakit etkisi (BUG-R3-04).
        /// Değişmezlik: CashAfter - CashBeforeNight ==
        /// NetProfit - DebtInstallmentPaid. NetProfit olay nakit etkisini
        /// içerir; borç taksiti ayrı satırdır, nete girmez.
        /// </summary>
        public int CashBeforeNight = 0;
        public int EventsCashDelta = 0;
        /// <summary>Olay dışı gece içi nakit hareketi (örn. oyuncunun kendi masa oyunu).</summary>
        public int OtherCashDelta = 0;
        public float EventsHeatDelta = 0f;
        public float EventsReputationDelta = 0f;
        public float EventsTrustDelta = 0f;
        public int DebtInstallmentPaid = 0;
        public float ReputationDelta = 0f;
        public float HeatDelta = 0f;
        public float CustomerTrustDelta = 0f;
        public float AverageSatisfaction = 50f;
        public int CashAfter = 0;
        public List<string> MilestoneIdsCompleted = new List<string>();
        public List<string> MajorEventIds = new List<string>();
        /// <summary>Bu gecenin çözülen karar olayları (Dalga 2a); rapor satırı HC'nindir.</summary>
        public List<DecisionResolutionState> DecisionResolutions = new List<DecisionResolutionState>();

        /// <summary>Isı eşiği aşıldı; simülatör oyunu bitirmez, baskın kartı ve mühürleme WP6/WP8 tarafındadır.</summary>
        public bool RaidTriggered = false;
        public bool ForeclosureTriggered = false;
        public string EndReasonCode = "";
    }

    [Serializable]
    public class PassiveVenueResult
    {
        public string VenueInstanceId = "";
        public int NetCash = 0;
        public float HeatDelta = 0f;
        public float ReputationDelta = 0f;
    }

    [Serializable]
    public class StreetCheatInput
    {
        public GameKind Kind = GameKind.HiLo;
        public int Bet = 0;
        public int CheatSkill = 1;
        public float OpponentAttention = 0.5f;
        public float ReflexQuality = 0f;
        public int GameDifficulty = 2;
    }

    [Serializable]
    public class StreetCheatResolution
    {
        public bool Caught = false;
        public float CatchRisk = 0f;
        public float ReflexQuality = 0f;
        public string EndReasonCode = "";
    }

    public interface INightSimulator
    {
        NightSimulationState BeginNight(GameState state, IContentCatalog catalog, IGameRandom rng);
        NightSliceResult SimulateSlice(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
        NightReport CompleteNight(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
    }

    public interface IEconomyCalculator
    {
        int CalculateCustomerCount(VenueTier tier, float reputation, int attraction, int totalCapacity, BalanceConfigData balance);
        int CalculateGamingRevenue(int totalBet, float houseEdge, float dealerLossRatio);
        float CalculateSatisfaction(CustomerArchetypeData archetype, float houseEdge, int comfort, int security, BalanceConfigData balance);
        float CalculateHeatDelta(GameState state, BalanceConfigData balance, float nightlyProfit, int riggedTableCount, int incidentSeverity);
    }

    public interface IPassiveVenueSimulator
    {
        PassiveVenueResult SimulatePassiveNight(GameState state, VenueInstanceState venue, IContentCatalog catalog, IGameRandom rng);
    }

    public interface IStreetNightCalculator
    {
        StreetCheatResolution ResolveCheat(GameState state, StreetCheatInput input, IGameRandom rng);
        /// <summary>Yakalanma cezası: o gece tüm sokak oyunlarında kazanılan pozitif net
        /// (<paramref name="streetCashWonTonight"/>) + bahsin StreetCaughtStakeLossRatio'su.</summary>
        int CalculateCaughtPenalty(int bet, int streetCashWonTonight, BalanceConfigData balance);
        void CloseGameForNight(GameState state, GameKind kind);
    }
}
