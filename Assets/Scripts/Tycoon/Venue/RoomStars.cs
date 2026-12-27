using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Kapı üstündeki yıldız tabelası (#684). Yıldız eşyayla ve bakımla sık değişir: oda baştan kurulmaz, yalnız bu tabela yenilenir.
    public class RoomStars : MonoBehaviour
    {
        /// Oda tabelalarının üst kenarının üstü (Shapes.RoomDoor).
        const float Height = 2.76f, Wait = .5f;

        public RoomKind Kind { get; private set; }
        /// Tabelada yazan; daha çizilmediyse 0.
        public int Shown { get; private set; }

        GameObject board;
        float next;

        public static void Build(Transform root, RoomZone z, RoomKind kind)
        {
            if (kind == RoomKind.SecretEntrance) return; // gizli girişin tabelası olmaz
            var g = new GameObject("Stars " + kind);
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(z.door, Height, HallPlan.Of(z).yMax + HallPlan.Wall / 2);
            var s = g.AddComponent<RoomStars>();
            s.Kind = kind;
            s.Look();
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Wait;
            Look();
        }

        public void Look()
        {
            int stars = Game.I == null ? 0 : Rooms.Stars(Kind);
            if (stars == Shown) return;
            Shown = stars;
            Clear();
            if (stars == 0) return;
            var k = new MeshKit();
            Shapes.RoomStarBoard(k, stars, Rooms.MaxStars, Kind);
            for (int e = -1; e <= 1; e += 2) k.Rod(new Vector3(e * .3f, -.2f, 0), new Vector3(e * .3f, -.13f, 0), .014f, Pal.Iron, 6);
            board = Mats.Spawn("Board", k, transform, default, false);
        }

        void Clear()
        {
            if (!board) return;
            var mesh = board.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) { Destroy(mesh); Destroy(board); }
            else { DestroyImmediate(mesh); DestroyImmediate(board); }
            board = null;
        }
        void OnDestroy() => Clear();
    }
}
