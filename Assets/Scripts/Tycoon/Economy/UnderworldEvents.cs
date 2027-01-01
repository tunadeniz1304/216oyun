using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yeraltı kartları (OLAYLAR.md 7. grup). Sayıları Debt.cs başındaki DebtNumbers içinde.

    /// 7.1 Mahallenin çetesi harç ister: ödenir, pazarlık edilir ya da fedaiyle karşı çıkılır.
    public class GangEvent : CardEvent
    {
        public override string Id => "7.1";
        public override string Default => "resist";
        public override Urgency Urgency => Urgency.Urgent;
        public override float? Chance(string key) => key == "haggle" ? HaggleChance(G.Get(Stat.Reputation)) : null;
        public override StatChange[] Effects(string key) => key switch
        {
            "haggle" => new[] { Change(Stat.Cash, -Deal) },
            "resist" => new[] { Change(Stat.Heat, DebtNumbers.FightHeat), Loyalty(Guard, -DebtNumbers.FightLoyalty) },
            _ => None
        };
        public override string FailNote(string key) => key != "haggle" ? null :
            $"Price rises to {Lang.Money(AngryPrice)}" + (G.Cash < AngryPrice ? ". Your cash would go below zero" : "");
        public override int Cooldown => 7;
        public override bool CanHappen() => true;

        Staff Staff => G.Find<Staff>();
        Worker Guard
        {
            get
            {
                if (Staff != null)
                    foreach (var w in Staff.All)
                        if (w.Role == Role.Guard && !Staff.Watching(w)) return w; // ekran başındaki kavgaya koşamaz (#1235)
                return null;
            }
        }
        /// Pazarlık tutmadı: harç arttı, artık parası olmayan da kurtulamaz.
        bool angry;
        public override void Shown() => angry = false;

        int Asked => Mathf.RoundToInt(StaffEventTuning.ByTier(DebtNumbers.Protection, G.Venue.tier) * BossTribute.Factor(G));
        int AngryPrice => Mathf.RoundToInt(Asked * (1 + DebtNumbers.HaggleFine));
        int Price => angry ? AngryPrice : Asked;
        /// İtibar arttıkça pazarlık daha çok tutar.
        public static float HaggleChance(float reputation) => Mathf.Min(DebtNumbers.HaggleMost, DebtNumbers.Haggle + reputation * DebtNumbers.HagglePerReputation);

        /// Pazarlık tutarsa ödenen.
        int Deal => Asked / 2;

        public override string Fill(string text) => EventTexts.At(G.Venue.tier, text).Replace("{cost}", Lang.Money(Price));

        public override int Cost(string key) => key == "pay" ? Price : 0;
        public override bool OnCredit(string key) => key == "pay" && angry;

        public override string WhyNot(string key) => key switch
        {
            "haggle" when G.Cash < Deal => "Not enough cash",
            "resist" when Guard == null => NoGuard(G),
            _ => null
        };

        /// Salonda fedai yok: hiç yok mu ("needs" yazısı), yoksa tek fedai kameraların başında mı?
        internal static string NoGuard(Game g) => g.Find<Staff>()?.Has(Role.Guard) == true ? "Your bouncer is on camera duty" : "";

        public override Outcome Choose(string key)
        {
            if (key == "pay")
            {
                G.Find<MafiaRetaliation>()?.CoolHostility(1);
                return Outcome.Done;
            }
            if (key == "haggle")
            {
                if (G.Dice("haggle").NextDouble() >= HaggleChance(G.Get(Stat.Reputation)))
                {
                    angry = true;
                    return Outcome.Again;
                }
                G.Add(Stat.Cash, -Deal, Text.title);
                G.Find<MafiaRetaliation>()?.CoolHostility(1);
            }
            else if (key == "resist")
            {
                G.Add(Stat.Heat, DebtNumbers.FightHeat, "Fought the gang");
                Staff.AddLoyalty(Guard, -DebtNumbers.FightLoyalty);
                G.Find<MafiaRetaliation>()?.AddHostility(1);
            }
            return Outcome.Done;
        }
    }

    /// 7.2 Rıza'nın adamları. Taksit kaçınca ertesi sabah kesin gelirler, sıraya Debt koyar.
    /// Borç gününde ödenirken de bir sabah o geceki taksiti hatırlatmaya gelebilirler (#550); o zaman zarla seçilir.
    public class RizaEvent : CardEvent
    {
        public override string Id => "7.2";
        public override string Default => "wait";
        public override Urgency Urgency => Loan.misses > 0 ? Urgency.Urgent : Urgency.Normal;
        public override string Note(string key) => key == "wait" ? $"{Lang.Money(Extra)} more debt" :
            key == "bouncer" ? "Payment delayed" :
            key == "hand" ? $"Win: the {Lang.Money(Loan.owed)} debt is gone. Hands left: {HandsLeft}" : "One instalment";
        // el yalnız borç gecikmişken teklif edilir (#835)
        public override bool Hidden(string key) => key == "hand" && Loan.misses == 0;
        public override float? Chance(string key) => key == "hand" ? DebtNumbers.HandChance : null;
        public override string FailNote(string key) => key == "hand" ? $"Debt grows to {Lang.Money(Loan.owed + Growth)}" : null;
        int HandsLeft => Mathf.Max(0, DebtNumbers.Hands - (Debt?.Data.hands ?? 0));
        int Growth => Mathf.RoundToInt(Loan.owed * DebtNumbers.HandGrowth);
        public override StatChange[] Effects(string key) => key == "bouncer" ? new[]
        {
            Change(Stat.Heat, DebtNumbers.BrawlHeat), Change(Stat.Satisfaction, -DebtNumbers.BrawlSatisfaction)
        } : None;
        /// Gecikmede zar yok: aynı sabah iki kere gelmesinler.
        public override float Weight => Loan.misses > 0 ? 0 : 1;
        /// Bir borç boyunca en çok bir hatırlatma. Gecikmeyi beklemez: onu zar değil Debt getirir.
        public override int Cooldown => DebtNumbers.SharkNights + 1;
        public override bool Morning => true;

        Debt Debt => G.Find<Debt>();
        Loan Loan => Debt?.Data.shark ?? none;
        static readonly Loan none = new();

        /// Bu gece taksit istenmeyecekse hatırlatacak bir şey yoktur.
        public override bool CanHappen() => Loan.left > 0 && (Loan.misses > 0 || !Loan.grace);
        public override bool Prepare() => CanHappen();

        /// Ek süre borcu bu kadar büyütür.
        int Extra => Mathf.RoundToInt(Loan.owed * DebtNumbers.MoreTime);

        /// Neden geldikleri: geciken taksit mi, bu geceninki mi?
        public override string Intro(int times) => base.Intro(times) + (Loan.misses > 0 ? " It is late." : " It is due tonight.");
        public override string Fill(string text) => EventTexts.At(G.Venue.tier, text).Replace("{cost}", Lang.Money(Loan.Instalment));
        public override int Cost(string key) => key == "pay" ? Loan.Instalment : 0;
        public override string WhyNot(string key) =>
            key == "bouncer" && G.Find<Staff>()?.OnFloor(Role.Guard) != true ? GangEvent.NoGuard(G) :
            key == "hand" && HandsLeft == 0 ? "No more hands" : null;

        public override Outcome Choose(string key)
        {
            if (key == "pay")
            {
                // Bedel kartın adıyla düştü: geri konur, taksit anapara ve faiz satırlarıyla yazılır. Para bir kere çıkar.
                G.Add(Stat.Cash, Loan.Instalment, Text.title);
                bool early = Loan.misses == 0;
                Debt.Pay(Lender.Shark);
                if (early && Loan.left > 0) Loan.grace = true; // bu gecenin taksiti sabahtan ödendi
                return Outcome.Done;
            }
            if (key == "hand")
            {
                // sayaç borçla birlikte kayda girer: kaydı açmak aynı eli yeniden atmaz, hakkı da geri vermez
                if (G.Dice("riza hand " + Debt.Data.hands++).NextDouble() < DebtNumbers.HandChance)
                {
                    Debt.Forgive(Lender.Shark, Debt.ByHand);
                    return Outcome.Done;
                }
                Loan.owed += Growth; // süre tanınmaz: taksit bu gece büyümüş hâliyle istenir
                return Outcome.Failed;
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
        public override string Default => "refuse";
        /// Isı tavana yakınken eklenemeyen kısmı itibardan gider.
        int Shame => DebtNumbers.DirtyReputation(G.Get(Stat.Heat));
        public override StatChange[] Effects(string key)
        {
            if (key != "accept") return None;
            var list = new List<StatChange>
            {
                Change(Stat.Cash, StaffEventTuning.ByTier(DebtNumbers.Dirty, G.Venue.tier)),
                Change(Stat.Heat, Mathf.Min(DebtNumbers.DirtyHeat, 100 - G.Get(Stat.Heat))), Change(Stat.Trust, -DebtNumbers.DirtyTrust)
            };
            if (Shame > 0) list.Add(Change(Stat.Reputation, -Shame));
            return list.ToArray();
        }
        public override string Note(string key) => key == "accept" && Shame > 0 ? "The police already watch you, so people hear about it" : null;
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
            int shame = Shame; // ısı eklenmeden önce
            G.Add(Stat.Cash, StaffEventTuning.ByTier(DebtNumbers.Dirty, G.Venue.tier), Text.title);
            if (shame > 0) G.Add(Stat.Reputation, -shame, Text.title);
            G.Add(Stat.Heat, DebtNumbers.DirtyHeat, Text.title);
            G.Add(Stat.Trust, -DebtNumbers.DirtyTrust, Text.title);
            return Outcome.Done;
        }
    }
}
