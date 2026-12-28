using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Ara sahnenin eşyası: tadilattan önceki döküntü ve işçilerin takımları. Dükkânda yoktur, kaydedilmez.
    /// Odanın ölçüsüne göre dizilir, bu yüzden her mekânda çalışır.
    static class IntroProps
    {
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        /// Odayı bakımsız gösterir: kirli zemin ve duvar, moloz, devrik sandalyeler, örtülü eşya, kopuk tahtalar.
        public static GameObject Mess(LayoutData hall)
        {
            var root = new GameObject("IntroMess");
            float w = hall.room.w / 2, d = hall.room.d / 2;
            var dice = new System.Random(11);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

            // kir: zeminde üst üste lekeler, iki arka duvarda akıntı izleri
            Stain(root, new[] { V(-w, .011f, -d), V(-w, .011f, d), V(w, .011f, d), V(w, .011f, -d) }, .34f);
            int stains = Max(6, RoundToInt(w * d * 4 / 9));
            for (int i = 0; i < stains; i++) Blot(root, new Vector2(R(-w + 1, w - 1), R(-d + 1, d - 1)), R(.4f, 1), .014f + i * .0006f, R(.12f, .26f));
            foreach (int wall in new[] { 0, 1 })
            {
                var (pos, rot) = World.I.WallFrame(wall);
                float half = World.I.WallLength(wall) / 2;
                Vector3 At(float x, float y) => pos + rot * V(x, y, -.03f);
                Stain(root, new[] { At(-half, 0), At(-half, World.WallH), At(half, World.WallH), At(half, 0) }, .2f);
                for (float x = -half + R(.3f, .8f); x < half - .4f; x += R(.7f, 1.5f))
                {
                    float wide = R(.12f, .3f), low = R(.7f, 1.9f);
                    Stain(root, new[] { At(x, low), At(x, World.WallH), At(x + wide, World.WallH), At(x + wide * .8f, low) }, R(.14f, .26f));
                }
            }

            // moloz ve kopuk tahtalar
            var junk = new MeshKit();
            int piles = Clamp(RoundToInt(w * d * 4 / 22), 3, 8);
            for (int i = 0; i < piles; i++)
            {
                float a = (i + .4f) * 2 * PI / piles;
                Rubble(junk, V(Cos(a) * w * .58f, 0, Sin(a) * d * .6f), R(.75f, 1.15f), dice);
            }
            for (int i = 0; i < piles + 2; i++) Board(junk, V(R(-w + 1.3f, w - 1), .02f + i * .012f, R(-d + 1, d - 1)), Quaternion.Euler(0, R(0, 180), R(-1, 1)), R(1, 1.7f), i);
            for (int i = 0; i < 4; i++) Board(junk, V(w - .32f - i * .03f, .92f, -d * .35f + i * .27f), Quaternion.Euler(0, R(-4, 4), 78 + i * 2), 1.9f, i); // doğu duvarına yaslı
            if (hall.room.look == 1) for (int i = 0; i < 2; i++) Board(junk, V(w * .4f, 2.32f, d - .09f - i * .03f), Quaternion.Euler(0, 0, i == 0 ? 19 : -16) * Quaternion.Euler(-90, 0, 0), 1.6f, i); // eski odanın penceresine çakılı
            Mats.Spawn("Junk", junk, root.transform);

            // örtülü eşya
            var sheets = new MeshKit();
            Sheet(sheets, V(-w * .55f, 0, d - .75f), 14, V(.95f, .95f, .5f), Pal.PlasterDark);
            Sheet(sheets, V(w - .8f, 0, d * .28f), -12, V(.55f, .72f, .6f), Pal.BeigeDark);
            Mats.Spawn("Sheets", sheets, root.transform);

            // devrik sandalyeler ve sandıklar oyunun kendi eşyalarıdır
            Fallen(root, "chair", V(-w * .12f, .2f, -d * .1f), Quaternion.Euler(0, 35, 90));
            Fallen(root, "chair", V(w * .3f, .2f, -d * .52f), Quaternion.Euler(90, 200, 0));
            Fallen(root, "chair", V(w * .16f, .2f, d * .12f), Quaternion.Euler(0, 140, -90));
            Fallen(root, "crate", V(w * .08f, .25f, -d * .3f), Quaternion.Euler(0, 60, 90));

            for (int i = 0; i < piles * 2; i++)
            {
                var k = new MeshKit();
                Shapes.Litter(k, i % Litter.Kinds);
                var g = Mats.Spawn("Litter", k, root.transform, V(R(-w + .9f, w - .8f), 0, R(-d + .8f, d - .8f)));
                g.transform.localRotation = Quaternion.Euler(0, R(0, 360), 0);
            }
            return root;
        }

        /// İşçilerin takımları: merdiven, boya kovaları, takım çantası.
        public static GameObject Tools(float ladderX, float wallZ)
        {
            var k = new MeshKit();
            // merdiven kuzey duvarına yaslı
            Ladder(k, V(ladderX, 0, wallZ - .72f), 17);
            Bucket(k, V(ladderX - .75f, 0, wallZ - .6f), Pal.Cream);
            Bucket(k, V(ladderX - 1.05f, 0, wallZ - .95f), Pal.GreenDark);
            ToolBox(k, V(ladderX + .8f, 0, wallZ - .75f), 24);
            return Mats.Spawn("IntroTools", k, null);
        }

        // ---------- yarım kalan tadilat (#962) ----------
        /// Bugün alınan tadilatların takımları: duvara merdiven ve boya kutuları, zemine tahta, tesisata boru, elektriğe kablo.
        /// Her parça arka iki duvarın dibinde boş yer arar, bulamazsa konmaz. spots: zeminde kaplanan yerler.
        public static GameObject Works(World w, RenovationKind[] kinds, List<Obb> spots)
        {
            var root = new GameObject("WorkTools");
            root.transform.SetParent(w.transform, false);
            var k = new MeshKit();
            bool Has(RenovationKind kind) => System.Array.IndexOf(kinds, kind) >= 0;
            float north = w.WallLength(0) / 2, east = w.WallLength(1) / 2;

            // duvarın kendi ekseni: x duvar boyunca, -z odaya doğru
            void Put(int wall, float u, float wide, float deep, System.Action draw, bool tall = false)
            {
                if (!Free(w, wall, u, new Vector2(wide, deep), tall, spots, out var spot, out float at)) return;
                spots.Add(spot);
                var (pos, rot) = w.WallFrame(wall);
                k.Push(pos + rot * V(at, 0, 0), rot);
                draw();
                k.Pop();
            }

            bool walls = Has(RenovationKind.Walls), paint = Has(RenovationKind.Paint);
            if (walls || paint || Has(RenovationKind.Electricity)) Put(0, north * .1f, .62f, .6f, () => Ladder(k, V(0, 0, -.55f), 12.5f), true);
            if (walls || paint)
            {
                Pal colour = Palette.RoomWalls[w.data.room.wall];
                Put(0, north * .1f - .9f, .72f, .42f, () => { Bucket(k, V(-.18f, 0, -.2f), paint ? colour : Pal.Cream); Bucket(k, V(.17f, 0, -.25f), Pal.Cream); });
                Put(1, -east * .3f, .72f, .42f, () => { Bucket(k, V(-.17f, 0, -.25f), Pal.Cream); Bucket(k, V(.18f, 0, -.2f), paint ? colour : Pal.Cream); });
            }
            if (Has(RenovationKind.Electricity)) Put(0, north * .5f, .5f, .45f, () => Reel(k, V(0, 0, -.22f)));
            if (Has(RenovationKind.Water)) Put(1, east * .3f, 1.5f, .3f, () => { for (int i = 0; i < 3; i++) { float z = i == 2 ? -.13f : -.09f - i * .08f, y = i == 2 ? .1f : .035f; k.Rod(V(-.68f, y, z), V(.68f, y, z), .034f, i == 1 ? Pal.Steel : Pal.GoldDark, 10); } });
            if (Has(RenovationKind.Floor))
            {
                Put(1, 0, 1.6f, .4f, () => { for (int i = 0; i < 5; i++) Board(k, V(i % 2 * .05f, .016f + i * .03f, -.2f), Quaternion.Euler(0, (i % 3 - 1) * 2, 0), 1.45f, 1); });
                Bare(k, HallPlan.Hall(w.data));
            }
            Put(0, north * .1f + .85f, .62f, .4f, () => ToolBox(k, V(0, 0, -.2f), 8));
            Mats.Spawn("Tools", k, root.transform);
            return root;
        }

        /// Duvar dibinde u'ya en yakın boş yer: eşyaya, koltuğa, kapıya ve oda geçidine değmez, önünde yürünecek yer kalır.
        static bool Free(World w, int wall, float u, Vector2 size, bool tall, List<Obb> spots, out Obb spot, out float at)
        {
            var (pos, rot) = w.WallFrame(wall);
            float end = w.WallLength(wall) / 2 - size.x / 2 - .15f, yaw = rot.eulerAngles.y;
            for (int i = 0; i < 200; i++)
            {
                at = u + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .15f;
                if (at < -end || at > end) continue;
                spot = Obb.Of(new Vector2(pos.x, pos.z), yaw, new Vector2(at, -size.y / 2 - .02f), size);
                if (Clear(w, wall, spot, at, size, tall, spots)) return true;
            }
            (spot, at) = (default, 0);
            return false;
        }
        static bool Clear(World w, int wall, Obb spot, float at, Vector2 size, bool tall, List<Obb> spots)
        {
            const float gap = -.08f;
            foreach (var s in spots) if (spot.Overlaps(s, gap)) return false;
            if (spot.Overlaps(Obb.Of(new Vector2(-w.data.room.w / 2 + .6f, 0), 0, Vector2.zero, new Vector2(1.2f, World.DoorWidth + .4f)), 0)) return false;
            foreach (var z in w.data.rooms) if (spot.Overlaps(HallPlan.Way(w.data, z), 0)) return false;
            foreach (var p in w.items.Values)
            {
                if (p.def.wall)
                {
                    // merdiven tablonun ve neonun önüne yaslanmaz
                    if (tall && p.data.host == -wall - 1 && Abs(p.data.u - at) < World.WallHalf(p.data).x + size.x / 2) return false;
                    continue;
                }
                if (!p.def.flat && spot.Overlaps(p.Footprint, gap)) return false;
                foreach (var s in p.seats)
                    if (spot.Contains(new Vector2(s.Pos.x, s.Pos.z), .3f) || spot.Contains(s.Behind, .3f)) return false;
            }
            for (int i = -1; i <= 1; i++) if (!w.nav.IsFree(spot.c + spot.ax * (i * size.x / 2) - spot.ay * (size.y / 2 + .3f))) return false;
            return true;
        }

        /// Yeni zeminde daha kapatılmamış yerler: altındaki koyu tahta görünür. Halının altında kalacak kadar incedir.
        static void Bare(MeshKit k, Rect hall)
        {
            var dice = new System.Random(29);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector2(Lerp(hall.xMin, hall.xMax, i % 2 == 0 ? R(.22f, .38f) : R(.62f, .78f)), Lerp(hall.yMin, hall.yMax, i < 2 ? R(.2f, .36f) : R(.64f, .8f)));
                for (int row = 0; row < 4; row++)
                {
                    float wide = R(.7f, 1.3f);
                    k.Box(V(c.x + R(-.18f, .18f), .003f, c.y + (row - 1.5f) * .19f), V(wide, .005f, .18f), row % 2 == 0 ? Pal.SlabBrown : Pal.WoodBlack, .001f);
                }
            }
        }

        // ---------- parçalar ----------
        /// at: ayağının yeri. lean: duvara yatışı, derece.
        static void Ladder(MeshKit k, Vector3 at, float lean)
        {
            k.Push(at, Quaternion.Euler(lean, 0, 0));
            foreach (int s in new[] { -1, 1 }) k.Box(V(s * .25f, 1.2f, 0), V(.06f, 2.4f, .05f), Pal.Yellow, .01f);
            for (int i = 0; i < 8; i++) k.Box(V(0, .22f + i * .28f, 0), V(.46f, .04f, .05f), Pal.GoldDark, .008f);
            k.Pop();
        }

        static void ToolBox(MeshKit k, Vector3 at, float yaw)
        {
            k.Push(at, yaw);
            k.Box(V(0, .13f, 0), V(.5f, .24f, .26f), Pal.RedDark, .02f);
            k.Rod(V(-.17f, .3f, 0), V(.17f, .3f, 0), .018f, Pal.Iron);
            foreach (int s in new[] { -1, 1 }) k.Box(V(s * .17f, .27f, 0), V(.03f, .08f, .04f), Pal.Iron, .005f);
            k.Pop();
        }

        /// Kablo makarası, yan yatmış.
        static void Reel(MeshKit k, Vector3 at)
        {
            k.Push(at);
            foreach (float y in new[] { .015f, .235f }) k.Cylinder(V(0, y, 0), .2f, .03f, Pal.WoodMid, 20);
            k.Cylinder(V(0, .125f, 0), .15f, .19f, Pal.Black, 20);
            k.Pop();
        }

        static void Rubble(MeshKit k, Vector3 at, float size, System.Random dice)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            k.Push(at, R(0, 360), size);
            float turn = R(0, 6);
            k.Ellipsoid(V(0, 0, 0), V(.58f, .2f, .48f), (a, _) => Sin(a * Deg2Rad * 5 + turn) > .3f ? Pal.SlabBrown : Pal.BeigeDark, (a, q) => 1 + .22f * Sin(a * Deg2Rad * 3 + turn) + .12f * Sin(a * Deg2Rad * 7 + q * .05f), 20, 8, 20);
            for (int i = 0; i < 22; i++)
            {
                float a = R(0, 6.28f), r = R(.05f, .72f);
                k.Push(V(Cos(a) * r, .05f + (1 - r) * .2f, Sin(a) * r * .8f), Quaternion.Euler(R(-28, 28), R(0, 180), R(-28, 28)));
                bool brick = i % 3 != 0;
                k.Box(Vector3.zero, brick ? V(.2f, .08f, .1f) : V(R(.1f, .24f), R(.05f, .1f), R(.1f, .2f)), brick ? i % 2 == 0 ? Pal.Brick : Pal.BrickDark : Pal.Plaster, .008f);
                k.Pop();
            }
            k.Pop();
        }

        static void Board(MeshKit k, Vector3 at, Quaternion turn, float length, int i)
        {
            k.Push(at, turn);
            k.Box(Vector3.zero, V(length, .028f, .17f), i % 3 == 0 ? Pal.WoodDark : i % 3 == 1 ? Pal.WoodMid : Pal.SlabBrown, .006f);
            foreach (int s in new[] { -1, 1 }) k.Cylinder(V(s * (length / 2 - .09f), .012f, .03f), .012f, .012f, Pal.Iron, 8, .002f);
            k.Pop();
        }

        /// Altındaki eşyanın hacmini belli eden toz örtüsü: köşeli bir tümsek, etekleri dalgalı.
        static void Sheet(MeshKit k, Vector3 at, float yaw, Vector3 half, Pal cloth)
        {
            k.Push(at, yaw);
            float Box(float a, float p)
            {
                float c = Abs(Cos(a * Deg2Rad)), s = Abs(Sin(a * Deg2Rad)), up = Clamp01(-p / 90 + .25f);
                float square = 1 / Pow(Pow(c, 5) + Pow(s, 5), .2f), flat = 1 / Pow(Pow(Abs(Cos(p * Deg2Rad)), 5) + Pow(Abs(Sin(p * Deg2Rad)), 5), .2f);
                return square * flat * (1 + up * .09f * Sin(a * Deg2Rad * 11));
            }
            k.Ellipsoid(V(0, half.y * .42f, 0), V(half.x * .82f, half.y * .52f, half.z * .82f), (a, p) => p < 35 && Sin(a * Deg2Rad * 11) > .55f ? Pal.BeigeDark : cloth, Box, 44, 16, 60);
            k.Pop();
        }

        static void Bucket(MeshKit k, Vector3 at, Pal paint)
        {
            k.Push(at);
            k.Lathe(new[] { new Vector2(0, 0), new(.1f, 0), new(.125f, .22f), new(.135f, .225f), new(.12f, .22f), new(.116f, .19f), new(0, .19f) }, 18, (i, _) => i >= 5 ? paint : Pal.Zinc);
            k.Pop();
        }

        static void Fallen(GameObject root, string type, Vector3 at, Quaternion turn)
        {
            var d = Catalog.Get(type).NewData();
            if (type == "chair") (d.colA, d.colB) = (8, 1); // solmuş deri, orta kahve
            var b = Catalog.Build(d);
            Mats.Spawn(type, b.mesh, b.subs, root.transform, at).transform.localRotation = turn;
        }

        // ---------- yarı saydam kir ----------
        static readonly Color Grime = new(.17f, .12f, .08f);

        internal static void Stain(GameObject root, Vector3[] corners, float alpha) => Film(root, corners, new[] { 0, 1, 2, 0, 2, 3 }, alpha);

        internal static void Blot(GameObject root, Vector2 at, float radius, float y, float alpha)
        {
            const int n = 22;
            var v = new Vector3[n + 1];
            var t = new int[n * 3];
            v[0] = V(at.x, y, at.y);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * PI / n, r = radius * (1 + .16f * Sin(a * 3 + at.x) + .1f * Sin(a * 5 + at.y));
                v[i + 1] = V(at.x + Cos(a) * r, y, at.y + Sin(a) * r);
                t[i * 3] = 0;
                t[i * 3 + 1] = (i + 1) % n + 1;
                t[i * 3 + 2] = i + 1;
            }
            Film(root, v, t, alpha);
        }

        static void Film(GameObject root, Vector3[] v, int[] t, float alpha)
        {
            var mesh = new Mesh { name = "Grime", vertices = v, triangles = t };
            mesh.RecalculateBounds();
            var g = new GameObject("Grime");
            g.transform.SetParent(root.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Overlay;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(Grime.r, Grime.g, Grime.b, alpha));
            r.SetPropertyBlock(block);
        }
    }
}
