using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Casino.Tycoon;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Casino.EditorTools
{
    /// Denge ölçümü (#343): dört bot 200'er oyun oynar, tablo Builds/denge klasörüne yazılır. Sonuçlar ve nasıl çalıştırılacağı docs/DENGE.md.
    /// Komut satırı: -executeMethod Casino.EditorTools.BalanceReport.Batch [-bot balanced] [-runs 200] [-first 0] [-only barbut] [-at 1: başladığı ve -only'nin geçerli olduğu mekân] [-nights 60] [-diary: tek oyunun gece gece defteri] [-level HotSummer] [-off parcels,steps,posters,moves: botun oynamayacağı sistemler] [-to ad: sonuç dosyasının eki]
    public static class BalanceReport
    {
        public const int Runs = 200;
        static readonly CultureInfo us = CultureInfo.InvariantCulture;

        [MenuItem("Casino/Denge Botu (hızlı, 20 oyun)")] static void Quick() => Menu(20);
        [MenuItem("Casino/Denge Botu (tam, 200 oyun)")] static void Full() => Menu(Runs);

        static void Menu(int runs)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Önce oyunu durdur: bot aynı oyunu kullanır."); return; }
            var text = new StringBuilder();
            try
            {
                foreach (var s in BotPlayer.Styles)
                {
                    var cards = new CardTally();
                    var list = Play(s, runs, 0, null, i => EditorUtility.DisplayCancelableProgressBar("Denge botu", $"{s.name}: {i} / {runs}", (float)i / runs), cards: cards);
                    if (list == null) return;
                    text.AppendLine(Table(s, list)).AppendLine(cards.Table());
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            Write("denge.md", text.ToString());
        }

        /// Komut satırı. Bir bot bitince satırı hemen yazılır: süre yetmezse kalanı -bot ile ayrı koşulur.
        public static void Batch()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name, string none) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : none;
            int runs = int.Parse(Arg("-runs", Runs.ToString())), first = int.Parse(Arg("-first", "0"));
            int at = int.Parse(Arg("-at", "1")), nights = int.Parse(Arg("-nights", Tuning.Nights.ToString()));
            string bot = Arg("-bot", null), only = Arg("-only", null), to = Arg("-to", "");
            var level = (Level)Enum.Parse(typeof(Level), Arg("-level", nameof(Level.Harbor)));
            BotPlayer.Off.Clear(); BotPlayer.Way = Arg("-way", null); BotPlayer.Tellers = int.Parse(Arg("-tellers", "0")); BotPlayer.Car = Arg("-car", null); BotPlayer.Club = Arg("-club", null); BotPlayer.Leases = Array.IndexOf(args, "-leases") >= 0 ? new() : null; BotPlayer.Cruises = Array.IndexOf(args, "-cruises") >= 0 ? new() : null; BotPlayer.Meals = Array.IndexOf(args, "-meals") >= 0 ? new() : null; BotPlayer.Packs = Array.IndexOf(args, "-packs") >= 0; BotPlayer.Worths = Array.IndexOf(args, "-worths") >= 0 ? new() : null; BotPlayer.Tables = new();
            BotPlayer.Off.UnionWith(Arg("-off", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            foreach (var s in BotPlayer.Styles)
            {
                if (bot != null && !bot.Split(',').Contains(s.key)) continue;
                if (Array.IndexOf(args, "-diary") >= 0)
                {
                    var player = new BotPlayer(s, first, nights, only) { diary = new StringBuilder(), level = level }.StartAt(at);
                    player.Play();
                    Write($"{s.key}_{first}{to}.txt", player.diary + $"gündüz {player.dayTime.Elapsed.TotalSeconds:0.0} sn (yer arama {player.findTime.Elapsed.TotalSeconds:0.0}), gece {player.nightTime.Elapsed.TotalSeconds:0.0} sn");
                    continue;
                }
                var time = Stopwatch.StartNew();
                var cards = new CardTally();
                var list = Play(s, runs, first, only, null, at, nights, cards, level);
                Write($"{s.key}{(only == null ? "" : "_" + only)}{(at == 1 ? "" : "_" + at)}{(level == Level.Harbor ? "" : "_" + level)}{to}.md", Table(s, list) + "\n" + cards.Table() + LeaseTable() + MealTable() + CruiseTable() + WorthTable() + TableTable() + $"\nSüre: {time.Elapsed.TotalSeconds:0} sn\n");
            }
        }

        /// Gemi gününün turistleri eve o gece ortalama ne kadar kazandırır (#940)? Şanstan arınmış, beklenen kazançtır. Yalnız -cruises ile dolar.
        static string CruiseTable()
        {
            if (BotPlayer.Cruises is not { Count: > 0 } all) return "";
            var text = new StringBuilder("\n| Mekân | Turist | Ölçüm | Gemisiz beklenen kazanç, gece | Fazladan, gece |\n| --- | --- | --- | --- | --- |\n");
            foreach (var g in all.GroupBy(x => (x.tier, x.guests)).OrderBy(g => g.Key))
                text.AppendLine($"| {g.Key.tier} | {g.Key.guests} | {g.Count()} | ${N(g.Average(x => x.without))} | ${N(g.Average(x => x.with - x.without))} |");
            all.Clear();
            return text.ToString();
        }

        static string PackName(string key) => Array.Find(ItemPacks.All, p => p.Key == key)?.EnglishName ?? key;
        /// Yeni eşya eve o gece ortalama ne kazandırır, bedelini kaç gecede çıkarır (#1010)? Şanstan arınmış, beklenen kazançtır. Yalnız -worths ile dolar.
        static string WorthTable()
        {
            if (BotPlayer.Worths is not { Count: > 0 } all) return "";
            var text = new StringBuilder("\n| Mekân | Eşya | Fiyat | Ölçüm | Eşyasız gece | Fazladan, gece | Bedelini kaç gecede çıkarır |\n| --- | --- | --- | --- | --- | --- | --- |\n");
            foreach (var g in all.GroupBy(x => (x.tier, x.type)).Select(g => (g.Key, price: g.Average(x => x.price), n: g.Count(), without: g.Average(x => x.without), more: g.Average(x => x.with - x.without))).OrderBy(x => x.Key.tier).ThenByDescending(x => x.more / Math.Max(1, x.price)))
                text.AppendLine($"| {g.Key.tier} | {PackName(g.Key.type)} | ${N(g.price)} | {g.n} | ${N(g.without)} | ${N(g.more)} | {(g.more <= 0 ? "-" : (g.price / g.more).ToString("0.0", us))} |");
            all.Clear();
            return text.ToString();
        }

        /// Aynı yere, aynı gece hangi oyun ne getirir (#1010)? Krupiye maaşı ve elektrik düşülmüştür. Yalnız -worths ile dolar.
        static string TableTable()
        {
            if (BotPlayer.Tables is not { Count: > 0 } all) return "";
            var text = new StringBuilder("\n| Mekân | Oyun | Fiyat | Ölçüm | Aynı yere konsa gecede | Bedelini kaç gecede çıkarır |\n| --- | --- | --- | --- | --- | --- |\n");
            foreach (var g in all.GroupBy(x => (x.tier, x.vip, x.type)).Select(g => (g.Key, price: g.Average(x => x.price), n: g.Count(), gain: g.Average(x => x.gain))).OrderBy(x => x.Key.tier).ThenBy(x => x.Key.vip).ThenByDescending(x => x.gain))
                text.AppendLine($"| {g.Key.tier}{(g.Key.vip ? ", VIP" : "")} | {HouseEdge.Of(g.Key.type).name} | ${N(g.price)} | {g.n} | ${N(g.gain)} | {(g.gain <= 0 ? "-" : (g.price / g.gain).ToString("0.0", us))} |");
            all.Clear();
            return text.ToString();
        }

        /// Kirada olan masa evi o gece ortalama ne kadar kazançtan eder (#938)? Yalnız -leases ile dolar.
        static string LeaseTable()
        {
            if (BotPlayer.Leases is not { Count: > 0 } all) return "";
            var text = new StringBuilder("\n| Mekân | Masa | Ölçüm | Kaybedilen kazanç, gece |\n| --- | --- | --- | --- |\n");
            foreach (var g in all.GroupBy(x => x.tier).OrderBy(g => g.Key))
            {
                text.AppendLine($"| {g.Key} | hepsi | {g.Count()} | ${g.Average(x => x.with - x.without):0} |");
                foreach (var t in g.GroupBy(x => x.type).OrderByDescending(t => t.Count())) text.AppendLine($"| {g.Key} | {t.Key} | {t.Count()} | ${t.Average(x => x.with - x.without):0} |");
            }
            all.Clear();
            return text.ToString();
        }

        /// Aynı gece mutfaklı ve mutfaksız ne kazandırdı (#1005)? Yalnız -meals ile dolar.
        static string MealTable()
        {
            if (BotPlayer.Meals is not { Count: > 0 } all) return "";
            string text = $"\n| Mutfak, aynı tohumlu {all.Count} gece | |\n| --- | --- |\n"
                + $"| Gecenin kazancı, mutfaksız ve mutfaklı | ${N(all.Average(x => x.without))} ve ${N(all.Average(x => x.with))} |\n"
                + $"| Yemekten gelen | ${N(all.Average(x => x.food))}, {all.Average(x => x.meals).ToString("0.0", us)} tabak |\n"
                + $"| Oynanan el, mutfaksız ve mutfaklı | {N(all.Average(x => x.handsWithout))} ve {N(all.Average(x => x.hands))} |\n";
            all.Clear();
            return text;
        }

        /// Tohumlar first'ten başlar, hep aynıdır. step true dönerse yarıda kesilir ve null döner.
        public static List<BotResult> Play(BotStyle style, int runs, int first = 0, string only = null, Func<int, bool> step = null, int at = 1, int nights = Tuning.Nights, CardTally cards = null, Level level = Level.Harbor)
        {
            var list = new List<BotResult>();
            for (int i = 0; i < runs; i++)
            {
                if (step?.Invoke(i) == true) return null;
                var player = new BotPlayer(style, first + i, nights, only) { level = level }.StartAt(at);
                if (cards != null) player.begin += cards.Watch;
                list.Add(player.Play());
            }
            return list;
        }

        static void Write(string file, string text)
        {
            Directory.CreateDirectory("Builds/denge");
            File.WriteAllText("Builds/denge/" + file, text);
            Debug.Log("DENGE " + file + "\n" + text);
        }

        // ---------- tablo ----------
        /// Salonda simgesi çıkan bütün anlık olaylar. Eksik kalırsa BalanceIconsTests söyler.
        public static readonly (string id, string name)[] Icons =
        {
            ("1.1", "sarhoş"), ("1.2", "kavga"), ("1.4", "kuyruk"), ("1.5", "çöp"), ("2.1", "bozuk makine"), ("2.2", "takılan çark"), ("2.5", "patlayan boru"),
            ("4.1", "hileci"), ("4.3", "soygun"), ("5.2", "tanınan polis"), ("6.2", "kapıda VIP"), ("6.3", "büyük ikramiye"),
        };
        static double Pick(IEnumerable<int> all, double at) { var l = all.OrderBy(x => x).ToList(); return l.Count == 0 ? double.NaN : l[Math.Min(l.Count - 1, (int)(at * l.Count))]; }
        static string N(double v) => double.IsNaN(v) ? "-" : v.ToString("#,0", us);
        static string Share(int n, int of) => "%" + (100.0 * n / Math.Max(1, of)).ToString("0", us);

        public static string Table(BotStyle s, List<BotResult> all)
        {
            var t = new StringBuilder(); int n = all.Count;
            t.AppendLine($"### {s.name} ({n} oyun)").AppendLine().AppendLine("| Ölçü | Sonuç |").AppendLine("| --- | --- |");
            void Row(string a, string b) => t.AppendLine($"| {a} | {b} |");
            if (all.Exists(r => r.packed > 0)) Row("Taşınırken kutulanan ve geri çıkan eşya (oyun başına)", $"{all.Average(r => r.packed):0} ve {all.Average(r => r.unpacked):0}");
            for (int v = 2; v <= 3; v++)
            {
                var got = all.Where(r => r.entered[v] > 0).Select(r => r.entered[v]).ToList();
                // hiç geçemeyen sonsuz sayılır: ortanca yalnız geçenlerin değil, bütün oyunların
                double middle = got.Count * 2 > n ? got.OrderBy(x => x).ElementAt(n / 2) : double.NaN;
                Row($"{v}. mekâna geçen", got.Count == 0 ? "%0" : $"{Share(got.Count, n)}, ortanca gece {N(middle)} (geçenlerde %10-%90: {N(Pick(got, .1))}-{N(Pick(got, .9))})");
            }
            // müşteri güvenini ve itibarı ne değiştirdi (#1010, #746, her mekânda itibar #1131)
            for (int v = 1; v <= 3; v++)
            {
                int nights = all.Sum(r => r.at[v]); string venue = v + "/";
                if (nights == 0) continue;
                string Why(Func<BotResult, Dictionary<string, float>> of) => string.Join(", ", all.SelectMany(r => of(r).Keys).Distinct().Where(k => k.StartsWith(venue)).Select(k => (k, by: all.Sum(r => of(r).GetValueOrDefault(k)) * 10 / nights)).OrderByDescending(x => Math.Abs(x.by)).Take(8).Select(x => $"{x.k[2..]} {x.by.ToString("+0.0;-0.0", us)}"));
                Row($"{v}. mekânda güveni değiştiren, 10 gecede", Why(r => r.faith));
                Row($"{v}. mekânda itibarı değiştiren, 10 gecede", Why(r => r.fame));
            }
            // sıradaki mekânı ne bekletti (#746, 1. mekân #1131)
            for (int v = 1; v <= 2; v++)
            {
                var here = all.Where(r => r.at[v] > 0).ToList(); string venue = v + "/";
                if (here.Count == 0) continue;
                Row($"{v}. mekânda eksik kalan şart, oyun başına gece", string.Join(", ", here.SelectMany(r => r.waits.Keys).Distinct().Where(k => k.StartsWith(venue)).OrderByDescending(k => here.Sum(r => r.waits.GetValueOrDefault(k))).Select(k => $"{k[2..]} {(here.Sum(r => r.waits.GetValueOrDefault(k)) / (double)here.Count).ToString("0.0", us)}")));
                foreach (var end in here.Where(r => r.entered[v + 1] == 0).GroupBy(r => (r.lastWait, r.ending)).OrderByDescending(x => x.Count()))
                    Row($"{v + 1}. mekâna geçemeden biten: {end.Key.ending}, son eksik {end.Key.lastWait}", $"{end.Count()} oyun, tohum {string.Join(" ", end.Select(r => r.seed))}");
            }
            foreach (var car in all.Where(r => r.car.car != RaffleCar.None).GroupBy(r => r.car.car).OrderBy(x => x.Key))
            {
                string One(IEnumerable<BotResult> some) => some.Any() ? $"{some.Count()} oyunda getirdiği ${N(some.Average(r => r.carTook))}" : "yok";
                int price = RaffleNumbers.Of(car.Key).price;
                Row($"Araba çekilişi, {car.Key} (${N(price)})", $"ortalama ${N(car.Average(r => r.carTook) - price)} kâr, hırsızların payı ${N(car.Average(r => r.carLost))}, {car.Average(r => r.carNights).ToString("0.0", us)} gece; tutan {One(car.Where(r => r.car.hit))}, tutmayan {One(car.Where(r => !r.car.hit))}");
            }
            var kings = all.Where(r => r.king > 0).Select(r => r.king).ToList();
            Row("Şehrin bir numarası olan", kings.Count == 0 ? "%0" : $"{Share(kings.Count, n)}, olanlarda ortanca gece {N(Pick(kings, .5))}");
            Row("60 geceyi bitiren", Share(all.Count(r => r.Finished), n));
            // hangi mekânda bitti: oyunun son mekânı, girilenlerin en büyüğü
            int Lost(int v) => all.Count(r => r.ending == Police.Ending && Array.FindLastIndex(r.entered, x => x > 0) == v);
            Row("Baskınla biten", $"{Share(all.Count(r => r.ending == Police.Ending), n)} (1. mekânda {Share(Lost(1), n)}, 2. mekânda {Share(Lost(2), n)}, 3. mekânda {Share(Lost(3), n)})");
            Row("Baskınla bitenlerde kasa, ortanca", "$" + N(Pick(all.Where(r => r.ending == Police.Ending).Select(r => r.cash), .5)));
            Row("Hacizle biten (iflas)", Share(all.Count(r => r.ending == Debt.Ending), n));
            Row("Oyun başına erken kapatılan gece", all.Average(r => r.early).ToString("0.0", us));
            Row("Oyun başına baskın", all.Average(r => r.raids).ToString("0.0", us));
            // salondaki simgeler; aynı üç küçük iş: kuyruk (1.4), çöp (1.5), hileci (4.1)
            string Count(int tier, int per, params string[] ids) => (all.Sum(r => r.icons.Where(x => (tier == 0 || x.Key[0] == '0' + tier) && (ids.Length == 0 || ids.Contains(x.Key[2..]))).Sum(x => x.Value)) / (double)per).ToString("0.00", us);
            Row("Oyun başına simge", $"{Count(0, n)} (kuyruk {Count(0, n, "1.4")}, çöp {Count(0, n, "1.5")}, hileci {Count(0, n, "4.1")})");
            foreach (var (id, name) in Icons) Row($"Oyun başına simge, {id} {name}", Count(0, n, id));
            for (int v = 1; v <= 3; v++) if (all.Sum(r => r.at[v]) is var at && at > 0) Row($"Gece başına simge, {v}. mekân", $"kuyruk {Count(v, at, "1.4")}, çöp {Count(v, at, "1.5")}, hileci {Count(v, at, "4.1")}");
            for (int v = 1; v <= 3; v++) { int nights = all.Sum(r => r.at[v]); Row($"Gece başına kâr, {v}. mekân", nights == 0 ? "-" : "$" + N(all.Sum(r => (long)r.profit[v]) / (double)nights));
                if (nights > 0) Row($"Gece başına müşteri, {v}. mekân", $"{N(all.Sum(r => r.guests[v]) / (double)nights)} (Appeal {N(all.Sum(r => (double)r.appeal[v]) / nights)})"); }
            int casino = all.Sum(r => r.at[3]), whales = all.Sum(r => r.whales);
            if (casino > 0)
            {
                Row("Kumarhanede sahneli gece", Share(all.Sum(r => r.shows), casino));
                Row("Kumarhanede balinalı gece", Share(whales, casino) + (whales > 0 ? $", balina başına kasaya ${N(all.Sum(r => (long)r.whaleTake) / (double)whales)}" : ""));
                int stars = all.Sum(r => r.stars); var wide = all.Where(r => r.wider > 0).Select(r => r.wider).ToList();
                Row("Ünlü şarkıcı, oyun başına", (stars / (double)n).ToString("0.0", us) + (stars > 0 ? $", gecesi başına bilet ${N(all.Sum(r => (long)r.tickets) / (double)stars)}" : ""));
                // Gala gecesi ve geç hedef istatistikleri
                int galas = all.Sum(r => r.galas);
                Row("Gala gecesi, oyun başına", (galas / (double)n).ToString("0.0", us) + (galas > 0 ? $", gecesi başına giriş ${N(all.Sum(r => (long)r.galaCover) / (double)galas)}, yapan {Share(all.Count(r => r.galas > 0), n)}" : ""));
                Row("Gala gecesi (son 15 gece)", $"yapan {Share(all.Count(r => r.galasLast15 > 0), n)}, oyun başına {all.Average(r => r.galasLast15).ToString("0.0", us)}");
                Row("Geç hedef (son 15 gece)", $"açılan {Share(all.Count(r => r.lateActive), n)}, bitiren {Share(all.Count(r => r.lateLast15 > 0), n)}, oyun başına {all.Average(r => r.lateLast15).ToString("0.0", us)} (toplam {all.Average(r => r.lateSteps).ToString("0.0", us)})");
                Row("Salonu genişleten", Share(wide.Count, n) + (wide.Count > 0 ? $", ortanca gece {N(Pick(wide, .5))}" : ""));
                foreach (var key in new[] { Goals.StayFirst, Goals.ThreeWhales, Goals.EveryRoom }) Row("Hedef: " + Goals.Of(key).text, Share(all.Count(r => r.goals.Contains(key)), n));
            }
            foreach (var key in all.SelectMany(r => r.grown.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal))
                Row($"{key[0]}. mekânda {key[2..]}", $"{Share(all.Count(r => r.grown.ContainsKey(key)), n)}, ortanca gece {N(Pick(all.Where(r => r.grown.ContainsKey(key)).Select(r => r.grown[key]), .5))}");
            foreach (var key in all.SelectMany(r => r.played.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal))
                Row($"Oyun başına {key}", all.Average(r => r.played.GetValueOrDefault(key)).ToString("0.0", us));
            Row("Son kasa, ortanca (%10-%90)", $"${N(Pick(all.Select(r => r.cash), .5))} (${N(Pick(all.Select(r => r.cash), .1))} - ${N(Pick(all.Select(r => r.cash), .9))})");
            Row("Bittiği gece, ortanca", N(Pick(all.Select(r => r.nights), .5)));
            Row("Sonda itibar / ısı / güven", $"{all.Average(r => r.reputation):0} / {all.Average(r => r.heat):0} / {all.Average(r => r.trust):0}");
            Row("Güven, gece 15 / 30 / 45 / 60 (ortanca, %10-%90)", string.Join(" / ", new[] { 15, 30, 45, 60 }.Select(k => all.Where(r => r.curve.Count >= k).Select(r => (int)Math.Round(r.curve[k - 1].trust)).ToList()).Select(x => x.Count > 0 ? $"{N(Pick(x, .5))} ({N(Pick(x, .1))}-{N(Pick(x, .9))})" : "-")));
            Row("Sonda güven 34 altı / 95 ve üstü", $"{Share(all.Count(r => r.trust < Tuning.TrustLow), n)} / {Share(all.Count(r => r.trust >= 95), n)}");
            foreach (var tier in all.SelectMany(r => r.bought.Keys).Distinct().GroupBy(k => k[0]).OrderBy(x => x.Key))
                Row($"{tier.Key}. mekânda alınan yeni eşya ve oyun", string.Join(", ", tier.Select(k => (k, n: all.Count(r => r.bought.ContainsKey(k)))).OrderByDescending(x => x.n).ThenBy(x => x.k, StringComparer.Ordinal).Select(x => $"{PackName(x.k[2..])} {Share(x.n, n)}")));
            t.AppendLine().AppendLine("| Mekân | Oyun | Masa-gece | Masa başına gece geliri | Fiyatını kaç gecede çıkarır | Mekândaki oyun kazancının payı |").AppendLine("| --- | --- | --- | --- | --- | --- |");
            var games = new SortedDictionary<string, (long take, long nights, long price)>(StringComparer.Ordinal);
            foreach (var r in all) foreach (var (k, v) in r.games) { games.TryGetValue(k, out var x); games[k] = (x.take + v.take, x.nights + v.nights, x.price + v.price); }
            foreach (var (k, v) in games)
            {
                double each = v.take / (double)v.nights; // maaş ve elektrik düşülmeden
                t.AppendLine($"| {k[0]} | {HouseEdge.Of(k[2..]).name} | {N(v.nights)} | ${N(each)} | {(each <= 0 ? "-" : (v.price / (double)v.nights / each).ToString("0.0", us))} | %{100.0 * v.take / Math.Max(1, games.Where(x => x.Key[0] == k[0]).Sum(x => x.Value.take)):0} |");
            }
            return t.ToString();
        }
    }

    /// Hangi kart kaç oyunda geldi (#499)? Oyunu izler, hiçbir şeyi değiştirmez.
    public class CardTally
    {
        /// Oyunun son bölümü: bu geceden sonrası ayrı sayılır.
        const int Late = Tycoon.Events.LateFrom;

        class Row { public string title; public int games, times, open, nights; }
        readonly SortedDictionary<string, Row> rows = new(StringComparer.Ordinal);
        int games, early, late, earlyNights, lateNights;

        /// Yeni oyunu izlemeye başlar.
        public void Watch(Game g)
        {
            games++;
            var events = g.Find<Tycoon.Events>();
            HashSet<string> came = new(), could = new();
            OpenCard last = null;
            foreach (var card in Cards(events)) RowOf(card);
            events.Changed += () =>
            {
                if (events.Card == null || events.Card == last) return;
                last = events.Card;
                var row = RowOf(last.what); // metni EventTexts'te olmayan kart da sayılır (whale.lucky, #1365)
                row.times++;
                if (came.Add(last.what.Id)) row.games++;
                if (could.Add(last.what.Id)) row.open++; // şartı gece içinde tutan kart (6.6)
                if (g.Night > Late) late++; else early++;
            };
            // şart kapılar açılınca sorulur: o gün gelebilir miydi?
            g.PhaseChanged += () =>
            {
                if (g.Phase != Phase.Night) return;
                if (g.Night > Late) lateNights++; else earlyNights++;
                foreach (var card in Cards(events))
                {
                    if (g.Venue.tier < card.MinTier || !card.CanHappen()) continue;
                    rows[card.Id].nights++;
                    if (could.Add(card.Id)) rows[card.Id].open++;
                }
            };
        }

        Row RowOf(CardEvent card)
        {
            if (!rows.TryGetValue(card.Id, out var row)) rows[card.Id] = row = new Row { title = card.Text.title };
            return row;
        }

        static IEnumerable<CardEvent> Cards(Tycoon.Events events) => EventTexts.All.Select(t => events.Find(t.id)).OfType<CardEvent>();

        public string Table()
        {
            string Share(int n) => "%" + (100.0 * n / Math.Max(1, games)).ToString("0", CultureInfo.InvariantCulture);
            string Each(int n, int of) => (n / (double)Math.Max(1, of)).ToString("0.00", CultureInfo.InvariantCulture);
            var t = new StringBuilder();
            t.AppendLine($"Gece başına kart: {Late}. geceye kadar {Each(early, earlyNights)}, sonra {Each(late, lateNights)}").AppendLine();
            t.AppendLine("| Kart | Geldiği oyun | Şartı tutan oyun | Oyun başına kaç kez | Şartı tutan gece, oyun başına |").AppendLine("| --- | --- | --- | --- | --- |");
            foreach (var (id, r) in rows) t.AppendLine($"| {id} {r.title} | {Share(r.games)} | {Share(r.open)} | {Each(r.times, games)} | {Each(r.nights, games)} |");
            return t.ToString();
        }
    }
}
