using UnityEngine;

namespace Casino
{
    /// Seçili/yerleştirilen eşyanın altındaki çerçeve ve ön yüz oku.
    public class Marker : MonoBehaviour
    {
        MeshRenderer fill, edge; Mesh edgeMesh, fillMesh; MaterialPropertyBlock mpb; Vector4 key;
        static readonly int Col = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            mpb = new MaterialPropertyBlock(); fillMesh = new Mesh(); edgeMesh = new Mesh();
            MeshRenderer Make(string n, Mesh m) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Overlay; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r; }
            fill = Make("Fill", fillMesh); edge = Make("Edge", edgeMesh); gameObject.SetActive(false);
        }

        public void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }

        public void Show(PlacedItem p, Color c, float fillAlpha)
        {
            gameObject.SetActive(true); bool wall = p.def.wall; var size = p.built.footS * p.data.scale; var cen = p.built.footC * p.data.scale; transform.position = p.transform.position + (wall ? p.transform.rotation * new Vector3(0, 0, -.012f) : Vector3.up * .022f); transform.rotation = p.transform.rotation;
            var k = new Vector4(size.x, size.y, cen.x + (wall ? 1000 : 0), cen.y); if (k != key) { key = k; Build(size, cen, wall); }
            c.a = fillAlpha; mpb.SetColor(Col, c); fill.SetPropertyBlock(mpb); c.a = .95f; mpb.SetColor(Col, c); edge.SetPropertyBlock(mpb);
        }

        void Build(Vector2 s, Vector2 c, bool wall)
        {
            Vector3 P(float x, float y) => wall ? new Vector3(x, y, 0) : new Vector3(c.x + x, 0, c.y + y); float a = s.x / 2 + .03f, b = s.y / 2 + .03f, t = .045f;
            fillMesh.Clear(); fillMesh.vertices = new[] { P(-a, -b), P(-a, b), P(a, b), P(a, -b) }; fillMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 }; fillMesh.RecalculateBounds();
            edgeMesh.Clear(); var v = new System.Collections.Generic.List<Vector3> { P(-a, -b), P(-a, b), P(a, b), P(a, -b), P(-a - t, -b - t), P(-a - t, b + t), P(a + t, b + t), P(a + t, -b - t) }; var i = new System.Collections.Generic.List<int>();
            for (int q = 0; q < 4; q++) { int n = (q + 1) % 4; i.AddRange(new[] { q, q + 4, n + 4, q, n + 4, n }); }
            if (!wall) { int o = v.Count; v.Add(P(-.14f, -b - .09f)); v.Add(P(.14f, -b - .09f)); v.Add(P(0, -b - .25f)); i.AddRange(new[] { o, o + 1, o + 2 }); }
            edgeMesh.SetVertices(v); edgeMesh.SetTriangles(i, 0); edgeMesh.RecalculateBounds();
        }
    }
}
