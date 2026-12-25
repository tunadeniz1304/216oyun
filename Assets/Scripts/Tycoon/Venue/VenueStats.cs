using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Oyuncunun gördüğü beş değerden biri.
    public class VenueValue
    {
        /// about: ne işe yaradığı, tek cümle.
        public string name, about;
        /// Ortak değerdeki karşılığı. Kapasitede null: o, açık oyunlardaki yerlerin sayısıdır.
        public Mod mod;
    }

    /// Mekânın beş değeri. Eşyaların, odaların ve binanın payını ortak değerlere yazar; tadilatınkini Renovation, personelinkini Staff,
    /// açık oyunların cazibesini NightShift yazar. Toplamı kimse ayrıca tutmaz: gece hesabı da panel de aynı yere sorar.
    public partial class VenueStats : GameSystem
    {
        public static readonly VenueValue[] Five =
        {
            new() { name = "Appeal", about = "More guests come to your door.", mod = Mod.Appeal },
            new() { name = "Comfort", about = "Guests enjoy the night more.", mod = Mod.Comfort },
            new() { name = "Capacity", about = "How many guests can play at the same time." },
            new() { name = "Security", about = "Fewer fights and robberies, and a camera or a vault helps stop a robbery.", mod = Mod.Security },
            new() { name = "Privacy", about = "The police notice you more slowly.", mod = Mod.Privacy },
        };
        static readonly Mod[] FromItems = { Mod.Appeal, Mod.Comfort, Mod.Security, Mod.Privacy };

        /// Eşyanın mekâna kattıkları: "Appeal +6, Privacy −4". Katkısı yoksa boş. Dükkân kartında ve eşya panelinde yazar.
        /// Mekânda eşi olan süsün Appeal'ı azalmış haliyle yazar (Share).
        public static string Effects(ItemData d) => Game.I?.Find<VenueStats>()?.Gives(d) ?? "";
        string Gives(ItemData d) => d.type == "safe" ? $"Robbery loss −{Mathf.RoundToInt((1 - PoliceNumbers.SafeShare) * 100)}%" : string.Join(", ", FromItems
            .Select(m => (m, n: m != Mod.Appeal ? Adds(d, m) : HouseEdge.Of(d.type) != null ? NightNumbers.GameAppeal : Share(d)))
            .Where(x => x.n != 0).Select(x => $"{x.m.Name} {Signed(x.n)}"));

        // ---------- katkılar ----------
        public override void Mods(ModSheet m)
        {
            if (G.Venue == null) return;
            m.Add(Mod.Privacy, VenueNumbers.BuildingPrivacy[Mathf.Clamp(G.Venue.tier, 1, 3) - 1], "Building");
            foreach (var (room, mod, amount) in VenueNumbers.Rooms(G.Venue.tier)) if (Rooms.Has(room) && !Building.IsFlooded(room)) m.Add(mod, amount, Rooms.Def(room).name);

            // çalışmayan eşya hiçbir değere sayılmaz: krupiyesiz, barmensiz, elektriksiz, susuz, bozuk, su basmış odada
            var sum = new Dictionary<string, (int n, int[] add, List<int> appeal)>();
            foreach (var d in G.Venue.hall.items)
            {
                if (ItemStats.Of(d.type) == null || G.OutOfUse(d) != null) continue;
                if (!sum.TryGetValue(d.type, out var s)) (s.add, s.appeal) = (new int[FromItems.Length], new List<int>());
                for (int i = 0; i < FromItems.Length; i++) s.add[i] += Adds(d, FromItems[i]);
                s.appeal.Add(Adds(d, Mod.Appeal));
                s.n++;
                sum[d.type] = s;
            }
            foreach (var (type, s) in sum)
                for (int i = 0; i < FromItems.Length; i++) m.Add(FromItems[i], FromItems[i] == Mod.Appeal ? Copies(s.appeal) : s.add[i], Name(type, s.n));
        }

        /// Çalışan eşyanın bir değere kattığı. Oyunların cazibesini NightShift sayıyor (NightNumbers.GameAppeal), burada yeniden sayılmaz.
        /// Müşterinin girmediği odadaki süs ve konfor sayılmaz (#447).
        static int Adds(ItemData d, Mod mod) =>
            mod == Mod.Appeal && HouseEdge.Of(d.type) != null || (mod == Mod.Appeal || mod == Mod.Comfort) && Zones.Hidden(d) ? 0 : ItemStats.Value(d, mod);

        /// Aynı süsün kopyaları gittikçe az Appeal verir (#431): ilki tam, ikincisi yarım, üçüncüsü üçte bir.
        static float Copies(IEnumerable<int> values) => Mathf.Round(values.OrderByDescending(v => v).Select((v, i) => v / (i + 1f)).Sum() * 10) / 10;

        /// Bu eşyanın gerçekten kattığı Appeal: mekânda eşi varsa sayıdan azdır.
        float Share(ItemData d)
        {
            if (G.Venue == null) return Adds(d, Mod.Appeal);
            var others = G.Venue.hall.items.Where(i => i != d && (d.id == 0 || i.id != d.id) && i.type == d.type && G.OutOfUse(i) == null).Select(i => Adds(i, Mod.Appeal)).ToList();
            return Copies(others.Append(Adds(d, Mod.Appeal))) - Copies(others);
        }

        // ---------- deneme ----------
        /// Kopyalar ve tavan F1'den denensin: üç neon bedava konur, Venue penceresine bak. Alanı olan üç eşya da öyle: seçince alanı görünür (Zones).
        public override void Dev(DevMenu m)
        {
            void Gift(string text, params string[] items) => m.Button(text, () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                var shop = G.Find<ItemShop>();
                foreach (var key in items) shop.Gift(Catalog.Get(key));
            });
            Gift("Place three neon signs", "neon", "neon", "neon");
            Gift("Place an air conditioner, a sofa and a camera", "aircon", "sofa", "camera");
            m.Row("Tables close to comfort", () => { var tables = Tables(); return $"{tables.Count(t => t.near > 0)} of {tables.Count}"; });
        }

        // ---------- gece sürerken değişenler ----------
        /// Kapılar açıkken bir eşya durur, düzelir ya da bir oda kapanırsa gecenin planını da günceller: plan kapılar açılırken kurulur, sonra kimse yenilemez.
        /// Masalar ve bar o anda kapanır ya da açılır, konfor ve masaların yakınındaki keyif farkı kadar oynar. Gelen müşteri sayısı değişmez: bu gecenin müşterisi yola çıkmıştır.
        public static void DuringNight(Game g, System.Action change)
        {
            var plan = g.Phase == Phase.Night ? g.Find<NightShift>()?.Sim?.Plan : null;
            float before = plan == null ? 0 : ComfortNow(g);
            change();
            if (plan == null) return;
            plan.comfort += ComfortNow(g) - before;
            foreach (var t in plan.tables)
            {
                var d = g.Venue.hall.items.Find(i => i.id == t.id);
                t.open = d != null && g.OutOfUse(d) == null;
                t.near = d == null ? 0 : Zones.Mood(g, d); // klima durunca yanındaki masanın keyfi de gider
                t.stay = d == null ? 1 : Zones.Stay(g, d);
            }
            plan.bar = g.Venue.hall.items.Exists(i => i.type == "bar" && g.OutOfUse(i) == null);
        }

        /// Eşyaların ve odaların şu anki konforu. Yalnız farkı kullanılır: temizlikçi ve tadilat gece içinde değişmez.
        static float ComfortNow(Game g)
        {
            int sum = 0;
            foreach (var (room, mod, amount) in VenueNumbers.Rooms(g.Venue.tier)) if (mod == Mod.Comfort && Rooms.Has(room) && !Building.IsFlooded(room)) sum += amount;
            foreach (var d in g.Venue.hall.items) if (ItemStats.Of(d.type)?.comfort != 0 && g.OutOfUse(d) == null) sum += Adds(d, Mod.Comfort);
            return sum;
        }

        /// Odanın katkısı, kart için: " Comfort +4." Yoksa boş.
        public static string Gain(RoomKind kind)
        {
            string text = "";
            foreach (var (room, mod, amount) in VenueNumbers.Rooms(Game.I?.Venue?.tier ?? 1)) if (room == kind) text += $" {mod.Name}\u00A0{Signed(amount)}.";
            return text;
        }

        internal static string Name(string type, int n) => Lang.T(Catalog.Get(type).name) + (n > 1 ? " x" + n : "");

        // ---------- toplamlar ----------
        /// Gecenin hesabının bugün kullanacağı sayı.
        public float Total(VenueValue v)
        {
            if (v.mod != null) return G.Value(v.mod);
            int seats = 0;
            foreach (var t in Tables()) if (t.open) seats += t.seats;
            return seats;
        }

        /// Değerin işe yaradığı en büyük sayı, üstü boşa gider. Sınırı yoksa null.
        int? Limit(VenueValue v) => v.mod == Mod.Appeal ? NightNumbers.AppealCeiling(G.Venue.tier) : v.mod == Mod.Comfort ? NightNumbers.ComfortCeiling : null;
        public bool Full(VenueValue v) => Limit(v) is { } most && Total(v) >= most;

        /// Paneldeki sayı. Appeal (#431) ve Comfort'un (#545) yanında sınırı da yazar.
        public string Shown(VenueValue v) => Number(Total(v)) + (Limit(v) is { } most ? $" / {most}" : "");

        /// Kapasite gecenin planından okunur: hangi masanın kaç yeri açıksa.
        List<GameTable> Tables() => G.Venue == null ? new() : G.Find<NightShift>()?.Plan().tables ?? new();

        /// Değerin nereden geldiği, büyükten küçüğe. Çarpanlar sona yazılır.
        public List<(string why, string amount)> Sources(VenueValue v)
        {
            var add = new List<(string why, float n)>();
            void Join(string why, float n) // aynı nedenler (iki temizlikçi, iki Hi-Lo) tek satır
            {
                int k = add.FindIndex(x => x.why == why);
                if (k < 0) add.Add((why, n)); else add[k] = (why, add[k].n + n);
            }
            var list = new List<(string, string)>();
            var times = new List<(string, string)>();
            if (v.mod == null)
            {
                foreach (var t in Tables()) if (t.open && t.seats > 0) Join((t.vip ? "VIP " : "") + HouseEdge.Of(t.type).name, t.seats);
            }
            else
                foreach (var l in G.Explain(v.mod))
                {
                    if (l.add != 0) Join(l.why, l.add);
                    if (l.times != 1) times.Add((l.why, "x" + Number(l.times)));
                }
            foreach (var (why, n) in add.OrderByDescending(a => Mathf.Abs(a.n))) list.Add((why, Signed(n)));
            list.AddRange(times);
            return list;
        }

        public static string Number(float v) => v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        public static string Signed(float v) => (v < 0 ? "−" : "+") + Number(Mathf.Abs(v));
    }
}
