using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Sözleşmedeki IRivalSimulator sarmalayıcısı: seçili büyüme modelini gecelik
    /// çalıştırır, canlı sıralamayı günceller, hafta gecesinde (7'de bir, D-14)
    /// snapshot alır. Snapshot aynı gece için tekildir (yeniden çağrı çoğaltmaz).
    /// </summary>
    public class RivalSimulator : IRivalSimulator
    {
        private readonly IRivalGrowthModel model;
        private IContentCatalog lastCatalog;

        public RivalSimulator(IRivalGrowthModel model)
        {
            this.model = model ?? new RivalSharedMarketModel();
        }

        public RivalSimulator() : this(null) { }

        public IRivalGrowthModel Model { get { return model; } }

        public static RivalSimulator CreateSharedMarket()
        {
            return new RivalSimulator(new RivalSharedMarketModel());
        }

        public static RivalSimulator CreateSimple()
        {
            return new RivalSimulator(new RivalSimpleGrowthModel());
        }

        public void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            if (state == null) return;
            if (catalog != null) lastCatalog = catalog;
            RivalDefaults.EnsureDefaultRivals(state);
            model.SimulateNight(state, catalog, rng);
            UpdateLiveRanks(state, catalog);
            if (IsWeeklyRankNight(state, catalog, state.NightNumber))
                TakeWeeklySnapshot(state, state.NightNumber);
        }

        /// <summary>Haftalık snapshot: oyuncu + rakipler mekân değerine göre, azalan sırada 1'den sıralı.</summary>
        public WeeklyRankSnapshotState TakeWeeklySnapshot(GameState state, int nightNumber)
        {
            if (state == null) return new WeeklyRankSnapshotState();
            RivalDefaults.EnsureDefaultRivals(state);
            int night = nightNumber > 0 ? nightNumber : state.NightNumber;

            foreach (WeeklyRankSnapshotState existing in state.RankHistory)
            {
                if (existing != null && existing.NightNumber == night)
                {
                    state.LatestRankSnapshot = existing;
                    ApplyRanksFromSnapshot(state, existing);
                    return existing;
                }
            }

            // Arayüz imzasında katalog yok; SimulateNight'ta önbelleğe alınan katalog kullanılır.
            WeeklyRankSnapshotState snapshot = BuildSnapshot(state, lastCatalog, night);
            state.RankHistory.Add(snapshot);
            state.LatestRankSnapshot = snapshot;
            ApplyRanksFromSnapshot(state, snapshot);
            return snapshot;
        }

        // Kataloglu overload: oyuncu mekân değeri katalogdan doğru hesaplanır.
        public WeeklyRankSnapshotState TakeWeeklySnapshot(GameState state, IContentCatalog catalog, int nightNumber)
        {
            if (catalog != null) lastCatalog = catalog;
            if (state == null) return new WeeklyRankSnapshotState();
            RivalDefaults.EnsureDefaultRivals(state);
            int night = nightNumber > 0 ? nightNumber : state.NightNumber;
            foreach (WeeklyRankSnapshotState existing in state.RankHistory)
            {
                if (existing != null && existing.NightNumber == night)
                {
                    state.LatestRankSnapshot = existing;
                    ApplyRanksFromSnapshot(state, existing);
                    return existing;
                }
            }
            WeeklyRankSnapshotState snapshot = BuildSnapshot(state, catalog, night);
            state.RankHistory.Add(snapshot);
            state.LatestRankSnapshot = snapshot;
            ApplyRanksFromSnapshot(state, snapshot);
            return snapshot;
        }

        private WeeklyRankSnapshotState BuildSnapshot(GameState state, IContentCatalog catalog, int night)
        {
            List<RankEntryState> entries = new List<RankEntryState>();
            RankEntryState player = new RankEntryState();
            player.Name = GetPlayerDisplayName(state);
            player.Value = DebtCalculator.CalculateTotalVenueValue(state, catalog);
            player.IsPlayer = true;
            entries.Add(player);
            if (state.Rivals != null)
            {
                foreach (RivalState rival in state.Rivals)
                {
                    if (rival == null) continue;
                    RankEntryState entry = new RankEntryState();
                    entry.Name = rival.DisplayName;
                    entry.Value = rival.VenueValue;
                    entry.IsPlayer = false;
                    entries.Add(entry);
                }
            }
            entries.Sort((a, b) =>
            {
                int cmp = b.Value.CompareTo(a.Value);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.Name, b.Name);
            });
            for (int i = 0; i < entries.Count; i++) entries[i].Rank = i + 1;

            WeeklyRankSnapshotState snapshot = new WeeklyRankSnapshotState();
            snapshot.NightNumber = night;
            snapshot.Entries = entries;
            return snapshot;
        }

        private static void ApplyRanksFromSnapshot(GameState state, WeeklyRankSnapshotState snapshot)
        {
            if (state.Rivals == null || snapshot == null || snapshot.Entries == null) return;
            foreach (RivalState rival in state.Rivals)
            {
                if (rival == null) continue;
                foreach (RankEntryState entry in snapshot.Entries)
                {
                    if (entry != null && !entry.IsPlayer && entry.Name == rival.DisplayName)
                    {
                        rival.Rank = entry.Rank;
                        break;
                    }
                }
            }
        }

        public void UpdateLiveRanks(GameState state, IContentCatalog catalog)
        {
            if (state == null || state.Rivals == null) return;
            int playerValue = DebtCalculator.CalculateTotalVenueValue(state, catalog);
            List<RivalState> ordered = new List<RivalState>();
            ordered.AddRange(state.Rivals);
            // Oyuncu dahil sıralama: değer azalan, isim sözlük (belirlenimci).
            List<KeyValuePair<string, int>> all = new List<KeyValuePair<string, int>>();
            all.Add(new KeyValuePair<string, int>("__player__", playerValue));
            foreach (RivalState r in ordered) { if (r != null) all.Add(new KeyValuePair<string, int>(r.RivalId, r.VenueValue)); }
            all.Sort((a, b) =>
            {
                int cmp = b.Value.CompareTo(a.Value);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(a.Key, b.Key);
            });
            Dictionary<string, int> ranks = new Dictionary<string, int>();
            for (int i = 0; i < all.Count; i++) ranks[all[i].Key] = i + 1;
            foreach (RivalState rival in state.Rivals)
            {
                if (rival != null && ranks.ContainsKey(rival.RivalId)) rival.Rank = ranks[rival.RivalId];
            }
        }

        /// <summary>
        /// Oyuncunun şehir sıralaması (1 tabanlı). Haftalık snapshot varsa resmî sıralama
        /// odur (D-14); yoksa canlı mekân değeriyle hesaplanır.
        /// </summary>
        public static int CalculateLivePlayerRank(GameState state, IContentCatalog catalog)
        {
            int snapshotRank = GetSnapshotPlayerRank(state);
            if (snapshotRank > 0) return snapshotRank;
            if (state == null) return 1;
            int playerValue = DebtCalculator.CalculateTotalVenueValue(state, catalog);
            int ahead = 0;
            if (state.Rivals != null)
            {
                foreach (RivalState rival in state.Rivals)
                {
                    if (rival != null && rival.VenueValue > playerValue) ahead++;
                }
            }
            return ahead + 1;
        }

        public static int GetSnapshotPlayerRank(GameState state)
        {
            if (state == null || state.LatestRankSnapshot == null || state.LatestRankSnapshot.Entries == null) return 0;
            foreach (RankEntryState entry in state.LatestRankSnapshot.Entries)
            {
                if (entry != null && entry.IsPlayer) return entry.Rank;
            }
            return 0;
        }

        public static string GetPlayerDisplayName(GameState state)
        {
            if (state == null || state.Player == null) return "Player";
            if (!string.IsNullOrEmpty(state.Player.DisplayName)) return state.Player.DisplayName;
            if (!string.IsNullOrEmpty(state.Player.Nickname)) return state.Player.Nickname;
            return "Player";
        }

        public static int GetRankInterval(IContentCatalog catalog)
        {
            if (catalog != null && catalog.Balance != null && catalog.Balance.WeeklyRankIntervalNights > 0)
                return catalog.Balance.WeeklyRankIntervalNights;
            return 7;
        }

        public static bool IsWeeklyRankNight(int nightNumber, int intervalNights)
        {
            if (nightNumber <= 0 || intervalNights <= 0) return false;
            return nightNumber % intervalNights == 0;
        }

        public static bool IsWeeklyRankNight(GameState state, IContentCatalog catalog, int nightNumber)
        {
            return IsWeeklyRankNight(nightNumber, GetRankInterval(catalog));
        }
    }
}
