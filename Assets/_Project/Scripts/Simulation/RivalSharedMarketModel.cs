using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Ortak pazar hesabında tek katılımcının (oyuncu ya da rakip) pay kaydı.</summary>
    public class MarketShareEntry
    {
        public string ParticipantId = "";
        public bool IsPlayer = false;
        public Neighborhood Neighborhood = Neighborhood.Harbor;
        public float Weight = 0f;
        public float Share = 0f;
        public int Customers = 0;
    }

    /// <summary>
    /// D-15 önerisi (ONAY BEKLİYOR): her mahallenin sabit müşteri havuzu cazibe/itibar
    /// ağırlığıyla, dış mekânlar payı dahil bölüşülür. Rakip geliri payından gelir,
    /// bir kısmını yeniden yatırır; lastik bant oyuncuya göre yatırım oranını ayarlar;
    /// ısısı eşeği aşan rakip baskın yiyip geriler. Katsayılar RivalGrowthOptions'tadır.
    /// </summary>
    public class RivalSharedMarketModel : IRivalGrowthModel
    {
        private readonly RivalGrowthOptions options;
        private readonly List<RivalReaction> lastReactions = new List<RivalReaction>();

        public RivalSharedMarketModel() : this(new RivalGrowthOptions()) { }

        public RivalSharedMarketModel(RivalGrowthOptions options)
        {
            this.options = options ?? new RivalGrowthOptions();
        }

        public string ModelId { get { return "shared_market"; } }
        public RivalGrowthOptions Options { get { return options; } }
        public IReadOnlyList<RivalReaction> LastReactions { get { return lastReactions; } }

        public void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            lastReactions.Clear();
            if (state == null || state.Rivals == null) return;
            float noise = rng != null ? rng.NextFloat() : 0.5f;
            int playerValue = DebtCalculator.CalculateTotalVenueValue(state, catalog);
            VenueInstanceState playerVenue = DebtCalculator.GetActiveVenue(state);
            List<MarketShareEntry> shares = CalculateShares(state, catalog, options);

            foreach (RivalState rival in state.Rivals)
            {
                if (rival == null) continue;
                int customers = 0;
                foreach (MarketShareEntry entry in shares)
                {
                    if (!entry.IsPlayer && entry.ParticipantId == rival.RivalId) { customers = entry.Customers; break; }
                }
                rival.CustomersLastNight = customers;

                float revenue = customers * options.RevenuePerCustomer;
                // Haftalık sıralama ekranı (D-14): brüt gelir gecelik birikir, snapshot'ta sıfırlanır.
                rival.LastNightRevenue = (int)Math.Round(revenue);
                rival.WeeklyRevenue += rival.LastNightRevenue;
                float upkeep = rival.VenueValue * options.UpkeepRatioOfVenueValue;
                float net = revenue - upkeep;

                float investFraction = CalculateInvestFraction(playerValue, rival.VenueValue);
                float reinvested = net > 0f ? net * investFraction : 0f;

                // Cazibe: yatırım puanı kazandırır; sıfır gelirde yavaş sönüm (asla 0'ın altına).
                float gain = reinvested > 0f ? Math.Min(options.MaxAttractionGainPerNight, reinvested / options.AttractionCostPerPoint) : 0f;
                float attraction = rival.Attraction + gain;
                if (customers == 0) attraction -= options.AttractionDecayPerNight;
                rival.Attraction = Clamp(attraction, options.MinAttraction, options.MaxAttraction);

                // İtibar: müşteri sayısına bağlı hafif sürüklenme + gürültü.
                float repDelta = Clamp((customers - 10) * 0.05f, -1f, 1f) + (noise - 0.5f) * 0.6f;
                rival.Reputation = Clamp(rival.Reputation + repDelta, 0f, 100f);

                // Isı: cazibe arttıkça hafif tırmanır; eşik aşımında baskın geriletmesi.
                rival.Heat = (int)Math.Round(Clamp(rival.Heat + gain * 0.5f + (noise - 0.5f), 0f, 100f));
                if (rival.Heat >= options.RaidHeatThreshold)
                {
                    rival.Heat = 40;
                    rival.VenueValue = (int)Math.Round(rival.VenueValue * 0.90f);
                    rival.Reputation = Clamp(rival.Reputation - 8f, 0f, 100f);
                    AddReaction(state, rival, "rival_raid_setback");
                }

                // Mekân değeri: yatırım ekler, yıpranma düşürür; gecelik büyüme tavanlı.
                int valueBefore = rival.VenueValue;
                float grown = valueBefore + reinvested - valueBefore * options.VenueDepreciationPerNight;
                float capped = Math.Min(grown, valueBefore * (1f + options.MaxVenueGrowthRatioPerNight));
                rival.VenueValue = (int)Clamp((float)Math.Round(capped), options.MinVenueValue, options.MaxVenueValue);

                rival.Cash = (int)Clamp(rival.Cash + net - reinvested, 0, options.MaxCash);

                // Oyuncu tepkileri: gerideki rakip fiyat kırar / adam ayartmaya kalkar (olay kancası).
                if (playerVenue != null && playerValue > 0)
                {
                    if (rival.VenueValue < playerValue * options.RubberBandBehindThreshold)
                    {
                        AddReaction(state, rival, "rival_price_war");
                        FlagUpsert.Set(state, "rival_pressure_" + rival.RivalId, true, state.NightNumber);
                    }
                    else if (rival.VenueValue > playerValue * options.RubberBandAheadThreshold * 2f)
                    {
                        AddReaction(state, rival, "rival_staff_poaching");
                        FlagUpsert.Set(state, "rival_pressure_" + rival.RivalId, true, state.NightNumber);
                    }
                }
                if (rival.Reputation < 0f) rival.Reputation = 0f;
                if (rival.Reputation > 100f) rival.Reputation = 100f;
            }
        }

        /// <summary>Lastik bant: oyuncunun çok önündeki temkinli, çok gerisindeki agresif yatırım yapar.</summary>
        public float CalculateInvestFraction(int playerVenueValue, int rivalVenueValue)
        {
            float fraction = options.BaseInvestFraction;
            if (playerVenueValue > 0)
            {
                if (rivalVenueValue > playerVenueValue * options.RubberBandAheadThreshold)
                    fraction *= options.RubberBandAheadFactor;
                else if (rivalVenueValue < playerVenueValue * options.RubberBandBehindThreshold)
                    fraction *= options.RubberBandBehindFactor;
            }
            if (fraction < options.MinInvestFraction) fraction = options.MinInvestFraction;
            if (fraction > options.MaxInvestFraction) fraction = options.MaxInvestFraction;
            return fraction;
        }

        /// <summary>
        /// Mahalle bazında pay hesabı. Oyuncu yalnız aktif mekânının mahallesinde yarışır;
        /// dış pay (ExternalWeight) havuzun bir kısmının başkalarına gitmesini garanti eder.
        /// </summary>
        public static List<MarketShareEntry> CalculateShares(GameState state, IContentCatalog catalog, RivalGrowthOptions opts)
        {
            if (opts == null) opts = new RivalGrowthOptions();
            List<MarketShareEntry> entries = new List<MarketShareEntry>();
            if (state == null) return entries;

            VenueInstanceState playerVenue = DebtCalculator.GetActiveVenue(state);
            Dictionary<Neighborhood, float> weightSums = new Dictionary<Neighborhood, float>();

            // Oyuncu girdisi
            MarketShareEntry playerEntry = null;
            if (playerVenue != null)
            {
                float weight = Weight(playerVenue.Metrics != null ? playerVenue.Metrics.Attraction : 0, state.Resources.Reputation);
                playerEntry = new MarketShareEntry();
                playerEntry.ParticipantId = "player";
                playerEntry.IsPlayer = true;
                playerEntry.Neighborhood = playerVenue.Neighborhood;
                playerEntry.Weight = weight;
                entries.Add(playerEntry);
                AddWeight(weightSums, playerVenue.Neighborhood, weight);
            }

            if (state.Rivals != null)
            {
                foreach (RivalState rival in state.Rivals)
                {
                    if (rival == null) continue;
                    MarketShareEntry entry = new MarketShareEntry();
                    entry.ParticipantId = rival.RivalId;
                    entry.IsPlayer = false;
                    entry.Neighborhood = rival.Neighborhood;
                    entry.Weight = Weight(rival.Attraction, rival.Reputation);
                    entries.Add(entry);
                    AddWeight(weightSums, rival.Neighborhood, entry.Weight);
                }
            }

            foreach (MarketShareEntry entry in entries)
            {
                float total = (weightSums.ContainsKey(entry.Neighborhood) ? weightSums[entry.Neighborhood] : 0f) + opts.ExternalWeight;
                entry.Share = total > 0f ? entry.Weight / total : 0f;
                int pool = opts.GetPoolCustomers(entry.Neighborhood);
                entry.Customers = (int)Math.Round(pool * entry.Share);
                if (entry.Customers < 0) entry.Customers = 0;
                if (entry.Customers > pool) entry.Customers = pool;
            }
            return entries;
        }

        public static float Weight(float attraction, float reputation)
        {
            float a = attraction < 0.01f ? 0.01f : attraction;
            float r = reputation / 100f;
            if (r < 0f) r = 0f;
            if (r > 1f) r = 1f;
            return a * (0.5f + r);
        }

        private static void AddWeight(Dictionary<Neighborhood, float> sums, Neighborhood hood, float weight)
        {
            if (!sums.ContainsKey(hood)) sums[hood] = 0f;
            sums[hood] += weight;
        }

        private void AddReaction(GameState state, RivalState rival, string code)
        {
            RivalReaction reaction = new RivalReaction();
            reaction.RivalId = rival.RivalId;
            reaction.ReactionCode = code;
            reaction.NightNumber = state.NightNumber;
            lastReactions.Add(reaction);
        }

        internal static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
