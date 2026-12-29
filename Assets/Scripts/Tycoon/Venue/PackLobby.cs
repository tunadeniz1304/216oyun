using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    // Kumarhanenin lobi süsleri (#982, #1240): yedi eşya. Çeşme gece topladığı parayı sabah kasaya yazar;
    // akvaryum ve kristal perde bölme sayılır. Akvaryumun içinden geçilmez, kristal perde yolu kapatmaz.

    /// Lobi süslerinin etkisi ve sayıları. Sayılar öneri, denge işi (#1010) burayı ayarlar.
    public class Lobby : GameSystem
    {
        public const string Fountain = "fountain", Aquarium = "aquarium", GoldPalm = "goldpalm", CrystalCurtain = "crystalcurtain", Telex = "telex", PitStand = "pitstand", ChangeCart = "changecart";
        /// Rapordaki gelir satırı.
        public const string Income = "Fountain coins";
        /// Her müşterinin çeşmeye para atma şansı ve atılan paranın değeri.
        public const float TossChance = .05f;
        public const int CoinValue = 5;
        /// Görüntüde para atışı bu kadar saniyede bir hatırlatılır.
        const float ShowEvery = 7f, ShowReach = 6f;

        /// Gece hesabı (0) ve masa defteri (1) sonrası, giderlerden (40) önce.
        public override int Order => 3;

        /// Bu gecenin çeşme paraları: kaç para atıldı, kasaya kaç dolar girdi.
        public int CoinsTonight { get; private set; }
        public int CashTonight { get; private set; }

        float showIn;

        public override void NightStart()
        {
            CoinsTonight = 0;
            CashTonight = 0;
            showIn = Random.Range(2f, ShowEvery);
        }

        /// Gece ara sıra çeşmenin yanındaki müşterinin başında para simgesi belirir; para sabah kasaya yazılır.
        public override void Tick(float dt)
        {
            if (G.Skipping || World.I == null || G.Phase != Phase.Night) return;
            if ((showIn -= dt) > 0) return;
            showIn = Random.Range(ShowEvery * .7f, ShowEvery * 1.5f);
            if (!StoryUI.I || G.Find<NightFloor>() is not { } floor) return;
            foreach (var p in World.I.items.Values)
            {
                if (!p || p.data.type != Fountain) continue;
                if (NearGuest(floor, p.transform.position) is { } guest)
                    StoryUI.I.Bubble(guest.transform, 1.62f, Ico.Coin, 2f);
                else
                    StoryUI.I.Bubble(p.transform, p.built.height * p.data.scale + .25f, Ico.Coin, 2f);
                Effects.Show(Spark.Buy, p.transform.position + Vector3.up * (p.built.height * p.data.scale + .1f));
                return;
            }
        }

        /// Çeşmeye en yakın ayakta duran müşteri; yoksa null.
        static Agent NearGuest(NightFloor floor, Vector3 at)
        {
            var sim = Game.I?.Find<NightShift>()?.Sim;
            if (sim == null) return null;
            Agent best = null; float near = ShowReach * ShowReach;
            foreach (var g in sim.Guests)
            {
                if (floor.BodyOf(g) is not { } a || !a || a.wantsOut || a.Using) continue;
                float d = (a.transform.position - at).sqrMagnitude;
                if (d < near) (near, best) = (d, a);
            }
            return best;
        }

        /// Sabah temizlikçi çeşmede biriken paraları toplar: gece bitince kasaya tek satır yazılır.
        public override void NightEnd(NightReport report)
        {
            CoinsTonight = 0; CashTonight = 0;
            if (G.Venue?.hall == null || G.OnBoat) return;
            int guests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
            if (guests <= 0) return;
            var rng = G.Dice("fountain");
            foreach (var d in G.Venue.hall.items)
            {
                if (d.type != Fountain || G.OutOfUse(d) != null) continue;
                for (int i = 0; i < guests; i++) if (rng.NextDouble() < TossChance) CoinsTonight++;
            }
            CashTonight = CoinsTonight * CoinValue;
            if (CashTonight > 0) G.Add(Stat.Cash, CashTonight, Income);
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Place the lobby items", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                foreach (var key in new[] { Fountain, Aquarium, GoldPalm, CrystalCurtain, Telex, PitStand, ChangeCart }) G.Find<ItemShop>().Gift(Catalog.Get(key));
            });
            m.Row("Fountain coins", () => G.Phase == Phase.Report ? $"{CoinsTonight} coins, {Lang.Money(CashTonight)}" : "-");
        }
    }

    /// Mermer çeşme: lobinin ortası. Müşteri arada bir para atar, sabah temizlikçi toplar.
    public class FountainPack : ItemPack
    {
        public override string Key => Lobby.Fountain;
        public override string EnglishName => "Fountain";
        public override int Venue => 3;
        public override string Does => "Guests toss in coins. You get them each morning.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.Fountain };
        public override ItemStat MakeStats() => new() { price = 3500, appeal = 8, comfort = 2 };
    }

    /// Akvaryum: bölme duvarı yerine geçer, iki yandan da görünür; durduğu yeri kapatır.
    public class AquariumPack : ItemPack
    {
        public override string Key => Lobby.Aquarium;
        public override string EnglishName => "Aquarium";
        public override int Venue => 3;
        public override string Does => "Stands as a glass divider and blocks the way through.";
        public override ItemDef MakeCard() => new()
        {
            cat = PackWords.Divider, partition = true,
            b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.Aquarium
        };
        public override ItemStat MakeStats() => new() { price = 1800, appeal = 5, comfort = 1 };
    }

    /// Altın palmiye: girişin iki yanına çift olarak yakışır.
    public class GoldPalmPack : ItemPack
    {
        public override string Key => Lobby.GoldPalm;
        public override string EnglishName => "Gold palm";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.GoldPalm };
        public override ItemStat MakeStats() => new() { price = 1100, appeal = 4 };
    }

    /// Kristal perde: yüksek bahis bölümünü kapatmadan ayırır; yolu kapatmaz.
    public class CrystalCurtainPack : ItemPack
    {
        public override string Key => Lobby.CrystalCurtain;
        public override string EnglishName => "Crystal curtain";
        public override int Venue => 3;
        public override string Does => "Separates high-limit tables without blocking the way.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Divider, partition = true, build = Shapes.CrystalCurtain };
        public override ItemStat MakeStats() => new() { price = 1500, appeal = 5 };
    }

    /// Teleks masası: müdür odasına yakışır, yalnız süs.
    public class TelexDeskPack : ItemPack
    {
        public override string Key => Lobby.Telex;
        public override string EnglishName => "Telex desk";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new()
        {
            cat = PackWords.Decor,
            b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.TelexDesk
        };
        public override ItemStat MakeStats() => new() { price = 350, appeal = 2 };
    }

    /// Pit şefinin kürsüsü (#1240): masaların ortasına yakışır, yalnız süs.
    public class PitStandPack : ItemPack
    {
        public override string Key => Lobby.PitStand;
        public override string EnglishName => "Pit stand";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new()
        {
            cat = PackWords.Decor,
            b = new Swatch(PackWords.Wood, Palette.Woods, 3), build = Shapes.PitStand
        };
        public override ItemStat MakeStats() => new() { price = 600, appeal = 3 };
    }

    /// Bozukluk satan görevlinin arabası (#1240): makinelerin yanına yakışır, yalnız süs.
    public class ChangeCartPack : ItemPack
    {
        public override string Key => Lobby.ChangeCart;
        public override string EnglishName => "Change cart";
        public override int Venue => 3;
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.ChangeCart };
        public override ItemStat MakeStats() => new() { price = 500, appeal = 3 };
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public static void Fountain(Shape s)
        {
            FromFile(s, "fountain");
            s.Light(V(0, 1.05f, 0), Pal.GlowBlue, 3.4f, 1.8f);
            s.Foot(2.06f, 2.06f); s.o.height = 1.64f;
        }

        public static void Aquarium(Shape s)
        {
            FromFile(s, "aquarium");
            var k = s.k;
            // Tam cam duvarı yok (#1208): arkayı soluklaştırmasın diye tankın sınırı ince cam kenarlar
            // ve birkaç parıltı şeridiyle okunur; içindeki su, balıklar ve yosun açıkta kalır.
            const float edge = .905f, side = .912f, zF = -.262f, zB = .262f, y0 = .715f, y1 = 1.455f;
            float mid = (y0 + y1) / 2, tall = y1 - y0;
            foreach (float z in new[] { zF, zB })
            {
                ThinGlass(k, V(0, y1, z), V(1.80f, 0, 0), V(0, .020f, 0));
                ThinGlass(k, V(0, y0, z), V(1.80f, 0, 0), V(0, .018f, 0));
                foreach (float x in new[] { -edge, edge }) ThinGlass(k, V(x, mid, z), V(.012f, 0, 0), V(0, tall, 0));
            }
            foreach (float x in new[] { -side, side })
            {
                ThinGlass(k, V(x, y1, 0), V(0, 0, .50f), V(0, .020f, 0));
                ThinGlass(k, V(x, y0, 0), V(0, 0, .50f), V(0, .018f, 0));
            }
            Glint(k, V(-.74f, 1.30f, zF - .003f), -24, .20f);
            Glint(k, V(-.67f, 1.34f, zF - .003f), -24, .10f);
            Glint(k, V(.74f, 1.30f, zB + .003f), 24, .20f);
            Glint(k, V(.67f, 1.34f, zB + .003f), 24, .10f);
            AddAquariumLife(s);
            s.Light(V(0, 1.1f, 0), Pal.GlowBlue, 2.8f, 1.4f);
            s.Foot(1.9f, .6f); s.o.nav = new List<Rect> { new(-.95f, -.3f, 1.9f, .6f) }; s.o.height = 1.6f; // içinden yürünmez
        }

        /// İki yüzü de görünen ince cam şerit.
        static void ThinGlass(MeshKit k, Vector3 c, Vector3 right, Vector3 up)
        {
            k.GlassPane(c, right, up);
            k.GlassPane(c, -right, up);
        }

        /// Camın yüzündeki ince, iki yönlü parıltı şeridi.
        static void Glint(MeshKit k, Vector3 c, float angle, float len)
        {
            float a = angle * Mathf.Deg2Rad;
            var along = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * len;
            var across = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0) * .011f;
            GlintQuad(k, c, along, across, Pal.MirrorBlue);
            GlintQuad(k, c, -along, across, Pal.MirrorBlue);
        }

        static void GlintQuad(MeshKit k, Vector3 c, Vector3 right, Vector3 up, Pal p)
        {
            var a = c - right / 2 - up / 2; var b = c + right / 2 - up / 2; var d = c - right / 2 + up / 2; var e = c + right / 2 + up / 2;
            var uv = Palette.UV(p); var n = Vector3.Cross(right, up).normalized;
            k.Raw(new List<Vector3> { a, d, e, b }, new List<Vector2> { uv, uv, uv, uv }, new List<int> { 0, 2, 1, 0, 3, 2 }, n);
        }

        public static void GoldPalm(Shape s)
        {
            FromFile(s, "goldpalm");
            s.Light(V(0, 1.7f, 0), Pal.GlowWarm, 2.6f, 1.4f);
            s.Foot(2.2f, 2.2f, -.107f, -.02f); s.o.height = 2.06f;
        }

        /// Bölme gibi durur ve duvarlarla birlikte alçalır; yolu kapatmaz (nav boş).
        public static void CrystalCurtain(Shape s)
        {
            FromFile(s, "crystalcurtain");
            s.Light(V(0, 1.25f, 0), Pal.GlowWhite, 3.2f, 1.5f);
            s.Foot(2.28f, .4f); s.o.nav = new List<Rect>(); s.o.height = 2.05f;
        }

        public static void TelexDesk(Shape s)
        {
            FromFile(s, "telex");
            s.Foot(1.06f, .7f); s.o.height = 1.32f;
        }

        public static void PitStand(Shape s)
        {
            FromFile(s, "pitstand");
            s.Light(V(.28f, 1.12f, .1f), Pal.GlowWarm, 1.6f, 1f);
            s.Foot(.9f, .68f, 0, -.03f); s.o.height = 1.26f;
        }

        public static void ChangeCart(Shape s)
        {
            FromFile(s, "changecart");
            s.Foot(1.04f, .74f, 0, .055f); s.o.height = 1.63f;
        }
    }
}
