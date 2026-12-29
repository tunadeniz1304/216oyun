using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yeni oda bir gecede yapılır (#992). Alındığı gün eşyası dizilebilir; o gece kapısında perde ve iskele durur, içeri girilmez, hiçbir şeyi çalışmaz.
    /// Hangi sabah açılacağı odanın kendi kaydındadır (RoomZone.opens): kapanışta, atlanan gecede ve kayıttan dönünce ayrıca bir şey yapmak gerekmez.
    public partial class Rooms
    {
        public const string OpensLater = "Opens tomorrow morning";

        public static bool Unfinished(RoomZone z) => z != null && Game.I is { } g && z.opens > g.Night;
        public static bool Unfinished(RoomKind kind) => Unfinished(Zone(kind));
        /// Oda alınmış ve yapımı bitmiş mi? Has yalnız alınmış mı diye bakar.
        public static bool Ready(RoomKind kind) => Has(kind) && !Unfinished(kind);

        /// Alınırsa bir gece beklenir mi? İlk gece ve her mekânın ilk odası (rehberin istediği) beklemez.
        /// Ön yüz de beklemez: kahvehane tarafı salonun giriş yoludur, ötekiler oda değildir.
        public bool Waits(RoomDef r) => r.kind != RoomKind.Front && !r.outside && G.Night > 1 && Hall is { rooms: { Count: > 0 } };

        public override string OutOfUse(ItemData d)
        {
            if (Hall == null || !Hall.rooms.Exists(Unfinished)) return null;
            var at = HallPlan.Spot(Hall, d);
            foreach (var z in Hall.rooms) if (Unfinished(z) && HallPlan.Of(z).Contains(at)) return OpensLater;
            return null;
        }

        /// Kapı gece yürüyüşe kapanır, sabah açılır (HallPlan.Blocks).
        public override void NightStart() { if (Hall?.rooms.Exists(Unfinished) == true) Redraw(); }
        /// Bu sabah açılan odaların perdesi iner.
        public override void DayStart()
        {
            if (Hall == null || !Hall.rooms.Exists(z => z.opens == G.Night)) return;
            Redraw();
            RoomCurtain.Drop();
        }
        static void Redraw() { if (World.I && World.I.data == Hall) World.I.Extend(_ => { }); } // geri alma listesi kalır
    }

    /// Yapımı süren odaların kapısındaki perde ve iskele. Salon her değiştiğinde yeniden kurulur; açılış sabahı perde yere düşer, iskele kalkar.
    public class RoomCurtain : MonoBehaviour
    {
        const float Wait = .7f, Fall = .55f, Rest = .5f, Away = .35f;
        static readonly List<RoomCurtain> all = new();
        /// Şu an kapısında perde duran odalar.
        public static IReadOnlyList<RoomCurtain> All => all;

        public string Room { get; private set; }
        public bool Falling { get; private set; }
        readonly List<Transform> cloths = new(), frames = new();
        float t;

        /// World.Changed'e bağlanır.
        public static void Place()
        {
            var w = World.I;
            var hall = Game.I?.Venue?.hall;
            bool here = w && w.data != null && w.data == hall && !Game.I.OnBoat;
            foreach (var c in all.ToArray()) if (!c.Falling || !here) c.Clear();
            if (!here) return;
            foreach (var z in hall.rooms) if (Rooms.Unfinished(z)) Build(w, z);
        }

        /// Bu sabah açılan odaların perdesini indirir. "Fewer effects" açıkken perde hiç görünmeden kalkar, ses yine duyulur.
        public static void Drop()
        {
            var w = World.I;
            if (!w || Game.I?.Venue?.hall is not { } hall || w.data != hall) return;
            bool show = Application.isPlaying && !Effects.Fewer;
            foreach (var z in hall.rooms)
            {
                if (z.opens != Game.I.Night) continue;
                var at = HallPlan.AtDoor(w.data, z, .01f);
                Sfx.Now("curtain", new Vector3(at.x, 1.1f, at.y), .42f);
                if (show) Build(w, z).Falling = true;
            }
        }

        static RoomCurtain Build(World w, RoomZone z)
        {
            var c = new GameObject("Curtain " + z.room).AddComponent<RoomCurtain>();
            c.transform.SetParent(w.transform, false);
            var at = HallPlan.AtDoor(w.data, z, .01f);
            c.transform.localPosition = new Vector3(at.x, 0, at.y);
            c.transform.localRotation = Quaternion.Euler(0, HallPlan.Yaw(z.edge), 0);
            c.Room = z.room;
            // kapının iki yüzünde de durur: ön kenardaki odalara arkadan bakılır, salon tarafı görünmez
            foreach (bool inside in new[] { false, true })
            {
                var side = new GameObject(inside ? "Room side" : "Hall side").transform;
                side.SetParent(c.transform, false);
                if (inside) { side.localPosition = new Vector3(0, 0, -HallPlan.Wall - .02f); side.localRotation = Quaternion.Euler(0, 180, 0); }
                var k = new MeshKit();
                Shapes.WorkCurtain(k, HallPlan.Doorway);
                c.cloths.Add(Mats.Spawn("Cloth", k, side).transform);
                k = new MeshKit();
                Shapes.WorkScaffold(k, HallPlan.Doorway);
                c.frames.Add(Mats.Spawn("Scaffold", k, side).transform);
            }
            all.Add(c);
            return c;
        }

        void Update()
        {
            if (!Falling) return;
            if (Game.I == null || Game.I.Phase == Phase.Night) { Clear(); return; }
            t += Time.unscaledDeltaTime;
            float down = Mathf.Clamp01((t - Wait) / Fall), gone = Mathf.Clamp01((t - Wait - Fall - Rest) / Away);
            // kumaş düşerken hızlanır, yerde bir yığın kalır
            foreach (var cloth in cloths) cloth.localScale = new Vector3(1 + down * .05f, Mathf.Lerp(1, .05f, down * down), 1 + down * 1.4f) * (1 - gone);
            foreach (var frame in frames) frame.localScale = new Vector3(1, 1 - gone, 1);
            if (gone >= 1) Clear();
        }

        void Clear()
        {
            all.Remove(this);
            if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
        }
        void OnDestroy() => all.Remove(this);
    }
}
