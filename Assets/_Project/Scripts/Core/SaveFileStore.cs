using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Core
{
    public static class SaveSchema
    {
        /// <summary>
        /// v2 (W3/D-10 genisletmesi): coklu slot. v1 zarfa SlotId ve
        /// SavedAtUtc alanlari eklendi; v1->v2 yerlesik migrasyonu
        /// SaveFileStore'da kayitlidir, alanlar eksikse guvenli varsayilanlar
        /// dokunulur (tarih bos kalir, slot kimligi dosya yolundan alinir).
        /// v3 (D-29 saf tycoon): sokak asamasi kalkti. v2->v3 yerlesik
        /// migrasyonu (SaveFileStore.Migrate2To3) sokak verilerini temizler;
        /// mekanli kayit kaldigi yerden devam eder, sokak asamasindaki kayit
        /// V3StartingCash ile 1. geceden sehir haritasinda baslar.
        /// </summary>
        public const int CurrentVersion = 3;

        /// <summary>
        /// Coklu slot zarfinin geldigi surum (W3). Bu surum ve sonrasi tek-slot
        /// eski kayit degildir; EnsureLegacyMigratedToSlot1 yalniz daha eski
        /// (v1) autosave dosyasini slot 1'e tasir.
        /// </summary>
        public const int MultiSlotVersion = 2;

        /// <summary>D-29 ek karar 1: sokak asamasindaki eski kaydin ve yeni oyunun baslangic nakdi ($).</summary>
        public const int V3StartingCash = BalanceConfigData.DefaultStartingCash;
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

    // D-10 kayıt mantığının saf çekirdeği: çoklu slot (0 = autosave,
    // 1..3 = manuel), gece sonu autosave, şema sürümü + migrasyon kancası,
    // bozuk dosyada güvenli düşüş, atomik yazma (temp dosya + replace).
    // Unity yol/JsonUtility kararları SaveManager'dadır; dosya yolu buraya
    // parametre gelir. Temel yol autosave dosyasidir; manuel slotlar
    // SaveSlots.PathForSlot ile turetilir. Eski v1 tek-slot kaydi ilk
    // erisimde slot 1'e tasinir (EnsureLegacyMigratedToSlot1).
    public class SaveFileStore
    {
        private readonly string _savePath;
        private readonly ISaveJsonSerializer _serializer;
        private readonly Dictionary<int, SaveMigration> _migrations;
        private readonly Func<DateTime> _utcNow;

        public string SavePath
        {
            get { return _savePath; }
        }

        public string LastError { get; private set; }

        public int LastLoadedSavedNight { get; private set; }

        public SaveFileStore(string savePath, ISaveJsonSerializer serializer)
            : this(savePath, serializer, null, null)
        {
        }

        public SaveFileStore(string savePath, ISaveJsonSerializer serializer, IDictionary<int, SaveMigration> migrations)
            : this(savePath, serializer, migrations, null)
        {
        }

        public SaveFileStore(string savePath, ISaveJsonSerializer serializer,
            IDictionary<int, SaveMigration> migrations, Func<DateTime> utcNow)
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
            _utcNow = utcNow ?? delegate { return DateTime.UtcNow; };
            _migrations = new Dictionary<int, SaveMigration>();
            // Yerlesik migrasyonlar once kayitlanir; cagiran ayni surumden
            // kendi migrasyonunu verirse o ustune yazar (RegisterMigration).
            RegisterMigration(1, Migrate1To2);
            RegisterMigration(2, Migrate2To3);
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

        /// <summary>
        /// v1 -> v2: zarf alanlari (SlotId/SavedAtUtc) v1 dosyada yoktur;
        /// JsonUtility/dotnet serilestirici bunlari varsayilan birakir.
        /// Slot kimligi yukleyicide dosya yolundan atanir, tarih bilinmez
        /// (bos kalir; kart "Unknown date" gosterir). Durum semasi guncellenir.
        /// </summary>
        public static bool Migrate1To2(SaveEnvelope envelope)
        {
            if (envelope == null || envelope.State == null)
            {
                return false;
            }

            envelope.SchemaVersion = 2;
            envelope.State.SchemaVersion = 2;
            if (envelope.SavedAtUtc == null)
            {
                envelope.SavedAtUtc = "";
            }
            if (!SaveSlots.IsValid(envelope.SlotId))
            {
                envelope.SlotId = SaveSlots.Autosave;
            }
            return true;
        }

        // D-29 ile kaldirilan sokak kilometre taslari (#1 sokakta $500, #2 sokakta
        // 3 hile). Sabitler burada tutulur: sokak kodu silinse de migrasyon calisir.
        private static readonly string[] RemovedStreetMilestoneIds =
        {
            "cash_500_street",
            "street_cheats_3",
        };

        /// <summary>
        /// v2 -> v3 (D-29 saf tycoon, DECISIONS D-29 ek karar 2):
        /// 1) Sokak verileri temizlenir: Street/CheatSkill/sokak kariyer sayaclari
        ///    sozlesmeden kalktigi icin yuklemede yok sayilir, NightMode 0 Venue'ya
        ///    doner; Kara Necmi IOU borclari, kaldirilan sokak kilometre taslarinin
        ///    ilerleme kayitlari silinir, ogretici adim indeksi yeni listeye eslenir.
        /// 2) Aktif mekani olan kayit kaldigi yerden devam eder: gece sayaci,
        ///    nakit ve kaynaklar aynen kalir, mod Venue'dur.
        /// 3) Hic mekan sahibi olmamis (sokak asamasindaki) kayit V3StartingCash
        ///    nakit, 1. gece ve sifir kariyer sayaclariyla sehir haritasindan
        ///    baslar (mod mekan oncesi harita akisi; yukleme rotasi CityMap'tir).
        /// Oyun sonu kaydi (IsGameOver) ve mekanini kaybetmis kayit sifirlanmaz;
        /// yalniz sokak verisi temizlenir. Basarisizlik yukleyicide reddedilir.
        /// </summary>
        public static bool Migrate2To3(SaveEnvelope envelope)
        {
            if (envelope == null || envelope.State == null)
            {
                return false;
            }

            GameState state = envelope.State;

            // Kural 1: sokak verileri. Street, Player.CheatSkill ve sokak kariyer
            // sayaclari (SuccessfulStreetCheats/StreetTimesCaught) artik sozlesmede
            // yoktur; eski JSON'daki bu alanlari serilestirici yok sayar.
            // NightMode 0 (sokak gecesi) Venue'ya cevrilir.
            state.CurrentMode = GameStateValidator.NormalizeMode(state.CurrentMode);
            if (state.TonightPlan != null)
            {
                state.TonightPlan.Mode = GameStateValidator.NormalizeMode(state.TonightPlan.Mode);
            }
            if (state.Debts != null)
            {
                state.Debts.RemoveAll(delegate(DebtState debt)
                {
#pragma warning disable 618 // D-29: v3 migrasyonu eski kayittaki IOU borclarini bu degerle siler.
                    return debt == null || debt.Source == DebtSource.IOU;
#pragma warning restore 618
                });
            }
            if (state.Milestones != null)
            {
                state.Milestones.RemoveAll(delegate(MilestoneProgressState progress)
                {
                    return progress == null || IsRemovedStreetMilestone(progress.MilestoneId);
                });
            }
            if (state.Flags != null)
            {
                state.Flags.RemoveAll(delegate(FlagState flag)
                {
                    return flag == null || IsRemovedStreetMilestoneFlag(flag.Key);
                });
                RemapTutorialStepFlag(state.Flags);
            }

            bool hasActiveVenue = !string.IsNullOrEmpty(state.ActiveVenueInstanceId);
            bool everOwnedVenue = state.Venues != null && state.Venues.Count > 0;
            if (hasActiveVenue)
            {
                // Kural 2: mekanli kayit kaldigi yerden devam eder.
                state.CurrentMode = NightMode.Venue;
            }
            else if (!everOwnedVenue && !state.IsGameOver)
            {
                // Kural 3: sokak asamasi -> sehir haritasindan sifirdan baslangic.
                if (state.Resources == null)
                {
                    state.Resources = new ResourceState();
                }
                state.Resources.Cash = SaveSchema.V3StartingCash;
                state.NightNumber = 1;
                // Sifirdan baslangic: sokak gecelerinin kariyer sayaclari
                // (NightsPlayed dahil) kariyer ozeti/60 gece hesabina girmez.
                state.Career = new CareerStatsState();
                state.CurrentPhase = NightPhase.Plan;
                // Mekan oncesi durum: Venue modu + bos ActiveVenueInstanceId.
                state.CurrentMode = NightMode.Venue;
                state.PendingDecisionEventId = "";
                state.PendingDecisionEventInstanceId = "";
                state.ActiveInstantEvents = new List<EventInstanceState>();
                state.TonightPlan = new NightPlanState();
                envelope.SavedNight = 1;
            }

            envelope.SchemaVersion = 3;
            state.SchemaVersion = 3;
            return true;
        }

        // D-29: Necmi ogreticisinden 5 sokak adimi (pick_spot, place_bet,
        // cheat_space, end_night, chase_500; eski indeks 1..5) kaldirildi. Eski
        // indeks yeni listeye esler: 0 -> 0, 1..6 -> 1 (open_map), >= 7 -> -5.
        private const string TutorialStepFlagKey = "tutorial_step";
        private const int RemovedTutorialStepCount = 5;

        private static void RemapTutorialStepFlag(List<FlagState> flags)
        {
            for (int i = 0; i < flags.Count; i++)
            {
                FlagState flag = flags[i];
                if (flag == null || flag.Key != TutorialStepFlagKey) continue;
                int oldIndex = flag.IntValue;
                if (oldIndex <= 0) continue;
                flag.IntValue = oldIndex <= RemovedTutorialStepCount + 1
                    ? 1
                    : oldIndex - RemovedTutorialStepCount;
            }
        }

        private static bool IsRemovedStreetMilestone(string milestoneId)
        {
            return Array.IndexOf(RemovedStreetMilestoneIds, milestoneId) >= 0;
        }

        private static bool IsRemovedStreetMilestoneFlag(string key)
        {
            const string prefix = "milestone_completed_";
            if (string.IsNullOrEmpty(key) || !key.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }
            return IsRemovedStreetMilestone(key.Substring(prefix.Length));
        }

        public void RegisterMigration(int fromVersion, SaveMigration migration)
        {
            if (migration == null)
            {
                throw new ArgumentNullException("migration");
            }

            _migrations[fromVersion] = migration;
        }

        public string PathForSlot(int slotId)
        {
            return SaveSlots.PathForSlot(_savePath, slotId);
        }

        public bool HasAutosave()
        {
            return HasSlot(SaveSlots.Autosave);
        }

        public bool HasSlot(int slotId)
        {
            try
            {
                if (!SaveSlots.IsValid(slotId)) return false;
                return File.Exists(PathForSlot(slotId));
            }
            catch (Exception)
            {
                return false;
            }
        }

        public bool HasAnySlot()
        {
            for (int slotId = SaveSlots.Autosave; slotId <= SaveSlots.LastManual; slotId++)
            {
                if (HasSlot(slotId)) return true;
            }
            return false;
        }

        public bool TrySave(GameState state)
        {
            return TrySave(state, SaveSlots.Autosave);
        }

        public bool TrySave(GameState state, int slotId)
        {
            LastError = null;
            if (!SaveSlots.IsValid(slotId))
            {
                LastError = "Invalid save slot: " + slotId;
                return false;
            }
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
            // Not: manuel slot kaydi da ayni gecis davranisini izler;
            // slot karti gece sayisini zarftan okur.
            NightPhase livePhase = state.CurrentPhase;

            SaveEnvelope envelope = new SaveEnvelope();
            envelope.SchemaVersion = SaveSchema.CurrentVersion;
            envelope.SavedNight = state.NightNumber;
            envelope.SlotId = slotId;
            envelope.SavedAtUtc = _utcNow().ToString("o", CultureInfo.InvariantCulture);
            envelope.State = state;

            string json;
            try
            {
                state.CurrentPhase = NightPhase.Plan;
                json = _serializer.Serialize(envelope);
            }
            catch (Exception ex)
            {
                LastError = "Serialization failed: " + ex.Message;
                return false;
            }
            finally
            {
                state.CurrentPhase = livePhase;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                LastError = "Serialization produced no data.";
                return false;
            }

            return WriteAtomically(json, PathForSlot(slotId));
        }

        public bool TryLoad(out GameState state)
        {
            return TryLoadSlot(SaveSlots.Autosave, out state);
        }

        public bool TryLoadSlot(int slotId, out GameState state)
        {
            SaveEnvelope envelope;
            if (TryLoadEnvelope(slotId, out envelope))
            {
                state = envelope.State;
                return true;
            }

            state = null;
            return false;
        }

        public bool TryLoadEnvelope(out SaveEnvelope envelope)
        {
            return TryLoadEnvelope(SaveSlots.Autosave, out envelope);
        }

        public bool TryLoadEnvelope(int slotId, out SaveEnvelope envelope)
        {
            LastError = null;
            envelope = null;

            if (!SaveSlots.IsValid(slotId))
            {
                LastError = "Invalid save slot: " + slotId;
                return false;
            }

            string path = PathForSlot(slotId);
            if (!HasSlot(slotId))
            {
                LastError = "No save found in slot " + slotId + ".";
                return false;
            }

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                LastError = "Could not read save: " + ex.Message;
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                LastError = "Save is empty.";
                return false;
            }

            string deserializeError;
            SaveEnvelope loaded;
            try
            {
                if (!_serializer.TryDeserialize(json, out loaded, out deserializeError))
                {
                    LastError = "Save is corrupted: " + deserializeError;
                    return false;
                }
            }
            catch (Exception ex)
            {
                LastError = "Save is corrupted: " + ex.Message;
                return false;
            }

            if (loaded == null || loaded.State == null)
            {
                LastError = "Save is corrupted: missing state.";
                return false;
            }

            if (!Migrate(loaded))
            {
                return false;
            }

            loaded.SchemaVersion = SaveSchema.CurrentVersion;
            loaded.State.SchemaVersion = SaveSchema.CurrentVersion;
            // Slot kimligi dosya yolundan gelir: eski v1 kayit slot 1'e
            // tasindiginda zarftaki alan (yok/0) yolu ezemez.
            loaded.SlotId = slotId;
            GameStateValidator.Normalize(loaded.State);

            GameStateValidationResult validation = GameStateValidator.Validate(loaded.State);
            if (!validation.IsValid)
            {
                LastError = "Save failed validation: " + string.Join("; ", validation.Errors);
                return false;
            }

            LastLoadedSavedNight = loaded.SavedNight;
            envelope = loaded;
            return true;
        }

        /// <summary>
        /// Slot ozeti (kart verisi). Donus true ise ozet gecerli bir kayittan
        /// uretildi; false ise ozet bos/damaged durumunu tasir (FileExists
        /// ile ayirt edilir) ve cagiran karti buna gore doldurur.
        /// </summary>
        public bool TryGetSlotSummary(int slotId, out SaveSlotSummary summary)
        {
            summary = SaveSlotSummary.Empty(slotId);
            if (!SaveSlots.IsValid(slotId))
            {
                LastError = "Invalid save slot: " + slotId;
                return false;
            }

            if (!HasSlot(slotId))
            {
                return false;
            }

            SaveEnvelope envelope;
            if (!TryLoadEnvelope(slotId, out envelope))
            {
                summary.FileExists = true;
                return false;
            }

            summary = SaveSlotSummary.FromEnvelope(envelope);
            summary.SlotId = slotId;
            summary.SlotLabel = SaveSlots.DisplayName(slotId);
            return true;
        }

        public void DeleteAutosave()
        {
            DeleteSlot(SaveSlots.Autosave);
        }

        public void DeleteSlot(int slotId)
        {
            LastError = null;
            if (!SaveSlots.IsValid(slotId))
            {
                LastError = "Invalid save slot: " + slotId;
                return;
            }

            try
            {
                string path = PathForSlot(slotId);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                string tempPath = path + ".tmp";
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
            catch (Exception ex)
            {
                LastError = "Could not delete save: " + ex.Message;
            }
        }

        /// <summary>
        /// D-10/W3 gecisi: eski tek-slot (v1) autosave dosyasi slot 1'e
        /// TASINIR (kopyalanmaz). Sartlar: autosave dosyasi var, slot 1
        /// bos, dosya okunabiliyor ve sema surumu coklu slot surumunden (v2) eski.
        /// Tasimadan once orijinal dosyanin ".bak" yedegi alinir; yedek
        /// alinamazsa tasima yapilmaz (veri kaybi penceresi acilmaz).
        /// Yeni v2 autosave'e dokunulmaz; bozuk dosyaya dokunulmaz (asıl
        /// hata yuklemede raporlanir). Islem idempotenttir. Donus: tasindi mi.
        /// </summary>
        public bool EnsureLegacyMigratedToSlot1()
        {
            try
            {
                string legacyPath = _savePath;
                string slot1Path = PathForSlot(SaveSlots.FirstManual);
                if (legacyPath == slot1Path) return false;
                if (!File.Exists(legacyPath)) return false;
                if (File.Exists(slot1Path)) return false;

                string json = File.ReadAllText(legacyPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return false;

                SaveEnvelope peek;
                string error;
                if (!_serializer.TryDeserialize(json, out peek, out error) || peek == null)
                {
                    return false;
                }

                // v2+ zarflar zaten coklu slottur; v2 autosave bir v3 migrasyonu
                // bekliyor olsa da slot 1'e tasinmaz (yuklemede migrasyon kosar).
                if (peek.SchemaVersion >= SaveSchema.MultiSlotVersion)
                {
                    return false;
                }

                string directory = Path.GetDirectoryName(slot1Path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Once yedek: tasma sonrasi slot 1 bozulsa bile orijinal
                // v1 dosyasi ".bak" olarak durur. Kopya basarisizsa exception
                // yolu tasimayi engeller (orijinal yerinde kalir).
                File.Copy(legacyPath, legacyPath + ".bak", true);
                File.Move(legacyPath, slot1Path);
                string staleTemp = legacyPath + ".tmp";
                if (File.Exists(staleTemp))
                {
                    File.Delete(staleTemp);
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = "Could not migrate legacy save to slot 1: " + ex.Message;
                return false;
            }
        }

        private bool Migrate(SaveEnvelope envelope)
        {
            int version = envelope.SchemaVersion;
            if (version < 0)
            {
                LastError = "Save has an invalid schema version: " + version;
                return false;
            }

            if (version > SaveSchema.CurrentVersion)
            {
                LastError = "Save schema version " + version + " is newer than supported " + SaveSchema.CurrentVersion + ".";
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
                    LastError = "Save migration chain is too long.";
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

        private bool WriteAtomically(string json, string targetPath)
        {
            string tempPath = targetPath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(targetPath);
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

                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, null);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                return true;
            }
            catch (Exception ex)
            {
                LastError = "Could not write save: " + ex.Message;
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

    }
}
