using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    public enum TextSize { Normal, Large }

    /// Oyuncunun ayarları: ses, pencere ya da tam ekran, çözünürlük, yazı boyu. Oyun kaydına girmez, bilgisayarda durur (PlayerPrefs).
    /// Ekranı SettingsPanel çizer. Yeni ayar: burada bir özellik, orada bir satır.
    public static class Settings
    {
        /// Ses 0-10 basamak.
        public const int Loudest = 10;
        /// Bundan küçük ekranda arayüz sığmaz (DECISIONS D-17).
        public static readonly Vector2Int Smallest = new(1280, 720);
        static readonly Vector2Int[] Usual = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160) };

        const string VolumeKey = "settings.volume", MutedKey = "settings.muted", WidthKey = "settings.window.w", HeightKey = "settings.window.h", TextKey = "settings.text";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Load()
        {
            Volume = PlayerPrefs.GetInt(VolumeKey, Loudest);
            Muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            text = PlayerPrefs.GetInt(TextKey, 0) == 1 ? TextSize.Large : TextSize.Normal;
        }

        // ---------- ses ----------
        static int volume = Loudest;
        /// Kısılmadan önceki yükseklik. Ekranda Sound gösterilir.
        public static int Volume
        {
            get => volume;
            private set { volume = Mathf.Clamp(value, 1, Loudest); AudioListener.volume = volume / (float)Loudest; }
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

        /// Ayarlar'daki eksi ve artı. Üst düğmeyle kapatılan ses artıyla eski yüksekliğine döner;
        /// eksiyle sıfıra inildiyse son yükseklik zaten 1'dir, artı yine %10 yapar.
        public static void Step(int by)
        {
            if (by > 0 && Muted) Muted = false;
            else Sound += by;
        }

        // ---------- yazı boyu ----------
        static TextSize text;
        public static TextSize Text
        {
            get => text;
            set { text = value; PlayerPrefs.SetInt(TextKey, (int)value); }
        }
        /// Büyük yazıda kutular da yazıyla birlikte büyür, yazı kutusundan taşmaz. Eski modların ekranı hep aynı boydadır.
        /// wide: ekranın eni, büyütülmeden önceki arayüz birimiyle. Dar ekranda en geniş pencere sığana kadar büyür.
        public static float TextScale(bool houseEdge, float wide) => houseEdge && text == TextSize.Large ? Mathf.Clamp(wide / WidestWindow, 1, 1.15f) : 1;
        const float WidestWindow = 1520;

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
