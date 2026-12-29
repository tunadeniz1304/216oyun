using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kapıdan atılan hileci (#1210): havada kısa bir kavis çizer, kaldırıma kapaklanır, yuvarlanır, kalkıp üstünü silkeler ve topallayarak kaçar.
    /// Hesaptan ve kalabalıktan çıkmıştır, gece onu beklemez. Gece ondan önce biterse ortadan kalkar: kimse yerde ya da havada kalmaz.
    public class ThrownGuest : MonoBehaviour
    {
        /// Saniye. Kapıdaki gerilmeyle (Agent.Wind) birlikte 3 saniyeyi geçmez.
        public const float AirFor = .5f, TripFor = .34f, RollFor = .46f, LieFor = .28f, RiseFor = PersonBody.RiseFor, DustFor = .8f;
        /// Kaldırımda bu kadar yuvarlanır, metre.
        public const float RollLong = .75f;
        /// Uçuşun tepesi (düz çizginin üstünde) ve yatan gövdenin orta yüksekliği, metre.
        const float High = .36f, Low = .125f;
        /// Düşünce bu kadar yakındakiler dönüp bakar.
        const float Heard = 5;

        PersonBody body;
        Throw kind;
        Vector2 from, to, end;
        float side, t, size, outYaw, stand;
        bool landed;
        /// Şapkası varsa geride kalır, ardından kapıdan o da uçar; kalkınca takar.
        Transform hat;
        Vector3 hatFrom, hatTo;
        const float HatLate = .4f, HatFor = .62f, HatOn = .3f;
        static ThrownGuest last;
        /// Yan tarafta (z) düşen ya da silkelenen biri var mı? Öbür yandan gelen, o yere iner inmez yürür.
        internal static bool InTheWay(float z) => last && (last.Down || last.side * z > 0);

        /// Yerde ya da havada mı? Kalkıp silkelenirken artık değil.
        public bool Down => t < Fall + Roll + LieFor;
        public Throw Kind => kind;
        float Fall => kind == Throw.Trip ? TripFor : AirFor;
        float Roll => kind == Throw.Trip ? 0 : RollFor;
        /// Kapıdan çıktıktan ayağa kalkana kadar geçen süre.
        public static float Whole(Throw k) => k == Throw.Trip ? TripFor + LieFor + RiseFor + DustFor : AirFor + RollFor + LieFor + RiseFor + DustFor;

        internal void Go(Agent a, Transform parent)
        {
            (body, kind, from) = (a.body, a.thrown, a.Pos);
            size = transform.localScale.x;
            stand = body.HipNow * size;
            to = kind == Throw.Trip ? from + Vector2.left * .4f : a.thrownTo;
            side = to.y < 0 ? -1 : 1;
            end = kind == Throw.Trip ? to : to + new Vector2(0, side * RollLong);
            var way = to - from;
            outYaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            transform.SetParent(parent, true);
            (body.act, body.walkSpeed, body.seated) = (Act.Idle, 0, false);
            Free(GetComponent<Collider>());
            Free(a);
            if (kind != Throw.Trip && (hat = body.TakeHat()))
            {
                hat.SetParent(parent, true);
                hatFrom = new Vector3(from.x + .1f, .95f, from.y);
                hatTo = new Vector3(end.x - .3f, 0, end.y + side * .34f);
                hat.gameObject.SetActive(false);
            }
            last = this;
            Pose(0);
        }

        static void Free(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void Update() => Step(Sim.Dt);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            if (Game.I is not { Phase: Phase.Night or Phase.Closing }) { Free(gameObject); return; }
            t += dt;
            if (!landed && t >= Fall) Land();
            FlyHat();
            if (t >= Whole(kind)) { Leave(); return; }
            Pose(dt);
        }

        void Land()
        {
            landed = true;
            var at = new Vector3(to.x, .1f, to.y);
            Sfx.Now("thud", at, .95f);
            if (Crowd.I) foreach (var a in Crowd.I.all) if (a && !a.Unborn && !a.Escorting && (a.transform.position - at).sqrMagnitude < Heard * Heard) a.Glance(at, Random.Range(0, .25f), 1.5f);
        }

        void FlyHat()
        {
            if (!hat || t < HatLate) return;
            hat.gameObject.SetActive(true);
            float u = Mathf.Clamp01((t - HatLate) / HatFor), sit = body.HatDrop * size, on = (t - Whole(kind) + HatOn + .12f) / HatOn;
            var p = Vector3.Lerp(hatFrom, hatTo, u);
            p.y = Mathf.Lerp(hatFrom.y, -sit + .01f, u * u) + .3f * 4 * u * (1 - u);
            var turn = Quaternion.Euler(18 * Mathf.Sin(u * Mathf.PI), 900 * u * (2 - u), 0);
            if (on > 0)
            {
                // yerden alıp başına koyar
                float k = Mathf.SmoothStep(0, 1, on);
                p = Vector3.Lerp(p, body.HeadAt.position, k) + Vector3.up * (.16f * 4 * k * (1 - k));
                turn = Quaternion.Slerp(turn, body.HeadAt.rotation, k);
                if (on >= 1) { DropHat(); return; }
            }
            hat.SetPositionAndRotation(p, turn);
        }
        void DropHat()
        {
            if (!hat) return;
            Free(hat.gameObject);
            hat = null;
            if (body) body.PutHat();
        }
        void OnDestroy() { if (hat) Free(hat.gameObject); }

        void Leave()
        {
            DropHat();
            transform.SetPositionAndRotation(new Vector3(end.x, 0, end.y), Quaternion.Euler(0, transform.eulerAngles.y, 0));
            Surroundings.LimpAway(body, end, side);
            Free(this);
        }

        /// Bedeni kalçasından tutup döndürür: p yerdeki izdüşümü, high kalçanın yüksekliği.
        void Place(Vector2 p, float high, Quaternion turn)
        {
            transform.rotation = turn;
            transform.position = new Vector3(p.x, high, p.y) - turn * Vector3.up * (body.HipNow * size);
        }

        void Pose(float dt)
        {
            float low = Low * size, u = t / Fall, sideYaw = side > 0 ? 0 : 180;
            if (u < 1)
            {
                float arc = 4 * u * (1 - u);
                if (kind == Throw.Fling)
                {
                    body.Toss(PersonBody.TossPose.Air);
                    Place(Vector2.Lerp(from, to, u), Mathf.Lerp(stand + .1f, low, u) + High * arc, Quaternion.Euler(0, outYaw, 0) * Quaternion.Euler(Mathf.Lerp(16, 97, Mathf.SmoothStep(0, 1, u * 1.2f)), 0, 0) * Quaternion.Euler(0, 16 * Mathf.Sin(u * 7), 0));
                }
                else if (kind == Throw.Kick)
                {
                    body.Toss(PersonBody.TossPose.Pedal);
                    Place(Vector2.Lerp(from, to, u), Mathf.Lerp(stand + .1f, low, u * u) + High * .8f * arc, Quaternion.Euler(0, Mathf.LerpAngle(outYaw, sideYaw, u * .85f), 0) * Quaternion.Euler(Mathf.Lerp(-20, 92, Mathf.SmoothStep(0, 1, (u - .3f) / .7f)), 0, 0));
                }
                else
                {
                    // ayağı takılır: olduğu yerden öne devrilir
                    body.Toss(PersonBody.TossPose.Air);
                    Place(Vector2.Lerp(from, to, u), Mathf.Lerp(stand, low, u * u), Quaternion.Euler(0, outYaw, 0) * Quaternion.Euler(Mathf.Lerp(8, 92, u * u), 0, 0));
                }
                return;
            }

            float v = (t - Fall) / Mathf.Max(.001f, Roll);
            if (v < 1)
            {
                float e = 1 - (1 - v) * (1 - v), hop = .07f * size * Mathf.Abs(Mathf.Sin(v * 2 * Mathf.PI)) * (1 - v);
                var p = Vector2.Lerp(to, end, e);
                if (kind == Throw.Fling)
                {
                    // varil gibi kendi boyunun çevresinde döner
                    body.Toss(PersonBody.TossPose.Flat);
                    var along = Quaternion.Euler(0, outYaw, 0) * Vector3.forward;
                    float turn = 360 * e * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, new Vector3(0, 0, side)), along));
                    Place(p, low + hop, Quaternion.Euler(0, outYaw, 0) * Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, turn, 0));
                }
                else
                {
                    body.Toss(v < .72f ? PersonBody.TossPose.Tumble : PersonBody.TossPose.Flat);
                    Place(p, low + .1f * size * Mathf.Sin(v * Mathf.PI) + hop, Quaternion.Euler(0, sideYaw, 0) * Quaternion.Euler(92 + 358 * e, 0, 0));
                }
                return;
            }

            float yaw = kind == Throw.Kick ? sideYaw : outYaw, left = t - Fall - Roll;
            if (left < LieFor)
            {
                body.Toss(PersonBody.TossPose.Flat);
                Place(end, low, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0));
                return;
            }
            left -= LieFor;
            if (left < RiseFor)
            {
                body.Toss(PersonBody.TossPose.Rise);
                float k = Mathf.SmoothStep(0, 1, left / RiseFor);
                Place(end, Mathf.Lerp(low, body.HipNow * size, k), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90 * (1 - k), 0, 0));
                return;
            }
            // yüzü biraz kapıya döner: atıldığı yere bakar
            body.Toss(PersonBody.TossPose.Dust);
            float now = Mathf.LerpAngle(transform.eulerAngles.y, side > 0 ? 40 : 140, 1 - Mathf.Exp(-7 * dt));
            transform.SetPositionAndRotation(new Vector3(end.x, 0, end.y), Quaternion.Euler(0, now, 0));
        }
    }
}
