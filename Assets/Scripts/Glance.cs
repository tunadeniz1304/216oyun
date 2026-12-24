using UnityEngine;

namespace Casino
{
    /// İnsanın kısa süre bir noktaya bakması (#509): baş döner, gövde biraz eşlik eder. Ayaktaki ayrıca olduğu yerde o yana döner.
    /// Pozu PersonBody kurar, bu ondan sonra çalışıp üstüne ekler; süre bitince poz kendiliğinden eskisine döner.
    [DefaultExecutionOrder(50)]
    public class Glance : MonoBehaviour
    {
        /// Oturduğu yerden en çok bu kadar (derece) döner; dönüşün gövdeye düşen payı; başın dönme süresi.
        public const float Most = 95, Trunk = .3f, Turn = .28f;

        Agent agent; Transform torso, head; Vector3 point; float wait, left, share, yaw;

        /// Bakıyor ya da birazdan bakacak.
        public bool On => wait > 0 || left > 0 || share > 0;
        /// Başın o an baktığı yön, gövdenin önünden derece. Bakmıyorsa 0.
        public float Yaw => yaw * share;

        /// a, wait saniye sonra sec saniye boyunca p'ye bakar.
        public static Glance At(Agent a, Vector3 p, float wait, float sec)
        {
            if (!a.TryGetComponent(out Glance g))
            {
                g = a.gameObject.AddComponent<Glance>(); g.agent = a;
                g.torso = a.transform.Find("Rig/Hips/Torso"); g.head = g.torso.Find("Head");
            }
            (g.point, g.wait, g.left, g.enabled) = (p, wait, sec, true);
            return g;
        }

        void LateUpdate() => Step(Sim.Dt);

        /// Zaman duruyorsa PersonBody pozu yeniden kurmaz: son kare olduğu gibi kalır.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            if (wait > 0) { wait -= dt; if (wait > 0) return; agent.TurnTo(point); }
            left -= dt;
            share = Mathf.MoveTowards(share, left > 0 ? 1 : 0, dt / Turn);
            if (share <= 0) { enabled = false; return; }
            var d = point - transform.position;
            float want = Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), -Most, Most);
            yaw = share >= 1 ? Mathf.MoveTowards(yaw, want, dt * 360) : want; // nokta arkaya geçerse baş öbür yana sıçramasın
            float k = Mathf.SmoothStep(0, 1, share);
            torso.localRotation *= Quaternion.Euler(0, yaw * Trunk * k, 0);
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(3, yaw * (1 - Trunk), 0), k);
        }
    }
}
