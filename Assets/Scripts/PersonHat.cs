using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino
{
    /// Hazır çizilmiş kişinin şapkası (#1210). Modelde gövdeyle tek ağdır ama kendi içinde kapalı, ayrı bir parçadır; altında saç ya da kafa da vardır.
    /// Parçayı bulur, ayrı bir ağ yapar ve şapkasız gövdeyi verir. İlk istendiğinde bir kez kurulur.
    static class PersonHat
    {
        /// Şapka: başın üstünü örten, alından aşağı inmeyen, kafadan geniş parça (başın eklemine göre, metre).
        const float Brow = .08f, Wide = .23f, Crown = .06f;
        const int Head = 2;

        class Found { public Mesh hat; public HashSet<Vector3Int> points; public readonly Dictionary<Mesh, Mesh> bare = new(); }
        static readonly Dictionary<PersonFigure, Found> known = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => known.Clear();

        static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 4000);

        /// Şapkanın ağı, başın eklemine göre. Şapkası yoksa null.
        public static Mesh Of(PersonFigure f) => Find(f).hat;

        /// Aynı yüz ve eller, şapkasız.
        public static Mesh Without(PersonFigure f, Mesh face)
        {
            var found = Find(f);
            if (!found.hat) return face;
            if (found.bare.TryGetValue(face, out var bare) && bare) return bare;
            var at = face.vertices;
            var hold = face.boneWeights;
            var tri = face.triangles;
            var left = new List<int>(tri.Length);
            for (int i = 0; i < tri.Length; i += 3)
            {
                if (hold[tri[i]].boneIndex0 == Head && found.points.Contains(Key(at[tri[i]])) && found.points.Contains(Key(at[tri[i + 1]])) && found.points.Contains(Key(at[tri[i + 2]]))) continue;
                left.Add(tri[i]); left.Add(tri[i + 1]); left.Add(tri[i + 2]);
            }
            bare = Object.Instantiate(face);
            bare.name = face.name + " bare";
            bare.SetTriangles(left, 0);
            return found.bare[face] = bare;
        }

        static Found Find(PersonFigure f)
        {
            if (known.TryGetValue(f, out var found)) return found;
            known[f] = found = new Found();
            var face = f.Face(MoodFace.Neutral);
            var at = face.vertices;
            var hold = face.boneWeights;
            var tri = face.triangles;

            // başa bağlı üçgenleri birbirine değen parçalara ayırır
            var id = new Dictionary<Vector3Int, int>();
            var point = new int[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                var k = Key(at[i]);
                if (!id.TryGetValue(k, out int n)) id[k] = n = id.Count;
                point[i] = n;
            }
            var root = Enumerable.Range(0, id.Count).ToArray();
            int Root(int a) { while (root[a] != a) a = root[a] = root[root[a]]; return a; }
            for (int i = 0; i < tri.Length; i += 3)
            {
                if (hold[tri[i]].boneIndex0 != Head) continue;
                root[Root(point[tri[i]])] = Root(point[tri[i + 1]]);
                root[Root(point[tri[i + 1]])] = Root(point[tri[i + 2]]);
            }
            float top = float.MinValue;
            var parts = new Dictionary<int, Bounds>();
            for (int i = 0; i < tri.Length; i++)
            {
                if (hold[tri[i - i % 3]].boneIndex0 != Head) continue;
                var p = at[tri[i]];
                int r = Root(point[tri[i]]);
                if (!parts.TryGetValue(r, out var b)) b = new Bounds(p, Vector3.zero);
                b.Encapsulate(p);
                parts[r] = b;
                top = Mathf.Max(top, p.y);
            }
            float brow = f.joints[Head].y + Brow;
            int hat = -1;
            foreach (var (r, b) in parts) if (b.min.y > brow && b.size.x > Wide && b.max.y > top - Crown) hat = r;
            if (hat < 0) return found;

            var v = new List<Vector3>();
            var n2 = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            var own = new Dictionary<int, int>();
            var normal = face.normals;
            var colour = face.uv;
            found.points = new HashSet<Vector3Int>();
            for (int i = 0; i < tri.Length; i++)
            {
                if (hold[tri[i - i % 3]].boneIndex0 != Head || Root(point[tri[i]]) != hat) continue;
                if (!own.TryGetValue(tri[i], out int to))
                {
                    own[tri[i]] = to = v.Count;
                    v.Add(at[tri[i]] - f.joints[Head]);
                    n2.Add(normal[tri[i]]);
                    uv.Add(colour[tri[i]]);
                    found.points.Add(Key(at[tri[i]]));
                }
                faces.Add(to);
            }
            found.hat = new Mesh { name = "Hat" };
            found.hat.SetVertices(v);
            found.hat.SetNormals(n2);
            found.hat.SetUVs(0, uv);
            found.hat.SetTriangles(faces, 0);
            return found;
        }
    }

    public partial class PersonBody
    {
        bool hatOff;
        /// Şapkası çıkmışsa şapkasız ağ.
        Mesh Worn(Mesh face) => hatOff ? PersonHat.Without(figure, face) : face;

        /// Şapkası başından çıkar, sahnede ayrı durur. Şapkası yoksa null.
        internal Transform TakeHat()
        {
            if (!Drawn || hatOff || !PersonHat.Of(figure)) return null;
            var g = new GameObject("Hat");
            g.transform.SetPositionAndRotation(head.position, head.rotation);
            g.transform.localScale = head.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh = PersonHat.Of(figure);
            g.AddComponent<MeshRenderer>().sharedMaterial = drawnSkin.sharedMaterial;
            hatOff = true;
            drawnSkin.sharedMesh = Worn(figure.Face(shownFace, shownL, shownR));
            return g.transform;
        }

        /// Başın eklemi: şapka buraya oturur.
        internal Transform HeadAt => head;

        /// Şapkanın alt kenarı başın ekleminden ne kadar yukarıda, bedenin kendi ölçüsünde.
        internal float HatDrop => PersonHat.Of(figure) is { } m ? m.bounds.min.y : 0;

        internal void PutHat()
        {
            if (!hatOff) return;
            hatOff = false;
            drawnSkin.sharedMesh = figure.Face(shownFace, shownL, shownR);
        }
    }
}
