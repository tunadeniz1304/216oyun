using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Tünelin yerdeki kapağı. Baskında açılır, kaçanlar inince kapanır (SecretExit).
    public class HatchView : MonoBehaviour
    {
        public static HatchView I { get; private set; }

        const float Wide = -104, Speed = 260; // derece, derece/saniye

        /// Deliğin ortası.
        public Vector2 At { get; private set; }
        public bool Open;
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

        void Update()
        {
            float to = Open ? Wide : 0;
            if (Mathf.Approximately(angle, to)) return;
            angle = Mathf.MoveTowards(angle, to, Speed * Time.deltaTime);
            lid.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
