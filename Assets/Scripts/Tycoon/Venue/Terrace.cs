using Casino.Tycoon;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Terasın sayıları (#1006). Hepsi öneri.
    public static class TerraceNumbers
    {
        /// Bir gecede en çok kaç kişi hava alır: 2. ve 3. mekân.
        static readonly int[] most = { 0, 6, 10 };
        public static int Most(int tier) => most[Mathf.Clamp(tier, 1, most.Length) - 1];
        /// Çıkan iki kişinin arası, saniye.
        public const float From = 7, To = 13;
        /// Bütçesinin en az bu kadarını kaybetmiş müşteri çıkar. Keyfine sınır yok: iyi döşenmiş salonda kaybeden de 85'in üstündedir.
        public const float LostShare = .2f;
        /// Dönünce keyfine eklenen; gecenin sonuna kadar kalır.
        public const float Mood = 5;
        /// Bu kadar saniyesi kalmamış olan çıkmaz.
        public const float Stay = 12;
    }

    /// Teras (#1006): 2. ve 3. mekânda. Kaybeden müşteri kısa süre çıkar, önce keyfi en düşük olan, sakinleşip masasına döner.
    /// Hesabı NightSim.TakeAir'de, yürüyüşü RoomVisits'te. Dış duvarı korkuluktur (RoomParts): kulüpte çarşı, kumarhanede deniz görünür.
    /// Yağmurda ve karda kapalıdır: kimse girmez (Rooms.IsShut), kapısına zincir çekilir.
    public class Terrace : GameSystem
    {
        /// Kart ve müşterinin nedenleri için.
        public const string Reason = "Got some fresh air";

        public static bool Closed => Rain.Tonight != Sky.Clear;
        public static bool Works => Rooms.Ready(RoomKind.Terrace) && !Building.IsFlooded(RoomKind.Terrace) && !Closed;
        /// Bu gece en çok kaç kişi hava alabilir?
        public static int Places(Game g) => Works ? TerraceNumbers.Most(g.Venue.tier) : 0;

        public override void Dev(DevMenu m)
        {
            m.Row("Terrace", () => !Rooms.Has(RoomKind.Terrace) ? "Not yours" : Closed ? "Closed, bad weather" : G.Find<NightShift>()?.Sim is { } sim ? $"{sim.AirVisits} of {sim.Plan.air} tonight" : "Open",
                ("Send one out", () => { if (G.Find<NightShift>()?.Sim is not { } sim || !sim.HurryAir()) Hud.I.Toast(Works ? "Nobody needs air now" : "The terrace is not open"); }));
            m.Button("Add the terrace", () =>
            {
                if (G.Find<Rooms>().OpenFree(RoomKind.Terrace)) return;
                Hud.I.Toast(Rooms.Has(RoomKind.Terrace) ? "Already yours" : G.Phase != Phase.Day ? "Only by day" : (G.Venue?.tier ?? 1) < 2 ? "Opens at venue 2" : RoomOrder.NoSpace);
            });
        }
    }
}

namespace Casino
{
    /// Terasın kapısındaki zincir: kötü havada takılı, açık havada kancasında durur. Yalnız görüntüdür.
    public class TerraceChain : MonoBehaviour
    {
        GameObject shut, open;
        public bool Shut => shut && shut.activeSelf;

        public static void Build(Transform root, RoomZone z)
        {
            var g = new GameObject("TerraceChain");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(z.door, 0, HallPlan.Of(z).yMax + HallPlan.Wall / 2);
            var c = g.AddComponent<TerraceChain>();
            GameObject Part(string name, bool closed) { var k = new MeshKit(); Shapes.TerraceChain(k, HallPlan.Doorway, closed); return Mats.Spawn(name, k, g.transform, default, false); }
            (c.shut, c.open) = (Part("Shut", true), Part("Open", false));
            c.Update();
        }

        void Update()
        {
            bool now = Terrace.Closed;
            if (shut.activeSelf != now) shut.SetActive(now);
            if (open.activeSelf == now) open.SetActive(!now);
        }
    }

    public static partial class Shapes
    {
        /// Korkuluğun üst küpeştesi.
        internal const float RailTop = .98f;

