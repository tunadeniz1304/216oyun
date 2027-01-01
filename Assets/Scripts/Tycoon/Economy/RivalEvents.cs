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

        /// Binası bizim olan rakip artık aramaz (#848).
        public override bool CanHappen() => Rivals != null && G.Venue != null && !Rivals.Gone(Caller);
        /// Düğmedeki işaretli etki: "+10", "-3". Sayı, Choose'un uyguladığı sabitin kendisidir.
        protected static string Signed(float amount) => Mathf.RoundToInt(amount).ToString("+0;-0", CultureInfo.InvariantCulture);
        /// "rival appeal -3": bölünmez boşlukla yazılır, satır sonu etkiyi ortadan ayırmasın.
        protected static string OnRival(string what, float amount) => $"rival\u00A0{what}\u00A0{Signed(amount)}";
        public override bool Prepare() => CanHappen();

        /// Kartı açan patronun mahallesi.
        protected virtual District Caller => Local;
        /// İlk cümle rakibin tavrını söyler, son cümle yakında ona geçen krupiyemizi anar (#840). Soğuk rakip her zamanki gibi konuşur.
        public override string Intro(int times) => Greet(base.Intro(times), times);
        protected string Greet(string line, int times, bool gossip = true)
        {
            if (Rivals?.Of(Caller) is not { } r) return line;
            string first = EventTexts.Greeting(Caller, r.Feeling, times), name = gossip ? Rivals.Gossip(Caller, times) : null;
            return (first == null ? "" : first + " ") + line + (name == null ? "" : " " + EventTexts.Gossip(name, times));
        }
        /// Patronlar kapıya gelmez, arar.
        public override bool Phone => true;
    }

    /// 8.1 Kadife Kulüp fiyat indirdi: biz de indiririz, reklam veririz ya da sabotaj yaparız.
    public class PriceCutEvent : RivalCard
    {
        public override string Id => "8.1";
        public override string Default => "sabotage";
        public override int MinTier => 2;
        public override bool Morning => true;
        public override float Weight => Envy;

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override int Cost(string key) =>
            key == "cut" ? Price(RivalNumbers.Cut) : key == "advertise" ? Price(RivalNumbers.Advertise) : 0;

        public override string Fill(string text) => text.Replace("{rival}", Rivals.Name(Local));
        public override StatChange[] Effects(string key) => key == "sabotage" ? new[] { Change(Stat.Heat, RivalNumbers.SabotageHeat) } : None;
        public override string Note(string key) => key switch
        {
            "cut" => $"{Forecast(ref Rivals.Data.cutNight, 0, G.Night, RivalNumbers.CutDemand)}. Tables keep {Odds(1 - RivalNumbers.CutEdge)} less",
            "advertise" => $"{Forecast(ref Rivals.Data.advertsUntil, Rivals.Data.advertsUntil, AdvertEnd, RivalNumbers.AdvertDemand)}. {RivalNumbers.AdvertNights} nights, {OnRival("appeal", RivalNumbers.AdvertAppeal)}",
            "sabotage" => $"{OnRival("reputation", RivalNumbers.SabotageReputation)}, {OnRival("appeal", RivalNumbers.SabotageAppeal)}",
            _ => null
        };
        int AdvertEnd => G.Night + RivalNumbers.AdvertNights - 1;

        public override Outcome Choose(string key)
        {
            if (key == "cut") Rivals.Data.cutNight = G.Night;
            else if (key == "advertise")
            {
                Rivals.Data.advertsUntil = AdvertEnd;
                Rivals.Hit(Local, 0, RivalNumbers.AdvertAppeal);
            }
            else if (key == "sabotage")
            {
                G.Add(Stat.Heat, RivalNumbers.SabotageHeat, Text.title);
                Rivals.Hit(Local, RivalNumbers.SabotageReputation, RivalNumbers.SabotageAppeal);
                Rivals.Remember(Local, false);
            }
            return Outcome.Done;
        }
    }

    /// 8.2 Mahallemizdeki rakip "orası hileli" diyor.
    public class CheatRumourEvent : RivalCard
    {
        public override string Id => "8.2";
        public override string Default => "ignore";
        public override bool CanHappen() => base.CanHappen() && PlayedLastNight &&
            G.Venue.hall.items.Exists(d => HouseEdge.Of(d.type) != null && G.OutOfUse(d) == null);
        public override bool Prepare() => base.CanHappen();
        public override int MinTier => 2;
        public override bool Morning => true;

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override int Cost(string key) => key == "notice" ? Price(RivalNumbers.Notice) : 0;
        public override string Fill(string text) => text.Replace("{rival}", Rivals.Name(Local));
        public override float? Chance(string key) => key == "prove" ? RivalNumbers.ProveChance(G.Get(Stat.Trust)) : null;
        public override StatChange[] FailEffects(string key) => key == "prove" ? new[] { Change(Stat.Reputation, RivalNumbers.ProveShame) } : None;

        public override StatChange[] Effects(string key) => key switch
        {
            "notice" => new[] { Change(Stat.Trust, RivalNumbers.NoticeTrust) },
            "rumour" => new[] { Change(Stat.Reputation, RivalNumbers.RumourShame), Change(Stat.Trust, RivalNumbers.RumourTrust) },
            "prove" => None,
            _ => new[] { Change(Stat.Trust, RivalNumbers.IgnoreTrust) }
        };
        public override string Note(string key) => key switch
        {
            "rumour" => OnRival("reputation", RivalNumbers.RumourReputation),
            "prove" => OnRival("reputation", RivalNumbers.ProveReputation),
            _ => null
        };

        public override Outcome Choose(string key)
        {
            if (key == "notice")
            {
                G.Add(Stat.Trust, RivalNumbers.NoticeTrust, Text.title);
                G.Find<Press>()?.Tell(NewsTexts.Notice);
            }
            else if (key == "rumour")
            {
                G.Add(Stat.Reputation, RivalNumbers.RumourShame, Text.title);
                G.Add(Stat.Trust, RivalNumbers.RumourTrust, Text.title);
                Rivals.Hit(Local, RivalNumbers.RumourReputation);
                Rivals.Remember(Local, false);
            }
            else if (key == "prove")
            {
                if (G.Dice("prove").NextDouble() >= RivalNumbers.ProveChance(G.Get(Stat.Trust)))
                {
                    G.Add(Stat.Reputation, RivalNumbers.ProveShame, Text.title);
                    return Outcome.Failed;
                }
                Rivals.Hit(Local, RivalNumbers.ProveReputation);
            }
            else G.Add(Stat.Trust, RivalNumbers.IgnoreTrust, Text.title);
            return Outcome.Done;
        }
    }

    /// 8.3 Kadife Kulüp en iyi krupiyemizi istiyor.
    public class PoachEvent : RivalCard
    {
        Worker who;

        public override string Id => "8.3";
        public override string Default => "let";
        public override int MinTier => 2;
        public override bool Morning => true;
        public override float Weight => Envy;

        Staff Staff => G.Find<Staff>();
        /// Yeteneği en yüksek krupiye. Çırak ve acemi istenmez.
        Worker Best() => Staff?.All.Where(w => w.Role == Role.Dealer && !w.apprentice && w.skill >= RivalNumbers.PoachSkill)
            .OrderByDescending(w => w.skill).ThenBy(w => w.id).FirstOrDefault();

        public const string FiredIntro = " {fired} works for us now and likes the pay.";
        public override string Intro(int times)
        {
            // yalnız gerçekten bu rakibe geçen krupiye anılır: garson da bir gün çalışan da oraya geçmez (#1168)
            var there = Rivals?.DealersAt(Local);
            var former = there == null ? null : Staff?.Data.fired?.FindAll(x => there.Exists(w => w.name == x.name));
            return RememberedName.Pick(former, times) is { } name
                ? Greet(Text.Intro(times) + FiredIntro.Replace("{fired}", name), times, false) : base.Intro(times);
        }

        public override bool CanHappen() => base.CanHappen() && Best() != null;
        public override bool Prepare()
        {
            who = Best();
            return base.CanHappen() && who != null;
        }

        public override string SpeakerName => EventTexts.Name(LocalBoss);
        public override Look MakeFace() => EventFaces.Of(LocalBoss);

        public override string Fill(string text) => text.Replace("{name}", who.name).Replace("{rival}", Rivals.Name(Local));
        public override StatChange[] Effects(string key) => key switch
        {
            "counter" => new[] { Loyalty(who, RivalNumbers.PoachLoyalty) },
            "threaten" => new[] { Change(Stat.Heat, RivalNumbers.ThreatHeat) },
            _ => None
        };
        public override string Note(string key) => key == "counter" ? RaiseEvent.RaiseNote(who.wage) :
            key == "let" ? OnRival("appeal", RivalNumbers.PoachAppeal) + (Staff.MatesNote(who) is { } mates ? ". " + mates : "") : null;

        public override Outcome Choose(string key)
        {
            if (key == "counter")
            {
                Staff.Raise(who, RaiseEvent.RaiseOf(who.wage));
                Staff.AddLoyalty(who, RivalNumbers.PoachLoyalty);
            }
            else if (key == "let")
            {
                Staff.Remove(who);
                Rivals.Hit(Local, 0, RivalNumbers.PoachAppeal);
                Rivals.TakeIn(who);
                Rivals.Remember(Local, true);
            }
            else
            {
                G.Add(Stat.Heat, RivalNumbers.ThreatHeat, Text.title);
                Rivals.Remember(Local, false);
            }
            return Outcome.Done;
        }
    }

    /// 8.8 Mahallemizdeki rakibin krupiyesi ayartılabilir (#939). Haberi personel getirir. Tutan da tutmayan da rakibi düşman eder.
    public class StarDealerEvent : RivalCard
    {
        public override string Id => "8.8";
        public override string Default => "leave";
        public override int MinTier => 2;
        public override int Cooldown => 14;
        public override float Weight => .6f; // seyrek gelir
        public override bool Morning => true;
        public override bool Phone => false;
        public override string Intro(int times) => Text.Intro(times);

        Staff Staff => G.Find<Staff>();
        RivalState Star => Rivals.StarOf(Local);
        string asked; // kartta adı geçen: o gidince rakibin krupiyesi başkasıdır, sonuç yazısı yine bunu anlatır
        public override void Shown() => asked = Star.dealer;

        /// Krupiye alacak yer yoksa sorulmaz.
        public override bool CanHappen() => base.CanHappen() && Staff != null && Staff.WhyLocked(Role.Dealer) == null;

        public override string Fill(string text) => text.Replace("{name}", asked ?? Star.dealer).Replace("{rival}", Rivals.Name(Local));
        public override int Cost(string key) => key == "wage" ? Price(RivalNumbers.StarSign) : key == "quiet" ? Price(RivalNumbers.StarQuiet) : 0;
        public override float? Chance(string key) => key == "quiet" ? RivalNumbers.StarChance : null;

        int Wage(string key) { int wage = StaffTuning.Wage(Role.Dealer, Star.skill, G.Venue.tier); return key == "wage" ? wage + RaiseEvent.RaiseOf(wage) : wage; }
        static int Loyal(string key) => key == "wage" ? RivalNumbers.StarLoyalty : RivalNumbers.StarQuietLoyalty;
        public override string Note(string key) => key == "leave" ? null :
            $"Dealer: skill {Star.skill}, loyalty {Loyal(key)}, {Lang.Money(Wage(key))} a night. {OnRival("reputation", RivalNumbers.StarReputation)}, {OnRival("appeal", RivalNumbers.StarAppeal)}";
        public override string FailNote(string key) => key == "quiet" ? "Money returned" : null;

        public override Outcome Choose(string key)
        {
            if (key == "leave") return Outcome.Done;
            Rivals.Remember(Local, false);
            if (key == "quiet" && G.Dice("star offer").NextDouble() >= RivalNumbers.StarChance)
            {
                G.Add(Stat.Cash, Cost(key), Text.title);
                return Outcome.Failed;
            }
            var star = Star;
            Staff.TakeStar(star.dealer, star.face, star.skill, Loyal(key), key == "wage" ? Wage("wage") - Wage("quiet") : 0);
            Rivals.LoseStar(Local);
            return Outcome.Done;
        }
    }

    /// 8.4 Haftanın iddiası: arayan, haftalık kazancı bizimkine en yakın rakibin patronu.
    public class WeekBetEvent : RivalCard
    {
        District rival;

        public override string Id => "8.4";
        public override string Default => "pass";
        /// Son oyunun durağı (#743): kumarhanede 42. gecenin iddiası iki katıdır.
        bool Big => EventCalendar.IsBigBet(G.Night, G.Venue?.tier ?? 0);
        int Stake => Price(RivalNumbers.Stake) * (Big ? 2 : 1);
        public const string BigIntro = "The whole city watches this week. Double the usual money says I earn more than you.";
        public override string Intro(int times) => Big ? Greet(BigIntro, times) : base.Intro(times);
        protected override District Caller => Rivals != null && Rivals.Gone(rival) ? Rivals.Closest() : rival;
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
        public override string Fill(string text) => text.Replace("{rival}", Rivals.Name(rival));
        public override string Note(string key) => key == "accept"
            ? $"Win this week: +{Lang.Money(Stake)}, Reputation {Signed(RivalNumbers.BetWon)}" : null;
        public override string FailNote(string key) => key == "accept"
            ? $"-{Lang.Money(Stake)}, Reputation {Signed(RivalNumbers.BetLost)}" : null;

        public override string WhyNot(string key) =>
            key != "accept" ? null : Rivals.Betting ? "One bet at a time" : G.Cash < Stake ? "Not enough cash" : null;

        public override Outcome Choose(string key)
        {
            if (key != "accept") return Outcome.Done;
            Rivals.TakeBet(rival, Stake);
            Rivals.Remember(rival, true);
            return Outcome.Later;
        }
    }

    /// 8.5 Liman Kahvesi bedava çay dağıtıyor; oyuncu gece kulübündeyken bedava kokteyl (#742).
    public class FreeTeaEvent : RivalCard
    {
        public override string Id => "8.5";
        public override string Default => "ignore";
        public override string Note(string key) => key == "ignore"
            ? Forecast(ref Rivals.Data.teaNight, 0, G.Night, RivalNumbers.TeaDemand)
            : Forecast(ref Rivals.Data.teaNight, G.Night, 0, 1 / RivalNumbers.TeaDemand);
        public override bool Morning => true;
        public override bool CanHappen() => base.CanHappen() && G.Venue.tier <= RivalNumbers.TeaUntil;

        public override int Cost(string key) => key == "treat" ? Price(RivalNumbers.Treat) : 0;

        static readonly string[] MarketIntros =
        {
            "Evening, old friend, Liman pours free cocktails tonight! Come by the harbor if your room gets lonely.",
            "The bar at Liman is free again, and half your regulars are holding my glasses. Sweet, is it not?",
            "No hard feelings, kid, I just pour the drinks. Your people head down to the harbor on their own.",
        };

        /// Çayı da kokteyli de Liman dağıtır.
        protected override District Caller => District.Harbor;
        public override string Intro(int times) =>
            G.Venue is { tier: > 1 }
                ? Greet(times <= 0 ? MarketIntros[0] : MarketIntros[1 + (times - 1) % (MarketIntros.Length - 1)], times)
                : base.Intro(times);

        public override string Fill(string text) =>
            G.Venue is { tier: > 1 } && text == Text.Option("ignore").result
                ? "Some chairs stay empty while the drinks flow down at the harbor."
                : text;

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
        public override string Default => "ignore";
        public override string Note(string key) => key == "ignore"
            ? Forecast(ref Rivals.Data.showNight, 0, G.Night, RivalNumbers.ShowDemand)
            : Forecast(ref Rivals.Data.showNight, G.Night, 0, 1 / RivalNumbers.ShowDemand);
        public override int MinTier => RivalNumbers.ShowTier;
        public override bool Morning => true;
        public override bool CanHappen() => base.CanHappen() && G.Venue.tier >= MinTier;

        public override int Cost(string key) => key == "show" ? RivalNumbers.ShowCost : 0;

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
        public override string Default => "quiet";
        public override int MinTier => 2; // kahvehanenin arka odası bu kalabalığı da ısıyı da kaldırmaz
        public override bool Morning => true;
        public override bool Phone => false; // haberi personel verir
        protected override District Caller => Rivals != null ? Rivals.Closest() : Local; // haber en yakın rakibin
        public override string Intro(int times) => Text.Intro(times);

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
        public override StatChange[] Effects(string key) => key == "open" ? new[] { Change(Stat.Heat, RivalNumbers.CrowdHeat) } : None;
        public override string Note(string key) => key == "open"
            ? Forecast(ref Rivals.Data.crowdNight, 0, G.Night, RivalNumbers.CrowdDemand) : null;

        public override Outcome Choose(string key)
        {
            Rivals.Remember(rival, key != "open"); // zor gecesinde müşterisini kapan düşman, kapmayan dosttur
            if (key != "open") return Outcome.Done;
            Rivals.Data.crowdNight = G.Night;
            G.Add(Stat.Heat, RivalNumbers.CrowdHeat, Text.title);
            return Outcome.Done;
        }
    }

    /// 8.9 Oyuncu 1. sıraya çıkınca rakipler ortak kampanya başlatır (#1287).
    public class RivalsJoinForcesEvent : RivalCard
    {
        public override string Id => "8.9";
        public override string Default => "weather";
        public override int MinTier => 2;
        public override bool Morning => true;
        public override float Weight => 1.5f;
        public override int Cooldown => 6;

        /// Ortaklık adına ayaktaki rakiplerin en çok kazananı arar: binası alınan patron konuşmaz (#1365).
        District lead = District.Coast;
        protected override District Caller => lead;
        public override string SpeakerName => EventTexts.Name(WeekBetEvent.BossOf(lead));
        public override Look MakeFace() => EventFaces.Of(WeekBetEvent.BossOf(lead));
        public override string Intro(int times) => Text.Intro(times);

        bool Partners => Rivals != null && G.Venue != null && Rivals.Active.Count >= 2;
        public override bool CanHappen() =>
            Partners && Rivals.Standing == 1 && Rivals.Data.coalitionUntil < G.Night;

        public override bool Prepare()
        {
            if (!Partners) return false;
            lead = Rivals.DistrictOf(Rivals.Active.OrderByDescending(r => r.Week).First().key);
            return true;
        }

        public override int Cost(string key) => key == "counter" ? Price(RivalNumbers.CoalitionCounter) : 0;

        public override StatChange[] Effects(string key) =>
            key == "undercut" ? new[] { Change(Stat.Trust, RivalNumbers.CoalitionUndercutTrust) } : None;

        public override string Note(string key) => key switch
        {
            "counter" => $"{Forecast(ref Rivals.Data.coalitionCounterNight, 0, G.Night, RivalNumbers.CoalitionCounterDemand)}. {OnRival("appeal", RivalNumbers.CoalitionCounterAppeal)}",
            "undercut" => $"{Forecast(ref Rivals.Data.coalitionUndercutNight, 0, G.Night, RivalNumbers.CoalitionUndercutDemand)}. Tables keep {Odds(1 - RivalNumbers.CoalitionUndercutEdge)} less",
            "weather" => $"{Forecast(ref Rivals.Data.coalitionUntil, 0, G.Night + RivalNumbers.CoalitionNights - 1, RivalNumbers.CoalitionDemand)}. {RivalNumbers.CoalitionNights} nights",
            _ => null
        };

        public override Outcome Choose(string key)
        {
            if (key == "counter")
            {
                Rivals.Data.coalitionCounterNight = G.Night;
                foreach (var r in Rivals.Active) Rivals.Hit(Rivals.DistrictOf(r.key), 0, RivalNumbers.CoalitionCounterAppeal);
            }
            else if (key == "undercut")
            {
                Rivals.Data.coalitionUndercutNight = G.Night;
                G.Add(Stat.Trust, RivalNumbers.CoalitionUndercutTrust, Text.title);
            }
            else Rivals.Data.coalitionUntil = G.Night + RivalNumbers.CoalitionNights - 1;
            return Outcome.Done;
        }
    }
}
