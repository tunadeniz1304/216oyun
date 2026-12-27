using System.Collections.Generic;
using UnityEngine;
using static Casino.Tycoon.PotNumbers;

namespace Casino.Tycoon
{
    public class PotSign : MonoBehaviour
    {
        GameObject board;
        Mesh mesh;
        LayoutData hall;
        int version, walls, amount;
        bool tonight;
        readonly List<(float a, float b)> gaps = new();

        void LateUpdate()
        {
            var w = World.I;
            var pot = Game.I?.Find<BigPot>();
            if (!w || !w.room || pot == null || pot.G.Venue?.hall != w.data)
            {
                Clear();
                hall = null;
                return;
            }

            int mask = 0;
            for (int i = 0; i < 4; i++) if (w.WallHigh(i)) mask |= 1 << i;
            bool changed = hall != w.data || version != w.NavVersion || walls != mask;
            if (!changed && amount == pot.Data.amount && tonight == pot.Data.tonight) return;
            hall = w.data;
            version = w.NavVersion;
            walls = mask;
            bool redraw = !board || amount != pot.Data.amount || tonight != pot.Data.tonight;
            amount = pot.Data.amount;
            tonight = pot.Data.tonight;
            if (!Place(w, out var pos, out var rot)) { Clear(); return; }
            if (redraw)
            {
                Clear();
                mesh = MakeBoard().ToMesh("Jackpot", out var subs);
                board = Mats.Spawn("Jackpot", mesh, subs, w.transform, shadows: false);
            }
            board.transform.SetPositionAndRotation(pos, rot);
        }

        void OnDisable() { Clear(); hall = null; }

        void Clear()
        {
            if (mesh) Destroy(mesh);
            if (board) Destroy(board);
            mesh = null;
            board = null;
        }

        // Duvarın boş aralıklarında slotların merkezine en yakın nokta.
        bool Place(World w, out Vector3 pos, out Quaternion rot)
        {
            pos = default;
            rot = Quaternion.identity;
            int count = 0;
            Vector3 center = Vector3.zero;
            foreach (var d in hall.items)
                if (d.type == "slot")
                {
                    int n = Renovation.Machines(d);
                    center += new Vector3(d.x, 0, d.z) * n;
                    count += n;
                }
            if (count == 0) return false;
            center /= count;
            float best = float.MaxValue, y = World.WallH - Gap - Height / 2;
            for (int wall = 0; wall < 4; wall++)
            {
                if ((walls & (1 << wall)) == 0) continue;
                gaps.Clear();
                gaps.AddRange(HallPlan.Spans(hall, wall));
                if (wall == World.DoorWall) Cut(0, World.DoorWidth / 2 + Gap);
                foreach (var p in w.items.Values)
                {
                    if (!p.def.wall || p.data.host != -wall - 1) continue;
                    var half = World.WallHalf(p.data);
                    if (p.data.h + half.y >= y - Height / 2 - Badge - Gap) Cut(p.data.u, half.x);
                }

                var (origin, yaw) = w.WallFrame(wall);
                float target = (Quaternion.Inverse(yaw) * (center - origin)).x;
                foreach (var (a, b) in gaps)
                {
                    float edge = Width / 2 + Gap;
                    if (b - a < edge * 2) continue;
                    float u = Mathf.Clamp(target, a + edge, b - edge);
                    var point = origin + yaw * new Vector3(u, y, -Gap);
                    float distance = (point - center).sqrMagnitude;
                    if (distance >= best) continue;
                    (best, pos, rot) = (distance, point, yaw);
                }
            }
            return best < float.MaxValue;
        }

        void Cut(float u, float half)
        {
            for (int i = gaps.Count - 1; i >= 0; i--)
            {
                var (a, b) = gaps[i];
                if (u + half <= a || u - half >= b) continue;
                gaps.RemoveAt(i);
                if (a < u - half) gaps.Add((a, u - half));
                if (b > u + half) gaps.Add((u + half, b));
            }
        }

        MeshKit MakeBoard()
        {
            var k = new MeshKit();
            k.Box(Vector3.zero, new Vector3(Width, Height, Depth), Pal.Gold, Rim);
            k.Box(new Vector3(0, 0, -Depth / 2), new Vector3(Width - 2 * Gap, Height - 2 * Gap, Rim), Pal.Black);
            string money = Lang.Money(amount);
            float step = Shapes.Letters(k, money.Replace('$', 'S'), new Vector3(0, 0, -Depth),
                Width - 4 * Gap, Digit, 0, Pal.Yellow) / money.Length;

            // Neon alfabesinde dolar çizgisi ve virgül yok.
            k.S = Sub.Glow;
            float x = -(money.Length - 1) * step / 2;
            float bar = DollarHeight * step;
            k.Rod(new Vector3(x, -bar, -Depth), new Vector3(x, bar, -Depth), step * DollarStroke, Pal.Yellow);
            for (int i = 0; i < money.Length; i++)
                if (money[i] == ',')
                {
                    float at = x + i * step;
                    k.Rod(new Vector3(at, -bar / 2, -Depth), new Vector3(at - 2 * DollarStroke * step, -bar, -Depth), step * CommaStroke, Pal.Yellow);
                }
            if (tonight)
            {
                k.S = Sub.Palette;
                float y = -(Height + Badge) / 2;
                k.Box(new Vector3(0, y, 0), new Vector3(BadgeWidth, Badge, Depth), Pal.Gold);
                k.Box(new Vector3(0, y, -Depth / 2), new Vector3(BadgeWidth - Rim, Badge - Rim, Rim), Pal.RedDark);
                Shapes.Letters(k, "TONIGHT", new Vector3(0, y, -Depth), BadgeWidth - 2 * Gap, SmallDigit, 0, Pal.Cream);
            }
            return k;
        }
    }
}
