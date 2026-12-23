using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odaların kabuğu: zemin, iç duvarlar, salona açılan kapılar, vitrin ve henüz alınmamış, üstü kapalı yerler.
    /// İç duvarlar hep alçaktır: hangi yönden bakılırsa bakılsın bir odanın önünü keserlerdi.
    static class RoomParts
    {
        const float Low = RoomView.LowH, Tile = 1.5f, Edge = .01f;

        static readonly RoomDef Unknown = new();
        static RoomDef Def(RoomZone z) => z == null ? Unknown : RoomDefs.Of(z) ?? Unknown;

        // ---------- dış duvarlar ----------
        /// Dış duvarın odalara düşen parçaları. Kapalı yerlerin duvarı hiç yükselmez.
        public static void Outer(MeshKit k, LayoutData l, int wall, bool high)
        {
            var h = HallPlan.Hall(l);
            float y0 = HallPlan.All(l).yMin;
            if (wall == 1) Piece(k, l, wall, l.rooms.Find(z => HallPlan.Of(z).xMax > h.xMax - Edge), -h.yMin, -y0, high, false, true);
            if (wall == 3) Piece(k, l, wall, l.rooms.Find(z => HallPlan.Of(z).xMin < h.xMin + Edge), y0, h.yMin, high, true, false);
            if (wall != 2) return;

            // duvar kalınlığını iki yandaki parça bölüşür
            void Along(RoomZone z, Rect r, float share)
            {
                float a = r.xMin < h.xMin + Edge ? h.xMin : r.xMin - share, b = r.xMax > h.xMax - Edge ? h.xMax : r.xMax + share;
                Piece(k, l, wall, z, -b, -a, high, b == h.xMax, a == h.xMin);
            }
            foreach (var z in l.rooms) Along(z, HallPlan.Of(z), HallPlan.Wall / 2);
            foreach (var r in HallPlan.Between(l)) if (HallPlan.IsClosed(r)) Along(null, r, -HallPlan.Wall / 2);
        }

        static void Piece(MeshKit k, LayoutData l, int wall, RoomZone zone, float a, float b, bool high, bool end0, bool end1)
        {
            var def = Def(zone);
            bool old = l.room.look == 1;
            var fix = HallState.Of(l)?.ForRooms;
            void Run(float x0, float x1, bool hi, bool e0, bool e1)
            {
                int seed = 20 + wall + (int)def.kind * 4;
                if (old) RoomView.OldRun(k, seed, x0, x1, hi, def.paint, def.wood, e0, e1, fix);
                else if (l.room.look == ClubVenue.Look) ClubShell.Run(k, seed, x0, x1, hi, def.paint, def.wood, e0, e1, fix);
                else RoomView.Run(k, x0, x1, hi, def.paint, def.wood, e0, e1, fix, seed);
            }
            high &= zone != null;
            if (!high || wall != 3 || !HallPlan.HasShop(zone)) { Run(a, b, high, end0, end1); return; }

            // vitrinin yeri açık kalır
            float half = HallPlan.Shop / 2;
            Run(a, zone.z - half, true, end0, false);
            Run(zone.z - half, zone.z + half, false, false, false);
            Run(zone.z + half, b, true, false, end1);
            k.Push(new Vector3(zone.z, 0, 0));
            if (old) RoomView.OldLintel(k, half, fix, def.paint); else RoomView.Lintel(k, def.paint, half * 2, fix);
            k.Pop();
        }

        // ---------- içerisi ----------
        public static void Inner(Transform root, LayoutData l)
        {
            var h = HallPlan.Hall(l);
            bool old = l.room.look == 1;
            Pal hall = old ? Palette.Walls[l.room.wall] : Palette.Woods[l.room.wood];
            var k = new MeshKit();

            foreach (var r in HallPlan.Front(l))
            {
                Wall(k, r, old);
                Face(k, r.xMin, r.xMax, h.yMin, 0, hall);
            }
            foreach (var r in HallPlan.Between(l))
                if (HallPlan.IsClosed(r)) Closed(k, r, old);
                else Wall(k, r, old);

            foreach (var z in l.rooms)
            {
                var def = Def(z);
                var r = HallPlan.Of(z);
                Floor(root, r, def.floor);
                float half = HallPlan.Doorway / 2;
                Face(k, r.xMin, z.door - half, r.yMax, 180, def.paint);
                Face(k, z.door + half, r.xMax, r.yMax, 180, def.paint);
                if (r.xMin > h.xMin + Edge) Face(k, r.yMin, r.yMax, r.xMin, 90, def.paint);
                if (r.xMax < h.xMax - Edge) Face(k, r.yMin, r.yMax, r.xMax, 270, def.paint);

                k.Push(new Vector3(z.door, 0, h.yMin - HallPlan.Wall / 2));
                Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, old ? Pal.WoodDark : Pal.Gold, def.kind);
                k.Pop();

                if (r.xMin > h.xMin + Edge || !HallPlan.HasShop(z)) continue;
                k.Push(new Vector3(h.xMin, 0, z.z), 270);
                Shapes.ShopWindow(k, HallPlan.Shop, RoomView.LowH, RoomView.T, old ? Pal.GreenDark : Pal.Gold);
                k.Pop();
            }
            Mats.Spawn("Rooms", k, root);
        }

        static void Wall(MeshKit k, Rect r, bool old)
        {
            var c = new Vector3(r.center.x, 0, r.center.y);
            k.Box(c + Vector3.up * (Low / 2), new Vector3(r.width, Low, r.height), old ? Pal.BrickDark : Pal.Beige, .008f);
            k.Box(c + Vector3.up * (Low + .008f), new Vector3(r.width, .02f, r.height), old ? Pal.PlasterDark : Pal.Cream, .006f);
        }

        /// Duvarın boyalı yüzü. from..to yüzün uzandığı aralık, at yüzün yeri; yaw 0: +z'ye, 90: +x'e bakar.
        static void Face(MeshKit k, float from, float to, float at, float yaw, Pal paint)
        {
            if (to - from < .02f) return;
            bool along = yaw is 0 or 180;
            k.Push(along ? new Vector3((from + to) / 2, 0, at) : new Vector3(at, 0, (from + to) / 2), yaw);
            k.Box(new Vector3(0, Low / 2 - .02f, -.005f), new Vector3(to - from, Low - .05f, .02f), paint, .004f);
            k.Pop();
        }

        /// Alınmamış yer: üstü tahtayla kapatılmış.
        static void Closed(MeshKit k, Rect r, bool old)
        {
            Wall(k, r, old);
            float w = r.width - .24f, d = r.height - .16f, step = .36f;
            int n = Mathf.Max(1, Mathf.RoundToInt(d / step));
            step = d / n;
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                k.Push(new Vector3(r.center.x, Low + .035f, r.yMin + .08f + (i + .5f) * step), (float)(rnd.NextDouble() - .5) * 1.6f);
                k.Box(Vector3.zero, new Vector3(w, .035f, step - .05f), rnd.Next(3) == 0 ? Pal.WoodDark : Pal.WoodMid, .008f);
                k.Pop();
            }
        }

        static void Floor(Transform root, Rect r, int floor)
        {
            // kapının eşiği de odanın zeminindendir
            float top = r.yMax + HallPlan.Wall;
            var g = new GameObject("RoomFloor");
            g.transform.SetParent(root, false);
            var up = Vector3.up;
            var side = new Vector4(1, 0, 0, 1);
            var m = new Mesh
            {
                name = "RoomFloor",
                vertices = new[] { new Vector3(r.xMin, 0, r.yMin), new(r.xMin, 0, top), new(r.xMax, 0, top), new(r.xMax, 0, r.yMin) },
                uv = new[] { Vector2.zero, new(0, (top - r.yMin) / Tile), new(r.width / Tile, (top - r.yMin) / Tile), new(r.width / Tile, 0) },
                normals = new[] { up, up, up, up },
                tangents = new[] { side, side, side, side },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Floor(floor);
        }
    }
}
