using UnityEngine;

namespace Casino.Tycoon
{
    /// Sağ elin masadaki fişe, karta, zara ya da topa uzanması (#557, yalnız House Edge). Nereye uzanacağını masa söyler (TableBets).
    /// Pozu PersonBody kurar, bu ondan sonra çalışıp gövdeyi eğer ve kolu noktaya götürür; söylenmeyince kol kendiliğinden eski pozuna döner.
    [DefaultExecutionOrder(60)]
    public class HandReach : MonoBehaviour
    {
        /// Ön kol ve avucun boyu, gövdenin ölçüsünde (PersonBody.Init). Üst kol hazır çizilmiş kişide eklemden okunur.
        const float Fore = .16f;
        /// En çok eğilme (derece), öne ve yana kayma, kolun esnemesi. Hazır çizilmiş kişide kol esnemez.
        const float Lean = 24f, SeatLean = 18f, Shift = .07f, SeatShift = .05f, SideShift = .12f, Stretch = 1.18f, Bow = 36f, BowShift = .15f;
        /// Elin işe gitme süresi, hedefe yumuşak varış süresi (saniye).
        const float Blend = .12f, Settle = .07f;
        /// Oturanın ve ayaktakinin, durduğu yerden masa üstünde yetişebildiği uzaklık. Krupiye .26 m geride durur: .60 - .26 = .34 m içeri.
        public const float Sitting = .62f, Standing = .60f;

        Agent agent; Transform hips, torso, head, shoulder, elbow, uarm, farm, leftShoulder, leftElbow; bool both;
        Vector3 point, at, elbowBase, uarmBase, farmBase, upperAxis, glide; bool asked, drawn, target; float share, curStretch = 1, upperLen = .155f; bool left, bow;

        /// Avucun yeri. İki kemikli kolda ön kol ayrı uzar; hazır çizilmiş kişide esneme yoktur.
        public Vector3 Palm => left ? leftElbow.TransformPoint(new Vector3(0, -Fore, 0)) : elbow.TransformPoint(new Vector3(0, -(uarm && farm ? Fore * curStretch : Fore), 0));
        /// Elin gittiği nokta.
        public Vector3 Point => point;
        /// El bu an gerçekten bir hedefe uzanıyor mu (ağırlık > 0 ve hedef var)?
        public bool Reaching => enabled && target && share > 0f;

        /// a'nın sağ eli bu karede p'ye uzansın. Her karede söylenir. both: sol el de hemen altından tutar. left: sağ yerine sol el uzanır. bow: uzaktaki kola yetişmek için oturduğu yerden masaya iyice eğilir (#1172).
        public static HandReach To(Agent a, Vector3 p, bool both = false, bool left = false, bool bow = false)
        {
            if (!a.TryGetComponent(out HandReach h))
            {
                h = a.gameObject.AddComponent<HandReach>(); h.agent = a;
                h.hips = a.transform.Find("Rig/Hips"); h.torso = h.hips.Find("Torso"); h.head = h.torso.Find("Head"); h.shoulder = h.torso.Find("ShR"); h.elbow = h.shoulder.Find("ElR");
                h.leftShoulder = h.torso.Find("ShL"); h.leftElbow = h.leftShoulder.Find("ElL");
                h.uarm = h.shoulder.Find("uarm"); h.farm = h.elbow.Find("farm");
                h.drawn = !h.uarm && !h.farm; // hazır çizilmiş kişide parça kollar yok, tek ağ
                h.uarmBase = h.uarm ? h.uarm.localScale : Vector3.one; h.farmBase = h.farm ? h.farm.localScale : Vector3.one;
                h.elbowBase = h.elbow.localPosition; h.upperLen = Mathf.Max(.001f, h.elbowBase.magnitude);
                h.upperAxis = h.elbowBase.sqrMagnitude > 1e-8f ? h.elbowBase / h.upperLen : Vector3.down;
            }
            if (h.share <= 0) { h.at = p; h.glide = Vector3.zero; }
            (h.point, h.asked, h.target, h.enabled, h.both) = (p, true, true, true, both); (h.left, h.bow) = (left, bow);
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
            at = Vector3.SmoothDamp(at, point, ref glide, Settle, Mathf.Infinity, dt);
            if (share <= 0)
            {
                curStretch = 1; shoulder.localScale = Vector3.one; elbow.localPosition = elbowBase; glide = Vector3.zero;
                if (uarm) uarm.localScale = uarmBase; if (farm) farm.localScale = farmBase;
                target = false; enabled = false; return;
            }
            float k = Mathf.SmoothStep(0, 1, share);

            var p = transform.InverseTransformPoint(at);
            var flat = new Vector2(p.x, p.z); float dist = flat.magnitude;
            bool seated = agent.body.seated;
            float far = Mathf.InverseLerp(.18f, .45f, dist);
            float most = bow ? Bow : seated ? SeatLean : Lean, lean = Mathf.Lerp(6f, most, far);
            var shiftDir = new Vector3(p.x, 0, Mathf.Max(.05f, p.z));
            if (shiftDir.sqrMagnitude > 1e-6f) shiftDir.Normalize(); else shiftDir = Vector3.forward;
            var shift = new Vector3(shiftDir.x * SideShift, 0, shiftDir.z * (bow ? BowShift : seated ? SeatShift : Shift)) * (far * k);
            hips.localPosition += shift;
            if (!agent.Glancing)
            {
                torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(lean, Mathf.Clamp(Mathf.Atan2(p.x, Mathf.Max(.08f, p.z)) * Mathf.Rad2Deg * .72f, -55f, 55f), 0), k);
                var e = torso.localEulerAngles; float x = Mathf.DeltaAngle(0, e.x), cap = most;
                if (Mathf.Abs(x) > cap) torso.localRotation = Quaternion.Euler(Mathf.Clamp(x, -cap, cap), e.y, e.z);
            }
            head.localRotation = Quaternion.Euler(-lean * .45f * k, 0, 0) * head.localRotation;

