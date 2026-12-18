using System;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// A11Y18-02/07/08: erisilebilirlik ayarlarinin tek kaynagi. Degerler
    /// PlayerPrefs'te he_a11y_* anahtarlariyla kalicidir; varsayilanlar
    /// (100% metin, hareket azaltma kapali, renk korlugu paleti kapali,
    /// Normal hile yardimi) mevcut oyun davranisini degistirmez.
    /// </summary>
    public static class A11ySettings
    {
        public const string TextScaleKey = "he_a11y_text_scale";
        public const string ReduceMotionKey = "he_a11y_reduce_motion";
        public const string ColorblindKey = "he_a11y_colorblind";
        public const string AssistKey = "he_a11y_assist";

        public const int TextScaleOptionCount = 3;
        public const int AssistOptionCount = 3;

        /// <summary>Metin olcegi secenekleri: %100 / %115 / %130.</summary>
        public static readonly float[] TextScaleFactors = { 1f, 1.15f, 1.30f };
        public static readonly string[] TextScaleLabels = { "100%", "115%", "130%" };
        public static readonly string[] AssistLabels = { "Normal", "Wide", "Slow" };

        /// <summary>HCI18-17 karari: Wide pencereleri %50 genisletir.</summary>
        public const float AssistWideWindowFactor = 1.5f;

        /// <summary>Slow: Hi-Lo zamanlama cubugu periyodunu x1,5 yapar.</summary>
        public const float AssistSlowBarPeriodFactor = 1.5f;

        public const string SavesChangedMessage = "A11ySettings";

        public enum AssistMode
        {
            Normal = 0,
            Wide = 1,
            Slow = 2
        }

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

        public static int AssistOption
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(AssistKey, 0), 0, AssistOptionCount - 1); }
            set
            {
                int clamped = Mathf.Clamp(value, 0, AssistOptionCount - 1);
                if (PlayerPrefs.GetInt(AssistKey, 0) == clamped) return;
                PlayerPrefs.SetInt(AssistKey, clamped);
                SaveAndNotify();
            }
        }

        public static AssistMode Assist
        {
            get { return (AssistMode)AssistOption; }
            set { AssistOption = (int)value; }
        }

        public static string AssistLabel
        {
            get { return AssistLabels[AssistOption]; }
        }

        /// <summary>Hile zamanlama penceresi carpani (Wide = 1.5, digerleri = 1).</summary>
        public static float AssistWindowMultiplier
        {
            get { return WindowMultiplierFor(Assist); }
        }

        /// <summary>Zamanlama cubugu periyodu carpani (Slow = 1.5, digerleri = 1).</summary>
        public static float AssistBarPeriodMultiplier
        {
            get { return BarPeriodMultiplierFor(Assist); }
        }

        // ------------------------------------------------------------------
        // Saf yardimcilar (test edilebilir)
        // ------------------------------------------------------------------

        public static float WindowMultiplierFor(AssistMode mode)
        {
            return mode == AssistMode.Wide ? AssistWideWindowFactor : 1f;
        }

        public static float BarPeriodMultiplierFor(AssistMode mode)
        {
            return mode == AssistMode.Slow ? AssistSlowBarPeriodFactor : 1f;
        }

        public static string FormatTextScaleOption(int option)
        {
            return TextScaleLabels[Mathf.Clamp(option, 0, TextScaleOptionCount - 1)];
        }

        public static string FormatAssistOption(int option)
        {
            return AssistLabels[Mathf.Clamp(option, 0, AssistOptionCount - 1)];
        }

        /// <summary>Tum he_a11y_* anahtarlarini varsayilana dondurur (test/temizlik).</summary>
        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey(TextScaleKey);
            PlayerPrefs.DeleteKey(ReduceMotionKey);
            PlayerPrefs.DeleteKey(ColorblindKey);
            PlayerPrefs.DeleteKey(AssistKey);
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
