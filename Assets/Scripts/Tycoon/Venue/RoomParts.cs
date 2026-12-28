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
        static RoomDef Def(RoomZone z, int look) => z == null ? Unknown : RoomFixtures.Dressed(RoomDefs.Of(z), look) ?? Unknown;

        // ---------- dış duvarlar ----------
        /// Dış duvarın odalara düşen parçaları. Kapalı yerlerin duvarı hiç yükselmez.
        public static void Outer(MeshKit k, LayoutData l, int wall, bool high)
        {
            if (HallPlan.Spread(l)) { Sides(k, l, wall, high); return; }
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

        /// 1. mekânda bu yöne bakan oda duvarları (#986). Yan duvarlar salonun duvarına dayanır.
        static void Sides(MeshKit k, LayoutData l, int wall, bool high)
        {
            float plane = HallPlan.Far(l, wall);
            foreach (var z in l.rooms)
            {
                var p = HallPlan.Plain(z);
                var r = HallPlan.Of(p);
                float top = r.yMax + HallPlan.Wall;
                void Put(int own, float a, float b, float at, bool end0, bool end1)
                {
                    if (HallPlan.WallOf(z.edge, own) != wall) return;
                    k.Push(new Vector3(0, 0, at - plane));
                    if (z.edge != HallPlan.AtLeft) Piece(k, l, own, p, a, b, high, end0, end1);
                    else if (own != 2) Piece(k, l, own, p, a, b, false, end0, end1);
                    else
                    {
                        Piece(k, l, own, p, a, -World.DoorWidth / 2, false, end0, false);
                        Piece(k, l, own, p, World.DoorWidth / 2, b, false, false, end1);
                    }
                    k.Pop();
                }
                Put(2, -r.xMax, -r.xMin, -r.yMin, true, true);
                Put(1, -top, -r.yMin, r.xMax, false, true);
                Put(3, r.yMin, top, -r.xMin, true, false);
            }
        }

        static void Piece(MeshKit k, LayoutData l, int wall, RoomZone zone, float a, float b, bool high, bool end0, bool end1)
        {
            var def = Def(zone, l.room.look);
            if (def.kind == RoomKind.Terrace) { Shapes.TerraceRail(k, a, b, l.room.look); return; } // terasın dışı hep açıktır (#1006)
            bool old = l.room.look == 1;
            var fix = HallState.Of(l)?.ForRooms;
            void Run(float x0, float x1, bool hi, bool e0, bool e1)
            {
                int seed = 20 + wall + (int)def.kind * 4;
                if (old) RoomView.OldRun(k, seed, x0, x1, hi, def.paint, def.wood, e0, e1, fix);
                else if (l.room.look == ClubVenue.Look) ClubShell.Run(k, seed, x0, x1, hi, def.paint, def.wood, e0, e1, fix);
                else if (l.room.look == CasinoVenue.Look) CasinoShell.Run(k, seed, x0, x1, hi, def.paint, def.wood, e0, e1, fix);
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
            RoomFixtures.Settle(l);
            if (HallPlan.Spread(l)) { Annexes(root, l); return; }
            var h = HallPlan.Hall(l);
            bool old = l.room.look == 1, club = l.room.look == ClubVenue.Look, casino = l.room.look == CasinoVenue.Look;
            Pal hall = old ? Palette.Walls[l.room.wall] : Palette.Woods[l.room.wood];
            var (body, cap) = old ? (Pal.BrickDark, Pal.PlasterDark) : club ? (Pal.Charcoal, Pal.Black) : casino ? (Pal.WallVelvet, Pal.Gold) : (Pal.Beige, Pal.Cream);
            var k = new MeshKit();
            var neon = new MeshKit { S = Sub.Glow };

            foreach (var r in HallPlan.Front(l))
            {
                Wall(k, r, body, cap);
                Face(k, r.xMin, r.xMax, h.yMin, 0, hall);
                if (club) neon.Rod(new Vector3(r.xMin + .06f, Low + .035f, r.center.y), new Vector3(r.xMax - .06f, Low + .035f, r.center.y), .02f, Pal.GlowPurple, 6);
                if (casino) neon.Rod(new Vector3(r.xMin + .06f, Low + .032f, r.center.y), new Vector3(r.xMax - .06f, Low + .032f, r.center.y), .014f, Pal.GlowWarm, 6);
            }
            foreach (var r in HallPlan.Between(l))
                if (HallPlan.IsClosed(r)) Closed(k, r, body, cap);
                else Wall(k, r, body, cap, BetweenHeight(l, r));

            foreach (var z in l.rooms)
            {
                var def = Def(z, l.room.look);
                var r = HallPlan.Of(z);
                if (!Decor.Floor(root, l, z.room, r, r.yMax + HallPlan.Wall)) Floor(root, r, def.floor);
                float half = HallPlan.Doorway / 2;
                Face(k, r.xMin, z.door - half, r.yMax, 180, def.paint);
                Face(k, z.door + half, r.xMax, r.yMax, 180, def.paint);
                if (r.xMin > h.xMin + Edge) Face(k, r.yMin, r.yMax, r.xMin, 90, def.paint, SideHeight(l, r.xMin, true));
                if (r.xMax < h.xMax - Edge) Face(k, r.yMin, r.yMax, r.xMax, 270, def.paint, SideHeight(l, r.xMax, false));

                FrontOf(k, r, z.door, def.kind, body, cap, old ? Pal.WoodDark : club ? Frame(def.kind) : CasinoFrame(def.kind));
                k.Push(new Vector3(z.door, 0, h.yMin - HallPlan.Wall / 2));
                Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, old ? Pal.WoodDark : club ? Frame(def.kind) : CasinoFrame(def.kind), def.kind);
                if (def.kind is RoomKind.Vip or RoomKind.Stage) Shapes.DoorDrapes(k, HallPlan.Doorway, def.kind == RoomKind.Vip, l.room.look);
                k.Pop();
                Fixtures(k, z, def.kind, l.room.look);
                Shapes.RoomLevel(k, z, def.kind, Tycoon.Rooms.LevelOf(z));
                RoomStars.Build(root, z, def.kind);
                if (def.kind == RoomKind.SlotHall) SlotNeon(neon, z, casino ? Pal.GlowRed : Pal.GlowPink);
                if (def.kind == RoomKind.Vip && club) SlotNeon(neon, z, Pal.GlowPurple);
                if (def.kind == RoomKind.SecretEntrance) HatchView.Build(root, z);
                if (def.kind == RoomKind.Terrace) TerraceChain.Build(root, z);

                if (r.xMin > h.xMin + Edge || !HallPlan.HasShop(z)) continue;
                k.Push(new Vector3(h.xMin, 0, z.z), 270);
                Shapes.ShopWindow(k, HallPlan.Shop, RoomView.LowH, RoomView.T, old ? Pal.GreenDark : Pal.Gold);
                k.Pop();
            }
            Decor.Inner(k, l);
            Mats.Spawn("Rooms", k, root);
            if (!neon.Empty) ClubShell.Lit(Mats.Spawn("RoomNeon", neon, root, default, false));
        }

        /// 1. mekânın odaları (#986): her oda ön kenardaymış gibi çizilir, kendi kenarına döndürülür.
        static void Annexes(Transform root, LayoutData l)
        {
            var k = new MeshKit();
            var hall = Palette.Walls[l.room.wall];
            foreach (var z in l.rooms)
            {
                var p = HallPlan.Plain(z);
                var r = HallPlan.Of(p);
                var def = Def(z, l.room.look);
                float yaw = HallPlan.Yaw(z.edge);
                var turn = new GameObject("Room " + z.room).transform;
                turn.SetParent(root, false);
                turn.localRotation = Quaternion.Euler(0, yaw, 0);
                if (!Decor.Floor(turn, l, z.room, r, r.yMax + HallPlan.Wall)) Floor(turn, r, def.floor);

                k.Push(Vector3.zero, yaw);
                foreach (var w in HallPlan.DoorWall(l, z))
                {
                    Wall(k, w, Pal.BrickDark, Pal.PlasterDark);
                    Face(k, w.xMin, w.xMax, w.yMax, 0, hall);
                    Face(k, w.xMin, w.xMax, w.yMin, 180, def.paint);
                }
                FrontOf(k, r, p.door, def.kind, Pal.BrickDark, Pal.PlasterDark, Pal.WoodDark);
                k.Push(new Vector3(p.door, 0, r.yMax + HallPlan.Wall / 2));
                Shapes.RoomDoor(k, HallPlan.Doorway, HallPlan.Wall, Pal.WoodDark, def.kind);
                k.Pop();
                Shapes.RoomLevel(k, p, def.kind, Tycoon.Rooms.LevelOf(z));
                RoomStars.Build(turn, p, def.kind);
                if (HallPlan.HasShop(z))
                {
                    Shapes.TeaCounter(k, RoomFixtures.TeaCounter(p));
                    k.Push(new Vector3(-1.6f, 0, r.yMin), 180);
                    Shapes.ShopWindow(k, 1, Low, RoomView.T, Pal.GreenDark, small: true);
                    k.Pop();
                }
                k.Pop();
            }
            Decor.Inner(k, l);
            Mats.Spawn("Rooms", k, root);
        }

        /// Odanın salona bakan alçak duvarının üstü (#990): barda servis penceresi, VIP odada cam, kasa odası ile gizli girişte dolu duvar.
        /// Öbür odalarda duvar alçak kalır. Yalnız görüntüdür, yürüme yolu duvarın tabanından okunur.
        static void FrontOf(MeshKit k, Rect r, float door, RoomKind kind, Pal body, Pal cap, Pal frame)
        {
            if (kind is not (RoomKind.Bar or RoomKind.Kitchen or RoomKind.Vip or RoomKind.Vault or RoomKind.SecretEntrance)) return;
            var (left, right) = RoomFixtures.Sides(r, door);
            if (kind is RoomKind.Bar or RoomKind.Kitchen) Side(RoomFixtures.WindowSide(r, door)); // tek pencere, kapının geniş yanında
            else { Side(left); Side(right); }

            void Side((float a, float b) s)
            {
                float w = s.b - s.a;
                if (w < .5f) return;
                k.Push(new Vector3((s.a + s.b) / 2, 0, r.yMax + HallPlan.Wall / 2));
                if (kind is RoomKind.Bar or RoomKind.Kitchen) Shapes.ServingHatch(k, RoomFixtures.WindowWidth(s), Low, HallPlan.Wall, frame, kind == RoomKind.Kitchen);
                else if (kind == RoomKind.Vip) Shapes.GlassFront(k, w, Low, HallPlan.Wall, frame);
                else Shapes.ClosedFront(k, w, Low, HallPlan.Wall, body, cap);
                k.Pop();
            }
        }

        /// Kulüpte her odanın kapısı kendi malzemesinden.
        static Pal Frame(RoomKind kind) => kind switch { RoomKind.Vault => Pal.Steel, RoomKind.SecretEntrance => Pal.WoodDark, RoomKind.Vip => Pal.Steel, RoomKind.Stage => Pal.Gold, RoomKind.Bar => Pal.RedDark, RoomKind.Toilet => Pal.Steel, RoomKind.Office => Pal.WoodDark, RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Kitchen => Pal.Steel, _ => Pal.Black };

        /// Kumarhanede parlak altın çerçeve yalnız VIP ve Sahne içindir; hizmet odaları koyu ahşap veya fırçalanmış çelik kullanır (#733).
        static Pal CasinoFrame(RoomKind kind) => kind switch { RoomKind.Vip or RoomKind.Stage => Pal.Gold, RoomKind.Vault => Pal.Steel, RoomKind.Toilet => Pal.SteelDark, RoomKind.Bar or RoomKind.SecretEntrance => Pal.WoodDark, RoomKind.SlotHall => Pal.Charcoal, RoomKind.Security or RoomKind.CountRoom or RoomKind.LoadingDoor or RoomKind.Kitchen => Pal.SteelDark, _ => Pal.WoodDark };

        /// İki oda arasındaki duvarın yüksekliği (#733): tuvalet-bar arası tam perdelenir (1.96 m), tuvaletin öteki komşu duvarı yükselir (1.55 m).
        static float BetweenHeight(LayoutData l, Rect wall)
        {
            RoomZone left = null, right = null;
            foreach (var z in l.rooms)
            {
                var r = HallPlan.Of(z);
                if (Mathf.Abs(r.xMax - wall.xMin) < .06f) left = z;
                if (Mathf.Abs(r.xMin - wall.xMax) < .06f) right = z;
            }
            if (left == null || right == null) return Low;
            bool barToilet = left.Is(RoomKind.Toilet) && right.Is(RoomKind.Bar) || left.Is(RoomKind.Bar) && right.Is(RoomKind.Toilet);
            if (barToilet) return 1.96f;
            if (left.Is(RoomKind.Toilet) || right.Is(RoomKind.Toilet)) return 1.55f;
            return Low;
        }
        /// Bir odanın sol/sağ iç yüzünün yüksekliği, yaslandığı Between duvarıyla aynıdır.
        static float SideHeight(LayoutData l, float x, bool leftEdge)
        {
            foreach (var w in HallPlan.Between(l))
                if (!HallPlan.IsClosed(w) && Mathf.Abs((leftEdge ? w.xMax : w.xMin) - x) < .06f) return BetweenHeight(l, w);
            return Low;
        }

        /// Odayla gelen sabit parçalar; yerlerini RoomFixtures söyler.
        static void Fixtures(MeshKit k, RoomZone z, RoomKind kind, int look)
        {
            if (kind == RoomKind.Vault)
            {
                Shapes.VaultDoor(k, RoomFixtures.DoorLeaf(z, .16f));
                Shapes.DepositBoxes(k, RoomFixtures.Boxes(z));
                if (RoomFixtures.CountingTable(z) is { } table)
                {
                    Shapes.CountingTable(k, table);
                    Shapes.OverheadCamera(k, table);
                }
                Shapes.SecurityCamera(k, RoomFixtures.Camera(z), HallPlan.Of(z).center);
            }
            else if (kind == RoomKind.Office) Shapes.OfficeFurniture(k, z);
            else if (kind == RoomKind.Kitchen) Shapes.KitchenFurniture(k, z);
            else if (kind == RoomKind.LoadingDoor) Shapes.LoadingInside(k, z);
            else if (kind == RoomKind.CountRoom)
            {
                Shapes.CountDesk(k, RoomFixtures.CountDesk(z));
                Shapes.CashBelt(k, RoomFixtures.CashBelt(z));
            }
            else if (kind == RoomKind.Terrace) Shapes.Viewer(k, RoomFixtures.Viewer(z), look);
            else if (kind == RoomKind.SecretEntrance)
            {
                Shapes.BookcaseDoor(k, RoomFixtures.DoorLeaf(z, .24f));
                Shapes.SmugglerCrates(k, RoomFixtures.Crates(z));
            }
            else if (kind == RoomKind.Vip)
            {
                if (RoomFixtures.Sofa(z) is { } sofa) Shapes.VipSofa(k, sofa, look);
                if (RoomFixtures.Drinks(z) is { } drinks) Shapes.VipDrinks(k, drinks, look);
                foreach (int e in new[] { -1, 1 })
                {
                    var post = RoomFixtures.Post(z, e);
                    Shapes.GoldPost(k, post, new Vector2(z.door + e * HallPlan.Doorway / 2 - post.x, HallPlan.Of(z).yMax - post.y), look);
                    Shapes.GlobeLamp(k, RoomFixtures.Lamp(z, e), look);
                }
            }
        }

        /// Slot salonunun duvar dibini ve kapısını dolanan boru: kulüpte pembe, kumarhanede kırmızı.
        static void SlotNeon(MeshKit k, RoomZone z, Pal glow)
        {
            var r = HallPlan.Of(z);
            const float y = Low - .06f, off = .035f;
            float a = z.door - HallPlan.Doorway / 2, b = z.door + HallPlan.Doorway / 2, x0 = r.xMin + off, x1 = r.xMax - off, z0 = r.yMin + off, z1 = r.yMax - off;
            k.Tube(new[] { new Vector3(a - .1f, y, z1), new(x0, y, z1), new(x0, y, z0), new(x1, y, z0), new(x1, y, z1), new(b + .1f, y, z1) }, .018f, glow, 6);
            foreach (float at in new[] { r.yMax - .02f, r.yMax + HallPlan.Wall + .02f }) k.Tube(new[] { new Vector3(a - .03f, .05f, at), new(a - .03f, 2.02f, at), new(b + .03f, 2.02f, at), new(b + .03f, .05f, at) }, .018f, glow, 6);
        }

        static void Wall(MeshKit k, Rect r, Pal body, Pal cap, float height = Low)
        {
            var c = new Vector3(r.center.x, 0, r.center.y);
            k.Box(c + Vector3.up * (height / 2), new Vector3(r.width, height, r.height), body, .008f);
            k.Box(c + Vector3.up * (height + .008f), new Vector3(r.width, .02f, r.height), cap, .006f);
            if (height > Low + .1f)
            {
                k.Box(c + Vector3.up * .06f, new Vector3(r.width + .024f, .12f, r.height), Pal.WoodBlack, .006f);
                k.Box(c + Vector3.up * .82f, new Vector3(r.width + .022f, .04f, r.height), cap, .005f);
            }
        }

        /// Duvarın boyalı yüzü. from..to yüzün uzandığı aralık, at yüzün yeri; yaw 0: +z'ye, 90: +x'e bakar.
        static void Face(MeshKit k, float from, float to, float at, float yaw, Pal paint, float height = Low)
        {
            if (to - from < .02f) return;
            bool along = yaw is 0 or 180;
            k.Push(along ? new Vector3((from + to) / 2, 0, at) : new Vector3(at, 0, (from + to) / 2), yaw);
            k.Box(new Vector3(0, height / 2 - .02f, -.005f), new Vector3(to - from, height - .05f, .02f), paint, .004f);
            k.Pop();
        }

        /// Alınmamış yer: üstü tahtayla kapatılmış.
        static void Closed(MeshKit k, Rect r, Pal body, Pal cap)
        {
            Wall(k, r, body, cap);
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
