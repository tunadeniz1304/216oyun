using System;
using System.Globalization;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class SaveEnvelope
    {
        public int SchemaVersion = 3;
        public int SavedNight = 1;
        /// <summary>0 = autosave, 1..3 = manuel slotlar (bkz. SaveSlots).</summary>
        public int SlotId = 0;
        /// <summary>ISO-8601 UTC ("o") kayit zamani; v1 kayitlarda bos olabilir.</summary>
        public string SavedAtUtc = "";
        public GameState State = new GameState();
    }

    /// <summary>
    /// Kayit slotu kimlikleri (W3 / D-10 genisletmesi): slot 0 autosave
    /// (gece sonu otomatik kayit), slot 1..3 oyuncunun manuel slotlari.
    /// Eski tek-slot kaydi (v1 autosave dosyasi) ilk erisimde slot 1'e tasinir.
    /// </summary>
    public static class SaveSlots
    {
        public const int Autosave = 0;
        public const int FirstManual = 1;
        public const int LastManual = 3;
        public const int ManualCount = 3;

        public static bool IsValid(int slotId)
        {
            return slotId >= Autosave && slotId <= LastManual;
        }

        public static bool IsManual(int slotId)
        {
            return slotId >= FirstManual && slotId <= LastManual;
        }

        public static string DisplayName(int slotId)
        {
            if (slotId == Autosave) return "Autosave";
            if (IsManual(slotId)) return "Slot " + slotId;
            return "Slot " + slotId;
        }

        /// <summary>
        /// Slot dosya yolu: autosave (0) temel yolun kendisidir (v1 ile ayni
        /// konum, geriye uyumluluk); manuel slotlar temel adin yanina
        /// "_slotN" eki alir (houseedge_autosave_slot2.json).
        /// </summary>
        public static string PathForSlot(string autosavePath, int slotId)
        {
            if (string.IsNullOrEmpty(autosavePath))
            {
                throw new ArgumentException("Autosave path must not be empty.", "autosavePath");
            }

            if (!IsValid(slotId))
            {
                throw new ArgumentOutOfRangeException("slotId", slotId, "Save slot must be between 0 and 3.");
            }

            if (slotId == Autosave)
            {
                return autosavePath;
            }

            string directory = System.IO.Path.GetDirectoryName(autosavePath);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(autosavePath);
            string extension = System.IO.Path.GetExtension(autosavePath);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = "houseedge_autosave";
            }
            if (string.IsNullOrEmpty(extension))
            {
                extension = ".json";
            }

            string slotted = fileName + "_slot" + slotId + extension;
            return string.IsNullOrEmpty(directory) ? slotted : System.IO.Path.Combine(directory, slotted);
        }

        /// <summary>ISO tarih metnini kart gosterimine cevirir; cozulemeyende "Unknown date".</summary>
        public static string FormatSavedDate(string savedAtUtc)
        {
            DateTime parsed;
            if (!string.IsNullOrEmpty(savedAtUtc)
                && DateTime.TryParse(savedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed))
            {
                return parsed.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
            }
            return "Unknown date";
        }
    }

    /// <summary>
    /// Slot kartinin saf ozeti (W3): karakter adi, gece, mekan, kasa, tarih.
    /// Zarf + durumdan turetilir; UI bunu okuyup karti doldurur.
    /// </summary>
    [Serializable]
    public class SaveSlotSummary
    {
        public int SlotId = 0;
        public bool Exists = false;
        /// <summary>Dosya var ama okunamadi/bozuk ise true (kart "Damaged save" gosterir).</summary>
        public bool FileExists = false;
        public string SlotLabel = "";
        public string PlayerName = "";
        public string VenueName = "";
        public int NightNumber = 0;
        public int Cash = 0;
        public string SavedAtUtc = "";
        public string SavedDateText = "Unknown date";
        public int SchemaVersion = 0;

        public static SaveSlotSummary Empty(int slotId)
        {
            return new SaveSlotSummary
            {
                SlotId = slotId,
                Exists = false,
                FileExists = false,
                SlotLabel = SaveSlots.DisplayName(slotId),
                PlayerName = "",
                VenueName = "",
                NightNumber = 0,
                Cash = 0,
                SavedAtUtc = "",
                SavedDateText = "Unknown date",
                SchemaVersion = 0
            };
        }

        public static SaveSlotSummary FromEnvelope(SaveEnvelope envelope)
        {
            if (envelope == null || envelope.State == null)
            {
                return Empty(envelope != null ? envelope.SlotId : SaveSlots.Autosave);
            }

            GameState state = envelope.State;
            SaveSlotSummary summary = new SaveSlotSummary();
            summary.SlotId = SaveSlots.IsValid(envelope.SlotId) ? envelope.SlotId : SaveSlots.Autosave;
            summary.Exists = true;
            summary.FileExists = true;
            summary.SlotLabel = SaveSlots.DisplayName(summary.SlotId);
            summary.PlayerName = PlayerDisplayName(state);
            summary.VenueName = VenueDisplayName(state);
            summary.NightNumber = envelope.SavedNight > 0 ? envelope.SavedNight : state.NightNumber;
            summary.Cash = state.Resources != null ? state.Resources.Cash : 0;
            summary.SavedAtUtc = envelope.SavedAtUtc ?? "";
            summary.SavedDateText = SaveSlots.FormatSavedDate(summary.SavedAtUtc);
            summary.SchemaVersion = envelope.SchemaVersion;
            return summary;
        }

        public static string PlayerDisplayName(GameState state)
        {
            if (state == null || state.Player == null) return "Player";
            if (!string.IsNullOrEmpty(state.Player.Nickname)) return state.Player.Nickname;
            if (!string.IsNullOrEmpty(state.Player.DisplayName)) return state.Player.DisplayName;
            return "Player";
        }

        /// <summary>D-29: mekan oncesi kayit etiketi (eskiden "Street").</summary>
        public const string NoVenueLabel = "City Map";

        public static string VenueDisplayName(GameState state)
        {
            if (state == null) return NoVenueLabel;
            GameStateAccessView active = FindActiveVenueView(state);
            if (active != null && !string.IsNullOrEmpty(active.DisplayName)) return active.DisplayName;
            if (state.Venues != null)
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    VenueInstanceState venue = state.Venues[i];
                    if (venue != null && venue.Status == VenueStatus.Active
                        && !string.IsNullOrEmpty(venue.DisplayName))
                    {
                        return venue.DisplayName;
                    }
                }
            }
            return NoVenueLabel;
        }

        // GameStateAccess (Core) Contracts'a bagimli olmadigi icin burada
        // kucuk bir aktif-mekan aramasi tutulur; Contracts katmani Core'u
        // referans almaz (yaprak sozlesme dosyasi kalir).
        private sealed class GameStateAccessView
        {
            public string DisplayName = "";
        }

        private static GameStateAccessView FindActiveVenueView(GameState state)
        {
            if (state == null || state.Venues == null || string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                return null;
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState venue = state.Venues[i];
                if (venue != null && venue.InstanceId == state.ActiveVenueInstanceId)
                {
                    return new GameStateAccessView { DisplayName = venue.DisplayName ?? "" };
                }
            }
            return null;
        }
    }

    public interface ISaveManager
    {
        string AutosavePath { get; }
        bool HasAutosave();
        void SaveNightEnd(GameState state);
        bool TryLoad(out GameState state);
        void DeleteAutosave();
    }

    /// <summary>
    /// Coklu slot arayuzu (W3/D-10). Ayri arayuzdur: ISaveManager'in mevcut
    /// uygulamalari (test sahteleri dahil) bozulmaz; GameSession slot
    /// cagrilarini bu arayuze cast ederek yonlendirir, desteklemeyen
    /// uygulamada autosave davranisi korunur.
    /// </summary>
    public interface ISlotSaveManager : ISaveManager
    {
        bool SaveToSlot(int slotId, GameState state);
        bool TryLoadSlot(int slotId, out GameState state);
        bool HasSlot(int slotId);
        void DeleteSlot(int slotId);
        bool TryGetSlotSummary(int slotId, out SaveSlotSummary summary);
        bool HasAnySlot();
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
