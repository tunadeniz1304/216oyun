using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bir mekân: oyuncunun içinde olduğu (CoreData.venue) ya da arkada bıraktığı (CoreData.past).
    /// Eşya, yıpranma, oda ve tadilat salonun kendisindedir (hall).
    [Serializable]
    public class VenueData
    {
        public int tier; public string name; public LayoutData hall = new();
        /// Geceler: taşınılan, kapıların ilk açıldığı ve bırakılan. 0: daha olmadı.
        public int moved, opened, left;
        /// Yalnız bırakılan mekânda dolu: orada kalan personel (Worker.table o salonun eşya numarasıdır) ve oradaki son gecenin raporu (night 0: hiç gece açılmadı).
        public List<Worker> people = new(); public NightReport last = new();
        /// Oyuncunun verdiği görünüş (#683). name değişmez, mekânı tanır; ekranda Shown yazılır.
        public HouseStyle style = new();
        public string Shown => string.IsNullOrEmpty(style?.sign) ? name : style.sign;
    }

    [Serializable] public class Counter { public string key; public int n; }

    /// Oyun boyunca tutulan sayılar. Kariyer özeti (35. iş) buradan okur.
    [Serializable] public class Career { public int profit, bestNight, bestNightNo; public List<Counter> counters = new(); }

    /// Çekirdeğin kaydı. Alan eklenir, silinmez, adı değişmez.
    [Serializable]
    public class CoreData
    {
        public int night = 1, startedDay, seed; public string phase, ending; public bool endless;
        /// İkinci şans kullanıldı: bir oyunda bir kez (Saves.SecondChance).
        public bool retried;
        /// Son otomatik ve elle kayıt zamanı (yyyy-MM-dd HH:mm). Eski kayıtlarda boştur.
        public string autoSavedAt, manualSavedAt;
        /// Yeni oyunda seçilir. Eski kayıtta yoktur, Harbor sayılır.
        public Level difficulty;
        public float[] stats = new float[5];
        public VenueData venue = new();
        /// Taşınınca arkada kalan mekânlar, ilk alınandan başlayarak (Moving).
        public List<VenueData> past = new();
        public NightReport today = new(), report = new();
        /// Son gecelerin kârı, en çok Game.WeekNights tane. Sonuncusu report'un gecesidir.
        public List<int> week = new();
        public Career career = new();
    }

    [Serializable] public class SystemSave { public string id, json; }

    [Serializable] public class SaveFile { public int version; public CoreData core; public List<SystemSave> systems = new(); }

    /// Ana menü ve duraklat menüsünün yuva özeti.
    public class SlotInfo
    {
        public int slot;
        public SaveFile file;
        public string problem;
        public bool fromBackup;
        public string venueName;
        public int night, profit;
        public string autoTime, manualTime;
        public bool HasSave => file != null;
        public bool HasAnyFile => Saves.SlotExists(slot);
        public string Summary => file == null ? $"Slot {slot}: Empty" : $"Slot {slot}: Night {night}, {venueName}";
    }

    /// House Edge'in 3 kayıt yuvası (house-edge-1..3.json). Eski house-edge.json 1. yuvaya kopyalanır.
    /// Yazarken bir önceki hâli yedekte (.bak) kalır; dosya bozulursa oradan açılır ve bildirilir.
    /// Her yuvanın yanında o mekâna girilen sabahın dosyası durur: kaybeden oyuncu bir kez oraya döner.
    public static class Saves
    {
        public const int Version = 1;
        public const int SlotCount = 3;

        static string dir;
        static readonly Dictionary<int, (string path, long ticks, long len, SlotInfo info)> inspectCache = new();
        /// Testler başka klasör kullanır; null ise oyunun kendi klasörü.
        public static string Dir { get => dir; set { FlushPendingWrites(); dir = value; ActiveSlot = 1; FailWrite = null; inspectCache.Clear(); } }
        /// Şu an oynanan ya da seçili kayıt yuvası (1..3).
        public static int ActiveSlot = 1;
        /// Testler ve F1 menüsü yazma hatasını taklit etmek için kullanır.
        public static Func<string, bool> FailWrite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ActiveSlot = 1; FailWrite = null; inspectCache.Clear(); }

        static int ClampSlot(int slot) => Mathf.Clamp(slot, 1, SlotCount);
        static string RootDir => dir ?? Application.persistentDataPath;

        public static string LegacyPath => Path.Combine(RootDir, "house-edge.json");
        static string LegacyBackup => LegacyPath + ".bak";
        static string LegacyMorning => Path.Combine(RootDir, "house-edge-morning.json");
        static string MigratedMarker => Path.Combine(RootDir, "house-edge.migrated");

        public static string SlotPath(int slot) => Path.Combine(RootDir, $"house-edge-{ClampSlot(slot)}.json");
        public static string BackupPath(int slot) => SlotPath(slot) + ".bak";
        public static string MorningPathOf(int slot) => Path.Combine(RootDir, $"house-edge-{ClampSlot(slot)}-morning.json");

        public static string FilePath => SlotPath(ActiveSlot);
        public static string MorningPath => MorningPathOf(ActiveSlot);

        public static bool SlotExists(int slot) => File.Exists(SlotPath(slot)) || File.Exists(BackupPath(slot));
        public static bool Exists => SlotExists(ActiveSlot) || (ActiveSlot == 1 && !File.Exists(MigratedMarker) && (File.Exists(LegacyPath) || File.Exists(LegacyBackup)));

        /// Eski tek kayıt dosyasını (house-edge.json) 1. yuvaya bir kez kopyalar; eski dosyayı silmez.
        public static bool MigrateLegacy()
        {
            if (File.Exists(MigratedMarker) || SlotExists(1) || (!File.Exists(LegacyPath) && !File.Exists(LegacyBackup))) return false;
            try
            {
                Directory.CreateDirectory(RootDir);
                if (File.Exists(LegacyPath)) File.Copy(LegacyPath, SlotPath(1), false);
                if (File.Exists(LegacyBackup)) File.Copy(LegacyBackup, BackupPath(1), false);
                if (File.Exists(LegacyMorning)) File.Copy(LegacyMorning, MorningPathOf(1), false);
                File.WriteAllText(MigratedMarker, "1");
                WebGLFiles.Sync();
                inspectCache.Remove(1);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Eski kayıt taşınamadı: " + e.Message);
                return false;
            }
        }

        static readonly object writeLock = new();
        static readonly Queue<(string path, string backup, string json)> writeQueue = new();
        static bool writeBusy;
        static Thread writeThread;

        static Saves() { Application.quitting += FlushPendingWrites; }

        static void EnsureWriter()
        {
            if (writeThread != null) return;
            writeThread = new Thread(WriteLoop) { IsBackground = true, Name = "HouseEdge-SaveWriter" };
            writeThread.Start();
        }

        static void WriteLoop()
        {
            while (true)
            {
                (string path, string backup, string json) job;
                lock (writeLock)
                {
                    while (writeQueue.Count == 0)
                    {
                        writeBusy = false;
                        Monitor.PulseAll(writeLock);
                        Monitor.Wait(writeLock);
                    }
                    writeBusy = true;
                    job = writeQueue.Dequeue();
                }
                WriteJsonToDisk(job.path, job.backup, job.json);
            }
        }

        /// Arka plan kayıt kuyruğundaki tüm bekleyen yazma işlerinin bitmesini bekler.
        public static void FlushPendingWrites()
        {
            lock (writeLock)
            {
                while (writeQueue.Count > 0 || writeBusy)
                    Monitor.Wait(writeLock);
            }
        }

        static void EnqueueWrite(string path, string backup, SaveFile f)
        {
            f.version = Version;
            string json = JsonUtility.ToJson(f);
            inspectCache.Clear();
            if (WebGLCompat.On || FailWrite != null)
            {
                WriteJsonToDisk(path, backup, json);
                return;
            }
            lock (writeLock)
            {
                EnsureWriter();
                writeQueue.Enqueue((path, backup, json));
                Monitor.PulseAll(writeLock);
            }
        }

        static bool WriteJsonToDisk(string path, string backup, string json)
        {
            try
            {
                if (FailWrite != null && FailWrite(path)) throw new IOException("Simulated disk write failure");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (WebGLCompat.On)
                {
                    if (File.Exists(path)) File.Copy(path, backup, true);
                    File.Copy(tmp, path, true);
                    File.Delete(tmp);
                }
                else if (File.Exists(path)) File.Replace(tmp, path, backup);
                else File.Move(tmp, path);
                WebGLFiles.Sync();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Oyun kaydedilemedi: " + e.Message);
                return false;
            }
        }

        public static void Write(SaveFile f)
        {
            int slot = ClampSlot(ActiveSlot);
            if (f?.core != null) f.core.autoSavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            EnqueueWrite(SlotPath(slot), BackupPath(slot), f);
        }
        /// Mekâna girilen sabah. Asıl kayda dokunmaz, her taşınmada yenilenir.
        public static void WriteMorning(SaveFile f) => EnqueueWrite(MorningPathOf(ActiveSlot), null, f);

        public static bool TryWrite(SaveFile f, out string error) => TryWrite(ActiveSlot, f, out error, false);

        public static bool TryWrite(int slot, SaveFile f, out string error, bool manual = false)
        {
            slot = ClampSlot(slot);
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            if (f?.core != null)
            {
                if (manual) f.core.manualSavedAt = now;
                else f.core.autoSavedAt = now;
            }
            return TryWriteFile(SlotPath(slot), BackupPath(slot), f, out error);
        }

        /// Elle kayıt. Başka yuvaya yazınca o yuva seçilir ve sabah dosyası da gelir: kaybeden oyuncu oradan da "Try again" diyebilir (#1232).
        /// Yazılamazsa eski yuva seçili kalır. Asıl kayıt yazılıp sabah dosyası kopyalanamazsa uyarı error ile döner.
        public static bool SaveTo(int slot, SaveFile f, out string error)
        {
            slot = ClampSlot(slot);
            if (!TryWrite(slot, f, out error, true)) return false;
            if (slot != ActiveSlot) error = CarryMorning(ActiveSlot, slot);
            ActiveSlot = slot;
            return true;
        }
        static string CarryMorning(int from, int to)
        {
            try
            {
                string src = MorningPathOf(from), dst = MorningPathOf(to);
                if (!File.Exists(src)) return null;
                if (FailWrite != null && FailWrite(dst)) throw new IOException("Simulated disk write failure");
                File.Copy(src, dst, true);
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Sabah dosyası taşınamadı: " + e.Message);
                return $"Saved to Slot {to}, but the morning backup could not be copied: {e.Message}";
            }
        }

        static bool TryWriteFile(string path, string backup, SaveFile f, out string error)
        {
            FlushPendingWrites();
            f.version = Version;
            error = null;
            try
            {
                if (FailWrite != null && FailWrite(path)) throw new IOException("Simulated disk write failure");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(f));
                if (WebGLCompat.On)
                {
                    // WebGL'de File.Replace/Move yok: önce yedeğe kopyalanır, sonra asıl dosyanın üzerine yazılır
                    if (File.Exists(path)) File.Copy(path, backup, true);
                    File.Copy(tmp, path, true);
                    File.Delete(tmp);
                }
                else if (File.Exists(path)) File.Replace(tmp, path, backup);
                else File.Move(tmp, path);
                inspectCache.Clear();
                WebGLFiles.Sync(); // WebGL: IndexedDB'ye hemen yaz (sayfa yenilenince kayıt kalsın)
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Oyun kaydedilemedi: " + e.Message);
                error = $"Could not save the game: {e.Message}";
                return false;
            }
        }

        /// Kayıt yoksa ya da açılamıyorsa null. problem oyuncuya gösterilecek nedendir (yedek kullanıldıysa da dolar).
        public static SaveFile Read(out string problem) => ReadSlot(ActiveSlot, out problem, out _);

        /// Seçilen yuvayı okur. Ana dosya bozuksa yedekten (.bak) açar ve gece + dosya adını problem içine yazar.
        public static SaveFile ReadSlot(int slot, out string problem, out bool fromBackup)
        {
            FlushPendingWrites();
            slot = ClampSlot(slot);
            if (slot == 1) MigrateLegacy();
            problem = null;
            fromBackup = false;
            string mainPath = SlotPath(slot), bakPath = BackupPath(slot);
            if (!File.Exists(mainPath) && !File.Exists(bakPath)) return null;

            var main = Parse(mainPath);
            if (main != null)
            {
                if (main.version > Version) { problem = "This save is from a newer version of the game."; return null; }
                return main;
            }

            var bak = Parse(bakPath);
            if (bak != null)
            {
                if (bak.version > Version) { problem = "This save is from a newer version of the game."; return null; }
                fromBackup = true;
                problem = $"Main save could not be read. Loaded night {bak.core.night} from {Path.GetFileName(bakPath)}.";
                return bak;
            }

            problem = "The save file could not be read.";
            return null;
        }

        /// Tek bir yuvanın özetini okur; oyunu yüklemez.
        public static SlotInfo Inspect(int slot)
        {
            FlushPendingWrites();
            slot = ClampSlot(slot);
            if (slot == 1) MigrateLegacy();
            string mainPath = SlotPath(slot), bakPath = BackupPath(slot);
            string activePath = File.Exists(mainPath) ? mainPath : File.Exists(bakPath) ? bakPath : null;
            if (activePath != null)
            {
                var fi = new FileInfo(activePath);
                if (inspectCache.TryGetValue(slot, out var cached) && cached.path == activePath && cached.ticks == fi.LastWriteTimeUtc.Ticks && cached.len == fi.Length)
                    return cached.info;
            }
            var f = ReadSlot(slot, out var problem, out var fromBackup);
            var info = new SlotInfo { slot = slot, file = f, problem = problem, fromBackup = fromBackup };
            if (f?.core != null)
            {
                info.venueName = f.core.venue != null && f.core.venue.tier > 0 && !string.IsNullOrEmpty(f.core.venue.name) ? f.core.venue.Shown : "City map";
                info.night = f.core.night;
                info.profit = f.core.career?.profit ?? 0;
                info.autoTime = string.IsNullOrEmpty(f.core.autoSavedAt) ? null : f.core.autoSavedAt;
                info.manualTime = string.IsNullOrEmpty(f.core.manualSavedAt) ? null : f.core.manualSavedAt;
                if (info.autoTime == null && info.manualTime == null)
                {
                    string src = fromBackup ? bakPath : mainPath;
                    if (File.Exists(src)) info.autoTime = File.GetLastWriteTime(src).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                }
            }
            if (activePath != null)
            {
                var fi = new FileInfo(activePath);
                inspectCache[slot] = (activePath, fi.LastWriteTimeUtc.Ticks, fi.Length, info);
            }
            else inspectCache.Remove(slot);
            return info;
        }

        public static SlotInfo[] InspectAll()
        {
            var all = new SlotInfo[SlotCount];
            for (int i = 0; i < SlotCount; i++) all[i] = Inspect(i + 1);
            return all;
        }

        /// Seçili yuvanın asıl, yedek ve sabah dosyalarını siler. Eski kayıt yeniden kopyalanmasın diye işaret bırakır.
        public static bool DeleteSlot(int slot, out string error)
        {
            slot = ClampSlot(slot);
            error = null;
            try
            {
                foreach (var p in new[] { SlotPath(slot), BackupPath(slot), MorningPathOf(slot) })
                    if (File.Exists(p)) File.Delete(p);
                if (slot == 1 && (File.Exists(LegacyPath) || File.Exists(LegacyBackup)))
                {
                    Directory.CreateDirectory(RootDir);
                    File.WriteAllText(MigratedMarker, "1");
                }
                WebGLFiles.Sync();
                inspectCache.Remove(slot);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Kayıt silinemedi: " + e.Message);
                error = $"Could not delete the save: {e.Message}";
                return false;
            }
        }

        // ---------- ikinci şans ----------
        /// Kaybedilen oyunun dönebileceği sabah. Kazanılan, hakkını kullanmış ya da ayrı kaydı olmayan oyunda null.
        /// Dosya başka bir oyundan ya da önceki mekândan kalmış olabilir: tohum, mekân ve taşınılan gece tutmalı.
        public static SaveFile SecondChance(CoreData lost)
        {
            if (string.IsNullOrEmpty(lost.ending) || lost.ending == Game.NightsDone || lost.retried) return null;
            var f = Parse(MorningPath); if (f == null || f.version > Version || f.core.retried) return null;
            return f.core.seed == lost.seed && f.core.venue.tier == lost.venue.tier && f.core.venue.moved == lost.venue.moved ? f : null;
        }

        /// Hakkı harcar: o sabah asıl kayıt olur. İşaret iki dosyaya da yazılır, kapatıp açınca hak geri gelmez.
        public static void UseChance(SaveFile f) { f.core.retried = true; Write(f); WriteMorning(f); }

        static SaveFile Parse(string path)
        {
            if (!File.Exists(path)) return null;
            try { var f = JsonUtility.FromJson<SaveFile>(File.ReadAllText(path)); if (f != null && f.version > 0 && f.core != null) return f; }
            catch (Exception e) { Debug.LogWarning($"Kayıt okunamadı ({Path.GetFileName(path)}): {e.Message}"); }
            return null;
        }
    }
}
