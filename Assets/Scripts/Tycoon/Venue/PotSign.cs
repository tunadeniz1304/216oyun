using System.Collections.Generic;
using UnityEngine;
using static Casino.Tycoon.PotNumbers;

namespace Casino.Tycoon
{
    /// Duvardaki ikramiye tabelası. Tahta ile sayı ayrı iki modeldir: sayı değişince tahta yeniden çizilmez (#927).
    public class PotSign : MonoBehaviour
    {
        GameObject board, number;
        Mesh mesh, digits;
        LayoutData hall;
        int version, walls, amount;
        /// Tahta ve sayı kaç kere çizildi.
        internal int Boards { get; private set; }
        internal int Numbers { get; private set; }
        bool tonight;
        readonly List<(float a, float b)> gaps = new();
        readonly List<Vector3> slots = new();

        void LateUpdate() => Step();
        internal void Step()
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
            int shown = pot.Shown;
            if (!changed && amount == shown && tonight == pot.Data.tonight) return;
            hall = w.data;
            version = w.NavVersion;
            walls = mask;
            // sayı akarken yer aranmaz, tahtaya dokunulmaz
            if (!changed && board && tonight == pot.Data.tonight) { amount = shown; Write(); return; }
            bool redraw = !board || tonight != pot.Data.tonight, rewrite = redraw || amount != shown;
            amount = shown;
            tonight = pot.Data.tonight;
            if (!Place(w, out var pos, out var rot)) { Clear(); return; }
            if (redraw)
            {
                Clear();
                mesh = MakeBoard().ToMesh("Jackpot", out var subs);
                board = Mats.Spawn("Jackpot", mesh, subs, w.transform, shadows: false);
                Boards++;
            }
            if (rewrite) Write();
            board.transform.SetPositionAndRotation(pos, rot);
        }

        void OnDisable() { Clear(); hall = null; }

        void Clear()
        {
            Wipe();
            Drop(mesh);
            Drop(board);
            mesh = null;
            board = null;
        }

        void Wipe()
        {
            Drop(digits);
            Drop(number);
            digits = null;
            number = null;
        }

        static void Drop(Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        /// Tahtanın üstündeki sayı.
        void Write()
        {
            Wipe();
            digits = MakeNumber(amount).ToMesh("JackpotNumber", out var subs);
            number = Mats.Spawn("JackpotNumber", digits, subs, board.transform, shadows: false);
            Numbers++;
        }

        /// Duvarın boş yerlerinden altında en çok slot olanı, eşitlikte slotların ortasına yakın olanı.
        bool Place(World w, out Vector3 pos, out Quaternion rot)
        {
            pos = default;
            rot = Quaternion.identity;
            slots.Clear();
            Vector3 center = Vector3.zero;
            foreach (var d in hall.items)
                if (d.type == "slot")
                {
                    slots.Add(new Vector3(d.x, 0, d.z));
                    center += slots[^1];
                }
            if (slots.Count == 0) return false;
            center /= slots.Count;
            float best = float.MaxValue, y = WallY;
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
                    if (p.data.h + half.y >= y - Height / 2 - BadgeHeight - Gap && p.data.h - half.y <= y + Height / 2 + Gap) Cut(p.data.u, half.x);
                }

                var (plane, yaw) = w.WallFrame(wall);
                foreach (var (a, b) in gaps)
                {
                    var origin = plane + yaw * Vector3.forward * HallPlan.Off(hall, wall, (a + b) / 2);
                    float edge = Width / 2 + Gap;
                    if (b - a < edge * 2) continue;
                    foreach (var slot in slots)
                    {
                        float u = Mathf.Clamp((Quaternion.Inverse(yaw) * (slot - origin)).x, a + edge, b - edge);
                        if (HallPlan.Hides(hall, wall, u, 1) || HallPlan.Hides(hall, wall, u, -1)) continue; // dönünce alçalan duvarda tabela havada kalırdı
                        var point = origin + yaw * new Vector3(u, y, -WallOut);
                        int below = 0;
                        foreach (var s in slots) if (new Vector2(s.x - point.x, s.z - point.z).sqrMagnitude < Under * Under) below++;
                        float score = (point - center).magnitude - below * World.WallH * 100; // önce slot sayısı
                        if (score >= best) continue;
                        (best, pos, rot) = (score, point, yaw);
                    }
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
            if (!tonight) return k;
            float y = -(Height + BadgeHeight) / 2;
            k.Box(new Vector3(0, y, 0), new Vector3(BadgeWidth, BadgeHeight, Depth), Pal.Gold);
            k.Box(new Vector3(0, y, -Depth / 2), new Vector3(BadgeWidth - 2 * Rim, BadgeHeight - 2 * Rim, Rim), Pal.RedDark);
            Shapes.Letters(k, "TONIGHT", new Vector3(0, y, -Depth), BadgeWidth - 2 * Gap, SmallDigit, 0, Pal.Cream);
            return k;
        }

        internal static MeshKit MakeNumber(int amount)
        {
            var k = new MeshKit { S = Sub.Glow };
            string money = Lang.Money(amount);
            float step = Shapes.Letters(k, money.Replace('$', 'S'), new Vector3(0, 0, -Depth),
                Width - 4 * Gap, Digit, 0, Pal.Yellow) / money.Length;

            // Neon alfabesinde dolar çizgisi ve virgül yok.
            float x = -(money.Length - 1) * step / 2;
            float bar = DollarHeight * step;
            k.Rod(new Vector3(x, -bar, -Depth), new Vector3(x, bar, -Depth), step * DollarStroke, Pal.Yellow);
            for (int i = 0; i < money.Length; i++)
                if (money[i] == ',')
                {
                    float at = x + i * step;
                    k.Rod(new Vector3(at, -bar / 2, -Depth), new Vector3(at - 2 * DollarStroke * step, -bar, -Depth), step * CommaStroke, Pal.Yellow);
                }
            return k;
        }
    }
}
