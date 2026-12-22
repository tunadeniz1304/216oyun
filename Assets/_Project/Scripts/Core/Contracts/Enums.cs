namespace HouseEdge.Core.Contracts
{
    public enum Neighborhood
    {
        Harbor = 0,
        Market = 1,
        Seaside = 2
    }

    public enum VenueTier
    {
        Street = 0,
        Tier1 = 1,
        Tier2 = 2,
        Tier3 = 3
    }

    public enum VenueStatus
    {
        Active = 0,
        Passive = 1,
        Sold = 2
    }

    // JsonUtility enum'u tamsayi yazar: Venue = 1 kalici degerdir. 0 (D-29 ile
    // kaldirilan sokak gecesi) yeniden kullanilmaz; eski kayitta okunan 0,
    // GameStateValidator.Normalize'da Venue'ya cevrilir.
    public enum NightMode
    {
        Venue = 1
    }

    public enum NightPhase
    {
        Plan = 0,
        Open = 1,
        DecisionEvent = 2,
        Report = 3
    }

    public enum NightSpeed
    {
        Paused = 0,
        Normal = 1,
        Double = 2,
        Triple = 3
    }

    public enum GameEndReason
    {
        None = 0,
        Foreclosed = 1,
        RaidSealed = 2
    }

    public enum ItemQuality
    {
        Cheap = 0,
        Standard = 1,
        Luxury = 2
    }

    public enum ItemCategory
    {
        None = 0,
        Game = 1,
        Service = 2,
        Comfort = 3,
        Decor = 4,
        Security = 5,
        Infrastructure = 6,
        Entertainment = 7
    }

    public enum GameKind
    {
        None = 0,
        HiLo = 1,
        StreetCraps = 2,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        ShellGame = 3,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        HighCard = 4,
        Slot = 5,
        Wheel = 6,
        Roulette = 7,
        Blackjack = 8,
        Crash = 9,
        Mines = 10,
        VideoPoker = 11
    }

    public enum RoomKind
    {
        None = 0,
        MainHall = 1,
        FrontParavan = 2,
        ToiletCloakroom = 3,
        Bar = 4,
        SlotSalon = 5,
        CashOffice = 6,
        HiddenEntrance = 7,
        VipRoom = 8,
        Stage = 9
    }

    public enum RenovationKind
    {
        TrashCleanup = 0,
        WallRepair = 1,
        Flooring = 2,
        Electrical = 3,
        Plumbing = 4,
        PaintAndSignage = 5
    }

    public enum CustomerArchetypeKind
    {
        LocalRegular = 0,
        Tourist = 1,
        Gambler = 2,
        Cheat = 3,
        UndercoverCop = 4,
        Whale = 5
    }

    public enum StaffRoleKind
    {
        Dealer = 0,
        Security = 1,
        Waiter = 2,
        Bartender = 3,
        Technician = 4,
        Cleaner = 5,
        Doorman = 6,
        Accountant = 7,
        Manager = 8,
        Artist = 9
    }

    public enum StaffTrait
    {
        Unknown = 0,
        Honest = 1,
        LightFingers = 2,
        Informant = 3,
        Bruiser = 4,
        Eager = 5,
        Lazy = 6
    }

    public enum DebtSource
    {
        Bank = 0,
        LoanShark = 1,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        IOU = 2
    }

    public enum DebtStatus
    {
        Active = 0,
        PaidOff = 1,
        Defaulted = 2,
        Seized = 3
    }

    public enum EventKind
    {
        Instant = 0,
        Decision = 1,
        SpecialGame = 2
    }

    public enum EventSpawnTiming
    {
        DuringOpen = 0,
        BetweenNights = 1,
        OnEscalation = 2
    }

    public enum IncidentKind
    {
        None = 0,
        MachineBreakdown = 1,
        RouletteCalibration = 2,
        ElectricOutage = 3,
        PlumbingBurst = 4,
        Dirtiness = 5,
        DoorQueue = 6,
        DrunkCustomer = 7,
        FightStarting = 8,
        CheatSuspect = 9,
        UndercoverSpotted = 10,
        VipArrived = 11,
        Jackpot = 12,
        RobberyAttempt = 13
    }

    public enum RiskTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum ResourceKind
    {
        Cash = 0,
        Reputation = 1,
        Heat = 2,
        Satisfaction = 3,
        CustomerTrust = 4,
        CommissionerRelation = 5,
        CreditScore = 6,
        Prestige = 7
    }

    public enum CharacterGender
    {
        Male = 0,
        Female = 1,
        Any = 2
    }

    public enum OutfitSlot
    {
        Hair = 0,
        Top = 1,
        Bottom = 2,
        FullBody = 3,
        Shoes = 4,
        Hat = 5,
        Eyewear = 6,
        Accessory = 7
    }

    public enum ThemeKind
    {
        None = 0,
        Coffeehouse = 1,
        NeonClub = 2,
        RetroLasVegas = 3,
        PalaceLuxury = 4
    }

    public enum MiniGameOutcome
    {
        InProgress = 0,
        Won = 1,
        Lost = 2,
        Pushed = 3,
        CashedOut = 4,
        Busted = 5
    }

    public enum MiniGameSessionState
    {
        NotStarted = 0,
        AwaitingAction = 1,
        RunningTick = 2,
        Resolved = 3
    }

    public enum MilestoneMetric
    {
        CashOnHand = 0,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        SuccessfulStreetCheats = 1,
        VenuesOwned = 2,
        TotalRenovations = 3,
        StaffHiredTotal = 4,
        SlotMachinesPlaced = 5,
        BestNightProfit = 6,
        ReputationReached = 7,
        VenueTierReached = 8,
        RaidFreeNightsStreak = 9,
        ThemesCompleted = 10,
        WhalesServed = 11,
        CityRankNumber = 12,
        FirstVenueOwned = 13,
        FirstStaffHired = 14
    }

    public enum MilestoneRewardKind
    {
        None = 0,
        Cash = 1,
        AttributePoints = 2,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        CheatSkill = 3,
        [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
        UnlockCityMap = 4,
        UnlockFullGrid = 5,
        Title = 6,
        IncreaseCandidateCount = 7,
        UnlockStaffRole = 8,
        UnlockFeature = 9,
        CommissionerRelation = 10
    }

    public enum Suit
    {
        Spades = 0,
        Hearts = 1,
        Diamonds = 2,
        Clubs = 3
    }

    [System.Obsolete("D-29: sokak/hile kaldirildi; deger eski kayit ve asset uyumlulugu icin ayrilmistir.")]
    public enum ReflexKind
    {
        TimingBar = 0,
        TimingStopwatch = 1,
        SequenceKeys = 2,
        ReflexWindow = 3
    }

    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string CityMap = "CityMap";
        public const string Venue = "Venue";
        public const string CareerSummary = "CareerSummary";
    }
}
