using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Dükkân yüzü (#930): kapının yanında sıranın üstünü örten kanopi, öbür yanında camekân vitrin. Yalnız görüntüdür.
    /// Ön yüz yenilenince gelir. Kanopinin çatısı saydam, vitrin alçaktır: arkasındaki masalar görünür.
    public class Shopfront : MonoBehaviour
    {
        /// Kanopinin sıra boyunca başladığı ve bittiği yer (kapının ortasından), kapı duvarından taşması ve yüksekliği.
        public const float From = 1.72f, High = 2.2f;
        static readonly float[] ends = { 4.4f, 6.95f, 6.95f }, deeps = { .98f, 1.3f, 1.3f };
        public static float End(int tier) => ends[Mathf.Clamp(tier, 1, 3) - 1];
        public static float Deep(int tier) => deeps[Mathf.Clamp(tier, 1, 3) - 1];
        /// Vitrinin ortası, eni ve taşması. Kahvehanede kapıyla dükkânın köşesi arasına sığar.
        public static (float at, float wide, float deep) Case(int tier) => tier switch { 1 => (-1.68f, .96f, .34f), 2 => (-3.1f, 2.1f, .42f), _ => (-3.25f, 2.5f, .5f) };

        public int Tier { get; private set; }
        public Poster Shown { get; private set; }
        GameObject sheet, shine, bulletObj, shutterObj, curtainObj;
        Mesh sheetMesh, shineMesh;
        Material light;
        float check, curtainT;
        bool shownBullets, shownShutter;

        /// Kapı duvarının önüne kurar. free: kapı öne taşan dükkândadır, kanopinin arkasında duvar yoktur.
        public static Shopfront Of(Transform root, LayoutData l, HallState fix)
        {
            int tier = l.room.look == 1 ? 1 : l.room.look == ClubVenue.Look ? 2 : l.room.look == CasinoVenue.Look ? 3 : 0;
            if (tier == 0 || fix == null || !(tier == 1 ? fix.paint : fix.front)) return null;
            var g = new GameObject("Shopfront");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(HallPlan.DoorX(l) - RoomView.T, 0, 0);
            var s = g.AddComponent<Shopfront>();
            s.Tier = tier;
            var style = Branding.Current;
            var canopy = new MeshKit();
            Shapes.Canopy(canopy, tier, HallPlan.DoorX(l) < -l.room.w / 2, style, Name(tier, style));
            Mats.Spawn("Canopy", canopy, g.transform);
            var window = new MeshKit();
            Shapes.ShopWindow(window, tier, style);
            Mats.Spawn("ShopWindow", window, g.transform);
            s.Shine();
            s.RefreshMafia();
            s.Step();
            return s;
        }
        /// Oyuncunun verdiği ad; yoksa mekânın adı. Kahvehane arka odasını tabelada söylemez.
        static string Name(int tier, HouseStyle style) => (style.sign != "" ? style.sign : tier == 1 ? "Tea House" : VenueDefs.Of(tier).name).ToUpperInvariant();

        /// Sıradaki bu kişi kanopinin altında mı?
        public bool Covers(Vector3 spot) => spot.z > From && spot.z < End(Tier);

        // ---------- vitrinden kaldırıma düşen ışık ----------
        void Shine()
        {
            var (at, wide, deep) = Case(Tier);
            const int n = 16;
            var points = new Vector3[n * 2 + 2]; var colours = new Vector2[points.Length]; var tris = new int[n * 6];
            // kenarları eriyen yarım elips: ortası vitrinin dibinde
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n;
                var edge = new Vector3(-deep - Mathf.Sin(a) * 1.25f, 0, at + Mathf.Cos(a) * (wide / 2 + .5f));
                points[i * 2] = new Vector3(-deep * .6f, 0, at + Mathf.Cos(a) * wide * .3f); points[i * 2 + 1] = edge;
                colours[i * 2] = new Vector2(0, .5f); colours[i * 2 + 1] = new Vector2(1, .5f);
                if (i == n) break;
                int k = i * 2;
                (tris[i * 6], tris[i * 6 + 1], tris[i * 6 + 2], tris[i * 6 + 3], tris[i * 6 + 4], tris[i * 6 + 5]) = (k, k + 1, k + 2, k + 2, k + 1, k + 3);
            }
            shineMesh = new Mesh { name = "WindowShine", vertices = points, uv = colours, triangles = tris };
            shineMesh.RecalculateNormals();
            light = Instantiate(Mats.Overlay);
            var fade = new Texture2D(32, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 32; x++) { float f = 1 - x / 31f; fade.SetPixel(x, 0, new Color(1, 1, 1, f * f)); }
            fade.Apply(false, true);
            light.mainTexture = fade;
            shine = new GameObject("WindowShine");
            shine.transform.SetParent(transform, false);
            shine.transform.localPosition = Vector3.up * .025f;
            shine.AddComponent<MeshFilter>().sharedMesh = shineMesh;
            var r = shine.AddComponent<MeshRenderer>();
            (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows) = (light, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            var c = Palette.Get(Tier == 2 ? Pal.GlowPink : Pal.GlowWarm);
            light.SetColor("_BaseColor", new Color(c.r, c.g, c.b, Tier == 2 ? .42f : .6f));
            shine.SetActive(false);
        }

        void Update()
        {
            if (curtainObj)
            {
                bool closed = Game.I?.Find<MafiaRetaliation>()?.ShowShutterClosed == true;
                curtainT = Mathf.MoveTowards(curtainT, closed ? 1f : 0f, Time.unscaledDeltaTime * 5.5f);
                curtainObj.SetActive(curtainT > .02f);
                var (_, wide, _) = Case(Tier);
                curtainObj.transform.localScale = new Vector3(wide / 2.04f, Mathf.Max(.05f, curtainT), 1f);
            }
            if (Time.unscaledTime < check) return;
            check = Time.unscaledTime + .5f;
            Step();
        }
        internal void Step()
        {
            bool dark = Mood.I && !Mood.I.day;
            if (shine.activeSelf != dark) shine.SetActive(dark);
            RefreshMafia();
            if (Tier != 2) return;
            var tonight = Game.I?.Find<NightPoster>()?.Data.tonight ?? Poster.None;
            if (sheet && tonight == Shown) return;
            Shown = tonight;
            Kill(sheet); Kill(sheetMesh);
            var k = new MeshKit();
            Shapes.WindowPoster(k, tonight);
            sheetMesh = k.ToMesh("WindowPoster", out var subs);
            var (at, _, deep) = Case(2);
            sheet = Mats.Spawn("WindowPoster", sheetMesh, subs, transform, new Vector3(-deep + .1f, .93f, at), false);
            sheet.transform.localRotation = Quaternion.Euler(0, 90, 0);
        }

        void RefreshMafia()
        {
            var mafia = Game.I?.Find<MafiaRetaliation>()?.Data;
            bool bullets = mafia is { bulletHoles: true, armoredGlass: false };
            bool shutter = mafia is { steelShutter: true };
            var (at, wide, deep) = Case(Tier);
            float sill = Tier == 1 ? .5f : .42f, top = Tier == 1 ? 1.16f : 1.46f;
            float sx = wide / 2.04f;

            if (bullets != shownBullets)
            {
                shownBullets = bullets;
                Kill(bulletObj); bulletObj = null;
                if (bullets && ModelFile.Get("bulletglass") is { } mf)
                {
                    var k = new MeshKit();
                    k.Model(mf, n => Enum.TryParse<Pal>(n, out var p) ? p : Pal.Gold);
                    bulletObj = Mats.Spawn("BulletGlass", k, transform, new Vector3(-deep - .015f, sill, at), false);
                    bulletObj.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    bulletObj.transform.localScale = new Vector3(sx, (top - sill) / 1.02f, 1f);
                }
            }
            if (shutter != shownShutter)
            {
                shownShutter = shutter;
                Kill(shutterObj); shutterObj = null;
                Kill(curtainObj); curtainObj = null;
                if (shutter)
                {
                    if (ModelFile.Get("steelshutter") is { } sf)
                    {
                        var k = new MeshKit();
                        k.Model(sf, n => Enum.TryParse<Pal>(n, out var p) ? p : Pal.Steel);
                        shutterObj = Mats.Spawn("SteelShutter", k, transform, new Vector3(-deep - .03f, 0, at), false);
                        shutterObj.transform.localRotation = Quaternion.Euler(0, 90, 0);
                        shutterObj.transform.localScale = new Vector3(sx, top / 1.48f, 1f);
                    }
                    if (ModelFile.Get("shuttercurtain") is { } cf)
                    {
                        var k = new MeshKit();
                        k.Model(cf, n => Enum.TryParse<Pal>(n, out var p) ? p : Pal.Steel);
                        curtainObj = Mats.Spawn("ShutterCurtain", k, transform, new Vector3(-deep - .03f, 0, at), false);
                        curtainObj.transform.localRotation = Quaternion.Euler(0, 90, 0);
                        curtainObj.transform.localScale = new Vector3(sx, .05f, 1f);
                        curtainObj.SetActive(false);
                    }
                }
            }
        }

        void OnDestroy() { Kill(sheetMesh); Kill(shineMesh); Kill(bulletObj); Kill(shutterObj); Kill(curtainObj); if (light) { Kill(light.mainTexture); Kill(light); } }
        static void Kill(UnityEngine.Object o)
        {
            if (!o) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}

namespace Casino
{
    using Casino.Tycoon;

    /// Kanopi ve vitrin. Eksenler: kapı duvarının dış yüzü x = 0, -x sokak, +z sıranın uzadığı yan.
    public static partial class Shapes
    {
        internal static void Canopy(MeshKit k, int tier, bool free, HouseStyle style, string name)
        {
            float a = Shopfront.From, b = Shopfront.End(tier), deep = Shopfront.Deep(tier), y = Shopfront.High, mid = (a + b) / 2, len = b - a;
            var frame = tier == 1 ? Pal.WoodDark : tier == 2 ? Pal.Black : Pal.Gold;
            float bar = tier == 1 ? .05f : .06f, drop = .16f; // çatı sokağa doğru biraz iner
            // çatı: çıtalar ve arasındaki saydam örtü
            int ribs = tier == 1 ? 4 : 6;
            for (int i = 0; i <= ribs; i++)
            {
                float z = Mathf.Lerp(a, b, i / (float)ribs);
                k.Rod(V(0, y + drop, z), V(-deep, y, z), bar * .4f, frame, 6);
            }
            foreach (int e in new[] { -1, 1 }) k.GlassPane(V(-deep / 2, y + drop / 2 + e * .004f, mid), V(deep, -drop, 0) * e, V(0, 0, len));
            k.Box(V(-.02f, y + drop, mid), V(bar, bar, len + bar), frame, .008f);
            foreach (float z in new[] { a, b })
            {
                Post(k, tier, V(-deep, 0, z), y, frame);
                if (free) Post(k, tier, V(-.04f, 0, z), y + drop, frame);
                else k.Rod(V(0, y - .32f, z), V(-.42f, y + .06f, z), .018f, frame, 6);
            }
            if (tier > 1) Post(k, tier, V(-deep, 0, mid), y, frame);
            Fascia(k, tier, V(-deep, y, mid), len, style, name);
        }

        static void Post(MeshKit k, int tier, Vector3 at, float high, Pal frame)
        {
            k.Push(at);
            if (tier == 3)
            {
                k.Box(V(0, .07f, 0), V(.2f, .14f, .2f), Pal.Gold, .015f);
                k.Cylinder(V(0, .12f, 0), .05f, high - .2f, Pal.Cream, 12, .008f);
                k.Box(V(0, high - .06f, 0), V(.17f, .09f, .17f), Pal.Gold, .02f);
            }
            else
            {
                k.Box(V(0, .03f, 0), V(.13f, .06f, .13f), frame, .01f);
                k.Rod(V(0, .04f, 0), V(0, high, 0), .026f, frame, 8);
            }
            k.Pop();
        }

        /// Kanopinin sokağa bakan alnı: mekânın adı ve lambaları.
        static void Fascia(MeshKit k, int tier, Vector3 at, float len, HouseStyle style, string name)
        {
            k.Push(at, 90); // -z sokağa bakar, x sıranın tersine
            float high = tier == 1 ? .22f : tier == 2 ? .28f : .34f;
            k.Box(V(0, 0, 0), V(len + .1f, high, .06f), tier == 1 ? Pal.WoodDark : tier == 2 ? Pal.Black : Pal.WallVelvet, .012f);
            if (tier == 1)
            {
                // kısa, dilimli kumaş etek
                var cloth = style.awning > 0 ? Branding.At(Branding.Awnings, style.awning).colour : Pal.RedDark;
                int teeth = 12;
                for (int i = 0; i < teeth; i++)
                    k.Ellipsoid(V((i - (teeth - 1) / 2f) * len / teeth, -high / 2 - .01f, -.01f), V(len / teeth / 2, .075f, .014f), i % 2 == 0 ? cloth : Pal.Cream, 10, 6);
            }
            if (tier == 3)
                foreach (int e in new[] { -1, 1 }) k.Box(V(0, e * high / 2, -.01f), V(len + .16f, .045f, .1f), Pal.Gold, .01f);
            var glow = style.sign != "" ? Branding.At(Branding.Neons, style.neon).colour : tier == 2 ? Pal.GlowPink : Pal.GlowWarm;
            Letters(k, name, V(0, 0, -.05f), len - .5f, tier == 1 ? .15f : .21f, style.font, glow);
            var old = k.S;
            k.S = Sub.Glow;
            if (tier == 2)
                foreach (int e in new[] { -1, 1 }) k.Rod(V(-len / 2, e * .12f, -.04f), V(len / 2, e * .12f, -.04f), .012f, Pal.GlowPurple, 6);
            else
            {
                int n = tier == 1 ? 5 : 22; // kahvehanede birkaç çıplak ampul, kumarhanede sıra sıra
                for (int i = 0; i < n; i++)
                    k.Ellipsoid(V((i - (n - 1) / 2f) * len / n, tier == 1 ? -.2f : -high / 2, tier == 1 ? .1f : -.07f), Vector3.one * (tier == 1 ? .035f : .024f), Pal.GlowWarm, 8, 6);
            }
            k.S = old;
            k.Pop();
        }

        // ---------- vitrin ----------
        internal static void ShopWindow(MeshKit k, int tier, HouseStyle style)
        {
            var (at, w, d) = Shopfront.Case(tier);
            float sill = tier == 1 ? .5f : .42f, top = tier == 1 ? 1.16f : 1.46f;
            var body = tier == 1 ? Pal.WoodDark : tier == 2 ? Pal.Black : Pal.WallVelvet;
            var frame = tier == 1 ? Pal.WoodMid : tier == 2 ? Pal.Steel : Pal.Gold;
            k.Push(V(-d / 2, 0, at), 90);
            k.Box(V(0, sill / 2, 0), V(w, sill, d), body, .015f);
            k.Box(V(0, sill, 0), V(w + .05f, .05f, d + .05f), frame, .012f);
            k.Box(V(0, (sill + top) / 2, d / 2 - .02f), V(w, top - sill, .03f), tier == 1 ? Pal.Cream : tier == 2 ? Pal.WallMidnight : Pal.RedDark, .005f);
            k.Box(V(0, top, 0), V(w + .06f, .06f, d + .05f), frame, .014f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (w / 2 - .02f), (sill + top) / 2, -d / 2 + .02f), V(.04f, top - sill, .04f), frame, .008f);
            k.GlassPane(V(0, (sill + top) / 2, -d / 2 + .01f), V(w - .06f, 0, 0), V(0, top - sill - .05f, 0));
            k.Push(V(0, sill + .03f, 0));
            if (tier == 1) TeaWindow(k); else if (tier == 2) BottleWindow(k, w); else WheelWindow(k, style);
            k.Pop();
            var old = k.S;
            k.S = Sub.Glow;
            k.Rod(V(-w / 2 + .08f, top - .055f, -d / 2 + .06f), V(w / 2 - .08f, top - .055f, -d / 2 + .06f), .014f, tier == 2 ? Pal.GlowPink : Pal.GlowWarm, 6);
            k.S = old;
            k.Pop();
        }

        /// Kahvehane: iki çay tepsisi ve bakır demlik.
        static void TeaWindow(MeshKit k)
        {
            foreach (float x in new[] { -.24f, .2f })
            {
                k.Cylinder(V(x, 0, -.02f), .15f, .014f, Pal.SteelBright, 20, .004f);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90 + 45) * Mathf.Deg2Rad;
                    k.Push(V(x + Mathf.Cos(a) * .078f, .014f, -.02f + Mathf.Sin(a) * .078f));
                    k.Cylinder(Vector3.zero, .036f, .006f, Pal.Porcelain, 12, .002f);
                    k.Lathe(new[] { P(0, .006f), P(.022f, .006f), P(.024f, .02f), P(.018f, .045f), P(.025f, .075f), P(0, .075f) }, 10, Pal.WheelRed);
                    k.Pop();
                }
            }
            k.Push(V(-.02f, .24f, .06f)); // raftaki demlik
            k.Box(V(0, -.015f, 0), V(.86f, .025f, .16f), Pal.WoodMid, .005f);
            k.Ellipsoid(V(0, .085f, 0), V(.095f, .08f, .08f), Pal.Copper, 14, 10);
            k.Ellipsoid(V(0, .17f, 0), V(.035f, .02f, .035f), Pal.Copper, 10, 6);
            k.Tube(new[] { V(.08f, .07f, 0), V(.13f, .1f, 0), V(.15f, .15f, 0) }, .013f, Pal.Copper, 6);
            k.Tube(new[] { V(-.08f, .13f, 0), V(-.14f, .11f, 0), V(-.12f, .04f, 0), V(-.08f, .04f, 0) }, .01f, Pal.WoodBlack, 6);
            foreach (float x in new[] { -.32f, .32f }) k.Cylinder(V(x, 0, 0), .045f, .13f, x < 0 ? Pal.BottleGreen : Pal.BottleRed, 12, .008f);
            k.Pop();
        }

        /// Kulüp: afişin iki yanında ışıklı rafta şişeler. Afişin kendisi ayrı durur (WindowPoster).
        static void BottleWindow(MeshKit k, float w)
        {
            Pal[] glass = { Pal.BottleTeal, Pal.BottlePurple, Pal.BottleAmber, Pal.BottleRed };
            foreach (int e in new[] { -1, 1 })
                for (int shelf = 0; shelf < 2; shelf++)
                {
                    float y = shelf * .46f, mid = e * (w / 2 - .33f);
                    if (shelf > 0) k.Box(V(mid, y - .015f, .06f), V(.56f, .02f, .2f), Pal.Steel, .004f);
                    for (int i = 0; i < 4; i++)
                    {
                        k.Push(V(mid + (i - 1.5f) * .135f, y, .06f));
                        k.Lathe(new[] { P(0, 0), P(.04f, 0), P(.042f, .16f), P(.016f, .22f), P(.015f, .3f), P(0, .3f) }, 10, glass[(i + shelf + (e > 0 ? 2 : 0)) % 4]);
                        k.Pop();
                    }
                }
        }

        /// O gecenin afişi: seçilen afişin simgesi, seçilmemişse yıldız. Yüzü -z.
        internal static void WindowPoster(MeshKit k, Tycoon.Poster tonight)
        {
            var (paper, mark, kind) = tonight switch
            {
                Tycoon.Poster.Neighbours => (Pal.Cream, Pal.Red, 2),
                Tycoon.Poster.High => (Pal.Navy, Pal.Gold, 6),
                Tycoon.Poster.Two => (Pal.Teal, Pal.White, 0),
                _ => (Pal.WallViolet, Pal.Yellow, 5)
            };
            k.Box(Vector3.zero, V(.6f, .84f, .02f), Pal.Gold, .006f);
            k.Box(V(0, 0, -.008f), V(.55f, .79f, .02f), paper, .004f);
            if (kind > 0)
            {
                k.Push(V(0, .1f, -.018f), Quaternion.Euler(-90, 0, 0));
                EmblemPart(k, kind, .19f, .012f, mark, 18);
                k.Pop();
            }
            else foreach (float x in new[] { -.12f, .12f }) // iki kadeh
            {
                k.Push(V(x, .1f, -.024f));
                Upright(k, new[] { P(-.1f, .14f), P(.1f, .14f), P(0, 0) }, mark);
                k.Box(V(0, -.07f, 0), V(.016f, .16f, .012f), mark, .002f);
                k.Box(V(0, -.15f, 0), V(.11f, .018f, .012f), mark, .002f);
                k.Pop();
            }
            foreach (float y in new[] { -.2f, -.27f }) k.Box(V(0, y, -.02f), V(y > -.25f ? .4f : .28f, .03f, .008f), mark, .002f);
        }
        /// Ayakta duran, yüzü -z olan ince düz parça.
        static void Upright(MeshKit k, Vector2[] o, Pal c)
        {
            k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0));
            k.Slab(o, 0, .012f, c, .002f);
            k.Pop();
        }

        /// Kumarhane: ortada dik duran şans çarkı, iki yanında yaldızlı fiş kuleleri.
        static void WheelWindow(MeshKit k, HouseStyle style)
        {
            const float r = .4f; const int slices = 12;
            k.Push(V(0, r + .06f, .06f), Quaternion.Euler(-90, 0, 0));
            k.Cylinder(V(0, -.02f, 0), r + .035f, .04f, Pal.Gold, 32, .008f);
            for (int i = 0; i < slices; i++)
            {
                float a = i * Mathf.PI * 2 / slices, b = (i + 1) * Mathf.PI * 2 / slices;
                Vector2 On(float t) => new(Mathf.Sin(t) * r, Mathf.Cos(t) * r);
                k.Slab(new[] { Vector2.zero, On(a), On((a + b) / 2), On(b) }, .02f, .032f, i % 2 == 0 ? Pal.WheelRed : Pal.WheelBlack, .001f);
            }
            k.Cylinder(V(0, .02f, 0), .1f, .03f, Pal.Gold, 18, .006f);
            k.Push(V(0, .05f, 0));
            EmblemPart(k, style.emblem > 0 ? style.emblem : 1, .07f, .008f, Pal.RedDark, 12);
            k.Pop();
            k.Pop();
            Pal[] chips = { HouseChip(Pal.Red), HouseChip(Pal.Blue), HouseChip(Pal.Green), HouseChip(Pal.Black) };
            foreach (int e in new[] { -1, 1 })
                for (int i = 0; i < 4; i++)
                {
                    int high = 9 - i * 2 + (e > 0 ? i % 2 * 2 : 0);
                    for (int j = 0; j < high; j++)
                        k.Cylinder(V(e * (.6f + i * .17f), j * .035f, i % 2 * -.07f), .075f, .032f, j % 3 == 2 ? Pal.White : chips[i], 16, .005f);
                }
        }
    }
}
