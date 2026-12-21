using PrimeTween;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// M11a ortak "juice" yardımcısı (HE-48): buton sıkışma/zıplama, panel/kart pop-in ve kart
    /// kaldırma için TEK API ve TEK sabit kaynağı. Sonraki modüller (M04, M06, M07, M10, M15) yeni
    /// efekt yazmadan bu sınıfı çağırır. Mevcut UiPopTween (PopMath), UiPanelTween (PanelTweenMath)
    /// ve UiCardLift aynı sabitleri buradan okur; değerler yalnız burada değişir.
    /// Süre/ölçek önerileri: docs/qa/GAME_FEEL_PX_STANDARD.md, docs/FEEL_PASS_TIER1.md.
    /// Reduce Motion (A11ySettings.ReduceMotion) açıkken hareket atlanır: çağrı hedefi anında
    /// son duruma getirir ve tween başlatmaz (geçersiz/default Tween döner). Unscaled zaman kullanılır.
    /// Not: aynı hedefte çakışan çağrılar önceki tween'i durdurmaz; çağıran gerekirse kendisi durdurur.
    /// </summary>
    public static class UiJuice
    {
        // ---------------------------------------------------------------- buton
        public const float ButtonPressScale = 0.92f;
        public const float ButtonPressDuration = 0.06f;
        public const float ButtonReleasePeakScale = 1.06f;
        public const float ButtonReleaseDuration = 0.18f;
        public const float ButtonHoverScale = 1.03f;
        public const float ButtonHoverDuration = 0.12f;
        public const float ButtonHoverLighten = 0.14f;
        /// <summary>OutBack sabiti: 0.92 → 1.0 salınımında tepe tam 1.06 olacak şekilde seçildi.</summary>
        public const float ButtonReleaseBackOvershoot = 6.68f;
        /// <summary>Reduce Motion açıkken hareket genliğinin kalan oranı (en az %80 azalır).</summary>
        public const float MotionReduceScale = 0.2f;

        // ---------------------------------------------------------------- panel / modal pop-in
        public const float PanelOpenDuration = 0.22f;
        public const float PanelCloseDuration = 0.14f;
        public const float PanelOpenFromScale = 0.9f;
        public const float PanelCloseToScale = 0.95f;
        public const float OutBackOvershoot = 1.70158f;

        // ---------------------------------------------------------------- hafif pop (para kapsülü, panel girişi)
        public const float CashPopAmplitude = 0.15f;
        public const float CashPopDuration = 0.2f;
        public const float PanelIntroFromScale = 0.98f;
        public const float PanelIntroDuration = 0.18f;

        // ---------------------------------------------------------------- kart kaldırma
        /// <summary>Hover'da kartın yukarı kalktığı piksel (varsayılan; kart başına ezilebilir).</summary>
        public const float CardLiftPixels = 3f;
        /// <summary>Kaldırma tween süresi: buton hover süresiyle aynı.</summary>
        public const float CardLiftDuration = ButtonHoverDuration;
        /// <summary>UiCardLift.Update içinde kaldırmanın üstel yaklaşma hızı (1/sn).</summary>
        public const float CardLiftBlendSpeed = 16f;
        /// <summary>Basınca kart ölçeğinin yaklaşma hızı (1/sn).</summary>
        public const float CardScaleBlendSpeed = 18f;
        /// <summary>Basış sonrası kart pop süresi.</summary>
        public const float CardPopDuration = 0.18f;

        /// <summary>Reduce Motion açık mı (tek giriş noktası).</summary>
        public static bool ReduceMotion
        {
            get { return A11ySettings.ReduceMotion; }
        }

        // ---------------------------------------------------------------- API

        /// <summary>
        /// Buton sıkışma + zıplama: rest → 0.92 (60 ms) → 1.06 tepe → rest (180 ms). Reduce Motion açıkken
        /// ölçek anında <paramref name="restScale"/> olur ve tween başlamaz.
        /// </summary>
        public static Tween ButtonPress(Transform target, Vector3 restScale)
        {
            if (target == null) return default(Tween);
            if (ReduceMotion)
            {
                target.localScale = restScale;
                return default(Tween);
            }
            float total = ButtonPressDuration + ButtonReleaseDuration;
            return Tween.Custom(target, 0f, 1f, total,
                delegate (Transform t, float p)
                {
                    if (t == null) return;
                    float elapsed = p * total;
                    float s = elapsed < ButtonPressDuration
                        ? PopMath.PressScaleAt(elapsed / ButtonPressDuration)
                        : PopMath.ReleaseScale((elapsed - ButtonPressDuration) / ButtonReleaseDuration);
                    t.localScale = restScale * s;
                }, Ease.Linear, useUnscaledTime: true);
        }

        /// <summary>Buton sıkışma + zıplama; dinlenme ölçeği hedefin o anki ölçeğidir.</summary>
        public static Tween ButtonPress(Transform target)
        {
            return target == null ? default(Tween) : ButtonPress(target, target.localScale);
        }

        /// <summary>
        /// Panel/kart pop-in: rest × 0.9 → rest (220 ms, out-back). Reduce Motion açıkken ölçek anında
        /// <paramref name="restScale"/> olur ve tween başlamaz.
        /// </summary>
        public static Tween PopIn(Transform target, Vector3 restScale)
        {
            if (target == null) return default(Tween);
            if (ReduceMotion)
            {
                target.localScale = restScale;
                return default(Tween);
            }
            target.localScale = restScale * PanelOpenFromScale;
            return Tween.Custom(target, 0f, 1f, PanelOpenDuration,
                delegate (Transform t, float p)
                {
                    if (t == null) return;
                    t.localScale = restScale * PanelTweenMath.OpenScale(p);
                }, Ease.Linear, useUnscaledTime: true);
        }

        /// <summary>Pop-in; dinlenme ölçeği hedefin o anki ölçeğidir.</summary>
        public static Tween PopIn(Transform target)
        {
            return target == null ? default(Tween) : PopIn(target, target.localScale);
        }

        /// <summary>
        /// Kart kaldırma: RectTransform'u taban y konumundan <paramref name="liftPixels"/> yukarı taşır
        /// (<paramref name="lifted"/> false ise tabana indirir). Reduce Motion açıkken konum anında son
        /// duruma gelir. RectTransform olmayan hedeflerde bir şey yapmaz.
        /// </summary>
        public static Tween CardLift(Transform target, float baseAnchoredY, bool lifted, float liftPixels = CardLiftPixels)
        {
            RectTransform rect = target as RectTransform;
            if (rect == null) return default(Tween);
            float endY = baseAnchoredY + (lifted ? Mathf.Max(0f, liftPixels) : 0f);
            if (ReduceMotion)
            {
                SetAnchoredY(rect, endY);
                return default(Tween);
            }
            float startY = rect.anchoredPosition.y;
            return Tween.Custom(rect, 0f, 1f, CardLiftDuration,
                delegate (RectTransform r, float p)
                {
                    if (r == null) return;
                    SetAnchoredY(r, Mathf.Lerp(startY, endY, PopMath.EaseOutCubic(p)));
                }, Ease.Linear, useUnscaledTime: true);
        }

        private static void SetAnchoredY(RectTransform rect, float y)
        {
            Vector2 pos = rect.anchoredPosition;
            pos.y = y;
            rect.anchoredPosition = pos;
        }
    }
}
