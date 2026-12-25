using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rakip kartları (OLAYLAR.md 8. grup). Sayıları Rivals.cs başındaki RivalNumbers içinde,
    /// günlerce süren etkileri Rivals kaydında.
    public abstract class RivalCard : CardEvent
    {
        protected Rivals Rivals => G.Find<Rivals>();
        protected int Price(int[] prices) => StaffEventTuning.ByTier(prices, G.Venue.tier);
        /// Oyuncunun bulunduğu mahalle (mekân yoksa Market).
        protected District Local => G.Venue != null ? VenueDefs.Of(G.Venue.tier).district : District.Market;
        /// Oyuncunun mahallesindeki rakibin patronu.
        protected Speaker LocalBoss => WeekBetEvent.BossOf(Local);
        /// Biz mahallemizdeki rakipten çok kazanıyorsak bu kart daha sık gelir (D-15).
        protected float Envy =>
            Rivals != null && G.Venue != null && Rivals.OurWeek > Rivals.Of(Local).Week ? RivalNumbers.EnviedWeight : 1;

        public override bool CanHappen() => Rivals != null && G.Venue != null;
        /// Karşılık verince ne korunuyor? Görmezden gelmenin kaybı düğmenin üstünde yazar.
        protected string Loss(string text, float demand) =>
            text == Text.Option("ignore").label ? $"{text} ({Odds(1 - demand)} fewer guests tonight)" : text;
        /// Düğmedeki işaretli etki: "+10", "-3". Sayı, Choose'un uyguladığı sabitin kendisidir.
        protected static string Signed(float amount) => Mathf.RoundToInt(amount).ToString("+0;-0", CultureInfo.InvariantCulture);
        /// "rival appeal -3": bölünmez boşlukla yazılır, satır sonu etkiyi ortadan ayırmasın.
        protected static string OnRival(string what, float amount) => $"rival\u00A0{what}\u00A0{Signed(amount)}";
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

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override int Cost(string key) =>
            key == "cut" ? Price(RivalNumbers.Cut) : key == "advertise" ? Price(RivalNumbers.Advertise) : 0;

        public override string Fill(string text)
        {
            if (text == Text.Option("cut").label)
                return $"{text} (+{Odds(RivalNumbers.CutDemand - 1)} guests tonight, tables keep {Odds(1 - RivalNumbers.CutEdge)} less)";
            if (text == Text.Option("advertise").label)
                return $"{text} ({RivalNumbers.AdvertNights} nights, +{Odds(RivalNumbers.AdvertDemand - 1)} guests, {OnRival("appeal", RivalNumbers.AdvertAppeal)})";
            if (text == Text.Option("sabotage").label)
                return $"{text} ({Signed(RivalNumbers.SabotageHeat)} heat, {OnRival("reputation", RivalNumbers.SabotageReputation)}, {OnRival("appeal", RivalNumbers.SabotageAppeal)})";
            return text.Replace("{rival}", Rivals.Name(Local));
        }

        public override Outcome Choose(string key)
        {
            if (key == "cut") Rivals.Data.cutNight = G.Night;
            else if (key == "advertise")
            {
                Rivals.Data.advertsUntil = G.Night + RivalNumbers.AdvertNights - 1;
                Rivals.Hit(Local, 0, RivalNumbers.AdvertAppeal);
            }
            else if (key == "sabotage")
            {
                G.Add(Stat.Heat, RivalNumbers.SabotageHeat, Text.title);
                Rivals.Hit(Local, RivalNumbers.SabotageReputation, RivalNumbers.SabotageAppeal);
            }
            return Outcome.Done;
        }
    }

    /// 8.2 Mahallemizdeki rakip "orası hileli" diyor.
    public class CheatRumourEvent : RivalCard
    {
        public override string Id => "8.2";
        public override int MinTier => 2;
        public override bool Morning => true;

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override int Cost(string key) => key == "notice" ? Price(RivalNumbers.Notice) : 0;

        public override string Fill(string text)
        {
            if (text == Text.Option("notice").label)
                return $"{text} ({Signed(RivalNumbers.NoticeTrust)} customer trust)";
            if (text == Text.Option("rumour").label)
                return $"{text} ({Signed(RivalNumbers.RumourTrust)} customer trust, {OnRival("reputation", RivalNumbers.RumourReputation)})";
            if (text == Text.Option("ignore").label)
                return $"{text} ({Signed(RivalNumbers.IgnoreReputation)} reputation, {Signed(RivalNumbers.IgnoreTrust)} customer trust)";
            return text;
        }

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
                Rivals.Hit(Local, RivalNumbers.RumourReputation);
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

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override string Fill(string text)
        {
            if (text == Text.Option("counter").label) // zam düğmenin üstünde yazsın
                return $"{text} (+{Lang.Money(RaiseEvent.RaiseOf(who.wage))} a night)";
            if (text == Text.Option("let").label) return $"{text} ({OnRival("appeal", RivalNumbers.PoachAppeal)})";
            if (text == Text.Option("threaten").label) return $"{text} ({Signed(RivalNumbers.ThreatHeat)} heat)";
            return text.Replace("{name}", who.name).Replace("{rival}", Rivals.Name(Local));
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
                Rivals.Hit(Local, 0, RivalNumbers.PoachAppeal);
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

        static readonly string[] MarketIntros =
        {
            "Evening, old friend, it is free tea down at Liman tonight! Come by the harbor if your room gets lonely.",
            "Kettle is on at the harbor again, and half your regulars are holding my glasses. Sweet, is it not?",
            "No hard feelings, kid, I just boil water. Your people head down to the harbor on their own.",
        };

        public override string Intro(int times) =>
            G.Venue is { tier: > 1 }
                ? (times <= 0 ? MarketIntros[0] : MarketIntros[1 + (times - 1) % (MarketIntros.Length - 1)])
                : base.Intro(times);

        public override string Fill(string text) =>
            G.Venue is { tier: > 1 } && text == Text.Option("ignore").result
                ? "Some chairs stay empty while the tea flows down at the harbor."
                : Loss(text, RivalNumbers.TeaDemand);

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

        public override string Fill(string text) =>
            text == Text.Option("open").label
                ? $"{text} (+{Odds(RivalNumbers.CrowdDemand - 1)} guests tonight, {Signed(RivalNumbers.CrowdHeat)} heat)"
                : text.Replace("{rival}", Rivals.Name(rival));

        public override Outcome Choose(string key)
        {
            if (key != "open") return Outcome.Done;
            Rivals.Data.crowdNight = G.Night;
            G.Add(Stat.Heat, RivalNumbers.CrowdHeat, Text.title);
            return Outcome.Done;
        }
    }
}
