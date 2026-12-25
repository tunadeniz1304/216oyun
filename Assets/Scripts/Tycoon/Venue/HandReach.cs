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
        const float Lean = 46f, Shift = .36f, SeatShift = .22f, Stretch = 2.45f;
        /// Elin işe gitme süresi ve hızı (m/sn).
        const float Blend = .12f, Speed = 8f;
        /// Oturanın ve ayaktakinin, durduğu yerden masa üstünde yetişebildiği uzaklık.
        public const float Sitting = 1.25f, Standing = 1.35f;

        Agent agent; Transform hips, torso, head, shoulder, elbow, uarm, farm;
        Vector3 point, at, elbowBase, uarmBase, farmBase; bool asked; float share, curStretch = 1;

        /// Avucun yeri. İki kemikli kolda ön kol ayrı uzar; tek parça kolda omuz ölçeği uzanır, iki kez ölçeklenmez.
        public Vector3 Palm => elbow.TransformPoint(new Vector3(0, -(uarm && farm ? Fore * curStretch : Fore), 0));
        /// Elin gittiği nokta.
        public Vector3 Point => point;

        /// a'nın sağ eli bu karede p'ye uzansın. Her karede söylenir.
        public static HandReach To(Agent a, Vector3 p)
        {
            if (!a.TryGetComponent(out HandReach h))
            {
                h = a.gameObject.AddComponent<HandReach>(); h.agent = a;
                h.hips = a.transform.Find("Rig/Hips"); h.torso = h.hips.Find("Torso"); h.head = h.torso.Find("Head"); h.shoulder = h.torso.Find("ShR"); h.elbow = h.shoulder.Find("ElR");
                h.uarm = h.shoulder.Find("uarm"); h.farm = h.elbow.Find("farm");
                h.uarmBase = h.uarm ? h.uarm.localScale : Vector3.one; h.farmBase = h.farm ? h.farm.localScale : Vector3.one;
                h.elbowBase = h.elbow.localPosition;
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
            if (share <= 0)
            {
                curStretch = 1; shoulder.localScale = Vector3.one; elbow.localPosition = elbowBase;
                if (uarm) uarm.localScale = uarmBase; if (farm) farm.localScale = farmBase;
                enabled = false; return;
            }
            float k = Mathf.SmoothStep(0, 1, share);

            var p = transform.InverseTransformPoint(at);
            var flat = new Vector2(p.x, p.z); float dist = flat.magnitude;
            float far = Mathf.InverseLerp(.24f, 1.12f, dist);
            float lean = Mathf.Lerp(6f, Lean, far);
            var shiftDir = new Vector3(p.x, 0, Mathf.Max(.05f, p.z));
            if (shiftDir.sqrMagnitude > 1e-6f) shiftDir.Normalize(); else shiftDir = Vector3.forward;
            hips.localPosition += shiftDir * ((agent.body.seated ? SeatShift : Shift) * far * k);
            if (!agent.Glancing) torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean, Mathf.Clamp(Mathf.Atan2(p.x, Mathf.Max(.08f, p.z)) * Mathf.Rad2Deg * .72f, -55f, 55f), 0), k);
            head.localRotation = Quaternion.Euler(-lean * .45f * k, 0, 0) * head.localRotation;

            // iki kemikli kol: dirsek dışa ve aşağı bakar
            float size = transform.lossyScale.y, a = Upper * size, b = Fore * size;
            var to = at - shoulder.position;
            float wantStretch = Mathf.Clamp(to.magnitude / ((a + b) * .98f), 1f, Stretch);
            curStretch = Mathf.Lerp(1f, wantStretch, k);
            if (uarm && farm)
            {
                shoulder.localScale = Vector3.one; elbow.localPosition = elbowBase * curStretch;
                uarm.localScale = new Vector3(uarmBase.x, uarmBase.y * curStretch, uarmBase.z);
                farm.localScale = new Vector3(farmBase.x, farmBase.y * curStretch, farmBase.z);
            }
            else
            {
                shoulder.localScale = Vector3.one * curStretch; elbow.localPosition = elbowBase;
            }
            a *= curStretch; b *= curStretch;
            if (to.sqrMagnitude <= 1e-6f) return;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + .01f, (a + b) * .995f);
            var way = to.normalized;
            var bend = Vector3.ProjectOnPlane(transform.right * .8f - transform.up * .6f, way);
            if (bend.sqrMagnitude <= 1e-6f) bend = Vector3.Cross(way, transform.forward);
            if (bend.sqrMagnitude <= 1e-6f) bend = Vector3.Cross(way, transform.up);
            if (bend.sqrMagnitude <= 1e-6f) bend = transform.right;
            bend.Normalize();
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var up = way * cos + bend * Mathf.Sqrt(1 - cos * cos);
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, Quaternion.FromToRotation(torso.rotation * Vector3.down, up) * torso.rotation, k);
            elbow.rotation = Quaternion.Slerp(elbow.rotation, Quaternion.FromToRotation(shoulder.rotation * Vector3.down, way * d - up * a) * shoulder.rotation, k);
        }
    }
}
