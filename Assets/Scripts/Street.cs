using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Arka odanın önünden geçen sokak ve üstündeki arabalar. Devriye tam kapının önündeyken içerideki ışık görülür.
    public class Street : MonoBehaviour
    {
        public static Street I; GameObject road; float forX, forMinZ, forMaxZ; Transform car, flasher; bool police; float speed, z, halt; Light head, red, blue; bool siren; Tycoon.EngineSound engine;
        readonly List<Transform> tires = new(4);
        int passing;
        float radius, length;
        const float Len = 46, Wide = 3; public const float Zone = 2.6f;
        void Awake() { I = this; gameObject.AddComponent<Tycoon.Surroundings>(); gameObject.AddComponent<Tycoon.HarborSound>(); }
        /// House Edge: devriye ve geçen arabalar uzak şeritten gider, yakın şerit duraktaki otobüsün ve taksinindir (#925).
        const float FarLane = -.76f;
        static bool Wanted => GameMode.HasStreet;
        public bool Busy => car; public bool Police => car && police; public bool Siren => car && siren; public Transform Car => car; public float CarLength => length;
        /// Araba kapının görüş alanında mı?
        public bool AtDoor => car && Abs(z) < Zone; public float Z => z;

        /// Limanda yol biraz uzaktadır: kapının önünde sıra ve tente için geniş kaldırım kalır.
        public static float RoadAt(RoomData room, bool houseEdge) => -room.w / 2 - 1.95f - Wide / 2 - (houseEdge && room.look == 1 ? HallPlan.ShopOut : 0);
        public static float RoadX => RoadAt(World.I.data.room, GameMode.HouseEdge);
        /// Yolun z eksenindeki başı (-z) ve sonu (+z). Limanda rıhtım kenarına hizalanır; eski modlarda 46 m kalır (#778).
        public static float RoadMinZ => GameMode.HouseEdge && World.I && World.I.data != null ? Tycoon.SurroundingShapes.HarborRoadMinZ(World.I.data) : -Len / 2;
        public static float RoadMaxZ => GameMode.HouseEdge && World.I && World.I.data != null ? Tycoon.SurroundingShapes.HarborRoadMaxZ(World.I.data) : Len / 2;
        /// Arabanın yolun -z ucunda silindiği yer. Limanda tampon rıhtım kenarına taşmadan biter; eski modda -Len/2 kalır.
        public static float CarEndZ(float minZ, bool houseEdge) => houseEdge ? minZ + .6f : -Len / 2;

        internal static float CarScale(float z, float minZ, float maxZ, float length)
        {
            float fade = Max(1.6f, length / 2);
            return Clamp01(Min(z - CarEndZ(minZ, true), maxZ - z) / fade + .05f);
        }

        void Update()
        {
            bool want = Wanted;
            float rx = want ? RoadX : 0, minZ = want ? RoadMinZ : 0, maxZ = want ? RoadMaxZ : 0;
            if (road && (!want || forX != rx || forMinZ != minZ || forMaxZ != maxZ)) { Destroy(road); road = null; Clear(); }
            if (want && !road) Build(); if (!car) return;
            float dt = Sim.Dt; if (halt > 0) halt -= dt; else z -= speed * dt; if (engine) engine.Speed = halt > 0 ? 0 : speed; car.position = new Vector3(RoadX + (GameMode.HouseEdge ? FarLane : police ? .1f : -.1f), 0, z);
            float endZ = CarEndZ(minZ, GameMode.HouseEdge);
            if (z <= endZ) { Clear(); return; }
            if (GameMode.HouseEdge) car.localScale = Vector3.one * CarScale(z, minZ, maxZ, length);
            if (halt <= 0)
            {
                float spin = (GameMode.HouseEdge && !police ? -speed : speed) * dt / radius * Rad2Deg;
                foreach (var w in tires) w.Rotate(spin, 0, 0, Space.Self);
            }
            if (flasher) { bool on = siren || halt > 0; float t = Time.time * 5; bool calm = GameMode.HouseEdge && Tycoon.Settings.FewerFlashes; /* çakmaz, ikisi de kısık yanar */ red.intensity = calm ? on ? 4 : 0 : on && Repeat(t, 2) < 1 ? 9 : 0; blue.intensity = calm ? on ? 4 : 0 : on && Repeat(t, 2) >= 1 ? 9 : 0; }
        }

        public void Send(bool cop, float v) { Clear(); police = cop; speed = v; z = RoadMaxZ - 5; siren = false; halt = 0; car = new GameObject(cop ? "Devriye" : "Araba").transform; car.SetParent(transform); car.position = new Vector3(RoadX + (GameMode.HouseEdge ? FarLane : 0), 0, z); Model(); if (GameMode.HouseEdge) engine = Tycoon.EngineSound.On(car, 1); /* yol boyunca, eski modlarda bir kere */ if (cop || !engine) Sfx.Play(cop ? "whistle" : "engine"); }
        public void Alarm(float stop = 1.6f) { if (!car) return; siren = true; halt = stop; Sfx.Play("siren"); }
        public void Clear() { if (car) Destroy(car.gameObject); car = null; flasher = null; engine = null; }

        /// Sokak lambaları ve farlar odanın düğmesine bağlı değildir, kendi parlak malzemesini kullanır.
        static Material glow; static void Bright(GameObject g) { if (!glow) { glow = Instantiate(Resources.Load<Material>("Mats/Glow")); } var r = g.GetComponent<MeshRenderer>(); var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] == Mats.Of(Sub.Glow)) m[i] = glow; r.sharedMaterials = m; }

        void Build()
        {
            forX = RoadX; forMinZ = RoadMinZ; forMaxZ = RoadMaxZ;
            road = new GameObject("Road"); road.transform.SetParent(transform, false);
            var lights = new List<LightSpec>();
            var k = BuildRoadMesh(forX, forMinZ, forMaxZ, lights);
            foreach (var l in lights) Mats.AddLight(road.transform, l);
            Bright(Mats.Spawn("Mesh", k, road.transform));
        }

        internal static MeshKit BuildRoadMesh(float x, float minZ, float maxZ, List<LightSpec> lights = null)
        {
            var k = new MeshKit();
            float len = maxZ - minZ, midZ = (minZ + maxZ) / 2;
            k.Box(new Vector3(x, -.33f, midZ), new Vector3(Wide, .34f, len), Pal.Asphalt, .02f);
            k.Box(new Vector3(x, -.6f, midZ), new Vector3(Wide + .7f, .22f, len), Pal.SlabBrown, .02f);
            for (int e = -1; e <= 1; e += 2)
                for (float a = minZ; a < maxZ - .05f; a += 1.15f)
                {
                    float seg = Min(1.12f, maxZ - a);
                    k.Box(new Vector3(x + e * (Wide / 2 + .15f), -.26f, a + seg / 2), new Vector3(.3f, .36f, seg), Pal.Curb, Min(.025f, seg * .4f));
                }
            for (float a = minZ + .5f; a + .2f < maxZ - .3f; a += 1.9f)
            {
                float seg = Min(.95f, maxZ - .3f - a);
                k.Box(new Vector3(x, -.157f, a + seg / 2), new Vector3(.09f, .01f, seg), Pal.RoadLine, .002f);
            }
            foreach (float a in new[] { -7.2f, 7.2f })
            {
                if (a < minZ + .5f || a > maxZ - .5f) continue;
                float lx = x + Wide / 2 + .18f;
                k.Lathe2(lx, -.1f, a);
                k.Rod(new Vector3(lx, 0, a), new Vector3(lx, 3, a), .035f, Pal.Iron, 8);
                k.Rod(new Vector3(lx, 2.95f, a), new Vector3(lx - .55f, 3.1f, a), .028f, Pal.Iron, 8);
                k.Box(new Vector3(lx - .62f, 3.09f, a), new Vector3(.3f, .06f, .15f), Pal.Iron, .02f);
                var s = k.S; k.S = Sub.Glow;
                k.Box(new Vector3(lx - .62f, 3.05f, a), new Vector3(.22f, .03f, .1f), Pal.GlowWarm, .008f);
                k.S = s;
                lights?.Add(new LightSpec { pos = new Vector3(lx - .62f, 2.6f, a), color = Palette.Get(Pal.GlowWarm), range = 4.2f, intensity = 4 });
            }
            return k;
        }

        void Model()
        {
            tires.Clear();
            void Made(GameObject g, bool wheel) { if (wheel) tires.Add(g.transform); else Bright(g); }
            radius = .19f;
            length = 2.5f;
            if (GameMode.HouseEdge && !police)
            {
                var (kind, paint) = CarShapes.Pick(Tycoon.District.Harbor, passing++);
                var size = CarShapes.Size(kind);
                radius = size.radius;
                length = size.length;
                CarShapes.Shape(car, kind, paint, Made);
            }
            else Shape(car, police ? Pal.CarBlue : Random.value < .5f ? Pal.Orange : Pal.Cream, Made, police);
            Light L(Vector3 p, Color c, float range, float i) { var g = new GameObject("L"); g.transform.SetParent(car, false); g.transform.localPosition = p; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = i; l.shadows = LightShadows.None; return l; }
            head = L(new Vector3(0, .45f, -Max(2.1f, length / 2 + .65f)), Palette.Get(Pal.GlowWarm), 3.6f, 5); red = blue = null; if (police) { red = L(new Vector3(-.3f, 1.3f, 0), new Color(1, .2f, .18f), 6.5f, 0); blue = L(new Vector3(.3f, 1.3f, 0), new Color(.25f, .5f, 1), 6.5f, 0); flasher = red.transform; }
        }

        /// Araba: önü -z'ye bakar. made: her parça için (gövde ya da teker).
        internal static void Shape(Transform car, Pal body, System.Action<GameObject, bool> made, bool police = false)
        {
            if (!shapes.TryGetValue((body, police), out var whole) || !whole.mesh) { whole.mesh = Body(body, police).ToMesh("Body", out whole.subs); shapes[(body, police)] = whole; }
            if (!wheel.mesh) wheel.mesh = Wheel().ToMesh("wheel", out wheel.subs);
            made(Mats.Spawn("Body", whole.mesh, whole.subs, car), false);
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) made(Mats.Spawn("wheel", wheel.mesh, wheel.subs, car, new Vector3(a * .5f, -.155f + .19f, b * .8f)), true);
        }
        /// Her renk bir kere kurulur: araba sık geçer.
        static readonly System.Collections.Generic.Dictionary<(Pal, bool), (Mesh mesh, int[] subs)> shapes = new(); static (Mesh mesh, int[] subs) wheel;
        static MeshKit Body(Pal body, bool police)
        {
            var k = new MeshKit(); Pal low = police ? Pal.White : body; const float y = -.155f;
            void B(float cy, float cz, float w, float h, float l, Pal c, float bev = .04f) => k.Box(new Vector3(0, y + cy, cz), new Vector3(w, h, l), c, bev);
            B(.3f, 0, 1.08f, .26f, 2.5f, low); B(.47f, 0, 1.06f, .14f, 2.46f, body, .05f); B(.72f, .08f, .92f, .4f, 1.28f, body, .09f); B(.73f, .08f, .94f, .26f, 1.02f, Pal.Black, .02f); B(.73f, .08f, .8f, .27f, 1.32f, Pal.Black, .03f); B(.905f, .08f, .84f, .05f, 1.06f, body, .02f); B(.24f, -1.24f, 1.1f, .1f, .08f, Pal.Steel, .02f); B(.24f, 1.24f, 1.1f, .1f, .08f, Pal.Steel, .02f);
            var s = k.S; k.S = Sub.Glow; for (int e = -1; e <= 1; e += 2) { k.Ellipsoid(new Vector3(e * .38f, y + .42f, -1.25f), new Vector3(.08f, .08f, .03f), Pal.GlowWarm, 10, 8); k.Box(new Vector3(e * .4f, y + .42f, 1.24f), new Vector3(.16f, .07f, .03f), Pal.GlowRed, .01f); } if (police) { k.Box(new Vector3(-.17f, y + .985f, .02f), new Vector3(.3f, .1f, .15f), Pal.GlowRed, .03f); k.Box(new Vector3(.17f, y + .985f, .02f), new Vector3(.3f, .1f, .15f), Pal.GlowBlue, .03f); } else { k.Box(new Vector3(0, y + .97f, .02f), new Vector3(.34f, .11f, .14f), Pal.GlowWarm, .02f); } k.S = s;
            return k;
        }
        static MeshKit Wheel()
        {
            var wk = new MeshKit(); wk.Push(Vector3.zero, Quaternion.Euler(0, 0, 90)); wk.Lathe(new[] { new Vector2(0, -.07f), new(.1f, -.07f), new(.17f, -.065f), new(.19f, -.045f), new(.19f, .045f), new(.17f, .065f), new(.1f, .07f), new(0, .07f) }, 18, (i, _) => i is 0 or 6 ? Pal.Steel : Pal.Black, 1, 1, 50); wk.Pop(); return wk;
        }
    }

    static class StreetKit { public static void Lathe2(this MeshKit k, float x, float y, float z) { k.Push(new Vector3(x, y, z)); k.Lathe(new[] { new Vector2(0, 0), new(.12f, 0), new(.12f, .05f), new(.06f, .1f), new(.05f, .32f), new(0, .33f) }, 14, Pal.Iron); k.Pop(); } }
}
