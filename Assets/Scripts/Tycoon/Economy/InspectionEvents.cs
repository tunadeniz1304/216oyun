using UnityEngine;

namespace Casino.Tycoon
{
    /// Polis baskısının kartları (OLAYLAR.md 5. grup). Sayıları Heat.cs başındaki PoliceNumbers içinde.

    /// 5.3 Baskın söylentisi: erken kapat, Haydar'a öde ya da riske at. O gecenin baskın şansı gerçekten değişir.
    public class RumourEvent : CardEvent
    {
        public override string Id => "5.3";
        public override string Default => "risk";
        public override StatChange[] Effects(string key) => key == "pay" ? new[] { Change(Stat.Heat, -PoliceNumbers.BribeDrop(G)) } : None;
        public override string Note(string key) => key == "close" ? "End the night. No raid" :
            G.Night <= PoliceNumbers.SafeNights ? "No raid tonight" :
            $"Raid risk x{(key == "pay" ? PoliceNumbers.RumourPaid : PoliceNumbers.RumourTimes).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";
        public override int MinTier => 2;
        public override int Cooldown => 6;

        Police Police => G.Find<Police>();
        int Price => StaffEventTuning.ByTier(PoliceNumbers.Haydar, G.Venue.tier);

        /// Gündüz saat dünden kalmadır, ona yalnız gece bakılır.
        public override bool CanHappen() => Police?.CanRumour == true && (G.Phase != Phase.Night || G.Clock <= PoliceNumbers.RumourUntil);
        public override bool Prepare() => Police != null && G.Phase == Phase.Night && !Police.Raided;
        /// Necmi tehlike kadar kesin konuşur; aynı düzeyde yeniden gelince öteki cümleyi kurar.
        public override string Intro(int times) => Text.intros[PoliceNumbers.RumourLevel(G.Get(Stat.Heat)) + 3 * (times % 2)];

        /// Haber gerçektir: kart gelince şans artar.
        public override void Shown()
        {
            Police.Rumour(PoliceNumbers.RumourTimes);
            refused = null;
            owner.Changed -= Recheck;
            owner.Changed += Recheck;
        }
        /// Kart açıkken soygun başlarsa düğme de kapanır.
        void Recheck() { if (owner.Card?.what == this) owner.Recheck(); }

        /// Gecedeki "Close early" düğmesiyle aynı kural: soygun ya da baskın sürerken kapatmak cezayı silerdi (#642).
        public override string WhyNot(string key) => key == "close" ? G.Find<EarlyClose>()?.WhyNot() : null;

        /// Seçildiği an kapatılamadıysa nedeni.
        string refused;
        public override string Fill(string text) => refused != null && text == Text.Option("close").result ? $"The doors stay open. {refused}." : text;

        public override int Cost(string key) => key == "pay" ? Price : 0;

        public override Outcome Choose(string key)
        {
            if (key == "pay")
            {
                G.Add(Stat.Heat, -PoliceNumbers.BribeHeat(G), "Haydar looks away");
                Police.Rumour(PoliceNumbers.RumourPaid);
            }
            else if (key == "close")
            {
                refused = WhyNot(key); // kart açıldıktan sonra değişmiş olabilir
                if (refused != null) return Outcome.Again;
                Police.Rumour(0);
                owner.DropQueue(); // kapanan gecede sıradaki kart gelmez
                G.CloseEarly();
            }
            return Outcome.Done;
        }
    }