        /// Terasın dış kenarı: cam korkuluk ve üstünde ampul dizisi. Eksenler RoomView.Run'ınki: duvar x boyunca, iç yüzü z = 0, dışarısı +z.
        internal static void TerraceRail(MeshKit k, float x0, float x1, int look)
        {
            bool casino = look == CasinoVenue.Look;
            var (post, top) = casino ? (Pal.Cream, Pal.Gold) : (Pal.SteelDark, Pal.Steel);
            const float t = RoomView.T, mid = t / 2; float l = x1 - x0, c = (x0 + x1) / 2;
            k.Box(V(c, .07f, mid), V(l, .14f, t), casino ? Pal.Cream : Pal.Charcoal, .012f);
            k.Box(V(c, RailTop, mid), V(l, .05f, .11f), top, .016f);
            int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.1f));
            var old = k.S;
            for (int i = 0; i <= n; i++) k.Box(V(Mathf.Clamp(x0 + i * l / n, x0 + .035f, x1 - .035f), (.14f + RailTop) / 2, mid), V(.06f, RailTop - .14f, .06f), post, .01f);
            k.S = Sub.Glass;
            for (int i = 0; i < n; i++) k.Box(V(x0 + (i + .5f) * l / n, .54f, mid), V(l / n - .1f, .72f, .014f), Pal.GlassClear, .002f);
            k.S = old;
            // iki uçtaki direğin arasında sarkan ampuller
            const float high = 1.95f; Vector3 A = V(x0 + .05f, high, mid), B = V(x1 - .05f, high, mid);
            foreach (var p in new[] { A, B }) k.Rod(V(p.x, RailTop, mid), p, .018f, post, 8);
            Vector3 Wire(float u) => Vector3.Lerp(A, B, u) + Vector3.down * (.9f * u * (1 - u));
            var wire = new Vector3[9]; for (int i = 0; i < wire.Length; i++) wire[i] = Wire(i / 8f);
            k.Tube(wire, .008f, Pal.Black, 5, false);
            int bulbs = Mathf.Max(3, Mathf.RoundToInt(l / .3f));
            k.S = Sub.Glow;
            for (int i = 0; i < bulbs; i++) k.Ellipsoid(Wire((i + .5f) / bulbs) + Vector3.down * .045f, Vector3.one * .034f, i % 2 == 0 ? Pal.GlowWarm : casino ? Pal.GlowWhite : Pal.GlowPink, 8, 6);
            k.S = old;
        }

        /// Ayaklı seyir dürbünü, dışarı (-z) bakar. a: yerdeki yeri.
        internal static void Viewer(MeshKit k, Rect a, int look)
        {
            var metal = look == CasinoVenue.Look ? Pal.Gold : Pal.Steel;
            k.Push(V(a.center.x, 0, a.center.y));
            k.Cylinder(Vector3.zero, .15f, .05f, Pal.SteelDark, 18, .01f);
            k.Cylinder(V(0, .05f, 0), .035f, .98f, metal, 12, .004f);
            k.Push(V(0, 1.13f, 0), Quaternion.Euler(-6, 0, 0));
            k.Box(V(0, 0, 0), V(.2f, .15f, .2f), metal, .04f);
            foreach (int e in new[] { -1, 1 })
            {
                k.Rod(V(e * .055f, .01f, -.08f), V(e * .055f, .01f, -.24f), .042f, metal, 14);
                k.Rod(V(e * .055f, .01f, -.236f), V(e * .055f, .01f, -.246f), .034f, Pal.Navy, 14);
                k.Rod(V(e * .055f, .01f, .08f), V(e * .055f, .01f, .15f), .028f, Pal.Black, 12);
            }
            k.Box(V(.108f, -.01f, .03f), V(.02f, .06f, .05f), Pal.Black, .004f); // para yuvası
            k.Pop();
            k.Pop();
        }

        /// closed: iki kancanın arasında zincir ve girilmez levhası. Açıkken zincir tek kancadan sarkar.
        internal static void TerraceChain(MeshKit k, float gap, bool closed)
        {
            const float y = .92f; float x = gap / 2 - .03f;
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (x + .01f), y, 0), V(.03f, .07f, .07f), Pal.Gold, .006f);
            Vector3 At(float u) => closed ? V(Mathf.Lerp(-x, x, u), y - .5f * u * (1 - u), 0) : V(-x + .03f, y - .6f * u, 0);
            const int links = 18;
            for (int i = 0; i < links; i++) k.Rod(At(i / (float)links), At((i + .8f) / links), i % 2 == 0 ? .016f : .011f, i % 2 == 0 ? Pal.Red : Pal.Cream, 6);
            if (!closed) return;
            k.Push(At(.5f) + Vector3.down * .13f);
            for (int e = 0; e < 2; e++)
            {
                k.Push(Vector3.zero, e * 180);
                k.Rod(V(0, 0, 0), V(0, 0, -.014f), .12f, Pal.Red, 22);
                k.Box(V(0, 0, -.018f), V(.15f, .038f, .008f), Pal.White, .003f);
                k.Pop();
            }
            k.Pop();
        }

        /// Korkuluğun üstünde ay: hava alınan yer.
        static void TerraceSign(MeshKit k)
        {
            Board(k, .62f, .4f, Pal.Navy, Pal.Gold);
            var old = k.S; k.S = Sub.Glow;
            Facing(k, .13f, .06f, -.05f); k.Cylinder(Vector3.zero, .07f, .014f, Pal.GlowWarm, 20, .003f); k.Pop();
            k.S = old;
            Facing(k, .16f, .085f, -.066f); k.Cylinder(Vector3.zero, .058f, .012f, Pal.Navy, 20, .003f); k.Pop();
            k.Box(V(0, -.04f, -.055f), V(.5f, .022f, .02f), Pal.Cream, .004f);
            for (int i = 0; i < 6; i++) k.Box(V(-.22f + i * .088f, -.095f, -.055f), V(.018f, .1f, .016f), Pal.Cream, .003f);
        }
    }
}
