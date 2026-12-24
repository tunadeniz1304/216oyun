using System;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    // Geç oyun hedeflerinin sayıları
    public static class LateGoalNumbers
    {
        public const int Tier = 3;
        /// Birinci olunmasa da zincir bu gece açılır: son 15 gece hedefsiz geçmesin (#543).
        public const int OpenNight = Events.LateFrom;
        /// Kumarhanenin gecelik kârıyla (docs/DENGE.md) her hedef 2-4 gece sürer.
        public const int FirstTarget = 20000, StepBase = 5000, StepGrow = 1000;
        public const int FirstBonus = 5000, BonusStep = 1000, HeatDrop = 10;
        /// Ünlü şarkıcıyla (StarNumbers.Fee) aynı: gece ortalama 9.800 dolar fazla kazandırır, kalanı itibar ve ısı içindir (#543).
        public const int GalaFee = 30000, GalaCover = 120, GalaRest = 4;
        public const float GalaDemand = 1.35f, GalaDrinks = 1.5f, GalaHeatTimes = .7f, GalaWhaleAt = 12f;
        public const int GalaAppeal = 10, GalaVips = 4, GalaReputation = 6, GalaHeatDrop = 8;

        public static int Target(int step) => FirstTarget + step * StepBase + step * (step + 1) / 2 * StepGrow;
        public static int Bonus(int step) => FirstBonus + step * BonusStep;
    }

    // Kumarhanede şehrin birincisi olunca ya da son 15 gecede açılan, büyüyerek tekrarlanan hedefler ve gala gecesi
    public class LateGoals : GameSystem<LateGoals.Save>
    {
        [Serializable]
        public class Save
        {
            public int step;
            public int earned;
            public int galaNight;
        }

        public const string GalaName = "Gala night", GalaCoverName = "Gala entry";

        /// Gala düğmesinin altında yazan: ücretin karşılığı.
        public static readonly string GalaAbout =
            $"Each guest pays ${LateGoalNumbers.GalaCover} to enter. {(LateGoalNumbers.GalaDemand - 1) * 100:0}% more guests, {LateGoalNumbers.GalaVips} more VIPs, drinks earn {(LateGoalNumbers.GalaDrinks - 1) * 100:0}% more. " +
            $"Reputation +{LateGoalNumbers.GalaReputation}, heat -{LateGoalNumbers.GalaHeatDrop}.";

        public static string MilestoneReason(int step) => $"House milestone {step + 1}";

        public override int Order => 70;

        public event Action<Goal> Reached;

        bool wasActive, galaPlayed, galaWhaleSent;

        public bool Active => G.Venue != null && G.Venue.tier >= LateGoalNumbers.Tier &&
            (G.Night >= LateGoalNumbers.OpenNight || G.Find<Goals>() is not { } goals || goals.IsDone(Goals.NumberOne) || goals.Open.Count == 0);
        public int Step => Data.step;
        public int Earned => Data.earned;
        public int Target => LateGoalNumbers.Target(Data.step);
        public int Percent => Target > 0 ? Mathf.Clamp(Mathf.FloorToInt(100f * Data.earned / Target), 0, 99) : 0;
        public string Progress => $"{Lang.Money(Data.earned)} / {Lang.Money(Target)}";
        public Goal Current => Active ? GoalOf(Data.step) : null;

        public static Goal GoalOf(int step) => new()
        {
            key = $"late-{step + 1}",
            tier = LateGoalNumbers.Tier,
            text = $"Earn {Lang.Money(LateGoalNumbers.Target(step))} profit",
            reward = $"{Lang.Money(LateGoalNumbers.Bonus(step))}, heat -{LateGoalNumbers.HeatDrop}"
        };

        public static bool NothingLeftToBuy(Game g)
        {
            if (g?.Venue == null || VenueDefs.Of(g.Venue.tier + 1) != null) return false;
            if (Rooms.Left > 0) return false;
            if (Rooms.SellsWider && !Rooms.IsWide) return false;
            foreach (var r in VenueNumbers.Renovations)
                if (!Renovation.Has(r.kind)) return false;
            return true;
        }

        public bool CanShowGala => G.Venue != null && G.Venue.tier >= LateGoalNumbers.Tier;
        public bool GalaBooked => CanShowGala && Data.galaNight == G.Night;
        public int GalaWait => Data.galaNight > 0 ? Mathf.Max(0, Data.galaNight + LateGoalNumbers.GalaRest + 1 - G.Night) : 0;

        public string WhyNotGala()
        {
            if (GalaBooked) return "Already booked for tonight";
            if (!CanShowGala) return $"Opens at venue {LateGoalNumbers.Tier}";
            if (G.Phase != Phase.Day) return "Only by day";
            if (GalaWait > 0) return GalaWait == 1 ? "Ready tomorrow" : $"Ready in {GalaWait} nights";
            return G.Cash < LateGoalNumbers.GalaFee ? "Not enough cash" : null;
        }

        public bool BookGala()
        {
            if (WhyNotGala() != null) return false;
            Data.galaNight = G.Night;
            G.Add(Stat.Cash, -LateGoalNumbers.GalaFee, GalaName);
            return true;
        }

        public bool CancelGala()
        {
            if (!GalaBooked || G.Phase is not (Phase.Day or Phase.Map)) return false;
            Data.galaNight = 0;
            G.Add(Stat.Cash, LateGoalNumbers.GalaFee, GalaName);
            return true;
        }

        public override void MovingOut(VenueData old) => CancelGala();

        public override void Mods(ModSheet m)
        {
            if (!GalaBooked) return;
            m.Times(Mod.Demand, LateGoalNumbers.GalaDemand, GalaName);
            m.Add(VipRoom.Guests, LateGoalNumbers.GalaVips, GalaName);
            m.Times(Mod.DrinkIncome, LateGoalNumbers.GalaDrinks, GalaName);
            m.Add(Mod.Appeal, LateGoalNumbers.GalaAppeal, GalaName);
            m.Times(Mod.HeatGain, LateGoalNumbers.GalaHeatTimes, GalaName);
        }

        public override void NightStart()
        {
            wasActive = Active;
            galaPlayed = GalaBooked;
            galaWhaleSent = false;
            if (galaPlayed && !G.Skipping && Hud.I) Hud.I.Toast("Gala night begins", true);
        }

        public override void Tick(float dt)
        {
            if (!galaPlayed || galaWhaleSent || G.Find<NightShift>()?.Sim is not { } sim || sim.Time < LateGoalNumbers.GalaWhaleAt) return;
            galaWhaleSent = true;
            if (G.Find<Whales>() is { Here: null } whales && sim.Plan.tables.Any(t => Whales.Likes(t) && t.HasSeat)) whales.Enter();
        }

        public override void NightEnd(NightReport report)
        {
            bool hadGala = galaPlayed;
            galaPlayed = false;
            if (hadGala)
            {
                int guests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
                if (guests > 0) G.Add(Stat.Cash, guests * LateGoalNumbers.GalaCover, GalaCoverName);
                G.Add(Stat.Reputation, LateGoalNumbers.GalaReputation, GalaName);
                G.Add(Stat.Heat, -LateGoalNumbers.GalaHeatDrop, GalaName);
                report.good.Add($"Gala night drew {guests} guests.");
            }
            if (!wasActive || G.Venue == null || G.Venue.tier < LateGoalNumbers.Tier) return;
            // gala ücreti gündüz kasadan çıktı, gecenin kârında yok: hedeften bir daha düşülmez
            if (report.Profit > 0) RecordProfit(report.Profit);
        }

        void RecordProfit(int amount)
        {
            Data.earned += amount;
            if (Data.earned >= Target) CompleteCurrent();
        }

        void CompleteCurrent()
        {
            var done = GoalOf(Data.step);
            int step = Data.step;
            int bonus = LateGoalNumbers.Bonus(step);
            string why = MilestoneReason(step);
            Data.step++;
            Data.earned = 0;
            G.Add(Stat.Cash, bonus, why);
            G.Add(Stat.Heat, -LateGoalNumbers.HeatDrop, why);
            G.Core.today.solved.Add("Goal: " + done.text);
            G.Core.today.good.Add($"Milestone {step + 1} done: +{Lang.Money(bonus)} and heat -{LateGoalNumbers.HeatDrop}.");
            G.Find<Goals>()?.Announce(done);
            Reached?.Invoke(done);
        }

        public bool ForceStep()
        {
            if (!Active) return false;
            CompleteCurrent();
            return true;
        }

        // F1 menüsünden gala planlama
        public string BookGalaNow()
        {
            if (!CanShowGala) return $"Opens at venue {LateGoalNumbers.Tier}";
            if (!GalaBooked) Data.galaNight = 0;
            if (G.Cash < LateGoalNumbers.GalaFee) G.Add(Stat.Cash, LateGoalNumbers.GalaFee, "Dev menu");
            return BookGala() ? null : WhyNotGala();
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Late goal", () => Active ? $"{Current.text} ({Progress})" : $"Opens when you are number one or on night {LateGoalNumbers.OpenNight}");
            m.Button("Finish late goal", () => { if (!ForceStep() && Hud.I) Hud.I.Toast("Be number one in the city first"); });
            m.Button("Gala night tonight", () => { m.Toggle(); if (Hud.I) Hud.I.Toast(BookGalaNow() ?? "Gala night booked", GalaBooked); else BookGalaNow(); });
            m.Button("Gala night can run again", () => { if (!GalaBooked) Data.galaNight = 0; });
            m.Row("Gala night", () => GalaBooked ? "Tonight" : GalaWait > 0 ? $"Ready in {GalaWait} nights" : "Ready");
        }
    }
}
