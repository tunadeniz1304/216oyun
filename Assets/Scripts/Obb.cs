using UnityEngine;

namespace Casino
{
    /// Döndürülmüş dikdörtgen (zemin düzleminde: x,z).
    public struct Obb
    {
        public Vector2 c, h, ax, ay;

        public static Obb Of(Vector2 pos, float yaw, Vector2 localC, Vector2 size)
        {
            float a = yaw * Mathf.Deg2Rad; var r = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
            return new Obb { c = pos + r * localC.x + f * localC.y, h = size / 2, ax = r, ay = f };
        }

        public Vector2 Extents => new(Mathf.Abs(ax.x) * h.x + Mathf.Abs(ay.x) * h.y, Mathf.Abs(ax.y) * h.x + Mathf.Abs(ay.y) * h.y);
        public bool Contains(Vector2 p, float pad = 0) { var d = p - c; return Mathf.Abs(Vector2.Dot(d, ax)) <= h.x + pad && Mathf.Abs(Vector2.Dot(d, ay)) <= h.y + pad; }

        public bool Overlaps(Obb o, float tol)
        {
            var d = o.c - c;
            bool Sep(Vector2 n, Obb a, Obb b)
            {
                float ra = Mathf.Abs(Vector2.Dot(a.ax, n)) * a.h.x + Mathf.Abs(Vector2.Dot(a.ay, n)) * a.h.y, rb = Mathf.Abs(Vector2.Dot(b.ax, n)) * b.h.x + Mathf.Abs(Vector2.Dot(b.ay, n)) * b.h.y;
                return Mathf.Abs(Vector2.Dot(d, n)) >= ra + rb - tol;
            }
            return !(Sep(ax, this, o) || Sep(ay, this, o) || Sep(o.ax, this, o) || Sep(o.ay, this, o));
        }
    }
}
