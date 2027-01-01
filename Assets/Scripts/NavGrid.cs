using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Izgara üstünde A* yol bulma. Eşyalar değiştikçe yeniden kurulur.
    public class NavGrid
    {
        public const float Cell = .2f;
        const float Radius = .13f;
        int nx, nz; float ox, oz;
        bool[] blocked; int[] region; float[] g; int[] from; int[] stamp; bool[] closed; int run;
        readonly List<(float f, int i)> heap = new(); readonly List<(Vector2 p, Rect home)> pins = new(); readonly List<Rect> shut = new(); readonly List<Vector2> raw = new();

        public void Rebuild(RoomData room, IEnumerable<Obb> blocks) => Rebuild(new Rect(-room.w / 2, -room.d / 2, room.w, room.d), blocks);
        /// area: binanın içi. Odalı salonda ortası sıfır değildir.
        /// quiet: yürünebilen ama rastgele gezilmeyen yerler (VIP oda, kasa odası).
        public void Rebuild(Rect area, IEnumerable<Obb> blocks, IEnumerable<Rect> quiet = null)
        {
            shut.Clear(); if (quiet != null) shut.AddRange(quiet); pins.Clear(); nx = Mathf.CeilToInt(area.width / Cell); nz = Mathf.CeilToInt(area.height / Cell); ox = area.xMin; oz = area.yMin; int n = nx * nz;
            if (blocked == null || blocked.Length != n) { blocked = new bool[n]; region = new int[n]; g = new float[n]; from = new int[n]; stamp = new int[n]; closed = new bool[n]; run = 0; }
            for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++) blocked[z * nx + x] = x == 0 || z == 0 || x == nx - 1 || z == nz - 1;
            foreach (var b in blocks)
            {
                var e = b.Extents + Vector2.one * Radius; int x0 = Mathf.Max(0, CX(b.c.x - e.x)), x1 = Mathf.Min(nx - 1, CX(b.c.x + e.x)), z0 = Mathf.Max(0, CZ(b.c.y - e.y)), z1 = Mathf.Min(nz - 1, CZ(b.c.y + e.y));
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (b.Contains(Pos(x, z), Radius)) blocked[z * nx + x] = true;
            }
            System.Array.Clear(region, 0, n); int r = 0; var q = new Queue<int>();
            for (int i = 0; i < n; i++)
            {
                if (blocked[i] || region[i] != 0) continue;
                r++; region[i] = r; q.Enqueue(i);
                while (q.Count > 0) { int c = q.Dequeue(), x = c % nx, z = c / nx; Try(x + 1, z); Try(x - 1, z); Try(x, z + 1); Try(x, z - 1); }
                void Try(int x, int z) { if (x < 0 || z < 0 || x >= nx || z >= nz) return; int k = z * nx + x; if (blocked[k] || region[k] != 0) return; region[k] = r; q.Enqueue(k); }
            }
        }

        int CX(float x) => Mathf.FloorToInt((x - ox) / Cell); int CZ(float z) => Mathf.FloorToInt((z - oz) / Cell);
        Vector2 Pos(int x, int z) => new(ox + (x + .5f) * Cell, oz + (z + .5f) * Cell);
        bool Free(int x, int z) => x >= 0 && z >= 0 && x < nx && z < nz && !blocked[z * nx + x];
        public bool IsFree(Vector2 p) => Free(CX(p.x), CZ(p.y));
        public int Region(Vector2 p) => Free(CX(p.x), CZ(p.y)) ? region[CZ(p.y) * nx + CX(p.x)] : 0;

        /// p'den aranan boş nokta yalnız home içinden seçilir. Duvar dibindeki koltuğa arkadaki odadan, duvarın üstünden geçilmesin.
        public void Pin(Vector2 p, Rect home) => pins.Add((p, home));

        /// p'ye en yakın boş nokta. wantRegion > 0 ise yalnızca o bölgede arar.
        public bool Nearest(Vector2 p, float maxDist, out Vector2 res, int wantRegion = 0)
        {
            int cx = CX(p.x), cz = CZ(p.y), R = Mathf.CeilToInt(maxDist / Cell); float best = float.MaxValue; res = p; Rect? home = null;
            if (pins.Count > 0) foreach (var pin in pins) if ((pin.p - p).sqrMagnitude < 1e-4f) { home = pin.home; break; }
            for (int r = 0; r <= R; r++)
            {
                if (best < float.MaxValue && r * Cell > Mathf.Sqrt(best) + Cell) break;
                for (int z = cz - r; z <= cz + r; z++) for (int x = cx - r; x <= cx + r; x++)
                {
                    if (Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz)) != r || !Free(x, z) || (wantRegion > 0 && region[z * nx + x] != wantRegion)) continue;
                    var q = Pos(x, z); if (home is { } only && !only.Contains(q)) continue; float d = (q - p).sqrMagnitude; if (d < best) { best = d; res = q; }
                }
            }
            return best <= maxDist * maxDist;
        }

        bool Shut(Vector2 p) { foreach (var r in shut) if (r.Contains(p)) return true; return false; }
        public bool RandomFree(int wantRegion, out Vector2 p)
        {
            for (int t = 0; t < 60; t++) { int x = Random.Range(2, nx - 2), z = Random.Range(2, nz - 2); if (Free(x, z) && (wantRegion == 0 || region[z * nx + x] == wantRegion)) { p = Pos(x, z); if (!Shut(p)) return true; } }
            p = default; return false;
        }

        public bool LineFree(Vector2 a, Vector2 b)
        {
            float d = (b - a).magnitude; int n = Mathf.CeilToInt(d / (Cell * .4f)); for (int i = 0; i <= n; i++) if (!IsFree(Vector2.Lerp(a, b, n == 0 ? 0 : i / (float)n))) return false; return true;
        }

        void Push(float f, int i) { heap.Add((f, i)); int c = heap.Count - 1; while (c > 0) { int p = (c - 1) / 2; if (heap[p].f <= heap[c].f) break; (heap[p], heap[c]) = (heap[c], heap[p]); c = p; } }
        int Pop() { int r = heap[0].i; int l = heap.Count - 1; heap[0] = heap[l]; heap.RemoveAt(l); int p = 0; while (true) { int a = p * 2 + 1, b = a + 1, m = p; if (a < l && heap[a].f < heap[m].f) m = a; if (b < l && heap[b].f < heap[m].f) m = b; if (m == p) break; (heap[p], heap[m]) = (heap[m], heap[p]); p = m; } return r; }

        public bool FindPath(Vector2 a, Vector2 b, List<Vector2> path)
        {
            path.Clear();
            if (!Nearest(a, 3, out var sa) || !Nearest(b, 1.5f, out var sb, Region(sa))) return false;
            int s = CZ(sa.y) * nx + CX(sa.x), t = CZ(sb.y) * nx + CX(sb.x); if (region[s] != region[t]) return false;
            run++; heap.Clear(); g[s] = 0; from[s] = -1; stamp[s] = run; closed[s] = false; int tx = t % nx, tz = t / nx; Push(0, s); bool ok = false;
            while (heap.Count > 0)
            {
                int c = Pop(); if (closed[c]) continue; closed[c] = true; if (c == t) { ok = true; break; } int x = c % nx, z = c / nx;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx | dz) == 0 || !Free(x + dx, z + dz)) continue; if (dx != 0 && dz != 0 && (!Free(x + dx, z) || !Free(x, z + dz))) continue;
                    int k = (z + dz) * nx + x + dx; float ng = g[c] + (dx != 0 && dz != 0 ? 1.4142f : 1); if (stamp[k] == run && (closed[k] || ng >= g[k])) continue;
                    stamp[k] = run; closed[k] = false; g[k] = ng; from[k] = c; float hx = Mathf.Abs(x + dx - tx), hz = Mathf.Abs(z + dz - tz); Push(ng + Mathf.Max(hx, hz) + .4142f * Mathf.Min(hx, hz), k);
                }
            }
            if (!ok) return false;
            raw.Clear(); for (int c = t; c != -1; c = from[c]) raw.Add(Pos(c % nx, c / nx)); raw.Reverse();
            int i = 0; path.Add(raw[0]); while (i < raw.Count - 1) { int j = Mathf.Min(raw.Count - 1, i + 40); while (j > i + 1 && !LineFree(raw[i], raw[j])) j--; path.Add(raw[j]); i = j; }
            return true;
        }
    }
}
