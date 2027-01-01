using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Odanın 2. ve 3. basamağı. Etkiler birikir: 3. basamakta 2.nin getirdiği de sürer.
    public class RoomStep
    {
        public string name, about;
        /// Ortak değerlere katkısı. times 1'den farklıysa çarpar.
        public (Mod mod, float add, float times)[] gives;
    }

    /// Odaların basamakları, komşuluğu ve yıldızı (#684).
    public partial class Rooms
    {
        public const int TopLevel = 3;
        /// Öneri: basamağın bedeli odanın kendi bedelinin payı; her basamak kirayı bu kadar artırır.
        /// 3. mekânda oda bedelleri büyük olduğu için pay küçüktür (#740): yoksa basamak oyun bitmeden parasını çıkarmıyordu.
        static readonly float[] StepPrice = { .75f, 1.5f }, StepPriceLast = { .6f, 1.1f };
        static float StepShare(int tier, int level) => (tier >= 3 ? StepPriceLast : StepPrice)[level - 1];
        /// Kaçan soyguncunun götürdüğü ve baskında istenen rüşvet kaç kat? Kasa ile gizli girişin basamağı düşürür.
        public static readonly Mod RobberyLoss = new("Robbery loss", 1), RaidBribe = new("Raid bribe", 1);
        /// Olay kartında fazladan düşünme süresi, saniye (müdür odası, #845).
        public static readonly Mod CardTime = new("Card time");
        const float StepRent = .25f;

        static (Mod, float, float) Plus(Mod m, float n) => (m, n, 1);
        static (Mod, float, float) Times(Mod m, float n) => (m, 0, n);

        /// Öneri: sayılar başlangıç değeridir, denge işi burayı ayarlar. about elle yazılır, sayı değişirse o da değişir (RoomLevelTests bakar).
        static readonly Dictionary<RoomKind, RoomStep[]> steps = new()
        {
            [RoomKind.Bar] = new RoomStep[]
            {
                new() { name = "Cold taps", about = "Drinks earn 20% more.", gives = new[] { Times(Mod.DrinkIncome, 1.2f) } },
                new() { name = "Cocktail bar", about = "Drinks earn 20% more again. Comfort +2.", gives = new[] { Times(Mod.DrinkIncome, 1.2f), Plus(Mod.Comfort, 2) } },
            },
            [RoomKind.Toilet] = new RoomStep[]
            {
                new() { name = "New pipes", about = "Pipes burst half as often. Comfort +2.", gives = new[] { Times(Renovation.PipeBurst, .5f), Plus(Mod.Comfort, 2) } },
                new() { name = "Attendant", about = "25% less litter in the venue. Comfort +2.", gives = new[] { Times(Decor.LitterTimes, .75f), Plus(Mod.Comfort, 2) } },
            },
            [RoomKind.SlotHall] = new RoomStep[]
            {
                new() { name = "Service hatch", about = "Things break down 20% less.", gives = new[] { Times(Mod.Breakdown, .8f) } },
                new() { name = "Neon arcade", about = "Lights that pull people in. Appeal +4.", gives = new[] { Plus(Mod.Appeal, 4) } },
            },
            [RoomKind.Vault] = new RoomStep[]
            {
                new() { name = "Time lock", about = "Robbers take 30% less. Security +4.", gives = new[] { Times(RobberyLoss, .7f), Plus(Mod.Security, 4) } },
                new() { name = "Double books", about = "Heat grows 5% slower. Security +2.", gives = new[] { Times(Mod.HeatGain, .95f), Plus(Mod.Security, 2) } },
            },
            [RoomKind.SecretEntrance] = new RoomStep[]
            {
                new() { name = "Lookout", about = "Raid bribes cost 20% less. Privacy +4.", gives = new[] { Times(RaidBribe, .8f), Plus(Mod.Privacy, 4) } },
                new() { name = "Side tunnel", about = "Heat grows 5% slower. Privacy +2.", gives = new[] { Times(Mod.HeatGain, .95f), Plus(Mod.Privacy, 2) } },
            },
            [RoomKind.Vip] = new RoomStep[]
            {
                new() { name = "Private service", about = MoreVips, gives = new[] { Plus(VipRoom.Guests, 1) } },
                new() { name = "High roller suite", about = MoreVips + " Comfort +2.", gives = new[] { Plus(VipRoom.Guests, 1), Plus(Mod.Comfort, 2) } },
            },
            [RoomKind.Stage] = new RoomStep[]
            {
                new() { name = "Spotlights", about = "The show is easy to see. Appeal +4.", gives = new[] { Plus(Mod.Appeal, 4) } },
                new() { name = "Big show", about = "5% more guests want to come. Appeal +2.", gives = new[] { Times(Mod.Demand, 1.05f), Plus(Mod.Appeal, 2) } },
            },
            // öneri: müdür odasının tek etkisi kart süresidir (#845), basamakları yalnız görünüştür
            [RoomKind.Office] = new RoomStep[]
            {
                new() { name = "Old globe", about = "A globe, only for show.", gives = Array.Empty<(Mod, float, float)>() },
                new() { name = "Brass clock", about = "A clock, only for show.", gives = Array.Empty<(Mod, float, float)>() },
            },
        };

        // ---------- basamak ----------
        static RoomZone Zone(RoomKind kind) => Hall?.rooms.Find(z => z.room == kind.ToString());
        /// Kayıttaki oda kaçıncı basamakta? Alanı olmayan eski kayıtta 0 okunur, ilk basamak sayılır.
        public static int LevelOf(RoomZone z) => z == null ? 0 : Mathf.Clamp(z.level, 1, TopLevel);
        public static int LevelOf(RoomKind kind) => LevelOf(Zone(kind));
        /// level'e (2 ya da 3) çıkınca gelen. Basamağı olmayan odada null.
        public static RoomStep StepTo(RoomKind kind, int level) => steps.TryGetValue(kind, out var s) && level >= 2 && level <= TopLevel ? s[level - 2] : null;
        /// Sıradaki basamak; en üstteyse, oda yoksa ya da basamağı olmayan odaysa null.
        public static RoomStep NextStep(RoomKind kind) => LevelOf(kind) > 0 ? StepTo(kind, LevelOf(kind) + 1) : null;

        /// Sıradaki basamağın bedeli ve gecelik kiraya eklediği.
        public static int StepPriceOf(RoomKind kind) => Zone(kind) is { } z && NextStep(kind) != null ? Round(PriceOf(RoomDefs.Of(kind), HallPlan.WidthOf(z), Tier) * StepShare(Tier, LevelOf(z)), 0, 50) : 0;
        public static int StepRentOf(RoomKind kind) => Zone(kind) is { } z && NextStep(kind) != null ? RentAt(z, LevelOf(z) + 1, Tier) - RentOf(z, Tier) : 0;
        static float RentTimesAt(int level) => 1 + StepRent * (Mathf.Max(1, level) - 1);

        RoomKind? askedStep;
        public bool AskedStep(RoomKind kind) => askedStep == kind;

        public string WhyNotStep(RoomKind kind)
        {
            if (!Has(kind)) return "Not yours yet";
            if (NextStep(kind) == null) return "Already the best";
            if (G.Phase != Phase.Day) return "Only by day";
            if (G.Find<FirstNight>()?.Guiding == true) return FirstNight.Later;
            int price = StepPriceOf(kind);
            return G.Cash < price ? $"{Lang.Money(price - G.Cash)} short" : null;
        }
        /// İlk basış sorar, ikincisi alır. true: alındı.
        public bool PressStep(RoomKind kind)
        {
            bool sure = AskedStep(kind);
            Forget();
            if (WhyNotStep(kind) != null) return false;
            if (sure) return BuyStep(kind);
            askedStep = kind;
            return false;
        }
        public bool BuyStep(RoomKind kind)
        {
            if (WhyNotStep(kind) != null) return false;
            int price = StepPriceOf(kind), to = LevelOf(kind) + 1;
            Data.Add($"{kind} {to}", price); // odanın kendi bedeli ayrı satırda kalır
            G.Add(Stat.Cash, -price, Def(kind).name);
            void Raise(LayoutData l) { if (l.rooms.Find(z => z.room == kind.ToString()) is { } z) z.level = to; }
            if (World.I && World.I.data == Hall) World.I.Extend(Raise);
            else Raise(Hall);
            return true;
        }

        const string MoreVips = "More VIP guests want to come.";
        /// Kartta yazan. VIP basamağının kaç kişi getireceğini itibar ve masalardaki yer söyler: bu akşamın gerçek sayısı yazılır (#1164).
        public static string AboutOf(RoomKind kind, RoomStep step)
        {
            float more = 0;
            foreach (var (mod, add, _) in step.gives) if (mod == VipRoom.Guests) more += add;
            if (more == 0 || !Works(kind) || Game.I?.Find<NightShift>() is not { } night) return step.about;
            float reputation = Game.I.Get(Stat.Reputation);
            int seats = night.Plan().VipSeats, now = NightNumbers.Vips(Game.I.Value(VipRoom.Guests), reputation, seats);
            int n = NightNumbers.Vips(Game.I.ValueWith(VipRoom.Guests, more), reputation, seats) - now;
            string say = n > 0 ? $"{n} more VIP guest{(n == 1 ? "" : "s")} tonight." : now >= NightNumbers.Capacity(seats) ? "No more VIPs tonight: the VIP seats are full." : "No more VIPs tonight: they want more reputation.";
            return step.about.Replace(MoreVips, say);
        }

        // ---------- komşuluk ----------
        public const float BarBesideStage = 1.1f;
        public const int VipLostToToilet = 1;

        /// Bu iki oda arasında yalnız bir duvar mı var? Arada kapalı yer kalan odalar komşu sayılmaz.
        public static bool Beside(LayoutData l, RoomKind a, RoomKind b)
        {
            if (l?.rooms.Find(z => z.room == a.ToString()) is not { } x || l.rooms.Find(z => z.room == b.ToString()) is not { } y) return false;
            return Mathf.Abs(Mathf.Abs(x.x - y.x) - (x.w + y.w) / 2 - HallPlan.Wall) < .05f;
        }
        internal static bool Works(RoomKind kind) => Ready(kind) && !Building.IsFlooded(kind);

        /// Odanın komşuluk kuralı, kart için. good: şu an işe yarıyor, null: komşusu yanında değil. Kuralı olmayan odada text null.
        public static (string text, bool? good) Neighbour(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Bar or RoomKind.Stage:
                    if (Tier < RoomDefs.Of(RoomKind.Stage).venue) return default;
                    if (Beside(Hall, RoomKind.Bar, RoomKind.Stage)) return ("Bar next to the stage: drinks earn 10% more.", true);
                    return (kind == RoomKind.Bar ? "Next to the stage, drinks earn 10% more." : "Next to the bar, drinks earn 10% more.", null);
                case RoomKind.Toilet or RoomKind.Vip:
                    if (Tier < RoomDefs.Of(RoomKind.Vip).venue) return default;
                    if (Beside(Hall, RoomKind.Toilet, RoomKind.Vip)) return ("Toilet next to the VIP room: 1 fewer VIP guest.", false);
                    return (kind == RoomKind.Vip ? "Keep it away from the toilet." : "Keep it away from the VIP room.", null);
                default: return default;
            }
        }

        void LevelMods(ModSheet m)
        {
            if (Hall == null) return;
            foreach (var z in Hall.rooms)
            {
                if (RoomDefs.Of(z) is not { } r || !Works(r.kind)) continue;
                for (int level = 2; level <= LevelOf(z); level++)
                    if (StepTo(r.kind, level) is { } step)
                        foreach (var (mod, add, times) in step.gives) { m.Add(mod, add, step.name); m.Times(mod, times, step.name); }
            }
            if (Works(RoomKind.Bar) && Works(RoomKind.Stage) && Beside(Hall, RoomKind.Bar, RoomKind.Stage)) m.Times(Mod.DrinkIncome, BarBesideStage, "Bar next to the stage");
            if (Works(RoomKind.Toilet) && Works(RoomKind.Vip) && Beside(Hall, RoomKind.Toilet, RoomKind.Vip)) m.Add(VipRoom.Guests, -VipLostToToilet, "Toilet next to the VIP room");
        }

        /// Çalışan odaların basamaklarından gelen konfor. Gece su basınca plan bunu da düşer (VenueStats.DuringNight).
        public static float StepComfort
        {
            get
            {
                float sum = 0;
                if (Hall != null)
                    foreach (var z in Hall.rooms)
                        if (RoomDefs.Of(z) is { } r && Works(r.kind))
                            for (int level = 2; level <= LevelOf(z); level++)
                                if (StepTo(r.kind, level) is { } step) foreach (var g in step.gives) if (g.mod == Mod.Comfort) sum += g.add;
                return sum;
            }
        }

        // ---------- yıldız ----------
        public const int MaxStars = 5;
        /// Bu kadar puanlık eşya odayı dolu sayar.
        const float FullRoom = 12;

        /// Odanın yıldızı, 1-5: boyu, içindeki eşya, bakımı ve basamağı. Yalnız bilgidir, gelire karışmaz. Yeri olmayan ya da alınmamış odada 0.
        public static int Stars(RoomKind kind)
        {
            if (Zone(kind) is not { } z) return 0;
            var area = HallPlan.Of(z);
            float large = Sizes(kind) is { Length: > 0 } s ? s[^1] : HallPlan.WidthOf(z);
            float size = Mathf.Clamp01(z.w * z.d / (large * HallPlan.Depth));

            float worth = z.Is(RoomKind.Vault) || z.Is(RoomKind.SecretEntrance) || z.Is(RoomKind.Office) || z.Is(RoomKind.CountRoom) || z.Is(RoomKind.LoadingDoor) || z.Is(RoomKind.Kitchen) ? FullRoom : 0, care = 0; // bunların mobilyası odayla gelir (güvenlik odası boş başlar)
            int n = 0;
            foreach (var d in Hall.items)
            {
                if (ItemStats.Of(d.type) == null || !area.Contains(HallPlan.Spot(Hall, d))) continue;
                n++;
                bool off = Game.I.OutOfUse(d) != null;
                care += off ? 0 : 1 - Mathf.Clamp01(d.wear / 100f);
                if (off) continue;
                foreach (var mod in new[] { Mod.Appeal, Mod.Comfort, Mod.Security }) worth += Mathf.Max(0, ItemStats.Value(d, mod));
            }
            float cared = n > 0 ? care / n : worth > 0 ? 1 : 0;
            float full = Mathf.Clamp01(worth / FullRoom);
            // 1 taban + boy 1 + eşya 1,5 + bakım 0,5 + basamak 1
            return Mathf.Clamp(Mathf.FloorToInt(1 + size + full * 1.5f + cared * .5f + (LevelOf(z) - 1) * .5f + .5f), 1, MaxStars);
        }
    }
}
