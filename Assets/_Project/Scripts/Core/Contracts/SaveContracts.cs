using System;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class SaveEnvelope
    {
        public int SchemaVersion = 1;
        public int SavedNight = 1;
        public GameState State = new GameState();
    }

    public interface ISaveManager
    {
        string AutosavePath { get; }
        bool HasAutosave();
        void SaveNightEnd(GameState state);
        bool TryLoad(out GameState state);
        void DeleteAutosave();
    }

    public interface IGameEventSource
    {
        event Action StateChanged;
        event Action<NightPhase, NightPhase> PhaseChanged;
        event Action<string> ToastRequested;
        event Action<MilestoneCompletionInfo> MilestoneCompleted;
        event Action<string> GameEnded;
    }
}
