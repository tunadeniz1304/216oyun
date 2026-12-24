using System.Linq;

namespace Casino.Tycoon
{
    /// Rakip kartları (OLAYLAR.md 8. grup). Sayıları Rivals.cs başındaki RivalNumbers içinde,
    /// günlerce süren etkileri Rivals kaydında.
    public abstract class RivalCard : CardEvent
    {
        protected Rivals Rivals => G.Find<Rivals>();
        protected int Price(int[] prices) => StaffEventTuning.ByTier(prices, G.Venue.tier);
        /// Biz mahallemizdeki rakipten çok kazanıyorsak bu kart daha sık gelir (D-15).
        protected float Envy =>
            Rivals != null && G.Venue != null && Rivals.OurWeek > Rivals.Of(VenueDefs.Of(G.Venue.tier).district).Week ? RivalNumbers.EnviedWeight : 1;

        public override bool CanHappen() => Rivals != null && G.Venue != null;
        /// Karşılık verince ne korunuyor? Görmezden gelmenin kaybı düğmenin üstünde yazar.
        protected string Loss(string text, float demand) =>
            text == Text.Option("ignore").label ? $"{text} ({Odds(1 - demand)} fewer guests tonight)" : text;
        public override bool Prepare() => CanHappen();
        /// Patronlar kapıya gelmez, arar.
        public override bool Phone => true;
    }

    /// 8.1 Kadife Kulüp fiyat indirdi: biz de indiririz, reklam veririz ya da sabotaj yaparız.
    public class PriceCutEvent : RivalCard
    {
        public override string Id => "8.1";
        public override int MinTier => 2;
        public override bool Morning => true;
        public override float Weight => Envy;

