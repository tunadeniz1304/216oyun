using UnityEngine;

namespace Casino.Tycoon
{
    /// Sayım odası (#1004): 2. ve 3. mekânda. Kapanışta gecenin parası burada sayılır (ChipCount), krupiyenin kasadan çekme ihtimali yarıya iner (3.2, StaffTrouble).
    /// Masası, makineleri ve bandı odayla gelir (RoomFixtures). Yapımı süren ya da su basan oda çalışmaz.
    public class CountRoom : GameSystem
    {
        /// Öneri: hırsızlık ihtimalinden kalan. Para sayma makinesiyle (#977) çarpılır.
        public const float TheftLeft = .5f;
        /// Rapordaki kapanış sayımının (#909) başı.
        public const string Counted = "Count room: ";

        public static bool Works => Rooms.Ready(RoomKind.CountRoom) && !Building.IsFlooded(RoomKind.CountRoom);

        public override void NightEnd(NightReport report) => report.countRoom = Works;

        public override void Dev(DevMenu m)
        {
            m.Button("Add the count room", () =>
            {
                if (G.Find<Rooms>().OpenFree(RoomKind.CountRoom)) return;
                Hud.I.Toast(Rooms.Has(RoomKind.CountRoom) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : (G.Venue?.tier ?? 1) < 2 ? "Opens at venue 2" : RoomOrder.NoSpace);
            });
        }
    }

    /// Kapanıştaki para: kasalar asansörden çıkıp bantta sıraya girer, sayılan desteler masaya dizilir. ChipCount kurar ve ilerletir; yalnız görüntüdür.
    public class CashCount
    {
        public const int Boxes = 4, Bundles = 12;
        /// Kasalar bu arayla çıkar ve bu hızla kayar.
        const float Every = 1.4f, Speed = .55f, Apart = .36f;
        /// Sayım makinesinin sesi bu saniyede bir çalar.
        const float SoundEvery = 1.2f;

        readonly Transform[] boxes = new Transform[Boxes], lids = new Transform[Boxes], bundles = new Transform[Bundles];
        readonly Transform feed, note, desk;
        readonly Rect belt;
        float age, soundIn;

        /// Banda çıkmış kasalar.
        public int Arrived { get; private set; }
        public int Stacked { get; private set; }

        /// desk: masanın kendi ekseninde duran nesne (Shapes.CountDesk).
        public CashCount(Transform desk, Rect belt)
        {
            this.desk = desk;
            this.belt = belt;
            for (int i = 0; i < Boxes; i++)
            {
                var k = new MeshKit();
                Shapes.CashBox(k);
                boxes[i] = Mats.Spawn("CashBox", k, desk, default, false).transform;
                k = new MeshKit();
                Shapes.CashBoxLid(k);
                lids[i] = Mats.Spawn("Lid", k, boxes[i], new Vector3(-.13f, .2f, 0), false).transform;
            }
            for (int i = 0; i < Bundles; i++)
            {
                var k = new MeshKit();
                Shapes.Banknotes(k);
                bundles[i] = Mats.Spawn("Bundle", k, desk, new Vector3(.02f + i % 4 * .13f, Shapes.CountDeskTop + i / 4 * .045f, -.22f), false).transform;
                bundles[i].localRotation = Quaternion.Euler(0, i * 5 % 9 - 4, 0);
            }
            Transform Part(string name, Vector3 at) { var k = new MeshKit(); Shapes.Banknotes(k); return Mats.Spawn(name, k, desk, at, false).transform; }
            feed = Part("Feed", new Vector3(Shapes.CountMachineX, Shapes.CountDeskTop + .25f, -.2f));
            note = Part("Note", default);
            note.localScale = new Vector3(1, .12f, 1);
        }

