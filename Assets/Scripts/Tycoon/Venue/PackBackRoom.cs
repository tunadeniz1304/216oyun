using UnityEngine;

namespace Casino.Tycoon
{
    // Kahvehanenin arka odası (#977): polis ve kasa işine yarayan dört eşya. Çalışmayan eşyanın etkisi yoktur, ikincisi bir şey eklemez (sahte mal dışında).

    /// Arka oda eşyalarının etkisi ve sayıları. Hepsi öneri, denge işi (#343) burayı ayarlar.
    public class BackRoom : GameSystem
    {
        public const string Bell = "bellbutton", Counter = "moneycounter", Stock = "dummystock", Phone = "rotaryphone";
        /// Zil devriyeyi araba görünmeden bu kadar saniye önce haber verir.
        public const float Early = 4;
        /// Para sayma makinesi varken krupiyenin çalma ihtimalinin kaçta kaçı kalır?
        public const float TheftLeft = .5f;
        /// Sahte malın kaç yığını sayılır?
        public const int MostStock = 3;

        public override int Order => -1; // dükkân sorusuna ItemShop'tan önce cevap verir

        /// Mekânda bu eşyanın çalışanı var mı?
        public static bool Has(Game g, string type) => g?.Venue?.hall is { } hall && hall.items.Exists(d => d.type == type && g.OutOfUse(d) == null);

        /// Devriye yalnız 1. mekânın önünden geçer: zil sonrakilerde satılmaz.
        public override int? TierOf(ItemDef d) => d.key == Bell && G.Venue?.tier > 1 ? 0 : null;

        // ---------- devriye haberi ----------
        /// Haber bir kere verilir: telefon varsa ondan, yoksa zilden. İkisi de yoksa ses de yazı da yok.
        public static void PatrolNews(Game g)
        {
            bool phone = Has(g, Phone);
            if (!phone && !Has(g, Bell)) return;
            if (phone) Ring(g);
            Sfx.Play(phone ? "ring" : "hotelbell");
            if (Hud.I) Hud.I.Toast(phone ? "Phone call: a patrol is coming." : "Warning bell: a patrol is coming.");
        }

        // ---------- telefon ----------
        /// Gece olayının haberi telefondan mı gelir? Kapıya dayanan acil iş (baskın) ve içerideki soyguncu (4.3) aramaz.
        public static bool Calls(GameEvent e) => e.G is { Phase: Phase.Night } g && e.Id != "4.3" && e is not CardEvent { Urgency: Urgency.Urgent } && Has(g, Phone);

        /// Salondaki telefon titrer.
        public static void Ring(Game g)
        {
            if (!World.I || World.I.data != g.Venue?.hall) return;
            foreach (var p in World.I.items.Values) if (p.data.type == Phone) p.Ring();
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Place the back room items", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                foreach (var key in new[] { Bell, Counter, Stock, Phone }) G.Find<ItemShop>().Gift(Catalog.Get(key));
            });
            m.Button("Ring the desk phone", () => { Sfx.Play("ring"); Ring(G); });
        }
    }

    /// Gizli zil: tezgâhın altındaki düğme.
    public class WarningBellPack : ItemPack
    {
        public override string Key => BackRoom.Bell;
        public override string EnglishName => "Warning bell";
        public override int Venue => 1;
        public override string Does => $"Warns you about a patrol {BackRoom.Early:0} seconds earlier.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.WarningBell };
        public override ItemStat MakeStats() => new() { price = 250 };
    }

    /// Para sayma makinesi: kasadan çalınması zorlaşır (3.2).
    public class MoneyCounterPack : ItemPack
    {
        public override string Key => BackRoom.Counter;
        public override string EnglishName => "Money counter";
        public override int Venue => 1;
        public override string Does => "Cash goes missing half as often.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.MoneyCounter };
        public override ItemStat MakeStats() => new() { price = 500 };
    }

    /// Sahte mal kasaları: burası depo sanılsın.
    public class DummyStockPack : ItemPack
    {
        public override string Key => BackRoom.Stock;
        public override string EnglishName => "Dummy stock";
        public override int Venue => 1;
        public override string Does => $"The police notice you less, up to {BackRoom.MostStock} stacks.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods, 2), build = Shapes.DummyStock };
        public override ItemStat MakeStats() => new() { price = 120, privacy = 1, most = BackRoom.MostStock };
    }

    /// Çevirmeli telefon: devriye haberi ve gece olayları bundan gelir.
    public class DeskPhonePack : ItemPack
    {
        public override string Key => BackRoom.Phone;
        public override string EnglishName => "Desk phone";
        public override int Venue => 1;
        public override string Does => "Rings when a patrol is coming or something happens at night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.BarAndCash, b = new Swatch(PackWords.Wood, Palette.Woods, 1), build = Shapes.DeskPhone };
        public override ItemStat MakeStats() => new() { price = 130 };
    }
}

namespace Casino
{
    using static UnityEngine.Mathf;

    public static partial class Shapes
    {
        public static void WarningBell(Shape s) { FromFile(s, "bellbutton"); s.Foot(.98f, .5f, 0, 0); s.o.height = .85f; }

        /// Makine tezgâhın üstünde durur: referans resminde yalnız tablası var, yerde kalmasın diye altına masa gelir.
        public static void MoneyCounter(Shape s)
        {
            const float top = .66f; var k = s.k; var side = Palette.Grain(s.B);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * .44f, top / 2, 0), V(.06f, top, .46f), s.B, .012f);
            k.Box(V(0, .36f, .18f), V(.84f, .5f, .03f), side, .008f);
            k.Box(V(0, top - .09f, 0), V(.84f, .16f, .44f), side, .01f); // çekmece
            k.Box(V(0, top - .09f, -.225f), V(.74f, .11f, .015f), s.B, .006f); k.Ellipsoid(V(0, top - .09f, -.24f), V(.018f, .018f, .014f), Pal.Gold, 10, 8);
            k.Push(V(0, top, 0)); FromFile(s, "moneycounter"); k.Pop();
            s.Foot(1.06f, .56f); s.o.height = top + .41f;
        }

        public static void DummyStock(Shape s) { s.k.Push(V(-.08f, .01f, .2f)); FromFile(s, "dummystock"); s.k.Pop(); s.Foot(1.48f, .84f); s.o.height = .85f; }

        /// Telefon ayrı parçadır: çalınca yalnız o titrer (PlacedItem.Ring).
        public static void DeskPhone(Shape s)
        {
            const float top = .64f; var k = s.k;
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Rod(V(x * .22f, 0, z * .17f), V(x * .2f, top, z * .15f), .022f, s.B, 8);
            k.Box(V(0, top - .07f, 0), V(.46f, .13f, .36f), Palette.Grain(s.B), .01f); k.Ellipsoid(V(0, top - .07f, -.19f), V(.016f, .016f, .012f), Pal.Gold, 10, 8);
            k.Box(V(0, .2f, 0), V(.42f, .025f, .33f), s.B, .006f);
            s.Part(Ringer, V(0, top, 0)).Model(ModelFile.Get("rotaryphone"), name => ModelColour(s, name));
            s.Foot(.56f, .46f); s.o.height = top + .27f;
        }
        public const string Ringer = "ringer";
    }
}
