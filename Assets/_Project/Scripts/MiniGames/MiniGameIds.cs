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
    }

    /// <summary>Canonical rule-variant identifiers. The full, editable list lives in GameDefinitionData.</summary>
    public static class MiniGameVariantIds
    {
        public const string HiLoTieHouse = "hilo_tie_house";
        public const string HiLoTiePush = "hilo_tie_push";
        public const string RouletteEuropean = "roulette_european";
        public const string RouletteAmerican = "roulette_american";
        public const string Blackjack32 = "blackjack_3_2";
        public const string Blackjack65 = "blackjack_6_5";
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
    }
}