        /// done: sayımın ne kadarı bitti (0-1). counting: şu an makinenin başında biri sayıyor.
        public void Pose(float dt, float done, bool counting)
        {
            age += dt;
            Sound(dt, counting && done < 1);
            float end = belt.yMin + .22f, way = belt.yMax - Shapes.CashLift / 2 - end;
            Arrived = 0;
            for (int i = 0; i < Boxes; i++)
            {
                float gone = Mathf.Min((age - i * Every) * Speed, way - i * Apart);
                boxes[i].gameObject.SetActive(gone > 0);
                if (gone > 0) Arrived++;
                boxes[i].SetPositionAndRotation(new Vector3(belt.center.x, Shapes.CashBeltTop, belt.yMax - Shapes.CashLift / 2 - Mathf.Max(0, gone)), Quaternion.identity);
                // parası sayılan kasanın kapağı açılır
                lids[i].localRotation = Quaternion.Euler(0, 0, 105 * Mathf.SmoothStep(0, 1, (done * Boxes - i) * 5));
            }
            Stacked = Mathf.FloorToInt(done * Bundles + .001f);
            for (int i = 0; i < Bundles; i++) bundles[i].gameObject.SetActive(i < Stacked);
            // haznedeki deste erir, banknot makinenin önünden tepsiye düşer
            float part = done * Bundles % 1;
            feed.gameObject.SetActive(counting && done < 1);
            feed.localScale = new Vector3(.9f, Mathf.Max(.05f, 1 - part), .9f);
            note.gameObject.SetActive(counting && done < 1);
            float fall = part * 6 % 1;
            note.localPosition = new Vector3(Shapes.CountMachineX, Shapes.CountDeskTop + Mathf.Lerp(.12f, .03f, fall), Mathf.Lerp(-.3f, -.38f, fall));
        }

        /// Makine çalışırken arayla kısa sayım sesi; durunca ya da bitince susar.
        void Sound(float dt, bool on)
        {
            if (!on) { soundIn = 0; return; }
            if (dt <= 0 || (soundIn -= dt) > 0) return;
            soundIn = SoundEvery;
            var at = desk ? desk.TransformPoint(new Vector3(Shapes.CountMachineX, Shapes.CountDeskTop + .1f, -.18f)) : Vector3.zero;
            Sfx.Now("cashcount", at, .34f);
        }
    }
}

namespace Casino
{
    using static UnityEngine.Mathf;

    public static partial class Shapes
    {
        /// Sayım masasının üstü, sayan makinenin masadaki yeri, bandın üstü ve para asansörünün boyu.
        internal const float CountDeskTop = .78f, CountMachineX = -.24f, CashBeltTop = .62f, CashLift = .5f;

