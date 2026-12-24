using UnityEngine;

namespace Casino.Tycoon
{
    /// Yeraltı kartları (OLAYLAR.md 7. grup). Sayıları Debt.cs başındaki DebtNumbers içinde.

    /// 7.1 Mahallenin çetesi harç ister: ödenir, pazarlık edilir ya da fedaiyle karşı çıkılır.
    public class GangEvent : CardEvent
    {
        public override string Id => "7.1";
        public override int Cooldown => 7;

        Staff Staff => G.Find<Staff>();
        Worker Guard
        {
            get
            {
                if (Staff != null)
                    foreach (var w in Staff.All)
                        if (w.Role == Role.Guard) return w;
                return null;
            }
        }
        /// Pazarlık tutmadı: harç arttı, artık parası olmayan da kurtulamaz.
        bool angry;
        public override void Shown() => angry = false;

        int Asked => StaffEventTuning.ByTier(DebtNumbers.Protection, G.Venue.tier);
        int Price => angry ? Mathf.RoundToInt(Asked * (1 + DebtNumbers.HaggleFine)) : Asked;
        /// İtibar arttıkça pazarlık daha çok tutar.
        public static float HaggleChance(float reputation) => Mathf.Min(DebtNumbers.HaggleMost, DebtNumbers.Haggle + reputation * DebtNumbers.HagglePerReputation);

        /// Pazarlık tutarsa ödenen.
        int Deal => Asked / 2;

        public override string Fill(string text)
        {
            if (text == Text.Option("haggle").label) text += $" to pay {Lang.Money(Deal)}";
            return text.Replace("{cost}", Lang.Money(Price)).Replace("{odds}", Odds(HaggleChance(G.Get(Stat.Reputation))));
        }
        public override int Cost(string key) => key == "pay" ? Price : 0;
        public override bool OnCredit(string key) => key == "pay" && angry;

        public override string WhyNot(string key) => key switch
        {
            "haggle" when G.Cash < Deal => "Not enough cash",
            "resist" when Guard == null => "",
            _ => null
        };

        public override Outcome Choose(string key)
        {
            if (key == "haggle")
            {
                if (G.Dice("haggle").NextDouble() >= HaggleChance(G.Get(Stat.Reputation)))
                {
                    angry = true;
                    return Outcome.Again;
                }
                G.Add(Stat.Cash, -Deal, Text.title);
            }
            else if (key == "resist")
            {
                G.Add(Stat.Heat, DebtNumbers.FightHeat, "Fought the gang");
                Staff.AddLoyalty(Guard, -DebtNumbers.FightLoyalty);
            }
            return Outcome.Done;
        }
    }

    /// 7.2 Tefeci taksiti kaçınca Rıza'nın adamları ertesi sabah kapıdadır. Sıraya Debt koyar.
    public class RizaEvent : CardEvent
    {
        public override string Id => "7.2";
        public override float Weight => 0;
        public override bool Morning => true;

        Debt Debt => G.Find<Debt>();
        Loan Loan => Debt.Data.shark;

        public override bool CanHappen() => Debt != null && Loan.left > 0 && Loan.misses > 0;
        public override bool Prepare() => CanHappen();

        /// Ek süre borcu bu kadar büyütür.
        int Extra => Mathf.RoundToInt(Loan.owed * DebtNumbers.MoreTime);

        public override string Fill(string text) => text == Text.Option("wait").label ? $"{text}, {Lang.Money(Extra)} more debt" : text.Replace("{cost}", Lang.Money(Loan.Instalment));
        public override int Cost(string key) => key == "pay" ? Loan.Instalment : 0;
        public override string WhyNot(string key) => key == "bouncer" && G.Find<Staff>()?.Has(Role.Guard) != true ? "" : null;

        public override Outcome Choose(string key)
        {
            if (key == "pay")
            {
                // Bedel kartın adıyla düştü: geri konur, taksit anapara ve faiz satırlarıyla yazılır. Para bir kere çıkar.
                G.Add(Stat.Cash, Loan.Instalment, Text.title);
                Debt.Pay(Lender.Shark);
                return Outcome.Done;
            }

            // ertelemek de kovmak da kaçanları silmez: erteleme sonsuza gitmez
            Loan.grace = true;
            if (key == "wait") Loan.owed += Extra;
            else
            {
                G.Add(Stat.Heat, DebtNumbers.BrawlHeat, "Brawl at the door");
                G.Add(Stat.Satisfaction, -DebtNumbers.BrawlSatisfaction, "Brawl at the door");
                G.Count("fights");
            }
            return Outcome.Done;
        }
    }

    /// 7.3 Biri kasadan para geçirmek ister: çok para, çok ısı. Müşteri güveni düşükse daha sık gelir.
    public class DirtyMoneyEvent : CardEvent
    {
        public override string Id => "7.3";
        public override int MinTier => 2;
        public override int Cooldown => 6;
        public override float Weight => G.Trust switch
        {
            TrustLevel.Low => DebtNumbers.DirtyLowTrust,
            TrustLevel.Medium => DebtNumbers.DirtyMidTrust,
            _ => DebtNumbers.DirtyHighTrust
        };

        public override Outcome Choose(string key)
        {
            if (key != "accept") return Outcome.Done;
            G.Add(Stat.Cash, StaffEventTuning.ByTier(DebtNumbers.Dirty, G.Venue.tier), Text.title);
            G.Add(Stat.Heat, DebtNumbers.DirtyHeat, Text.title);
            G.Add(Stat.Trust, -DebtNumbers.DirtyTrust, Text.title);
            return Outcome.Done;
        }
    }
}
