using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    public enum TextSize { Normal, Large }

    /// Oyuncunun ayarları: ses ve bölümleri, pencere ya da tam ekran, çözünürlük, kare sınırı, yanıp sönmeler, yazı boyu, sahnelerin akışı. Kısayollar Keymap'tedir. Oyun kaydına girmez, bilgisayarda durur (PlayerPrefs).
    /// Ekranı SettingsPanel çizer. Yeni ayar: burada bir özellik, orada bir satır.
    public static class Settings
    {
        /// Ses 0-10 basamak.
        public const int Loudest = 10;
        /// Bundan küçük ekranda arayüz sığmaz (DECISIONS D-17).
        public static readonly Vector2Int Smallest = new(1280, 720);
        static readonly Vector2Int[] Usual = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160) };

        const string VolumeKey = "settings.volume", MutedKey = "settings.muted", WidthKey = "settings.window.w", HeightKey = "settings.window.h", TextKey = "settings.text",
            PartKey = "settings.volume.", AwayKey = "settings.away", CalmKey = "settings.calm", FrameKey = "settings.frames", ByHandKey = "settings.byhand", RainKey = "settings.rain", SwayKey = "settings.sway",
            CloseKey = "settings.closeup";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            Volume = PlayerPrefs.GetInt(VolumeKey, Loudest);
            Muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            text = PlayerPrefs.GetInt(TextKey, 0) == 1 ? TextSize.Large : TextSize.Normal;
            foreach (var p in Parts) Sfx.SetLevel(p, PlayerPrefs.GetInt(PartKey + p, Loudest) / (float)Loudest);
            quietAway = PlayerPrefs.GetInt(AwayKey, 0) == 1;
            fewerFlashes = PlayerPrefs.GetInt(CalmKey, 0) == 1;
            lessRain = PlayerPrefs.GetInt(RainKey, 0) == 1;
            boatSway = PlayerPrefs.GetInt(SwayKey, 1) == 1;
            byHand = PlayerPrefs.GetInt(ByHandKey, 0) == 1;
            closeUps = PlayerPrefs.GetInt(CloseKey, 1) == 1;
            frames = Allowed(PlayerPrefs.GetInt(FrameKey, UsualFrames));
            LimitFrames();
            Keymap.Load();
        }

        // ---------- ses ----------
        static int volume = Loudest;
        /// Kısılmadan önceki yükseklik. Ekranda Sound gösterilir.
        public static int Volume
        {
            get => volume;
            private set { volume = Mathf.Clamp(value, 1, Loudest); Loud(); }
        }

        /// Üst köşedeki ses düğmesi de bunu değiştirir.
        public static bool Muted
        {
            get => Sfx.Muted;
            set { Sfx.Muted = value; PlayerPrefs.SetInt(MutedKey, value ? 1 : 0); }
        }

        /// Duyulan ses: 0 kapalı, 10 en yüksek. Sıfıra inince kapanır, düğmeyle açılınca eski yüksekliğine döner.
        public static int Sound
        {
            get => Muted ? 0 : Volume;
            set
            {
                Muted = value <= 0;
                if (value <= 0) return;
                Volume = value;
                PlayerPrefs.SetInt(VolumeKey, Volume);
            }
        }

        /// Ayarlar'daki eksi ve artı. Off'tan artıya basınca hep %10 olur; eski yüksekliğe üst köşedeki ses düğmesi döndürür (#670).
        public static void Step(int by) => Sound = Mathf.Clamp(Sound + by, 0, Loudest);

        /// Ayrı ayrı kısılabilen bölümler. Düğme sesleri gibi kalanlar yalnız Everything'e bağlıdır.
        public static readonly SoundPart[] Parts = { SoundPart.Music, SoundPart.Tables, SoundPart.Crowd, SoundPart.Warnings };
        /// Bir bölümün yüksekliği, 0-10. Genel sesle çarpılır.
        public static int Part(SoundPart p) => Mathf.RoundToInt(Sfx.Level(p) * Loudest);
        public static void SetPart(SoundPart p, int value)
        {
            value = Mathf.Clamp(value, 0, Loudest);
            Sfx.SetLevel(p, value / (float)Loudest);
            PlayerPrefs.SetInt(PartKey + p, value);
        }

        static bool quietAway, away;
        /// Başka pencereye geçilince oyun susar.
        public static bool MuteInBackground
        {
            get => quietAway;
            set { quietAway = value; PlayerPrefs.SetInt(AwayKey, value ? 1 : 0); Loud(); }
        }
        /// Oyun penceresi önde mi? PauseMenu haber verir.
        public static void Focus(bool on) { away = !on; Loud(); }
        static void Loud() => AudioListener.volume = away && quietAway ? 0 : volume / (float)Loudest;

        // ---------- yazı boyu ----------
        static TextSize text;
        public static TextSize Text
        {
            get => text;
            set { text = value; PlayerPrefs.SetInt(TextKey, (int)value); }
        }
        /// Büyük yazıda kutular da yazıyla birlikte büyür, yazı kutusundan taşmaz. Eski modların ekranı hep aynı boydadır.
        /// Her ekranda aynı oranda büyür; sığmayan pencereleri Large.uss daraltır ve kaydırır (#670).
        public static float TextScale(bool houseEdge) => houseEdge && text == TextSize.Large ? LargeScale : 1;
        public const float LargeScale = 1.3f;

        // ---------- oynanış ----------
        static bool byHand;
        /// Ara sahnenin replikleri kendiliğinden geçmez, oyuncunun tıklamasını bekler.
        public static bool ScenesByHand
        {
            get => byHand;
            set { byHand = value; PlayerPrefs.SetInt(ByHandKey, value ? 1 : 0); }
        }

        static bool closeUps = true;
        /// Balina büyük kazanınca ve fedai hileciyi yakalayınca kamera masaya iner (TableLook).
        public static bool CloseUps
        {
            get => closeUps;
            set { closeUps = value; PlayerPrefs.SetInt(CloseKey, value ? 1 : 0); }
        }

        // ---------- yanıp sönme ve kare hızı ----------
        static bool fewerFlashes;
        /// Isı ışığı hiç yanmaz, polis ışıkları çakmadan sabit durur.
        public static bool FewerFlashes
        {
            get => fewerFlashes;
            set { fewerFlashes = value; PlayerPrefs.SetInt(CalmKey, value ? 1 : 0); }
        }

        static bool lessRain;
        /// Yağmur çizgileri ve kar taneleri dörtte bire iner, yağmurun ve karlı rüzgârın sesi kapanır.
        public static bool LessRain
        {
            get => lessRain;
            set { lessRain = value; PlayerPrefs.SetInt(RainKey, value ? 1 : 0); }
        }

        static bool boatSway = true;
        /// Nehir gemisi hafifçe sallanır (#838). Kapalıyken gemi dümdüz gider.
        public static bool BoatSway
        {
            get => boatSway;
            set { boatSway = value; PlayerPrefs.SetInt(SwayKey, value ? 1 : 0); }
        }

        public static readonly int[] FrameChoices = { 30, 60, 120 };
        const int UsualFrames = 60;
        static int frames = UsualFrames;
        /// Saniyedeki en çok kare. Sınır olmasa bilgisayar boşuna tam güç çalışır.
        public static int Frames
        {
            get => frames;
            set { frames = Allowed(value); PlayerPrefs.SetInt(FrameKey, frames); LimitFrames(); }
        }
        static int Allowed(int n) => System.Array.IndexOf(FrameChoices, n) < 0 ? UsualFrames : n;
        /// Ekransız koşan galeriler beklemesin diye onlarda sınır yok.
        static void LimitFrames() { if (!Application.isBatchMode) Application.targetFrameRate = frames; }

        // ---------- ekran ----------
        // Ekran biçimini ve ölçüsünü Unity kendisi hatırlar. Burada yalnız tam ekrandan dönülecek pencere ölçüsü tutulur.

        static Vector2Int Desktop => new(Display.main.systemWidth, Display.main.systemHeight);
        public static Vector2Int Size => new(Screen.width, Screen.height);

        public static bool FullScreen
        {
            get => Screen.fullScreen;
            set
            {
                if (value == Screen.fullScreen) return;
                if (value) { Remember(Size); Apply(Desktop, true); }
                else Apply(WindowSize(new Vector2Int(PlayerPrefs.GetInt(WidthKey, 0), PlayerPrefs.GetInt(HeightKey, 0)), Sizes(Desktop, false)), false);
            }
        }

        /// Bir sonraki (+1) ya da önceki (-1) çözünürlük. Listenin ucundaysa null.
        public static Vector2Int? Next(int dir) => Next(Size, dir, Sizes(Desktop, FullScreen));

        public static void SetSize(Vector2Int size)
        {
            if (!FullScreen) Remember(size);
            Apply(size, FullScreen);
        }

        static void Remember(Vector2Int window) { PlayerPrefs.SetInt(WidthKey, window.x); PlayerPrefs.SetInt(HeightKey, window.y); }
        static void Apply(Vector2Int size, bool full) => Screen.SetResolution(size.x, size.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

        // ---------- hesap: ekrana dokunmaz ----------
        /// Bu masaüstünde seçilebilecek çözünürlükler, küçükten büyüğe. Pencere masaüstünden küçük olmalı, tam ekranda masaüstünün kendisi de var.
        public static List<Vector2Int> Sizes(Vector2Int desktop, bool full)
        {
            var list = new List<Vector2Int>();
            foreach (var s in Usual)
                if (full ? s.x <= desktop.x && s.y <= desktop.y : s.x < desktop.x && s.y < desktop.y) list.Add(s);
            if (full && !list.Contains(desktop)) list.Add(desktop);
            if (list.Count == 0) list.Add(Smallest);
            return list;
        }

        /// Pencere elle çekilip listede olmayan bir ölçüye getirilmiş olabilir: o zaman en yakın büyüğüne ya da küçüğüne geçer.
        public static Vector2Int? Next(Vector2Int now, int dir, List<Vector2Int> sizes)
        {
            if (dir > 0) { foreach (var s in sizes) if (Area(s) > Area(now)) return s; }
            else for (int i = sizes.Count - 1; i >= 0; i--) if (Area(sizes[i]) < Area(now)) return sizes[i];
            return null;
        }
        static long Area(Vector2Int s) => (long)s.x * s.y;

        /// Tam ekrandan dönülecek pencere: son kullanılan, o da sığmıyorsa sığanların en büyüğü.
        public static Vector2Int WindowSize(Vector2Int last, List<Vector2Int> sizes)
        {
            var most = sizes[^1];
            return last.x >= Smallest.x && last.y >= Smallest.y && last.x <= most.x && last.y <= most.y ? last : most;
        }
    }
}