        public override int Cost(string key) =>
            key == "cut" ? Price(RivalNumbers.Cut) : key == "advertise" ? Price(RivalNumbers.Advertise) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "cut") Rivals.Data.cutNight = G.Night;
            else if (key == "advertise")
            {
                Rivals.Data.advertsUntil = G.Night + RivalNumbers.AdvertNights - 1;
                Rivals.Hit(District.Market, 0, RivalNumbers.AdvertAppeal);
            }
            else if (key == "sabotage")
            {
                G.Add(Stat.Heat, RivalNumbers.SabotageHeat, Text.title);
                Rivals.Hit(District.Market, RivalNumbers.SabotageReputation, RivalNumbers.SabotageAppeal);
            }
            return Outcome.Done;
        }
    }

    /// 8.2 Altın Saray "orası hileli" diyor.
    public class CheatRumourEvent : RivalCard
    {
        public override string Id => "8.2";
        public override int MinTier => 2;
        public override bool Morning => true;

        public override int Cost(string key) => key == "notice" ? Price(RivalNumbers.Notice) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "notice")
            {
                G.Add(Stat.Trust, RivalNumbers.NoticeTrust, Text.title);
                G.Find<Press>()?.Tell(NewsTexts.Notice);
            }
            else if (key == "rumour")
            {
                G.Add(Stat.Trust, RivalNumbers.RumourTrust, Text.title);
                Rivals.Hit(District.Coast, RivalNumbers.RumourReputation);
            }
            else
            {
                G.Add(Stat.Reputation, RivalNumbers.IgnoreReputation, Text.title);
                G.Add(Stat.Trust, RivalNumbers.IgnoreTrust, Text.title);
            }
            return Outcome.Done;
        }
    }

    /// 8.3 Kadife Kulüp en iyi krupiyemizi istiyor.
    public class PoachEvent : RivalCard
    {
        Worker who;

        public override string Id => "8.3";
        public override int MinTier => 2;
        public override bool Morning => true;
        public override float Weight => Envy;

        Staff Staff => G.Find<Staff>();
        /// Yeteneği en yüksek krupiye. Çırak ve acemi istenmez.
        Worker Best() => Staff?.All.Where(w => w.Role == Role.Dealer && !w.apprentice && w.skill >= RivalNumbers.PoachSkill)
            .OrderByDescending(w => w.skill).ThenBy(w => w.id).FirstOrDefault();

        public override bool CanHappen() => base.CanHappen() && Best() != null;
        public override bool Prepare()
        {
            who = Best();
            return base.CanHappen() && who != null;
        }

        public override string Fill(string text)
        {
            bool counter = text == Text.Option("counter").label; // zam düğmenin üstünde yazsın
            text = text.Replace("{name}", who.name);
            return counter ? $"{text} (+{Lang.Money(RaiseEvent.RaiseOf(who.wage))} a night)" : text;
        }

        public override Outcome Choose(string key)
        {
            if (key == "counter")
            {
                Staff.Raise(who, RaiseEvent.RaiseOf(who.wage));
                Staff.AddLoyalty(who, RivalNumbers.PoachLoyalty);
            }
            else if (key == "let")
            {
                Staff.Fire(who);
                Rivals.Hit(District.Market, 0, RivalNumbers.PoachAppeal);
            }
            else G.Add(Stat.Heat, RivalNumbers.ThreatHeat, Text.title);
            return Outcome.Done;
        }
    }

    /// 8.4 Haftanın iddiası: arayan, haftalık kazancı bizimkine en yakın rakibin patronu.
    public class WeekBetEvent : RivalCard
    {
        District rival;

        public override string Id => "8.4";
        int Stake => Price(RivalNumbers.Stake);
        Speaker Boss => BossOf(rival);
        public static Speaker BossOf(District d) => d switch { District.Harbor => Speaker.HarbourBoss, District.Market => Speaker.VelvetBoss, _ => Speaker.PalaceBoss };

        public override bool Prepare()
        {
            if (!CanHappen()) return false;
            rival = Rivals.Closest();
            return true;
        }

        public override string SpeakerName => EventTexts.Name(Boss);
        public override Look MakeFace() => EventFaces.Of(Boss);
        public override string Fill(string text)
        {
            bool accept = text == Text.Option("accept").label; // bahis düğmenin üstünde yazsın, kasadan şimdi düşmez
            text = text.Replace("{rival}", Rivals.Name(rival));
            return accept ? $"{text} ({Lang.Money(Stake)})" : text;
        }

        public override string WhyNot(string key) =>
            key != "accept" ? null : Rivals.Betting ? "One bet at a time" : G.Cash < Stake ? "Not enough cash" : null;

        public override Outcome Choose(string key)
        {
            if (key != "accept") return Outcome.Done;
            Rivals.TakeBet(rival, Stake);
            return Outcome.Later;
        }
    }

    /// 8.5 Liman Kahvesi bedava çay dağıtıyor.
    public class FreeTeaEvent : RivalCard
    {
        public override string Id => "8.5";
        public override bool Morning => true;
        public override bool CanHappen() => base.CanHappen() && G.Venue.tier <= RivalNumbers.TeaUntil;

        public override int Cost(string key) => key == "treat" ? Price(RivalNumbers.Treat) : 0;
        public override string Fill(string text) => Loss(text, RivalNumbers.TeaDemand);

        public override Outcome Choose(string key)
        {
            if (key == "ignore") Rivals.Data.teaNight = G.Night;
            return Outcome.Done;
        }
    }

    /// 8.7 Altın Saray gösteri gecesi yapıyor: bedava çayın kumarhanedeki karşılığı.
    public class RivalShowEvent : RivalCard
    {
        public override string Id => "8.7";
        public override int MinTier => RivalNumbers.ShowTier;
        public override bool Morning => true;
        public override bool CanHappen() => base.CanHappen() && G.Venue.tier >= MinTier;

        public override int Cost(string key) => key == "show" ? RivalNumbers.ShowCost : 0;
        public override string Fill(string text) => Loss(text, RivalNumbers.ShowDemand);

        public override Outcome Choose(string key)
        {
            if (key == "ignore") Rivals.Data.showNight = G.Night;
            return Outcome.Done;
        }
    }

    /// 8.6 Bir rakibi bu gece polis basacak: müşterileri sokakta kalır, polis de semtte olur. Kart gündüz gelir, gazete ertesi sabah yazar.
    public class RivalRaidEvent : RivalCard
    {
        District rival;

        public override string Id => "8.6";
        public override int MinTier => 2; // kahvehanenin arka odası bu kalabalığı da ısıyı da kaldırmaz
        public override bool Morning => true;
        public override bool Phone => false; // haberi personel verir

        public override bool Prepare()
        {
            if (!CanHappen()) return false;
            rival = Rivals.Closest();
            return true;
        }

        /// Kart kaydedilip yeniden sorulunca rakip ikinci kez cezalanmaz.
        public override void Shown()
        {
            if (Rivals.Data.raidNight == G.Night) return;
            Rivals.Data.raidNight = G.Night;
            Rivals.Data.raided = Rivals.Of(rival).key;
            Rivals.Hit(rival, RivalNumbers.RaidReputation);
        }

        public override string Fill(string text) => text.Replace("{rival}", Rivals.Name(rival));

        public override Outcome Choose(string key)
        {
            if (key != "open") return Outcome.Done;
            Rivals.Data.crowdNight = G.Night;
            G.Add(Stat.Heat, RivalNumbers.CrowdHeat, Text.title);
            return Outcome.Done;
        }
    }
}
