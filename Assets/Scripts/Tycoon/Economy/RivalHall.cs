using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rakip salonun içi (#777): yalnız bakılır. Salon bizimkinin parçalarıyla uzakta kurulur, resmi çekilir ve aynı karede kaldırılır.
    /// Oyuna, kayda ve bizim salona dokunmaz.
    public static class RivalHall
    {
        const int Wide = 1280, High = 720, MostPeople = 30;
        static readonly Vector3 Away = new(0, -600, 0);

        static Texture2D shot;
        static string shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { shot = null; shown = null; }

        static readonly (string type, float x, float z, float rot, float len)[] Coffee =
        {
            ("hilo", -1.9f, 1.3f, 0, 1.8f), ("barbut", 1.6f, 1.5f, 0, 2.2f), ("hilo", -1.2f, -2f, 0, 1.8f),
        };

        /// Rakibin salonu: mahallesindeki mekânın kendisi, başka duvar ve zeminle. Kimlikler sıralı, her açılışta aynı.
        public static LayoutData Layout(District d)
        {
            int tier = (int)d + 1;
            var l = VenueDefs.Of(tier).hall();
            foreach (RenovationKind k in System.Enum.GetValues(typeof(RenovationKind))) l.works.Add(k.ToString());
            // Palette.RoomWalls ve Mats.FloorNames sıraları: yeşil kahve, bordo kulüp, lacivert saray
            (l.room.wall, l.room.floor) = d switch { District.Harbor => (2, 4), District.Market => (0, 10), _ => (1, 1) };
            foreach (var (type, x, z, rot, len) in d switch { District.Harbor => Coffee, District.Market => ClubVenue.Crowded, _ => CasinoVenue.Crowded })
            {
                var item = Catalog.Get(type).NewData();
                (item.id, item.x, item.z, item.rot) = (l.nextId++, x, z, rot);
                if (len > 0) item.len = len;
                l.items.Add(item);
            }
            return l;
        }

        /// Tabelanın harfleri yalnız İngilizcedir: ü u, ı i olur.
        public static string Sign(District d) =>
            string.Concat(Rivals.Name(d).Replace('ı', 'i').Normalize(NormalizationForm.FormD).Where(c => c == ' ' || Glyphs.Has(c)));

        /// Dolu koltuk: gece gelenlerin yarısı aynı anda içeridedir.
        public static int Inside(int guests, int seats) => Mathf.Min(Mathf.CeilToInt(guests / 2f), seats, MostPeople);

        /// Bizden giden krupiyenin yüzü aynıdır, yeleği artık mordur (#840).
        public static Look InTheirVest(FormerDealer f)
        {
            var l = new Worker { role = nameof(Role.Dealer), look = f.look }.MakeLook();
            l.top = Pal.Purple;
            return l;
        }

        /// Resim bir kez çekilir, müşteri sayısı ya da eski krupiyelerimiz değişince yenilenir.
        public static Texture2D Picture(District d, int guests, List<FormerDealer> ours = null)
        {
            string key = $"{d} {guests} {string.Join(",", (ours ?? new()).Select(x => x.name))}";
            if (shot && shown == key) return shot;
            if (shot) Object.Destroy(shot);
            shown = key;
            return shot = Draw(d, guests, ours ?? new());
        }

        static Texture2D Draw(District d, int guests, List<FormerDealer> dealers)
        {
            var (ours, venue, dice) = (World.I, Game.I.Core.venue, Random.state);
            GameObject place = null;
            try
            {
                var l = Layout(d);
                Random.InitState((int)d * 31 + 7);
                // çizimler açık mekâna bakar: o an rakibinki açıktır
                Game.I.Core.venue = new VenueData { tier = (int)d + 1, name = Rivals.Name(d), hall = l, style = new HouseStyle { sign = Sign(d) } };
                place = new GameObject("RivalHall");
                var world = place.AddComponent<World>();
                world.enabled = false; // kendi kaydını yüklemesin
                world.Show(l, false);
                foreach (var p in world.items.Values) p.Lamps(true);
                Fill(world, guests, dealers);
                place.transform.position = Away;
                PersonFigure.Upload();
                return Shoot(l.room);
            }
            finally
            {
                World.I = ours;
                Game.I.Core.venue = venue;
                Random.state = dice;
                if (place) { place.SetActive(false); Object.Destroy(place); }
            }
        }

        static void Fill(World world, int guests, List<FormerDealer> ours)
        {
            var free = new List<Seat>();
            int next = ours.Count; // en son giden ilk masada
            foreach (var p in world.items.Values)
                foreach (var s in p.seats)
                {
                    if (s.spec.kind == SeatKind.Dealer) Sit(world, s, Role.Dealer, Act.Deal, next > 0 ? InTheirVest(ours[--next]) : null);
                    else if (s.spec.kind == SeatKind.Cashier) Sit(world, s, Role.Cashier, Act.Tend);
                    else if (s.spec.kind is SeatKind.Table or SeatKind.Slot or SeatKind.Lounge) free.Add(s);
                }
            for (int n = Inside(guests, free.Count); n > 0; n--)
            {
                int i = Random.Range(0, free.Count);
                var s = free[i];
                free.RemoveAt(i);
                Sit(world, s, Role.Guest, s.spec.kind switch { SeatKind.Table => Act.PlayTable, SeatKind.Slot => Act.PlaySlot, _ => Act.Sit });
            }
        }

        static void Sit(World world, Seat s, Role role, Act act, Look? look = null)
        {
            var body = new GameObject(role.ToString()).AddComponent<PersonBody>();
            body.transform.SetParent(world.transform);
            body.transform.SetPositionAndRotation(s.Pos, Quaternion.Euler(0, s.Yaw, 0));
            body.Init(look ?? Look.For(role));
            (body.seated, body.seatHeight, body.act) = (s.spec.height > .1f, s.Height, act);
            body.PoseAt(Random.value * 6);
            body.enabled = false;
        }

        static Texture2D Shoot(RoomData room)
        {
            var before = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var cam = new GameObject("RivalCam").AddComponent<Camera>();
            try
            {
                cam.CopyFrom(IsoCamera.I.cam);
                cam.enabled = false;
                (cam.clearFlags, cam.backgroundColor, cam.targetTexture) = (CameraClearFlags.SolidColor, new Color(.12f, .15f, .19f), rt);
                float half = (room.w + room.d) / 2 * .7071f + .9f, tall = half * Mathf.Sin(IsoCamera.Pitch * Mathf.Deg2Rad) + World.WallH / 2 + .5f;
                cam.orthographicSize = Mathf.Max(half * High / Wide, tall);
                var rot = Quaternion.Euler(IsoCamera.Pitch, 45, 0);
                cam.transform.SetPositionAndRotation(Away + Vector3.up * World.WallH * .4f - rot * Vector3.forward * IsoCamera.Dist, rot);
                using (new Portraits.Studio()) cam.Render();
                RenderTexture.active = rt;
                var t = new Texture2D(Wide, High, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
                t.Apply();
                return t;
            }
            finally
            {
                RenderTexture.active = before;
                cam.targetTexture = null;
                Object.Destroy(cam.gameObject);
                RenderTexture.ReleaseTemporary(rt);
            }
        }
    }
}
