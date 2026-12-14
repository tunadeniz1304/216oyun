using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Managers
{
    // JsonUtility tabanlı seriştirici. ISaveManager'ın üretim uygulamasıdır;
    // SaveFileStore saf mantığı bu arayüz üzerinden kullanır.
    public class JsonUtilitySaveSerializer : ISaveJsonSerializer
    {
        public string Serialize(SaveEnvelope envelope)
        {
            if (envelope == null)
            {
                throw new ArgumentNullException("envelope");
            }

            return JsonUtility.ToJson(envelope, true);
        }

        public bool TryDeserialize(string json, out SaveEnvelope envelope, out string error)
        {
            envelope = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Save data is empty.";
                return false;
            }

            try
            {
                envelope = JsonUtility.FromJson<SaveEnvelope>(json);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            if (envelope == null)
            {
                error = "Save data could not be parsed.";
                return false;
            }

            return true;
        }
    }

    // D-10: gece sonu otomatik kayıt, tek slot. Dosya
    // Application.persistentDataPath altında tek dosyadır; şema,
    // migrasyon, doğrulama ve atomik yazma SaveFileStore'dadır.
    // Singleton değildir ve barındırdığı GameObject'i yok etmez (BUG-R2-01
    // taraması): kalıcılığı, GameSession kökünün DontDestroyOnLoad'u ile gelir.
    public class SaveManager : MonoBehaviour, ISaveManager
    {
        [SerializeField] private string saveFileName = "houseedge_autosave.json";

        private SaveFileStore _store;
        private readonly JsonUtilitySaveSerializer _serializer = new JsonUtilitySaveSerializer();
        // Migrasyonlar yol değişiminde de korunur; aksi halde
        // ConfigureSavePath sonrası kayıtlı migrasyonlar sessizce kaybolurdu.
        private readonly Dictionary<int, SaveMigration> _migrations = new Dictionary<int, SaveMigration>();

        public string AutosavePath
        {
            get { return GetStore().SavePath; }
        }

        public string LastError
        {
            get { return GetStore().LastError; }
        }

        public bool HasAutosave()
        {
            return GetStore().HasAutosave();
        }

        public void SaveNightEnd(GameState state)
        {
            if (!GetStore().TrySave(state))
            {
                Debug.LogError("[SaveManager] Autosave failed: " + GetStore().LastError);
            }
        }

        public bool TryLoad(out GameState state)
        {
            bool loaded = GetStore().TryLoad(out state);
            if (!loaded)
            {
                Debug.LogWarning("[SaveManager] Load failed: " + GetStore().LastError);
            }

            return loaded;
        }

        public void DeleteAutosave()
        {
            GetStore().DeleteAutosave();
        }

        public void RegisterMigration(int fromVersion, SaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException("migration");
            }

            _migrations[fromVersion] = migration;
            GetStore().RegisterMigration(fromVersion, migration);
        }

        // Yolun elle ayarlanması (Editor/test/bootstrap): boş değer
        // varsayılan persistentDataPath konumuna döner.
        public void ConfigureSavePath(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath))
            {
                _store = null;
                return;
            }

            _store = new SaveFileStore(absolutePath, _serializer, _migrations);
        }

        private SaveFileStore GetStore()
        {
            if (_store == null)
            {
                _store = new SaveFileStore(GetDefaultPath(), _serializer, _migrations);
            }

            return _store;
        }

        private string GetDefaultPath()
        {
            string fileName = Path.GetFileName(saveFileName);
            if (string.IsNullOrEmpty(fileName))
            {
                fileName = "houseedge_autosave.json";
            }

            return Path.Combine(Application.persistentDataPath, fileName);
        }
    }
}
