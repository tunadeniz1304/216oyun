using UnityEngine;

namespace Casino.Tycoon
{
    /// Sağ elin masadaki fişe, karta, zara ya da topa uzanması (#557, yalnız House Edge). Nereye uzanacağını masa söyler (TableBets).
    /// Pozu PersonBody kurar, bu ondan sonra çalışıp gövdeyi eğer ve kolu noktaya götürür; söylenmeyince kol kendiliğinden eski pozuna döner.
    [DefaultExecutionOrder(60)]
    public class HandReach : MonoBehaviour
    {
        /// Omuzdan dirseğe ve dirsekten avuca, gövdenin ölçüsünde (PersonBody.Init).
        const float Upper = .155f, Fore = .16f;
        /// En çok eğilme (derece), öne kayma ve kolun esnemesi: kısa kollar masanın ortasına yetişsin.
        const float Lean = 32, Shift = .1f, Stretch = 1.25f;
        /// Elin işe gitme süresi ve hızı (m/sn).
        const float Blend = .14f, Speed = 5;
        /// Oturanın ve ayaktakinin, durduğu yerden masa üstünde yetişebildiği uzaklık.
        public const float Sitting = .46f, Standing = .6f;

        Agent agent; Transform hips, torso, head, shoulder, elbow; Vector3 point, at; bool asked; float share;

        /// Avucun yeri.
        public Vector3 Palm => elbow.TransformPoint(new Vector3(0, -Fore, 0));
        /// Elin gittiği nokta.
        public Vector3 Point => point;

        /// a'nın sağ eli bu karede p'ye uzansın. Her karede söylenir.
        public static HandReach To(Agent a, Vector3 p)
        {
            if (!a.TryGetComponent(out HandReach h))
            {
                h = a.gameObject.AddComponent<HandReach>(); h.agent = a;
                h.hips = a.transform.Find("Rig/Hips"); h.torso = h.hips.Find("Torso"); h.head = h.torso.Find("Head"); h.shoulder = h.torso.Find("ShR"); h.elbow = h.shoulder.Find("ElR");
            }
            if (h.share <= 0) h.at = p;
            (h.point, h.asked, h.enabled) = (p, true, true);
            return h;
        }

        /// Durduğu yerden yetişebildiği en yakın nokta. Uzaktaki eşyayı el oraya kadar götürür, gerisini atar.
        public static Vector3 Near(Vector3 from, Vector3 p, float reach)
        {
            var d = new Vector2(p.x - from.x, p.z - from.z); if (d.magnitude <= reach) return p;
            d = d.normalized * reach; return new Vector3(from.x + d.x, p.y, from.z + d.y);
        }

        void LateUpdate() => Step(Sim.Dt);

        /// Zaman duruyorsa PersonBody pozu yeniden kurmaz: son kare olduğu gibi kalır.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            share = Mathf.MoveTowards(share, asked ? 1 : 0, dt / Blend); asked = false;
            at = Vector3.MoveTowards(at, point, Speed * dt);
            if (share <= 0) { shoulder.localScale = Vector3.one; enabled = false; return; }
            float k = Mathf.SmoothStep(0, 1, share);

            var p = transform.InverseTransformPoint(at); float far = Mathf.InverseLerp(.26f, .58f, new Vector2(p.x, p.z).magnitude), lean = Mathf.Lerp(6, Lean, far);
            hips.localPosition += Vector3.forward * ((agent.body.seated ? .03f : Shift) * far * k);
            if (!agent.Glancing) torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean, Mathf.Clamp(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg * .6f, -35, 35), 0), k);
            head.localRotation = Quaternion.Euler(-lean * .4f * k, 0, 0) * head.localRotation;

            // iki kemikli kol: dirsek dışa ve aşağı bakar
            float size = transform.lossyScale.y, a = Upper * size, b = Fore * size; var to = at - shoulder.position; float stretch = Mathf.Clamp(to.magnitude / ((a + b) * .98f), 1, Stretch);
            shoulder.localScale = Vector3.one * Mathf.Lerp(1, stretch, k); a *= stretch; b *= stretch;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + .01f, (a + b) * .995f); var way = to.normalized;
            var bend = Vector3.ProjectOnPlane(transform.right * .8f - transform.up * .6f, way).normalized;
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var up = way * cos + bend * Mathf.Sqrt(1 - cos * cos);
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, Quaternion.FromToRotation(torso.rotation * Vector3.down, up) * torso.rotation, k);
            elbow.rotation = Quaternion.Slerp(elbow.rotation, Quaternion.FromToRotation(shoulder.rotation * Vector3.down, way * d - up * a) * shoulder.rotation, k);
        }
    }
}
