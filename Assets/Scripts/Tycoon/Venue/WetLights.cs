using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yağmurlu gecede yerdeki uzun izler (#928): mekânın tabelası bakana doğru, araba farları yol boyunca, sokak afişleri kendi renginde titrer.
    /// Yalnız ıslak zeminde görünür, kuru gecede kapalıdır. "Less rain" açıkken yarısı çizilir; "Fewer flashes" açıkken titremez.
    public partial class Rain
    {
        /// Aynı renkteki izler: tek mesh, tek malzeme.
        class Trail
        {
            public GameObject go; public Mesh mesh; public Material mat; public Color colour; public float strength;
            public readonly List<Vector3> at = new(); public readonly List<Vector2> uv = new(); public readonly List<int> tri = new();
            /// Yerde yatan iz: ortası, yönü, boyu ve eni.
            public void Add(Vector3 c, Vector2 dir, float len, float wide)
            {
                if (len <= .05f || wide <= .01f) return;
                int v = at.Count;
                Vector3 l = new Vector3(dir.x, 0, dir.y) * (len / 2), w = new Vector3(dir.y, 0, -dir.x) * (wide / 2);
                at.Add(c - w - l); at.Add(c - w + l); at.Add(c + w + l); at.Add(c + w - l);
                uv.Add(new(0, 0)); uv.Add(new(0, 1)); uv.Add(new(1, 1)); uv.Add(new(1, 0));
                tri.Add(v); tri.Add(v + 1); tri.Add(v + 2); tri.Add(v); tri.Add(v + 2); tri.Add(v + 3);
            }
        }
        const float OnRoad = -.146f, OnPavement = -.036f;
        /// En koyu yerlerindeki örtme payı: yolun çizgileri ve yürüyenler altından seçilsin.
        const float SignLight = .4f, HeadLight = .55f, TailLight = .42f, AdvertLight = .36f;

        Site around;
        StreetLife street;
        StreetAdverts adverts;
        Trail sign, heads, tails, posters;
        readonly List<(Transform car, float length, float width)> cars = new();

        /// Testler ve galeri: şu an çizilen iz sayısı.
        public int SignTrails => Count(sign);
        public int CarTrails => Count(heads) + Count(tails);
        public int AdvertTrails => Count(posters);
        static int Count(Trail t) => t != null && t.go.activeSelf ? t.at.Count / 4 : 0;

        /// Farları olanlar ve afişler çevreyle birlikte kurulur; onlarsız yağmur eskisi gibidir.
        internal void Follow(Site site, StreetLife life, StreetAdverts banners)
        {
            (around, street, adverts) = (site, life, banners);
            sign = NewTrail("SignTrail", SignLight); heads = NewTrail("HeadlightTrail", HeadLight); tails = NewTrail("TaillightTrail", TailLight); posters = NewTrail("AdvertTrail", AdvertLight);
            heads.colour = new Color(1.25f, 1.1f, .78f); tails.colour = new Color(1.1f, .12f, .08f); posters.colour = new Color(1.1f, .5f, .22f);
        }
        Trail NewTrail(string name, float strength)
        {
            var t = new Trail { mesh = new Mesh { name = name }, mat = Instantiate(wetMat), strength = strength };
            t.mesh.MarkDynamic();
            t.go = Flat(name, t.mesh, t.mat);
            return t;
        }
        void DropTrails()
        {
            foreach (var t in new[] { sign, heads, tails, posters }) if (t != null) { Kill(t.mesh); Kill(t.mat); }
            sign = heads = tails = posters = null;
        }

        /// Tabelanın rengi: oyuncunun neonu, kulüpte pembe, ötekilerde sıcak sarı.
        static Color SignColour()
        {
            var s = Branding.Current;
            var c = s.sign != "" ? Branding.At(Branding.Neons, s.neon).colour : Game.I?.Venue?.tier == 2 ? Pal.GlowPink : Pal.GlowWarm;
            var p = Palette.Get(c); float low = Mathf.Min(p.r, Mathf.Min(p.g, p.b)) * .55f; // suda renk koyulur, beyazlaşmaz
            return new Color(p.r - low, p.g - low, p.b - low) * 1.7f;
        }

        void ShowTrails(float shine)
        {
            if (sign == null) return;
            bool on = shine > .005f, less = Settings.LessRain, calm = less || Settings.FewerFlashes;
            foreach (var t in new[] { sign, heads, tails, posters }) { t.at.Clear(); t.uv.Clear(); t.tri.Clear(); }
            if (on)
            {
                sign.colour = SignColour();
                SignOnGround(less, calm);
                CarsOnRoad(less, calm);
                if (adverts) foreach (var p in adverts.Spots) for (int i = 0; i < (less ? 1 : 2); i++)
                    posters.Add(new Vector3(p.x + (i - .5f) * .3f + Tremble(p.z + i * 3, calm) * .05f, OnRoad + .003f, p.z), wetToward, 2.1f * (1 + .16f * Tremble(p.z + i, calm)), .34f);
            }
            foreach (var t in new[] { sign, heads, tails, posters })
            {
                bool show = on && t.at.Count > 0;
                if (t.go.activeSelf != show) t.go.SetActive(show);
                if (!show) continue;
                t.mesh.Clear();
                t.mesh.SetVertices(t.at); t.mesh.SetUVs(0, t.uv); t.mesh.SetTriangles(t.tri, 0);
                t.mat.SetColor(Base, WithAlpha(t.colour, t.strength * shine));
            }
        }
        /// Suyun üstünde titreme, -1..1. Yağmurun saatiyle akar, duraklatınca durur.
        float Tremble(float seed, bool calm) => calm ? 0 : .6f * Mathf.Sin(clock * 3.1f + seed * 2.3f) + .4f * Mathf.Sin(clock * 7.3f + seed * 4.1f);

        /// Tabela kapının üstündedir: ışığı kaldırıma ve yola, bakana doğru uzayarak düşer. Kapı duvarı arkada kalınca bina kapatır.
        void SignOnGround(bool less, bool calm)
        {
            if (wetToward.x < .3f) return;
            float door = World.I && World.I.data != null ? HallPlan.DoorX(World.I.data) : around.left;
            float road = around.road?.x ?? around.harborRoad, half = (around.road?.wide ?? 3) / 2, curb = road + half + .3f;
            void Band(float from, float to, float y)
            {
                float a = (door - from) / wetToward.x, b = (door - to) / wetToward.x, mid = (a + b) / 2, len = b - a;
                if (len < .2f) return;
                int n = less ? 2 : 4;
                if (!less) { var body = new Vector2(door, 0) - wetToward * mid; sign.Add(new Vector3(body.x, y - .001f, body.y), wetToward, len * 1.05f, 1.8f); } // çizgileri birleştiren sönük gövde
                for (int i = 0; i < n; i++)
                {
                    float z = ((i + .5f) / n - .5f) * 1.6f + (i * 5 % 4 - 1.5f) * .07f + .05f * Tremble(i * 5 + y, calm);
                    var c = new Vector2(door, z) - wetToward * mid;
                    sign.Add(new Vector3(c.x, y + .001f * i, c.y), wetToward, len * (1.2f - i * 3 % 4 * .13f + .14f * Tremble(i, calm)), .26f + .1f * (i * 7 % 3));
                }
            }
            Band(door - .15f, curb, OnPavement);
            Band(road + half, road - half * .8f, OnRoad);
        }

        /// Farın izi arabanın önünde, stop lambasınınki arkasında uzar. Yolun ucunu aşmaz, virajda kısalır.
        void CarsOnRoad(bool less, bool calm)
        {
            cars.Clear();
            if (street) street.Lit(cars);
            if (around.road == null && Street.I && Street.I.Car) cars.Add((Street.I.Car, Street.I.CarLength, 1.08f));
            float end = around.road?.z0 ?? around.stop?.z0 ?? around.front;
            foreach (var (car, length, width) in cars)
            {
                if (!car) continue;
                var p = transform.InverseTransformPoint(car.position); var f = transform.InverseTransformDirection(-car.forward); var dir = new Vector2(f.x, f.z).normalized;
                float size = car.localScale.x, straight = Mathf.Abs(dir.y);
                void Pair(Trail t, float from, float len, float wide, float seed)
                {
                    len *= size * straight * (1 + .13f * Tremble(seed, calm));
                    var start = new Vector2(p.x, p.z) + dir * (from * size);
                    float way = Mathf.Sign(from);
                    if (dir.y * way < 0) len = Mathf.Min(len, (start.y - end) / straight);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        if (less && e > 0) continue;
                        var c = start + dir * (way * len / 2) + new Vector2(dir.y, -dir.x) * (less ? 0 : e * width * .33f * size);
                        t.Add(new Vector3(c.x, OnRoad + .006f, c.y), dir, len, (less ? width * .7f : wide) * size);
                    }
                }
                Pair(heads, length / 2 - .1f, 3.6f, .36f, p.x + length);
                Pair(tails, -length / 2 + .1f, 1.9f, .26f, p.x + length * 2);
            }
        }
    }
}
