using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Tünelin yerdeki kapağı. Kaçanlar varken açık durur, son kişi inince kapanır (SecretExit).
    public class HatchView : MonoBehaviour
    {
        public static HatchView I { get; private set; }

        const float Wide = -104, Speed = 260;               // kapak: derece, derece/saniye
        const float Mouth = .5f, Sink = 2.4f, Deep = 1.6f;  // deliğin yarıçapı, inme hızı, gözden kaybolunan derinlik

        /// Deliğin ortası.
        public Vector2 At { get; private set; }
        /// Daha inmemiş olanlar.
        public int Left => runners.Count + sinking.Count;

        readonly List<Agent> runners = new(), sinking = new();
        Transform lid;
        float angle;

        public static void Build(Transform root, RoomZone z)
        {
            var a = RoomFixtures.Hatch(z);
            var g = new GameObject("Hatch");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(a.center.x, 0, a.center.y);
            var v = g.AddComponent<HatchView>();
            v.At = a.center;
            var hole = new MeshKit();
            Shapes.HatchHole(hole, a.width, a.height);
            Mats.Spawn("Hole", hole, g.transform, default, false);
            var lid = new MeshKit();
            Shapes.HatchLid(lid, a.width - .1f, a.height - .1f);
            v.lid = Mats.Spawn("Lid", lid, g.transform, new Vector3(a.width / 2 - .05f, .03f, 0)).transform;
            I = v;
        }

        void OnDestroy() { if (I == this) I = null; }

        /// İşini bırakıp tünele koşar.
        public void Call(Agent a, float hurry)
        {
            if (runners.Contains(a)) return;
            a.SendOut(); // masasından ya da bardan kaldırır
            a.TurnBack(); // ön kapıya yürüyen de döner
            a.wantsOut = false;
            a.hurry = hurry;
            a.brain = x => { if (!I) x.SendOut(); else if (!x.GoNear(I.At, Act.Idle, .3f)) x.Halt(Act.Idle, .3f); };
            if (a.StateName == "Leave") a.GoNear(At, Act.Idle, .3f); // kapıya yürüyordu, yolundan döner
            runners.Add(a);
        }

        void Update() => Step(Sim.Dt);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            for (int i = runners.Count - 1; i >= 0; i--)
            {
                var a = runners[i];
                if (a && !a.wantsOut)
                {
                    if ((a.Pos - At).sqrMagnitude > Mouth * Mouth) continue;
                    a.enabled = false; // bundan sonra yerini burası verir
                    sinking.Add(a);
                }
                runners.RemoveAt(i); // indi, silindi ya da kapanışta kapıya yollandı
            }
            for (int i = sinking.Count - 1; i >= 0; i--)
            {
                var a = sinking[i];
                if (a)
                {
                    var p = a.transform.position;
                    p = Vector3.MoveTowards(p, new Vector3(At.x, p.y, At.y), dt * 1.5f) + Vector3.down * (Sink * dt);
                    a.transform.position = p;
                    if (p.y > -Deep) continue;
                    Crowd.I.Gone(a);
                }
                sinking.RemoveAt(i);
            }

            float to = Left > 0 ? Wide : 0;
            if (Mathf.Approximately(angle, to)) return;
            angle = Mathf.MoveTowards(angle, to, Speed * dt);
            lid.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
