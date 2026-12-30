using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Casino.Tycoon
{
    /// Tuşu değiştirilebilen işler. Sıra ayar ekranındaki sıradır; adları kayıtta durur, değişmez.
    public enum KeyAct
    {
        CameraUp, CameraDown, CameraLeft, CameraRight, TurnLeft, TurnRight, FitHall,
        RotateLeft, RotateRight, Sell, Snap, Walls,
        Pause, Speed1, Speed2, Speed3, Lights, HeatMap, Photo
    }

    /// Oyunun kısayolları (#1243). Her işin bir asıl, bir de yedek tuşu vardır; Settings > Controls değiştirir, bilgisayarda durur (PlayerPrefs).
    /// Esc, Enter, Ctrl'lü kısayollar, kartların 1-5'i ve aramanın / tuşu sabittir. Eski modlar hep varsayılan tuşlarla oynanır.
    public static class Keymap
    {
        public const int Slots = 2;
        const string Saved = "settings.key.";

        static readonly Dictionary<KeyAct, (string name, Key first, Key second)> usual = new()
        {
            [KeyAct.CameraUp] = ("Move up", Key.W, Key.UpArrow), [KeyAct.CameraDown] = ("Move down", Key.S, Key.DownArrow),
            [KeyAct.CameraLeft] = ("Move left", Key.A, Key.LeftArrow), [KeyAct.CameraRight] = ("Move right", Key.D, Key.RightArrow),
            [KeyAct.TurnLeft] = ("Turn left", Key.Z, Key.None), [KeyAct.TurnRight] = ("Turn right", Key.X, Key.None), [KeyAct.FitHall] = ("Fit the hall", Key.F, Key.None),
            [KeyAct.RotateLeft] = ("Rotate left", Key.Q, Key.None), [KeyAct.RotateRight] = ("Rotate right", Key.E, Key.R), [KeyAct.Sell] = ("Sell", Key.Delete, Key.Backspace),
            [KeyAct.Snap] = ("Snap to grid", Key.G, Key.None), [KeyAct.Walls] = ("Lower the walls", Key.V, Key.None),
            [KeyAct.Pause] = ("Pause", Key.Space, Key.None), [KeyAct.Speed1] = ("Speed 1x", Key.Digit1, Key.None), [KeyAct.Speed2] = ("Speed 2x", Key.Digit2, Key.None), [KeyAct.Speed3] = ("Speed 3x", Key.Digit3, Key.None),
            [KeyAct.Lights] = ("Lights", Key.L, Key.None), [KeyAct.HeatMap] = ("Heat map", Key.H, Key.None), [KeyAct.Photo] = ("Photo mode", Key.P, Key.None)
        };
        /// Ayar ekranının bölümleri.
        public static readonly (string title, KeyAct from, KeyAct to)[] Groups =
            { ("Camera", KeyAct.CameraUp, KeyAct.FitHall), ("Items", KeyAct.RotateLeft, KeyAct.Walls), ("Game", KeyAct.Pause, KeyAct.Photo) };

        public static readonly KeyAct[] All = (KeyAct[])Enum.GetValues(typeof(KeyAct));
        static readonly Key[,] now = new Key[All.Length, Slots];
        /// Her değişiklikte artar. Tuşun adını yazan ekranlar buna bakıp yazısını tazeler.
        public static int Version { get; private set; }

        static Keymap() => Load();

        public static string Title(KeyAct a) => usual[a].name;
        static Key Usual(KeyAct a, int slot) => slot == 0 ? usual[a].first : usual[a].second;
        /// Oyuncunun seçtiği tuş; boşsa Key.None.
        public static Key Get(KeyAct a, int slot) => now[(int)a, slot];
        /// Şu an oynanan oyunda geçerli tuş: eski modlarda varsayılan.
        static Key Live(KeyAct a, int slot) => GameMode.HouseEdge ? Get(a, slot) : Usual(a, slot);
        public static bool Changed => All.Any(a => Get(a, 0) != Usual(a, 0) || Get(a, 1) != Usual(a, 1));

        // ---------- oyunun sorduğu ----------
        public static bool Pressed(Keyboard kb, KeyAct a) => Pressed(kb, a, 0) || Pressed(kb, a, 1);
        public static bool Pressed(Keyboard kb, KeyAct a, int slot) => kb != null && Live(a, slot) is var k and not Key.None && kb[k].wasPressedThisFrame;
        public static bool Held(Keyboard kb, KeyAct a)
        {
            for (int slot = 0; slot < Slots; slot++) if (kb != null && Live(a, slot) is var k and not Key.None && kb[k].isPressed) return true;
            return false;
        }
        public static bool Is(KeyAct a, int slot, Key k) => k != Key.None && Live(a, slot) == k;
        /// Ekrandaki ipuçlarında yazan ad: işin asıl tuşu.
        public static string Hint(KeyAct a) => Name(Live(a, 0));

        /// Klavyenin kendi yazdığı ad: Q düzeninde de F düzeninde de tuşun üstündeki harf.
        public static string Name(Key k)
        {
            switch (k)
            {
                case Key.None: return "";
                case Key.UpArrow: return "Up arrow";
                case Key.DownArrow: return "Down arrow";
                case Key.LeftArrow: return "Left arrow";
                case Key.RightArrow: return "Right arrow";
                case Key.Space or Key.Delete or Key.Backspace or Key.Tab: return k.ToString();
            }
            string name = Keyboard.current?[k].displayName;
            if (string.IsNullOrWhiteSpace(name)) name = k is >= Key.Digit1 and <= Key.Digit0 ? k.ToString()[5..] : k == Key.Slash ? "/" : k.ToString();
            return Capital(name, Keyboard.current?[Key.I].displayName == Dotless || Keyboard.current?[Key.Quote].displayName == "i");
        }
        /// Tuşun üstünde büyük harf yazar. Türkçe klavyede ı ile i ayrı tuşlardır, ikisi de I olmasın.
        const string Dotless = "\u0131";
        internal static string Capital(string name, bool turkish) => name.Length != 1 ? name : name == Dotless ? "I" : name == "i" && turkish ? "\u0130" : name.ToUpperInvariant();

        // ---------- değiştirme ----------
        /// Her yerde aynı işi gören tuşlar atanmaz. 1-5 kartları cevaplar, yalnız hız düğmelerine verilir: kart açıkken hız zaten değişmez.
        public static bool Allowed(Key k, KeyAct a) => Free(k, a) && Name(k) != "/"; // aramayı açan tuşun yeri klavyeye göre değişir
        static bool Free(Key k, KeyAct a) => k switch
        {
            Key.None or Key.Escape or Key.Enter or Key.NumpadEnter or Key.F1 or Key.CapsLock or Key.NumLock or Key.ScrollLock or Key.PrintScreen or Key.ContextMenu => false,
            >= Key.LeftShift and <= Key.RightCommand => false,
            >= Key.Digit1 and <= Key.Digit5 => a is KeyAct.Speed1 or KeyAct.Speed2 or KeyAct.Speed3,
            _ => true
        };

        /// Tuşu bu işe verir ve ne olduğunu söyler. Tuş başka bir işinse ikisi yer değiştirir; hiçbir iş tuşsuz kalmaz.
        public static string Set(KeyAct a, int slot, Key k)
        {
            if (!Allowed(k, a)) return $"{Name(k)} is used by the game";
            Key old = Get(a, slot);
            if (old == k) return $"{Title(a)}: {Name(k)}";
            string more = "";
            if (Get(a, 1 - slot) == k) now[(int)a, 1 - slot] = old; // iki tuşu yer değiştirdi
            else if (Find(k) is { } owner)
            {
                var (other, place) = owner;
                if (old != Key.None && Allowed(old, other)) { now[(int)other, place] = old; more = $". {Title(other)} is now {Name(old)}"; }
                else if (Get(other, 1 - place) != Key.None) { now[(int)other, place] = Key.None; more = $". {Title(other)} is now only {Name(Get(other, 1 - place))}"; }
                else return $"{Name(k)} is the only key for {Title(other)}";
                Tidy(other);
            }
            now[(int)a, slot] = k;
            Tidy(a);
            Save();
            return $"{Title(a)} is now {Name(k)}{more}";
        }

        static (KeyAct, int)? Find(Key k)
        {
            foreach (var a in All) for (int slot = 0; slot < Slots; slot++) if (Get(a, slot) == k) return (a, slot);
            return null;
        }
        /// Boşluk hep yedektedir: ipuçları asıl tuşu yazar.
        static void Tidy(KeyAct a) { if (Get(a, 0) == Key.None) (now[(int)a, 0], now[(int)a, 1]) = (Get(a, 1), Key.None); }

        public static void Reset()
        {
            foreach (var a in All) for (int slot = 0; slot < Slots; slot++) { now[(int)a, slot] = Usual(a, slot); PlayerPrefs.DeleteKey(Pref(a, slot)); }
            PlayerPrefs.Save(); // hemen diske: oyun birden kapansa da eski tuşlar geri gelmesin
            Version++;
        }

        internal static string Pref(KeyAct a, int slot) => Saved + a + "." + slot;
        static void Save()
        {
            foreach (var a in All) for (int slot = 0; slot < Slots; slot++) PlayerPrefs.SetInt(Pref(a, slot), (int)Get(a, slot));
            PlayerPrefs.Save();
            Version++;
        }
        /// Settings.Load çağırır. Bozuk ya da çakışan kayıtta bütün tuşlar varsayılana döner.
        internal static void Load()
        {
            var used = new HashSet<Key>(); bool ok = true;
            foreach (var a in All)
                for (int slot = 0; slot < Slots; slot++)
                {
                    var k = now[(int)a, slot] = (Key)PlayerPrefs.GetInt(Pref(a, slot), (int)Usual(a, slot));
                    ok &= k == Key.None ? slot > 0 : Enum.IsDefined(typeof(Key), k) && Free(k, a) && used.Add(k); // klavye henüz bağlanmamış olabilir: adına bakılmaz
                }
            if (!ok) Reset(); else Version++;
        }
    }
}
