using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Kulübün ışıkları ve sisi (#996). Fiyatlar taslaktır, öteki sayılar öneri.
    public abstract class ClubLightPack : ItemPack
    {
        public override int Venue => 2;
    }

    public class DiscoBallPack : ClubLightPack
    {
        public const string Id = "discoball";
        public override string Key => Id;
        public override string EnglishName => "Disco ball";
        public override string Does => "Spots of light turn slowly on the floor below it at night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, flat = true, build = Shapes.DiscoBall };
        public override ItemStat MakeStats() => new() { price = 400, nightly = 2, appeal = 3, most = 2 };
    }

    public class LaserRailPack : ClubLightPack
    {
        public const string Id = "lasers";
        public override string Key => Id;
        public override string EnglishName => "Laser rail";
        public override string Does => "Fires its lasers in the busy hours of the night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.LaserRail };
        public override ItemStat MakeStats() => new() { price = 650, nightly = 6, appeal = 4, most = 2 };
    }

    public class FogMachinePack : ClubLightPack
    {
        public const string Id = "smokemachine";
        public override string Key => Id;
        public override string EnglishName => "Fog machine";
        public override string Does => "Lays low fog in the busy hours and makes lasers near it brighter.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.FogMachine };
        public override ItemStat MakeStats() => new() { price = 350, nightly = 4, appeal = 2, most = 2 };
    }

    public class BubbleTubesPack : ClubLightPack
    {
        public const string Id = "bubblelamp";
        public override string Key => Id;
        public override string EnglishName => "Bubble tubes";
        public override string Does => "Three bright tubes of rising bubbles.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.BubbleTubes };
        public override ItemStat MakeStats() => new() { price = 280, nightly = 2, appeal = 2, most = 3 };
    }

    public class LavaLampPack : ClubLightPack
    {
        public const string Id = "lavalamp";
        public override string Key => Id;
        public override string EnglishName => "Lava lamp";
        public override string Does => "A small moving light for the corner by a booth.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.LavaLamp };
        public override ItemStat MakeStats() => new() { price = 90, comfort = 1, most = 4 };
    }

    public class NeonPalmPack : ClubLightPack
    {
        public override string Key => "neonpalm";
        public override string EnglishName => "Neon palm";
        public override string Does => "A neon picture for the wall behind the bar or the dance floor.";
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.6f, build = Shapes.NeonPalm };
        public override ItemStat MakeStats() => new() { price = 340, nightly = 3, appeal = 3, most = 2 };
    }

    public class NeonArrowsPack : ClubLightPack
    {
        public const string Id = "neonarrow";
        public override string Key => Id;
        public override string EnglishName => "Neon arrows";
        public override string Does => "Points the way to the slots, but the light can be seen from the street.";
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.9f, build = Shapes.NeonArrows };
        public override ItemStat MakeStats() => new() { price = 320, nightly = 4, appeal = 4, privacy = -2 };
    }

    /// Kalabalık saat: gecenin ortası. Lazer ve sis yalnız o zaman çalışır.
    public class BusyHours : GameSystem
    {
        /// Gecenin bu bölümü. Gelişler gecenin %58'inde biter, ilk kalkanlar biraz sonra başlar. Öneri.
        public const float From = .38f, To = .76f;
        bool forced;
        public static bool On(Game g) => g is { Phase: Phase.Night, LightsOff: false } &&
            (g.Clock >= Tuning.NightLength * From && g.Clock < Tuning.NightLength * To || g.Find<BusyHours>()?.forced == true);
        public override void NightStart() => forced = false;
        public override void Dev(DevMenu m) => m.Button("Busy hours now (lasers, fog)", () => forced = true);
    }

    /// Işık eşyalarının hareketi: dönen ışık lekeleri, lazer, sis, baloncuk ve lav. Yalnız görüntüdür.
    /// PlacedItem modeli kurunca takar; modelin çocuğu olduğu için onunla taşınır ve silinir.
    public class ClubLight : MonoBehaviour
    {
        /// Sisin yayıldığı ve yanındaki lazeri parlattığı uzaklık, metre.
        public const float FogReach = 2.4f, FogNear = 5;
        /// Işığın düştüğü yükseklik: dans pistinin yüzünün hemen üstü.
        const float Floor = .055f;
        const int Spots = 12, Puffs = 14, FewPuffs = 6;

        /// Fewer flashes ya da Fewer effects: ışık döner ya da gezinmez, sis azalır.
        public static bool Calm => Settings.FewerFlashes || Effects.Fewer;
        static bool Moves(string type) => type is DiscoBallPack.Id or LaserRailPack.Id or FogMachinePack.Id or BubbleTubesPack.Id or LavaLampPack.Id;

        /// Çalışan sis makineleri: yanlarındaki lazer bakar.
        static readonly List<ClubLight> fogs = new();

        PlacedItem item;
        string type;
        float clock, power;
        readonly List<Transform> parts = new();
        readonly List<Vector3> home = new();
        readonly List<MeshRenderer> glows = new();
        readonly List<Material> own = new();

        /// Işığın ya da sisin gücü: 0 kapalı, 1 tam (testler ve galeri).
        public float Power => power;
        /// Ekranda duran leke, ışın ya da sis parçası sayısı.
        public int Shown { get { int n = 0; foreach (var r in glows) if (r && r.enabled) n++; return n; } }

        public static void Attach(PlacedItem item, string type, Transform visual)
        {
            if (!GameMode.HouseEdge || !Moves(type)) return;
            var c = visual.gameObject.AddComponent<ClubLight>();
            c.item = item; c.type = type;
            c.Make();
        }

        void OnDestroy()
        {
            fogs.Remove(this);
            foreach (var m in own) if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
        }

        // ---------- kurma ----------
        static readonly Color Pink = new(1, .38f, .76f), Blue = new(.36f, .85f, 1), White = new(1, .95f, .85f), Green = new(.3f, 1, .58f), Fog = new(.86f, .82f, .95f);

        void Make()
        {
            foreach (Transform t in transform) if (t.name is Shapes.Bubbles or Shapes.Lava) { parts.Add(t); home.Add(t.localPosition); t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
            if (type == DiscoBallPack.Id)
            {
                var mats = new[] { Paint(Pink), Paint(Blue), Paint(White) };
                for (int i = 0; i < Spots; i++) Glow(Flat, mats[i % 3]);
            }
            else if (type == LaserRailPack.Id)
            {
                foreach (var c in new[] { Green, Pink, Blue })
                {
                    var m = Paint(c);
                    for (int k = 0; k < 3; k++) { Glow(Beam, m); Glow(Flat, m); }
                }
            }
            else if (type == FogMachinePack.Id)
            {
                fogs.Add(this);
                for (int i = 0; i < Puffs; i++) Glow(Flat, Paint(Fog));
            }
        }

        Material Paint(Color c)
        {
            var m = new Material(Mats.Overlay) { name = "ClubLight", hideFlags = HideFlags.DontSave };
            m.SetTexture("_BaseMap", Soft);
            m.SetColor("_BaseColor", c);
            own.Add(m);
            return m;
        }

        void Glow(Mesh mesh, Material m)
        {
            var g = new GameObject("Glow");
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.enabled = false;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            glows.Add(r);
        }

        static Texture2D soft; static Mesh flat, beam;
        /// Ortası dolu, kenarı sıfıra inen yuvarlak leke. Işının eni de buradan okunur.
        static Texture2D Soft
        {
            get
            {
                if (soft) return soft;
                const int n = 64; var c = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float a = (x + .5f) / n * 2 - 1, b = (y + .5f) / n * 2 - 1, k = Mathf.SmoothStep(0, 1, 1 - Mathf.Sqrt(a * a + b * b));
                        c[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * k));
                    }
                soft = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ClubSoft", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                soft.SetPixels32(c); soft.Apply(false);
                return soft;
            }
        }
        /// Yerde yatan 1x1 kare.
        static Mesh Flat => flat ? flat : flat = Quads("ClubFlat", (new(-.5f, 0, -.5f), new(-.5f, 0, .5f), new(.5f, 0, .5f), new(.5f, 0, -.5f), false));
        /// +z yönünde 1 m uzayan ışın: birbirini kesen iki şerit, iki yüzlü.
        static Mesh Beam => beam ? beam : beam = Quads("ClubBeam",
            (new(-.5f, 0, 0), new(-.5f, 0, 1), new(.5f, 0, 1), new(.5f, 0, 0), true), (new(.5f, 0, 0), new(.5f, 0, 1), new(-.5f, 0, 1), new(-.5f, 0, 0), true),
            (new(0, -.5f, 0), new(0, -.5f, 1), new(0, .5f, 1), new(0, .5f, 0), true), (new(0, .5f, 0), new(0, .5f, 1), new(0, -.5f, 1), new(0, -.5f, 0), true));

        static Mesh Quads(string name, params (Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool line)[] quads)
        {
            var p = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var q in quads)
            {
                int n = p.Count;
                p.AddRange(new[] { q.a, q.b, q.c, q.d });
                float lo = q.line ? .5f : 0, hi = q.line ? .5f : 1; // ışın boyunca aynı parlaklık
                uv.AddRange(new Vector2[] { new(0, lo), new(0, hi), new(1, hi), new(1, lo) });
                t.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.SetVertices(p); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ---------- hareket ----------
        void Update() => Step(Mathf.Min(Sim.Dt, Time.deltaTime));

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            var g = Game.I;
            if (g == null || !item || item.data == null) return;
            bool works = !item.data.broken && g.OutOfUse(item.data) == null, night = g.Phase is Phase.Night or Phase.Closing && !g.LightsOff;
            bool want = works && (type == DiscoBallPack.Id ? night : BusyHours.On(g));
            if (type is BubbleTubesPack.Id or LavaLampPack.Id) { if (works && !Effects.Fewer) clock += dt; Rise(); return; }
            // sis makinesi kapanınca havadaki sis yavaş dağılır
            power = Mathf.MoveTowards(power, want ? 1 : 0, dt / (type == FogMachinePack.Id ? 3 : .8f));
            if (type == FogMachinePack.Id ? !Effects.Fewer : !Calm) clock += dt;
            if (power <= 0) { foreach (var r in glows) if (r.enabled) r.enabled = false; return; }
            if (type == DiscoBallPack.Id) Turn(); else if (type == LaserRailPack.Id) Fire(); else Smoke();
        }

        /// Salonun içinde mi? Işık duvarın arkasına düşmez.
        static bool Inside(Vector3 p)
        {
            if (!World.I || World.I.data == null) return true;
            foreach (var z in World.I.data.rooms) if (HallPlan.Of(z).Contains(new Vector2(p.x, p.z))) return true;
            var r = World.I.data.room;
            return Mathf.Abs(p.x) < r.w / 2 - .1f && Mathf.Abs(p.z) < r.d / 2 - .1f;
        }
        static void Alpha(Material m, float a) { var c = m.GetColor("_BaseColor"); c.a = a; m.SetColor("_BaseColor", c); }

        void Turn()
        {
            foreach (var m in own) Alpha(m, .55f * power);
            for (int i = 0; i < glows.Count; i++)
            {
                float a = (i * 137.5f + clock * 14) * Mathf.Deg2Rad, r = .35f + 1.75f * Mathf.Sqrt((i + .5f) / glows.Count);
                var t = glows[i].transform;
                t.localPosition = new Vector3(Mathf.Cos(a) * r, Floor, Mathf.Sin(a) * r);
                // uzağa düşen leke ışığın geldiği yönde uzar
                t.localRotation = Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0); t.localScale = new Vector3(.3f, 1, .3f * (1 + r * .35f));
                glows[i].enabled = Inside(t.position);
            }
        }

        void Fire()
        {
            float fog = 0;
            foreach (var f in fogs) if (f && f.power > fog && (f.transform.position - transform.position).sqrMagnitude < FogNear * FogNear) fog = f.power;
            foreach (var m in own) Alpha(m, Mathf.Lerp(.5f, .95f, fog) * power);
            for (int i = 0; i < 9; i++)
            {
                int lamp = i / 3, k = i % 3 - 1;
                var from = new Vector3((lamp - 1) * .45f, 1.24f, -.12f);
                float swing = Mathf.Sin(clock * .9f + lamp * 2.1f), nod = Mathf.Sin(clock * .6f + lamp * 1.3f);
                var to = new Vector3(from.x + k * .5f + swing * .8f, Floor, -1.5f - nod * .6f);
                var line = glows[i * 2].transform; var dot = glows[i * 2 + 1].transform;
                line.localPosition = from; line.localRotation = Quaternion.LookRotation(to - from); line.localScale = new Vector3(.035f, .035f, (to - from).magnitude);
                dot.localPosition = to; dot.localScale = new Vector3(.2f, 1, .2f);
                glows[i * 2].enabled = true; glows[i * 2 + 1].enabled = Inside(dot.position);
            }
        }

        void Smoke()
        {
            const float Life = 6;
            int count = Calm ? FewPuffs : Puffs;
            for (int i = 0; i < glows.Count; i++)
            {
                float age = Mathf.Repeat(clock / Life + i / (float)count, 1), a = Mathf.Sin(i * 2.4f) * 62 * Mathf.Deg2Rad, r = .3f + FogReach * Mathf.Sqrt(age);
                var t = glows[i].transform;
                t.localPosition = new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(.2f, .12f + .04f * (i % 5), Mathf.Min(1, age * 3)), -.1f - Mathf.Cos(a) * r);
                t.localRotation = Quaternion.Euler(0, i * 47 + age * 40, 0);
                t.localScale = Vector3.one * Mathf.Lerp(.35f, 1.9f, Mathf.Sqrt(age));
                Alpha(glows[i].sharedMaterial, .5f * power * Mathf.Min(1, age * 8) * (1 - age));
                glows[i].enabled = i < count && Inside(t.position);
            }
        }

        /// Baloncuk halkaları tüpte yükselir, uçlarda tüpün içine çekilir; lav ağır ağır inip çıkar.
        void Rise()
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var t = parts[i];
                if (type == BubbleTubesPack.Id)
                {
                    float y = Mathf.Repeat(home[i].y - .2f + clock * (.13f + .02f * (i % 3)), 1.4f), end = Mathf.SmoothStep(0, 1, Mathf.Min(y, 1.4f - y) / .2f);
                    t.localPosition = new Vector3(home[i].x, .2f + y, home[i].z); t.localScale = new Vector3(Mathf.Lerp(.6f, 1, end), 1, Mathf.Lerp(.6f, 1, end));
                }
                else
                {
                    float k = .5f + .5f * Mathf.Sin(clock * (.35f + .06f * (i % 3)) + i * 2.1f + (home[i].y - .4f) * 8), y = Mathf.Lerp(.27f, .53f, k);
                    var c = new Vector3(i < parts.Count / 2 ? -.17f : .17f, 0, 0); var side = (home[i] - c); side.y = 0;
                    t.localPosition = c + side.normalized * Shapes.LavaWall(y) + Vector3.up * y;
                    t.localScale = Vector3.one * Mathf.Lerp(1.1f, .75f, k);
                }
            }
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public const string Bubbles = "bubbles", Lava = "lava";

        public static void DiscoBall(Shape s)
        {
            // pervane gibi asılı durur ve "fan" parçasıyla döner; zinciri sabit
            var at = V(0, 2.35f, 0);
            s.k.Rod(at + V(0, .55f, 0), V(0, 3.05f, 0), .012f, Pal.SteelBright);
            s.k.Ellipsoid(at, V(.39f, .39f, .39f), Pal.Steel, 16, 10); // dönen aynaların içinde sabit küre: topa tıklanabilsin
            s.Part("fan", at).Model(ModelFile.Get("discoball"), name => ModelColour(s, name));
            s.Foot(.86f, .86f); s.o.height = 3.05f; s.o.nav = new();
        }

        public static void LaserRail(Shape s) { FromFile(s, "lasers"); s.Foot(2.08f, .6f); s.o.height = 1.58f; }

        public static void FogMachine(Shape s) { FromFile(s, "smokemachine"); s.Foot(.64f, .48f, 0, -.05f); s.o.height = .47f; }

        public static void BubbleTubes(Shape s)
        {
            FromFile(s, "bubblelamp"); s.Foot(.92f, .28f); s.o.height = 1.69f;
            s.Light(V(0, 1, -.4f), Pal.GlowPink, 2.6f, 1.2f);
            var dice = new System.Random(996);
            for (int tube = 0; tube < 3; tube++)
                for (int ring = 0; ring < 3; ring++)
                {
                    var k = s.Part(Bubbles, V((tube - 1) * .32f, .35f + ring * .46f + tube * .1f, 0));
                    for (int b = 0; b < 6; b++)
                    {
                        float a = (b * 60 + dice.Next(40)) * Deg2Rad, r = .011f + .012f * (float)dice.NextDouble();
                        k.Ellipsoid(V(Sin(a) * .098f, -.17f + b % 3 * .15f + .06f * (float)dice.NextDouble(), Cos(a) * .098f), V(r, r, r), Pal.GlowWhite, 8, 6);
                    }
                }
        }

        /// Lav damlasının y yüksekliğindeki merkez uzaklığı: camın yüzünden biraz dışarı taşar.
        public static float LavaWall(float y) => (y < .28f ? .086f : y < .45f ? Lerp(.088f, .07f, (y - .28f) / .17f) : Lerp(.07f, .045f, (y - .45f) / .15f)) - .012f;

        public static void LavaLamp(Shape s)
        {
            FromFile(s, "lavalamp"); s.Foot(.58f, .24f); s.o.height = .73f;
            s.Light(V(0, .5f, -.2f), Pal.GlowWarm, 1.8f, .9f);
            for (int lamp = 0; lamp < 2; lamp++)
                for (int b = 0; b < 4; b++)
                {
                    float y = .3f + b * .07f, a = b * 100 * Deg2Rad, r = .034f - .003f * b;
                    var k = s.Part(Lava, V(lamp == 0 ? -.17f : .17f, y, 0) + V(-Sin(a), 0, -Cos(a)) * LavaWall(y));
                    k.Ellipsoid(Vector3.zero, V(r, r * 1.3f, r), lamp == 0 ? Pal.GlowRed : Pal.GlowPink, 12, 8);
                }
        }

        public static void NeonPalm(Shape s)
        {
            s.k.Push(V(0, -.054f, -.075f)); FromFile(s, "neonpalm"); s.k.Pop();
            s.Foot(1.32f, 1.37f); s.Light(V(0, 0, -.5f), Pal.GlowPink, 2.8f, 1.3f);
        }

        public static void NeonArrows(Shape s)
        {
            s.k.Push(V(0, 0, -.075f)); FromFile(s, "neonarrow"); s.k.Pop();
            s.Foot(1.52f, .68f); s.Light(V(0, 0, -.5f), Pal.GlowPink, 2.6f, 1.2f);
        }
    }
}
