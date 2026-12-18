using System;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;

namespace HouseEdge.Simulation
{
    // Hi-Lo kart değiştirme zamanlama çubuğu: hedef pencere, ritim ve tolerans.
    // Hile becerisi pencereyi genişletir (MASTER: "zamanlama penceresi genişler").
    // Zamanlama gösterimi Unity katmanındadır (§1.2); burası yalnızca saf puanlamadır.
    // A11Y18-02 (HCI18-17): Ayarlar'daki Cheat/Reflex Assist (Normal/Wide/Slow)
    // pencereleri ve çubuk periyodunu buradan ölçekler; Normal'de davranış aynıdır.
    public static class StreetCheatTiming
    {
        public const float PerfectBaseSeconds = 0.05f;
        // H-05 kalanı: Good penceresi 0,20 sn çok dardı; BALANCE süre değeri
        // vermediği için 0,35 sn tabanına çekildi (beceri ölçeği aynen kalır).
        public const float GoodBaseSeconds = 0.35f;
        public const float WindowScalePerSkillPoint = 0.25f;

        // Çubuk ritmi: bir tam tur süresi ve hedef bölgenin çubuktaki konumu.
        public const float HiLoBarPeriodSeconds = 2.0f;

        /// <summary>A11Y18-02: Assist=Slow iken çubuk periyodu ×1,5 (Normal/Wide'da ×1).</summary>
        public static float EffectiveBarPeriodSeconds
        {
            get { return HiLoBarPeriodSeconds * A11ySettings.AssistBarPeriodMultiplier; }
        }
        public const float HiLoBarTargetPosition = 0.9f;

        // Refleks başarısı eşiği: altında Poor/Miss sayılır, risk ani yükselir (§5.5).
        public const float SuccessQualityThreshold = 0.6f;

        public static float GetWindowScale(int cheatSkill)
        {
            int s = cheatSkill < 1 ? 1 : (cheatSkill > 5 ? 5 : cheatSkill);
            return 1f + (s - 1) * WindowScalePerSkillPoint;
        }

        public static float GetPerfectWindow(int cheatSkill)
        {
            return PerfectBaseSeconds * GetWindowScale(cheatSkill) * A11ySettings.AssistWindowMultiplier;
        }

        public static float GetGoodWindow(int cheatSkill)
        {
            return GoodBaseSeconds * GetWindowScale(cheatSkill) * A11ySettings.AssistWindowMultiplier;
        }

        // Çubuk konumu hatasını saniyeye çevirir, sonra Evaluate'a devreder.
        public static ReflexResult EvaluateBarPosition(float barPosition01, float periodSeconds, int cheatSkill)
        {
            float posError = Math.Abs(barPosition01 - HiLoBarTargetPosition);
            return Evaluate(posError * periodSeconds, cheatSkill);
        }

        // Kalite eğrisi: Perfect bandında 1, Good bandında 0.95→0.6, ötesinde
        // Good penceresinin 2,5 katına kadar doğrusal sıfırlanır (sürekli, basamaksız).
        public static ReflexResult Evaluate(float timingErrorSeconds, int cheatSkill)
        {
            float error = Math.Abs(timingErrorSeconds);
            float perfect = GetPerfectWindow(cheatSkill);
            float good = GetGoodWindow(cheatSkill);
            var result = new ReflexResult();
            if (error <= perfect)
            {
                result.Grade = ReflexGrade.Perfect;
                result.Quality = 1f;
                result.IsSuccess = true;
            }
            else if (error <= good)
            {
                float t = (error - perfect) / Math.Max(0.0001f, good - perfect);
                result.Grade = ReflexGrade.Good;
                result.Quality = 0.95f - 0.35f * t;
                result.IsSuccess = true;
            }
            else
            {
                float decaySpan = good * 1.5f;
                float quality = 0.6f * (1f - Math.Min(1f, (error - good) / decaySpan));
                result.Quality = Math.Max(0f, quality);
                result.Grade = error <= good * 1.5f ? ReflexGrade.Poor : ReflexGrade.Miss;
                result.IsSuccess = false;
            }
            return result;
        }
    }
}
