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
        const float TeaLean = 30;

        Vector3 teaWant, teaAt, teaGlide; bool teaAsked, teaFar; float teaShare, teaSip;

        /// Elin çaya ayrılmış payı: 0 kendi pozunda, 1 bütünüyle çayda.
        public float TeaShare => teaShare;
        /// Bardağın elde tutulduğu yer.
        public Vector3 TeaPalm => InPalm(elR);
        Vector3 InPalm(Transform hand) => hand.TransformPoint(Palm) + transform.TransformVector(new Vector3(0, 0, .03f));

        /// Sağ el sahnedeki bu noktaya uzanır (tepsi, karşıdakinin eli, tabak). Gerekirse öne eğilir.
        public void ReachTea(Vector3 at) { teaWant = transform.InverseTransformPoint(at); teaAsked = teaFar = true; teaSip = 0; }
        /// Bardak göğüs önünde durur, sip 1 olunca ağızdadır.
        public void HoldTea(float sip) { teaAsked = true; teaFar = false; teaSip = Clamp01(sip); teaWant = new Vector3(.11f, ShoulderHeight - .1f, .25f); }
        /// El kendi pozuna döner.
        public void LeaveTea() => teaAsked = false;

        float ShoulderHeight => hips.localPosition.y + rig.localPosition.y + shR.localPosition.y;

        void AdvanceTea(float dt)
        {
            if (!teaAsked && teaShare <= 0) return;
            if (teaShare <= 0) { teaAt = transform.InverseTransformPoint(TeaPalm); teaGlide = Vector3.zero; }
            teaShare = MoveTowards(teaShare, teaAsked ? 1 : 0, dt / TeaBlend);
            if (teaAsked) teaAt = Vector3.SmoothDamp(teaAt, teaWant, ref teaGlide, TeaSettle, Infinity, dt);
        }

        /// Gövde hedefe yetişecek kadar eğilir, baş işe bakar, kol eklemlerin gerçek boyuyla bardağa gider.
        void TeaPose(ref Pose o)
        {
            float k = SmoothStep(0, 1, teaShare);
            var at = teaAt;
            if (teaFar)
            {
                o.torso = Vector3.Lerp(o.torso, new Vector3(4, Clamp(Atan2(at.x, Max(.1f, at.z)) * Rad2Deg * .5f - 10, -30, 20), 0), k);
                float arm = elR.localPosition.magnitude + ToHand - .006f, lean = o.torso.x;
                for (int i = 0; i < 13 && lean < TeaLean; i++)
                {
                    o.torso.x = lean;
                    if ((at - new Vector3(0, 0, .03f) - StaffTorsoPoint(o, shR.localPosition)).magnitude <= arm) break;
                    lean += 2;
                }
                o.head = Vector3.Lerp(o.head, new Vector3(10 - o.torso.x * .6f, -o.torso.y * .5f, 0), k);
            }
            else
            {
                float g = teaSip * k;
                To(ref o.torso, 3 - 4 * g, 0, 0, k); To(ref o.head, 4 - 12 * g, o.head.y * (1 - g), 0, k);
                // bardağın ağzı dudağa gelir, eğim artınca dibi kalkar
                var tilt = Quaternion.Euler(TeaTilt, 0, 0); float s = Max(.3f, ScaleY);
                var mouth = StaffHeadPoint(o, new Vector3(0, .109f, .174f));
                at = Vector3.Lerp(at, mouth - tilt * new Vector3(0, TeaRim / s, -.02f / s), g);
            }
            var aim = o; Arm(ref aim, true, at - new Vector3(0, 0, .03f), .75f, -.35f);
            o.shR = Turn(o.shR, aim.shR, k); o.elR = Turn(o.elR, aim.elR, k);
            askR = HandShape.Pinch;
        }
        static Vector3 Turn(Vector3 a, Vector3 b, float k) => Signed(Quaternion.Slerp(Quaternion.Euler(a), Quaternion.Euler(b), k).eulerAngles);

        /// Tutulan yerden bardağın ağzına yükseklik (metre).
        public const float TeaRim = .05f;
        /// Bardağın içerken eğimi (derece).
        public float TeaTilt => -34 * teaSip * teaShare;
    }
}