        /// Duvardaki sayım masası, iki para sayma makinesiyle. a: yerdeki yeri, tabureler hariç. Eksenler: sırtı duvarda, ön yüz -z odaya bakar.
        internal static void CountDesk(MeshKit k, Rect a)
        {
            const float d = .5f; float w = a.height;
            var old = k.S;
            k.Push(V(a.xMin, 0, a.center.y), 270);
            k.Box(V(0, CountDeskTop - .03f, -d / 2), V(w, .05f, d), Pal.FeltGreen, .01f);
            k.Box(V(0, CountDeskTop - .035f, -d), V(w + .02f, .06f, .03f), Pal.SteelBright, .008f);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(e * (w / 2 - .19f), (CountDeskTop - .06f) / 2, -d / 2), V(.34f, CountDeskTop - .06f, d - .08f), Pal.SteelDark, .012f);
                for (int i = 0; i < 3; i++) { k.Box(V(e * (w / 2 - .19f), .16f + i * .21f, -d + .035f), V(.3f, .18f, .02f), Pal.Steel, .006f); k.Box(V(e * (w / 2 - .19f), .16f + i * .21f, -d + .02f), V(.1f, .02f, .02f), Pal.Charcoal, .004f); }
            }
            foreach (float x in new[] { CountMachineX, -.52f })
            {
                float y = CountDeskTop;
                k.Box(V(x, y + .1f, -.18f), V(.24f, .19f, .22f), Pal.LightGray, .025f);
                k.Box(V(x, y + .02f, -.34f), V(.21f, .025f, .14f), Pal.DarkGray, .006f); // önündeki tepsi
                foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * .1f, y + .24f, -.17f), V(.015f, .11f, .16f), Pal.DarkGray, .005f); // hazne
                k.Box(V(x, y + .26f, -.09f), V(.2f, .14f, .015f), Pal.DarkGray, .005f);
                k.Box(V(x + .03f, y + .14f, -.293f), V(.12f, .05f, .01f), Pal.Black, .003f);
                k.S = Sub.Glow;
                for (int i = 0; i < 3; i++) k.Box(V(x - .005f + i * .035f, y + .14f, -.3f), V(.016f, .03f, .004f), Pal.GlowGreen, .001f);
                k.S = old;
            }
            // yeşil başlıklı masa lambası
            float lx = w / 2 - .1f;
            k.Cylinder(V(lx, CountDeskTop, -.12f), .06f, .02f, Pal.Gold, 14, .005f);
            k.Rod(V(lx, CountDeskTop, -.12f), V(lx, CountDeskTop + .3f, -.12f), .01f, Pal.Gold, 6);
            k.Box(V(lx - .04f, CountDeskTop + .32f, -.16f), V(.2f, .06f, .12f), Pal.GreenDark, .025f);
            k.S = Sub.Glow; k.Box(V(lx - .04f, CountDeskTop + .287f, -.16f), V(.16f, .008f, .08f), Pal.GlowWarm, .003f); k.S = old;
            k.Pop();
        }

        /// Sağ duvardaki makaralı bant ve ucundaki para asansörü. a: yerdeki yeri; asansör kapı tarafındadır.
        internal static void CashBelt(MeshKit k, Rect a)
        {
            var old = k.S;
            float x = a.center.x, z0 = a.yMin, z1 = a.yMax - CashLift, y = CashBeltTop - .04f;
            foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * (a.width / 2 - .02f), y + .01f, (z0 + z1) / 2), V(.03f, .09f, z1 - z0), Pal.Steel, .006f);
            int n = Max(2, RoundToInt((z1 - z0) / .1f));
            for (int i = 0; i < n; i++) { float z = Lerp(z0 + .05f, z1 - .05f, i / (n - 1f)); k.Rod(V(x - a.width / 2 + .03f, y, z), V(x + a.width / 2 - .03f, y, z), .028f, Pal.SteelBright, 8); }
            foreach (float z in new[] { z0 + .08f, z1 - .1f }) foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * (a.width / 2 - .03f), (y - .03f) / 2, z), V(.045f, y - .03f, .045f), Pal.SteelDark, .006f);
            k.Box(V(x, y + .1f, z0 + .02f), V(a.width - .04f, .14f, .03f), Pal.Red, .008f); // bandın sonu
            // asansör: banda bakan yüzü lastik perdeli
            float cz = a.yMax - CashLift / 2, h = 1.3f;
            k.Box(V(x, h / 2, cz), V(a.width, h, CashLift), Pal.SteelDark, .02f);
            k.Box(V(x, h + .02f, cz), V(a.width + .03f, .05f, CashLift + .03f), Pal.Steel, .01f);
            k.Box(V(x, CashBeltTop + .15f, z1 - .006f), V(a.width - .06f, .34f, .02f), Pal.Black, .004f);
            for (int i = 0; i < 4; i++) k.Box(V(x + (i - 1.5f) * (a.width - .1f) / 4, CashBeltTop + .16f, z1 - .02f), V((a.width - .1f) / 4 - .008f, .3f, .012f), Pal.DarkGray, .004f);
            k.S = Sub.Glow; k.Box(V(x, h - .16f, z1 - .012f), V(.06f, .06f, .012f), Pal.GlowGreen, .008f); k.S = old;
        }

        /// Kilitli para kasası, dibi sıfırda. Kapağı ayrı durur, açılır.
        internal static void CashBox(MeshKit k)
        {
            k.Box(V(0, .095f, 0), V(.27f, .19f, .3f), Pal.Navy, .015f);
            k.Box(V(0, .191f, 0), V(.23f, .012f, .26f), Pal.Black, .004f);
            k.Box(V(-.138f, .12f, 0), V(.012f, .06f, .05f), Pal.Gold, .004f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(0, .1f, e * .153f), V(.12f, .05f, .012f), Pal.Steel, .004f);
        }
        /// Menteşesi soldadır, x = 0.
        internal static void CashBoxLid(MeshKit k)
        {
            k.Box(V(.13f, .012f, 0), V(.28f, .024f, .31f), Pal.Blue, .008f);
            k.Box(V(.13f, .034f, 0), V(.03f, .02f, .12f), Pal.SteelBright, .006f);
        }
        /// Bantlı bir deste banknot, dibi sıfırda.
        internal static void Banknotes(MeshKit k)
        {
            k.Box(V(0, .02f, 0), V(.1f, .04f, .19f), Pal.Green, .005f);
            k.Box(V(0, .02f, 0), V(.103f, .042f, .04f), Pal.Cream, .002f);
        }
    }
}
