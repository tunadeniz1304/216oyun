using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kahvehanenin liman ve duvar süsleri (#975). Çoğu yalnız görüntüdür.
    public class UmbrellaStandPack : ItemPack
    {
        public const string Id = "umbrella";
        public override string Key => Id;
        public override string EnglishName => "Umbrella stand";
        public override int Venue => 1;
        public override string Does => "In rain, the door stays cleaner.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.UmbrellaStand };
        public override ItemStat MakeStats() => new() { price = 60, appeal = 1 };
    }

    public class DartboardPack : ItemPack
    {
        public const string Id = "dartboard";
        public override string Key => Id;
        public override string EnglishName => "Dartboard";
        public override int Venue => 1;
        public override string Does => "An idle guest throws a dart now and then.";
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.65f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.Dartboard };
        public override ItemStat MakeStats() => new() { price = 100, appeal = 1 };
    }

    public class CanaryCagePack : ItemPack
    {
        public const string Id = "birdcage";
        public override string Key => Id;
        public override string EnglishName => "Canary cage";
        public override int Venue => 1;
        public override string Does => "Sings in calm, goes quiet at a siren.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.CanaryCage };
        public override ItemStat MakeStats() => new() { price = 90, appeal = 1 };
    }

    public class ShipWheelPack : ItemPack
    {
        public const string Id = "shipwheel";
        public override string Key => Id;
        public override string EnglishName => "Ship wheel";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.55f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.ShipWheel };
        public override ItemStat MakeStats() => new() { price = 120, appeal = 1 };
    }

    public class FishingNetPack : ItemPack
    {
        public const string Id = "fishnet";
        public override string Key => Id;
        public override string EnglishName => "Fishing net";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.65f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.FishingNet };
        public override ItemStat MakeStats() => new() { price = 70, appeal = 1 };
    }

    public class ModelShipPack : ItemPack
    {
        public const string Id = "modelship";
        public override string Key => Id;
        public override string EnglishName => "Model ship";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.ModelShip };
        public override ItemStat MakeStats() => new() { price = 110, appeal = 1 };
    }

    public class BoomboxPack : ItemPack
    {
        public const string Id = "boombox";
        public override string Key => Id;
        public override string EnglishName => "Boombox";
        public override int Venue => 1;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, a = new Swatch(PackWords.Body, new[] { Pal.LightGray, Pal.Charcoal, Pal.Red, Pal.Blue, Pal.Teal }), build = Shapes.Boombox };
        public override ItemStat MakeStats() => new() { price = 160, appeal = 1, comfort = 1 };
    }

    public class WallCalendarPack : ItemPack
    {
        public const string Id = "wallcal";
        public override string Key => Id;
        public override string EnglishName => "Wall calendar";
        public override int Venue => 1;
        public override string Does => "Its page shows the current night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.WallDecor, wall = true, hDef = 1.72f, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.WallCalendar };
        public override ItemStat MakeStats() => new() { price = 20, appeal = 1 };
    }

    /// Liman süslerinin küçük etkileri: şemsiyelik yağmurda kirliliği azaltır, kanarya sakin gecede öter, dart tahtasına boşta gezen müşteri ok atar,
    /// takvim yaprağı güncel geceyi yazar, maket gemi gemi gecesinden sonra hediye gelebilir.
    public class HarborAtmosphere : GameSystem<HarborAtmosphere.Save>
    {
        [System.Serializable] public class Save { public bool giftDue; }

        public const float UmbrellaLitter = .6f, CanaryFirst = 2f, CanaryGapMin = 5f, CanaryGapMax = 9f;
        public const float DartFirst = 2f, DartWaitMin = 6f, DartWaitMax = 12f, DartReach = 4.5f, DartFlight = .38f, DartStick = 4.5f, GiftChance = .35f;

        struct Flight { public GameObject dart; public Vector3 from, to; public float time, stick; public bool stuck; }
        readonly List<Flight> flights = new();
        readonly Dictionary<int, float> dartWait = new();
        float chirpIn;
        int lastSiren;

        /// Bu gece kaç ok atıldı ve kanarya kaç kere öttü? (Ekran yokken de sayılır, test için.)
        public int DartsThrown { get; private set; }
        public int Chirps { get; private set; }
        public bool CanarySilent { get; private set; }
        public bool GiftDue => Data.giftDue;

        public override void NewGame() => Clear();
        public override void Loaded() => Clear();
        public override void MovedIn() => Clear();

        void Clear()
        {
            KillFlights(); dartWait.Clear(); CanarySilent = false; chirpIn = CanaryFirst; lastSiren = Sfx.Sirens; DartsThrown = 0; Chirps = 0;
        }

        public override void NightStart()
        {
            KillFlights(); dartWait.Clear(); CanarySilent = false; chirpIn = CanaryFirst; lastSiren = Sfx.Sirens; DartsThrown = 0; Chirps = 0;
        }

        public override void Mods(ModSheet m)
        {
            if (G.Venue == null || !Raining) return;
            foreach (var d in G.Venue.hall.items)
                if (d.type == UmbrellaStandPack.Id && G.OutOfUse(d) == null) { m.Times(Decor.LitterTimes, UmbrellaLitter, "Umbrella stand"); break; }
        }

        /// Yağmurda da karda da işe yarar: mevsim hesabı değiştirmez (#918).
        bool Raining => Rain.Force is { } sky ? sky != Sky.Clear : G != null && Rain.Falls(G.Night);

        public override void Tick(float dt)
        {
            if (dt <= 0) return;
            WatchSiren();
            StepFlights(dt);
            StepCanary(dt);
            StepDarts(dt);
        }

        public override void NightEnd(NightReport report)
        {
            if (G.OnBoat && G.Dice("boat gift").NextDouble() < GiftChance) Data.giftDue = true;
        }

        public override void DayStart()
        {
            if (!Data.giftDue) return;
            Data.giftDue = false;
            var shop = G.Find<ItemShop>();
            if (shop == null || G.Venue == null || World.I == null || World.I.data != G.Venue.hall) return;
            var def = Catalog.Get(ModelShipPack.Id);
            if (def == null) return;
            // Gündüz başlarken faz hâlâ Report: dükkân kendiliğinden çağrılmadığı için eşyanın bedelini
            // "Gift" satırıyla yazıp hemen kapatıyoruz; kasa hiç değişmez, eşya dükkân defterinde bilinir.
            if (G.Find<Shop>() is { } ledger)
            {
                if (!shop.Gift(def, "Gift")) return;
                if (G.Venue.hall != World.I.data) G.Venue.hall = World.I.data;
                ledger.Settle();
            }
            else
            {
                var d = def.NewData();
                if (!ItemShop.FindSpot(World.I, d)) return;
                World.I.Add(d);
            }
            if (Hud.I) Hud.I.Toast("A model ship arrived from the riverboat", true);
        }

        // ---------- kanarya ----------
        /// Siren duyuldu: kanarya o gecenin geri kalanında susar.
        public void HearSiren() { CanarySilent = true; lastSiren = Sfx.Sirens; }

        void WatchSiren()
        {
            bool loud = RaidMoment.On || G.Find<SecretExit>() is { Running: true } || Street.I && Street.I.Siren;
            if (loud || Sfx.Sirens != lastSiren) HearSiren();
        }

        void StepCanary(float dt)
        {
            if (CanarySilent || G.Skipping || G.LightsOff) return;
            if (GaugeInfo.HeatZone(G.Get(Stat.Heat)) != 0) return; // yalnız sakin gecede (ısı 30'un altında)
            ItemData cage = Working(CanaryCagePack.Id);
            if (cage == null) return;
            chirpIn -= dt;
            if (chirpIn > 0) return;
            chirpIn = Random.Range(CanaryGapMin, CanaryGapMax);
            Chirps++;
            Vector3 at = Vector3.zero;
            if (World.I && World.I.items.TryGetValue(cage.id, out var placed) && placed) at = placed.transform.position + Vector3.up * 1.2f * placed.data.scale;
            Sfx.At("canary", at, .5f);
        }

        // ---------- dart tahtası ----------
        void StepDarts(float dt)
        {
            if (World.I == null || Crowd.I == null) return;
            foreach (var d in G.Venue?.hall.items ?? new List<ItemData>())
            {
                if (d.type != DartboardPack.Id || G.OutOfUse(d) != null) continue;
                if (!World.I.items.TryGetValue(d.id, out var board) || !board) continue;
                if (!dartWait.TryGetValue(d.id, out float wait)) dartWait[d.id] = wait = DartFirst;
                wait -= dt;
                if (wait > 0) { dartWait[d.id] = wait; continue; }
                var at = board.transform.position;
                Agent guest = PickGuest(at);
                if (guest == null) { dartWait[d.id] = 0; continue; }
                dartWait[d.id] = Random.Range(DartWaitMin, DartWaitMax);
                ThrowDart(guest, board, at);
            }
        }

        Agent PickGuest(Vector3 board)
        {
            Agent pick = null; float best = DartReach * DartReach;
            var board2 = new Vector2(board.x, board.z);
            foreach (var a in Crowd.I.all)
            {
                if (!a || a.role != Role.Guest || a.worker != null || a.brain != null || a.waitAt != null || a.Using || a.wantsOut || a.body == null) continue;
                float dist = (a.Pos - board2).sqrMagnitude;
                if (dist < .36f || dist >= best) continue;
                best = dist; pick = a;
            }
            return pick;
        }

        void ThrowDart(Agent guest, PlacedItem board, Vector3 at)
        {
            var from = guest.transform.position + Vector3.up * 1.15f;
            var to = board.transform.TransformPoint(new Vector3(Random.Range(-.18f, .18f), Random.Range(-.18f, .18f), -.105f));
            var dir = (to - from).normalized;
            from += dir * .25f;
            if (dartMesh == null) dartMesh = MakeDart(out dartSubs);
            var go = Mats.Spawn("Dart", dartMesh, dartSubs, World.I.transform);
            go.transform.position = from; go.transform.rotation = Quaternion.LookRotation(dir == Vector3.zero ? Vector3.forward : dir);
            flights.Add(new Flight { dart = go, from = from, to = to, time = 0 });
            DartsThrown++;
            guest.TurnTo(at); guest.Glance(at, 0, 1.2f);
        }

        void StepFlights(float dt)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                if (!f.dart) { flights.RemoveAt(i); continue; }
                if (f.stuck)
                {
                    f.stick -= dt;
                    if (f.stick <= 0f) { Kill(f.dart); flights.RemoveAt(i); }
                    else flights[i] = f;
                    continue;
                }
                f.time += dt;
                float k = Mathf.Clamp01(f.time / DartFlight);
                var dir = (f.to - f.from).normalized;
                var p = Vector3.Lerp(f.from, f.to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .14f);
                f.dart.transform.position = p;
                if (dir != Vector3.zero) f.dart.transform.rotation = Quaternion.LookRotation(dir);
                if (k >= 1f)
                {
                    f.dart.transform.position = f.to;
                    f.stuck = true;
                    f.stick = DartStick;
                    Sfx.At("tap", f.to, .35f);
                    flights[i] = f;
                }
                else flights[i] = f;
            }
        }

        void KillFlights()
        {
            foreach (var f in flights) if (f.dart) Kill(f.dart);
            flights.Clear();
        }

        static Mesh dartMesh; static int[] dartSubs;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { dartMesh = null; dartSubs = null; }

        static Mesh MakeDart(out int[] subs)
        {
            var k = new MeshKit();
            k.Rod(new Vector3(0, 0, -.17f), new Vector3(0, 0, -.02f), .005f, Pal.Steel, 5);
            k.Rod(new Vector3(0, 0, -.02f), new Vector3(0, 0, .005f), .003f, Pal.Gold, 5);
            for (int i = 0; i < 3; i++)
            {
                k.Push(new Vector3(0, 0, -.15f), Quaternion.Euler(0, 0, i * 120f));
                k.Box(new Vector3(.011f, 0, 0), new Vector3(.022f, .003f, .045f), Pal.Red, .001f);
                k.Pop();
            }
            return k.ToMesh("Dart", out subs);
        }

        static void Kill(UnityEngine.Object o)
        {
            if (!o) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        ItemData Working(string type)
        {
            if (G.Venue == null) return null;
            foreach (var d in G.Venue.hall.items) if (d.type == type && G.OutOfUse(d) == null) return d;
            return null;
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Canary: hear a siren", HearSiren);
            m.Button("Model ship gift next morning", () => Data.giftDue = true);
            m.Row("Harbor", () => $"Darts {DartsThrown}, chirps {Chirps}{(CanarySilent ? ", canary silent" : "")}");
        }
    }

    /// Duvar takviminin yaprağı: güncel gecenin numarasını çizer.
    public class HarborPage : MonoBehaviour
    {
        public const string Part = "harborpage";
        const int Cols = 24, Rows = 30;
        const float W = .324f, H = .414f;
        Mesh own; ScreenCanvas canvas; int shown;

        public int ShownNight => shown;
        public static ScreenFrame Frame => new() { at = Vector3.zero, tilt = 0, w = W, h = H, bulge = 0, cols = Cols, rows = Rows };

        public static void Draw(ScreenCanvas c, int night)
        {
            c.Clear();
            c.Box(0, 0, Cols, Rows, Pal.Cream, 0);
            c.Box(0, 23, Cols, 7, Pal.Red, 1);
            c.Text("NIGHT", 0, 23.4f, 22, 1.15f, Pal.White, 2);
            c.Box(2, 20, 20, .4f, Pal.Gray, 1);
            c.Text(Mathf.Max(1, night).ToString(), 0, 7.2f, 22, 2.35f, Pal.Black, 2);
        }

        public static void Static(MeshKit k, int night)
        {
            var c = new ScreenCanvas(Frame);
            Draw(c, night);
            c.Into(k);
        }

        public static void Attach(Transform part)
        {
            if (!part) return;
            var page = part.GetComponent<HarborPage>();
            if (!page) page = part.gameObject.AddComponent<HarborPage>();
            page.Show(Game.I != null ? Mathf.Max(1, Game.I.Night) : 1);
        }

        public void Show(int night)
        {
            shown = Mathf.Max(1, night);
            var filter = GetComponent<MeshFilter>();
            if (!own) { own = new Mesh { name = "CalendarPage" }; own.MarkDynamic(); canvas = new ScreenCanvas(Frame); }
            Draw(canvas, shown);
            canvas.Into(own);
            own.RecalculateBounds();
            if (filter) filter.sharedMesh = own;
        }

        void Update()
        {
            if (Game.I != null && Game.I.Night != shown) Show(Game.I.Night);
        }

        void OnDestroy()
        {
            if (!own) return;
            if (Application.isPlaying) Destroy(own); else DestroyImmediate(own);
            own = null;
        }
    }
}
