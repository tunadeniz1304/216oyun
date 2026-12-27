using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Sırtı duvara dayanan yer eşyası: taşınırken en yakın duvara kendisi döner ve yapışır. Yalnız plinko duvarı (#837).
    public static class WallBacked
    {
        public static bool Is(string type) => type == PlinkoBoard.Key;

        /// Kameraya yakın duvar kesilince boyunun ne kadarı kalır.
        public const float Low = .2f;
        /// Dayandığı duvar, World.WallFrame sırasıyla.
        public static int WallOf(ItemData d) => Mathf.RoundToInt(Mathf.Repeat(d.rot, 360) / 90) % 4;

        /// Duvarlar World.WallFrame sırasıyla: 0 arka, 1 sağ, 2 ön, 3 sol. Eşyanın yönü duvarın numarası × 90.
        static float Edge(Rect r, int wall) => wall switch { 0 => r.yMax, 1 => r.xMax, 2 => r.yMin, _ => r.xMin };
        /// Eşyanın ortasından duvara uzaklık.
        static float Far(Rect r, int wall, float x, float z) => Mathf.Abs(Edge(r, wall) - (wall is 0 or 2 ? z : x));
        /// Eşyanın ortasından sırtına.
        static float Back(ItemData d) { var b = Catalog.Build(d); return (b.footC.y + b.footS.y / 2) * d.scale; }

        public static void Lean(World w, ItemData d)
        {
            var r = HallPlan.At(w.data, new Vector2(d.x, d.z)); int wall = 0;
            for (int i = 1; i < 4; i++) if (Far(r, i, d.x, d.z) < Far(r, wall, d.x, d.z) - .01f) wall = i;
            d.rot = wall * 90; float at = Edge(r, wall) - (wall < 2 ? 1 : -1) * Back(d);
            if (wall is 0 or 2) d.z = at; else d.x = at;
        }
        /// Buraya neden konamaz? Konabiliyorsa null. Salon uzayınca ortada kalan eşya yerinde durur, yalnız yeni konurken bakılır.
        public static string WhyNot(World w, ItemData d)
        {
            int wall = WallOf(d); var r = HallPlan.At(w.data, new Vector2(d.x, d.z));
            if (Mathf.Abs(Mathf.DeltaAngle(d.rot, wall * 90)) > 1 || Mathf.Abs(Far(r, wall, d.x, d.z) - Back(d)) > .06f) return "Put its back to a wall";
            // tablo, klima ya da kamera dolabın içinde kalmasın
            float half = Catalog.Build(d).footS.x * d.scale / 2;
            foreach (var p in w.items.Values)
            {
                if (!p.def.wall || p.data.id == d.id) continue; var at = p.transform.position;
                float along = wall is 0 or 2 ? at.x - d.x : at.z - d.z;
                if (Far(r, wall, at.x, at.z) < .3f && Mathf.Abs(along) < half + World.WallHalf(p.data).x - .02f && r.Contains(new Vector2(Mathf.Clamp(at.x, r.xMin + .01f, r.xMax - .01f), Mathf.Clamp(at.z, r.yMin + .01f, r.yMax - .01f)))) return "Something hangs on this wall";
            }
            return null;
        }
    }

    /// Plinkonun başındakiler: oynayan kolu çeker ve topu izler, yakındakiler dönüp bakar. Yalnız görüntüdür.
    public class PlinkoCrowd
    {
        /// Kaç metreden bakılır, en çok kaç kişi, aynı kişi kaç saniye sonra yeniden bakar. Öneri.
        public const float Near = 4; public const int Most = 4; public const float Rest = 9;
        readonly Dictionary<Agent, float> rested = new(); readonly Dictionary<PlacedItem, MachineRound> seen = new(); readonly List<Agent> close = new();
        /// Son topa bakanlar (oynayan dışında).
        public readonly List<Agent> Watching = new();
        static Game G => Game.I;

        /// Son topa bakılan tahta ve bu gece düşen top sayısı.
        public PlacedItem Last { get; private set; } public int Drops { get; private set; }

        public void Clear() { rested.Clear(); seen.Clear(); Watching.Clear(); Last = null; Drops = 0; }

        /// Her kare: yeni top düşmeye başladıysa bakılır, kol inerken el topuzdadır.
        public void Step(PlacedItem p)
        {
            var r = p.Screen ? p.Screen.Round as PlinkoRound : null;
            if (r != null && !(seen.TryGetValue(p, out var was) && ReferenceEquals(was, r))) { seen[p] = r; Look(p, r); }
            if (r != null && p.Screen.Age < PlinkoBoard.Grip && p.seats.Count > 0 && p.seats[0].user is { } a && a.Using && p.transform.localScale.y > .5f) HandReach.To(a, p.transform.TransformPoint(PlinkoBoard.KnobAt(p.Screen.Age)));
        }

        void Look(PlacedItem p, PlinkoRound r)
        {
            Watching.Clear(); Last = p; Drops++; if (!Crowd.I) return;
            float end = PlinkoBoard.End(r); var at = p.transform.TransformPoint(new Vector3(0, 1.3f, PlinkoBoard.Face)); var flat = new Vector2(at.x, at.z);
            if (p.seats[0].user is { } player && player.Using) player.Glance(p.transform.TransformPoint(new Vector3(0, 1.1f, PlinkoBoard.Face)), PlinkoBoard.Grip, end - PlinkoBoard.Grip + .3f);
            var room = HallPlan.At(World.I.data, flat); float now = G.Clock; close.Clear();
            foreach (var a in Crowd.I.all)
                if (a && a != p.seats[0].user && Free(a) && (a.Pos2 - flat).sqrMagnitude < Near * Near && HallPlan.At(World.I.data, a.Pos2) == room && !(rested.TryGetValue(a, out float until) && until > now)) close.Add(a);
            // önce boştakiler, sonra yakındakiler: masada oynayanın eli daha az bölünür
            close.Sort((a, b) => a.Using != b.Using ? a.Using.CompareTo(b.Using) : (a.Pos2 - flat).sqrMagnitude.CompareTo((b.Pos2 - flat).sqrMagnitude));
            for (int i = 0; i < close.Count && i < Most; i++)
            {
                float wait = .3f + i * .17f;
                close[i].Glance(at, wait, Mathf.Max(.8f, end - wait + .5f)); rested[close[i]] = now + Rest; Watching.Add(close[i]);
            }
        }
        /// Kalkmak isteyen oyuncunun topu daha havada mı? first: kalkmak istediği andaki top; sıradaki topu beklemez, yeri tutmaz.
        public static bool Falling(Agent a, ref MachineRound first)
        {
            var s = a.Using && a.seat.item && a.seat.item.data.type == PlinkoBoard.Key ? a.seat.item.Screen : null;
            if (!s || s.Round is not PlinkoRound r) return false;
            first ??= r; return ReferenceEquals(first, r) && s.Age < PlinkoBoard.End(r) + .4f;
        }
        static bool Free(Agent a) => a.role is Role.Guest or Role.Rich && !a.wantsOut && !a.Glancing && a.StateName is "Use" or "Think" or "Walk"
            && a.seat?.spec.kind != SeatKind.Stall && a.body.act is not (Act.Cheer or Act.Sad or Act.Fight);
    }
}
