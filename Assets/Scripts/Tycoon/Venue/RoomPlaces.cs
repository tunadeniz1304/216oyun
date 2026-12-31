using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Binada oda açılabilecek boş yer (#991). left ve width, oda ön kenardaymış gibidir (HallPlan.Plain); area dünyadaki yeridir.
    public class RoomPlace
    {
        public int edge; public float left, width; public Rect area;
        public List<RoomDef> rooms = new(); // buraya sığanlar
    }

    public partial class Rooms
    {
        /// Boş yerler ve her birine sığan, daha alınmamış odalar. Hiçbir oda sığmayan boşluk sayılmaz.
        public static List<RoomPlace> Places()
        {
            var list = new List<RoomPlace>();
            if (Hall == null || Hall.rooms.Count >= Limit) return list;
            var free = OnSale.FindAll(r => !r.outside && !Has(r.kind) && Lot(r.kind) != null);
            if (Spread)
                foreach (int edge in new[] { HallPlan.AtFront, HallPlan.AtBack, HallPlan.AtRight })
                {
                    var fit = free.FindAll(r => RoomEdges.Suits(r.kind.ToString(), edge) && RoomEdges.First(Hall, r.kind.ToString(), Sizes(r.kind)[0], false, edge) != null);
                    if (fit.Count == 0) continue;
                    // yer, oraya sığan odaların açılacağı yerlerin hepsini kaplar: duvardaki eşya odayı kenar boyunca kaydırabilir
                    var here = new RoomPlace { edge = edge, rooms = fit };
                    var zones = fit.SelectMany(r => Sizes(r.kind).Where(w => RoomEdges.First(Hall, r.kind.ToString(), w, false, edge) != null).Select(w => HallPlan.Of(HallPlan.Plain(Plot(r.kind, w, here))))).ToList();
                    here.left = zones.Min(z => z.xMin);
                    here.width = zones.Max(z => z.xMax) - here.left;
                    here.area = HallPlan.Out(edge, Rect.MinMaxRect(here.left, zones.Min(z => z.yMin), here.left + here.width, zones.Max(z => z.yMax)));
                    list.Add(here);
                }
            else
                foreach (var (a, b) in RoomOrder.Gaps(Hall))
                {
                    var fit = free.FindAll(r => Sizes(r.kind)[0] <= b - a + .01f);
                    if (fit.Count > 0) list.Add(new RoomPlace { edge = HallPlan.AtFront, left = a, width = b - a, area = Area(a, b - a), rooms = fit });
                }
            return list;
        }

        /// Gündüz, ilk gecenin anlatımı bitince.
        public bool PlacesOpen => G.Phase == Phase.Day && G.Venue != null && G.Find<FirstNight>()?.Guiding != true;

        // ---------- seçme penceresi ----------
        public const string PickTitle = "Open a room here";
        VisualElement pick; RoomPlace picked;

        public void Pick(RoomPlace here)
        {
            Forget();
            TycoonHud.I.Window(PickTitle, p =>
            {
                p.AddToClassList("rooms-pick-window");
                picked = here;
                pick = TycoonHud.Box("rooms-pick-list", TycoonHud.Scroll("rooms-pick-scroll", p), true);
                p.RegisterCallback<DetachFromPanelEvent>(_ => Forget());
                FillPick();
            }, "Rooms");
        }

        void FillPick()
        {
            if (pick?.panel == null || G.Venue == null) return;
            pick.Clear();
            foreach (var r in picked.rooms) if (!Has(r.kind)) PickCard(pick, r, picked);
        }

        /// Kısa kart: resim, fiyat, kira, tek cümle.
        void PickCard(VisualElement list, RoomDef r, RoomPlace here)
        {
            var card = TycoonHud.Box("rooms-pick-card", list, true);
            var pic = TycoonHud.Box("rooms-pick-pic", card);
            pic.style.backgroundColor = Paint(r);
            if (Resources.Load<Texture2D>("Rooms/" + r.kind) is { } tex) pic.style.backgroundImage = tex;
            var text = TycoonHud.Box("rooms-pick-text", card);
            var head = TycoonHud.Box("rooms-head", text);
            head.Add(Hud.Text(r.name, "rooms-name"));
            text.Add(Hud.Text(Short(r), "rooms-about"));
            AddBehaviorTags(text, r.kind, false);
            var side = TycoonHud.Box("rooms-side", text);
            BuySide(card, head, text, side, r, Sizes(r.kind).Where(w => w <= here.width + .01f).ToArray(), null, here);
        }
        /// Anlatımın ilk cümlesi.
        public static string Short(RoomDef r) => r.about.IndexOf(". ") is var i and >= 0 ? r.about[..(i + 1)] : r.about;
    }

    /// Boş oda yerleri gündüz zeminde hafifçe görünür; üstüne gelince parlar, basınca o yere sığan odalar açılır (#991).
    public class PlaceView : MonoBehaviour
    {
        static readonly int Col = Shader.PropertyToID("_BaseColor");
        static readonly Color Tint = new(1, .72f, .2f);
        const float Height = .04f, Line = .1f, Inset = .15f;

        class Mark { public RoomPlace place; public MeshRenderer fill, rim; public Mesh a, b; }
        readonly List<Mark> marks = new();
        Rooms rooms; MaterialPropertyBlock paint; Vector2 pressAt; Mark press;
        bool drawnShow, dirty;
        int drawnOnSaleCount;
        float drawnW, drawnD;
        readonly List<string> drawnWorks = new();
        readonly List<(string room, float x, float z, float w)> drawnRooms = new();

        /// Şu an salonda görünen yerler.
        public IEnumerable<RoomPlace> Shown => marks.Select(m => m.place);
        /// Farenin üstünde durduğu yer.
        public RoomPlace Over { get; private set; }

        public static PlaceView Attach(TycoonHud hud, Rooms rooms)
        {
            var v = new GameObject("RoomPlaces").AddComponent<PlaceView>();
            v.transform.SetParent(hud.transform, false);
            v.rooms = rooms;
            return v;
        }
        World heard;
        void Again() => dirty = true; // duvardaki eşya odanın yerini değiştirebilir
        void Awake() => paint = new MaterialPropertyBlock();
        void OnDestroy() { if (heard) heard.Changed -= Again; Clear(); }

        void Clear()
        {
            foreach (var m in marks) { Destroy(m.a); Destroy(m.b); if (m.fill) Destroy(m.fill.gameObject); if (m.rim) Destroy(m.rim.gameObject); }
            marks.Clear();
            Over = null; press = null;
        }

        void LateUpdate()
        {
            var b = BuildController.I;
            bool show = rooms.PlacesOpen && World.I && World.I.data == Game.I?.Venue?.hall && b && !Decorating.On && !VenueIntro.Playing && !Narrator.ScenePlaying && !PhotoMode.On;
            if (heard != World.I) { if (heard) heard.Changed -= Again; heard = World.I; if (heard) heard.Changed += Again; }
            if (!show)
            {
                if (drawnShow) { drawnShow = false; dirty = false; Clear(); }
                return;
            }
            var hall = Game.I.Venue.hall;
            if (!SameState(hall))
            {
                SaveState(hall);
                Clear();
                foreach (var p in Rooms.Places()) marks.Add(Make(p));
            }
            if (marks.Count == 0) return;

            var m = Mouse.current;
            Mark over = null;
            var at = m?.position.ReadValue() ?? default;
            if (m != null && b.mode == BuildController.Mode.Idle && !TycoonHud.I.Blocks && !TycoonHud.I.WindowOpen && !Hud.I.PointerOverUI && !IsoCamera.I.Dragging) over = Hit(IsoCamera.I.cam.ScreenPointToRay(at));
            Over = over?.place;
            foreach (var x in marks) { Paint(x.fill, x == over ? .4f : .18f); Paint(x.rim, x == over ? 1 : .75f); }
            if (m == null) return;
            if (m.leftButton.wasPressedThisFrame) { press = over; pressAt = at; }
            if (!m.leftButton.wasReleasedThisFrame) return;
            if (press != null && press == over && (at - pressAt).sqrMagnitude < 90) { Sfx.Play("click"); rooms.Pick(over.place); }
            press = null;
        }

        bool SameState(LayoutData l)
        {
            if (dirty || !drawnShow) return false;
            if (drawnOnSaleCount != Rooms.OnSale.Count || drawnW != l.room.w || drawnD != l.room.d) return false;
            if (drawnWorks.Count != l.works.Count || drawnRooms.Count != l.rooms.Count) return false;
            for (int i = 0; i < l.works.Count; i++) if (l.works[i] != drawnWorks[i]) return false;
            for (int i = 0; i < l.rooms.Count; i++)
            {
                var a = l.rooms[i]; var b = drawnRooms[i];
                if (a.room != b.room || Mathf.Abs(a.x - b.x) >= .005f || Mathf.Abs(a.z - b.z) >= .005f || Mathf.Abs(a.w - b.w) >= .005f) return false;
            }
            return true;
        }

        void SaveState(LayoutData l)
        {
            drawnShow = true;
            dirty = false;
            drawnOnSaleCount = Rooms.OnSale.Count;
            drawnW = l.room.w;
            drawnD = l.room.d;
            drawnWorks.Clear();
            for (int i = 0; i < l.works.Count; i++) drawnWorks.Add(l.works[i]);
            drawnRooms.Clear();
            for (int i = 0; i < l.rooms.Count; i++)
            {
                var z = l.rooms[i];
                drawnRooms.Add((z.room, z.x, z.z, z.w));
            }
        }

        /// Işının değdiği boş yer. Önünde eşya varsa eşya seçilir.
        Mark Hit(Ray ray)
        {
            if (Mathf.Abs(ray.direction.y) < 1e-4f || Physics.Raycast(ray, out var hit, 200) && hit.collider.GetComponent<PlacedItem>()) return null;
            var p = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            var mark = marks.Find(m => m.place.area.Contains(new Vector2(p.x, p.z)));
            return mark != null && !Behind(p, -ray.direction / Mathf.Abs(ray.direction.y)) ? mark : null;
        }

        /// Yer duvarın arkasında mı kalıyor? Duvara basınca pencere açılmasın. up: göze doğru, bir metre yükselince alınan yol.
        static bool Behind(Vector3 p, Vector3 up)
        {
            var l = World.I.data;
            float top = World.I.WallsDown ? RoomView.LowH : World.WallH;
            for (float y = .1f; y < top; y += .1f)
            {
                var q = p + up * y; var at = new Vector2(q.x, q.z);
                if (HallPlan.Hall(l).Contains(at)) return true;
                for (int i = 0; i < l.rooms.Count; i++) if (HallPlan.Of(l.rooms[i]).Contains(at)) return true;
            }
            return false;
        }

        Mark Make(RoomPlace p)
        {
            var r = Rect.MinMaxRect(p.area.xMin + Inset, p.area.yMin + Inset, p.area.xMax - Inset, p.area.yMax - Inset);
            var m = new Mark { place = p };
            m.fill = Quads("Place", out m.a, r);
            // kenar çizgisi ve ortadaki artı
            var c = r.center; const float arm = .55f, half = .09f;
            m.rim = Quads("PlaceRim", out m.b,
                Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, r.yMin + Line), Rect.MinMaxRect(r.xMin, r.yMax - Line, r.xMax, r.yMax),
                Rect.MinMaxRect(r.xMin, r.yMin + Line, r.xMin + Line, r.yMax - Line), Rect.MinMaxRect(r.xMax - Line, r.yMin + Line, r.xMax, r.yMax - Line),
                Rect.MinMaxRect(c.x - arm, c.y - half, c.x + arm, c.y + half), Rect.MinMaxRect(c.x - half, c.y + half, c.x + half, c.y + arm), Rect.MinMaxRect(c.x - half, c.y - arm, c.x + half, c.y - half));
            return m;
        }

        MeshRenderer Quads(string name, out Mesh mesh, params Rect[] all)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            mesh = new Mesh { name = name };
            mesh.vertices = all.SelectMany(r => new[] { new Vector3(r.xMin, Height, r.yMin), new Vector3(r.xMin, Height, r.yMax), new Vector3(r.xMax, Height, r.yMax), new Vector3(r.xMax, Height, r.yMin) }).ToArray();
            mesh.triangles = all.SelectMany((_, i) => new[] { 0, 1, 2, 0, 2, 3 }.Select(n => i * 4 + n)).ToArray();
            mesh.normals = Enumerable.Repeat(Vector3.up, all.Length * 4).ToArray();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = g.AddComponent<MeshRenderer>();
            r2.sharedMaterial = Mats.Overlay;
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r2.receiveShadows = false;
            return r2;
        }

        void Paint(MeshRenderer r, float alpha)
        {
            paint.SetColor(Col, new Color(Tint.r, Tint.g, Tint.b, alpha));
            r.SetPropertyBlock(paint);
        }
    }
}
