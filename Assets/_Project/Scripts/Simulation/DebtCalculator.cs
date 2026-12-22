using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Borç denge katsayıları. BalanceConfigData'da henüz kredi notu/limit haciz
    /// katsayısı alanı olmadığı için (WP0 sözleşmesi değiştirilmez) bu değerler
    /// WP7'nin yerel varsayılanlarıdır; BALANCE.md onaylandığında buradan okunacak
    /// şekilde örneklenebilirler. Bkz. PR açıklaması / sözleşme önerisi.
    /// </summary>
    public class DebtCalculatorOptions
    {
        public int OnTimeScoreDeltaBank = 3;
        public int OnTimeScoreDeltaShark = 1;
        public int MissedScoreDeltaBank = -10;
        public int MissedScoreDeltaShark = -5;
        public int ForeclosureScoreDelta = -15;
        public int MinCreditScoreForBank = 30;
        public float VenueValueForBankRatio = 0.5f;
        public float ItemSaleRatio = 0.5f;
        public float ParavanLimitBonusPerLevel = 0.10f;
        public int ConsecutiveMissesForForeclosure = 3;
    }

    /// <summary>
    /// Banka kredisi / tefeci taksit takvimi, kredi notu ve limiti, D-16 haciz sırası.
    ///
    /// Muhasebe tanımı: <see cref="DebtState.RemainingPrincipal"/> kalan *anapara*
    /// bakiyesidir; faiz taksitlere eşit dağıtılır ve son taksitte kuruş düzeltmesi
    /// yapılır. Toplam geri ödeme = round(Principal * (1 + TotalInterestRate)).
    /// Taksit tutarı borç anında dondurulur (ARCH §2.8); son taksit kalan toplamdır.
    /// Kısmi hacizde el konan değer anapara bakiyesinden düşülür ve kalan bakiye
    /// kalan vadeye yeniden yapılandırılır; böylece el konan değer ayrıca nakit
    /// taksit olarak ikinci kez tahsil edilmez.
    /// </summary>
    public class DebtCalculator : IDebtCalculator
    {
        public const int DefaultBankTermNights = 7;
        public const int DefaultLoanSharkTermNights = 5;
        public const int DefaultIouTermNights = 5;
        public const float DefaultBankTotalInterestRate = 0.10f;
        public const float DefaultLoanSharkTotalInterestRate = 0.30f;
        public const float DefaultIouTotalInterestRate = 0f;

        private readonly DebtCalculatorOptions options;

        public DebtCalculator() : this(new DebtCalculatorOptions()) { }

        public DebtCalculator(DebtCalculatorOptions options)
        {
            this.options = options ?? new DebtCalculatorOptions();
        }

        public DebtCalculatorOptions Options { get { return options; } }

        // ---------------------------------------------------------------- faiz / taksit

        public static float GetTotalInterestRate(DebtSource source, BalanceConfigData balance)
        {
            // IOU (D-26, Kara Necmi borcu): faizsiz.
#pragma warning disable 618 // D-29: korunan enum degeri eski kayit borcunu cozmek icin okunur.
            if (source == DebtSource.IOU) return DefaultIouTotalInterestRate;
#pragma warning restore 618
            if (source == DebtSource.LoanShark)
                return balance != null && balance.LoanSharkTotalInterestRate > 0f
                    ? balance.LoanSharkTotalInterestRate : DefaultLoanSharkTotalInterestRate;
            return balance != null && balance.BankTotalInterestRate > 0f
                ? balance.BankTotalInterestRate : DefaultBankTotalInterestRate;
        }

        public static int GetTermNights(DebtSource source, BalanceConfigData balance)
        {
            // IOU (D-26): 5 gecelik vade.
#pragma warning disable 618 // D-29: korunan enum degeri eski kayit borcunu cozmek icin okunur.
            if (source == DebtSource.IOU) return DefaultIouTermNights;
#pragma warning restore 618
            if (source == DebtSource.LoanShark)
                return balance != null && balance.LoanSharkTermNights > 0
                    ? balance.LoanSharkTermNights : DefaultLoanSharkTermNights;
            return balance != null && balance.BankTermNights > 0
                ? balance.BankTermNights : DefaultBankTermNights;
        }

        /// <summary>Para hesabını [0, int.MaxValue] aralığına sıkıştırır (taşma koruması).</summary>
        private static int RoundMoneyClamped(double value)
        {
            if (value <= 0d) return 0;
            if (value >= int.MaxValue) return int.MaxValue;
            return (int)Math.Round(value);
        }

        public static int CalculateTotalRepayable(int principal, DebtSource source, BalanceConfigData balance)
        {
            if (principal <= 0) return 0;
            return RoundMoneyClamped(principal * (1d + GetTotalInterestRate(source, balance)));
        }

        /// <summary>Düzenli taksit tutarı (son taksit hariç). Küçük borçta en az 1.</summary>
        public int CalculateInstallment(int principal, DebtSource source, BalanceConfigData balance)
        {
            if (principal <= 0) return 0;
            int term = GetTermNights(source, balance);
            int total = CalculateTotalRepayable(principal, source, balance);
            int installment = total / term;
            return installment < 1 ? 1 : installment;
        }

        /// <summary>Bu gece ödenecek tutar: son taksitte kalan toplam, yoksa düzenli taksit.</summary>
        public static int CalculateAmountDue(DebtState debt)
        {
            if (debt == null || debt.TermNights <= 0) return 0;
            int remaining = CalculateRemainingTotal(debt);
            if (remaining <= 0) return 0;
            if (debt.InstallmentsPaid >= debt.TermNights - 1) return remaining;
            return Math.Min(debt.InstallmentAmount, remaining);
        }

        public static int CalculateRemainingTotal(DebtState debt)
        {
            if (debt == null || debt.Principal <= 0) return 0;
            int total = RoundMoneyClamped(debt.Principal * (1d + debt.TotalInterestRate));
            long paid;
            if (debt.InstallmentsPaid >= debt.TermNights)
                paid = total;
            else
                paid = (long)debt.InstallmentAmount * debt.InstallmentsPaid;
            if (paid >= total) return 0;
            return total - (int)paid;
        }

        private static int RemainingPrincipalAfterPayments(DebtState debt)
        {
            if (debt == null || debt.Principal <= 0) return 0;
            if (debt.InstallmentsPaid >= debt.TermNights) return 0;
            int paidPrincipal = (int)Math.Round(debt.Principal * (debt.InstallmentsPaid / (double)debt.TermNights));
            int remaining = debt.Principal - paidPrincipal;
            return remaining < 0 ? 0 : remaining;
        }

        // ---------------------------------------------------------------- mekân / eşya değeri

        private static float QualityMultiplier(ItemQuality quality, BalanceConfigData balance)
        {
            if (balance == null)
            {
                if (quality == ItemQuality.Cheap) return 0.6f;
                if (quality == ItemQuality.Luxury) return 2.0f;
                return 1.0f;
            }
            if (quality == ItemQuality.Cheap) return balance.QualityPriceMultiplierCheap > 0f ? balance.QualityPriceMultiplierCheap : 0.6f;
            if (quality == ItemQuality.Luxury) return balance.QualityPriceMultiplierLuxury > 0f ? balance.QualityPriceMultiplierLuxury : 2.0f;
            return balance.QualityPriceMultiplierStandard > 0f ? balance.QualityPriceMultiplierStandard : 1.0f;
        }

        /// <summary>Eşyanın o anki değeri: standart fiyat x kalite çarpanı (dayanıklılık dahil değil).</summary>
        public static int CalculatePlacementValue(ItemPlacementState placement, IContentCatalog catalog)
        {
            if (placement == null) return 0;
            ItemDefinitionData def;
            if (catalog == null || !catalog.TryGetItem(placement.ItemDefinitionId, out def) || def == null) return 0;
            float mult = QualityMultiplier(placement.Quality, catalog.Balance);
            return RoundMoneyClamped(def.PriceStandard * (double)mult);
        }

        public static int CalculateVenueValue(VenueInstanceState venue, IContentCatalog catalog)
        {
            if (venue == null || venue.Status == VenueStatus.Sold) return 0;
            long value = 0;
            VenueDefinitionData def;
            if (catalog != null && catalog.TryGetVenue(venue.VenueDefinitionId, out def) && def != null && def.PurchasePrice > 0)
                value += def.PurchasePrice;
            if (venue.Rooms != null)
            {
                foreach (RoomInstanceState room in venue.Rooms)
                {
                    if (room == null || room.Placements == null) continue;
                    foreach (ItemPlacementState placement in room.Placements)
                        value += CalculatePlacementValue(placement, catalog);
                }
            }
            return value >= int.MaxValue ? int.MaxValue : (int)value;
        }

        public static int CalculateTotalVenueValue(GameState state, IContentCatalog catalog)
        {
            if (state == null || state.Venues == null) return 0;
            long total = 0;
            foreach (VenueInstanceState venue in state.Venues)
                total += CalculateVenueValue(venue, catalog);
            return total >= int.MaxValue ? int.MaxValue : (int)total;
        }

        public static VenueInstanceState GetActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null) return null;
            foreach (VenueInstanceState venue in state.Venues)
            {
                if (venue != null && venue.Status == VenueStatus.Active) return venue;
            }
            return null;
        }

        /// <summary>Eşya satışı değeri: anlık değerin %50'si (MASTER "eşya satışı").</summary>
        public int CalculateItemSaleValue(ItemPlacementState placement, IContentCatalog catalog)
        {
            return RoundMoneyClamped(CalculatePlacementValue(placement, catalog) * (double)options.ItemSaleRatio);
        }

        /// <summary>Haciz sırası (D-16): en pahalıdan başlayarak; eşitlikte PlacementId sözlük sırası.</summary>
        public static List<ItemPlacementState> OrderPlacementsByValueDesc(IEnumerable<ItemPlacementState> placements, IContentCatalog catalog)
        {
            List<ItemPlacementState> list = placements == null ? new List<ItemPlacementState>() : new List<ItemPlacementState>(placements);
            list.Sort((a, b) =>
            {
                int va = CalculatePlacementValue(a, catalog);
                int vb = CalculatePlacementValue(b, catalog);
                int cmp = vb.CompareTo(va);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a != null ? a.PlacementId : "", b != null ? b.PlacementId : "");
            });
            return list;
        }

        // ---------------------------------------------------------------- kredi notu / limiti

        public static int ClampCreditScore(int score)
        {
            if (score < 0) return 0;
            if (score > 100) return 100;
            return score;
        }

        public static void ApplyCreditScoreDelta(GameState state, int delta)
        {
            if (state == null || state.Secondary == null) return;
            long next = (long)ClampCreditScore(state.Secondary.CreditScore) + delta;
            state.Secondary.CreditScore = next < 0 ? 0 : next > 100 ? 100 : (int)next;
        }

        /// <summary>
        /// limit = mekân değeri x %50 x (kredi notu/100) x (1 + paravan seviyesi x bonus).
        /// Sonuç Secondary.CreditLimit önbelleğine de yazılır. Mekân yoksa 0.
        /// </summary>
        public int CalculateCreditLimit(GameState state, IContentCatalog catalog)
        {
            if (state == null) return 0;
            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null)
            {
                if (state.Secondary != null) state.Secondary.CreditLimit = 0;
                return 0;
            }
            int venueValue = CalculateVenueValue(venue, catalog);
            if (venueValue <= 0)
            {
                if (state.Secondary != null) state.Secondary.CreditLimit = 0;
                return 0;
            }
            int currentScore = state.Secondary != null ? state.Secondary.CreditScore : 0;
            float scoreFactor = ClampCreditScore(currentScore) / 100f;
            float paravanFactor = 1f + Math.Max(0, venue.ParavanLevel) * options.ParavanLimitBonusPerLevel;
            int limit = (int)Math.Floor(venueValue * options.VenueValueForBankRatio * scoreFactor * paravanFactor);
            if (state.Secondary != null) state.Secondary.CreditLimit = limit;
            return limit;
        }

        public int GetOutstandingPrincipal(GameState state, DebtSource? source)
        {
            if (state == null || state.Debts == null) return 0;
            int total = 0;
            foreach (DebtState debt in state.Debts)
            {
                if (debt == null || debt.Status != DebtStatus.Active) continue;
                if (source.HasValue && debt.Source != source.Value) continue;
                total += Math.Max(0, debt.RemainingPrincipal);
            }
            return total;
        }

        /// <summary>
        /// Açık (aktif, kalan bakiyeli) IOU borcu var mı? D-26 sınırı: aynı
        /// anda en fazla bir açık IOU; yenisi ancak öncekisi kapanınca verilir.
        /// (Temerrüde düşmüş/kapanmış IOU açık sayılmaz; WP7 sokak haczi
        /// mekânsız temerrütte oyunu bitirmez.)
        /// </summary>
        public static bool HasOpenIou(GameState state)
        {
            if (state == null || state.Debts == null) return false;
            for (int i = 0; i < state.Debts.Count; i++)
            {
                DebtState debt = state.Debts[i];
#pragma warning disable 618 // D-29: korunan enum degeri acik IOU borcunu tespit etmek icin okunur.
                if (debt != null && debt.Source == DebtSource.IOU
#pragma warning restore 618
                    && debt.Status == DebtStatus.Active && debt.RemainingPrincipal > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public bool HasDefaultedHistory(GameState state)
        {
            if (state == null || state.Debts == null) return false;
            foreach (DebtState debt in state.Debts)
            {
                if (debt != null && (debt.Status == DebtStatus.Defaulted || debt.Status == DebtStatus.Seized))
                    return true;
            }
            return false;
        }

        /// <summary>Kullanılabilir yeni banka kredisi tavanı (limit - aktif banka borcu).</summary>
        public int CalculateMaxBankLoan(GameState state, IContentCatalog catalog)
        {
            string reason;
            int max;
            if (!CanTakeBankLoan(state, catalog, 0, out reason, out max)) return 0;
            return max;
        }

        public bool CanTakeBankLoan(GameState state, IContentCatalog catalog, int principal, out string reasonCode, out int maxAmount)
        {
            maxAmount = 0;
            reasonCode = "";
            if (state == null) { reasonCode = "invalid_state"; return false; }
            VenueInstanceState venue = GetActiveVenue(state);
            if (venue == null) { reasonCode = "no_venue"; return false; }
            if (HasDefaultedHistory(state)) { reasonCode = "defaulted_history"; return false; }
            int currentScore = state.Secondary != null ? state.Secondary.CreditScore : 0;
            if (currentScore < options.MinCreditScoreForBank) { reasonCode = "credit_score_too_low"; return false; }
            if (state.Debts != null)
            {
                foreach (DebtState debt in state.Debts)
                {
                    if (debt != null && debt.Source == DebtSource.Bank && debt.Status == DebtStatus.Active && debt.ConsecutiveMissed > 0)
                    { reasonCode = "missed_installments"; return false; }
                }
            }
            int limit = CalculateCreditLimit(state, catalog);
            maxAmount = Math.Max(0, limit - GetOutstandingPrincipal(state, DebtSource.Bank));
            if (maxAmount <= 0) { reasonCode = "credit_limit_exhausted"; return false; }
            if (principal > maxAmount) { reasonCode = "amount_exceeds_limit"; return false; }
            return true;
        }

        public static bool CanTakeLoanShark(int principal, out string reasonCode)
        {
            reasonCode = "";
            if (principal <= 0) { reasonCode = "invalid_principal"; return false; }
            return true;
        }

        /// <summary>Nakit ekside: maaş ödenmez, sabah borçlanma seçimi zorunludur (K29).</summary>
        public static bool NeedsEmergencyBorrowing(GameState state)
        {
            return state != null && state.Resources != null && state.Resources.Cash < 0;
        }

        public static bool IsCashNegative(GameState state) { return NeedsEmergencyBorrowing(state); }

        // ---------------------------------------------------------------- borç oluşturma

        /// <summary>Deterministik borç kimliği: aynı durum + aynı girdi aynı kimliği üretir (ARCH §0.7/§1.3).</summary>
        private static string GenerateDebtId(GameState state, DebtSource source)
        {
            int suffix = state.Debts != null ? state.Debts.Count + 1 : 1;
            while (true)
            {
                string candidate = "debt_" + source.ToString().ToLowerInvariant() + "_" + state.NightNumber + "_" + suffix;
                bool exists = false;
                if (state.Debts != null)
                {
                    foreach (DebtState existing in state.Debts)
                    {
                        if (existing != null && existing.DebtId == candidate) { exists = true; break; }
                    }
                }
                if (!exists) return candidate;
                suffix++;
            }
        }

        /// <summary>
        /// Borcu kaydeder, anaparayı nakde ekler ve kredi limiti önbelleğini günceller.
        /// İlk taksit vadesi: alındığı gecenin sonu (NextDueNight = StartNight).
        /// Çağıran taraf uygunluğu (CanTakeBankLoan / CanTakeLoanShark) önceden denetlemelidir;
        /// principal &lt;= 0 ise null döner.
        /// </summary>
        public DebtState CreateDebt(GameState state, IContentCatalog catalog, DebtSource source, int principal, string debtId)
        {
            if (state == null || state.Debts == null || state.Resources == null || principal <= 0) return null;
            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            VenueInstanceState venue = GetActiveVenue(state);
            DebtState debt = new DebtState();
            debt.DebtId = string.IsNullOrEmpty(debtId) ? GenerateDebtId(state, source) : debtId;
            debt.Source = source;
            debt.Status = DebtStatus.Active;
            debt.Principal = principal;
            debt.RemainingPrincipal = principal;
            debt.TotalInterestRate = GetTotalInterestRate(source, balance);
            debt.TermNights = GetTermNights(source, balance);
            debt.StartNight = state.NightNumber;
            debt.InstallmentAmount = CalculateInstallment(principal, source, balance);
            debt.InstallmentsPaid = 0;
            debt.ConsecutiveMissed = 0;
            debt.NextDueNight = state.NightNumber;
            debt.CollateralVenueInstanceId = venue != null ? venue.InstanceId : "";
            state.Debts.Add(debt);
            long cashAfterLoan = (long)state.Resources.Cash + principal;
            state.Resources.Cash = cashAfterLoan >= int.MaxValue ? int.MaxValue : (int)cashAfterLoan;
            CalculateCreditLimit(state, catalog);
            return debt;
        }

        public bool TryTakeDebt(GameState state, IContentCatalog catalog, DebtSource source, int principal, string debtId, out DebtState debt, out string reasonCode)
        {
            debt = null;
            reasonCode = "";
            if (state == null) { reasonCode = "invalid_state"; return false; }
            if (principal <= 0) { reasonCode = "invalid_principal"; return false; }
            if (source == DebtSource.Bank)
            {
                int max;
                if (!CanTakeBankLoan(state, catalog, principal, out reasonCode, out max)) return false;
            }
            else if (!CanTakeLoanShark(principal, out reasonCode)) return false;
            debt = CreateDebt(state, catalog, source, principal, debtId);
            return debt != null;
        }

        // ---------------------------------------------------------------- gece hesabı / haciz

        public DebtNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            DebtNightResult result = new DebtNightResult();
            if (state == null || state.Debts == null || state.Resources == null) return result;
            int night = state.NightNumber;
            // Liste kopyası: hacizde durum değişse de yineleme bozulmaz.
            List<DebtState> snapshot = new List<DebtState>(state.Debts);
            foreach (DebtState debt in snapshot)
            {
                if (debt == null || debt.Status != DebtStatus.Active) continue;
                if (debt.NextDueNight < 0 || debt.NextDueNight > night) continue;
                int amountDue = CalculateAmountDue(debt);
                if (amountDue <= 0)
                {
                    debt.Status = DebtStatus.PaidOff;
                    debt.RemainingPrincipal = 0;
                    debt.NextDueNight = -1;
                    continue;
                }
                if (state.Resources.Cash >= amountDue)
                {
                    state.Resources.Cash -= amountDue;
                    result.PaidAmount += amountDue;
                    debt.InstallmentsPaid++;
                    debt.ConsecutiveMissed = 0;
                    ApplyCreditScoreDelta(state, debt.Source == DebtSource.Bank ? options.OnTimeScoreDeltaBank : options.OnTimeScoreDeltaShark);
                    debt.RemainingPrincipal = RemainingPrincipalAfterPayments(debt);
                    if (debt.InstallmentsPaid >= debt.TermNights || CalculateRemainingTotal(debt) <= 0)
                    {
                        debt.Status = DebtStatus.PaidOff;
                        debt.RemainingPrincipal = 0;
                        debt.NextDueNight = -1;
                    }
                    else
                    {
                        debt.NextDueNight = night + 1;
                    }
                }
                else
                {
                    debt.ConsecutiveMissed++;
                    result.MissedDebtIds.Add(debt.DebtId);
                    ApplyCreditScoreDelta(state, debt.Source == DebtSource.Bank ? options.MissedScoreDeltaBank : options.MissedScoreDeltaShark);
                    if (debt.ConsecutiveMissed >= options.ConsecutiveMissesForForeclosure)
                    {
                        ApplyForeclosure(state, catalog, debt, night, amountDue, result);
                    }
                    else
                    {
                        debt.NextDueNight = night + 1;
                    }
                }
            }
            CalculateCreditLimit(state, catalog);
            return result;
        }

        private void ApplyForeclosure(GameState state, IContentCatalog catalog, DebtState debt, int night, int amountDue, DebtNightResult result)
        {
            ApplyCreditScoreDelta(state, options.ForeclosureScoreDelta);
            result.NewlyDefaultedDebtIds.Add(debt.DebtId);

            long overdue = (long)amountDue * debt.ConsecutiveMissed;
            int remainingTotal = CalculateRemainingTotal(debt);
            int target = (int)Math.Min(overdue, (long)remainingTotal);

            VenueInstanceState venue = FindVenue(state, debt.CollateralVenueInstanceId);
            if (venue == null) venue = GetActiveVenue(state);

            List<ItemPlacementState> placements = CollectPlacements(venue);
            if (placements.Count == 0)
            {
                if (venue != null)
                {
                    // Teminat mekân var ama eşya yok: mekânın kendisi el konur, oyun biter.
                    debt.Status = DebtStatus.Seized;
                    debt.NextDueNight = -1;
                    result.ForeclosureTriggered = true;
                    state.IsGameOver = true;
                    state.EndReason = GameEndReason.Foreclosed;
                }
                else
                {
                    // Sokak borcu (tefeci): el konacak mekân yok, borç temerrüde düşer.
                    debt.Status = DebtStatus.Defaulted;
                    debt.NextDueNight = -1;
                }
                return;
            }

            List<ItemPlacementState> ordered = OrderPlacementsByValueDesc(placements, catalog);
            List<ItemPlacementState> seized = new List<ItemPlacementState>();
            long seizedValueLong = 0;
            foreach (ItemPlacementState placement in ordered)
            {
                if (seizedValueLong >= target) break;
                seized.Add(placement);
                seizedValueLong += CalculatePlacementValue(placement, catalog);
            }
            foreach (ItemPlacementState placement in seized)
            {
                RemovePlacement(venue, placement);
                result.SeizedPlacementIds.Add(placement.PlacementId);
            }

            if (seizedValueLong >= remainingTotal && remainingTotal > 0)
            {
                debt.Status = DebtStatus.PaidOff;
                debt.RemainingPrincipal = 0;
                debt.NextDueNight = -1;
                debt.ConsecutiveMissed = 0;
                return;
            }

            // Burada seizedValueLong < remainingTotal (<= int.MaxValue) olduğu için dönüşüm güvenlidir.
            int seizedValue = (int)seizedValueLong;
            debt.RemainingPrincipal = Math.Max(0, debt.RemainingPrincipal - seizedValue);
            if (CollectPlacements(venue).Count == 0)
            {
                // Mekân tamamen boşaltıldı ve borç kapanmadı: haciz ile oyun biter (D-16).
                debt.Status = DebtStatus.Seized;
                debt.NextDueNight = -1;
                result.ForeclosureTriggered = true;
                state.IsGameOver = true;
                state.EndReason = GameEndReason.Foreclosed;
                return;
            }

            if (debt.RemainingPrincipal <= 0)
            {
                debt.Status = DebtStatus.PaidOff;
                debt.NextDueNight = -1;
                debt.ConsecutiveMissed = 0;
                return;
            }

            // Kısmi haciz: el konan değer anaparadan düşüldü; kalan bakiyeyi kalan
            // vadeye yeniden yapılandır. Aksi halde taksit takvimi eski toplamı
            // yeniden tahsil eder ve RemainingPrincipal sonraki ödemede eski
            // anaparadan türetilerek bakiye yeniden yükselir (çift tahsilat).
            int remainingTerm = debt.TermNights - debt.InstallmentsPaid;
            if (remainingTerm < 1) remainingTerm = 1;
            debt.Principal = debt.RemainingPrincipal;
            debt.TermNights = remainingTerm;
            debt.InstallmentsPaid = 0;
            int restructuredTotal = RoundMoneyClamped(debt.Principal * (1d + debt.TotalInterestRate));
            int restructuredInstallment = restructuredTotal / remainingTerm;
            debt.InstallmentAmount = restructuredInstallment < 1 ? 1 : restructuredInstallment;
            debt.ConsecutiveMissed = 0;
            debt.NextDueNight = night + 1;
        }

        public static VenueInstanceState FindVenue(GameState state, string instanceId)
        {
            if (state == null || state.Venues == null || string.IsNullOrEmpty(instanceId)) return null;
            foreach (VenueInstanceState venue in state.Venues)
            {
                if (venue != null && venue.InstanceId == instanceId) return venue;
            }
            return null;
        }

        public static List<ItemPlacementState> CollectPlacements(VenueInstanceState venue)
        {
            List<ItemPlacementState> list = new List<ItemPlacementState>();
            if (venue == null || venue.Rooms == null) return list;
            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room == null || room.Placements == null) continue;
                list.AddRange(room.Placements);
            }
            return list;
        }

        private static void RemovePlacement(VenueInstanceState venue, ItemPlacementState placement)
        {
            if (venue == null || venue.Rooms == null || placement == null) return;
            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room != null && room.Placements != null && room.Placements.Remove(placement)) return;
            }
        }
    }
}