    /// 5.5 Vergi müfettişi sabah defterleri ister: muhasebeci düzeltmeyi dener (şansı yeteneğine bağlı, #1167; tutmazsa ceza iki kat, #1235), yoksa rüşvet ya da ceza.
    public class TaxEvent : CardEvent
    {
        public override string Id => "5.5";
        /// Süre dolarsa kârlı olan seçilir: acemi muhasebecinin defteri rüşvetten pahalıya gelir (#1235).
        public override string Default => Skill >= 3 ? "books" : "bribe";
        public override bool CanHappen() => PlayedLastNight || G.Report is { Profit: > 0 } r && r.night >= G.Venue.moved;
        public override float? Chance(string key) => key switch { "bribe" => PoliceNumbers.TaxBribeChance, "books" when Skill > 0 => PoliceNumbers.BooksChance(Skill), _ => null };
        public override string Note(string key) => key switch { "bribe" => "No extra Heat with an accountant", "books" when Skill > 0 => "A more skilled accountant has a better chance", _ => null };
        public override StatChange[] Effects(string key) => key == "bribe" && !PoliceNumbers.Hides(G)
            ? new[] { Change(Stat.Heat, PoliceNumbers.TaxBribeHeat) } : None;
        public override StatChange[] FailEffects(string key) => key switch
        {
            "bribe" => new[] { Change(Stat.Cash, -Fine), Change(Stat.Heat, PoliceNumbers.TaxRefusedHeat) },
            "books" => new[] { Change(Stat.Cash, -Fine * PoliceNumbers.BooksFine), Change(Stat.Heat, PoliceNumbers.BooksHeat) },
            _ => None
        };
        public override string FailNote(string key) => key switch { "bribe" => "Fine replaces bribe", "books" => "The fine is doubled", _ => null };
        public override int MinTier => 2;
        public override int Cooldown => 10;
        public override bool Morning => true;

        /// En yetenekli muhasebecinin yeteneği, muhasebeci yoksa 0.
        int Skill => G.Find<Staff>()?.Best(Role.Accountant) ?? 0;
        int Fine => StaffEventTuning.ByTier(PoliceNumbers.TaxFine, G.Venue.tier);

        public override int Cost(string key) => key switch
        {
            "bribe" => Mathf.RoundToInt(Fine * PoliceNumbers.TaxBribeShare),
            "fine" => Fine,
            _ => 0
        };

        public override string WhyNot(string key) => key == "books" && G.Find<Staff>()?.Has(Role.Accountant) != true ? "" : null;

        /// Defteri istenen yasal işletme: kapıdaki tabelanın sahibi (VenueDefs.about). Cephenin oda adı işletme adı değildir (#597).
        string Business => G.Venue.tier >= 3 ? "the seaside hotel" : "the nightclub";

        public override string Fill(string text) => text.Replace("{name}", Business);
        /// Ceza kaçmaz: parası yetmeyenin kasası eksiye düşer (#402).
        public override bool OnCredit(string key) => key == "fine";

        public override Outcome Choose(string key)
        {
            if (key == "books")
            {
                if (G.Dice("tax books").NextDouble() < PoliceNumbers.BooksChance(Skill)) return Outcome.Done;
                G.Add(Stat.Cash, -Fine * PoliceNumbers.BooksFine, Text.title);
                G.Add(Stat.Heat, PoliceNumbers.BooksHeat, "The books did not add up");
                return Outcome.Failed;
            }
            if (key != "bribe") return Outcome.Done;
            if (G.Dice("tax bribe").NextDouble() < PoliceNumbers.TaxBribeChance)
            {
                if (!PoliceNumbers.Hides(G)) G.Add(Stat.Heat, PoliceNumbers.TaxBribeHeat, "Bribed the inspector");
                return Outcome.Done;
            }
            G.Add(Stat.Cash, Cost("bribe") - Fine, Text.title); // zarfı geri iter, cezayı keser
            G.Add(Stat.Heat, PoliceNumbers.TaxRefusedHeat, "Tried to bribe the inspector");
            return Outcome.Failed;
        }
    }

    public partial class Events
    {
        /// Sırada bekleyen kartları atar; açık kart kalır. Gece erken kapanırken (5.3).
        internal void DropQueue() => queue.Clear();

        /// Cevap bekleyen kartın seçeneklerine yeniden bakar.
        internal void Recheck() { if (Card is { result: null }) Refresh(); }
    }
}
