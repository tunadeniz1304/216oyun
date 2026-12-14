using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Core
{
    public static class SaveSchema
    {
        public const int CurrentVersion = 1;
    }

    // JsonUtility (Unity) ile test ortamları (dotnet) arasındaki köprü.
    // Üretimde SaveManager, JsonUtility tabanlı uygulamayı enjekte eder;
    // saf kayıt mantığı (şema, migrasyon, atomik yazma) bu arayüze bağlıdır.
    public interface ISaveJsonSerializer
    {
        string Serialize(SaveEnvelope envelope);
        bool TryDeserialize(string json, out SaveEnvelope envelope, out string error);
    }

    // Eski sürüm zarfını bir sonraki sürüme taşır. Dönüşte envelope
    // alanını yeni sürüme yükseltmek zorundadır; yükseltmeyen migrasyon
    // yükleyici tarafından hata sayılır (sonsuz döngü koruması).
    public delegate bool SaveMigration(SaveEnvelope envelope);

    // D-10 kayıt mantığının saf çekirdeği: tek slot, gece sonu autosave,
    // şema sürümü + migrasyon kancası, bozuk dosyada güvenli düşüş,
    // atomik yazma (temp dosya + replace). Unity yol/JsonUtility
    // kararları SaveManager'dadır; dosya yolu buraya parametre gelir.
    public class SaveFileStore
    {
        private readonly string _savePath;
        private readonly ISaveJsonSerializer _serializer;
        private readonly Dictionary<int, SaveMigration> _migrations;

        public string SavePath
        {
            get { return _savePath; }
        }

        public string LastError { get; private set; }

        public int LastLoadedSavedNight { get; private set; }

        public SaveFileStore(string savePath, ISaveJsonSerializer serializer)
            : this(savePath, serializer, null)
        {
        }

        public SaveFileStore(string savePath, ISaveJsonSerializer serializer, IDictionary<int, SaveMigration> migrations)
        {
            if (string.IsNullOrEmpty(savePath))
            {
                throw new ArgumentException("Save path must not be empty.", "savePath");
            }

            if (serializer == null)
            {
                throw new ArgumentNullException("serializer");
            }

            _savePath = savePath;
            _serializer = serializer;
            _migrations = new Dictionary<int, SaveMigration>();
            if (migrations != null)
            {
                foreach (KeyValuePair<int, SaveMigration> pair in migrations)
                {
                    RegisterMigration(pair.Key, pair.Value);
                }
            }

            LastError = null;
            LastLoadedSavedNight = 0;
        }

        public void RegisterMigration(int fromVersion, SaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException("migration");
            }

            _migrations[fromVersion] = migration;
        }

        public bool HasAutosave()
        {
            try
            {
                return File.Exists(_savePath);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public bool TrySave(GameState state)
        {
            LastError = null;
            if (state == null)
            {
                LastError = "Cannot save a null state.";
                return false;
            }

            GameStateValidator.Normalize(state);
            GameStateValidationResult validation = GameStateValidator.Validate(state);
            if (!validation.IsValid)
            {
                LastError = "State failed validation: " + string.Join("; ", validation.Errors);
                return false;
            }

            // Kayıtta faz her zaman Plan'dır (§2.1): autosave gece
            // sonunda alınır, gece raporu sonrası sonraki gecenin
            // Plan'ına geçilir. NightNumber ilerletme zamanlaması
            // çağıranın (NightController) sorumluluğundadır.
            state.CurrentPhase = NightPhase.Plan;

            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = SaveSchema.CurrentVersion;
            envelope.SavedNight = state.NightNumber;
            envelope.State = state;

            string json;
            try
            {
                json = _serializer.Serialize(envelope);
            }
            catch (Exception ex)
            {
                LastError = "Serialization failed: " + ex.Message;
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                LastError = "Serialization produced no data.";
                return false;
            }

            return WriteAtomically(json);
        }

        public bool TryLoad(out GameState state)
        {
            SaveEnvelope envelope;
            if (TryLoadEnvelope(out envelope))
            {
                state = envelope.State;
                return true;
            }

            state = null;
            return false;
        }

        public bool TryLoadEnvelope(out SaveEnvelope envelope)
        {
            LastError = null;
            envelope = null;

            if (!HasAutosave())
            {
                LastError = "No autosave found.";
                return false;
            }

            string json;
            try
            {
                json = File.ReadAllText(_savePath, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                LastError = "Could not read autosave: " + ex.Message;
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                LastError = "Autosave is empty.";
                return false;
            }

            string deserializeError;
            SaveEnvelope loaded;
            try
            {
                if (!_serializer.TryDeserialize(json, out loaded, out deserializeError))
                {
                    LastError = "Autosave is corrupted: " + deserializeError;
                    return false;
                }
            }
            catch (Exception ex)
            {
                LastError = "Autosave is corrupted: " + ex.Message;
                return false;
            }

            if (loaded == null || loaded.State == null)
            {
                LastError = "Autosave is corrupted: missing state.";
                return false;
            }

            if (!Migrate(loaded))
            {
                return false;
            }

            loaded.SchemaVersion = SaveSchema.CurrentVersion;
            loaded.State.SchemaVersion = SaveSchema.CurrentVersion;
            GameStateValidator.Normalize(loaded.State);

            GameStateValidationResult validation = GameStateValidator.Validate(loaded.State);
            if (!validation.IsValid)
            {
                LastError = "Autosave failed validation: " + string.Join("; ", validation.Errors);
                return false;
            }

            LastLoadedSavedNight = loaded.SavedNight;
            envelope = loaded;
            return true;
        }

        public void DeleteAutosave()
        {
            LastError = null;
            try
            {
                if (File.Exists(_savePath))
                {
                    File.Delete(_savePath);
                }

                string tempPath = GetTempPath();
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (Exception ex)
            {
                LastError = "Could not delete autosave: " + ex.Message;
            }
        }

        private bool Migrate(SaveEnvelope envelope)
        {
            int version = envelope.SchemaVersion;
            if (version < 0)
            {
                LastError = "Autosave has an invalid schema version: " + version;
                return false;
            }

            if (version > SaveSchema.CurrentVersion)
            {
                LastError = "Autosave schema version " + version + " is newer than supported " + SaveSchema.CurrentVersion + ".";
                return false;
            }

            // Sürüm her adımda kesin arttığı ve üst sınır güncel sürüm
            // olduğu için döngü sonludur; yine de adım üst sınırı konur.
            int guard = 0;
            while (version < SaveSchema.CurrentVersion)
            {
                guard++;
                if (guard > 32)
                {
                    LastError = "Autosave migration chain is too long.";
                    return false;
                }

                SaveMigration migration;
                if (!_migrations.TryGetValue(version, out migration) || migration == null)
                {
                    LastError = "No migration registered from schema version " + version + " to " + SaveSchema.CurrentVersion + ".";
                    return false;
                }

                bool applied;
                try
                {
                    applied = migration(envelope);
                }
                catch (Exception ex)
                {
                    LastError = "Migration from schema version " + version + " failed: " + ex.Message;
                    return false;
                }

                if (!applied)
                {
                    LastError = "Migration from schema version " + version + " declined the save.";
                    return false;
                }

                int nextVersion = envelope.SchemaVersion;
                if (nextVersion <= version)
                {
                    LastError = "Migration from schema version " + version + " did not advance the schema version.";
                    return false;
                }

                version = nextVersion;
                if (version > SaveSchema.CurrentVersion)
                {
                    LastError = "Migration produced a newer schema version than supported.";
                    return false;
                }
            }

            return true;
        }

        private bool WriteAtomically(string json)
        {
            string tempPath = GetTempPath();
            try
            {
                string directory = Path.GetDirectoryName(_savePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush();
                }

                if (File.Exists(_savePath))
                {
                    File.Replace(tempPath, _savePath, null);
                }
                else
                {
                    File.Move(tempPath, _savePath);
                }

                return true;
            }
            catch (Exception ex)
            {
                LastError = "Could not write autosave: " + ex.Message;
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch (Exception)
                {
                    // Temizlik hatası asıl hatayı gölgelemez.
                }

                return false;
            }
        }

        private string GetTempPath()
        {
            return _savePath + ".tmp";
        }
    }
}
