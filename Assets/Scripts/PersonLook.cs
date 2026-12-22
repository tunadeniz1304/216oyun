using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Sıra önemli: Guest..Singer sayısını Crowd kendisi ayarlar, Inspector ve sonrası sabah silinir. House Edge personeli ikisinin arasındadır, bu yüzden ikisine de girmez.
    public enum Role { Guest, Dealer, Waiter, Guard, Cashier, Bartender, Pianist, Singer, Cleaner, Technician, Doorman, Accountant, Manager, Inspector, Baron, Rich, Brawler, Visitor }
    /// House Edge müşteri tipleri. Rolleri hep Role.Guest'tir, yalnız görünüşleri ayrıdır.
    public enum GuestKind { Tradesman, Tourist, Gambler, Cheat, Undercover, Whale }
    /// Yalnız olay kartlarında görünen kişiler. Necmi, Haydar, Rıza ve Hasan Amca Who içindedir.
    public enum Face { PalaceBoss, VelvetBoss, HarbourBoss, TaxInspector, Landlord, Neighbour, Journalist, Gang }
    public enum Hat { None, Top, Cap, Work, Peaked, Straw }
    public enum Hair { Short, Side, Bob, Long, Bun, Pony, Afro, Curly, Bald }

    /// Kıyafetin üstüne eklenen parçalar. Rengi olanlar Look.trim rengini kullanır.
    [System.Flags] public enum Wear { None = 0, Apron = 1, Bib = 2, Overall = 4, Gloves = 8, Scarf = 16, Visor = 32, Camera = 64, Coat = 128, Vest = 256, Sweater = 512, Tie = 1024, LooseTie = 2048, Belly = 4096, Chain = 8192, Cigar = 16384, Card = 32768, Badge = 65536, Flowers = 131072, Earpiece = 262144, Pearls = 524288, Curlers = 1048576, Bandana = 2097152 }
    /// Elde taşınan eşya.
    public enum Held { None, Broom, Toolbox, Ledger, Clipboard }

    public static class Roles
    {
        public static bool IsStaff(this Role r) => r is > Role.Guest and < Role.Inspector;
        /// Hikâye kişileri: gece bitince salondan silinir.
        public static bool IsStory(this Role r) => r >= Role.Inspector;
    }

    public struct Look
    {
        public Wear wear; public Held held; public Pal trim; public readonly bool Has(Wear w) => (wear & w) != 0;
        /// Yelekliler: gövde top, kollar accent rengindedir.
        public readonly bool Vested => role is Role.Dealer or Role.Bartender or Role.Cashier || Has(Wear.Vest | Wear.Sweater);
        public Role role; public Pal skin, hair, top, bottom, shoe, accent; public Hair style; public bool jacket, skirt, sleeves, beard, glasses, mustache; public Hat hat;

        /// Hikâye karakterlerinin sabit görünümü.
        public static Look Of(Who w)
        {
            var l = new Look { role = Role.Guest, skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Side, shoe = Pal.Black, sleeves = true, jacket = true, accent = Pal.White, bottom = Pal.Charcoal };
            switch (w)
            {
                case Who.Necmi: l.role = Role.Dealer; l.hair = Pal.Hair6; l.style = Hair.Short; l.mustache = true; l.hat = Hat.Cap; l.top = Pal.Black; l.bottom = Pal.Black; break;
                case Who.Baron: l.role = Role.Baron; l.skin = Pal.Skin1; l.hat = Hat.Top; l.mustache = true; l.top = Pal.Black; l.bottom = Pal.Black; l.accent = Pal.RedDark; break;
                case Who.Inspector: l.role = Role.Inspector; l.hair = Pal.Hair3; l.top = Pal.BeigeDark; l.bottom = Pal.WoodDark; l.accent = Pal.Cream; break;
                case Who.Rich: l.role = Role.Rich; l.skin = Pal.Skin3; l.glasses = true; l.top = Pal.White; l.bottom = Pal.White; l.accent = Pal.Red; break;
                case Who.Haydar: l.role = Role.Guard; l.style = Hair.Short; l.mustache = true; l.top = Pal.Navy; l.bottom = Pal.Navy; l.accent = Pal.Gold; l.skin = Pal.Skin3; break;
                case Who.Riza: l.style = Hair.Bald; l.beard = true; l.glasses = true; l.hair = Pal.Hair1; l.top = Pal.RedDark; l.accent = Pal.Black; l.bottom = Pal.Black; break;
                case Who.Hasan: l.hair = Pal.Hair6; l.style = Hair.Short; l.mustache = true; l.hat = Hat.Cap; l.top = Pal.WoodMid; l.accent = Pal.Cream; l.bottom = Pal.DarkGray; l.skin = Pal.Skin1; l.shoe = Pal.WoodDark; break;
                case Who.Harac: l.style = Hair.Bald; l.beard = true; l.hair = Pal.Hair2; l.top = Pal.Black; l.accent = Pal.Charcoal; l.bottom = Pal.Charcoal; break;
                case Who.Winner: l.hair = Pal.Hair6; l.style = Hair.Bun; l.top = Pal.Pink; l.accent = Pal.Cream; l.skin = Pal.Skin1; break;
            }
            return l;
        }

        /// Olay kartlarındaki yeni yüzler.
        public static Look Of(Face f)
        {
            var l = new Look { role = Role.Guest, skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Side, shoe = Pal.Black, sleeves = true, jacket = true, accent = Pal.White, bottom = Pal.Charcoal };
            switch (f)
            {
                case Face.PalaceBoss: l.skin = Pal.Skin1; l.hair = Pal.Hair6; l.mustache = true; l.top = Pal.WallPurple; l.bottom = Pal.Black; l.wear = Wear.Tie | Wear.Cigar | Wear.Chain | Wear.Belly; l.trim = Pal.Gold; break;
                case Face.VelvetBoss: l.hair = Pal.Hair5; l.style = Hair.Curly; l.jacket = l.sleeves = false; l.skirt = true; l.top = l.bottom = Pal.WallRed; l.wear = Wear.Pearls; break;
                case Face.HarbourBoss: l.skin = Pal.Skin3; l.style = Hair.Bald; l.mustache = true; l.jacket = l.sleeves = false; l.top = Pal.Cream; l.wear = Wear.Apron | Wear.Bib | Wear.Belly; l.trim = Pal.Teal; break;
                case Face.TaxInspector: l.hair = Pal.Hair2; l.style = Hair.Bun; l.glasses = true; l.top = Pal.Gray; l.bottom = Pal.DarkGray; l.wear = Wear.Tie; l.trim = Pal.Navy; l.held = Held.Ledger; break;
                case Face.Landlord: l.skin = Pal.Skin1; l.hair = Pal.Hair6; l.style = Hair.Side; l.beard = true; l.jacket = false; l.top = Pal.WoodMid; l.accent = Pal.Cream; l.wear = Wear.Sweater; break;
                case Face.Neighbour: l.skin = Pal.Skin1; l.hair = Pal.Hair3; l.style = Hair.Bob; l.top = l.bottom = Pal.Pink; l.accent = Pal.Cream; l.skirt = true; l.wear = Wear.Curlers; l.trim = Pal.Teal; break;
                case Face.Journalist: l.skin = Pal.Skin4; l.style = Hair.Pony; l.top = Pal.BeigeDark; l.wear = Wear.Camera; break;
                case Face.Gang: l.skin = Pal.Skin3; l.style = Hair.Long; l.beard = l.glasses = true; l.top = Pal.Black; l.accent = Pal.LightGray; l.wear = Wear.Bandana; l.trim = Pal.Red; break;
            }
            return l;
        }

        /// House Edge personeli. Eski modların For(Role) görünüşünden yalnız uzaktan karışanları ayırır: krupiye hep kırmızı, barmen önlüklü, fedai polise benzemeyen siyah takımlı.
        public static Look Staff(Role r)
        {
            var l = For(r);
            switch (r)
            {
                case Role.Dealer: l.top = Pal.Red; break;
                case Role.Bartender: l.wear = Wear.Apron; l.trim = Pal.White; break;
                case Role.Guard: l.role = Role.Guest; l.top = l.bottom = Pal.Black; l.accent = Pal.White; l.jacket = l.glasses = true; l.style = Hair.Short; l.wear = Wear.Tie | Wear.Earpiece; l.trim = Pal.Black; break;
            }
            return l;
        }

        /// House Edge müşterisi. Hileci ve sivil polis sıradan misafir gibidir; ipucu birinin kolundaki kart, öbürünün kemerindeki rozettir.
        public static Look For(GuestKind g)
        {
            var l = For(Role.Guest); bool man = l.style is Hair.Short or Hair.Side or Hair.Bald;
            void Man() { if (!man) l.style = Pick(Hair.Short, Hair.Side); l.skirt = false; }
            switch (g)
            {
                case GuestKind.Tradesman: Man(); l.jacket = l.beard = l.glasses = false; l.sleeves = l.mustache = true; l.hat = Hat.Work; l.trim = Pal.DarkGray; l.top = Pick(Pal.WoodMid, Pal.GreenDark, Pal.Navy); l.accent = Pal.Cream; l.bottom = Pal.WoodDark; l.wear = Wear.Sweater; break;
                case GuestKind.Tourist: l.jacket = l.sleeves = l.skirt = l.mustache = false; l.hat = Hat.Straw; l.trim = Pal.Red; l.top = Pick(Pal.Teal, Pal.Orange, Pal.Pink, Pal.Blue); l.bottom = Pal.Beige; l.shoe = Pal.White; l.wear = Wear.Camera | Wear.Flowers; break;
                case GuestKind.Gambler: l.jacket = l.sleeves = l.skirt = false; l.beard = man; l.hat = Hat.None; l.top = Pick(Pal.White, Pal.LightGray); l.bottom = Pal.Charcoal; l.trim = Pal.RedDark; l.wear = Wear.Visor | Wear.LooseTie; break;
                case GuestKind.Cheat: l.jacket = l.sleeves = true; l.wear = Wear.Card; break;
                case GuestKind.Undercover: l.jacket = l.sleeves = true; l.skirt = false; l.wear = Wear.Badge; l.shoe = Pal.Black; break;
                case GuestKind.Whale: Man(); l.jacket = l.sleeves = true; l.hat = Hat.None; l.glasses = false; l.top = l.bottom = Pal.Cream; l.accent = Pal.WallPurple; l.trim = Pal.Gold; l.shoe = Pal.WoodDark; l.wear = Wear.Belly | Wear.Chain | Wear.Cigar; break;
            }
            return l;
        }

        static T Pick<T>(params T[] a) => a[Random.Range(0, a.Length)];
        public static Look For(Role r)
        {
            var l = new Look { role = r, skin = Pick(Pal.Skin1, Pal.Skin1, Pal.Skin2, Pal.Skin2, Pal.Skin3, Pal.Skin4, Pal.Skin5), hair = Pick(Pal.Hair1, Pal.Hair1, Pal.Hair1, Pal.Hair2, Pal.Hair2, Pal.Hair2, Pal.Hair3, Pal.Hair3, Pal.Hair4, Pal.Hair4, Pal.Hair5, Pal.Hair6), style = (Hair)Random.Range(0, 9), shoe = Pal.Black, sleeves = true, accent = Pal.Black };
            if (l.skin is Pal.Skin4 or Pal.Skin5 && l.hair is Pal.Hair4 or Pal.Hair5) l.hair = Pal.Hair1; if (l.style == Hair.Bald && Random.value > .4f) l.style = Hair.Short;
            l.beard = l.style is Hair.Short or Hair.Side or Hair.Bald && Random.value < .35f;
            switch (r)
            {
                case Role.Guest:
                    l.top = Pick(Pal.Teal, Pal.Orange, Pal.Navy, Pal.Purple, Pal.Green, Pal.Pink, Pal.Cream, Pal.Blue, Pal.Yellow, Pal.Charcoal, Pal.RedDark); l.bottom = Pick(Pal.Navy, Pal.Charcoal, Pal.DarkGray, Pal.WoodMid, Pal.Black); l.accent = Pick(Pal.White, Pal.Cream, Pal.LightGray); l.jacket = Random.value < .45f; l.sleeves = l.jacket || Random.value < .5f;
                    l.skirt = l.style is Hair.Bob or Hair.Long or Hair.Bun or Hair.Pony && Random.value < .45f; if (l.skirt) l.bottom = Random.value < .5f ? l.top : l.bottom; l.shoe = Pick(Pal.Black, Pal.WoodDark, Pal.White, Pal.Charcoal); l.glasses = Random.value < .12f; if (Story.Rise) { l.jacket = Random.value < .3f; if (!l.skirt && Random.value < .28f) { l.hat = Hat.Cap; l.accent = Pick(Pal.White, Pal.Cream); if (l.style is not (Hair.Short or Hair.Side or Hair.Bald)) l.style = Hair.Short; } l.mustache = l.style is Hair.Short or Hair.Side or Hair.Bald && !l.beard && Random.value < .5f; } break;
                case Role.Dealer: l.top = Pick(Pal.Red, Pal.Red, Pal.Black); l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Bartender: l.top = Pal.Black; l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Cashier: l.top = Pal.Red; l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Waiter when Story.Rise: l.top = Pal.White; l.bottom = Pal.Black; l.accent = Pal.GreenDark; l.style = Pick(Hair.Short, Hair.Side); l.beard = false; l.mustache = Random.value < .5f; break;
                case Role.Waiter: l.top = Pal.White; l.bottom = Pal.Black; l.accent = Pal.Red; l.skirt = true; l.style = Pick(Hair.Bob, Hair.Bun, Hair.Pony, Hair.Long); l.beard = false; break;
                case Role.Guard when Story.Rise: l.role = Role.Guest; l.top = Pal.Black; l.bottom = Pal.Charcoal; l.accent = Pal.Black; l.jacket = true; l.style = Hair.Short; l.beard = true; l.skirt = false; break;
                case Role.Guard: l.top = Pal.Navy; l.bottom = Pal.Navy; l.accent = Pal.Gold; l.style = Hair.Short; break;
                case Role.Pianist: l.top = Pal.Black; l.bottom = Pal.Black; l.accent = Pal.White; l.jacket = true; break;
                case Role.Cleaner: l.top = l.bottom = Pal.Teal; l.sleeves = false; l.glasses = l.beard = false; l.style = Pick(Hair.Bun, Hair.Bob, Hair.Short); l.trim = Pal.Yellow; l.accent = Pal.Red; l.shoe = Pal.White; l.wear = Wear.Apron | Wear.Bib | Wear.Gloves | Wear.Scarf; l.held = Held.Broom; break;
                case Role.Technician: l.top = Pal.Orange; l.bottom = Pal.Blue; l.hat = Hat.Work; l.trim = Pal.Orange; l.shoe = Pal.WoodDark; l.wear = Wear.Overall; l.held = Held.Toolbox; if (l.style is Hair.Afro or Hair.Curly) l.style = Hair.Short; break;
                case Role.Doorman: l.top = Pal.GreenDark; l.bottom = Pal.Black; l.hat = Hat.Peaked; l.trim = Pal.GreenDark; l.wear = Wear.Coat; if (l.style is Hair.Afro or Hair.Curly) l.style = Hair.Short; break;
                case Role.Accountant: l.top = Pal.WoodMid; l.bottom = Pal.WoodDark; l.accent = Pal.White; l.glasses = true; l.trim = Pal.Green; l.wear = Wear.Vest | Wear.Visor; l.held = Held.Ledger; if (l.style is Hair.Afro or Hair.Curly) l.style = Hair.Side; break;
                case Role.Manager: l.role = Role.Guest; l.top = l.bottom = Pal.Purple; l.accent = Pal.White; l.jacket = true; l.trim = Pal.Gold; l.wear = Wear.Tie; l.held = Held.Clipboard; break;
                case Role.Inspector: return Of(Who.Inspector); case Role.Baron: return Of(Who.Baron); case Role.Rich: return Of(Who.Rich);
                case Role.Brawler: l.top = Pal.Charcoal; l.bottom = Pal.Black; l.accent = Pal.RedDark; l.jacket = true; l.style = Hair.Bald; l.beard = true; break;
                case Role.Singer: l.top = Pal.Red; l.bottom = Pal.Red; l.skirt = true; l.sleeves = false; l.style = Pick(Hair.Long, Hair.Bob, Hair.Bun); l.beard = false; break;
            }
            return l;
        }
    }

    /// Karakter parçalarının modelleri. Yüz +z yönündedir.
    public static class PersonMesh
    {
        static readonly Dictionary<string, (Mesh, int[])> cache = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => cache.Clear();
        static Vector3 V(float x, float y, float z) => new(x, y, z); static Vector2 P(float r, float y) => new(r, y);

        public static (Mesh mesh, int[] subs) Get(string key, System.Action<MeshKit> make) { if (cache.TryGetValue(key, out var c) && c.Item1) return c; var k = new MeshKit(); make(k); var m = k.ToMesh(key, out var s); return cache[key] = (m, s); }

        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public static void Head(MeshKit k, Look l)
        {
            var c = V(0, .2f, 0); var r = V(.205f, .2f, .19f); k.Ellipsoid(c, r, l.skin, 28, 20);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Ellipsoid(V(e * .203f, .185f, -.005f), V(.026f, .042f, .032f), l.skin, 10, 8); k.Ellipsoid(V(e * .072f, .195f, .176f), V(.02f, .03f, .012f), Pal.Eye, 12, 8); k.Ellipsoid(V(e * .066f, .206f, .187f), V(.006f, .008f, .004f), Pal.White, 8, 6);
                k.Push(V(e * .076f, .25f, .177f), Quaternion.Euler(-12, e * 22, e * -7)); k.Box(Vector3.zero, V(.056f, .013f, .012f), l.style == Hair.Bald ? Pal.Hair2 : l.hair, .005f); k.Pop(); k.Ellipsoid(V(e * .118f, .145f, .146f), V(.026f, .016f, .008f), Pal.Blush, 10, 6);
            }
            k.Ellipsoid(V(0, .168f, .19f), V(.016f, .014f, .014f), l.skin, 10, 8); k.Push(V(0, .117f, .172f), Quaternion.Euler(18, 0, 0)); k.Box(Vector3.zero, V(.048f, .01f, .01f), Pal.RedDark, .004f); k.Pop();
            bool cap = l.role == Role.Guard || l.hat != Hat.None || l.Has(Wear.Visor | Wear.Scarf | Wear.Bandana);
            if (l.style != Hair.Bald) HairShell(k, l, c, r, cap);
            if (l.mustache) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .034f, .143f, .19f), Quaternion.Euler(0, e * 14, e * -14)); k.Ellipsoid(Vector3.zero, V(.04f, .016f, .016f), l.style == Hair.Bald ? Pal.Hair2 : l.hair, 12, 8); k.Pop(); }
            if (l.hat == Hat.Top) k.Lathe(new[] { P(.2f, .285f), P(.29f, .29f), P(.295f, .305f), P(.205f, .318f), P(.19f, .335f), P(.192f, .385f), P(.185f, .4f), P(.2f, .58f), P(.19f, .592f), P(0, .594f) }, 28, (i, _) => i is 4 or 5 ? Pal.RedDark : Pal.Black, 1, .96f, 40);
            if (l.hat is Hat.Cap or Hat.Work)
            {
                Pal h = l.hat == Hat.Work ? l.trim : l.role == Role.Dealer ? Pal.Charcoal : l.top == Pal.Charcoal ? Pal.WoodDark : l.top == Pal.WoodMid ? Pal.DarkGray : Pal.Charcoal; k.Push(V(0, .3f, .004f), Quaternion.Euler(7, 0, 0)); k.Lathe(new[] { P(.204f, -.022f), P(.214f, .0f), P(.236f, .034f), P(.226f, .068f), P(.15f, .098f), P(0, .108f) }, 26, h, 1, 1.02f, 60); k.Pop();
                k.Push(V(0, .292f, .19f), Quaternion.Euler(16, 0, 0)); k.Slab(MeshKit.RoundRect(.27f, .15f, .07f, 6), -.009f, .009f, h, .006f); k.Pop(); k.Ellipsoid(V(0, .408f, -.008f), V(.018f, .01f, .018f), h, 8, 6);
            }
            if (l.beard) k.Ellipsoid(c, r, (_, _) => l.hair, (y, p) => { float t = Smooth(-20, -30, p + 14 * Cos(y * 1.6f * Deg2Rad)) * Smooth(108, 92, Abs(y)); return Lerp(.86f, 1.045f, t); }, 28, 20);
            if (l.role == Role.Guard) { k.Lathe(new[] { P(.2f, .27f), P(.212f, .29f), P(.21f, .335f), P(.25f, .39f), P(.235f, .425f), P(.12f, .445f), P(0, .45f) }, 24, (i, _) => i < 2 ? Pal.Black : Pal.Navy, 1, .97f, 40); k.Push(V(0, .285f, .19f), Quaternion.Euler(14, 0, 0)); k.Slab(MeshKit.RoundRect(.25f, .16f, .075f, 5), -.008f, .008f, Pal.Black, .005f); k.Pop(); k.Ellipsoid(V(0, .365f, .222f), V(.024f, .028f, .01f), Pal.Gold, 10, 8); }
            if (l.glasses || (l.role == Role.Guard && l.hair == Pal.Hair6)) { for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .076f, .198f, .186f), Quaternion.Euler(0, e * 14, 0)); k.Box(Vector3.zero, V(.09f, .056f, .016f), Pal.Black, .008f); k.Pop(); k.Rod(V(e * .118f, .205f, .172f), V(e * .206f, .2f, .02f), .006f, Pal.Black, 5); } k.Rod(V(-.03f, .205f, .196f), V(.03f, .205f, .196f), .006f, Pal.Black, 5); }
            if (l.hat == Hat.Straw) k.Lathe(new[] { P(.19f, .27f), P(.33f, .262f), P(.335f, .274f), P(.212f, .3f), P(.206f, .345f), P(.19f, .42f), P(.15f, .445f), P(0, .45f) }, 28, (i, _) => i == 3 ? l.trim : Pal.Beige, 1, .98f, 50);
            if (l.hat == Hat.Peaked) { k.Lathe(new[] { P(.2f, .27f), P(.212f, .29f), P(.21f, .335f), P(.262f, .395f), P(.245f, .43f), P(.12f, .45f), P(0, .455f) }, 24, (i, _) => i < 2 ? Pal.Gold : l.trim, 1, .97f, 40); k.Push(V(0, .285f, .19f), Quaternion.Euler(14, 0, 0)); k.Slab(MeshKit.RoundRect(.25f, .16f, .075f, 5), -.008f, .008f, Pal.Black, .005f); k.Pop(); }
            if (l.Has(Wear.Visor)) { k.Lathe(new[] { P(.19f, .266f), P(.209f, .27f), P(.202f, .304f), P(.182f, .31f) }, 26, Pal.Black, 1, .95f, 40); k.Push(V(0, .28f, .205f), Quaternion.Euler(12, 0, 0)); k.Slab(MeshKit.RoundRect(.31f, .17f, .08f, 6), -.007f, .007f, l.trim, .005f); k.Pop(); }
            if (l.Has(Wear.Scarf | Wear.Bandana))
            {
                bool band = !l.Has(Wear.Scarf); Pal cloth = band ? l.trim : l.accent; k.Ellipsoid(c + V(0, .004f, -.006f), r, (_, _) => cloth, (y, p) => { float low = Lerp(34, -22, Smooth(50, 110, Abs(y))), t = Smooth(-5, 5, p - low); return Lerp(.86f, 1.12f, band ? t * Smooth(low + 26, low + 16, p) : t); }, 36, 26);
                for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .03f, .1f, -.225f), Quaternion.Euler(14, 0, e * 24)); k.Ellipsoid(Vector3.zero, V(.024f, .06f, .014f), cloth, 10, 8); k.Pop(); }
            }
            if (l.Has(Wear.Curlers)) for (int i = 0; i < 9; i++) { float a = (i % 3 - 1) * 48, b = 48 + i / 3 * 40; k.Push(c + Quaternion.Euler(-b, 0, 0) * Quaternion.Euler(0, a, 0) * V(0, 0, .235f), Quaternion.Euler(-b, 0, 90)); k.Cylinder(V(0, -.04f, 0), .03f, .08f, l.trim, 10, .006f); k.Pop(); }
            if (l.Has(Wear.Cigar)) { k.Rod(V(.026f, .112f, .178f), V(.062f, .102f, .262f), .011f, Pal.WoodMid, 8); k.Ellipsoid(V(.064f, .1015f, .266f), Vector3.one * .012f, Pal.Orange, 8, 6); }
            if (l.Has(Wear.Earpiece)) { k.Ellipsoid(V(.222f, .19f, .012f), Vector3.one * .013f, Pal.White, 8, 6); k.Tube(new[] { V(.222f, .18f, .008f), V(.215f, .1f, -.02f), V(.13f, .02f, -.05f) }, .005f, Pal.White, 5); }
        }

        static void HairShell(MeshKit k, Look l, Vector3 c, Vector3 r, bool cap)
        {
            float vol = l.style switch { Hair.Afro => 1.3f, Hair.Curly => 1.2f, Hair.Bob or Hair.Long => 1.12f, _ => 1.085f }; if (cap) vol = 1.05f; bool flat = l.hat is Hat.Work or Hat.Peaked or Hat.Straw; if (flat) vol = 1.02f;
            float back = l.style switch { Hair.Bob or Hair.Long => -72, Hair.Afro => -35, Hair.Curly => -45, Hair.Bun or Hair.Pony => -38, _ => -34 };
            float Line(float yaw) { float a = Abs(yaw); float front = l.style switch { Hair.Side => 30 + yaw * .32f * (a < 60 ? 1 : 60 / a), Hair.Bob => 20, Hair.Long => 40 - 16 * Smooth(0, 45, a), Hair.Bun or Hair.Pony => 38, Hair.Curly => 24 + 5 * Sin(yaw * .16f), Hair.Afro => 26, _ => 33 + 4 * Sin(yaw * .12f + 1) }; return Lerp(front, back, Smooth(l.style is Hair.Bob or Hair.Long ? 42 : 62, l.style is Hair.Bob or Hair.Long ? 66 : 100, a)); }
            k.Ellipsoid(c + V(0, .004f, -.006f), r, (_, _) => l.hair, (y, p) => { float t = Smooth(-7, 7, p - Line(y)), v = vol; if (l.style is Hair.Curly or Hair.Afro) v += .022f * Sin(y * .21f) * Sin(p * .26f); if (l.style == Hair.Side && !flat) v += .04f * Smooth(10, 80, p); return Lerp(.86f, v, t); }, 36, 26);
            if (l.style == Hair.Bun && !flat && !l.Has(Wear.Scarf)) k.Ellipsoid(V(0, .4f, -.06f), Vector3.one * .08f, l.hair, 14, 10);
            if (l.style == Hair.Pony) { k.Ellipsoid(V(0, .27f, -.215f), V(.04f, .04f, .035f), Pal.Red, 10, 8); k.Push(V(0, .16f, -.255f), Quaternion.Euler(14, 0, 0)); k.Ellipsoid(Vector3.zero, V(.055f, .125f, .05f), l.hair, 14, 10); k.Pop(); }
            if (l.style == Hair.Long) k.Ellipsoid(V(0, .03f, -.1f), V(.185f, .2f, .09f), l.hair, 18, 12);
        }

        public static void Torso(MeshKit k, Look l)
        {
            bool vest = l.Vested, belly = l.Has(Wear.Belly), overall = l.Has(Wear.Overall), bib = l.Has(Wear.Bib); Pal apron = l.Has(Wear.Gloves) ? Pal.White : l.trim;
            Pal Col(int i, float a)
            {
                if (a > PI) a -= 2 * PI; a = Abs(a); if (i == 0) return l.bottom; if (overall && (i <= 3 || i == 4 && a < .7f)) return l.bottom; if (bib && i is >= 1 and <= 4 && a < .85f) return apron; if (i >= 6) return l.role == Role.Singer ? l.skin : vest || l.jacket ? l.accent : l.top;
                if (vest) return i >= 3 && a < .16f + (i - 3) * .16f || i >= 5 ? l.accent : l.top; if (l.jacket) return a < .2f + i * .05f ? l.accent : l.top; if (l.role == Role.Guard && i == 1) return Pal.Black; if (l.role == Role.Singer && i >= 5) return l.skin; return l.top;
            }
            k.Lathe(new[] { P(.1f, -.05f), P(.142f, -.01f), P(.144f, .035f), P(.135f, .12f), P(.142f, .21f), P(.15f, .29f), P(.12f, .355f), P(.055f, .385f), P(.05f, .42f) }, 28, Col, 1, .76f, 70);
            float f = .112f;
            if (vest && !l.Has(Wear.Sweater) || l.role == Role.Pianist) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .028f, .335f, f - .012f), Quaternion.Euler(0, 0, e * 12)); k.Box(Vector3.zero, V(.05f, .036f, .02f), Pal.Black, .01f); k.Pop(); }
            if (vest) for (int i = 0; i < 3; i++) k.Ellipsoid(V(0, .05f + i * .05f, .11f - i * .001f), Vector3.one * .007f, Pal.Gold, 6, 5);
            if (l.role == Role.Guard) { k.Ellipsoid(V(.065f, .25f, .103f), V(.02f, .025f, .008f), Pal.Gold, 8, 6); k.Box(V(0, .3f, .1f), V(.03f, .08f, .012f), Pal.Black, .005f); k.Box(V(0, .015f, .112f), V(.04f, .035f, .012f), Pal.Gold, .005f); }
            if (l.jacket && l.role == Role.Guest) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .058f, .29f, .098f), Quaternion.Euler(-12, e * 20, e * 16)); k.Box(Vector3.zero, V(.036f, .12f, .014f), l.top, .006f); k.Pop(); }
            if (l.role == Role.Waiter) { k.Box(V(0, .335f, .1f), V(.05f, .03f, .02f), l.accent, .01f); }
            if (belly) k.Ellipsoid(V(0, .125f, .022f), V(.176f, .165f, .148f), (y, p) => bib && Abs(y) < 52 ? apron : l.jacket && Abs(y) < 11 ? l.accent : p < -28 ? l.bottom : l.top, null, 28, 18);
            if (l.Has(Wear.Chain)) { for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .1f, .17f, .142f), V(e * .06f, .135f, .164f), V(0, .13f, .172f) }, .0075f, Pal.Gold, 6); k.Ellipsoid(V(.104f, .172f, .14f), V(.018f, .018f, .01f), Pal.Gold, 10, 6); }
            if (l.Has(Wear.Tie | Wear.LooseTie))
            {
                bool loose = l.Has(Wear.LooseTie); k.Push(V(0, loose ? .315f : .335f, f - .008f), Quaternion.Euler(-4, 0, loose ? 9 : 0)); k.Box(Vector3.zero, V(.042f, .034f, .024f), l.trim, .008f); k.Box(V(0, -.09f, .008f), V(loose ? .052f : .042f, .16f, .012f), l.trim, .005f); k.Pop();
            }
            if (l.Has(Wear.Apron) && !belly) { if (!bib) k.Lathe(new[] { P(.146f, .02f), P(.153f, .024f), P(.151f, .05f), P(.143f, .054f) }, 24, l.trim, 1, .78f, 40); for (int e = -1; e <= 1; e++) { k.Push(V(e * .085f, -.05f, .112f - Abs(e) * .022f), Quaternion.Euler(-7, e * 32, 0)); k.Box(Vector3.zero, V(.1f, .2f, .014f), apron, .006f); k.Pop(); } }
            if (overall)
            {
                for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .066f, .315f, .083f), Quaternion.Euler(-24, 0, e * -8)); k.Box(Vector3.zero, V(.03f, .12f, .016f), l.bottom, .005f); k.Pop(); k.Ellipsoid(V(e * .064f, .272f, .108f), V(.012f, .012f, .007f), Pal.Gold, 8, 6); }
                k.Box(V(0, .22f, .112f), V(.07f, .05f, .01f), Pal.Navy, .004f); k.Lathe(new[] { P(.147f, .0f), P(.158f, .005f), P(.158f, .034f), P(.147f, .04f) }, 24, Pal.Leather, 1, .8f, 40); k.Box(V(-.13f, -.015f, .055f), V(.05f, .075f, .05f), Pal.LeatherDark, .01f); k.Rod(V(-.125f, .01f, .06f), V(-.12f, .06f, .066f), .009f, Pal.Yellow, 6); k.Rod(V(-.142f, .01f, .045f), V(-.142f, .05f, .05f), .007f, Pal.Steel, 6);
            }
            if (l.Has(Wear.Coat))
            {
                k.Lathe(new[] { P(.08f, -.22f), P(.198f, -.24f), P(.202f, -.228f), P(.172f, -.08f), P(.152f, .03f), P(.14f, .04f) }, 24, (i, _) => i is 1 ? Pal.Gold : l.top, 1, .84f, 60); k.Lathe(new[] { P(.146f, .035f), P(.156f, .04f), P(.154f, .066f), P(.142f, .07f) }, 24, Pal.Gold, 1, .79f, 40);
                for (int e = -1; e <= 1; e += 2) { for (int i = 0; i < 3; i++) k.Ellipsoid(V(e * .042f, .12f + i * .07f, .106f), Vector3.one * .012f, Pal.Gold, 8, 6); k.Ellipsoid(V(e * .135f, .335f, 0), V(.055f, .018f, .05f), Pal.Gold, 14, 8); }
            }
            if (l.Has(Wear.Camera)) { for (int e = -1; e <= 1; e += 2) k.Rod(V(e * .05f, .2f, .13f), V(e * .062f, .365f, .05f), .007f, Pal.Leather, 5); k.Box(V(0, .17f, .145f), V(.125f, .08f, .05f), Pal.Black, .01f); k.Box(V(.03f, .216f, .145f), V(.035f, .016f, .03f), Pal.Steel, .004f); k.Push(V(0, .165f, .165f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .03f, .036f, Pal.Steel, 14, .005f); k.Pop(); k.Ellipsoid(V(0, .165f, .2f), V(.022f, .022f, .008f), Pal.MirrorBlue, 12, 6); }
            if (l.Has(Wear.Flowers)) for (int i = 0; i < 22; i++) { float a = i * 2.4f, y = .05f + i * 7 % 22 * .0125f, q = .146f; if (Abs(DeltaAngle(a * Rad2Deg, 0)) < 34 && y is > .11f and < .24f) continue; k.Push(V(Sin(a) * q, y, Cos(a) * q * .77f), Quaternion.Euler(0, a * Rad2Deg, 0)); k.Ellipsoid(Vector3.zero, V(.021f, .021f, .006f), i % 2 == 0 ? Pal.White : Pal.Yellow, 8, 6); k.Pop(); }
            if (l.Has(Wear.Badge)) { k.Box(V(.052f, .03f, .108f), V(.036f, .042f, .012f), Pal.Black, .005f); k.Ellipsoid(V(.052f, .031f, .115f), V(.013f, .016f, .006f), Pal.Gold, 8, 6); }
            if (l.Has(Wear.Pearls)) for (int i = 0; i < 16; i++) { float a = i * PI / 8; k.Ellipsoid(V(Sin(a) * .112f, .362f - .016f * Cos(a), Cos(a) * .094f), Vector3.one * .015f, Pal.White, 8, 6); }
            if (l.skirt)
            {
                Pal Sk(int i, float a) { if (a > PI) a -= 2 * PI; return l.role == Role.Waiter && Abs(a) < .75f ? Pal.White : l.bottom; }
                float len = l.role == Role.Singer ? .3f : .19f; k.Lathe(new[] { P(.06f, -len + .02f), P(.2f, -len), P(.205f, -len + .012f), P(.17f, -.06f), P(.147f, .03f), P(.13f, .04f) }, 24, Sk, 1, .82f, 60);
            }
        }

        public static void UpperArm(MeshKit k, Look l) { Pal c = l.role == Role.Singer ? l.skin : l.Vested ? l.accent : l.top; k.Lathe(new[] { P(0, -.17f), P(.034f, -.165f), P(.044f, -.12f), P(.05f, -.03f), P(.042f, .025f), P(0, .045f) }, 14, c, 1, 1, 90); }
        public static void Forearm(MeshKit k, Look l) { bool gloves = l.Has(Wear.Gloves); Pal c = gloves ? l.trim : !l.sleeves || l.role == Role.Singer ? l.skin : l.Vested ? l.accent : l.top; k.Lathe(new[] { P(0, -.14f), P(.036f, -.135f), P(.04f, -.06f), P(.042f, 0), P(.03f, .03f), P(0, .035f) }, 14, c, 1, 1, 90); k.Ellipsoid(V(0, -.16f, .004f), V(.037f, .042f, .036f), gloves ? l.trim : l.skin, 12, 10); if (l.Has(Wear.Coat)) k.Lathe(new[] { P(.036f, -.136f), P(.044f, -.134f), P(.045f, -.11f), P(.037f, -.108f) }, 14, Pal.Gold, 1, 1, 40); }
        public static void Thigh(MeshKit k, Look l) => k.Lathe(new[] { P(0, -.205f), P(.046f, -.2f), P(.054f, -.1f), P(.062f, 0), P(.045f, .04f), P(0, .05f) }, 14, l.skirt && l.role != Role.Waiter ? l.skin : l.bottom, 1, 1, 90);
        public static void Shin(MeshKit k, Look l) { k.Lathe(new[] { P(0, -.17f), P(.042f, -.165f), P(.046f, -.08f), P(.048f, 0), P(.03f, .03f), P(0, .035f) }, 14, l.skirt ? l.skin : l.bottom, 1, 1, 90); k.Push(V(0, -.21f, .022f)); k.Slab(MeshKit.RoundRect(.088f, .15f, .042f, 5), 0, .055f, l.shoe, .014f); k.Pop(); }
        public static void Notebook(MeshKit k) { k.Push(Vector3.zero, Quaternion.Euler(-50, 0, 0)); k.Box(Vector3.zero, V(.15f, .018f, .2f), Pal.RedDark, .005f); k.Box(V(0, .012f, 0), V(.135f, .012f, .185f), Pal.White, .003f); for (int i = 0; i < 4; i++) k.Box(V(-.01f, .019f, .06f - i * .035f), V(.09f, .002f, .008f), Pal.DarkGray, .0005f); k.Pop(); }
        public static void Tray(MeshKit k) { k.Lathe(new[] { P(0, 0), P(.15f, 0), P(.165f, .018f), P(.155f, .018f), P(.145f, .008f), P(0, .008f) }, 22, Pal.Steel); for (int i = 0; i < 3; i++) { float a = i * 2.1f; k.Cylinder(V(Sin(a) * .08f, .008f, Cos(a) * .08f), .024f, .07f, i == 0 ? Pal.Orange : i == 1 ? Pal.Red : Pal.Yellow, 10, .005f); } }
        /// Hilecinin kolundan görünen kart. Yalnız sağ koldadır.
        public static void SleeveCard(MeshKit k) { k.Push(V(.03f, -.135f, .026f), Quaternion.Euler(0, 40, 12)); k.Box(Vector3.zero, V(.042f, .062f, .005f), Pal.White, .002f); k.Box(V(0, -.012f, .003f), V(.014f, .014f, .003f), Pal.Red, .001f); k.Pop(); }
        /// Başlangıç noktası fırçanın yere değdiği yerdir.
        public static void Broom(MeshKit k) { k.Box(V(0, .05f, 0), V(.24f, .1f, .05f), Pal.Yellow, .012f); k.Box(V(0, .115f, 0), V(.2f, .04f, .056f), Pal.Red, .012f); k.Rod(V(0, .12f, 0), V(0, .92f, 0), .014f, Pal.WoodLight, 8); }
        /// Başlangıç noktası sapın ortasıdır.
        public static void Toolbox(MeshKit k) { k.Rod(V(0, 0, -.05f), V(0, 0, .05f), .011f, Pal.Black, 6); for (int e = -1; e <= 1; e += 2) k.Rod(V(0, 0, e * .05f), V(0, -.045f, e * .06f), .009f, Pal.Black, 6); k.Box(V(0, -.095f, 0), V(.11f, .1f, .22f), Pal.Red, .012f); k.Box(V(0, -.066f, 0), V(.116f, .012f, .226f), Pal.RedDark, .004f); k.Box(V(-.057f, -.07f, 0), V(.01f, .03f, .04f), Pal.Steel, .003f); }
        public static void Wrench(MeshKit k) { k.Rod(V(0, 0, -.03f), V(0, 0, .13f), .012f, Pal.Steel, 6); for (int e = -1; e <= 1; e += 2) k.Box(V(e * .02f, 0, .155f), V(.018f, .02f, .05f), Pal.Steel, .004f); k.Box(V(0, 0, .132f), V(.058f, .02f, .02f), Pal.Steel, .004f); }
        public static void Clipboard(MeshKit k) { k.Push(Vector3.zero, Quaternion.Euler(-50, 0, 0)); k.Box(Vector3.zero, V(.17f, .012f, .23f), Pal.WoodLight, .004f); k.Box(V(0, .008f, -.01f), V(.145f, .006f, .19f), Pal.White, .002f); k.Box(V(0, .014f, .1f), V(.07f, .018f, .03f), Pal.Steel, .005f); for (int i = 0; i < 4; i++) k.Box(V(-.01f, .0125f, .055f - i * .035f), V(.1f, .002f, .008f), Pal.DarkGray, .0005f); k.Pop(); }
    }
}
