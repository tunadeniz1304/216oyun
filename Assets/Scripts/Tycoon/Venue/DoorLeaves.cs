using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Giriş kapısının iki kanadı (#560, yalnız House Edge). Biri geçerken ve gece açılırken açılır, arkasından kapanır.
    /// Yalnız görüntüdür: kimse kapıyı beklemez, yürüme ağı değişmez. RoomView her kuruluşta yeniden takar.
    public class DoorLeaves : MonoBehaviour
    {
        /// Tam açık, saniyede döndüğü derece, son geçenden sonra ve gece açılışında açık kalma süresi. Öneri.
        public const float Open = 82, Speed = 210, Hold = .8f, Welcome = 3.5f;
        /// Kapıya bu kadar yaklaşan için açılır: dışarıdan, içeriden (duvarın iç yüzünden metre) ve ortadan yana.
        const float Out = 1.7f, In = 1.1f, Side = .8f;

        static float angle; // salon yeniden kurulunca kapı sıçramaz
        readonly Transform[] leaves = new Transform[2];
        float hold;
        bool night;

        /// Kapalı kanatlar kaç kez açılmaya başladı. Sesi PeopleSounds çalar; açık duran kapıdan geçenler saymaz.
        public static int Openings { get; private set; }

        /// Kanatların şu anki açısı.
        public float Angle => angle;

        /// leaf: menteşesi başlangıçta duran, e yanındaki (-1, 1) kapalı kanadı çizer.
        public static void Hang(Transform door, Action<MeshKit, int> leaf)
        {
            var d = door.gameObject.AddComponent<DoorLeaves>();
            for (int i = 0; i < 2; i++)
            {
                int e = i * 2 - 1;
                var k = new MeshKit();
                leaf(k, e);
                d.leaves[i] = Mats.Spawn("DoorLeaf", k, door, new Vector3(e * (World.DoorWidth / 2 - .03f), 0, 0)).transform;
            }
            d.Turn();
        }

        void Turn() { for (int i = 0; i < 2; i++) leaves[i].localRotation = Quaternion.Euler(0, (i * 2 - 1) * angle, 0); }

        void Update() => Step(Sim.Dt);
        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            bool turning = RevolvingDoor.Here; // döner kapı varsa kanatlar sökülür (#1003)
            foreach (var leaf in leaves) if (leaf.gameObject.activeSelf == turning) leaf.gameObject.SetActive(!turning);
            bool now = Game.I != null && Game.I.Phase is Phase.Night;
            if (now && !night) hold = Welcome;
            night = now;
            if (Someone()) hold = Mathf.Max(hold, Hold);
            hold -= dt;
            float was = angle;
            angle = Mathf.MoveTowards(angle, hold > 0 ? Open : 0, Speed * dt);
            if (angle != was) Turn();
            if (was == 0 && angle > 0) Openings++;
        }

        /// Kapıdan geçen ya da geçmek üzere olan var mı? Dışarıda sırada bekleyen sayılmaz.
        static bool Someone()
        {
            if (!Crowd.I || !World.I) return false;
            float wall = HallPlan.DoorX(World.I.data);
            foreach (var a in Crowd.I.all)
            {
                if (!a || a.waitAt != null && !a.wantsOut) continue;
                var p = a.Pos2;
                if (p.x > wall - Out && p.x < wall + In && Mathf.Abs(p.y) < Side) return true;
            }
            return false;
        }
    }
}
