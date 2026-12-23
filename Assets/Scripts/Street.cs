using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Arka odanın önünden geçen sokak ve üstündeki arabalar. Devriye tam kapının önündeyken içerideki ışık görülür.
    public class Street : MonoBehaviour
    {
        public static Street I; GameObject road; float forX; Transform car, flasher; bool police; float speed, z, halt; Light head, red, blue; bool siren;
        const float Len = 46, Wide = 3; public const float Zone = 2.6f;
        void Awake() { I = this; gameObject.AddComponent<Tycoon.Surroundings>(); }
        static bool Wanted => GameMode.HasStreet;
        public bool Busy => car; public bool Police => car && police; public Transform Car => car;
        /// Araba kapının görüş alanında mı?
        public bool AtDoor => car && Abs(z) < Zone; public float Z => z;

        public static float RoadX => -World.I.data.room.w / 2 - 1.95f - Wide / 2;

        void Update()
        {
            bool want = Wanted; if (road && (!want || forX != RoadX)) { Destroy(road); road = null; Clear(); } if (want && !road) Build(); if (!car) return;
            float dt = Sim.Dt; if (halt > 0) halt -= dt; else z -= speed * dt; car.position = new Vector3(RoadX + (police ? .1f : -.1f), 0, z); if (z < -Len / 2) { Clear(); return; }
            foreach (Transform w in car) if (w.name == "wheel" && halt <= 0) w.Rotate(speed * dt / .19f * Rad2Deg, 0, 0, Space.Self);
            if (flasher) { bool on = siren || halt > 0; float t = Time.time * 5; red.intensity = on && Repeat(t, 2) < 1 ? 9 : 0; blue.intensity = on && Repeat(t, 2) >= 1 ? 9 : 0; }
        }

        public void Send(bool cop, float v) { Clear(); police = cop; speed = v; z = Len / 2 - 5; siren = false; halt = 0; car = new GameObject(cop ? "Devriye" : "Araba").transform; car.SetParent(transform); car.position = new Vector3(RoadX, 0, z); Model(); Sfx.Play(cop ? "whistle" : "engine"); }
        public void Alarm(float stop = 1.6f) { if (!car) return; siren = true; halt = stop; Sfx.Play("siren"); }
        public void Clear() { if (car) Destroy(car.gameObject); car = null; flasher = null; }

        /// Sokak lambaları ve farlar odanın düğmesine bağlı değildir, kendi parlak malzemesini kullanır.
        static Material glow; static void Bright(GameObject g) { if (!glow) { glow = Instantiate(Resources.Load<Material>("Mats/Glow")); } var r = g.GetComponent<MeshRenderer>(); var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] == Mats.Of(Sub.Glow)) m[i] = glow; r.sharedMaterials = m; }

        void Build()
        {
            forX = RoadX; road = new GameObject("Road"); road.transform.SetParent(transform, false); var k = new MeshKit(); k.Box(new Vector3(forX, -.33f, 0), new Vector3(Wide, .34f, Len), Pal.Asphalt, .02f); k.Box(new Vector3(forX, -.6f, 0), new Vector3(Wide + .7f, .22f, Len), Pal.SlabBrown, .02f);
            for (int e = -1; e <= 1; e += 2) for (float a = -Len / 2; a < Len / 2; a += 1.15f) k.Box(new Vector3(forX + e * (Wide / 2 + .15f), -.26f, a + .57f), new Vector3(.3f, .36f, 1.12f), Pal.Curb, .025f); for (float a = -Len / 2 + .5f; a < Len / 2; a += 1.9f) k.Box(new Vector3(forX, -.157f, a), new Vector3(.09f, .01f, .95f), Pal.RoadLine, .002f);
            foreach (float a in new[] { -7.2f, 7.2f }) { float x = forX + Wide / 2 + .18f; k.Lathe2(x, -.1f, a); k.Rod(new Vector3(x, 0, a), new Vector3(x, 3, a), .035f, Pal.Iron, 8); k.Rod(new Vector3(x, 2.95f, a), new Vector3(x - .55f, 3.1f, a), .028f, Pal.Iron, 8); k.Box(new Vector3(x - .62f, 3.09f, a), new Vector3(.3f, .06f, .15f), Pal.Iron, .02f); var s = k.S; k.S = Sub.Glow; k.Box(new Vector3(x - .62f, 3.05f, a), new Vector3(.22f, .03f, .1f), Pal.GlowWarm, .008f); k.S = s; Mats.AddLight(road.transform, new LightSpec { pos = new Vector3(x - .62f, 2.6f, a), color = Palette.Get(Pal.GlowWarm), range = 4.2f, intensity = 4 }); }
            Bright(Mats.Spawn("Mesh", k, road.transform));
        }

        void Model()
        {
            var k = new MeshKit(); Pal body = police ? Pal.CarBlue : Random.value < .5f ? Pal.Orange : Pal.Cream, low = police ? Pal.White : body; const float y = -.155f;
            void B(float cy, float cz, float w, float h, float l, Pal c, float bev = .04f) => k.Box(new Vector3(0, y + cy, cz), new Vector3(w, h, l), c, bev);
            B(.3f, 0, 1.08f, .26f, 2.5f, low); B(.47f, 0, 1.06f, .14f, 2.46f, body, .05f); B(.72f, .08f, .92f, .4f, 1.28f, body, .09f); B(.73f, .08f, .94f, .26f, 1.02f, Pal.Black, .02f); B(.73f, .08f, .8f, .27f, 1.32f, Pal.Black, .03f); B(.905f, .08f, .84f, .05f, 1.06f, body, .02f); B(.24f, -1.24f, 1.1f, .1f, .08f, Pal.Steel, .02f); B(.24f, 1.24f, 1.1f, .1f, .08f, Pal.Steel, .02f);
            var s = k.S; k.S = Sub.Glow; for (int e = -1; e <= 1; e += 2) { k.Ellipsoid(new Vector3(e * .38f, y + .42f, -1.25f), new Vector3(.08f, .08f, .03f), Pal.GlowWarm, 10, 8); k.Box(new Vector3(e * .4f, y + .42f, 1.24f), new Vector3(.16f, .07f, .03f), Pal.GlowRed, .01f); } if (police) { k.Box(new Vector3(-.17f, y + .985f, .02f), new Vector3(.3f, .1f, .15f), Pal.GlowRed, .03f); k.Box(new Vector3(.17f, y + .985f, .02f), new Vector3(.3f, .1f, .15f), Pal.GlowBlue, .03f); } else { k.Box(new Vector3(0, y + .97f, .02f), new Vector3(.34f, .11f, .14f), Pal.GlowWarm, .02f); } k.S = s;
            Bright(Mats.Spawn("Body", k, car)); var wk = new MeshKit(); wk.Push(Vector3.zero, Quaternion.Euler(0, 0, 90)); wk.Lathe(new[] { new Vector2(0, -.07f), new(.1f, -.07f), new(.17f, -.065f), new(.19f, -.045f), new(.19f, .045f), new(.17f, .065f), new(.1f, .07f), new(0, .07f) }, 18, (i, _) => i is 0 or 6 ? Pal.Steel : Pal.Black, 1, 1, 50); wk.Pop(); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Mats.Spawn("wheel", wk, car, new Vector3(a * .5f, y + .19f, b * .8f));
            Light L(Vector3 p, Color c, float range, float i) { var g = new GameObject("L"); g.transform.SetParent(car, false); g.transform.localPosition = p; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = i; l.shadows = LightShadows.None; return l; }
            head = L(new Vector3(0, .45f, -2.1f), Palette.Get(Pal.GlowWarm), 3.6f, 5); red = blue = null; if (police) { red = L(new Vector3(-.3f, 1.3f, 0), new Color(1, .2f, .18f), 6.5f, 0); blue = L(new Vector3(.3f, 1.3f, 0), new Color(.25f, .5f, 1), 6.5f, 0); flasher = red.transform; }
        }
    }

    static class StreetKit { public static void Lathe2(this MeshKit k, float x, float y, float z) { k.Push(new Vector3(x, y, z)); k.Lathe(new[] { new Vector2(0, 0), new(.12f, 0), new(.12f, .05f), new(.06f, .1f), new(.05f, .32f), new(0, .33f) }, 14, Pal.Iron); k.Pop(); } }
}
