using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Güvenlik odası (#993). Kamera sırayla ister: oda, içinde kamera masası, masanın başında bir fedai.
    /// Masa boşsa kameralar yarım güçle çalışır: güvenlik puanı ve soygun payı yarıya iner, hileciyi iki kat geç fark eder.
    /// Odası olmayan ya da odası daha yapılan (#1163) mekânda kameralar tam güçtedir: oda gelmeden önceki kayıtlar bozulmasın. Oda satılmadığı için bu bir kaçış yolu olmaz.
    public class SecurityRoom : GameSystem
    {
        public const string Desk = "cameradesk", Camera = "camera";
        /// Masada kimse yokken kameranın gücü.
        public const float HalfPower = .5f;
        public const string NoRoom = "Needs a security room", NoDesk = "Needs a camera desk", NoGuard = "Needs a bouncer at the desk";
        public const string Alone = "Half power: no bouncer at the desk.";

        public static bool IsDesk(ItemData d) => d?.type == Desk;
        /// Salondaki kamera masası, yoksa null.
        public static ItemData DeskOf(Game g) => g?.Venue?.hall?.items.Find(IsDesk);
        /// Masaya atanmış fedai, yoksa null.
        public static Worker Watcher(Game g) => g?.Find<Staff>()?.WatcherOf(DeskOf(g)?.id ?? 0);
        /// Ekranların başında biri var mı? Odayı su basmışsa yoktur.
        public static bool Manned(Game g) => Watcher(g) != null && g.OutOfUse(DeskOf(g)) == null;
        /// Kameraların gücü: 1 ya da HalfPower.
        public static float Power(Game g) => !Rooms.Ready(RoomKind.Security) || Manned(g) ? 1 : HalfPower;

        /// Kamera almak için eksik olan ilk şey; hepsi tamamsa null.
        public static string Missing(Game g) =>
            !Rooms.Has(RoomKind.Security) ? NoRoom : Rooms.Unfinished(RoomKind.Security) ? Rooms.OpensLater : DeskOf(g) == null ? NoDesk : Watcher(g) == null ? NoGuard : null;

        /// İkinci masanın işi yoktur. Alınabiliyorsa null.
        public static string WhyNoMore(LayoutData hall, string type, int id) =>
            type == Desk && hall != null && hall.items.Exists(i => i.type == Desk && i.id != id) ? "One camera desk is enough" : null;

        public override void Mods(ModSheet m)
        {
            if (G.Venue == null || Power(G) >= 1) return;
            float all = G.Venue.hall.items.Where(d => d.type == Camera && G.OutOfUse(d) == null).Sum(d => ItemStats.Value(d, Mod.Security));
            if (all > 0) m.Add(Mod.Security, -all * (1 - HalfPower), "No bouncer at the camera desk");
        }

        public override void BuildUI(TycoonHud hud)
        {
            if (Application.isPlaying) SecurityScreens.Attach(hud);
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Row("Cameras need", () => Missing(G) ?? "Nothing");
            m.Button("Next camera step", () => { if (NextStep() is { } why) Hud.I.Toast(why); });
        }
        /// Eksik olan ilk şeyi bedava verir. Olmazsa nedenini söyler.
        public string NextStep()
        {
            if ((G.Venue?.tier ?? 1) < 2) return "Opens at venue 2";
            if (G.Phase != Phase.Day) return "Only by day";
            switch (Missing(G))
            {
                case NoRoom: return G.Find<Rooms>()?.OpenFree(RoomKind.Security) == true ? null : RoomOrder.NoSpace;
                case NoDesk: return G.Find<ItemShop>()?.Gift(Catalog.Get(Desk)) == true ? null : "No free spot";
                case NoGuard:
                    var s = G.Find<Staff>();
                    s.Assign(s.All.FirstOrDefault(w => w.Role == Role.Guard) ?? s.ForceHire(Role.Guard), DeskOf(G).id);
                    return null;
                case Rooms.OpensLater: return Rooms.OpensLater;
                default: return "Nothing is missing";
            }
        }
    }

    /// Kamera masası. Yalnız güvenlik odasına konur (RoomDefs.only). Modeli Tools/item_models/m3.py'de.
    public class CameraDesk : ItemPack
    {
        public override string Key => SecurityRoom.Desk;
        public override string EnglishName => "Camera desk";
        public override int Venue => 2;
        public override string Does => "A bouncer sits here and watches the cameras.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Equipment, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.CameraDesk };
        public override ItemStat MakeStats() => new() { price = 1200 };
    }

    /// Masanın altı ekranı. Fedai otururken salonun küçük bir resmi durur, kimse yokken ekranlar koyudur.
    /// Resim her karede çizilmez: ekranlar yanınca bir kez, sonra Every saniyede bir çekilir. Altı ekran aynı resmin altı ayrı parçasını gösterir.
    public class SecurityScreens : MonoBehaviour
    {
        public const float Every = 30;
        const int Wide = 384, High = 192;
        /// Ekranların masadaki yeri; modeldeki tüplerin hemen önü.
        public const float First = -.52f, Step = .5f, Low = 1.275f, Up = .46f, Front = -.003f, W = .37f, H = .3f;
        /// Yan yana ekranlar resmin yan yana parçalarını göstermesin: altı ayrı kameraya benzesin.
        static readonly int[] part = { 4, 0, 5, 2, 3, 1 };

        MeshRenderer screens;
        Mesh mesh;
        Material mat;
        RenderTexture picture;
        float next, look;
        bool seated;
        string missing;
        PlacedItem lastDesk;
        bool? lastDeskLit;
        MaterialPropertyBlock darkBlock;

        /// Masa boşken modelin kendi mavi ekranlarını söndürür, biri oturunca geri açar.
        void SetDeskScreens(PlacedItem desk, bool lit)
        {
            if (lastDesk == desk && lastDeskLit == lit) return;
            lastDesk = desk; lastDeskLit = lit;
            if (!lit && darkBlock == null)
            {
                darkBlock = new MaterialPropertyBlock();
                darkBlock.SetColor("_BaseColor", new Color(.06f, .07f, .09f));
                darkBlock.SetColor("_EmissionColor", Color.black);
            }
            foreach (var r in desk.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && mats[i].name.Contains("s_cam"))
                        r.SetPropertyBlock(lit ? null : darkBlock, i);
            }
        }

        public static SecurityScreens I { get; private set; }
        public bool Lit => screens && screens.enabled;
        /// Kaç kez resim çekildi? Galeri her karede çekilmediğine bakar.
        public int Shots { get; private set; }

        public static void Attach(Component to) => new GameObject("SecurityScreens").AddComponent<SecurityScreens>().transform.SetParent(to.transform, false);

        /// Altı ekranın köşeleri, masanın kendi ölçüsünde; yüzleri -z'ye bakar.
        public static Mesh Panes()
        {
            var points = new List<Vector3>(); var uv = new List<Vector2>(); var corners = new List<int>();
            for (int i = 0; i < part.Length; i++)
            {
                float x = First + i % 3 * Step, y = Low + i / 3 * Up;
                var from = new Vector2(part[i] % 3 / 3f, part[i] / 3 / 2f);
                int at = points.Count;
                foreach (var (e, u) in new[] { (0, 0), (0, 1), (1, 1), (1, 0) })
                {
                    points.Add(new Vector3(x + (e - .5f) * W, y + (u - .5f) * H, Front));
                    uv.Add(from + new Vector2(e / 3f, u / 2f));
                }
                corners.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }
            var m = new Mesh { name = "SecurityScreens" };
            m.SetVertices(points); m.SetUVs(0, uv); m.SetTriangles(corners, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        void Awake()
        {
            I = this;
            picture = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32) { name = "SecurityScreens" };
            mat = Instantiate(Resources.Load<Material>("Mats/Overlay"));
            mat.SetTexture("_BaseMap", picture);
            mat.SetColor("_BaseColor", new Color(.78f, .9f, .86f)); // eski tüp ekranın soluk yeşili
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh = Panes();
            screens = gameObject.AddComponent<MeshRenderer>();
            screens.sharedMaterial = mat;
            screens.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            screens.receiveShadows = false;
            screens.enabled = false;
        }
        void OnDestroy() { if (I == this) I = null; Destroy(mesh); Destroy(mat); if (picture) { picture.Release(); Destroy(picture); } }

        void LateUpdate()
        {
            var g = Game.I;
            if ((look -= Time.unscaledDeltaTime) <= 0)
            {
                look = .5f;
                seated = StaffFloor.WatcherSeated(g);
                // oda, masa ya da görevli değişince dükkândaki kamera kartı da yenilenir
                string now = SecurityRoom.Missing(g);
                if (now != missing) { missing = now; if (Hud.I) Hud.I.Restock(); }
            }
            PlacedItem desk = null;
            bool hasDesk = SecurityRoom.DeskOf(g) is { } d && World.I && World.I.items.TryGetValue(d.id, out desk) && desk;
            bool lit = seated && hasDesk;
            if (hasDesk) SetDeskScreens(desk, lit);
            if (!lit) { screens.enabled = false; next = 0; return; }
            transform.SetPositionAndRotation(desk.transform.position, desk.transform.rotation);
            transform.localScale = desk.transform.lossyScale;
            if (screens.enabled && Time.time < next) return;
            screens.enabled = true;
            next = Time.time + Every;
            Shoot();
        }

        /// Salonu oyuncunun açısından, bütünüyle ve küçük çeker.
        void Shoot()
        {
            if (!IsoCamera.I || !IsoCamera.I.cam || World.I.data == null) return;
            var g = new GameObject("SecurityCam");
            var cam = g.AddComponent<Camera>();
            cam.CopyFrom(IsoCamera.I.cam);
            cam.enabled = false;
            cam.targetTexture = picture;
            cam.aspect = Wide / (float)High;
            var hall = HallPlan.Hall(World.I.data);
            cam.orthographicSize = Mathf.Max(hall.height, hall.width / 2) * .42f;
            var rot = Quaternion.Euler(IsoCamera.Pitch, IsoCamera.I.Yaw, 0);
            g.transform.SetPositionAndRotation(new Vector3(hall.center.x, .7f, hall.center.y) - rot * Vector3.forward * IsoCamera.Dist, rot);
            cam.Render();
            cam.targetTexture = null;
            Destroy(g);
            Shots++;
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public static void CameraDesk(Shape s)
        {
            FromFile(s, "monitordesk");
            s.Seat(V(-.05f, 0, -.72f), 0, .45f, SeatKind.Guard);
            s.Foot(1.62f, 1.34f, 0, -.36f);
            s.o.height = 1.98f;
        }
    }
}
