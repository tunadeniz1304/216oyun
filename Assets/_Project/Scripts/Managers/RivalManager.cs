using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.Managers
{
    public enum RivalModelKind
    {
        SharedMarket = 0,
        Simple = 1
    }

    /// <summary>
    /// Rakip yöneticisi. D-15 onay beklediği için model Inspector'dan seçilebilir;
    /// varsayılan önerilen ortak pazar modelidir, basit model takılabilir alternatif
    /// olarak durur. Gece simülasyonu sonrası rakip tepkilerini olay katmanına
    /// (W2a: rival_price_war / rival_staff_poaching / rival_raid_setback bayrakları ve
    /// RivalReactionOccurred kancası) ve haftalık snapshot'ı sıralama ekranına taşır.
    /// </summary>
    public class RivalManager : MonoBehaviour
    {
        [SerializeField] private RivalModelKind modelKind = RivalModelKind.SharedMarket;

        private RivalSimulator simulator;
        private int lastWeeklySnapshotFiredNight = 0;

        /// <summary>Rakip tepki olayı kancası: fiyat savaşı, personel ayartma, baskın geri çekilmesi.</summary>
        public event Action<RivalReaction> RivalReactionOccurred;

        /// <summary>Haftalık sıralama snapshot'ı kancası (D-14): yeni snapshot her gece için en fazla bir kez fırlar.</summary>
        public event Action<WeeklyRankSnapshotState> WeeklySnapshotTaken;

        public RivalModelKind ModelKind { get { return modelKind; } }

        public RivalSimulator Simulator
        {
            get
            {
                if (simulator == null) simulator = CreateSimulator(modelKind);
                return simulator;
            }
        }

        /// <summary>Son gecenin rakip tepkileri (olay koşulu/izleme için).</summary>
        public IReadOnlyList<RivalReaction> LastReactions { get { return Simulator.LastReactions; } }

        public void SetModelKind(RivalModelKind kind)
        {
            modelKind = kind;
            simulator = CreateSimulator(kind);
            lastWeeklySnapshotFiredNight = 0;
        }

        public static RivalSimulator CreateSimulator(RivalModelKind kind)
        {
            if (kind == RivalModelKind.Simple) return RivalSimulator.CreateSimple();
            return RivalSimulator.CreateSharedMarket();
        }

        public void EnsureDefaultRivals(GameState state)
        {
            RivalDefaults.EnsureDefaultRivals(state);
        }

        /// <summary>CityMap liderlik kartı için salt okunur satırlar (state'e yazmaz).</summary>
        public IReadOnlyList<RivalLeaderboardRow> GetLeaderboard(GameState state, IContentCatalog catalog,
            int maxRows = RivalLeaderboard.DefaultMaxRows)
        {
            return RivalLeaderboard.Build(state, catalog, maxRows);
        }

        public static IReadOnlyList<RivalLeaderboardRow> BuildLeaderboard(GameState state, IContentCatalog catalog,
            int maxRows = RivalLeaderboard.DefaultMaxRows)
        {
            return RivalLeaderboard.Build(state, catalog, maxRows);
        }

        public void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            Simulator.SimulateNight(state, catalog, rng);
            FireReactions();
            FireWeeklySnapshotIfNew(state);
        }

        public WeeklyRankSnapshotState TakeWeeklySnapshot(GameState state, IContentCatalog catalog, int nightNumber)
        {
            WeeklyRankSnapshotState snapshot = Simulator.TakeWeeklySnapshot(state, catalog, nightNumber);
            FireWeeklySnapshotIfNew(state);
            return snapshot;
        }

        private void FireReactions()
        {
            Action<RivalReaction> handler = RivalReactionOccurred;
            if (handler == null) return;
            foreach (RivalReaction reaction in Simulator.LastReactions)
            {
                if (reaction != null) handler(reaction);
            }
        }

        private void FireWeeklySnapshotIfNew(GameState state)
        {
            if (state == null) return;
            WeeklyRankSnapshotState snapshot = state.LatestRankSnapshot;
            if (snapshot == null || snapshot.NightNumber <= 0) return;
            if (snapshot.NightNumber == lastWeeklySnapshotFiredNight) return;
            lastWeeklySnapshotFiredNight = snapshot.NightNumber;
            Action<WeeklyRankSnapshotState> handler = WeeklySnapshotTaken;
            if (handler != null) handler(snapshot);
        }
    }
}
