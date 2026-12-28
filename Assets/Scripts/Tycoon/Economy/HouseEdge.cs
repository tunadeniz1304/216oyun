using System;

namespace Casino.Tycoon
{
    public static class RaiseNumbers
    {
        public const double StandChance = .5;
        public const int PayoutStep = 1;
        public static int Heat(int tier) => Math.Clamp(tier, 1, 3);
    }

    /// On bir oyunun hesabı: hangi kural kasaya yüz dolarda kaç dolar bırakır, oyuncu ne zaman ne kazanır.
    /// Masada kural seçilir, makinede geri ödeme yüzdesi ayarlanır. İkisi de eşyanın `rule` alanında durur, 0 = daha seçilmedi.
    public static class HouseEdge
    {
        /// natural: blackjack'te ilk iki kartı 21 olanın aldığı kat. Kazanç tablosunun son satırının yerine geçer. 0 = yok.
        public class Rule { public string name; public float edge, natural; }
        /// Kazanan bahsin kaç katını alır (pays), oyuncuların ne kadarı buna oynar (share).
        public class Win { public float share, pays; }

        public class GameInfo
        {
            public string key, name; public Rule[] rules; public int minPayout, maxPayout; public bool machine; public Win[] wins;
            /// İki el arası saniye ve bir eldeki bahsin cebe oranı.
            public float pace, stake;
            /// Şans düzeltmesinin yumuşaklığı. Büyük ödemesi seyrek olan oyunda uzun olmalı: kısa tutulursa aradaki her kayıp geri dağıtılır, kasaya pay kalmaz.
            public float leash = NightNumbers.Leash;
            /// Seçim yapılmamışsa geçerli kural ya da yüzde.
            public int start;
            /// En sert kural müşteriye olduğundan bu kadar daha pahalı gelir (#603): gerçek payı küçük oyunda da sertliğin bedeli olsun. Aradaki kural bu ek bedelin payına düşen kadarını taşır: pokerde Low rake'i ayıran budur (#641). 0 = yalnız payın kendisi sayılır.
            public float strict;
            /// Kendi kuralıyla oynanan makine (Tycoon/Venue/Machines.cs): bahis, bu elin kasa payı, makinedeki ayarın kasa payı, zar. Boşsa `wins` geçerli.
            public Func<int, float, float, Random, int> play;
        }

        internal static readonly GameInfo[] BuiltIn =
        {
            new() { key = "hilo", name = "Hi-Lo", pace = 2.4f, stake = .15f, start = 1, strict = .02f, rules = new Rule[] { new() { name = "Ties: bet back", edge = 0 }, new() { name = "Ties: house wins", edge = .05f } }, wins = W((.88f, 1), (.12f, 4)) },
            new() { key = "barbut", name = "Street craps", pace = 2.5f, stake = .13f, start = 0, rules = new Rule[] { new() { name = "On 7: half back", edge = 1 / 12f }, new() { name = "On 7: house wins", edge = 1 / 6f } }, wins = W((.85f, 1), (.15f, 4)) },
            new() { key = "fortune", name = "Wheel of fortune", pace = 2.4f, stake = .11f, start = 0, rules = new Rule[] { new() { name = "Kind wheel", edge = .1f }, new() { name = "Usual wheel", edge = .15f }, new() { name = "Greedy wheel", edge = .2f } }, wins = W((.5f, 1), (.35f, 3), (.15f, 9)) },
            new() { key = "roulette", name = "Roulette", pace = 1.3f, stake = .25f, start = 0, strict = .03f, rules = new Rule[] { new() { name = "One zero", edge = 1 / 37f }, new() { name = "Two zeros", edge = 2 / 38f } }, wins = W((.7f, 1), (.2f, 2), (.1f, 8)) },
            new() { key = "blackjack", name = "Blackjack", pace = 1.2f, stake = .3f, start = 1, strict = .05f, rules = new Rule[] { new() { name = "Pays 3 to 2", edge = .005f, natural = 1.5f }, new() { name = "Pays 6 to 5", edge = .02f, natural = 1.2f } }, wins = W((.97f, 1), (.03f, 1.5f)) },
            new() { key = "poker", name = "Poker", pace = 2f, stake = .12f, start = 1, strict = .04f, rules = new Rule[] { new() { name = "Low rake", edge = .03f }, new() { name = "Standard rake", edge = .05f }, new() { name = "High rake", edge = .08f } }, wins = W((.74f, 1), (.18f, 2), (.08f, 5)) },
            new() { key = "videopoker", name = "Video poker", pace = 1.2f, stake = .11f, leash = 60, start = 2, rules = new Rule[] { new() { name = "9/6 pay table", edge = .0047f }, new() { name = "8/5 pay table", edge = .0271f }, new() { name = "6/5 pay table", edge = .0501f } }, play = MachineGames.VideoPoker },
            new() { key = "slot", name = "Slots", machine = true, pace = 1, stake = .09f, minPayout = 85, maxPayout = 95, start = 90, wins = W((.6f, 2), (.3f, 5), (.1f, 20)) },
            new() { key = "rocket", name = "Rocket", machine = true, pace = 1.2f, stake = .14f, minPayout = 92, maxPayout = 97, start = 95, play = MachineGames.Rocket },
            new() { key = "mines", name = "Mines", machine = true, pace = 1.2f, stake = .13f, minPayout = 92, maxPayout = 97, start = 95, play = MachineGames.Minefield },
            new() { key = "plinko", name = "Plinko", pace = 3.9f, stake = .28f, leash = 60, start = 0, rules = new Rule[] { new() { name = "Fixed prizes", edge = MachineGames.PlinkoEdge } }, play = MachineGames.Plinko }, // tek kural: ayarı yok (#837)
        };
        public static GameInfo[] Games => GamePacks.Games;
        static Win[] W(params (float share, float pays)[] w) => Array.ConvertAll(w, x => new Win { share = x.share, pays = x.pays });