            // hazır çizilmiş kişide kol kendi eklem boyuyla uzanır, esnemez; parçalı kolda en çok Stretch kadar
            float size = transform.lossyScale.y, a = upperLen * size, b = Fore * size;
            var to = at - shoulder.position;
            if (left) { Bend(leftShoulder, leftElbow, at - leftShoulder.position, a, b, -1, k); return; }
            if (!drawn)
            {
                float wantStretch = Mathf.Clamp(to.magnitude / ((a + b) * .98f), 1f, Stretch);
                curStretch = Mathf.Lerp(1f, wantStretch, k);
                shoulder.localScale = Vector3.one; elbow.localPosition = elbowBase * curStretch;
                if (uarm) uarm.localScale = new Vector3(uarmBase.x, uarmBase.y * curStretch, uarmBase.z);
                if (farm) farm.localScale = new Vector3(farmBase.x, farmBase.y * curStretch, farmBase.z);
            }
            else
            {
                curStretch = 1f; shoulder.localScale = Vector3.one; elbow.localPosition = elbowBase;
            }
            if (both) Bend(leftShoulder, leftElbow, at - transform.up * (.06f * size) - leftShoulder.position, a, b, -1, k);
            a *= curStretch; b *= curStretch;
            Bend(shoulder, elbow, to, a, b, 1, k);
        }

        /// Omuzdan `to` kadar uzaktaki noktaya iki kemikli kol. side: sağ kol 1, sol kol -1, dirsek o yana açılır.
        void Bend(Transform shoulder, Transform elbow, Vector3 to, float a, float b, float side, float k)
        {
            if (to.sqrMagnitude <= 1e-6f) return;
            var right = transform.right * side;
            float d = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + .01f, (a + b) * .995f);
            var way = to.normalized;
            var bend = Vector3.ProjectOnPlane(drawn ? right * .9f + transform.up * .35f : right * .8f - transform.up * .6f, way);
            if (bend.sqrMagnitude <= 1e-6f) bend = Vector3.Cross(way, transform.forward);
            if (bend.sqrMagnitude <= 1e-6f) bend = Vector3.Cross(way, transform.up);
            if (bend.sqrMagnitude <= 1e-6f) bend = right;
            bend.Normalize();
            float cos = Mathf.Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1); var up = way * cos + bend * Mathf.Sqrt(1 - cos * cos);
            var upper = shoulder.rotation * upperAxis;
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation, Quaternion.FromToRotation(upper, up) * shoulder.rotation, k);
            var fore = way * d - up * a;
            elbow.rotation = Quaternion.Slerp(elbow.rotation, Quaternion.FromToRotation(elbow.rotation * Vector3.down, fore) * elbow.rotation, k);
        }
    }
}
