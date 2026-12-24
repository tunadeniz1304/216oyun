using System;
using System.Collections.Generic;
using System.IO;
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

    /// House Edge'in kayıt dosyası. Yazarken bir önceki hâli yedekte kalır; dosya bozulursa oradan açılır.
    /// Yanında bir dosya daha durur: şimdiki mekâna girilen sabah. Kaybeden oyuncu bir kez oraya döner.
    public static class Saves
    {
        public const int Version = 1;

        /// Testler başka klasör kullanır; null ise oyunun kendi klasörü.
        public static string Dir;
        public static string FilePath => Path.Combine(Dir ?? Application.persistentDataPath, "house-edge.json");
        static string Backup => FilePath + ".bak";
        public static string MorningPath => Path.Combine(Dir ?? Application.persistentDataPath, "house-edge-morning.json");
        public static bool Exists => File.Exists(FilePath) || File.Exists(Backup);

        public static void Write(SaveFile f) => Write(f, FilePath, Backup);
        /// Mekâna girilen sabah. Asıl kayda dokunmaz, her taşınmada yenilenir.
        public static void WriteMorning(SaveFile f) => Write(f, MorningPath, null);

        static void Write(SaveFile f, string path, string backup)
        {
            f.version = Version;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)); string tmp = path + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(f));
                if (File.Exists(path)) File.Replace(tmp, path, backup); else File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning("Oyun kaydedilemedi: " + e.Message); }
        }

        /// Kayıt yoksa ya da açılamıyorsa null. problem oyuncuya gösterilecek nedendir.
        public static SaveFile Read(out string problem)
        {
            problem = null; if (!Exists) return null;
            foreach (var path in new[] { FilePath, Backup })
            {
                var f = Parse(path); if (f == null) continue;
                if (f.version > Version) { problem = "This save is from a newer version of the game."; return null; }
                return f;
            }
            problem = "The save file could not be read."; return null;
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