        /// Oyun değilse null.
        public static GameInfo Of(string type)
        {
            foreach (var game in Games) if (game.key == type) return game;
            return null;
        }
        /// Krupiye gereken oyunlar. Makinelerin ve çarkın başında kimse durmaz.
        public static bool NeedsDealer(string type) => type is "hilo" or "barbut" or "roulette" or "blackjack" or "poker" || GamePacks.Of(type)?.NeedsDealer == true;

        public static int RuleOf(ItemData d) { var g = Of(d.type); return d.rule <= 0 || d.rule > g.rules.Length ? g.start : d.rule - 1; }
        public static void SetRule(ItemData d, int index) => d.rule = index + 1;
        public static int PayoutOf(ItemData d) { var g = Of(d.type); return d.rule <= 0 ? g.start : Math.Clamp(d.rule, g.minPayout, g.maxPayout); }
        public static void SetPayout(ItemData d, int percent) { var g = Of(d.type); d.rule = Math.Clamp(percent, g.minPayout, g.maxPayout); }
        /// Aynı oyunun kuralını ya da yüzdesini verir. Zaten aynıysa (biri hiç seçilmemiş olsa da) dokunmaz.
        public static void CopyRule(ItemData from, ItemData to) { if (Edge(from) != Edge(to)) to.rule = from.rule; }
        /// Kasa payı: 0.05 = yüz dolarlık bahisten ortalama beş dolar kasada kalır.
        public static float Edge(ItemData d) { var g = Of(d.type); return g == null ? 0 : g.machine ? (100 - PayoutOf(d)) / 100f : g.rules[RuleOf(d)].edge; }

        // Kurallar yumuşaktan serte sıralı. Ayar geceye özgü çarpanları içermez.
        internal static float? NextRule(string type, float setting)
        {
            var game = Of(type);
            if (!game.machine)
            {
                foreach (var rule in game.rules) if (rule.edge > setting) return rule.edge;
                return null;
            }
            int payout = 100 - (int)Math.Round(setting * 100) - RaiseNumbers.PayoutStep;
            return payout < game.minPayout ? null : (100 - payout) / 100f;
        }

        /// Müşterinin hissettiği pay: keyif, güven ve masa seçimi buna bakar, kasanın kazancı değişmez. En yumuşak kuralda gerçek payın aynısı.
        /// Tek kurallı oyunda o kural en sert kuraldır: sertlik bedelinin tamamı eklenir (#965).
        public static float Felt(string type, float edge)
        {
            var g = Of(type); if (g == null || g.strict <= 0) return edge;
            float low = float.MaxValue, high = 0; foreach (var r in g.rules) { low = Math.Min(low, r.edge); high = Math.Max(high, r.edge); }
            float span = high - low;
            return edge + g.strict * (span <= 1e-5f ? 1 : Math.Clamp((edge - low) / span, 0, 1));
        }

        /// Büyük kazanç: bahsin en az dört katı, blackjack'te 21'in özel ödemesi (#694).
        public static bool Big(string type, int bet, int gain) => gain <= -bet * NightNumbers.BigWin || type == "blackjack" && gain < -bet;

        /// Tek el. Sonuç kasanın kazancı: kaybeden müşteri +bahis, kazanan müşteri -bahis × kat.
        /// rule: masadaki kuralın payı. edge ondan şans düzeltmesi ve krupiyenin becerisi kadar ayrılır.
        public static int Deal(GameInfo g, int bet, float edge, Random dice, float? rule = null, float? raisedSetting = null)
        {
            if (g.play != null) return g.play(bet, edge, raisedSetting ?? Setting(g, edge), dice);
            double pick = dice.NextDouble(); var w = g.wins[^1]; foreach (var x in g.wins) { if (pick < x.share) { w = x; break; } pick -= x.share; }
            if (w == g.wins[^1] && Array.Find(g.rules ?? Array.Empty<Rule>(), r => r.edge == (raisedSetting ?? Setting(g, rule ?? edge))) is { natural: > 0 } r)
            {
                // tam dolara yukarı yuvarlanır; kazanma şansı ödenen paraya göre hesaplanır ki kasanın payı değişmesin
                int won = (int)Math.Ceiling(bet * r.natural - .001f);
                return dice.NextDouble() < bet * (1 - edge) / (won + bet) ? -won : bet;
            }
            return dice.NextDouble() < (1 - edge) / (w.pays + 1) ? -bet * (int)w.pays : bet;
        }
        /// Bu paya en yakın ayarın payı.
        static float Setting(GameInfo g, float edge)
        {
            if (g.machine) return Math.Clamp(edge, (100 - g.maxPayout) / 100f, (100 - g.minPayout) / 100f);
            var best = g.rules[0]; foreach (var r in g.rules) if (Math.Abs(r.edge - edge) < Math.Abs(best.edge - edge)) best = r; return best.edge;
        }
    }
}
