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

    // D-10 + W3: gece sonu otomatik kayıt autosave slotuna (0), oyuncu
    // slotları 1..3 manuel. Dosyalar Application.persistentDataPath
    // altındadır; şema, migrasyon, doğrulama ve atomik yazma
    // SaveFileStore'dadır. Singleton değildir ve barındırdığı
    // GameObject'i yok etmez (BUG-R2-01 taraması): kalıcılığı,
    // GameSession kökünün DontDestroyOnLoad'u ile gelir.
    // Eski v1 tek-slot kaydi ilk erisimde slot 1'e tasinir.
    public class SaveManager : MonoBehaviour, ISlotSaveManager
    {
        [SerializeField] private string saveFileName = "houseedge_autosave.json";

        private readonly Dictionary<int, SaveFileStore> _stores = new Dictionary<int, SaveFileStore>();
        private readonly JsonUtilitySaveSerializer _serializer = new JsonUtilitySaveSerializer();
        // Migrasyonlar yol değişiminde de korunur; aksi halde
        // ConfigureSavePath sonrası kayıtlı migrasyonlar sessizce kaybolurdu.
        private readonly Dictionary<int, SaveMigration> _migrations = new Dictionary<int, SaveMigration>();
        private bool _legacyEnsured;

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

        // --- Coklu slot (W3) ---

        public bool SaveToSlot(int slotId, GameState state)
        {
            if (!SaveSlots.IsValid(slotId))
            {
                Debug.LogError("[SaveManager] Invalid save slot: " + slotId);
                return false;
            }
            bool saved = GetStore().TrySave(state, slotId);
            if (!saved)
            {
                Debug.LogError("[SaveManager] Save to slot " + slotId + " failed: " + GetStore().LastError);
            }
            return saved;
        }

        public bool TryLoadSlot(int slotId, out GameState state)
        {
            if (!SaveSlots.IsValid(slotId))
            {
                state = null;
                Debug.LogWarning("[SaveManager] Invalid save slot: " + slotId);
                return false;
            }
            bool loaded = GetStore().TryLoadSlot(slotId, out state);
            if (!loaded)
            {
                Debug.LogWarning("[SaveManager] Load from slot " + slotId + " failed: " + GetStore().LastError);
            }
            return loaded;
        }

        public bool HasSlot(int slotId)
        {
            if (!SaveSlots.IsValid(slotId)) return false;
            return GetStore().HasSlot(slotId);
        }

        public void DeleteSlot(int slotId)
        {
            if (!SaveSlots.IsValid(slotId)) return;
            GetStore().DeleteSlot(slotId);
        }

        public bool TryGetSlotSummary(int slotId, out SaveSlotSummary summary)
        {
            if (!SaveSlots.IsValid(slotId))
            {
                summary = SaveSlotSummary.Empty(slotId);
                return false;
            }
            return GetStore().TryGetSlotSummary(slotId, out summary);
        }

        public bool HasAnySlot()
        {
            return GetStore().HasAnySlot();
        }

        public void RegisterMigration(int fromVersion, SaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException("migration");
            }

            _migrations[fromVersion] = migration;
            foreach (KeyValuePair<int, SaveFileStore> pair in _stores)
            {
                pair.Value.RegisterMigration(fromVersion, migration);
            }
        }

        // Yolun elle ayarlanması (Editor/test/bootstrap): boş değer
        // varsayılan persistentDataPath konumuna döner. Yeni yolda eski
        // v1 kaydi slot 1'e tasima yeniden degerlendirilir.
        public void ConfigureSavePath(string absolutePath)
        {
            _stores.Clear();
            _legacyEnsured = false;
            if (string.IsNullOrEmpty(absolutePath))
            {
                return;
            }

            _storeOverridePath = absolutePath;
        }

        private string _storeOverridePath;

        private SaveFileStore GetStore()
        {
            SaveFileStore store;
            if (_stores.TryGetValue(SaveSlots.Autosave, out store))
            {
                return store;
            }

            string path = !string.IsNullOrEmpty(_storeOverridePath)
                ? _storeOverridePath
                : GetDefaultPath();
            store = new SaveFileStore(path, _serializer, _migrations);
            _stores[SaveSlots.Autosave] = store;

            if (!_legacyEnsured)
            {
                _legacyEnsured = true;
                store.EnsureLegacyMigratedToSlot1();
            }

            return store;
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
