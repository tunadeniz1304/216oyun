using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salondaki kısa görsel karşılıklar (#694): alınan ve tamir edilen eşya, yeni oda, eğitilen çalışan, toplanan çöp, yer bekleyenin sabrı ve gecenin en çok oynanan masası.
    /// Uçan parçaların hepsi WinSpark'ın havuzundadır. Yalnız görüntüdür: hesaba ve kayda karışmaz, salon yokken ve gece atlanırken çalışmaz.
    /// Eşya, oda ve çalışanı salonun önceki hâliyle karşılaştırarak bulur; satan, tamir eden ve eğiten kod bunu bilmez.
    public class Effects : GameSystem
    {
        public override int Order => 90;

        // ---------- ayar ----------
        const string Key = "settings.effects";
        static bool? fewer;
        /// Ayarlar > Fewer effects: az parça uçar, ışıklar soluktur, yıldız ve sıcak masa ışığı yoktur. Bilgi veren sabır halkası kalır.
        public static bool Fewer
        {
            get => fewer ??= PlayerPrefs.GetInt(Key, 0) == 1;
            set { fewer = value; PlayerPrefs.SetInt(Key, value ? 1 : 0); }
        }
        /// Ayarı diskten yeniden okur.
        public static void Load() => fewer = null;

        static World W => World.I;
        static bool Hidden => !W || W.nav == null || !Crowd.I || Game.I is not { Skipping: false };

        public static void Show(Spark kind, Vector3 at, float wide = 1) { if (!Hidden) WinSpark.Show(kind, at, wide); }

        // ---------- ne değişti ----------
        /// Toplu tamirde ve kaydı açınca salon ışığa boğulmasın.
        public const int MostAtOnce = 3;
        LayoutData hall;
        readonly Dictionary<int, (int wear, bool broken)> items = new();
        readonly Dictionary<int, int> skills = new();
        readonly HashSet<string> rooms = new();
        readonly List<ItemData> bought = new(), mended = new();
        float next;

        public override void BuildUI(TycoonHud hud) { if (W) W.Changed += Compare; }
        public override void MovedIn() => hall = null;

        void Compare()
        {
            if (Game.I != G) { if (W) W.Changed -= Compare; return; }
            Look();
        }

        /// Son bakıştan beri değişenleri gösterir. Yeni açılan salonda yalnız ezberler.
        public void Look()
        {
            var now = G.Venue?.hall;
            if (now == null) return;
            bool show = now == hall && !Hidden;
            hall = now;

            bought.Clear(); mended.Clear();
            foreach (var d in now.items)
            {
                if (!items.TryGetValue(d.id, out var was)) bought.Add(d);
                else if (was.broken && !d.broken || d.wear < was.wear) mended.Add(d);
            }
            items.Clear();
            foreach (var d in now.items) items[d.id] = (d.wear, d.broken);
            if (show) { Each(bought, Spark.Buy); Each(mended, Spark.Repair); }

            foreach (var z in now.rooms) if (!rooms.Contains(z.room) && show) Show(Spark.Room, new Vector3(z.x, .1f, z.z), 1.6f);
            rooms.Clear();
            foreach (var z in now.rooms) rooms.Add(z.room);

            if (G.Find<Staff>() is not { } staff) return;
            foreach (var w in staff.All)
                if (show && skills.TryGetValue(w.id, out int skill) && w.skill > skill && Crowd.I.all.Find(a => a && a.worker == w) is { } body) Show(Spark.Level, body.transform.position + Vector3.up * 1.5f);
            skills.Clear();
            foreach (var w in staff.All) skills[w.id] = w.skill;
        }
        void Each(List<ItemData> list, Spark kind)
        {
            for (int i = 0; i < list.Count && i < MostAtOnce; i++)
                if (W.items.TryGetValue(list[i].id, out var p) && p) Show(kind, Top(p));
        }
        static Vector3 Top(PlacedItem p) => p.transform.position + Vector3.up * (p.def.wall ? 0 : p.built.height * p.data.scale);

        // ---------- gece ----------
        NightSim Sim => G.Find<NightShift>()?.Sim;
        public override void NightStart() { Clear(); next = 0; }
        public override void NightEnd(NightReport report) => Clear();
        void Clear()
        {
            HotTable = 0;
            played.Clear();
            WinSpark.HideAll();
            foreach (var r in rings) if (r) r.gameObject.SetActive(false);
            if (glow) glow.gameObject.SetActive(false);
        }

        public override void Tick(float dt)
        {
            if (Hidden || Sim == null) return;
            Rings();
            if ((next -= dt) <= 0)
            {
                next = HotEvery;
                Look(); // gece tamir edilen makine ve eğitilen çalışan salonu değiştirmez
                PickHot();
            }
            Glow();
        }

        // ---------- sabır halkası ----------
        /// Halka bu paydan sonra görünür: hemen yer bulan için yanıp sönmesin.
        public const float RingFrom = .35f;
        const int Parts = 24;
        static readonly Mesh[] arcs = new Mesh[Parts + 1];
        static readonly int Col = Shader.PropertyToID("_BaseColor");
        readonly List<MeshRenderer> rings = new();
        MaterialPropertyBlock paint;
        /// Şu an kaç misafirin ayağında halka var?
        public int Waiting { get; private set; }

        void Rings()
        {
            Waiting = 0;
            var floor = G.Find<NightFloor>();
            if (floor == null) return;
            foreach (var g in Sim.Inside)
            {
                float used = Sim.Used(g);
                if (used < RingFrom || floor.BodyOf(g) is not { } a) continue;
                if (Waiting == rings.Count) rings.Add(Flat("Patience", W.transform));
                var r = rings[Waiting++];
                if (!r) r = rings[Waiting - 1] = Flat("Patience", W.transform);
                r.gameObject.SetActive(true);
                r.transform.position = new Vector3(a.Pos2.x, .03f, a.Pos2.y);
                float left = Mathf.Clamp01((1 - used) / (1 - RingFrom));
                r.GetComponent<MeshFilter>().sharedMesh = Arc(Mathf.CeilToInt(left * Parts));
                Paint(r, Color.Lerp(new Color(.85f, .25f, .2f, .85f), new Color(.95f, .75f, .25f, .75f), left));
            }
            for (int i = Waiting; i < rings.Count; i++) if (rings[i]) rings[i].gameObject.SetActive(false);
        }

        /// Kalan süre kadar uzun yay: yarıçapı .34, kalınlığı .06.
        static Mesh Arc(int parts)
        {
            parts = Mathf.Clamp(parts, 1, Parts);
            if (arcs[parts]) return arcs[parts];
            var v = new Vector3[(parts + 1) * 2];
            var tri = new int[parts * 6];
            for (int i = 0; i <= parts; i++)
            {
                float a = i * Mathf.PI * 2 / Parts;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                (v[i * 2], v[i * 2 + 1]) = (way * .28f, way * .34f);
                if (i == parts) break;
                int o = i * 2, t = i * 6;
                (tri[t], tri[t + 1], tri[t + 2], tri[t + 3], tri[t + 4], tri[t + 5]) = (o, o + 1, o + 2, o + 2, o + 1, o + 3);
            }
            var m = new Mesh { name = "PatienceArc", vertices = v, triangles = tri };
            m.RecalculateBounds();
            return arcs[parts] = m;
        }

        MeshRenderer Flat(string name, Transform under)
        {
            var g = new GameObject(name);
            g.transform.SetParent(under, false);
            g.AddComponent<MeshFilter>();
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Overlay;
            r.receiveShadows = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }
        void Paint(MeshRenderer r, Color c)
        {
            paint ??= new MaterialPropertyBlock();
            paint.SetColor(Col, c);
            r.SetPropertyBlock(paint);
        }

        // ---------- sıcak masa ----------
        /// Kaç saniyede bir seçilir, en az kaç kişi oynamalı?
        public const float HotEvery = 4;
        public const int HotPlayers = 3;
        /// Son saniyelerde üstünde en çok para dönen masa ya da makine; yoksa 0.
        public int HotTable { get; private set; }
        readonly Dictionary<int, int> played = new();
        Transform glow;
        const int Layers = 5;

        void PickHot()
        {
            int most = 0;
            HotTable = 0;
            foreach (var t in Sim.Plan.tables)
            {
                int bets = t.bets - played.GetValueOrDefault(t.id);
                played[t.id] = t.bets;
                if (t.open && t.players.Count >= HotPlayers && bets > most) (HotTable, most) = (t.id, bets);
            }
        }
        /// Işığın masanın kenarından taşan payı, metre.
        const float Spill = .9f;
        /// Masanın altından taşan sıcak ışık.
        void Glow()
        {
            bool on = !Fewer && HotTable != 0 && W.items.TryGetValue(HotTable, out var p) && p;
            if (!on) { if (glow) glow.gameObject.SetActive(false); return; }
            if (!glow)
            {
                glow = new GameObject("HotTable").transform;
                glow.SetParent(W.transform, false);
                for (int i = 0; i < Layers; i++) // iç içe daireler: kenarı yumuşak kalır
                {
                    var r = Flat("Light", glow);
                    r.GetComponent<MeshFilter>().sharedMesh = WinSpark.Flat;
                    r.transform.localPosition = Vector3.up * (i * .002f);
                    r.transform.localScale = Vector3.one * (1 - i * .11f);
                    Paint(r, new Color(1, .72f, .24f, .075f));
                }
            }
            // odanın içinde kalır: ışık duvardan sokağa taşmaz
            var o = W.items[HotTable].Footprint;
            var room = HallPlan.At(W.data, o.c);
            Vector2 far = o.Extents + Vector2.one * Spill, low = Vector2.Max(o.c - far, room.min), high = Vector2.Min(o.c + far, room.max);
            glow.gameObject.SetActive(true);
            glow.position = new Vector3((low.x + high.x) / 2, .02f, (low.y + high.y) / 2);
            glow.localScale = new Vector3((high.x - low.x) / 2, 1, (high.y - low.y) / 2);
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Row("Effects on screen", () => $"{WinSpark.Flying} of {WinSpark.Limit} pieces, {Waiting} waiting", ("Show all", () =>
            {
                if (Hidden) return;
                var at = Crowd.I.DoorInside;
                int i = 0;
                foreach (Spark k in System.Enum.GetValues(typeof(Spark))) WinSpark.Show(k, new Vector3(at.x + 1 + i++ * .9f, .6f, at.y));
            }), ("Fewer effects", () => Fewer = !Fewer));
        }
    }
}
