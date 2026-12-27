using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Çay bardağını tutan sağ el (#768, yalnız House Edge). Bardağın yerini el belirler: TeaService bardağı TeaPalm'a koyar.
    /// Kol, pozun yumuşatılmış son hâlinin üstüne kurulur; bu yüzden el hedefe tam gider. Yalnız görüntüdür.
    public partial class PersonBody
    {
        /// Elin işe gidip dönme süresi ve hedefler arası geçiş süresi (saniye).
        const float TeaBlend = .28f, TeaSettle = .11f;
        /// En çok öne eğilme (derece).
        const float TeaLean = 34, TeaGuestLean = 30;
        /// Tezgâha yanaşma: adımın süresi (saniye).
        const float TeaStepFor = .5f;

        Vector3 teaWant, teaAt, teaGlide; bool teaAsked, teaFar; float teaShare, teaSip, teaSipWant, teaLean, teaStep, teaStepAt; bool teaNear;

        /// Elin çaya ayrılmış payı: 0 kendi pozunda, 1 bütünüyle çayda.
        public float TeaShare => teaShare;
        /// Bardağın elde tutulduğu yer.
        public Vector3 TeaPalm => InPalm(elR);
        Vector3 InPalm(Transform hand) => hand.TransformPoint(Palm) + transform.TransformVector(new Vector3(0, 0, .03f));

        /// Sağ el sahnedeki bu noktaya uzanır (tepsi, karşıdakinin eli, tabak). Gerekirse öne eğilir.
        public void ReachTea(Vector3 at) { teaWant = transform.InverseTransformPoint(at); teaAsked = teaFar = true; teaSipWant = 0; }
        /// Bardak göğüs önünde durur, sip 1 olunca ağızdadır.
        public void HoldTea(float sip) { teaAsked = true; teaFar = false; teaSipWant = Clamp01(sip); teaWant = new Vector3(.11f, ShoulderHeight - .1f, .22f); }
        /// Tezgâhın başındayken o kadar öne yanaşır (metre), bırakınca geri çekilir. Yeri değişmez, yalnız bedeni kayar.
        public void ComeNear(float metres) { teaNear = metres > 0; if (teaNear) teaStep = metres / Max(.3f, ScaleY); }
        /// El kendi pozuna döner.
        public void LeaveTea() => teaAsked = false;

        /// Dik dururken omzunun yerden yüksekliği (metre).
        public float StandShoulder => (figure != null ? figure.joints[4].y : HipHeight + .3f) * ScaleY;
        float ShoulderHeight => hips.localPosition.y + rig.localPosition.y + shR.localPosition.y;

        void AdvanceTea(float dt)
        {
            teaStepAt = MoveTowards(teaStepAt, teaNear && act != Act.Walk ? 1 : 0, dt / (act == Act.Walk ? .15f : TeaStepFor));
            if (!teaAsked && teaShare <= 0) return;
            if (teaShare <= 0) { teaAt = transform.InverseTransformPoint(TeaPalm); teaGlide = Vector3.zero; teaSip = 0; teaLean = teaFar ? 1 : 0; }
            teaShare = MoveTowards(teaShare, teaAsked ? 1 : 0, dt / TeaBlend);
            teaSip = MoveTowards(teaSip, teaAsked ? teaSipWant : 0, dt * 3.5f); teaLean = MoveTowards(teaLean, teaFar ? 1 : 0, dt * 3.5f);
            if (teaAsked) teaAt = Vector3.SmoothDamp(teaAt, teaWant, ref teaGlide, TeaSettle, Infinity, dt);
        }

        /// Gövde hedefe yetişecek kadar eğilir, baş işe bakar, kol eklemlerin gerçek boyuyla bardağa gider.
        void TeaPose(ref Pose o)
        {
            if (teaStepAt > 0 && figure != null) TeaForward(ref o);
            float k = SmoothStep(0, 1, teaShare);
            if (k <= 0) return;
            // iki duruş birbirine karışır: uzanırken eğilir, içerken doğrulur
            var at = teaAt; float f = SmoothStep(0, 1, teaLean), g = SmoothStep(0, 1, teaSip);
            To(ref o.hips, 0, 0, 0, k); To(ref o.torso, 3 - 4 * g, 0, 0, k); To(ref o.head, 4 - 12 * g, o.head.y * (1 - g), 0, k);
            if (f > 0)
            {
                var stand = o;
                o.torso = new Vector3(4, Clamp(Atan2(at.x, Max(.1f, at.z)) * Rad2Deg * .5f - 10, -30, 20), 0);
                float arm = elR.localPosition.magnitude + ToHand - .006f, most = look.role.IsStaff() ? TeaLean : TeaGuestLean;
                // yetişen ilk eğim; hiçbiri yetişmezse en yakını (çok eğilen kısanın omzu alçalır, eli aşağıda kalır)
                float best = o.torso.x, least = Infinity;
                for (; o.torso.x < most; o.torso.x += .5f)
                {
                    float far = (at - new Vector3(0, 0, .03f) - StaffTorsoPoint(o, shR.localPosition)).magnitude;
                    if (far < least) (least, best) = (far, o.torso.x);
                    if (far <= arm) break;
                }
                o.torso.x = best;
                o.head = new Vector3(10 - o.torso.x * .6f, -o.torso.y * .5f, 0);
                o.torso = Vector3.Lerp(stand.torso, o.torso, f * k); o.head = Vector3.Lerp(stand.head, o.head, f * k);
            }
            if (g > 0)
            {
                // bardağın ağzı dudağa gelir, eğim artınca dibi kalkar
                var tilt = Quaternion.Euler(TeaTilt, 0, 0); float s = Max(.3f, ScaleY);
                var mouth = StaffHeadPoint(o, new Vector3(0, .109f, .174f));
                at = Vector3.Lerp(at, mouth - tilt * new Vector3(0, TeaRim / s, -.02f / s), g);
            }
            var aim = o; Arm(ref aim, true, at - new Vector3(0, 0, .03f), .75f, -.35f);
            o.shR = Turn(o.shR, aim.shR, k); o.elR = Turn(o.elR, aim.elR, k);
            askR = HandShape.Pinch;
        }
        /// Önce bir ayak, sonra öteki öne gelir; ayaklar yerde kaymaz.
        void TeaForward(ref Pose o)
        {
            float u = teaStepAt, a = Clamp01(2 * u), b = Clamp01(2 * u - 1);
            o.z += u * teaStep;
            if (u < 1 && act != Act.Walk) Plant(ref o, (a - u) * teaStep, (b - u) * teaStep, .02f * Sin(PI * a), .02f * Sin(PI * b));
        }
        bool TeaPosing => teaShare > 0 || teaStepAt > 0;
        static Vector3 Turn(Vector3 a, Vector3 b, float k) => Signed(Quaternion.Slerp(Quaternion.Euler(a), Quaternion.Euler(b), k).eulerAngles);

        /// Tutulan yerden bardağın ağzına yükseklik (metre).
        public const float TeaRim = .05f;
        /// Bardağın içerken eğimi (derece).
        public float TeaTilt => -34 * SmoothStep(0, 1, teaSip) * teaShare;
    }
}
