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
    /// Rakip yöneticisi iskeleti. D-15 onay beklediği için model Inspector'dan
    /// seçilebilir; varsayılan önerilen ortak pazar modelidir, basit model
    /// takılabilir alternatif olarak durur.
    /// </summary>
    public class RivalManager : MonoBehaviour
    {
        [SerializeField] private RivalModelKind modelKind = RivalModelKind.SharedMarket;

        private RivalSimulator simulator;

        public RivalModelKind ModelKind { get { return modelKind; } }

        public RivalSimulator Simulator
        {
            get
            {
                if (simulator == null) simulator = CreateSimulator(modelKind);
                return simulator;
            }
        }

        public void SetModelKind(RivalModelKind kind)
        {
            modelKind = kind;
            simulator = CreateSimulator(kind);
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

        public void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            Simulator.SimulateNight(state, catalog, rng);
        }

        public WeeklyRankSnapshotState TakeWeeklySnapshot(GameState state, IContentCatalog catalog, int nightNumber)
        {
            return Simulator.TakeWeeklySnapshot(state, catalog, nightNumber);
        }
    }
}
