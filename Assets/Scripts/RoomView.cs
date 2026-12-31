using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Zemin, dış duvarlar ve giriş kapısı. Kameraya yakın duvarlar kendiliğinden alçalır.
    public class RoomView : MonoBehaviour
    {
        internal const float T = .26f, LowH = .3f;
        /// Eşya çevresinde yeni halının solduğu yumuşak leke: pay metre, yer ve ad (#963).
        internal const float ShadeMargin = 1f, ShadeY = .008f;
        internal const string ShadeName = "CarpetShade";
        readonly GameObject[] high = new GameObject[4], low = new GameObject[4]; readonly List<(GameObject high, GameObject low, int wall, float u)> flaps = new(); LayoutData shown;
        GameObject root; string key; bool old; /* eski, sıvası dökülmüş oda */ public float CamYaw = 45;
        World world; GameObject shade; Mesh shadeMesh; MeshRenderer shadeView; string shadeKey;

        /// Kapının yanındaki kanopi ve vitrin (#930). Ön yüz yenilenmediyse yoktur.
        internal Tycoon.Shopfront Front { get; private set; }

        public void Build(LayoutData l)
        {
            Bind(); shown = l;
            var r = l.room; string k = JsonUtility.ToJson(r); foreach (var z in l.rooms) k += JsonUtility.ToJson(z); var fix = HallState.Of(l); k += fix?.Key + (Tycoon.RestaurantDoor.On(l) ? "restaurant" : "") + Tycoon.Decor.Key(l) + Tycoon.Branding.ShellKey; if (k == key) { RefreshShade(); return; } key = k; shadeKey = null; DestroyRoot();
            float w = r.w / 2, d = r.d / 2; root = new GameObject("Shell"); root.transform.SetParent(transform, false); Pal wall = Palette.RoomWalls[r.wall], wood = Palette.Woods[r.wood]; old = r.look == 1; bool club = r.look == Tycoon.ClubVenue.Look, casino = r.look == Tycoon.CasinoVenue.Look, boat = r.look == Tycoon.RiverBoat.Look; /* gemi gecesi: gövdeyi RiverBoat çizer */ if (boat) fix = null;

            var hall = HallPlan.Hall(l); if (!Tycoon.Decor.Floor(root.transform, l, "", hall, hall.yMax))
            {
            var f = new GameObject("Floor"); f.transform.SetParent(root.transform, false); var m = new Mesh { name = "Floor" }; const float tile = 1.5f;
            m.vertices = new[] { new Vector3(-w, 0, -d), new(-w, 0, d), new(w, 0, d), new(w, 0, -d) }; m.uv = new[] { new Vector2(0, 0), new(0, r.d / tile), new(r.w / tile, r.d / tile), new(r.w / tile, 0) }; m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.tangents = new[] { new Vector4(1, 0, 0, 1), new(1, 0, 0, 1), new(1, 0, 0, 1), new(1, 0, 0, 1) }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            f.AddComponent<MeshFilter>().sharedMesh = m; f.AddComponent<MeshRenderer>().sharedMaterial = Mats.Floor(r.floor);
            }
            if (fix is { floor: false }) WornParts.Floor(root.transform, HallPlan.Hall(l), r.floor >= 4 && r.floor != Tycoon.CasinoVenue.Carpet);

            var all = HallPlan.All(l); float mid = all.center.y; bool grown = l.rooms.Count > 0, spread = grown && HallPlan.Spread(l); flaps.Clear();
            var slab = new MeshKit(); if (spread) { all = hall; mid = 0; foreach (var z in l.rooms) { var q = HallPlan.Of(z); var at = q.center; bool side = z.edge == HallPlan.AtRight; float deep = (side ? q.width : q.height) - .02f; var far = side ? new Vector2(q.xMax - deep / 2, at.y) : new Vector2(at.x, z.edge == HallPlan.AtBack ? q.yMax - deep / 2 : q.yMin + deep / 2); float sx = side ? deep : q.width, sz = side ? q.height : deep; slab.Box(new Vector3(far.x, -.272f, far.y), new Vector3(sx + 2 * T, .5f, sz + 2 * T), Pal.BeigeDark, .02f); slab.Box(new Vector3(far.x, -.622f, far.y), new Vector3(sx + 2 * T + .02f, .22f, sz + 2 * T + .02f), Pal.SlabBrown, .02f); } }
            slab.Box(new Vector3(0, -.27f, mid), new Vector3(r.w + 2 * T, .5f, all.height + 2 * T), Pal.BeigeDark, .02f); slab.Box(new Vector3(0, -.62f, mid), new Vector3(r.w + 2 * T + .02f, .22f, all.height + 2 * T + .02f), Pal.SlabBrown, .02f);
            float doorX = HallPlan.DoorX(l);
            slab.Box(new Vector3(doorX - T - .75f, -.1f, 0), new Vector3(1.5f, .2f, 2.6f), Pal.WoodBlack, .03f); slab.Box(new Vector3(doorX - T - .75f, -.32f, 0), new Vector3(1.5f, .26f, 2.6f), Pal.SlabBrown, .02f);
            if (Shapes.Doorstep(slab, doorX - T, r.look, Tycoon.Branding.Current)) { } else if (old) slab.Box(new Vector3(doorX - T - .6f, .006f, 0), new Vector3(.7f, .02f, 1.3f), Pal.WoodBlack, .004f); else if (club) ClubShell.Step(slab, doorX - T); else if (casino) CasinoShell.Step(slab, doorX - T); else { slab.Box(new Vector3(doorX - T - .72f, .006f, 0), new Vector3(1.24f, .02f, 2.2f), Pal.Gold, .004f); slab.Box(new Vector3(doorX - T - .72f, .012f, 0), new Vector3(1.14f, .02f, 2.1f), Pal.Red, .004f); } slab.Box(new Vector3(doorX - T / 2, -.008f, 0), new Vector3(T, .016f, World.DoorWidth), Pal.WoodDark, .002f);
            if (!boat) Mats.Spawn("Slab", slab, root.transform);

            for (int i = 0; i < 4; i++)
            {
                var (pos, rot) = World.I.WallFrame(i); float len = i is 0 or 2 ? r.w : r.d; bool door = i == World.DoorWall;
                if (spread) SpreadWall(l, i, pos, rot, wall, wood, fix);
                else foreach (bool hi in new[] { true, false })
                {
                    // odalar ön kenarı (2) dışarı taşır, yan duvarlar (1 ve 3) onların önünde sürer
                    var kit = new MeshKit(); float e = len / 2; bool end0 = !grown || i != 3, end1 = !grown || i != 1; if (grown) RoomParts.Outer(kit, l, i, hi);
                    if (grown && i == 2) { } else if (boat) Tycoon.RiverBoatShapes.Wall(kit, i, e, hi); else if (old) { OldWall(kit, i, e, hi, wall, wood, door, end0, end1, fix); } else if (club) ClubShell.Side(kit, i, e, hi, wall, wood, end0, end1, fix); else if (casino) CasinoShell.Side(kit, i, e, hi, wall, wood, end0, end1, fix); else if (door) { Run(kit, -e, -World.DoorWidth / 2, hi, wall, wood, end0, false, fix, i); Run(kit, World.DoorWidth / 2, e, hi, wall, wood, false, true, fix, i + 10); if (hi) Lintel(kit, wall, World.DoorWidth, fix); } else Run(kit, -e, e, hi, wall, wood, true, end1, fix, i);
                    Tycoon.Decor.Outer(kit, l, i, hi);
                    if (fix != null && hi && i == 0) WornParts.Wires(kit, -e, e, fix.power, old); if (fix != null && hi && i == 1) WornParts.Pipes(kit, -e, e, fix.water, old);
                    var g = Mats.Spawn((hi ? "High" : "Low") + i, kit, root.transform, pos); g.transform.localRotation = rot; (hi ? high : low)[i] = g; if (club && !(grown && i == 2)) ClubShell.Neon(g.transform, i, e, hi); if (casino && !(grown && i == 2)) CasinoShell.Glow(g.transform, i, e, hi, fix);
                }
                if (door && boat) { var kit = new MeshKit(); Door(kit, null, false); var g = Mats.Spawn("Door", kit, root.transform, pos); g.transform.localRotation = rot; Tycoon.DoorLeaves.Hang(g.transform, (leaf, side) => Leaf(leaf, side)); }
                else if (door) { pos.x = doorX; var kit = new MeshKit(); bool moves = GameMode.HouseEdge; /* eski modlarda kanatlar açık durur */ if (old) OldDoor(kit, fix, !moves); else if (club) ClubShell.Door(kit, fix, !moves); else Door(kit, fix, !moves); if (club && fix is { front: true }) Shapes.ClubFront(kit, T); else if (casino && fix is { front: true }) Shapes.HotelFront(kit, T); else if (Tycoon.Branding.Current is { sign: not "" } named) Shapes.NameSign(kit, old ? 2.31f : 2.35f, T / 2, named); else if (fix is { paint: true }) Shapes.DoorSign(kit, old ? 2.31f : 2.35f, T / 2, old); if (Tycoon.Branding.Current.awning > 0) Shapes.Awning(kit, T, !old && fix is { front: true }, Tycoon.Branding.At(Tycoon.Branding.Awnings, Tycoon.Branding.Current.awning).colour); var g = Mats.Spawn("Door", kit, root.transform, pos); g.transform.localRotation = rot; if (moves) Tycoon.DoorLeaves.Hang(g.transform, (leaf, side) => { if (old) OldLeaf(leaf, side, fix); else if (club) ClubShell.Leaf(leaf, side, fix); else Leaf(leaf, side); }); if (club) ClubShell.DoorNeon(g.transform, fix is { front: true }); if (casino) CasinoShell.DoorGlow(g.transform, fix); if (GameMode.HouseEdge) Front = Tycoon.Shopfront.Of(root.transform, l, fix); }
            }
            if (casino) Tycoon.RestaurantDoor.Of(root.transform, l); if (casino || club) Tycoon.LoadingShutter.Of(root.transform, l);
            if (grown) RoomParts.Inner(root.transform, l); if (club) ClubShell.Lights(root.transform, l); if (casino) CasinoShell.Lights(root.transform, l);
            Refresh(World.I.WallsDown);
            RefreshShade();
        }

        /// 1. mekânın üç kenara dağılan odalarıyla bir duvar (#986): salonun kalan parçaları ve o yöne bakan oda duvarları.
        /// Bir odanın yanındaki salon parçası, odanın önünü keseceği yönden bakınca tek başına alçalır.
        void SpreadWall(LayoutData l, int i, Vector3 pos, Quaternion rot, Pal wall, Pal wood, HallState fix)
        {
            float half = World.I.WallLength(i) / 2; var pieces = HallPlan.Pieces(l, i); var runs = HallPlan.Runs(l, i); int main = 0;
            for (int n = 1; n < pieces.Count; n++) if (pieces[n].b - pieces[n].a > pieces[main].b - pieces[main].a + .01f) main = n;
            // aynı düzlemde süren bir oda duvarı varsa köşe uzamaz
            bool Corner(float u) => Abs(Abs(u) - half) < .01f && !runs.Exists(r => r.room != "" && Abs(r.off) < .01f && (Abs(r.a - u) < .3f || Abs(r.b - u) < .3f));
            GameObject Put(MeshKit kit, bool hi, string name) { var g = Mats.Spawn((hi ? "High" : "Low") + name, kit, root.transform, pos); g.transform.localRotation = rot; return g; }
            var parts = new GameObject[pieces.Count];
            foreach (bool hi in new[] { true, false })
            {
                var all = new MeshKit(); RoomParts.Outer(all, l, i, hi); Tycoon.Decor.Outer(all, l, i, hi, true);
                for (int n = 0; n < pieces.Count; n++)
                {
                    var (a, b) = pieces[n]; float u = (a + b) / 2; bool flap = HallPlan.Hides(l, i, u, 1) || HallPlan.Hides(l, i, u, -1); var kit = flap ? new MeshKit() : all;
                    if (i == World.DoorWall && a < 0 && b > 0) OldWall(kit, i, half, hi, wall, wood, true, Corner(a), Corner(b), fix); else OldRun(kit, n == main ? i : i + 20 + 10 * n, a, b, hi, wall, wood, Corner(a), Corner(b), fix);
                    Tycoon.Decor.Outer(kit, l, i, hi, false, a, b);
                    if (fix != null && hi && n == main && i == 0) WornParts.Wires(kit, a, b, fix.power, true); if (fix != null && hi && n == main && i == 1) WornParts.Pipes(kit, a, b, fix.water, true);
                    if (!flap) continue; var g = Put(kit, hi, i + "." + n); if (hi) parts[n] = g; else flaps.Add((parts[n], g, i, u));
                }
                (hi ? high : low)[i] = Put(all, hi, i.ToString());
            }
        }

        /// fix: tadilat bekleyen duvar (yalnız House Edge). Eksiği yoksa yaldızlı duvar aynen çizilir.
        internal static void Run(MeshKit k, float x0, float x1, bool hi, Pal wall, Pal wood, bool end0, bool end1, HallState fix = null, int seed = 0)
        {
            if (hi && fix != null && !(fix.walls && fix.paint)) { WornParts.CasinoWall(k, seed, x0, x1, wall, wood, end0, end1, fix); return; }
            float h = hi ? World.WallH : LowH, l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            k.Box(new Vector3((a + b) / 2, h / 2, T / 2 + .01f), new Vector3(b - a, h, T - .02f), Pal.Beige, .012f);
            if (!hi) { k.Box(new Vector3(c, h / 2 - .02f, .005f), new Vector3(l, h - .05f, .02f), wood, .004f); return; }
            k.Box(new Vector3((a + b) / 2, h + .03f, T / 2), new Vector3(b - a + .04f, .08f, T + .06f), Pal.Cream, .015f);
            k.Box(new Vector3(c, (h + .8f) / 2, .005f), new Vector3(l, h - .8f, .02f), wall, .002f); k.Box(new Vector3(c, h - .06f, -.012f), new Vector3(l, .07f, .04f), Pal.Gold, .01f);
            k.Box(new Vector3(c, .4f, .0f), new Vector3(l, .8f, .04f), wood, .004f); k.Box(new Vector3(c, .82f, -.02f), new Vector3(l, .05f, .07f), Pal.Gold, .014f); k.Box(new Vector3(c, .07f, -.02f), new Vector3(l, .14f, .05f), Pal.WoodBlack, .012f);
            int n = Max(1, RoundToInt(l / .85f)); for (int i = 0; i < n; i++) { float x = x0 + (i + .5f) * l / n; k.Box(new Vector3(x, .47f, -.024f), new Vector3(l / n - .14f, .5f, .016f), Pal.GoldDark, .004f); k.Box(new Vector3(x, .47f, -.03f), new Vector3(l / n - .17f, .47f, .018f), wood == Pal.WoodDark ? Pal.WoodMid : wood, .006f); }
        }

        internal static void Lintel(MeshKit k, Pal wall, float w, HallState fix = null)
        {
            if (fix is { paint: false }) wall = Pal.Plaster;
            float y0 = 2.3f, h = World.WallH; k.Box(new Vector3(0, (y0 + h) / 2, T / 2 + .01f), new Vector3(w, h - y0, T - .02f), Pal.Beige, .012f); k.Box(new Vector3(0, h + .03f, T / 2), new Vector3(w, .08f, T + .06f), Pal.Cream, .015f);
            k.Box(new Vector3(0, (y0 + h) / 2, .005f), new Vector3(w, h - y0, .02f), wall, .002f); k.Box(new Vector3(0, h - .06f, -.012f), new Vector3(w, .07f, .04f), Pal.Gold, .01f);
        }

        internal static void Door(MeshKit k, HallState fix, bool leaves = true)
        {
            Pal frame = fix is { paint: false } ? Pal.WoodDark : Pal.Gold; float w = World.DoorWidth, h = 2.2f, z = T / 2; for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * (w / 2 + .04f), h / 2, z), new Vector3(.14f, h, T + .08f), frame, .02f); k.Box(new Vector3(0, h + .06f, z), new Vector3(w + .24f, .14f, T + .1f), frame, .02f);
            if (leaves) for (int e = -1; e <= 1; e += 2) { k.Push(new Vector3(e * (w / 2 - .03f), 0, 0), Quaternion.Euler(0, e * 82, 0)); Leaf(k, e); k.Pop(); }
        }
        /// Camlı kanat. Menteşesi başlangıçta, e yanından ortaya uzanır.
        static void Leaf(MeshKit k, int e)
        {
            const float h = 2.2f; float s = -e * .42f; k.Box(new Vector3(s, .1f, 0), new Vector3(.82f, .16f, .05f), Pal.GoldDark, .012f); k.Box(new Vector3(s, h - .09f, 0), new Vector3(.82f, .12f, .05f), Pal.GoldDark, .012f); foreach (float q in new[] { -.38f, .38f }) k.Box(new Vector3(s + q, h / 2, 0), new Vector3(.07f, h - .06f, .05f), Pal.GoldDark, .012f);
            k.GlassPane(new Vector3(s, h / 2, .003f), new Vector3(.7f, 0, 0), new Vector3(0, h - .3f, 0)); k.GlassPane(new Vector3(s, h / 2, -.003f), new Vector3(-.7f, 0, 0), new Vector3(0, h - .3f, 0)); foreach (float q in new[] { -.05f, .05f }) k.Rod(new Vector3(s - e * .28f, .85f, q), new Vector3(s - e * .28f, 1.25f, q), .016f, Pal.Gold, 6);
        }

        // ---------- arka oda ----------
        /// Altı yağlı boya, üstü sıva; yer yer tuğlası görünen duvar.
        static void OldWall(MeshKit k, int index, float e, bool hi, Pal paint, Pal wood, bool door, bool end0, bool end1, HallState fix)
        {
            float g = World.DoorWidth / 2; if (!door) { OldRun(k, index, -e, e, hi, paint, wood, end0, end1, fix); return; } OldRun(k, index, -e, -g, hi, paint, wood, end0, false, fix); OldRun(k, index + 10, g, e, hi, paint, wood, false, true, fix); if (hi) OldLintel(k, g, fix, paint);
        }
        /// Kapının ve vitrinin üstünde kalan duvar. g: yarı eni.
        internal static void OldLintel(MeshKit k, float g, HallState fix = null, Pal paint = Pal.Plaster)
        {
            if (fix is not { paint: true }) paint = Pal.Plaster; float h = World.WallH, y0 = 2.3f; k.Box(new Vector3(0, (y0 + h) / 2, T / 2 + .01f), new Vector3(g * 2, h - y0, T - .02f), Pal.BrickDark, .01f); k.Box(new Vector3(0, (y0 + h) / 2, .005f), new Vector3(g * 2, h - y0, .02f), paint, .002f); k.Box(new Vector3(0, h + .02f, T / 2), new Vector3(g * 2, .05f, T + .03f), Pal.PlasterDark, .01f);
        }
        internal static void OldRun(MeshKit k, int seed, float x0, float x1, bool hi, Pal paint, Pal wood, bool end0, bool end1, HallState fix = null)
        {
            if (hi && fix != null) { WornParts.BackRoomWall(k, seed, x0, x1, paint, wood, end0, end1, fix); if (seed == 0) Window(k, Clamp((x0 + x1) / 2 + (x1 - x0) * .2f, x0 + .8f, x1 - .8f)); return; }
            float h = hi ? World.WallH : LowH, l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0); k.Box(new Vector3((a + b) / 2, h / 2, T / 2 + .01f), new Vector3(b - a, h, T - .02f), Pal.BrickDark, .012f); if (!hi) { k.Box(new Vector3(c, h / 2 - .02f, .005f), new Vector3(l, h - .05f, .02f), paint, .004f); k.Box(new Vector3((a + b) / 2, h + .008f, T / 2), new Vector3(b - a, .02f, T), Pal.PlasterDark, .006f); return; }
            const float paintH = 1.12f; k.Box(new Vector3((a + b) / 2, h + .02f, T / 2), new Vector3(b - a + .02f, .05f, T + .03f), Pal.PlasterDark, .01f); k.Box(new Vector3(c, (h + paintH) / 2, .005f), new Vector3(l, h - paintH, .02f), Pal.Plaster, .002f); k.Box(new Vector3(c, paintH / 2, .001f), new Vector3(l, paintH, .026f), paint, .003f); k.Box(new Vector3(c, paintH, -.014f), new Vector3(l, .035f, .016f), wood, .004f); k.Box(new Vector3(c, .06f, -.018f), new Vector3(l, .12f, .04f), wood, .008f);
            Bricks(k, seed, x0, x1, paintH);
            if (seed == 1) { float y = h - .32f; k.Rod(new Vector3(x0, y, -.07f), new Vector3(x1, y, -.07f), .035f, Pal.Iron, 10); for (float x = x0 + .7f; x < x1; x += 1.7f) { k.Box(new Vector3(x, y, -.035f), new Vector3(.05f, .11f, .07f), Pal.Zinc, .006f); } }
            if (seed == 0) Window(k, Clamp(c + l * .2f, x0 + .8f, x1 - .8f));
        }
        /// Sıvası dökülmüş, tuğlası görünen yerler. low: boyalı alt yarının üst kenarı.
        internal static void Bricks(MeshKit k, int seed, float x0, float x1, float low)
        {
            float h = World.WallH, l = x1 - x0; var rnd = new System.Random(seed * 77 + 5); float R(float p, float q) => p + (float)rnd.NextDouble() * (q - p); int n = Max(1, RoundToInt(l / 3.4f));
            for (int i = 0; i < n; i++)
            {
                float px = x0 + l * (i + R(.25f, .75f)) / n, py = R(1.55f, 2.35f); int rows = 3 + rnd.Next(3); for (int r = 0; r < rows; r++)
                {
                    float mid = 1 - Abs(r - (rows - 1) / 2f) / rows, half = R(.16f, .3f) + mid * .22f, y = py + (r - rows / 2f) * .088f; if (y < low + .08f || y > h - .1f) continue; if (px - half - .05f < x0 || px + half + .05f > x1) continue; k.Box(new Vector3(px, y, -.004f), new Vector3(half * 2 + .05f, .09f, .006f), Pal.PlasterDark, .002f);
                    for (float x = px - half + (r % 2) * .09f; x < px + half - .05f; x += .19f) { float w = Min(.175f, px + half - x); k.Box(new Vector3(x + w / 2, y, -.008f), new Vector3(w, .072f, .02f), rnd.Next(4) == 0 ? Pal.BrickDark : Pal.Brick, .006f); }
                }
            }
        }
        /// Sokağa bakan küçük, demirli bodrum penceresi.
        static void Window(MeshKit k, float x)
        {
            const float y = 2.32f, w = .95f, h = .5f; k.Box(new Vector3(x, y, -.002f), new Vector3(w + .16f, h + .16f, .05f), Pal.WoodBlack, .008f); var s = k.S; k.S = Sub.Glow; k.Box(new Vector3(x, y, -.022f), new Vector3(w, h, .02f), Pal.MirrorBlue, .002f); k.S = s; k.Box(new Vector3(x, y - h / 2 - .1f, -.05f), new Vector3(w + .24f, .04f, .12f), Pal.PlasterDark, .008f); for (int i = -2; i <= 2; i++) k.Rod(new Vector3(x + i * w / 5, y - h / 2, -.05f), new Vector3(x + i * w / 5, y + h / 2, -.05f), .014f, Pal.Iron, 6); k.Rod(new Vector3(x - w / 2, y, -.055f), new Vector3(x + w / 2, y, -.055f), .012f, Pal.Iron, 6);
        }
        static void OldDoor(MeshKit k, HallState fix, bool leaves = true)
        {
            float w = World.DoorWidth, h = 2.2f, z = T / 2; for (int e = -1; e <= 1; e += 2) k.Box(new Vector3(e * (w / 2 + .03f), h / 2, z), new Vector3(.12f, h, T + .05f), Pal.WoodBlack, .012f); k.Box(new Vector3(0, h + .05f, z), new Vector3(w + .2f, .12f, T + .06f), Pal.WoodBlack, .012f);
            if (leaves) for (int e = -1; e <= 1; e += 2) { k.Push(new Vector3(e * (w / 2 - .03f), 0, 0), Quaternion.Euler(0, e * 84, 0)); OldLeaf(k, e, fix); k.Pop(); }
        }
        static void OldLeaf(MeshKit k, int e, HallState fix)
        {
            bool bare = fix is { paint: false }; Pal one = bare ? Pal.SlabBrown : Pal.GreenDark, two = bare ? Pal.Leather : Pal.LeafDark, bar = bare ? Pal.LeatherDark : Pal.GreenDark;
            const float h = 2.2f; float s = -e * .42f; for (int i = 0; i < 5; i++) k.Box(new Vector3(s - .34f + i * .17f, h / 2, 0), new Vector3(.162f, h - .04f, .045f), i % 2 == 0 ? one : two, .006f); foreach (float y in new[] { .3f, 1.1f, 1.9f }) k.Box(new Vector3(s, y, 0), new Vector3(.84f, .12f, .075f), bar, .01f); k.Box(new Vector3(s - e * .28f, 1.05f, 0), new Vector3(.05f, .16f, .13f), Pal.Iron, .01f); if (e > 0) k.Box(new Vector3(s, 1.62f, 0), new Vector3(.2f, .08f, .09f), Pal.Iron, .008f);
        }

        // ---------- yeni halının eşya çevresinde solması (#963) ----------
        /// Yerleşim değişikliklerine bağlanır; leke yalnız değişince baştan kurulur, her karede iş yoktur.
        void Bind()
        {
            var w = GetComponentInParent<World>(); if (w == null || w == world) return;
            if (world) world.Changed -= RefreshShade;
            world = w; world.Changed += RefreshShade;
        }
        void DestroyRoot()
        {
            if (!root) return;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh && !Catalog.Owns(mf.sharedMesh)) { if (Application.isPlaying) Destroy(mf.sharedMesh); else DestroyImmediate(mf.sharedMesh); }
            if (Application.isPlaying) Destroy(root); else DestroyImmediate(root);
            root = null;
        }
        void OnDestroy()
        {
            if (world) world.Changed -= RefreshShade;
            DestroyRoot();
            if (shadeMesh) { if (Application.isPlaying) Destroy(shadeMesh); else DestroyImmediate(shadeMesh); }
        }
        /// Yeni halının üstünde, masa ve eşyaların çevresinde yumuşak geçişli leke. Yalnız yeni on halıda ve yalnız halı karelerinde.
        void RefreshShade()
        {
            if (!this) { if (world) world.Changed -= RefreshShade; return; } // EditMode'da OnDestroy çağrılmaz, yıkılan oda salonu dinlemeyi bırakır
            if (!world || world.data == null) return;
            var l = world.data; string k = ShadeKey(l); if (shade && k == shadeKey) return; shadeKey = k;
            if (!shade)
            {
                shade = new GameObject(ShadeName); shade.transform.SetParent(transform, false);
                shade.AddComponent<MeshFilter>(); shadeView = shade.AddComponent<MeshRenderer>(); shadeView.sharedMaterial = Mats.CarpetShade;
                shadeView.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; shadeView.receiveShadows = false;
                shadeView.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; shadeView.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                shade.GetComponent<MeshFilter>().sharedMesh = shadeMesh = new Mesh { name = ShadeName };
            }
            bool any = BuildShade(l, shadeMesh); shadeView.enabled = any;
        }
        static string ShadeKey(LayoutData l)
        {
            var sb = new System.Text.StringBuilder();
            if (l.rooms != null) foreach (var z in l.rooms) { int f = Decor.FloorAt(l, z.room, -1, -1); if (Mats.NewCarpet(f)) sb.Append(z.room).Append('=').Append(f).Append(';'); }
            if (Mats.NewCarpet(l.room.floor)) sb.Append("=").Append(l.room.floor).Append(';');
            if (l.tiles != null) foreach (var t in l.tiles) if (t != null && Mats.NewCarpet(t.floor)) sb.Append(t.room).Append('|').Append(t.x).Append(',').Append(t.z).Append('=').Append(t.floor).Append(';');
            if (l.items != null) foreach (var d in l.items) { if (d == null) continue; var def = Catalog.Get(d.type); if (def == null || def.wall) continue; sb.Append(d.id).Append(':').Append(d.x).Append(',').Append(d.z).Append(',').Append(d.rot).Append(',').Append(d.scale).Append(',').Append(d.ShapeKey).Append(';'); }
            return sb.ToString();
        }
        /// Lekeyi tek ağa çizer: eşyanın çevresindeki yeni halı kareleri, eşyaya göre yumuşak doku koordinatıyla. Boşsa false.
        internal static bool BuildShade(LayoutData l, Mesh mesh)
        {
            mesh.Clear(); if (l == null || l.rooms == null || l.items == null || l.items.Count == 0) return false;
            var cells = new Dictionary<string, List<Rect>>(); var areas = new Dictionary<string, Rect>();
            foreach (var (room, area) in Decor.Areas(l))
            {
                int edge = Decor.EdgeOf(l, room); areas[room] = HallPlan.Out(edge, area); var n = Decor.Grid(area); int plain = Decor.FloorAt(l, room, -1, -1);
                var map = new Dictionary<(int, int), int>(); if (l.tiles != null) foreach (var t in l.tiles) if (t != null && t.room == room) map[(t.x, t.z)] = t.floor;
                List<Rect> list = null;
                for (int z = 0; z < n.y; z++) for (int x = 0; x < n.x; x++)
                    if (Mats.NewCarpet(map.TryGetValue((x, z), out int f) ? f : plain)) (list ??= new List<Rect>()).Add(HallPlan.Out(edge, Decor.Cell(area, x, z)));
                if (list != null) cells[room] = list;
            }
            if (cells.Count == 0) return false;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            foreach (var d in l.items)
            {
                if (d == null) continue; var def = Catalog.Get(d.type); if (def == null || def.wall) continue;
                var built = Catalog.Build(d); if (built == null) continue; var foot = PlacedItem.FootprintOf(d, built);
                string room = RoomAt(areas, foot.c, new Vector2(d.x, d.z)); if (room == null || !cells.TryGetValue(room, out var list)) continue;
                float rx = foot.h.x + ShadeMargin, rz = foot.h.y + ShadeMargin; if (rx <= 0 || rz <= 0) continue;
                var e = foot.Extents; float x0 = foot.c.x - e.x - ShadeMargin, x1 = foot.c.x + e.x + ShadeMargin, z0 = foot.c.y - e.y - ShadeMargin, z1 = foot.c.y + e.y + ShadeMargin;
                foreach (var c in list)
                {
                    if (c.xMax < x0 || c.xMin > x1 || c.yMax < z0 || c.yMin > z1) continue;
                    int o = v.Count;
                    Add(new Vector2(c.xMin, c.yMin)); Add(new Vector2(c.xMin, c.yMax)); Add(new Vector2(c.xMax, c.yMax)); Add(new Vector2(c.xMax, c.yMin));
                    tris.Add(o); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);
                    void Add(Vector2 p)
                    {
                        var delta = p - foot.c;
                        v.Add(new Vector3(p.x, ShadeY, p.y));
                        uv.Add(new Vector2(.5f + .5f * Vector2.Dot(delta, foot.ax) / rx, .5f + .5f * Vector2.Dot(delta, foot.ay) / rz));
                    }
                }
            }
            if (tris.Count == 0) { mesh.Clear(); return false; }
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0); mesh.RecalculateBounds(); return true;
        }
        static string RoomAt(Dictionary<string, Rect> areas, Vector2 foot, Vector2 item)
        {
            foreach (var a in areas) if (a.Value.Contains(foot)) return a.Key;
            foreach (var a in areas) if (a.Value.Contains(item)) return a.Key;
            return null;
        }

        public bool IsHigh(int wall) { var n = Quaternion.Euler(0, wall * 90, 0) * Vector3.forward; return Vector3.Dot(n, Quaternion.Euler(0, CamYaw, 0) * Vector3.forward) > .15f; }
        public bool IsHigh(int wall, float u) => IsHigh(wall) && (shown == null || !HallPlan.Hides(shown, wall, u, Vector3.Dot(Quaternion.Euler(0, wall * 90, 0) * Vector3.right, Quaternion.Euler(0, CamYaw, 0) * Vector3.forward)));
        public void Refresh(bool down)
        {
            if (!root) return; for (int i = 0; i < 4; i++) { bool h = !down && IsHigh(i); high[i].SetActive(h); low[i].SetActive(!h); }
            foreach (var f in flaps) { bool h = !down && IsHigh(f.wall, f.u); f.high.SetActive(h); f.low.SetActive(!h); }
        }
    }
}
