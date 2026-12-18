using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    [Serializable]
    public class StreetNightReport
    {
        public int NightNumber = 0;
        public int HandsPlayedTonight = 0;
        public int CashEarnedTonight = 0;
        public int HandWinnings;
        public int HandLosses;
        public int Penalties;
        public int DebtPaid;
        public int MilestoneCash;
        public int NetChangeTonight = 0;
        public int CashAfter = 0;
        /// <summary>Gece başı kasa ve net değişim için tek doğruluk kaynağı (V54).</summary>
        public int CashAtNightStart = 0;
        public bool HasCashBaseline = false;
        /// <summary>Sokak gecesi boyunca itibar / ısı / müşteri güveni değişimleri (V54 Key Metrics).</summary>
        public float ReputationDelta = 0f;
        public float HeatDelta = 0f;
        public float CustomerTrustDelta = 0f;

        /// <summary>
        /// Net sonuç tek kaynaktan: gece başı kasa biliniyorsa kapanış kasası eksi
        /// gece başı kasa; elle kurulmuş eski raporlarda NetChangeTonight korunur.
        /// </summary>
        public int ResolveNetChange()
        {
            return HasCashBaseline ? CashAfter - CashAtNightStart : NetChangeTonight;
        }

        public void SyncNetChangeToCashDelta()
        {
            if (HasCashBaseline) NetChangeTonight = CashAfter - CashAtNightStart;
        }

        /// <summary>Bu gece Kara Necmi'den alınan faizsiz IOU tutarı (D-26); 0 = borç yok.</summary>
        public int LoanFromKaraNecmi = 0;
        /// <summary>D-28 + BAL18-03: bu gece Necmi'nin ufak işlerinden alınan kademeli ödeme
        /// (el başına $5, 6 elde tavan $30); 0 = el oynanmadı.</summary>
        public int NecmiOddJobCash = 0;
        public bool CityMapUnlockedNow = false;
        /// <summary>Rapor sonrası harita durumu ve eşik tutarları (H-01/H-02 rapor satırı).</summary>
        public bool IsCityMapUnlocked = false;
        public int CityMapUnlockCash = GoalProgress.DefaultCityMapUnlockCash;
        public int FirstVenuePriceCash = GoalProgress.DefaultFirstVenuePriceCash;
        public int FirstTablePriceCash = GoalProgress.DefaultFirstTablePriceCash;
        public List<string> ClosedGameIds = new List<string>();
    }

    // Sokak gecesi akışı (saf mantık): nokta (oyun) başına el ve bahis sınırları,
    // gece içi kasa defteri, yakalanma cezası, gece sonu raporu ve harita eşiği.
    // GameState yazımı: Street alanı StreetNightController'a aittir (§2.5);
    // gece içi el sonuçları Resources.Cash'e anında işlenir (tek yazar, sokak Open fazı).
    // Gece numarası ilerlemesi ve autosave bu sınıfta değildir (WP1/WP8 entegrasyonu).
    public class StreetNightFlow
    {
        private readonly IStreetNightCalculator _calculator;
        private readonly Dictionary<GameKind, int> _handsPerGame = new Dictionary<GameKind, int>();
        private readonly Dictionary<GameKind, int> _netWonPerGame = new Dictionary<GameKind, int>();
        private BalanceConfigData _balance;
        private int _cashAtNightStart;
        private float _reputationAtNightStart;
        private float _heatAtNightStart;
        private float _trustAtNightStart;
        private int _handWinnings;
        private int _handLosses;
        private int _penalties;
        private bool _begun;

        public int LastCaughtPenalty { get; private set; }
        public bool LastCheatIncreasedSkill { get; private set; }

        /// <summary>Bu sokak gecesi başladı mı (henüz kapatılmadı mı)?</summary>
        public bool IsBegun { get { return _begun; } }

        public StreetNightFlow(IStreetNightCalculator calculator)
        {
            _calculator = calculator != null ? calculator : new StreetNightCalculator();
        }

        public StreetNightReport BeginStreetNight(GameState state, BalanceConfigData balance)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            // Idempotent: aynı gece ikinci çağrı sayaçları ve gece başı kasayı
            // sıfırlamaz (sahne açılışı + panelin el başlatması üst üste binebilir).
            if (_begun) return BuildReport(state, false);
            _balance = balance != null ? balance : new BalanceConfigData();
            state.CurrentMode = NightMode.Street;
            state.Street.CashEarnedTonight = 0;
            state.Street.HandsPlayedTonight = 0;
            if (state.Street.ClosedGameIds == null) state.Street.ClosedGameIds = new List<string>();
            // Kapanma "bir gece" sürer: yeni gece başladıysa dünkü kapanmalar açılır.
            if (state.NightNumber > state.Street.ClosedUntilNight)
            {
                state.Street.ClosedGameIds.Clear();
                state.Street.ClosedUntilNight = 0;
            }
            _handsPerGame.Clear();
            _netWonPerGame.Clear();
            _cashAtNightStart = state.Resources.Cash;
            _reputationAtNightStart = state.Resources.Reputation;
            _heatAtNightStart = state.Resources.Heat;
            _trustAtNightStart = state.Resources.CustomerTrust;
            _handWinnings = _handLosses = _penalties = 0;
            LastCaughtPenalty = 0;
            LastCheatIncreasedSkill = false;
            _begun = true;
            return BuildReport(state, false);
        }

        public bool CanPlayGame(GameState state, GameKind kind, int bet, out string reasonCode)
        {
            reasonCode = "";
            if (state == null) { reasonCode = "state_missing"; return false; }
            if (!_begun) { reasonCode = "night_not_begun"; return false; }
            if (state.CurrentMode != NightMode.Street) { reasonCode = "not_street_mode"; return false; }
            if (!StreetGameRules.IsStreetGame(kind)) { reasonCode = "invalid_street_game"; return false; }
            if (StreetNightCalculator.IsGameClosed(state, kind)) { reasonCode = "game_closed_tonight"; return false; }
            if (bet < StreetGameRules.MinBet) { reasonCode = "bet_below_minimum"; return false; }
            if (bet > GetMaxBet(state)) { reasonCode = "bet_above_limit"; return false; }
            string block = HandBlockReason(state, kind);
            if (block.Length > 0) { reasonCode = block; return false; }
            return true;
        }

        /// <summary>
        /// Bahisten bağımsız el engeli: masa bu gece kapalı, masa başı el sınırı
        /// ya da gece el tavanı. Engel yoksa "" döner; masa paneli START HAND'i
        /// el denenmeden önce buna göre kilitler.
        /// </summary>
        public string HandBlockReason(GameState state, GameKind kind)
        {
            if (state == null || !_begun) return "";
            if (StreetNightCalculator.IsGameClosed(state, kind)) return "game_closed_tonight";
            if (GetHandsPlayed(kind) >= StreetGameRules.MaxHandsPerGamePerNight) return "hand_limit_reached";
            // D-27: gece toplam el tavanı (StreetHandsPerNight) gerçekten uygulanır;
            // oyun başına tavan ayrıca korunur.
            if (TotalHands() >= GetNightHandCap()) return "night_hand_limit_reached";
            return "";
        }

        public int GetMaxBet(GameState state)
        {
            int cool = state != null && state.Player != null && state.Player.Attributes != null
                ? state.Player.Attributes.Cool : 1;
            int cap = StreetGameRules.GetMaxBet(cool);
            if (_balance != null)
            {
                if (_balance.StreetBetPerCoolPoint > 0)
                {
                    int clampedCool = cool < 1 ? 1 : (cool > 5 ? 5 : cool);
                    cap = Math.Min(cap, _balance.StreetBetPerCoolPoint * clampedCool);
                }
                // D-26 / BALANCE Bölüm 3: sokak bahis üst sınırı kasanın
                // StreetBetFractionOfBankroll oranıyla sınırlanır; tek kötü
                // gecede kasa min bahsin altına tek seferde düşemez.
                if (state != null && state.Resources != null && _balance.StreetBetFractionOfBankroll > 0f)
                {
                    int bankrollCap = (int)Math.Floor(Math.Max(0, state.Resources.Cash) * _balance.StreetBetFractionOfBankroll);
                    // Kasa min bahsi karşılıyorsa tavan min bahsin altına
                    // inmez; aksi hâlde $10-39 arası kasayla hiç oyun
                    // oynanamaz ve gece/sonrası kilitlenir (D-26 tabanı).
                    if (state.Resources.Cash >= StreetGameRules.MinBet && bankrollCap < StreetGameRules.MinBet)
                    {
                        bankrollCap = StreetGameRules.MinBet;
                    }
                    cap = Math.Min(cap, bankrollCap);
                }
                if (_balance.StreetBetMax > 0)
                {
                    cap = Math.Min(cap, _balance.StreetBetMax);
                }
            }
            return Math.Max(0, cap);
        }

        public int GetHandsPlayed(GameKind kind)
        {
            int v;
            return _handsPerGame.TryGetValue(kind, out v) ? v : 0;
        }

        public int GetTotalHandsPlayed()
        {
            return TotalHands();
        }

        public int GetNightHandCap()
        {
            return _balance != null && _balance.StreetHandsPerNight > 0
                ? _balance.StreetHandsPerNight
                : 12;
        }

        // Oyun başına gece net kârı (ceza hesabının girdisi); negatif olabilir.
        public int GetNetWon(GameKind kind)
        {
            int v;
            return _netWonPerGame.TryGetValue(kind, out v) ? v : 0;
        }

        // BAL18-04: yakalanma cezası o gecenin TÜM sokak oyunlarındaki pozitif
        // netini kapsar (sadece yakalanılan oyunun neti değil).
        public int GetTotalWonTonight()
        {
            int total = 0;
            foreach (KeyValuePair<GameKind, int> pair in _netWonPerGame)
                if (pair.Value > 0) total += pair.Value;
            return total;
        }

        public void RecordHandResult(GameState state, GameKind kind, MiniGameRoundResult result)
        {
            if (state == null || result == null) return;
            state.Resources.Cash += result.NetProfit;
            if (result.NetProfit > 0) _handWinnings += result.NetProfit;
            else _handLosses -= result.NetProfit;
            _handsPerGame[kind] = GetHandsPlayed(kind) + 1;
            _netWonPerGame[kind] = GetNetWon(kind) + result.NetProfit;
            state.Street.HandsPlayedTonight = TotalHands();
            state.Street.CashEarnedTonight = TotalPositiveNet();
        }

        // Hile çözümünü uygular: yakalanırsa ceza + nokta kapanması, değilse sayaçlar.
        // Hile becerisi her 3 başarılı hilede +1 artar (üst sınır 5); milestone #2 ödülü
        // WP7 tarafından ayrıca verilir, tavan ikisini de korur (MASTER sokak bölümü).
        public StreetCheatResolution ResolveCheatAndApply(GameState state, GameKind kind, StreetCheatInput input, IGameRandom rng)
        {
            // Geriye dönük: çağıran refleks başarısını zaten kapıladıysa sayar.
            return ResolveCheatAndApply(state, kind, input, rng, true);
        }

        /// <summary>
        /// Yakalanma riski her denemede zar atılır (başarısız deneme de yakalanabilir);
        /// sayaç/beceri artışı yalnız refleksi başarılı denemede yükselir. Böylece
        /// umutsuz denemeler beceri kasamasına dönüşmez (kalıcı kazanç exploit'i yok).
        /// </summary>
        public StreetCheatResolution ResolveCheatAndApply(GameState state, GameKind kind, StreetCheatInput input, IGameRandom rng, bool reflexSucceeded)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (input == null) throw new ArgumentNullException(nameof(input));
            input.Kind = kind;
            StreetCheatResolution resolution = _calculator.ResolveCheat(state, input, rng);
            LastCheatIncreasedSkill = false;
            if (resolution.Caught)
            {
                ApplyCaught(state, kind, input.Bet);
            }
            else if (reflexSucceeded)
            {
                state.Career.SuccessfulStreetCheats++;
                if (state.Career.SuccessfulStreetCheats % 3 == 0 && state.Player.CheatSkill < 5)
                {
                    state.Player.CheatSkill++;
                    LastCheatIncreasedSkill = true;
                }
            }
            return resolution;
        }

        // Yakalanma sonucunu doğrudan uygular (rng'siz yol; testler ve controller kullanır).
        public int ApplyCaughtPenalty(GameState state, GameKind kind, int bet)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return ApplyCaught(state, kind, bet);
        }

        private int ApplyCaught(GameState state, GameKind kind, int bet)
        {
            // BAL18-04: ceza yakalanılan oyunun değil, o gecenin tüm sokak
            // kazançlarının iadesi + bahsin %25'i (StreetCaughtStakeLossRatio).
            int penalty = _calculator.CalculateCaughtPenalty(bet, GetTotalWonTonight(), _balance);
            state.Resources.Cash -= penalty;
            _penalties += penalty;
            // Bu gecenin tüm sokak net defteri sıfırlanır: ikinci bir yakalanma
            // aynı kazancı tekrar cezalandırmaz.
            var keys = new List<GameKind>(_netWonPerGame.Keys);
            for (int i = 0; i < keys.Count; i++) _netWonPerGame[keys[i]] = 0;
            state.Street.CashEarnedTonight = TotalPositiveNet();
            _calculator.CloseGameForNight(state, kind);
            state.Career.StreetTimesCaught++;
            LastCaughtPenalty = penalty;
            return penalty;
        }

        public StreetNightReport CompleteStreetNight(GameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            // Başlamamış (ya da zaten kapatılmış) gecede rapor üretilmez: ikinci
            // "End night" çağrısı sahte raporla geceyi/autosave'i tekrar ilerletmez.
            if (!_begun) return null;
            // D-28 + BAL18-03: Necmi'nin ufak işleri kademeli ödeme — o gece oynanan
            // her el için $5, 6 elde tavan (StreetNightStipendCash = $30). IOU
            // kontrolünden önce ödenir: geceyi çalışan oyuncunun kasası ödemeyle
            // min bahsin üstüne çıkabilir. 0 elle ödeme yoktur (farm engellenir).
            int stipendAmount = 0;
            if (state.CurrentMode == NightMode.Street && !state.IsGameOver && _balance != null)
            {
                stipendAmount = StreetGameRules.CalculateNecmiOddJobCash(
                    state.Street.HandsPlayedTonight, _balance.StreetNightStipendCash);
                if (stipendAmount > 0) state.Resources.Cash += stipendAmount;
            }
            // D-26 ekonomi tabanı: sokak gecesi sonunda kasa min bahsin
            // altındaysa Kara Necmi faizsiz IOU verir ($100, 5 gecelik
            // vade). İlk taksit bir sonraki gecenin sonundadır; borç gece
            // kapanışında doğduğu için bu gece tahsil edilmez. Sınır: açık
            // (aktif) IOU varken yenisi verilmez; böylece her gece yeni
            // $100 ile iflas sonsuza ertelenemez.
            int loanAmount = 0;
            int minBet = _balance != null && _balance.StreetBetMin > 0
                ? _balance.StreetBetMin : StreetGameRules.MinBet;
            if (state.CurrentMode == NightMode.Street && !state.IsGameOver
                && state.Resources.Cash < minBet && !DebtCalculator.HasOpenIou(state))
            {
                DebtState loan = new DebtCalculator().CreateDebt(
                    state, null, DebtSource.IOU, StreetGameRules.KaraNecmiLoanAmount, null);
                if (loan != null)
                {
                    loan.NextDueNight = state.NightNumber + 1;
                    loanAmount = loan.Principal;
                }
            }
            bool unlockedNow = BuildCityMapService.UnlockIfEligible(state, _balance);
            _begun = false;
            StreetNightReport report = BuildReport(state, unlockedNow);
            report.LoanFromKaraNecmi = loanAmount;
            report.NecmiOddJobCash = stipendAmount;
            return report;
        }

        private int TotalHands()
        {
            int total = 0;
            foreach (KeyValuePair<GameKind, int> pair in _handsPerGame) total += pair.Value;
            return total;
        }

        private int TotalPositiveNet()
        {
            int total = 0;
            foreach (KeyValuePair<GameKind, int> pair in _netWonPerGame)
                if (pair.Value > 0) total += pair.Value;
            return total;
        }

        private StreetNightReport BuildReport(GameState state, bool unlockedNow)
        {
            var report = new StreetNightReport();
            report.NightNumber = state.NightNumber;
            report.HandsPlayedTonight = state.Street.HandsPlayedTonight;
            report.CashEarnedTonight = state.Street.CashEarnedTonight;
            report.HandWinnings = _handWinnings;
            report.HandLosses = _handLosses;
            report.Penalties = _penalties;
            report.CashAtNightStart = _cashAtNightStart;
            report.HasCashBaseline = true;
            report.CashAfter = state.Resources.Cash;
            report.NetChangeTonight = report.ResolveNetChange();
            if (state.Resources != null)
            {
                report.ReputationDelta = state.Resources.Reputation - _reputationAtNightStart;
                report.HeatDelta = state.Resources.Heat - _heatAtNightStart;
                report.CustomerTrustDelta = state.Resources.CustomerTrust - _trustAtNightStart;
            }
            report.CityMapUnlockedNow = unlockedNow;
            report.IsCityMapUnlocked = state.Street != null && state.Street.IsCityMapUnlocked;
            int threshold = _balance != null ? _balance.CityMapUnlockCash : 0;
            report.CityMapUnlockCash = threshold > 0 ? threshold : GoalProgress.DefaultCityMapUnlockCash;
            report.FirstVenuePriceCash = GoalProgress.DefaultFirstVenuePriceCash;
            report.FirstTablePriceCash = GoalProgress.DefaultFirstTablePriceCash;
            report.ClosedGameIds = new List<string>(state.Street.ClosedGameIds);
            return report;
        }
    }
}
