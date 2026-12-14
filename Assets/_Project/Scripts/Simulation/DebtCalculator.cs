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
    /// Banka kredisi / tefecı taksit takvimi, kredi notu ve limiti, D-16 haciz sırası.
    ///
    /// Muhasebe tanımı: <see cref="DebtState.RemainingPrincipal"/> kalan *anapara*
    /// bakiyesidir; faiz taksitlere eşit dağıtılır ve son taksitte kuruş düzeltmesi
    /// yapılır. Toplam geri ödeme = round(Principal * (1 + TotalInterestRate)).
    /// Taksit tutarı borç anında dondurulur (ARCH §2.8); son taksit kalan toplamdır.
    /// </summary>
    public class DebtCalculator : IDebtCalculator
    {
        public const int DefaultBankTermNights = 7;
        public const int DefaultLoanSharkTermNights = 5;
        public const float DefaultBankTotalInterestRate = 0.10f;
        public const float DefaultLoanSharkTotalInterestRate = 0.30f;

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
            if (source == DebtSource.LoanShark)
                return balance != null && balance.LoanSharkTotalInterestRate > 0f
                    ? balance.LoanSharkTotalInterestRate : DefaultLoanSharkTotalInterestRate;
            return balance != null && balance.BankTotalInterestRate > 0f
                ? balance.BankTotalInterestRate : DefaultBankTotalInterestRate;
        }

        public static int GetTermNights(DebtSource source, BalanceConfigData balance)
        {
            if (source == DebtSource.LoanShark)
                return balance != null && balance.LoanSharkTermNights > 0
                    ? balance.LoanSharkTermNights : DefaultLoanSharkTermNights;
            return balance != null && balance.BankTermNights > 0
                ? balance.BankTermNights : DefaultBankTermNights;
        }

        public static int CalculateTotalRepayable(int principal, DebtSource source, BalanceConfigData balance)
        {
            if (principal <= 0) return 0;
            return (int)Math.Round(principal * (1f + GetTotalInterestRate(source, balance)));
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
            int total = (int)Math.Round(debt.Principal * (1f + debt.TotalInterestRate));
            int paid;
            if (debt.InstallmentsPaid >= debt.TermNights)
                paid = total;
            else
                paid = debt.InstallmentAmount * debt.InstallmentsPaid;
            int remaining = total - paid;
            return remaining < 0 ? 0 : remaining;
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
            return (int)Math.Round(def.PriceStandard * mult);
        }

        public static int CalculateVenueValue(VenueInstanceState venue, IContentCatalog catalog)
        {
            if (venue == null || venue.Status == VenueStatus.Sold) return 0;
            int value = 0;
            VenueDefinitionData def;
            if (catalog != null && catalog.TryGetVenue(venue.VenueDefinitionId, out def) && def != null)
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
            return value;
        }

        public static int CalculateTotalVenueValue(GameState state, IContentCatalog catalog)
        {
            if (state == null || state.Venues == null) return 0;
            int total = 0;
            foreach (VenueInstanceState venue in state.Venues)
                total += CalculateVenueValue(venue, catalog);
            return total;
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
            return (int)Math.Round(CalculatePlacementValue(placement, catalog) * options.ItemSaleRatio);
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
            state.Secondary.CreditScore = ClampCreditScore(state.Secondary.CreditScore + delta);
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
            if (venueValue <= 0) return 0;
            float scoreFactor = ClampCreditScore(state.Secondary.CreditScore) / 100f;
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
            if (state.Secondary.CreditScore < options.MinCreditScoreForBank) { reasonCode = "credit_score_too_low"; return false; }
            foreach (DebtState debt in state.Debts)
            {
                if (debt != null && debt.Source == DebtSource.Bank && debt.Status == DebtStatus.Active && debt.ConsecutiveMissed > 0)
                { reasonCode = "missed_installments"; return false; }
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

        /// <summary>
        /// Borcu kaydeder, anaparayı nakde ekler ve kredi limiti önbelleğini günceller.
        /// İlk taksit vadesi: alındığı gecenin sonu (NextDueNight = StartNight).
        /// Çağıran taraf uygunluğu (CanTakeBankLoan / CanTakeLoanShark) önceden denetlemelidir;
        /// principal &lt;= 0 ise null döner.
        /// </summary>
        public DebtState CreateDebt(GameState state, IContentCatalog catalog, DebtSource source, int principal, string debtId)
        {
            if (state == null || principal <= 0) return null;
            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            VenueInstanceState venue = GetActiveVenue(state);
            DebtState debt = new DebtState();
            debt.DebtId = string.IsNullOrEmpty(debtId) ? Guid.NewGuid().ToString("N") : debtId;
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
            state.Resources.Cash += principal;
            CalculateCreditLimit(state, catalog);
            return debt;
        }

        public bool TryTakeDebt(GameState state, IContentCatalog catalog, DebtSource source, int principal, string debtId, out DebtState debt, out string reasonCode)
        {
            debt = null;
            reasonCode = "";
            if (state == null) { reasonCode = "invalid_state"; return false; }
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
            if (state == null || state.Debts == null) return result;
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

            int overdue = amountDue * debt.ConsecutiveMissed;
            int remainingTotal = CalculateRemainingTotal(debt);
            int target = Math.Min(overdue, remainingTotal);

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
            int seizedValue = 0;
            foreach (ItemPlacementState placement in ordered)
            {
                if (seizedValue >= target) break;
                seized.Add(placement);
                seizedValue += CalculatePlacementValue(placement, catalog);
            }
            foreach (ItemPlacementState placement in seized)
            {
                RemovePlacement(venue, placement);
                result.SeizedPlacementIds.Add(placement.PlacementId);
            }

            if (seizedValue >= remainingTotal && remainingTotal > 0)
            {
                debt.Status = DebtStatus.PaidOff;
                debt.RemainingPrincipal = 0;
                debt.NextDueNight = -1;
                debt.ConsecutiveMissed = 0;
                return;
            }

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

            // El koyma kaçırılan seriyi kapatır; borç kalan bakiyeyle sürer.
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
