using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    // Yeni personel Singer ile Inspector arasında: personel Guest..Singer döngüsünün dışında kalsın,
    // ama ">= Inspector" sabah temizliğine de takılmasın.
    public enum Role { Guest, Dealer, Waiter, Guard, Cashier, Bartender, Pianist, Singer, Janitor, Technician, Doorman, Accountant, Manager, Inspector, Baron, Rich, Brawler, Visitor }

    public static class Roles
    {
        public static bool IsStaff(this Role r) => r is >= Role.Dealer and <= Role.Manager;
        public static bool IsStory(this Role r) => r >= Role.Inspector;
    }

    public enum GuestType { None, Local, Tourist, Gambler, Cheat, Undercover, Whale, NightShift }
    /// Olaylarda konuşan yeni yüzler.
    public enum Face { PalaceBoss, VelvetBoss, HarbourBoss, TaxInspector, Landlord, Neighbour, Journalist, Gang }
    public enum Hat { None, Top, Cap, Hard, Pillbox, Visor, Fedora, Beanie }
    /// Kıyafete eklenen işaretler.
    [System.Flags]
    public enum Gear { None = 0, Apron = 1, ToolBelt = 2, Camera = 4, Chain = 8, SleeveCard = 16, Earpiece = 32, Buttons = 64, Badge = 128, Keys = 256, PressCard = 512, Vest = 1024, Tie = 2048 }
    public enum Hair { Short, Side, Bob, Long, Bun, Pony, Afro, Curly, Bald }
    /// Gövde tipi. None: eski tek gövde (eski modlar, personel, adı olan karakterler). Diğerleri House Edge kalabalığı.
    public enum Build { None, Thin, Normal, Wide }
    /// Yüz ifadesi: normal, sevinç (Cheer), üzüntü (Sad), öfke (Fight).
    public enum MoodFace { Neutral, Happy, Sad, Angry }

    public struct Look
    {
        public Role role; public Pal skin, hair, top, bottom, shoe, accent; public Hair style; public bool jacket, skirt, sleeves, beard, glasses, mustache; public Hat hat;
        public GuestType guest; public Gear gear; public Build build;
        /// Hazır çizilmiş kişinin adı (PersonCast). Boşsa PersonBody görünüşe uyan birini seçer.
        public string figure;
        /// Model önbelleğinin anahtarı: görünüşü değiştiren her alan burada olmalı.
        public string Key => $"{role}|{skin}|{hair}|{style}|{top}|{bottom}|{accent}|{shoe}|{jacket}|{skirt}|{sleeves}|{beard}|{glasses}|{mustache}|{hat}|{guest}|{gear}|{build}" + (string.IsNullOrEmpty(figure) ? "" : "|" + figure);
        public bool Has(Gear g) => (gear & g) != 0;
        /// Kalabalığın yaşlısı: saçı kır.
        public bool Elder => build != Build.None && hair == Pal.Hair6;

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
            l.figure = PersonCast.Of(w);
            return l;
        }

        /// Olay yüzlerinin sabit görünümü.
        public static Look Of(Face f)
        {
            var l = new Look { role = Role.Guest, skin = Pal.Skin2, hair = Pal.Hair1, style = Hair.Side, shoe = Pal.Black, sleeves = true, jacket = true, accent = Pal.White, bottom = Pal.Charcoal };
            switch (f)
            {
                case Face.PalaceBoss: l.top = Pal.Black; l.bottom = Pal.Black; l.hair = Pal.Hair6; l.mustache = true; l.gear = Gear.Tie | Gear.Buttons; break;
                case Face.VelvetBoss: l.top = Pal.Purple; l.bottom = Pal.Purple; l.skirt = true; l.jacket = false; l.hair = Pal.Hair5; l.style = Hair.Long; l.gear = Gear.Chain; break;
                case Face.HarbourBoss: l.top = Pal.Navy; l.jacket = false; l.hat = Hat.Cap; l.hair = Pal.Hair6; l.style = Hair.Short; l.mustache = true; l.gear = Gear.Apron; break;
                case Face.TaxInspector: l.top = Pal.Gray; l.bottom = Pal.Gray; l.glasses = true; l.gear = Gear.Tie; break;
                case Face.Landlord: l.top = Pal.BeigeDark; l.bottom = Pal.WoodDark; l.style = Hair.Bald; l.mustache = true; l.gear = Gear.Keys; break;
                case Face.Neighbour: l.top = Pal.Teal; l.bottom = Pal.WoodDark; l.jacket = false; l.skirt = true; l.hair = Pal.Hair6; l.style = Hair.Curly; l.glasses = true; break;
                case Face.Journalist: l.top = Pal.Green; l.bottom = Pal.WoodMid; l.accent = Pal.Cream; l.hair = Pal.Hair3; l.style = Hair.Short; l.hat = Hat.Fedora; l.gear = Gear.PressCard | Gear.Camera; break;
                case Face.Gang: l.top = Pal.Charcoal; l.bottom = Pal.Black; l.accent = Pal.Black; l.style = Hair.Short; l.beard = true; l.hat = Hat.Beanie; l.gear = Gear.Chain; break;
            }
            l.figure = PersonCast.Of(f);
            return l;
        }

        /// Salonun yarısı kumarbazdır: ceketi beş koyu tondan gelir ki kalabalık tek renk olmasın. Tipi altın zinciri belli eder.
        public static readonly Pal[] GamblerJackets = { Pal.Purple, Pal.RedDark, Pal.Navy, Pal.GreenDark, Pal.Black };
        /// Esnafın yeleği. Tipi kasketi belli eder.
        public static readonly Pal[] LocalVests = { Pal.WoodMid, Pal.WoodDark, Pal.BeigeDark, Pal.Gray, Pal.GreenDark };

        /// Müşteri tipi: sıradan misafirin üstüne tipin işareti. Hileci ve sivil polis yalnız ipucuyla ayrılır,
        /// bu yüzden onlarda ek Random çağrısı yoktur.
        public static Look For(GuestType t)
        {
            var l = For(Role.Guest); l.guest = t;
            switch (t)
            {
                case GuestType.Local:
                    l.top = Pick(LocalVests); l.accent = Pal.Cream; l.bottom = Pal.DarkGray; l.jacket = false; l.sleeves = true; l.skirt = false;
                    l.hat = Hat.Cap; l.gear = Gear.Vest; l.style = Pick(Hair.Short, Hair.Side); l.mustache = Random.value < .7f;
                    break;
                case GuestType.Tourist:
                    l.top = Pick(Pal.Yellow, Pal.Orange, Pal.Pink, Pal.Teal); l.bottom = Pal.Beige; l.jacket = false; l.sleeves = false; l.gear = Gear.Camera;
                    break;
                case GuestType.Gambler:
                    l.top = Pick(GamblerJackets); l.bottom = Pal.Black; l.accent = Pal.Black; l.jacket = true; l.sleeves = true; l.gear = Gear.Chain;
                    break;
                case GuestType.Cheat: l.gear = Gear.SleeveCard; break;
                case GuestType.Undercover: l.gear = Gear.Earpiece; break;
                case GuestType.NightShift: // işten çıkmış: düz gömlek, koyu pantolon
                    l.top = Pick(Pal.Navy, Pal.DarkGray); l.bottom = Pal.DarkGray; l.jacket = false; l.sleeves = true; l.skirt = false; l.hat = Hat.Cap;
                    break;
                case GuestType.Whale:
                    l.top = Pal.Cream; l.bottom = Pal.Cream; l.accent = Pal.RedDark; l.jacket = true; l.sleeves = true; l.skirt = false; l.hat = Hat.Fedora; l.gear = Gear.Chain;
                    break;
            }
            return l;
        }

        /// Karaya çıkan tayfa (#915): hepsi aynı lacivert ceket ve beyaz pantolonla. Ceket düğmeleri onu öteki kumarbazlardan ayırır.
        public static Look Sailor()
        {
            var l = For(GuestType.Gambler);
            l.top = Pal.Navy; l.bottom = Pal.White; l.accent = Pal.White; l.skirt = false; l.gear = Gear.Buttons;
            return l;
        }

        /// Gövdeyi görünüşün kendisi seçer (FNV özeti): fazladan zar atılmaz, aynı kişi hep aynı gövdeyle gelir.
        static Build BuildOf(Look l)
        {
            uint h = 2166136261; foreach (char c in l.Key) h = (h ^ c) * 16777619; h ^= h >> 15;
            return (h % 10) switch { < 3 => Build.Thin, < 7 => Build.Normal, _ => Build.Wide };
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
                case Role.Janitor: l.top = Pal.Teal; l.bottom = Pal.Teal; l.accent = Pal.White; l.gear = Gear.Apron; break;
                case Role.Technician: l.top = Pal.Orange; l.bottom = Pal.Navy; l.hat = Hat.Hard; l.gear = Gear.ToolBelt; break;
                case Role.Doorman: l.top = Pal.RedDark; l.bottom = Pal.RedDark; l.accent = Pal.Gold; l.hat = Hat.Pillbox; l.gear = Gear.Buttons; break;
                case Role.Accountant: l.top = Pal.GreenDark; l.bottom = Pal.Charcoal; l.accent = Pal.White; l.glasses = true; l.hat = Hat.Visor; l.gear = Gear.Vest; if (l.style is Hair.Afro or Hair.Curly) l.style = Hair.Short; break;
                case Role.Manager: l.top = Pal.DarkGray; l.bottom = Pal.DarkGray; l.accent = Pal.White; l.jacket = true; l.style = Hair.Side; l.beard = false; l.gear = Gear.Tie | Gear.Badge; break;
                case Role.Dealer: l.top = Pick(Pal.Red, Pal.Red, Pal.Black); l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Bartender: l.top = Pal.Black; l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Cashier: l.top = Pal.Red; l.bottom = Pal.Black; l.accent = Pal.White; break;
                case Role.Waiter when Story.Rise: l.top = Pal.White; l.bottom = Pal.Black; l.accent = Pal.GreenDark; l.style = Pick(Hair.Short, Hair.Side); l.beard = false; l.mustache = Random.value < .5f; break;
                case Role.Waiter: l.top = Pal.White; l.bottom = Pal.Black; l.accent = Pal.Red; l.skirt = true; l.style = Pick(Hair.Bob, Hair.Bun, Hair.Pony, Hair.Long); l.beard = false; break;
                case Role.Guard when Story.Rise: l.role = Role.Guest; l.top = Pal.Black; l.bottom = Pal.Charcoal; l.accent = Pal.Black; l.jacket = true; l.style = Hair.Short; l.beard = true; l.skirt = false; break;
                case Role.Guard: l.top = Pal.Navy; l.bottom = Pal.Navy; l.accent = Pal.Gold; l.style = Hair.Short; break;
                case Role.Pianist: l.top = Pal.Black; l.bottom = Pal.Black; l.accent = Pal.White; l.jacket = true; break;
                case Role.Inspector: return Of(Who.Inspector); case Role.Baron: return Of(Who.Baron); case Role.Rich: return Of(Who.Rich);
                case Role.Brawler: l.top = Pal.Charcoal; l.bottom = Pal.Black; l.accent = Pal.RedDark; l.jacket = true; l.style = Hair.Bald; l.beard = true; break;
                case Role.Singer: l.top = Pal.Red; l.bottom = Pal.Red; l.skirt = true; l.sleeves = false; l.style = Pick(Hair.Long, Hair.Bob, Hair.Bun); l.beard = false; break;
            }
            if (r == Role.Guest && GameMode.HouseEdge) l.build = BuildOf(l);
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

        /// Kalabalığın yüz oranları (#607): çene ve elmacık genişliği (pay), burun boyu (kat), göz aralığı (metre), kaş eğimi (derece), ağız genişliği (kat). İlki #443'ün yüzü.
        public readonly struct FaceShape
        {
            public readonly float jaw, cheek, nose, gap, brow, mouth;
            public FaceShape(float jaw, float cheek, float nose, float gap, float brow, float mouth) => (this.jaw, this.cheek, this.nose, this.gap, this.brow, this.mouth) = (jaw, cheek, nose, gap, brow, mouth);
        }
        public static readonly FaceShape[] Faces =
        {
            new(0, 0, 1, 0, 0, 1), new(.08f, .01f, 1.1f, .005f, 2, 1.28f), new(-.075f, .015f, 1.5f, -.007f, -8, .8f), new(.03f, .05f, .68f, .009f, 13, 1.12f),
            new(-.05f, 0, .74f, .011f, -5, .74f), new(.055f, 0, 1.7f, -.006f, 14, 1), new(-.03f, .045f, 1.25f, .007f, -10, 1.36f), new(.09f, .03f, .85f, -.009f, -3, .78f),
        };
        /// Yüzü görünüşün kendisi seçer (Look.Key'in FNV özeti, gövdeninkinden ayrı): fazladan zar atılmaz, aynı kişi hep aynı yüzle gelir. Eski modlar, personel ve adı olanlar ilk yüzü taşır.
        public static int FaceOf(Look l)
        {
            if (l.build == Build.None || l.role != Role.Guest) return 0;
            uint h = 2166136261; foreach (char c in l.Key) h = (h ^ c) * 16777619; h = (h ^ h >> 13) * 1540483477; h ^= h >> 16;
            return (int)(h % (uint)Faces.Length);
        }
        /// Çene ve elmacığın başı (sakalı da) yana ne kadar açtığı.
        static float Widen(FaceShape f, float yaw, float pitch)
        {
            float ay = Abs(yaw);
            return f.jaw * Smooth(6, -28, pitch) * Smooth(22, 58, ay) * Smooth(135, 95, ay) + f.cheek * Smooth(-22, -4, pitch) * Smooth(24, 8, pitch) * Smooth(20, 48, ay) * Smooth(100, 70, ay);
        }

        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }

        public static void Head(MeshKit k, Look l) => Head(k, l, MoodFace.Neutral);
        public static void Head(MeshKit k, Look l, MoodFace face)
        {
            var c = V(0, .2f, 0); var r = V(.205f, .2f, .19f); var shape = Faces[FaceOf(l)];
            bool crowd = l.build != Build.None; Pal brow = l.style == Hair.Bald && !l.Elder ? Pal.Hair2 : l.hair;
            // Eski modlar ve adı olan karakterlerin normal ifadesi birebir korunur.
            if (!crowd && face == MoodFace.Neutral)
            {
                k.Ellipsoid(c, r, l.skin, 28, 20);
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Ellipsoid(V(e * .203f, .185f, -.005f), V(.026f, .042f, .032f), l.skin, 10, 8); k.Ellipsoid(V(e * .072f, .195f, .176f), V(.02f, .03f, .012f), Pal.Eye, 12, 8); k.Ellipsoid(V(e * .066f, .206f, .187f), V(.006f, .008f, .004f), Pal.White, 8, 6);
                    k.Push(V(e * .076f, .25f, .177f), Quaternion.Euler(-12, e * 22, e * -7)); k.Box(Vector3.zero, V(.056f, .013f, .012f), brow, .005f); k.Pop(); k.Ellipsoid(V(e * .118f, .145f, .146f), V(.026f, .016f, .008f), Pal.Blush, 10, 6);
                }
                k.Ellipsoid(V(0, .168f, .19f), V(.016f, .014f, .014f), l.skin, 10, 8); k.Push(V(0, .117f, .172f), Quaternion.Euler(18, 0, 0)); k.Box(Vector3.zero, V(.048f, .01f, .01f), Pal.RedDark, .004f); k.Pop();
            }
            else
            {
                // Belirgin boyun: başın altından omuza iner
                k.Lathe(new[] { P(.068f, -.04f), P(.061f, .005f), P(.063f, .055f), P(.078f, .095f) }, 16, l.skin, 1, .92f, 60);
                // Şekillendirilmiş baş: incelen çene hattı, elmacık, hafif göz çukuru ve alın/kaş kemiği
                k.Ellipsoid(c, r, (_, _) => l.skin, (yaw, pitch) =>
                {
                    float ay = Abs(yaw);
                    float jawNarrow = Smooth(-10, -52, pitch) * Smooth(18, 52, ay) * Smooth(115, 78, ay);
                    float chinOut = Smooth(-18, -42, pitch) * Smooth(-78, -50, pitch) * Smooth(32, 0, ay);
                    float cheek = Smooth(-12, 4, pitch) * Smooth(20, 6, pitch) * Smooth(20, 44, ay) * Smooth(72, 48, ay);
                    float socket = Smooth(-4, 6, pitch) * Smooth(18, 10, pitch) * Smooth(10, 22, ay) * Smooth(42, 28, ay);
                    float browRidge = Smooth(12, 22, pitch) * Smooth(36, 26, pitch) * Smooth(46, 18, ay);
                    return 1f - .085f * jawNarrow + .038f * chinOut + .024f * cheek - .022f * socket + .018f * browRidge + Widen(shape, yaw, pitch);
                }, 32, 24);
                // Kulaklar: dış kepçe ve iç kıvrım
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Ellipsoid(V(e * .198f, .188f, -.008f), V(.027f, .044f, .03f), l.skin, 10, 8);
                    k.Ellipsoid(V(e * .206f, .186f, -.002f), V(.011f, .025f, .016f), Pal.Blush, 8, 6);
                }
                // Belirgin profil burun: köprü + uç
                float longer = shape.nose - 1, broad = 1 - longer * .45f; // kısa burun yayvan, uzun burun ince ve sivri
                k.Push(V(0, .184f - longer * .004f, .191f + longer * .005f), Quaternion.Euler(-14 - longer * 9, 0, 0)); k.Box(Vector3.zero, V(.022f * broad, .042f * (1 + longer * .35f), .022f), l.skin, .009f); k.Pop();
                k.Ellipsoid(V(0, .163f - longer * .011f, .201f + longer * .017f), V(.02f * broad, .016f, .018f * (1 + longer * .5f)), l.skin, 10, 8);
                // İfadeye göre değişen göz, kaş, yanak ve ağız
                FaceParts(k, l, c, r, brow, face, shape);
            }
            bool cap = l.role == Role.Guard || l.hat is not (Hat.None or Hat.Visor);
            if (l.style != Hair.Bald) HairShell(k, l, c, r, cap);
            if (l.mustache) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .034f, .143f, .19f), Quaternion.Euler(0, e * 14, e * -14)); k.Ellipsoid(Vector3.zero, V(.04f, .016f, .016f), l.style == Hair.Bald ? Pal.Hair2 : l.hair, 12, 8); k.Pop(); }
            if (l.hat == Hat.Top) k.Lathe(new[] { P(.2f, .285f), P(.29f, .29f), P(.295f, .305f), P(.205f, .318f), P(.19f, .335f), P(.192f, .385f), P(.185f, .4f), P(.2f, .58f), P(.19f, .592f), P(0, .594f) }, 28, (i, _) => i is 4 or 5 ? Pal.RedDark : Pal.Black, 1, .96f, 40);
            if (l.hat == Hat.Cap)
            {
                Pal h = l.role == Role.Dealer ? Pal.Charcoal : l.top == Pal.Charcoal ? Pal.WoodDark : l.top == Pal.WoodMid ? Pal.DarkGray : Pal.Charcoal; k.Push(V(0, .3f, .004f), Quaternion.Euler(7, 0, 0)); k.Lathe(new[] { P(.204f, -.022f), P(.214f, .0f), P(.236f, .034f), P(.226f, .068f), P(.15f, .098f), P(0, .108f) }, 26, h, 1, 1.02f, 60); k.Pop();
                k.Push(V(0, .292f, .19f), Quaternion.Euler(16, 0, 0)); k.Slab(MeshKit.RoundRect(.27f, .15f, .07f, 6), -.009f, .009f, h, .006f); k.Pop(); k.Ellipsoid(V(0, .408f, -.008f), V(.018f, .01f, .018f), h, 8, 6);
            }
            NewHat(k, l);
            if (l.Has(Gear.Earpiece)) Earpiece(k, l);
            if (l.beard) k.Ellipsoid(c, r, (_, _) => l.hair, (y, p) => { float t = Smooth(-20, -30, p + 14 * Cos(y * 1.6f * Deg2Rad)) * Smooth(108, 92, Abs(y)); return Lerp(.86f, 1.045f, t) + t * Widen(shape, y, p); }, 28, 20);
            if (l.role == Role.Guard) { k.Lathe(new[] { P(.2f, .27f), P(.212f, .29f), P(.21f, .335f), P(.25f, .39f), P(.235f, .425f), P(.12f, .445f), P(0, .45f) }, 24, (i, _) => i < 2 ? Pal.Black : Pal.Navy, 1, .97f, 40); k.Push(V(0, .285f, .19f), Quaternion.Euler(14, 0, 0)); k.Slab(MeshKit.RoundRect(.25f, .16f, .075f, 5), -.008f, .008f, Pal.Black, .005f); k.Pop(); k.Ellipsoid(V(0, .365f, .222f), V(.024f, .028f, .01f), Pal.Gold, 10, 8); }
            if (l.glasses || (l.role == Role.Guard && l.hair == Pal.Hair6)) { for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .076f, .198f, .186f), Quaternion.Euler(0, e * 14, 0)); k.Box(Vector3.zero, V(.09f, .056f, .016f), Pal.Black, .008f); k.Pop(); k.Rod(V(e * .118f, .205f, .172f), V(e * .206f, .2f, .02f), .006f, Pal.Black, 5); } k.Rod(V(-.03f, .205f, .196f), V(.03f, .205f, .196f), .006f, Pal.Black, 5); }
        }

        /// Göz, kaş, yanak ve ağzı duyguya göre çizer.
        static void FaceParts(MeshKit k, Look l, Vector3 c, Vector3 r, Pal brow, MoodFace face, FaceShape shape)
        {
            // göz aralığı değişince göz yüzün eğrisini izler; duygulu yüzde kaş eğiminin yarısı kalır ki duygu okunsun
            float gap = shape.gap, back = -gap * .4f, tilt = face == MoodFace.Neutral ? shape.brow : shape.brow * .5f;
            float browY = face switch { MoodFace.Happy => .268f, MoodFace.Sad => .256f, MoodFace.Angry => .236f, _ => .25f };
            float browRoll = face switch { MoodFace.Happy => -14f, MoodFace.Sad => 18f, MoodFace.Angry => -25f, _ => -7f };
            float eyeH = face switch { MoodFace.Happy => .02f, MoodFace.Angry => .019f, _ => .027f };
            float eyeY = face == MoodFace.Happy ? .202f : face == MoodFace.Sad ? .193f : .197f;
            for (int e = -1; e <= 1; e += 2)
            {
                // Göz akı, koyu iris ve üst göz kapağı
                k.Ellipsoid(V(e * (.071f + gap), eyeY, .171f + back), V(.027f, eyeH, .012f), Pal.White, 12, 8);
                k.Ellipsoid(V(e * (.069f + gap), eyeY + (face == MoodFace.Sad ? -.003f : 0f), .18f + back), V(.016f, eyeH * .82f, .009f), Pal.Eye, 12, 8);
                k.Ellipsoid(V(e * (.064f + gap), eyeY + .008f, .187f + back), V(.0055f, .0065f, .004f), Pal.White, 8, 6);
                // İfadeye göre üst göz kapağı eğimi
                float lidRoll = face switch { MoodFace.Happy => -10f, MoodFace.Sad => 15f, MoodFace.Angry => -22f, _ => -4f };
                k.Push(V(e * (.071f + gap), eyeY + eyeH * .82f, .177f + back), Quaternion.Euler(-8, e * 18, e * lidRoll));
                k.Box(Vector3.zero, V(.056f, .009f, .012f), l.skin, .004f);
                k.Pop();
                // Kaş
                k.Push(V(e * (.076f + gap), browY, .177f + back), Quaternion.Euler(-12, e * 22, e * (browRoll + tilt)));
                k.Box(Vector3.zero, V(.068f, .021f, .018f), brow, .008f);
                k.Pop();
                // Yanak
                k.Ellipsoid(V(e * .115f, face == MoodFace.Happy ? .156f : .146f, .148f), V(.026f, .016f, .008f), Pal.Blush, 10, 6);
            }
            Mouth(k, c, r, face, shape.mouth);
        }

        /// Yüzün yüzeyine oturan ağız: ifadeye göre gülümseme, sevinç, somurtma veya öfke.
        static void Mouth(MeshKit k, Vector3 c, Vector3 r, MoodFace face, float wide)
        {
            var path = new Vector3[7];
            float halfW = face switch { MoodFace.Happy => .046f, MoodFace.Angry => .042f, MoodFace.Sad => .038f, _ => .034f } * wide;
            float baseY = face switch { MoodFace.Happy => .116f, MoodFace.Sad => .112f, MoodFace.Angry => .114f, _ => .109f };
            float curve = face switch { MoodFace.Happy => .02f, MoodFace.Sad => -.016f, MoodFace.Angry => -.007f, _ => .011f };
            float thick = face switch { MoodFace.Happy => .0085f, MoodFace.Angry => .0085f, _ => .0065f };
            for (int i = 0; i < 7; i++)
            {
                float u = (i - 3) / 3f, x = u * halfW, y = baseY + curve * u * u, a = x / r.x, b = (y - c.y) / r.y;
                path[i] = V(x, y, r.z * Sqrt(Max(.01f, 1 - a * a - b * b)) + .002f);
            }
            k.Tube(path, thick, Pal.RedDark, 8);
            if (face == MoodFace.Happy)
            {
                // Sevinçli açık gülüşte üst diş parıltısı
                var teeth = new Vector3[5];
                for (int i = 0; i < 5; i++)
                {
                    float u = (i - 2) / 2f, x = u * .03f * wide, y = .124f + .006f * u * u, a = x / r.x, b = (y - c.y) / r.y;
                    teeth[i] = V(x, y, r.z * Sqrt(Max(.01f, 1 - a * a - b * b)) + .003f);
                }
                k.Tube(teeth, .0045f, Pal.White, 6);
            }
            else if (face == MoodFace.Angry)
            {
                // Öfkede sıkılı diş çizgisi
                k.Push(V(0, .112f, .178f), Quaternion.Euler(14, 0, 0));
                k.Box(Vector3.zero, V(.042f * wide, .007f, .008f), Pal.White, .002f);
                k.Pop();
            }
        }

        /// Yeni şapkalar. Saç en çok 1,09 kat şiştiği için kubbeler başı bu payla örter.
        static void NewHat(MeshKit k, Look l)
        {
            switch (l.hat)
            {
                case Hat.Hard:
                    k.Lathe(new[] { P(.215f, .296f), P(.268f, .29f), P(.27f, .304f), P(.232f, .314f), P(.224f, .35f), P(.198f, .405f), P(.135f, .448f), P(0, .464f) }, 28, Pal.Yellow, 1, .98f, 50);
                    k.Ellipsoid(V(0, .405f, -.005f), V(.052f, .059f, .2f), Pal.Yellow, 14, 10);
                    k.Push(V(0, .296f, .22f), Quaternion.Euler(10, 0, 0)); k.Slab(MeshKit.RoundRect(.24f, .12f, .055f, 5), -.007f, .007f, Pal.Yellow, .005f); k.Pop();
                    break;
                case Hat.Pillbox:
                    k.Push(V(0, .3f, -.004f), Quaternion.Euler(-4, 0, 0));
                    k.Lathe(new[] { P(.2f, -.008f), P(.222f, 0), P(.224f, .038f), P(.217f, .04f), P(.214f, .15f), P(.198f, .165f), P(0, .17f) }, 28, (i, _) => i is 1 or 2 ? Pal.Gold : l.top, 1, .97f, 40);
                    k.Ellipsoid(V(0, .172f, 0), V(.035f, .016f, .035f), Pal.Gold, 10, 8);
                    k.Pop();
                    break;
                case Hat.Visor:
                    k.Lathe(new[] { P(.196f, .29f), P(.216f, .294f), P(.216f, .33f), P(.196f, .334f) }, 30, Pal.GreenDark, 1, .97f, 40);
                    k.Push(V(0, .318f, .232f), Quaternion.identity); k.Slab(MeshKit.RoundRect(.3f, .14f, .066f, 6), -.007f, .007f, Pal.GreenDark, .005f); k.Pop();
                    break;
                case Hat.Fedora:
                    Pal felt = l.guest == GuestType.Whale ? Pal.White : Pal.WoodMid;
                    k.Push(V(0, .308f, 0), Quaternion.Euler(-5, 0, 0));
                    k.Lathe(new[] { P(.2f, -.012f), P(.318f, -.016f), P(.326f, .006f), P(.3f, .006f), P(.222f, .002f), P(.22f, .05f), P(.214f, .052f), P(.19f, .135f), P(.14f, .158f), P(.07f, .145f), P(0, .138f) }, 30, (i, _) => i is 4 ? Pal.Black : felt, 1, .98f, 40);
                    k.Pop();
                    break;
                case Hat.Beanie:
                    k.Lathe(new[] { P(.212f, .284f), P(.23f, .29f), P(.232f, .336f), P(.218f, .342f), P(.205f, .39f), P(.16f, .44f), P(.085f, .47f), P(0, .478f) }, 28, l.top, 1, .97f, 50);
                    break;
            }
        }

        /// Kışın sokakta giyilen bere ve atkı (#918). Yerleri başın ve gövdenin eklemine göredir.
        public static void WinterHat(MeshKit k, Pal knit, Pal pom)
        {
            k.Lathe(new[] { P(.226f, .262f), P(.25f, .268f), P(.252f, .322f), P(.234f, .33f), P(.216f, .392f), P(.168f, .446f), P(.088f, .476f), P(0, .484f) }, 24, knit, 1, .97f, 50);
            k.Ellipsoid(V(0, .505f, 0), Vector3.one * .058f, pom, 12, 9);
        }
        public static void Scarf(MeshKit k, Pal knit)
        {
            k.Lathe(new[] { P(.1f, .335f), P(.148f, .345f), P(.158f, .385f), P(.142f, .425f), P(.1f, .43f) }, 20, knit, 1, .92f, 50);
            k.Box(V(.055f, .25f, .128f), V(.075f, .2f, .035f), knit, .012f);
        }

        /// Sağ kulaktaki kulaklık ve yakaya inen kablo; saç kulağı örtüyorsa dışına taşar.
        /// Hazır çizilmiş kişinin kulağındaki alıcı: sivil polisin tek ipucu. Yeri başın eklemine göredir.
        public static void FigureEarpiece(MeshKit k)
        {
            k.Ellipsoid(V(.128f, .1f, .02f), V(.016f, .017f, .017f), Pal.Black, 10, 8);
            k.Tube(new[] { V(.132f, .09f, .012f), V(.128f, .06f, -.02f), V(.11f, .025f, -.045f), V(.085f, -.01f, -.055f) }, .0055f, Pal.Black, 6);
        }
        static void Earpiece(MeshKit k, Look l)
        {
            float x = l.style switch { Hair.Afro => .244f, Hair.Curly => .238f, Hair.Bob or Hair.Long => .236f, _ => .224f };
            k.Ellipsoid(V(x, .183f, .008f), V(.012f, .02f, .018f), Pal.Black, 10, 8);
            k.Tube(new[] { V(x - .002f, .168f, 0), V(x - .022f, .095f, -.045f), V(.14f, .035f, -.075f), V(.075f, -.01f, -.085f) }, .005f, Pal.Black, 6);
        }

        static void HairShell(MeshKit k, Look l, Vector3 c, Vector3 r, bool cap)
        {
            float vol = l.style switch { Hair.Afro => 1.14f, Hair.Curly => 1.115f, Hair.Bob or Hair.Long => 1.12f, _ => 1.085f }; if (cap) vol = 1.05f;
            float back = l.style switch { Hair.Bob or Hair.Long => -72, Hair.Afro => -35, Hair.Curly => -45, Hair.Bun or Hair.Pony => -38, _ => -34 };
            float Line(float yaw) { float a = Abs(yaw); float front = l.style switch { Hair.Side => 30 + yaw * .32f * (a < 60 ? 1 : 60 / a), Hair.Bob => 20, Hair.Long => 40 - 16 * Smooth(0, 45, a), Hair.Bun or Hair.Pony => 38, Hair.Curly => 24 + 5 * Sin(yaw * .16f), Hair.Afro => 26, _ => 33 + 4 * Sin(yaw * .12f + 1) }; return Lerp(front, back, Smooth(l.style is Hair.Bob or Hair.Long ? 42 : 62, l.style is Hair.Bob or Hair.Long ? 66 : 100, a)); }
            bool under = l.hat == Hat.Cap && l.build != Build.None; // kalabalığın kasketi (#648): saç kenardan görünür, kubbenin altında başın içinde kalır
            k.Ellipsoid(c + V(0, .004f, -.006f), r, (_, _) => l.hair, (y, p) => { float t = Smooth(-7, 7, p - Line(y)) * (under ? Smooth(58, 36, p) : 1), v = vol; if (l.style is Hair.Curly or Hair.Afro) v += .016f * Sin(y * .21f) * Sin(p * .26f); if (l.style == Hair.Side) v += .04f * Smooth(10, 80, p); return Lerp(.86f, v, t); }, 36, 26);
            if (l.build == Build.None)
            {
                if (l.style == Hair.Bun && (l.hat < Hat.Hard || l.hat == Hat.Visor)) k.Ellipsoid(V(0, .4f, -.06f), Vector3.one * .08f, l.hair, 14, 10);
                if (l.style == Hair.Pony) { k.Ellipsoid(V(0, .27f, -.215f), V(.04f, .04f, .035f), Pal.Red, 10, 8); k.Push(V(0, .16f, -.255f), Quaternion.Euler(14, 0, 0)); k.Ellipsoid(Vector3.zero, V(.055f, .125f, .05f), l.hair, 14, 10); k.Pop(); }
                if (l.style == Hair.Long) k.Ellipsoid(V(0, .03f, -.1f), V(.185f, .2f, .09f), l.hair, 18, 12);
                return;
            }
            // Kalabalık saç stilleri: her stilin dış silueti belirgin biçimde ayrılır
            switch (l.style)
            {
                case Hair.Short when !cap:
                    // Ön perçem kabarıklığı
                    k.Push(V(0, .352f, .112f), Quaternion.Euler(18, 0, 0));
                    k.Ellipsoid(Vector3.zero, V(.115f, .042f, .062f), l.hair, 14, 10);
                    k.Pop();
                    break;
                case Hair.Side when !cap:
                    // Yana taranmış belirgin dalga (pompadour) + şakak tutamı
                    k.Push(V(.042f, .382f, .085f), Quaternion.Euler(14, -12, -16));
                    k.Ellipsoid(Vector3.zero, V(.135f, .068f, .105f), l.hair, 16, 10);
                    k.Pop();
                    k.Push(V(-.118f, .312f, .115f), Quaternion.Euler(12, 24, 18));
                    k.Ellipsoid(Vector3.zero, V(.055f, .032f, .055f), l.hair, 10, 8);
                    k.Pop();
                    break;
                case Hair.Bob:
                    // Yüzü çerçeveleyen çene hizası küt yan tutamlar + alın kâkülü
                    for (int e = -1; e <= 1; e += 2)
                    {
                        k.Push(V(e * .198f, .148f, .012f), Quaternion.Euler(0, 0, e * 9));
                        k.Ellipsoid(Vector3.zero, V(.068f, .145f, .115f), l.hair, 14, 10);
                        k.Pop();
                    }
                    if (!cap) k.Box(V(0, .308f, .158f), V(.19f, .048f, .055f), l.hair, .02f);
                    break;
                case Hair.Long:
                    // Omuzlara inen katmanlı uzun saç ve yüz çerçeveleyen yan dalgalar
                    k.Ellipsoid(V(0, -.01f, -.115f), V(.195f, .215f, .095f), l.hair, 18, 12);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        k.Push(V(e * .168f, .06f, .005f), Quaternion.Euler(6, 0, e * 7));
                        k.Ellipsoid(Vector3.zero, V(.062f, .185f, .085f), l.hair, 14, 10);
                        k.Pop();
                    }
                    break;
                case Hair.Bun when !under && (l.hat < Hat.Hard || l.hat == Hat.Visor):
                    // Yüksek topuz + dekoratif toka halkası
                    k.Ellipsoid(V(0, .435f, -.055f), V(.095f, .088f, .092f), l.hair, 16, 12);
                    k.Cylinder(V(0, .372f, -.052f), .078f, .022f, l.accent == l.hair ? Pal.Gold : l.accent, 14, .006f);
                    break;
                case Hair.Pony:
                    // Renkli toka + kavisle sarkan çok parçalı at kuyruğu
                    k.Ellipsoid(V(0, .275f, -.215f), V(.044f, .044f, .038f), Pal.Red, 10, 8);
                    k.Tube(new[] { V(0, .27f, -.22f), V(0, .22f, -.29f), V(0, .11f, -.31f), V(0, -.02f, -.275f) }, .052f, l.hair, 10);
                    k.Ellipsoid(V(0, -.035f, -.27f), V(.042f, .058f, .042f), l.hair, 10, 8);
                    break;
                case Hair.Afro when !cap:
                    // Omuz genişliğini aşmayan, yoğun ve dengeli afro tacı
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * PI / 4f;
                        k.Ellipsoid(V(Sin(a) * .158f, .295f + Cos(a * 2f) * .014f, Cos(a) * .135f - .015f), V(.078f, .076f, .076f), l.hair, 12, 8);
                    }
                    k.Ellipsoid(V(0, .372f, -.01f), V(.155f, .078f, .145f), l.hair, 14, 10);
                    break;
                case Hair.Curly when !cap:
                    // Tepe ve şakaklarda dengeli bukle kümeleri
                    for (int i = -2; i <= 2; i++)
                        k.Ellipsoid(V(i * .068f, .362f - Abs(i) * .018f, .048f - Abs(i) * .028f), V(.05f, .046f, .05f), l.hair, 10, 8);
                    for (int e = -1; e <= 1; e += 2)
                        k.Ellipsoid(V(e * .182f, .245f, -.018f), V(.048f, .056f, .056f), l.hair, 10, 8);
                    break;
            }
        }

        public static void Torso(MeshKit k, Look l)
        {
            bool uniform = l.role is Role.Dealer or Role.Bartender or Role.Cashier, vest = uniform || l.Has(Gear.Vest);
            Pal Col(int i, float a)
            {
                if (a > PI) a -= 2 * PI; a = Abs(a); if (i == 0) return l.bottom; if (i >= 6) return l.role == Role.Singer ? l.skin : vest || l.jacket ? l.accent : l.top;
                if (vest) return i >= 3 && a < .16f + (i - 3) * .16f || i >= 5 ? l.accent : l.top; if (l.jacket) return a < .2f + i * .05f ? l.accent : l.top; if (l.role == Role.Guard && i == 1) return Pal.Black; if (l.role == Role.Singer && i >= 5) return l.skin; return l.top;
            }
            if (l.build == Build.None)
            {
                k.Lathe(new[] { P(.1f, -.05f), P(.142f, -.01f), P(.144f, .035f), P(.135f, .12f), P(.142f, .21f), P(.15f, .29f), P(.12f, .355f), P(.055f, .385f), P(.05f, .42f) }, 28, Col, 1, .76f, 70);
                float f = .112f;
                if (uniform || l.role == Role.Pianist) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .028f, .335f, f - .012f), Quaternion.Euler(0, 0, e * 12)); k.Box(Vector3.zero, V(.05f, .036f, .02f), Pal.Black, .01f); k.Pop(); }
                if (uniform) for (int i = 0; i < 3; i++) k.Ellipsoid(V(0, .05f + i * .05f, .11f - i * .001f), Vector3.one * .007f, Pal.Gold, 6, 5);
                if (l.role == Role.Guard) { k.Ellipsoid(V(.065f, .25f, .103f), V(.02f, .025f, .008f), Pal.Gold, 8, 6); k.Box(V(0, .3f, .1f), V(.03f, .08f, .012f), Pal.Black, .005f); k.Box(V(0, .015f, .112f), V(.04f, .035f, .012f), Pal.Gold, .005f); }
                if (l.jacket && l.role == Role.Guest) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .058f, .29f, .098f), Quaternion.Euler(-12, e * 20, e * 16)); k.Box(Vector3.zero, V(.036f, .12f, .014f), l.top, .006f); k.Pop(); }
                if (l.role == Role.Waiter) { k.Box(V(0, .335f, .1f), V(.05f, .03f, .02f), l.accent, .01f); }
                if (l.skirt)
                {
                    Pal Sk(int i, float a) { if (a > PI) a -= 2 * PI; return l.role == Role.Waiter && Abs(a) < .75f ? Pal.White : l.bottom; }
                    float len = l.role == Role.Singer ? .3f : .19f; k.Lathe(new[] { P(.06f, -len + .02f), P(.2f, -len), P(.205f, -len + .012f), P(.17f, -.06f), P(.147f, .03f), P(.13f, .04f) }, 24, Sk, 1, .82f, 60);
                }
                Extras(k, l);
                return;
            }
            // Kalabalık gövdesi: belirgin omuz rafı, ince bel ve boyun geçişi (dış sınırlar Build.None ile aynı kalır)
            bool openCollar = l.guest == GuestType.Tourist || (!l.jacket && !l.sleeves && !l.skirt && !vest);
            Pal CrowdCol(int i, float a)
            {
                if (a > PI) a -= 2 * PI; a = Abs(a);
                if (i == 0) return l.bottom;
                if (i >= 7) return l.skin; // belirgin boyun kökü
                if (i == 6) return openCollar || (l.skirt && !l.jacket) ? l.skin : vest || l.jacket ? l.accent : l.top;
                if (vest) return (i >= 3 && a < .16f + (i - 3) * .16f) || i >= 5 ? l.accent : l.top;
                if (l.jacket) return a < .19f + i * .045f ? l.accent : l.top;
                if (openCollar && i >= 5 && a < .42f) return l.skin;
                if (l.skirt && !l.jacket && i == 5 && a < .55f) return l.skin;
                return l.top;
            }
            var profile = l.skirt
                ? new[] { P(.1f, -.05f), P(.134f, -.01f), P(.128f, .04f), P(.106f, .135f), P(.136f, .24f), P(.15f, .31f), P(.142f, .348f), P(.058f, .374f), P(.05f, .42f) }
                : new[] { P(.1f, -.05f), P(.132f, -.01f), P(.128f, .045f), P(.114f, .135f), P(.138f, .245f), P(.15f, .312f), P(.147f, .348f), P(.062f, .374f), P(.05f, .42f) };
            k.Lathe(profile, 28, CrowdCol, 1, .76f, 70);

            // Beş ayrı yaka biçimi (dış kutu sınırlarını bozmadan gövdeye oturur)
            if (l.jacket)
            {
                // Çentikli ceket klapası, boyun arkası yaka, göğüs mendili ve düğmeler
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Push(V(e * .058f, .29f, .098f), Quaternion.Euler(-12, e * 20, e * 16));
                    k.Box(Vector3.zero, V(.036f, .12f, .014f), l.top, .006f);
                    k.Pop();
                    k.Push(V(e * .068f, .338f, .078f), Quaternion.Euler(-24, e * 32, e * 22));
                    k.Box(Vector3.zero, V(.034f, .052f, .014f), l.top, .005f);
                    k.Pop();
                    k.Push(V(e * .034f, .354f, .074f), Quaternion.Euler(-14, e * 18, e * -26));
                    k.Box(Vector3.zero, V(.032f, .036f, .012f), l.accent, .004f);
                    k.Pop();
                }
                k.Box(V(.078f, .248f, .094f), V(.034f, .016f, .008f), l.accent, .003f); // göğüs mendili
                for (int i = 0; i < 2; i++) k.Ellipsoid(V(0, .105f + i * .065f, .092f), Vector3.one * .009f, Pal.GoldDark, 6, 5);
            }
            else if (vest)
            {
                // Yelek üstüne açılı gömlek yakası ve yelek düğmeleri
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Push(V(e * .042f, .352f, .076f), Quaternion.Euler(-22, e * 24, e * -30));
                    k.Box(Vector3.zero, V(.044f, .032f, .014f), l.accent, .005f);
                    k.Pop();
                    k.Push(V(e * .044f, .265f, .095f), Quaternion.Euler(-10, e * 18, e * 18));
                    k.Box(Vector3.zero, V(.016f, .11f, .01f), l.top, .004f);
                    k.Pop();
                }
                for (int i = 0; i < 3; i++) k.Ellipsoid(V(0, .06f + i * .05f, .096f), Vector3.one * .008f, Pal.Gold, 6, 5);
            }
            else if (openCollar)
            {
                // Turist / yazlık açık yaka (camp collar)
                for (int e = -1; e <= 1; e += 2)
                {
                    k.Push(V(e * .062f, .342f, .076f), Quaternion.Euler(-34, e * 28, e * -38));
                    k.Box(Vector3.zero, V(.056f, .038f, .014f), l.top, .005f);
                    k.Pop();
                }
                k.Box(V(0, .21f, .098f), V(.018f, .16f, .008f), l.accent, .003f);
            }
            else if (l.skirt)
            {
                // Elbise kayık/V yaka biyesi ve ince bel kuşağı
                k.Tube(new[] { V(-.078f, .338f, .066f), V(-.038f, .312f, .094f), V(0, .298f, .101f), V(.038f, .312f, .094f), V(.078f, .338f, .066f) }, .01f, l.accent, 6);
                k.Lathe(new[] { P(.108f, .118f), P(.116f, .125f), P(.116f, .148f), P(.108f, .154f) }, 24, l.accent, 1, .78f, 40);
            }
            else
            {
                // Günlük polo / bisiklet yaka halkası ve kısa ön pat
                k.Lathe(new[] { P(.065f, .354f), P(.076f, .362f), P(.074f, .38f), P(.062f, .384f) }, 22, l.accent, 1, .86f, 40);
                k.Box(V(0, .295f, .098f), V(.022f, .085f, .008f), l.accent, .003f);
                for (int i = 0; i < 2; i++) k.Ellipsoid(V(0, .275f + i * .036f, .103f), Vector3.one * .006f, l.top, 6, 5);
            }

            if (l.skirt)
            {
                Pal Sk(int i, float a) { if (a > PI) a -= 2 * PI; return l.role == Role.Waiter && Abs(a) < .75f ? Pal.White : l.bottom; }
                float len = l.role == Role.Singer ? .3f : .19f;
                k.Lathe(new[] { P(.06f, -len + .02f), P(.2f, -len), P(.205f, -len + .012f), P(.17f, -.06f), P(.142f, .03f), P(.122f, .04f) }, 24, Sk, 1, .82f, 60);
            }
            Extras(k, l);
        }

        /// Gövdenin ön yüzeyi (x, y) noktasında ne kadar ileride.
        static float Front(float x, float y)
        {
            float r = y < .12f ? .142f : y < .29f ? Lerp(.135f, .15f, (y - .12f) / .17f) : Lerp(.15f, .12f, (y - .29f) / .065f);
            return .76f * Sqrt(Max(0, r * r - x * x));
        }

        /// Gövdenin önüne sarılan ince kumaş: ±half derece, y0..y1 arası.
        static void Wrap(MeshKit k, float r, float half, float y0, float y1)
        {
            const int n = 10; var o = new Vector2[2 * (n + 1)];
            for (int i = 0; i <= n; i++)
            {
                float a = Lerp(-half, half, i / (float)n) * Deg2Rad;
                o[i] = new Vector2(Sin(a) * r, Cos(a) * r * .8f);
                o[2 * n + 1 - i] = new Vector2(Sin(a) * (r - .016f), Cos(a) * (r - .016f) * .8f);
            }
            k.Loft(o, new[] { new Vector2(0, y0), new Vector2(0, y1) }, Pal.White, true, true);
        }

        /// Gear işaretlerinin gövdedeki parçaları.
        static void Extras(MeshKit k, Look l)
        {
            if (l.Has(Gear.Apron))
            {
                Wrap(k, .155f, 50, -.075f, .09f); // etek: beli sarar
                Wrap(k, .153f, 27, .09f, .235f);   // göğüs parçası
                k.Lathe(new[] { P(.136f, .078f), P(.145f, .083f), P(.144f, .098f), P(.135f, .103f) }, 28, Pal.White, 1, .77f, 40);
                for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .06f, .228f, .117f), V(e * .058f, .31f, .112f), V(e * .055f, .375f, .07f) }, .008f, Pal.White, 6);
            }
            if (l.Has(Gear.ToolBelt))
            {
                k.Lathe(new[] { P(.146f, .0f), P(.158f, .008f), P(.158f, .058f), P(.142f, .066f) }, 28, Pal.Leather, 1, .8f, 40);
                k.Box(V(0, .033f, .128f), V(.05f, .045f, .016f), Pal.Steel, .005f);
                for (int e = -1; e <= 1; e += 2) k.Box(V(e * .1f, -.008f, .115f), V(.075f, .09f, .05f), Pal.LeatherDark, .012f);
                k.Rod(V(.085f, .02f, .12f), V(.075f, .095f, .135f), .011f, Pal.Red, 8); k.Rod(V(.115f, .02f, .115f), V(.12f, .09f, .12f), .008f, Pal.Steel, 8);
                k.Rod(V(-.1f, .02f, .12f), V(-.105f, .085f, .128f), .01f, Pal.Yellow, 8);
            }
            if (l.Has(Gear.Camera))
            {
                k.Box(V(0, .15f, .142f), V(.14f, .095f, .06f), Pal.Black, .012f);
                k.Box(V(-.035f, .202f, .14f), V(.045f, .022f, .04f), Pal.Steel, .006f);
                k.Push(V(.012f, .147f, .168f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .037f, .032f, Pal.Steel, 16, .006f); k.Cylinder(V(0, .03f, 0), .024f, .006f, Pal.Black, 14, .002f); k.Pop();
                for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .065f, .19f, .14f), V(e * .08f, .3f, .118f), V(e * .07f, .375f, .07f) }, .008f, Pal.Leather, 6);
            }
            if (l.Has(Gear.Chain))
            {
                var path = new Vector3[9];
                for (int i = 0; i < 9; i++) { float u = (i - 4) / 4f, x = u * .085f, y = Lerp(.215f, .37f, u * u); path[i] = V(x, y, Front(x, y) + .014f); }
                k.Tube(path, .012f, Pal.Gold, 8);
                k.Ellipsoid(V(0, .2f, Front(0, .2f) + .016f), V(.03f, .034f, .012f), Pal.Gold, 12, 8);
            }
            if (l.Has(Gear.Tie))
            {
                // saray patronu (düğmeli) ve müdür altın, diğerleri kırmızı
                Pal tie = l.role == Role.Manager || l.Has(Gear.Buttons) ? Pal.Gold : Pal.Red;
                k.Box(V(0, .338f, .108f), V(.048f, .032f, .024f), tie, .008f);
                k.Box(V(0, .235f, .117f), V(.044f, .18f, .012f), tie, .004f);
                k.Push(V(0, .145f, .117f), Quaternion.Euler(0, 0, 45)); k.Box(Vector3.zero, V(.031f, .031f, .012f), tie, .002f); k.Pop();
            }
            if (l.Has(Gear.Buttons))
                for (int e = -1; e <= 1; e += 2)
                    for (int i = 0; i < 4; i++) { float x = e * .056f, y = .065f + i * .068f; k.Ellipsoid(V(x, y, Front(x, y) + .003f), V(.017f, .017f, .011f), Pal.Gold, 8, 6); }
            if (l.Has(Gear.Badge | Gear.PressCard))
            {
                bool press = l.Has(Gear.PressCard);
                k.Push(V(-.078f, .258f, Front(-.078f, .258f) + .012f), Quaternion.Euler(0, -24, 0));
                k.Box(Vector3.zero, press ? V(.078f, .058f, .01f) : V(.062f, .046f, .01f), Pal.White, .003f);
                k.Box(V(0, .014f, .006f), press ? V(.064f, .016f, .003f) : V(.048f, .01f, .003f), press ? Pal.Red : Pal.Navy, .001f);
                k.Box(V(0, -.008f, .006f), V(.04f, .007f, .003f), Pal.DarkGray, .001f);
                k.Pop();
            }
            if (l.Has(Gear.Keys))
            {
                var c = V(.085f, .025f, .108f); var ring = new Vector3[13];
                for (int i = 0; i < 13; i++) { float a = i * PI / 6; ring[i] = c + V(Sin(a) * .032f, Cos(a) * .032f, 0); }
                k.Tube(ring, .008f, Pal.Gold, 6, false);
                for (int i = -1; i <= 1; i++)
                {
                    var end = c + V(i * .032f, -.095f, .004f); k.Rod(c + V(i * .008f, -.03f, .002f), end, .008f, Pal.Gold, 6);
                    k.Box(end + V(.01f, .008f, 0), V(.022f, .012f, .01f), Pal.Gold, .002f);
                }
            }
        }

        /// Hilecinin sol kolundan çıkan kart.
        public static void SleeveCard(MeshKit k)
        {
            k.Push(V(.006f, -.112f, .047f), Quaternion.Euler(-6, 0, 14));
            k.Box(Vector3.zero, V(.048f, .07f, .007f), Pal.White, .002f);
            k.Push(V(0, -.008f, .005f), Quaternion.Euler(0, 0, 45)); k.Box(Vector3.zero, V(.018f, .018f, .002f), Pal.Red, .0005f); k.Pop();
            k.Pop();
        }

        /// Süpürge: tutma noktası orijinde, sap yukarı .45, fırçanın altı .4 aşağıda.
        public static void Broom(MeshKit k)
        {
            k.Rod(V(0, -.34f, 0), V(0, .45f, 0), .015f, Pal.WoodLight, 8);
            k.Box(V(0, -.342f, 0), V(.21f, .035f, .07f), Pal.Red, .01f);
            k.Box(V(0, -.38f, 0), V(.23f, .042f, .085f), Pal.Yellow, .012f);
            for (int i = -4; i <= 4; i++) k.Box(V(i * .026f, -.38f, .044f), V(.006f, .036f, .002f), Pal.GoldDark, .0005f);
        }

        /// İngiliz anahtarı: tutma noktası orijinde, ağzı ileride (+z).
        public static void Wrench(MeshKit k)
        {
            k.Push(Vector3.zero, 0, 1.25f);
            k.Box(V(0, 0, .045f), V(.028f, .018f, .17f), Pal.Steel, .006f);
            k.Box(V(0, 0, -.005f), V(.034f, .024f, .07f), Pal.Red, .008f);
            var jaw = new Vector3[10];
            for (int i = 0; i < 10; i++) { float a = (35 + i * 290f / 9) * Deg2Rad; jaw[i] = V(Sin(a) * .037f, 0, .162f + Cos(a) * .037f); }
            k.Tube(jaw, .015f, Pal.Steel, 8);
            k.Pop();
        }

        /// Muhasebecinin açık defteri: tutma noktası orijinde (alt kapak).
        public static void Ledger(MeshKit k)
        {
            k.Push(Vector3.zero, Quaternion.Euler(12, 0, 0)); // sayfalar yukarıdan bakan kameraya dönük
            k.Box(V(0, .008f, 0), V(.27f, .018f, .2f), Pal.RedDark, .005f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * .063f, .021f, 0), V(.118f, .012f, .182f), Pal.White, .003f);
                for (int i = 0; i < 4; i++) k.Box(V(e * .063f, .028f, .057f - i * .038f), V(.086f, .002f, .01f), Pal.DarkGray, .0005f);
            }
            k.Pop();
        }

        public static void UpperArm(MeshKit k, Look l) { bool vest = l.role is Role.Dealer or Role.Bartender or Role.Cashier || l.Has(Gear.Vest); Pal c = l.role == Role.Singer ? l.skin : vest ? l.accent : l.top; k.Lathe(new[] { P(0, -.17f), P(.034f, -.165f), P(.044f, -.12f), P(.05f, -.03f), P(.042f, .025f), P(0, .045f) }, 14, c, 1, 1, 90); }
        public static void Forearm(MeshKit k, Look l)
        {
            bool vest = l.role is Role.Dealer or Role.Bartender or Role.Cashier || l.Has(Gear.Vest);
            Pal c = !l.sleeves || l.role == Role.Singer ? l.skin : vest ? l.accent : l.top;
            k.Lathe(new[] { P(0, -.14f), P(.036f, -.135f), P(.04f, -.06f), P(.042f, 0), P(.03f, .03f), P(0, .035f) }, 14, c, 1, 1, 90);
            if (l.build == Build.None) { k.Ellipsoid(V(0, -.16f, .004f), V(.037f, .042f, .036f), l.skin, 12, 10); return; }
            // Uzun kolluda bilek manşeti
            if (l.sleeves && l.role != Role.Singer) k.Cylinder(V(0, -.138f, 0), .04f, .022f, l.jacket ? l.accent : c, 14, .004f);
            // Yassı avuç içi, açılı başparmak ve üç belirgin bükük parmak (eldiven yerine el)
            k.Ellipsoid(V(0, -.162f, .002f), V(.046f, .035f, .03f), l.skin, 14, 10);
            k.Push(V(.01f, -.16f, .044f), Quaternion.Euler(-24, 10, 0));
            k.Ellipsoid(Vector3.zero, V(.015f, .027f, .016f), l.skin, 10, 8);
            k.Pop();
            for (int i = -1; i <= 1; i++)
            {
                float len = i == 0 ? .032f : .028f;
                k.Push(V(i * .025f, -.19f, .008f), Quaternion.Euler(14, 0, 0));
                k.Ellipsoid(Vector3.zero, V(.013f, len, .013f), l.skin, 8, 6);
                k.Pop();
            }
        }
        public static void Thigh(MeshKit k, Look l) => k.Lathe(new[] { P(0, -.205f), P(.046f, -.2f), P(.054f, -.1f), P(.062f, 0), P(.045f, .04f), P(0, .05f) }, 14, l.skirt && l.role != Role.Waiter ? l.skin : l.bottom, 1, 1, 90);
        public static void Shin(MeshKit k, Look l)
        {
            k.Lathe(new[] { P(0, -.17f), P(.042f, -.165f), P(.046f, -.08f), P(.048f, 0), P(.03f, .03f), P(0, .035f) }, 14, l.skirt ? l.skin : l.bottom, 1, 1, 90);
            if (l.build == Build.None)
            {
                k.Push(V(0, -.21f, .022f)); k.Slab(MeshKit.RoundRect(.088f, .15f, .042f, 5), 0, .055f, l.shoe, .014f); k.Pop();
                return;
            }
            // Kalabalık ayakkabısı: ayrı taban/topuk ve üst gövde (dış kutu sınırları Build.None ile aynı)
            k.Push(V(0, -.21f, .022f));
            Pal sole = l.shoe == Pal.Black ? Pal.Charcoal : Pal.WoodDark;
            k.Slab(MeshKit.RoundRect(.088f, .15f, .042f, 5), 0, .018f, sole, .006f);
            k.Slab(MeshKit.RoundRect(.082f, .142f, .038f, 5), .016f, .055f, l.shoe, .014f);
            k.Pop();
        }
        public static void Notebook(MeshKit k) { k.Push(Vector3.zero, Quaternion.Euler(-50, 0, 0)); k.Box(Vector3.zero, V(.15f, .018f, .2f), Pal.RedDark, .005f); k.Box(V(0, .012f, 0), V(.135f, .012f, .185f), Pal.White, .003f); for (int i = 0; i < 4; i++) k.Box(V(-.01f, .019f, .06f - i * .035f), V(.09f, .002f, .008f), Pal.DarkGray, .0005f); k.Pop(); }
        public static void Tray(MeshKit k) { k.Lathe(new[] { P(0, 0), P(.15f, 0), P(.165f, .018f), P(.155f, .018f), P(.145f, .008f), P(0, .008f) }, 22, Pal.Steel); for (int i = 0; i < 3; i++) { float a = i * 2.1f; k.Cylinder(V(Sin(a) * .08f, .008f, Cos(a) * .08f), .024f, .07f, i == 0 ? Pal.Orange : i == 1 ? Pal.Red : Pal.Yellow, 10, .005f); } }
    }
}
