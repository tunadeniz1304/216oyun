using System;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// A11Y18-02/07/08: erisilebilirlik ayarlarinin tek kaynagi. Degerler
    /// PlayerPrefs'te he_a11y_* anahtarlariyla kalicidir; varsayilanlar
    /// (100% metin, hareket azaltma kapali, renk korlugu paleti kapali)
    /// mevcut oyun davranisini degistirmez. D-29: Cheat/Reflex assist kalkti;
    /// eski he_a11y_assist anahtari kayitta kalirsa okunmaz (zararsiz).
    /// </summary>
    public static class A11ySettings
    {
        public const string TextScaleKey = "he_a11y_text_scale";
        public const string ReduceMotionKey = "he_a11y_reduce_motion";
        public const string ColorblindKey = "he_a11y_colorblind";
        // D-29 oncesi Cheat/Reflex assist anahtari; yalniz ResetToDefaults siler.
        private const string LegacyAssistKey = "he_a11y_assist";

        public const int TextScaleOptionCount = 3;

        /// <summary>Metin olcegi secenekleri: %100 / %115 / %130.</summary>
        public static readonly float[] TextScaleFactors = { 1f, 1.15f, 1.30f };
        public static readonly string[] TextScaleLabels = { "100%", "115%", "130%" };

        public const string SavesChangedMessage = "A11ySettings";

        /// <summary>Herhangi bir ayar degistiginde (ayarlar paneli/UI tazelemesi icin).</summary>
        public static event Action Changed;

        // ------------------------------------------------------------------
        // PlayerPrefs destekli ayarlar
        // ------------------------------------------------------------------

        public static int TextScaleOption
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(TextScaleKey, 0), 0, TextScaleOptionCount - 1); }
            set
            {
                int clamped = Mathf.Clamp(value, 0, TextScaleOptionCount - 1);
                if (PlayerPrefs.GetInt(TextScaleKey, 0) == clamped) return;
                PlayerPrefs.SetInt(TextScaleKey, clamped);
                SaveAndNotify();
            }
        }

        public static float TextScale
        {
            get { return TextScaleFactors[TextScaleOption]; }
        }

        public static string TextScaleLabel
        {
            get { return TextScaleLabels[TextScaleOption]; }
        }

        public static bool ReduceMotion
        {
            get { return PlayerPrefs.GetInt(ReduceMotionKey, 0) == 1; }
            set
            {
                int next = value ? 1 : 0;
                if (PlayerPrefs.GetInt(ReduceMotionKey, 0) == next) return;
                PlayerPrefs.SetInt(ReduceMotionKey, next);
                SaveAndNotify();
            }
        }

        public static bool Colorblind
        {
            get { return PlayerPrefs.GetInt(ColorblindKey, 0) == 1; }
            set
            {
                int next = value ? 1 : 0;
                if (PlayerPrefs.GetInt(ColorblindKey, 0) == next) return;
                PlayerPrefs.SetInt(ColorblindKey, next);
                SaveAndNotify();
            }
        }

        // ------------------------------------------------------------------
        // Saf yardimcilar (test edilebilir)
        // ------------------------------------------------------------------

        public static string FormatTextScaleOption(int option)
        {
            return TextScaleLabels[Mathf.Clamp(option, 0, TextScaleOptionCount - 1)];
        }

        /// <summary>Tum he_a11y_* anahtarlarini varsayilana dondurur (test/temizlik).</summary>
        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(TextScaleKey);
            PlayerPrefs.DeleteKey(ReduceMotionKey);
            PlayerPrefs.DeleteKey(ColorblindKey);
            PlayerPrefs.DeleteKey(LegacyAssistKey);
            PlayerPrefs.Save();
            RaiseChanged();
        }

        private static void SaveAndNotify()
        {
            PlayerPrefs.Save();
            RaiseChanged();
        }

        private static void RaiseChanged()
        {
            Action handler = Changed;
            if (handler != null) handler();
        }
    }
}
