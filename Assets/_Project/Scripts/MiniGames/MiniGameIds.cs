namespace HouseEdge.MiniGames
{
    /// <summary>Canonical action identifiers used in <c>MiniGameAction.ActionId</c> (ARCHITECTURE §5.3).</summary>
    public static class MiniGameActionIds
    {
        public const string GuessHigh = "guess_high";
        public const string GuessLow = "guess_low";
        public const string CashOut = "cashout";
        public const string PlaceBet = "place_bet";
        public const string Spin = "spin";
        public const string Hit = "hit";
        public const string Stand = "stand";
        public const string DoubleDown = "double_down";
        public const string Roll = "roll";
        public const string Deal = "deal";
        public const string Draw = "draw";
        /// <summary>Hold actions are "hold_0".."hold_4" (ARCHITECTURE §5.3); build with HoldActionId(index).</summary>
        public const string HoldPrefix = "hold_";
        public const string RevealCell = "reveal_cell";

        public static string HoldActionId(int index)
        {
            return HoldPrefix + index;
        }
    }

    /// <summary>Canonical rule-variant identifiers. The full, editable list lives in GameDefinitionData.</summary>
    public static class MiniGameVariantIds
    {
        public const string HiLoTieHouse = "hilo_tie_house";
        public const string HiLoTiePush = "hilo_tie_push";
        /// <summary>D-28 + BAL18-01 sokak Hi-Lo varyantı: eşitlikte ev kazanır, 2 adım
        /// tavanı ve 1 - sqrt(1,05) ≈ −%2,47 adım kenarı (2 adımda RTP %105, tek adımda
        /// ~%102,47). Yalnız sokak oturumunda seçilir (StreetGameRules varsayılanı);
        /// mekân Hi-Lo ilk varyantı (hilo_tie_house, %5) kullanmaya devam eder.</summary>
        public const string HiLoStreetStandard = "street_standard";
        public const string RouletteEuropean = "roulette_european";
        public const string RouletteAmerican = "roulette_american";
        public const string Blackjack32 = "blackjack_3_2";
        public const string Blackjack65 = "blackjack_6_5";
        // Venue craps variants share the street ids (ARCHITECTURE §5.3: same core); venue default is the half-refund table (BALANCE §10.2).
        public const string CrapsSevenHouseWins = "seven_house_wins";
        public const string CrapsSevenHalfRefund = "seven_half_refund";
        /// <summary>D-28 sokak barbutu varsayılanı: yedide bahis tam iade (RTP %100).</summary>
        public const string CrapsSevenFullRefund = "seven_full_refund";
        public const string WheelRtp90 = "wheel_rtp90";
        public const string WheelRtp85 = "wheel_rtp85";
        public const string Mines3 = "mines_3";
        public const string Mines5 = "mines_5";
        public const string Mines10 = "mines_10";
        public const string VideoPoker96 = "vp_9_6";
        public const string VideoPoker85 = "vp_8_5";
        public const string VideoPoker65 = "vp_6_5";
    }

    /// <summary>End-reason codes written to <c>MiniGameRoundResult.EndReasonCode</c>. Views map them to English text.</summary>
    public static class MiniGameEndReasonCodes
    {
        public const string CashOut = "cashout";
        public const string WrongGuess = "wrong_guess";
        public const string TieHouse = "tie_house";
        public const string TieRefund = "tie_refund";
        public const string RouletteWin = "roulette_win";
        public const string RouletteLose = "roulette_lose";
        public const string ThreeOfAKind = "three_of_a_kind";
        public const string NoMatch = "no_match";
        public const string PlayerBlackjack = "player_blackjack";
        public const string DealerBlackjack = "dealer_blackjack";
        public const string BothBlackjack = "both_blackjack";
        public const string PlayerBust = "player_bust";
        public const string DealerBust = "dealer_bust";
        public const string PlayerHigher = "player_higher";
        public const string DealerHigher = "dealer_higher";
        public const string Push = "push";
        public const string CrapsUnderWin = "craps_under_win";
        public const string CrapsOverWin = "craps_over_win";
        public const string CrapsLose = "craps_lose";
        public const string CrapsSevenHouse = "craps_seven_house";
        public const string CrapsSevenHalfRefund = "craps_seven_half_refund";
        public const string CrapsSevenFullRefund = "craps_seven_full_refund";
        public const string WheelWin = "wheel_win";
        public const string WheelLose = "wheel_lose";
        public const string WheelRefund = "wheel_refund";
        public const string CrashBust = "crash_bust";
        public const string CrashCashOut = "crash_cashout";
        public const string MinesHit = "mines_hit";
        public const string MinesCashOut = "mines_cashout";
        public const string MinesCleared = "mines_cleared";
        public const string VideoPokerRoyalFlush = "vp_royal_flush";
        public const string VideoPokerStraightFlush = "vp_straight_flush";
        public const string VideoPokerFourOfAKind = "vp_four_of_a_kind";
        public const string VideoPokerFullHouse = "vp_full_house";
        public const string VideoPokerFlush = "vp_flush";
        public const string VideoPokerStraight = "vp_straight";
        public const string VideoPokerThreeOfAKind = "vp_three_of_a_kind";
        public const string VideoPokerTwoPair = "vp_two_pair";
        public const string VideoPokerJacksOrBetter = "vp_jacks_or_better";
        public const string VideoPokerNothing = "vp_nothing";
    }
}
