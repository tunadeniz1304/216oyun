using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Saf gece simülatörü. Gerçek zamanlı akış <see cref="SimulateSlice"/> dilimleriyle,
    /// toplu hesap <see cref="SimulateWholeNight"/> ile yapılır.
    /// Ekonomik toplamlar gece seviyesinde tek müşteri listesinden üretilir; dilim sayısı
    /// sonucu değiştirmez, dilimler yalnızca listenin parçalarını açar.
    /// Nakdi/ısıyı yalnızca <see cref="CompleteNight"/> değiştirir.
    ///
    /// Personel entegrasyonu (WP5 ile sabit): StaffNightCalculator nakde dokunmaz.
    /// CompleteNight önce geliri nakde yazar, sonra ApplyNight'ı çağırır ve
    /// WagesPaid + TheftAmount'u tek noktada düşer; Expenses.Wages = WagesPaid ve
    /// Career.TotalWagesPaid += WagesPaid buradadır. Muhbir ısısı bu simülatörce
    /// StaffNightModifiers.InformantHeatPerNight üzerinden uygulanır.
    /// Açıkça null enjekte edilirse maaşlar Snapshot'tan düşülür (test kısayolu yedeği).
    /// Borç entegrasyonu (WP7 ile sabit): DebtCalculator.ApplyNight taksiti NAKİTTEN
    /// KENDİSİ düşer (ARCH §2.5 borç gece hesabı yazarıdır) ve PaidAmount'u yalnızca
    /// raporlama için döner. CompleteNight geliri ve maaşları yazdıktan SONRA
    /// ApplyNight'ı çağırır ama PaidAmount'u İKİNCİ KEZ DÜŞMEZ; düşerse taksit çift
    /// ödenir. MilestoneEvaluator da ödül nakdini kendisi yazar; burada yalnızca
    /// tamamlanan kimlikler rapora işlenir.
    /// </summary>
    public class NightSimulator : INightSimulator
    {
        private readonly IEconomyCalculator _economy;
        private readonly IPassiveVenueSimulator _passive;
        private readonly CustomerSpawner _spawner;
        private readonly IStaffNightCalculator _staffCalculator;
        private readonly IDebtCalculator _debtCalculator;
        private readonly IMilestoneEvaluator _milestoneEvaluator;

        private NightContext _context;

        public NightSimulator()
            : this(new EconomyCalculator(), new PassiveVenueSimulator(), new StaffNightCalculator(), null, null)
        {
        }

        public NightSimulator(IEconomyCalculator economy, IPassiveVenueSimulator passive,
            IStaffNightCalculator staffCalculator = null,
            IDebtCalculator debtCalculator = null,
            IMilestoneEvaluator milestoneEvaluator = null)
        {
            _economy = economy ?? new EconomyCalculator();
            _passive = passive ?? new PassiveVenueSimulator();
            _spawner = new CustomerSpawner(_economy);
            _staffCalculator = staffCalculator;
            _debtCalculator = debtCalculator;
            _milestoneEvaluator = milestoneEvaluator;
        }

        public NightSimulationState BeginNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (catalog == null) throw new ArgumentNullException("catalog");

            BalanceConfigData balance = catalog.Balance ?? new BalanceConfigData();
            NightSimulationState sim = new NightSimulationState();
            sim.NightNumber = state.NightNumber;
            sim.Mode = state.CurrentMode;
            sim.TotalSlicesPlanned = Math.Max(1, balance.NightSliceCount);
            sim.SliceIndex = 0;

            if (state.Resources != null)
            {
                state.Resources.TonightSatisfaction = EconomyBalanceDefaults.SatisfactionBase;
            }

            // BUG-R3-04: olay günlüğü gece başında sıfırlanır; gece boyunca
            // EventsEffectApplier tarafından doldurulur.
            if (state.TonightPlan != null)
            {
                state.TonightPlan.EventCashDeltaTonight = 0;
                state.TonightPlan.EventHeatDeltaTonight = 0f;
                state.TonightPlan.EventReputationDeltaTonight = 0f;
                state.TonightPlan.EventTrustDeltaTonight = 0f;
            }

            _context = CreateContext(state, sim, catalog, rng, 0);
            return sim;
        }

        /// <summary>Tek dilim: sıradaki müşteri grubunu açar, koşan memnuniyet ortalamasını günceller.</summary>
        public NightSliceResult SimulateSlice(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (sim == null) throw new ArgumentNullException("sim");
            if (catalog == null) throw new ArgumentNullException("catalog");

            NightContext ctx = GetOrCreateContext(state, sim, catalog, rng);
            int sliceIndex = sim.SliceIndex;
            NightSliceResult result = new NightSliceResult();
            result.SliceIndex = sliceIndex;

            if (!ctx.IsStreet && ctx.Snapshot != null)
            {
                int chunk = NextChunkSize(ctx, sim);
                int betSum = 0;
                int gamingSum = 0;
                int drinkSum = 0;
                float satisfactionSum = 0f;
                int taken = 0;
                for (int i = 0; i < chunk && ctx.NextCustomerIndex < ctx.Customers.Count; i++)
                {
                    NightCustomerRecord record = ctx.Customers[ctx.NextCustomerIndex];
                    ctx.NextCustomerIndex++;
                    taken++;
                    betSum += record.BetAmount;
                    gamingSum += record.GamingRevenue;
                    drinkSum += record.DrinkRevenue;
                    satisfactionSum += record.Satisfaction;
                    ApplyRecord(sim, record);
                }

                sim.SliceIndex++;
                result.CustomersArrivedThisSlice = taken;
                result.GrossRevenueThisSlice = gamingSum + drinkSum;
                result.SatisfactionAverageThisSlice = taken > 0
                    ? satisfactionSum / taken
                    : RunningSatisfaction(sim);
                if (state.Resources != null)
                {
                    state.Resources.TonightSatisfaction = RunningSatisfaction(sim);
                }
            }
            else
            {
                sim.SliceIndex++;
                result.SatisfactionAverageThisSlice = RunningSatisfaction(sim);
            }

            result.IsLastSlice = sim.SliceIndex >= Math.Max(1, sim.TotalSlicesPlanned);
            return result;
        }

        /// <summary>
        /// Geceyi kapatır: kalan müşterileri de kesinleştirir, beş gider kalemini nakde uygular,
        /// itibar/ısı/güven değişimlerini yazar, pasif mekânları, hile yakalanmasını ve
        /// dayanıklılığı işler. NightNumber'ı ilerletmez (sahibi NightController / WP1).
        /// Aynı sim için ikinci çağrı aynı raporu döndürür, geceyi iki kez uygulamaz.
        /// </summary>
        public NightReport CompleteNight(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng)
        {
            if (state == null) throw new ArgumentNullException("state");
            if (catalog == null) throw new ArgumentNullException("catalog");
            if (sim == null)
            {
                sim = BeginNight(state, catalog, rng);
            }

            NightContext ctx = GetOrCreateContext(state, sim, catalog, rng);
            if (ctx.IsCompleted && ctx.Report != null && object.ReferenceEquals(ctx.CompletedSim, sim))
            {
                return ctx.Report;
            }

            BalanceConfigData balance = catalog.Balance ?? new BalanceConfigData();
            NightReport report = new NightReport();
            report.NightNumber = sim.NightNumber;
            report.Mode = sim.Mode;
            report.AverageSatisfaction = RunningSatisfaction(sim);

            if (ctx.IsStreet || ctx.Snapshot == null)
            {
                // Sokak gecesi WP9'undur; mekân simülatörü sokakta gelir/gider/ısı değiştirmez.
                // Borç vadesi sokakta da gelebilir (tefeci şartsızdır, BALANCE §8): enjekte
                // edilmiş DebtCalculator çağrılır; taksiti nakitten kendisi düşer, burada
                // ikinci kez düşülmez.
                report.AverageSatisfaction = state.Resources != null ? state.Resources.TonightSatisfaction : 50f;
                report.CashBeforeNight = ctx.CashAtNightStart;
                if (_debtCalculator != null)
                {
                    IGameRandom streetDebtRng = new SystemRandomSource(
                        SeedMixer.Derive(state.MasterSeed, StreamIds.Debt, sim.NightNumber, 0, 0));
                    DebtNightResult streetDebtResult = _debtCalculator.ApplyNight(state, catalog, streetDebtRng);
                    if (streetDebtResult != null)
                    {
                        report.DebtInstallmentPaid = streetDebtResult.PaidAmount;
                        if (streetDebtResult.ForeclosureTriggered)
                        {
                            report.ForeclosureTriggered = true;
                            report.MajorEventIds.Add("foreclosure");
                            report.EndReasonCode = "foreclosed";
                            state.IsGameOver = true;
                            state.EndReason = GameEndReason.Foreclosed;
                        }
                    }
                }
                report.CashAfter = state.Resources != null ? state.Resources.Cash : 0;
                FinishContext(ctx, sim, report);
                return report;
            }

            MaterializeRemaining(ctx, sim);

            float averageSatisfaction = sim.SatisfactionSamples > 0
                ? sim.SatisfactionSum / sim.SatisfactionSamples : 50f;
            report.AverageSatisfaction = averageSatisfaction;

            ExpenseBreakdown expenses = new ExpenseBreakdown();
            expenses.Rent = ctx.PlannedExpenses.Rent;
            expenses.Electricity = ctx.PlannedExpenses.Electricity;
            expenses.Maintenance = ctx.PlannedExpenses.Maintenance;
            expenses.Agreements = ctx.PlannedExpenses.Agreements;

            int theftAmount = Math.Max(0, sim.TheftAmount);
            // Yedek yol (staffCalculator null): maaşlar snapshot borcu üzerinden düşülür.
            expenses.Wages = ctx.PlannedExpenses.Wages;
            int wagesDue = Math.Max(0, ctx.PlannedExpenses.Wages);
            // Muhbir ısısı bu gece için ApplyNight öncesi anlık görüntüden alınır;
            // WP5 ApplyNight izin listesini temizleyip istifa çıkarabilir.
            float informantHeat = StaffNightModifiers.Compute(state).InformantHeatPerNight;

            int passiveNet = 0;
            float passiveHeat = 0f;
            var passiveResults = new List<PassiveVenueResult>();
            ApplyPassiveVenues(state, catalog, rng, ref passiveNet, ref passiveHeat, passiveResults);

            int riggedCount = 0;
            int caughtCount = 0;
            for (int i = 0; i < ctx.Snapshot.AllPlacements.Count; i++)
            {
                if (ctx.Snapshot.AllPlacements[i].IsRiggedEffective)
                {
                    riggedCount++;
                }
            }
            float trustDelta = ApplyRigCatches(state, ctx, balance, ref caughtCount);
            // BALANCE 2.5: güven değişimi = (ortalama - 70) * 0,1; hile yakalanması üstüne -20/masa.
            if (sim.SatisfactionSamples > 0)
            {
                trustDelta += (averageSatisfaction - 70f) * 0.1f;
            }

            List<VenuePlacementSnapshot> newlyBroken = ApplyDurability(state, ctx);
            expenses.Maintenance += RepairCostFor(state, ctx, newlyBroken, balance);

            int incidentCount = Math.Max(0, sim.IncidentCount) + caughtCount;

            // BUG-R3-04: gece içindeki dış nakit hareketi (olaylar + oyuncunun
            // masa oyunları) simülatör hareketlerinden ÖNCE ölçülür. Olay
            // payı applier günlüğünden gelir; kalanı gece içi masa oyunudur.
            int externalCashDelta = (state.Resources != null ? state.Resources.Cash : 0) - ctx.CashAtNightStart;
            int eventsCashDelta = state.TonightPlan != null ? state.TonightPlan.EventCashDeltaTonight : 0;
            float eventsHeatDelta = state.TonightPlan != null ? state.TonightPlan.EventHeatDeltaTonight : 0f;
            float eventsReputationDelta = state.TonightPlan != null ? state.TonightPlan.EventReputationDeltaTonight : 0f;
            float eventsTrustDelta = state.TonightPlan != null ? state.TonightPlan.EventTrustDeltaTonight : 0f;

            // Nakit sırası (ARCH §4.1 Report, §4.2, §6.2, §6.4):
            // 1) Bu gecenin geliri önce nakde yazılır (maaş/borç ödeme kararları güncel bakiyeyi görür).
            // 2) WP5 StaffNightCalculator nakde dokunmaz; WagesPaid + TheftAmount burada tek seferde düşülür.
            // 3) Diğer dört gider kalemi + pasif net yazılır.
            // 4) WP7 DebtCalculator.ApplyNight taksiti nakitten KENDİSİ düşer; PaidAmount burada
            //    tekrar düşülmez (çift ödeme olurdu). Borç taksiti rapora ayrı
            //    satır (DebtInstallmentPaid) olarak girer, nete girmez.
            // NetProfit = işletme neti + dış nakit hareketi (olaylar dahil):
            // CashAfter - CashBeforeNight == NetProfit - DebtInstallmentPaid.
            if (state.Resources != null)
            {
                state.Resources.Cash += sim.GrossGamingRevenue + sim.DrinkRevenue;
            }
            if (_staffCalculator != null)
            {
                IGameRandom staffRng = rng ?? new SystemRandomSource(
                    SeedMixer.Derive(ctx.SeedBase, StreamIds.Staff, sim.NightNumber, 0, 0));
                StaffNightResult staffResult = _staffCalculator.ApplyNight(state, catalog, staffRng);
                if (staffResult != null)
                {
                    expenses.Wages = Math.Max(0, staffResult.WagesPaid);
                    wagesDue = Math.Max(0, staffResult.WagesDue);
                    theftAmount += Math.Max(0, staffResult.TheftAmount);
                }
            }
            if (state.Resources != null)
            {
                state.Resources.Cash -= expenses.Wages + theftAmount;
                state.Resources.Cash -= expenses.Rent + expenses.Electricity
                    + expenses.Maintenance + expenses.Agreements;
                state.Resources.Cash += passiveNet;
            }

            bool foreclosure = false;
            int debtInstallmentPaid = 0;
            if (_debtCalculator != null)
            {
                IGameRandom debtRng = new SystemRandomSource(
                    SeedMixer.Derive(state.MasterSeed, StreamIds.Debt, sim.NightNumber, 0, 0));
                DebtNightResult debtResult = _debtCalculator.ApplyNight(state, catalog, debtRng);
                if (debtResult != null)
                {
                    // PaidAmount yalnızca bilgilendirme içindir; DebtCalculator nakdi zaten düşmüştür.
                    debtInstallmentPaid = debtResult.PaidAmount;
                    foreclosure = debtResult.ForeclosureTriggered;
                }
            }

            int activeNet = sim.GrossGamingRevenue + sim.DrinkRevenue - theftAmount - expenses.Total;
            int netProfit = activeNet + passiveNet + externalCashDelta;

            if (_staffCalculator == null)
            {
                ApplyFallbackStaffNight(ctx);
            }

            int whaleCount = 0;
            for (int i = 0; i < ctx.Customers.Count; i++)
            {
                if (ctx.Customers[i].ArchetypeKind == CustomerArchetypeKind.Whale)
                {
                    whaleCount++;
                }
            }
            if (state.Career != null)
            {
                state.Career.NightsPlayed++;
                state.Career.TotalProfitLifetime += netProfit;
                if (netProfit > state.Career.BestSingleNightProfit)
                {
                    state.Career.BestSingleNightProfit = netProfit;
                }
                state.Career.TotalCustomersServed += sim.CustomersArrived;
                state.Career.TotalWagesPaid += expenses.Wages;
                state.Career.WhalesServedTotal += whaleCount;
                if (caughtCount > 0)
                {
                    state.Career.RiggedTablesCaughtTotal += caughtCount;
                }
            }

            float reputationBefore = state.Resources != null ? state.Resources.Reputation : 0f;
            float intendedRepDelta = sim.SatisfactionSamples > 0 ? (averageSatisfaction - 50f) / 10f : 0f;
            if (state.Resources != null)
            {
                state.Resources.Reputation = Clamp100(state.Resources.Reputation + intendedRepDelta);
                state.Resources.LastNightSatisfaction = averageSatisfaction;
                state.Resources.TonightSatisfaction = averageSatisfaction;
            }
            float appliedRepDelta = (state.Resources != null ? state.Resources.Reputation : reputationBefore) - reputationBefore;

            float trustBefore = state.Resources != null ? state.Resources.CustomerTrust : 50f;
            if (state.Resources != null)
            {
                state.Resources.CustomerTrust = Clamp100(state.Resources.CustomerTrust + trustDelta);
            }
            float appliedTrustDelta = (state.Resources != null ? state.Resources.CustomerTrust : trustBefore) - trustBefore;

            int incidentSeverity = incidentCount * EconomyBalanceDefaults.IncidentHeatSeverityPerIncident;
            EconomyCalculator concreteEconomy = _economy as EconomyCalculator;
            float heatMainDelta = concreteEconomy != null
                ? concreteEconomy.CalculateHeatDelta(state, balance, netProfit, riggedCount, incidentSeverity, ctx.Snapshot.Concealment)
                : _economy.CalculateHeatDelta(state, balance, netProfit, riggedCount, incidentSeverity);
            float heatBefore = state.Resources != null ? state.Resources.Heat : 0f;
            if (state.Resources != null)
            {
                // Muhbir ısısı (WP5 StaffNightModifiers) ana ısı tablosunun üstüne eklenir.
                state.Resources.Heat = Clamp100(state.Resources.Heat + heatMainDelta + passiveHeat + informantHeat);
            }
            float appliedHeatDelta = (state.Resources != null ? state.Resources.Heat : heatBefore) - heatBefore;
            bool raid = state.Resources != null && state.Resources.Heat >= 100f;

            int milestoneCashDelta = 0;
            if (_milestoneEvaluator != null)
            {
                // Kilometre taşı ödülü nakdi evaluator tarafından kasaya
                // yazılır; rapor değişmezliğini korumak için farkı
                // NetProfit/OtherCashDelta'ya al (CashAfter aşağıda güncelden okunur).
                int cashBeforeMilestone = state.Resources != null ? state.Resources.Cash : 0;
                IReadOnlyList<MilestoneCompletionInfo> infos = _milestoneEvaluator.Evaluate(state, catalog);
                milestoneCashDelta = (state.Resources != null ? state.Resources.Cash : cashBeforeMilestone) - cashBeforeMilestone;
                if (infos != null)
                {
                    for (int i = 0; i < infos.Count; i++)
                    {
                        if (infos[i] != null && !string.IsNullOrEmpty(infos[i].MilestoneId))
                        {
                            report.MilestoneIdsCompleted.Add(infos[i].MilestoneId);
                        }
                    }
                }
                if (milestoneCashDelta != 0)
                {
                    netProfit += milestoneCashDelta;
                    if (state.Career != null)
                    {
                        state.Career.TotalProfitLifetime += milestoneCashDelta;
                        if (netProfit > state.Career.BestSingleNightProfit)
                        {
                            state.Career.BestSingleNightProfit = netProfit;
                        }
                    }
                }
            }

            report.CustomersServed = sim.CustomersArrived;
            report.TotalBet = sim.TotalBetAmount;
            report.GrossGamingRevenue = sim.GrossGamingRevenue;
            report.DrinkRevenue = sim.DrinkRevenue;
            report.TheftAmount = theftAmount;
            report.IncidentCount = incidentCount;
            report.Expenses = expenses;
            report.WagesDue = wagesDue;
            report.WagesPlanned = ctx.PlannedExpenses != null ? ctx.PlannedExpenses.Wages : 0;
            report.PassiveNetTotal = passiveNet;
            report.PassiveVenues = passiveResults;
            // D-14 haftalık sıralama ekranı: oyuncunun brüt mekân geliri hafta boyunca birikir.
            state.WeeklyPlayerIncome += sim.GrossGamingRevenue + sim.DrinkRevenue;
            report.NetProfit = netProfit;
            // Olay kaynak değişimleri de toplam gece değişimine girer
            // (olaylar CompleteNight'tan önce uygulandığı için "applied"
            // değerler yalnızca kapanış payını ölçer).
            report.EventsCashDelta = eventsCashDelta;
            report.OtherCashDelta = externalCashDelta - eventsCashDelta + milestoneCashDelta;
            report.EventsHeatDelta = eventsHeatDelta;
            report.EventsReputationDelta = eventsReputationDelta;
            report.EventsTrustDelta = eventsTrustDelta;
            report.DebtInstallmentPaid = debtInstallmentPaid;
            report.CashBeforeNight = ctx.CashAtNightStart;
            report.ReputationDelta = appliedRepDelta + eventsReputationDelta;
            report.HeatDelta = appliedHeatDelta + eventsHeatDelta;
            report.CustomerTrustDelta = appliedTrustDelta + eventsTrustDelta;
            report.CashAfter = state.Resources != null ? state.Resources.Cash : 0;
            report.RaidTriggered = raid;
            report.ForeclosureTriggered = foreclosure;
            if (caughtCount > 0)
            {
                report.MajorEventIds.Add("rigged_table_caught");
            }
            if (raid)
            {
                report.MajorEventIds.Add("raid_triggered");
                report.EndReasonCode = "raid";
            }
            if (foreclosure)
            {
                report.MajorEventIds.Add("foreclosure");
                report.EndReasonCode = "foreclosed";
                state.IsGameOver = true;
                state.EndReason = GameEndReason.Foreclosed;
            }

            FinishContext(ctx, sim, report);
            return report;
        }

        /// <summary>Tek seferde tüm gece: Begin + bütün dilimler + Complete.</summary>
        public NightReport SimulateWholeNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            NightSimulationState sim = BeginNight(state, catalog, rng);
            while (sim.SliceIndex < Math.Max(1, sim.TotalSlicesPlanned))
            {
                SimulateSlice(state, sim, catalog, rng);
            }
            return CompleteNight(state, sim, catalog, rng);
        }

        public NightReport SimulateWholeNight(GameState state, IContentCatalog catalog)
        {
            return SimulateWholeNight(state, catalog, null);
        }

        private NightContext GetOrCreateContext(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng)
        {
            int nightNumber = sim.NightNumber != 0 ? sim.NightNumber : state.NightNumber;
            VenueInstanceState active = VenueSnapshotCalculator.FindActiveVenue(state);
            string venueId = active != null ? (active.InstanceId ?? "") : "";

            if (_context != null && !_context.IsCompleted
                && _context.NightNumber == nightNumber
                && _context.MasterSeed == state.MasterSeed
                && _context.VenueInstanceId == venueId)
            {
                return _context;
            }
            if (_context != null && _context.IsCompleted
                && object.ReferenceEquals(_context.CompletedSim, sim)
                && _context.Report != null)
            {
                return _context;
            }

            int alreadyRevealed = Math.Min(sim.CustomersArrived, int.MaxValue);
            _context = CreateContext(state, sim, catalog, rng, alreadyRevealed);
            return _context;
        }

        private NightContext CreateContext(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng, int alreadyRevealed)
        {
            NightContext ctx = new NightContext();
            ctx.NightNumber = sim.NightNumber != 0 ? sim.NightNumber : state.NightNumber;
            ctx.MasterSeed = state.MasterSeed;
            ctx.IsStreet = state.CurrentMode == NightMode.Street;
            ctx.CashAtNightStart = state.Resources != null ? state.Resources.Cash : 0;

            VenueInstanceState active = VenueSnapshotCalculator.FindActiveVenue(state);
            ctx.VenueInstanceId = active != null ? (active.InstanceId ?? "") : "";

            if (sim.NightNumber == 0)
            {
                sim.NightNumber = ctx.NightNumber;
            }
            if (sim.Mode == NightMode.Street && state.CurrentMode == NightMode.Venue)
            {
                sim.Mode = state.CurrentMode;
            }

            if (ctx.IsStreet || active == null)
            {
                ctx.Snapshot = null;
                ctx.Customers = new List<NightCustomerRecord>();
                ctx.PlannedExpenses = new ExpenseBreakdown();
                return ctx;
            }

            ctx.Snapshot = VenueSnapshotCalculator.Calculate(state, active, catalog);

            int seedBase = state.MasterSeed;
            if (seedBase == 0 && rng != null)
            {
                // MasterSeed sözleşmede her yeni oyunda üretilir; 0 yalnızca test kısayoludur.
                seedBase = rng.NextInt(-1000000000, 1000000000);
            }
            ctx.SeedBase = seedBase;
            IGameRandom nightRng = new SystemRandomSource(
                SeedMixer.Derive(seedBase, StreamIds.NightCustomers, ctx.NightNumber, 0, 0));
            ctx.Customers = _spawner.GenerateCustomers(state, ctx.Snapshot, catalog, nightRng);
            ctx.NextCustomerIndex = Math.Min(Math.Max(0, alreadyRevealed), ctx.Customers.Count);

            ExpenseBreakdown planned = new ExpenseBreakdown();
            planned.Rent = ctx.Snapshot.Rent;
            planned.Wages = ctx.Snapshot.WagesDue;
            planned.Electricity = ctx.Snapshot.Electricity;
            planned.Maintenance = ctx.Snapshot.Maintenance;
            planned.Agreements = state.TonightPlan != null ? Math.Max(0, state.TonightPlan.BribePaidTonight) : 0;
            if (ctx.Snapshot.HasAccountant)
            {
                // Muhasebeci indirimi yalnızca kira + işletmeye uygulanır (BALANCE 2.3).
                float discount = 1f - EconomyBalanceDefaults.AccountantExpenseDiscountFraction;
                planned.Rent = (int)Math.Round(planned.Rent * discount);
                planned.Electricity = (int)Math.Round(planned.Electricity * discount);
            }
            ctx.PlannedExpenses = planned;
            return ctx;
        }

        private static int NextChunkSize(NightContext ctx, NightSimulationState sim)
        {
            int remainingCustomers = ctx.Customers.Count - ctx.NextCustomerIndex;
            if (remainingCustomers <= 0)
            {
                return 0;
            }
            int plannedSlices = Math.Max(1, sim.TotalSlicesPlanned);
            int remainingSlices = plannedSlices - sim.SliceIndex;
            if (remainingSlices <= 1)
            {
                return remainingCustomers;
            }
            return (int)Math.Ceiling(remainingCustomers / (double)remainingSlices);
        }

        private static void ApplyRecord(NightSimulationState sim, NightCustomerRecord record)
        {
            sim.CustomersArrived++;
            sim.TotalBetAmount += record.BetAmount;
            sim.GrossGamingRevenue += record.GamingRevenue;
            sim.DrinkRevenue += record.DrinkRevenue;
            sim.SatisfactionSum += record.Satisfaction;
            sim.SatisfactionSamples++;
            for (int i = 0; i < sim.ArchetypeCounts.Count; i++)
            {
                if (sim.ArchetypeCounts[i].Kind == record.ArchetypeKind)
                {
                    sim.ArchetypeCounts[i].CustomerCount++;
                    sim.ArchetypeCounts[i].TotalBet += record.BetAmount;
                    return;
                }
            }
            ArchetypeCountState entry = new ArchetypeCountState();
            entry.Kind = record.ArchetypeKind;
            entry.CustomerCount = 1;
            entry.TotalBet = record.BetAmount;
            sim.ArchetypeCounts.Add(entry);
        }

        private static void MaterializeRemaining(NightContext ctx, NightSimulationState sim)
        {
            while (ctx.NextCustomerIndex < ctx.Customers.Count)
            {
                ApplyRecord(sim, ctx.Customers[ctx.NextCustomerIndex]);
                ctx.NextCustomerIndex++;
            }
        }

        private void ApplyPassiveVenues(GameState state, IContentCatalog catalog, IGameRandom rng, ref int passiveNet, ref float passiveHeat, List<PassiveVenueResult> results)
        {
            if (state.Venues == null)
            {
                return;
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState venue = state.Venues[i];
                if (venue == null || venue.Status != VenueStatus.Passive)
                {
                    continue;
                }
                PassiveVenueResult result = _passive.SimulatePassiveNight(state, venue, catalog, rng);
                if (result == null)
                {
                    continue;
                }
                passiveNet += result.NetCash;
                passiveHeat += result.HeatDelta;
                venue.LastPassiveNetCash = result.NetCash;
                venue.LastPassiveHeatDelta = (int)Math.Round(result.HeatDelta);
                // Gece raporu satırları (HC UI bu listeyi çizer); kopya saklanır, simülatör nesnesi paylaşılmaz.
                if (results != null)
                {
                    results.Add(new PassiveVenueResult
                    {
                        VenueInstanceId = result.VenueInstanceId,
                        NetCash = result.NetCash,
                        HeatDelta = result.HeatDelta,
                        ReputationDelta = result.ReputationDelta
                    });
                }
            }
        }

        private float ApplyRigCatches(GameState state, NightContext ctx, BalanceConfigData balance, ref int caughtCount)
        {
            IGameRandom rigRng = new SystemRandomSource(
                SeedMixer.Derive(ctx.SeedBase, StreamIds.NightEvents, ctx.NightNumber, 999, 0));
            float trustDelta = 0f;
            for (int i = 0; i < ctx.Snapshot.AllPlacements.Count; i++)
            {
                VenuePlacementSnapshot ps = ctx.Snapshot.AllPlacements[i];
                if (!ps.IsRiggedEffective || ps.Placement == null)
                {
                    continue;
                }
                float chance;
                switch (ps.Placement.RigRiskTier)
                {
                    case RiskTier.High: chance = balance.RigCatchChanceHigh; break;
                    case RiskTier.Medium: chance = balance.RigCatchChanceMedium; break;
                    default: chance = balance.RigCatchChanceLow; break;
                }
                if (rigRng.NextBool(ClampFloat(chance)))
                {
                    caughtCount++;
                    trustDelta -= 20f;
                }
            }
            return trustDelta;
        }

        private List<VenuePlacementSnapshot> ApplyDurability(GameState state, NightContext ctx)
        {
            List<VenuePlacementSnapshot> newlyBroken = new List<VenuePlacementSnapshot>();
            bool hasTechnician = ctx.Snapshot.HasTechnician;
            IGameRandom rng = new SystemRandomSource(
                SeedMixer.Derive(ctx.SeedBase, StreamIds.NightEvents, ctx.NightNumber, 998, 0));
            for (int i = 0; i < ctx.Snapshot.AllPlacements.Count; i++)
            {
                VenuePlacementSnapshot ps = ctx.Snapshot.AllPlacements[i];
                if (ps.Item == null || !ps.Item.CanBreak || ps.Placement == null || ps.Placement.IsBroken)
                {
                    continue;
                }
                float qualityMult = ps.Placement.Quality == ItemQuality.Cheap
                    ? EconomyBalanceDefaults.CheapDurabilityLossMultiplier
                    : (ps.Placement.Quality == ItemQuality.Luxury
                        ? EconomyBalanceDefaults.LuxuryDurabilityLossMultiplier : 1f);
                int loss = (int)Math.Round(ps.Item.DurabilityLossPerNight * qualityMult);
                ps.Placement.Durability = ClampInt(ps.Placement.Durability - Math.Max(0, loss), 0, 100);

                float chance = 0f;
                if (ps.Placement.Durability <= 0)
                {
                    chance = 1f;
                }
                else if (ps.Placement.Durability < EconomyBalanceDefaults.DurabilityRiskThreshold)
                {
                    float below = (EconomyBalanceDefaults.DurabilityRiskThreshold - ps.Placement.Durability)
                        / (float)EconomyBalanceDefaults.DurabilityRiskThreshold;
                    chance = below * EconomyBalanceDefaults.BreakChanceAtZeroDurability;
                }
                if (hasTechnician)
                {
                    chance *= EconomyBalanceDefaults.TechnicianBreakChanceMultiplier;
                }
                if (chance > 0f && rng.NextBool(chance))
                {
                    ps.Placement.IsBroken = true;
                    newlyBroken.Add(ps);
                }
            }
            return newlyBroken;
        }

        /// <summary>Bakım kalemi: o gece bozulan eşyaların onarımı (fiyat * RepairCostRatio, teknisyenle x0,8).</summary>
        private static int RepairCostFor(GameState state, NightContext ctx, List<VenuePlacementSnapshot> newlyBroken, BalanceConfigData balance)
        {
            if (newlyBroken == null || newlyBroken.Count == 0)
            {
                return 0;
            }
            float techMult = ctx.Snapshot.HasTechnician ? EconomyBalanceDefaults.TechnicianRepairCostMultiplier : 1f;
            int total = 0;
            for (int i = 0; i < newlyBroken.Count; i++)
            {
                VenuePlacementSnapshot ps = newlyBroken[i];
                float qualityPriceMult = ps.Placement.Quality == ItemQuality.Cheap
                    ? balance.QualityPriceMultiplierCheap
                    : (ps.Placement.Quality == ItemQuality.Luxury
                        ? balance.QualityPriceMultiplierLuxury
                        : balance.QualityPriceMultiplierStandard);
                float price = ps.Item.PriceStandard * qualityPriceMult;
                total += (int)Math.Round(price * balance.RepairCostRatio * techMult);
            }
            return total;
        }

        private static void ApplyFallbackStaffNight(NightContext ctx)
        {
            // Açıkça null enjekte edilen durumlar için basit yedek: maaş gideri
            // CompleteNight'ta zaten düşüldü; burada yalnızca yorgunluk/çalışma geçmişi ilerletilir.
            for (int i = 0; i < ctx.Snapshot.WorkingStaff.Count; i++)
            {
                StaffMemberState staff = ctx.Snapshot.WorkingStaff[i];
                staff.Fatigue = ClampInt(staff.Fatigue + EconomyBalanceDefaults.FatiguePerNight, 0, 100);
                staff.NightsEmployed++;
                staff.ConsecutiveNightsWorked++;
            }
            for (int i = 0; i < ctx.Snapshot.OnLeaveStaff.Count; i++)
            {
                StaffMemberState staff = ctx.Snapshot.OnLeaveStaff[i];
                staff.Fatigue = 0;
                staff.ConsecutiveNightsWorked = 0;
            }
        }

        private static float RunningSatisfaction(NightSimulationState sim)
        {
            if (sim.SatisfactionSamples <= 0)
            {
                return EconomyBalanceDefaults.SatisfactionBase;
            }
            return sim.SatisfactionSum / sim.SatisfactionSamples;
        }

        private static void FinishContext(NightContext ctx, NightSimulationState sim, NightReport report)
        {
            ctx.IsCompleted = true;
            ctx.CompletedSim = sim;
            ctx.Report = report;
        }

        private static float Clamp100(float v)
        {
            if (float.IsNaN(v)) return 0f;
            if (v < 0f) return 0f;
            if (v > 100f) return 100f;
            return v;
        }

        private static float ClampFloat(float v)
        {
            if (float.IsNaN(v)) return 0f;
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        private static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        private class NightContext
        {
            public int NightNumber;
            public int MasterSeed;
            public int SeedBase;
            public string VenueInstanceId = "";
            public bool IsStreet;
            public int CashAtNightStart;
            public VenueNightSnapshot Snapshot;
            public List<NightCustomerRecord> Customers = new List<NightCustomerRecord>();
            public int NextCustomerIndex;
            public ExpenseBreakdown PlannedExpenses = new ExpenseBreakdown();
            public bool IsCompleted;
            public NightSimulationState CompletedSim;
            public NightReport Report;
        }
    }
}
