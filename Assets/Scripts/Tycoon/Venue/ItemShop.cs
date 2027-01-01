using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Eşya tablosunu dükkâna bağlar: House Edge'de fiyat ve açıldığı mekân ItemStats'tan gelir.
    public class ItemShop : GameSystem<ItemShop.Save>
    {
        /// Paket eşyalarından yıldız ya da gece şartıyla hak edilenler ve dükkânda bakılanlar.
        [System.Serializable]
        public class Save
        {
            public List<string> unlocked = new(), seen = new();
        }

        /// Ekip kararı (#733): avize ve sarkıt tavan lambası House Edge dükkânından kaldırıldı.
        public static bool Removed(string key) => key is "chandelier" or "pendant";
        public override float? PriceOf(ItemData d) => ItemStats.Of(d.type) != null ? ItemStats.Price(d) : null;
        public override int? TierOf(ItemDef d) => Removed(d.key) || VenueDefs.LeftBehind(d.key, G.Venue?.tier ?? 1) ? 0 : ItemStats.Of(d.key)?.venue;

        /// Önceki mekândan gelen, burada satılmayan oyun kopyalanamaz (#1009). Kopyalanabiliyorsa null.
        public const string NotSoldHere = "Not sold in this venue";
        public static string WhyNoCopy(ItemData d) => GameMode.HouseEdge && VenueDefs.LeftBehind(d.type, Game.I?.Venue?.tier ?? 1) ? NotSoldHere : null;

        // ---------- paket şartı: yıldız ya da gece (#959) ----------
        static Dictionary<string, ItemPack> packOf;
        static int packVersion = -1;
        static ItemPack PackOf(string key)
        {
            if (key == null) return null;
            if (packVersion != ItemPacks.Version)
            {
                packVersion = ItemPacks.Version;
                packOf = new Dictionary<string, ItemPack>();
                foreach (var p in ItemPacks.All) packOf[p.Key] = p;
            }
            return packOf.TryGetValue(key, out var pack) ? pack : null;
        }
        static bool HasCondition(ItemPack p) => p != null && (p.Stars > 0 || p.Night > 0);
        /// Eşya paketten gelir ve yıldız ya da gece şartı var mı?
        public static bool Conditional(ItemDef d) => d != null && (HasCondition(PackOf(d.key)) || d.key == SecurityRoom.Camera);
        /// Kameranın kendi şartı: güvenlik odası, masası ve görevlisi (#993). Satıldığı mekâna daha gelinmediyse ya da şart dolduysa null.
        static string CameraLock(ItemDef d) => d?.key == SecurityRoom.Camera && (Game.I?.Venue?.tier ?? 0) >= ItemStats.Of(d.key).venue ? SecurityRoom.Missing(Game.I) : null;
        /// Şart bugünkü duruma göre doldu mu? Yıldız: stil yıldızı, gece: oyunun gecesi.
        public static bool Earned(ItemPack p)
        {
            var g = Game.I;
            if (p == null || g == null) return false;
            return (p.Stars <= 0 || VenueStats.StyleStars(g) >= p.Stars) && (p.Night <= 0 || g.Night >= p.Night);
        }
        static string StarText(int n) => n == 1 ? "Opens at 1 star" : $"Opens at {n} stars";

        static ItemShop Current => Game.I?.Find<ItemShop>();
        static void Ensure(Save data) { if (data.unlocked == null) data.unlocked = new List<string>(); if (data.seen == null) data.seen = new List<string>(); }

        /// Hak edilmiş ama henüz kayda yazılmamış şartlı eşyaları açar.
        public void CatchUp()
        {
            if (G == null) return;
            Ensure(Data);
            foreach (var p in ItemPacks.All)
            {
                if (!HasCondition(p) || Data.unlocked.Contains(p.Key)) continue;
                if (Earned(p)) Data.unlocked.Add(p.Key);
            }
        }
        public override void NewGame() => CatchUp();
        public override void Loaded() => CatchUp();
        public override void MovedIn() => CatchUp();
        public override void DayStart() => CatchUp();

        public bool IsUnlocked(string key)
        {
            var p = PackOf(key);
            if (!HasCondition(p)) return true;
            Ensure(Data);
            if (Data.unlocked.Contains(key)) return true;
            if (G != null && Earned(p)) { Data.unlocked.Add(key); return true; }
            return false;
        }
        /// Yeni açıldı ve dükkânda henüz bakılmadı mı?
        public bool IsNew(string key)
        {
            var p = PackOf(key);
            if (!HasCondition(p) || !IsUnlocked(key)) return false;
            Ensure(Data);
            return !Data.seen.Contains(key);
        }
        /// Karta bakıldı: "New" kalksın.
        public void See(ItemDef def)
        {
            if (def == null) return;
            var p = PackOf(def.key);
            if (!HasCondition(p) || !IsUnlocked(p.Key)) return;
            Ensure(Data);
            if (!Data.seen.Contains(p.Key)) Data.seen.Add(p.Key);
        }

        public static bool IsNew(ItemDef d) => d != null && Current is { } shop && shop.IsNew(d.key);
        /// Dükkân düğmesinde "New" yazsın mı? Bakılmamış yeni açılmış paket eşyası varsa.
        public static bool AnyNew
        {
            get
            {
                if (Current is not { } shop) return false;
                shop.CatchUp();
                foreach (var p in ItemPacks.All) if (HasCondition(p) && shop.IsNew(p.Key)) return true;
                return false;
            }
        }
        /// Paketin yıldız ya da gece şartı yüzünden kilitli mi? Var olan eşyalarda hep false.
        public static bool ConditionLocked(ItemDef d)
        {
            var p = PackOf(d?.key);
            if (!HasCondition(p)) return CameraLock(d) != null;
            return Current is { } shop ? !shop.IsUnlocked(p.Key) : !Earned(p);
        }
        /// Şart yüzünden kilitliyse tek kısa cümle ("Opens at 3 stars", "Needs a camera desk"); değilse null.
        public static string UnlockText(ItemDef d)
        {
            var p = PackOf(d?.key);
            if (!HasCondition(p)) return CameraLock(d);
            if (!ConditionLocked(d)) return null;
            var g = Game.I;
            int stars = g == null ? 0 : VenueStats.StyleStars(g), night = g?.Night ?? 0;
            if (p.Stars > 0 && stars < p.Stars) return StarText(p.Stars);
            if (p.Night > 0 && night < p.Night) return $"Opens at night {p.Night}";
            return p.Stars > 0 ? StarText(p.Stars) : $"Opens at night {p.Night}";
        }
        /// Dükkân sırası: bakılmamış yeni açılanlar en başta, ötekiler kendi sırasıyla.
        public static List<ItemDef> Ordered(IEnumerable<ItemDef> items)
        {
            var list = items.ToList();
            return list.OrderBy(d => IsNew(d) ? 0 : 1).ToList();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { packVersion = -1; packOf = null; }

        // ---------- dükkân kartı (#675) ----------
        static int Seats(ItemData d) => Catalog.Build(d).seats.Count(s => s.kind is SeatKind.Table or SeatKind.Slot);
        static int Running(ItemData d) => Mathf.RoundToInt(Game.I?.Find<Costs>()?.PowerOf(d) ?? ItemStats.Nightly(d));
        static string Meters(string type) => Zones.Radius(type).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m";
        static string Likes(string type) => EdgePanel.WhoLikes(type, Game.I?.Venue?.tier ?? 1);

        /// Dükkân kartında ilk bakışta müşteri davranışı etkisi (#1286): kalış süresi, keyif ya da stil.
        public static string BehaviorLine(ItemData d)
        {
            if (d == null) return "";
            if (d.type == "sofa") return $"Mood +{Zones.Mood(d.type):0.#}, Stay +{Mathf.RoundToInt((Zones.SofaStay - 1) * 100)}%";
            if (Zones.Mood(d.type) > 0) return Zones.Radius(d.type) > 0 ? $"Mood +{Zones.Mood(d.type):0.#} ({Meters(d.type)})" : $"Mood +{Zones.Mood(d.type):0.#}";
            if (ItemStats.Enjoyed(d.type) is { } enjoy) return $"Mood +{enjoy}";
            if (VenueStats.IsDecor(d)) return "Style + (VIPs)";
            return "";
        }

        /// Karttaki birinci satır: oyunda koltuk ve kasa payı, alanı olan eşyada kaç metreye yettiği. Yoksa boş.
        public static string Gist(ItemData d)
        {
            if (HouseEdge.Of(d.type) != null) return $"{Count(Seats(d), "seat")}, keeps {EdgePanel.Percent(HouseEdge.Edge(d))}";
            if (ClubMoneyNumbers.Income(d.type) > 0) return ClubMoneyNumbers.ExtraDecorShort;
            return Zones.Radius(d.type) <= 0 ? "" : (d.type == "camera" ? "Watches " : "Reaches ") + Meters(d.type);
        }
        /// Karttaki ikinci satır: gecelik gider ve bozulma. İkisi de yoksa oyunu kimin sevdiği.
        public static string Burden(ItemData d)
        {
            bool breaks = ItemStats.Breaks(d.type);
            if (Running(d) is > 0 and var cost) return $"{Lang.Money(cost)}/night{(breaks ? ", can break" : "")}";
            return breaks ? "Can break" : Likes(d.type)?.Replace("Guests who like this: ", "For ").Replace(" and ", ", ") ?? "";
        }
        /// Kartın üstüne gelince açılan kutunun satırları: karttakilerin tam cümlesi.
        public static List<string> Details(ItemData d)
        {
            var all = new List<string>();
            if (ItemPacks.Does(d.type) is { } does) all.Add(does);
            if (ClubMoneyNumbers.Income(d.type) > 0) all.Add(ClubMoneyNumbers.ExtraDecorHint);
            if (HouseEdge.Of(d.type) != null)
            {
                if (d.type == "slot") all.Add($"{Count(Mathf.RoundToInt(d.len), "machine")} in a row.");
                all.Add($"{Count(Seats(d), "seat")}. House keeps {EdgePanel.Percent(HouseEdge.Edge(d))}.");
                if (Likes(d.type) is { } who) all.Add(who + ".");
                if (HouseEdge.NeedsDealer(d.type)) all.Add("Needs a dealer.");
            }
            if (Running(d) is > 0 and var cost) all.Add($"Running cost: {Lang.Money(cost)} a night.");
            if (ItemStats.Breaks(d.type)) all.Add("Can break down. Repairs cost money.");
            if (IsClock(d.type)) all.Add(ClockHint);
            if (d.type == "camera") all.Add(RobberyEvent.ShopLine(Game.I));
            if (Zones.Radius(d.type) <= 0) return all;
            all.Add($"{(d.type == "camera" ? "Watches" : "Reaches")} {Meters(d.type)}. {Zones.Note(Game.I, d)}");
            if (Preview?.type == d.type) all.Add($"Best free spot: {(d.type == StaffHelp.Cabinet ? Count(Zones.Reached(Game.I.Venue.hall, Preview).Count, "thing") : Count(Zones.Reached(Game.I.Venue.hall, Preview).Count(i => HouseEdge.Of(i.type) != null), "table"))}.");
            else all.Add("No free spot for it now.");
            return all;
        }
        static string Count(int n, string what) => n == 1 ? "1 " + what : $"{n} {what}s";

        /// Kumarhanede saat olmaz: dükkân kartındaki ipucu ve ilk Saat konunca çıkan bildirim (#892).
        public const string ClockHint = "No clocks in a casino: guests are meant to lose track of time.";
        static bool IsClock(string type) => type is "clock" or ShortLived.Clock;
        bool clockHinted;
        /// Saat bu oturumda ilk kez salona konduysa true döner; kayda girmez, tekrarlamaz.
        public bool TakeClockHint(string type)
        {
            if (!IsClock(type) || clockHinted) return false;
            clockHinted = true;
            return true;
        }

        /// Bu çalışan eşya, türünün para kazanan ilk ItemStat.most tanesinin dışında mı? Küçük gelir makinelerinde 3. ve sonrası dekor olur (#1162).
        public static bool ExtraDecor(Game g, ItemData d)
        {
            if (d == null || ClubMoneyNumbers.Income(d.type) <= 0) return false;
            if (ItemStats.Of(d.type) is not { most: > 0 } r || g?.Venue?.hall is not { } hall) return false;
            if (g.OutOfUse(d) != null) return false;
            int before = 0;
            foreach (var i in hall.items)
            {
                if (d.id != 0 && i.id == d.id) break;
                if (i.type == d.type && g.OutOfUse(i) == null) before++;
            }
            return before >= r.most;
        }

        /// Üstüne gelinen kartın eşyası, salonda en çok işe yarayacağı yerde. ZoneView alanını çizer. Yoksa null.
        public static ItemData Preview { get; private set; }
        /// Fare karta geldi ya da ayrıldı (null).
        public static void Look(ItemDef def)
        {
            Preview = null;
            if (def != null) Current?.See(def);
            if (def == null || Zones.Radius(def.key) <= 0 || Game.I?.Phase != Phase.Day || !World.I || World.I.data == null || World.I.data != Game.I.Venue?.hall) return;
            Preview = Zones.Best(World.I.data, def.NewData(), d => World.I.CanPlace(d, out _));
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Button("Place the new items", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } int left = 0; foreach (var def in Catalog.All) if (def.houseEdge && GameMode.InShop(def) && !Gift(def)) left++; if (left > 0) Hud.I.Toast($"No room for {left} of them"); });
            m.Button("Place a security camera", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } m.Toggle(); BuildController.I.BeginPlace(Catalog.Get("camera")); });
            m.Button("Show the best sofa spot", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } m.Toggle(); Look(Catalog.Get("sofa")); });
            m.Button("Place a poker table", () => { m.Toggle(); if (TryPoker() is { } why) Hud.I.Toast(why); });
            m.Button("Flip blackjack felt", () =>
            {
                if (!GameMode.Building || !World.I) { Hud.I.Toast("Only by day"); return; }
                var changed = World.I.data.items.Where(i => i.type == "blackjack").Select(i => { var n = i.Clone(); HouseEdge.SetRule(n, 1 - HouseEdge.RuleOf(i)); return n; }).ToList();
                if (changed.Count == 0) { Hud.I.Toast("No blackjack tables"); return; }
                World.I.ReplaceAll(changed);
            });
            m.Row("Prices here", () => string.Join(", ", HouseEdge.Games.Where(x => ItemStats.Of(x.key) is { } r && r.casino != 1).Select(x => $"{x.name} {Lang.Money(ItemStats.Price(Catalog.Get(x.key).NewData()))}")));
            m.Button("Drop litter", () => Litter.Drop(Random.Range(0, Litter.Kinds))); m.Button("Clean the floor", Litter.Clear);
        }

        /// Poker masasını dener: oyun varsa gündüz kurar, yer bulursa koyar ve krupiye atar.
        public string TryPoker()
        {
            if (G.Phase == Phase.Report) G.NextDay();
            if ((G.Venue?.tier ?? 0) < 3 && G.Find<Moving>()?.Jump(3) is { } why) return why;
            if (G.Phase != Phase.Day) return "Only by day";
            if (IntroStage.I) IntroStage.I.End();
            var def = Catalog.Get("poker");
            var d = VenueColours.Dress(def.NewData());
            if (World.I && World.I.data == G.Venue.hall)
            {
                if (!FindOpenSpot(World.I, d)) return "No room for a poker table";
                G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                var placed = World.I.Add(d);
                d = placed.data;
                if (BuildController.I) BuildController.I.Select(placed);
            }
            else
            {
                G.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                d.id = G.Venue.hall.nextId++;
                G.Venue.hall.items.Add(d);
                G.Find<Shop>()?.Settle();
            }
            while (G.Find<Staff>() is { } staff && !staff.HasDealers(d))
            {
                var dealer = staff.All.FirstOrDefault(w => w.Role == Role.Dealer && w.table == 0) ?? staff.ForceHire(Role.Dealer);
                staff.Assign(dealer, d.id);
            }
            return null;
        }

        /// Eşyayı bedava koyar: parasını önce kasaya yazar, dükkân geri alır. why: defterdeki adı; eski çağıranlar "Dev menu" der.
        public bool Gift(ItemDef def, string why = "Dev menu")
        {
            var d = def.NewData(); if (!FindSpot(World.I, d)) return false; G.Add(Stat.Cash, ItemStats.Price(d), why); World.I.Add(d); return true;
        }

        /// Çevresinde oturulan masa için duvarlardan açık bir yer arar; bulamazsa genel aramaya düşer.
        static bool FindOpenSpot(World w, ItemData d)
        {
            var hall = HallPlan.Hall(w.data);
            const float pad = 1.4f;
            float x0 = hall.xMin + pad, x1 = hall.xMax - pad, z0 = hall.yMin + pad, z1 = hall.yMax - pad;
            d.x = hall.center.x; d.z = hall.center.y;
            if (w.CanPlace(d, out _)) return true;
            for (float z = z1; z >= z0; z -= .5f)
                for (float x = x0; x <= x1; x += .5f)
                {
                    d.x = x; d.z = z;
                    if (w.CanPlace(d, out _)) return true;
                }
            return FindSpot(w, d);
        }

        /// Eşyaya boş bir yer bulur ve konumunu yazar. Yerdekiler arka duvardan öne doğru, duvardakiler iki arka duvarda aranır.
        public static bool FindSpot(World w, ItemData d)
        {
            if (Catalog.Get(d.type).flat) { d.x = d.z = 0; w.ClampToRoom(d); if (w.CanPlace(d, out _)) return true; } // halı ve avize önce ortaya, orada kendi cinsi varsa aşağıda aranır
            if (Catalog.Get(d.type).wall)
            {
                foreach (int host in new[] { -1, -2 }) for (float u = -w.WallLength(-host - 1) / 2; u <= w.WallLength(-host - 1) / 2; u += .25f) { d.host = host; d.u = u; if (w.CanPlace(d, out _)) return true; } return false;
            }
            var all = HallPlan.All(w.data); for (float z = all.yMax; z >= all.yMin; z -= .25f) for (float x = all.xMin; x <= all.xMax; x += .25f) { d.x = x; d.z = z; w.ClampToRoom(d); if (w.CanPlace(d, out _)) return true; } return false;
        }
    }
}
