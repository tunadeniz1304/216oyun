using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// #1292 hikâye olaylarının (11.1-11.4) bütün sayıları.
    public static class StoryArcTuning
    {
        // 11.1 Yağmurlu gecede ıslak denizci (15 gece sonra kurtuluş)
        public const int SailorCoffeeCost = 10, SailorTrust = 1, SailorDelayNights = 15;
        /// Denizci bu geceye kadar gelir: iyiliği SailorDelayNights gece sonra, 60 gece bitmeden döner (#1365).
        public const int SailorLastNight = 40;
        // 11.2 Çalışanın borçluları
        public static readonly int[] DebtorsCost = { 150, 600, 2500 };
        public const int ProtectLoyalty = 2, TeamLoyaltyDrop = 1;
        // 11.3 İflas eşiğinde "Son Şans" balinası
        public const int LastChanceMaxCash = 200;
        public static readonly int[] LastChancePocket = { 1200, 3500, 9000 };
        public static readonly int[] LastChanceBet = { 120, 350, 900 };
        // 11.4 İki ucu keskin kaçakçı teklifi
        public const int SmugglerCash = 2000, SmugglerHeat = 25, SmugglerHarassNights = 7;
        public const float SmugglerHeatTimes = 1.2f, SmugglerCleanDemand = .85f, SmugglerHarassDemand = .8f;
    }

    /// Gecikmeli denizci kurtuluşu ve kaçakçı anlaşmasının kalıcı etkilerini tutar.
    public class StoryArcs : GameSystem<StoryArcs.Save>
    {
        [Serializable]
        public class Save
        {
            public string sailorChoice = "";
            public int sailorDueNight;
            public bool sailorHelped;
            public bool smugglerAccepted;
            public int smugglerHarassUntil;
        }

        public bool SailorRescueReady => Data.sailorChoice == "coffee" && !Data.sailorHelped && G.Night >= Data.sailorDueNight;

        /// 15 gece sonra kritik baskın anında denizci baskını 1 gece erteler.
        public bool TrySailorDelayRaid()
        {
            if (!SailorRescueReady) return false;
            Data.sailorHelped = true;
            G.Core.today.good.Add("The sailor you warmed up delayed the police raid for one night.");
            Hud.I?.Toast("A sailor delayed the raid: 'You did not leave me in the cold.'");
            return true;
        }

        /// Baskın kartı açıldıysa denizci arka kapıyı açar.
        public bool ConsumeSailorBackdoor()
        {
            if (!SailorRescueReady) return false;
            Data.sailorHelped = true;
            return true;
        }

        public override void Mods(ModSheet m)
        {
            if (Data.smugglerAccepted)
            {
                m.Times(Mod.HeatGain, StoryArcTuning.SmugglerHeatTimes, "Smuggler's table");
                m.Times(Mod.Demand, StoryArcTuning.SmugglerCleanDemand, "Smuggler's table");
            }
            if (G.Night < Data.smugglerHarassUntil)
                m.Times(Mod.Demand, StoryArcTuning.SmugglerHarassDemand, "Smuggler's thugs at the door");
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Sailor rescue", () => Data.sailorChoice == "" ? "Not met" : Data.sailorHelped ? "Helped" : SailorRescueReady ? "Ready" : $"Night {Data.sailorDueNight}",
                ("Ready now", () => { Data.sailorChoice = "coffee"; Data.sailorDueNight = G.Night; Data.sailorHelped = false; }));
            m.Row("Smuggler deal", () => Data.smugglerAccepted ? "Accepted" : G.Night < Data.smugglerHarassUntil ? $"Harassing until {Data.smugglerHarassUntil}" : "None",
                ("Clear", () => { Data.smugglerAccepted = false; Data.smugglerHarassUntil = 0; }));
        }
    }

    /// 13.1 Yağmurlu gecede ıslak bir denizci gelir: $10 kahve ver ya da kov. 15 gece sonra kurtuluşa döner.
    public class WetSailorEvent : CardEvent
    {
        public override string Id => "13.1";
        public override string Default => "turnaway";
        public override int Cooldown => 999;

        StoryArcs Story => G.Find<StoryArcs>();

        public override bool MayHappen() => Story != null && Story.Data.sailorChoice == "" && G.Night <= StoryArcTuning.SailorLastNight && Rain.Active;
        public override bool CanHappen() => MayHappen() && GuestsToday;
        public override bool Prepare() => Story != null;

        public override int Cost(string key) => key == "coffee" ? StoryArcTuning.SailorCoffeeCost : 0;
        public override string Fill(string text) => text.Replace("{cost}", Lang.Money(StoryArcTuning.SailorCoffeeCost));
        public override StatChange[] Effects(string key) => key == "coffee" ? new[] { Change(Stat.Trust, StoryArcTuning.SailorTrust) } : None;

        public override Outcome Choose(string key)
        {
            Story.Data.sailorChoice = key;
            if (key == "coffee")
            {
                Story.Data.sailorDueNight = G.Night + StoryArcTuning.SailorDelayNights;
                Story.Data.sailorHelped = false;
                G.Add(Stat.Trust, StoryArcTuning.SailorTrust, Text.title);
            }
            return Outcome.Done;
        }
    }

    /// 11.2 Çalışanın borçluları kapıya dayanır: kasadan ödeyip koru (sadakat artar) ya da kov (ekibin sadakati düşer).
    public class StaffDebtorsEvent : CardEvent
    {
        public override string Id => "13.2";
        public override string Default => "fire";
        public override int Cooldown => 10;

        Worker target;
        Staff Staff => G.Find<Staff>();
        int DebtCost => StaffEventTuning.ByTier(StoryArcTuning.DebtorsCost, G.Venue?.tier ?? 1);

        public override bool CanHappen() => Staff != null && Staff.All.Count > 0;
        public override bool Prepare()
        {
            if (Staff == null || Staff.All.Count == 0) return false;
            target = Staff.All[G.Dice("staff debtors").Next(Staff.All.Count)];
            return target != null;
        }

        public override int Cost(string key) => key == "protect" ? DebtCost : 0;
        public override string Fill(string text) => text.Replace("{name}", target?.name ?? "Staff").Replace("{cost}", Lang.Money(DebtCost));

        public override StatChange[] Effects(string key)
        {
            if (Staff == null || target == null) return None;
            if (key == "protect")
            {
                int diff = Mathf.Min(StoryArcTuning.ProtectLoyalty, StaffTuning.MaxLevel - target.loyalty);
                return diff > 0 ? new[] { Loyalty(target, diff) } : None;
            }
            // Kovulduktan sonra kalan personelin sadakati düşer (StatChanges ile aynı gruplama)
            var affected = Staff.All.Where(w => w != target && w.loyalty > 1).ToList();
            if (affected.Count == 0) return None;
            int remaining = Staff.All.Count - 1;
            if (affected.Count > 3 && affected.Count == remaining)
                return new[] { new StatChange { stat = (Stat)(-1), label = "All staff loyalty", amount = -StoryArcTuning.TeamLoyaltyDrop } };
            return affected.Select(w => Loyalty(w, -StoryArcTuning.TeamLoyaltyDrop)).ToArray();
        }

        public override Outcome Choose(string key)
        {
            if (Staff == null || target == null) return Outcome.Done;
            if (key == "protect")
                Staff.AddLoyalty(target, StoryArcTuning.ProtectLoyalty);
            else
            {
                Staff.Fire(target);
                foreach (var w in Staff.All) Staff.AddLoyalty(w, -StoryArcTuning.TeamLoyaltyDrop);
            }
            return Outcome.Done;
        }
    }

    /// 11.3 Nakit $200 altındayken eski bir müdavim yüksek bahisli ama riskli bir balina getirir.
    public class LastChanceWhaleEvent : CardEvent
    {
        public override string Id => "13.3";
        public override string Default => "refuse";
        public override float Weight => 1.5f;
        public override int Cooldown => 12;

        NightSim Sim => G.Phase == Phase.Night ? G.Find<NightShift>()?.Sim : null;
        bool HasOpenSeat => Sim?.Plan.tables.Exists(t => t.open && t.HasSeat) == true;

        public override bool MayHappen() => G.Cash < StoryArcTuning.LastChanceMaxCash;
        public override bool CanHappen() => MayHappen() && HasOpenSeat;
        public override bool Prepare() => HasOpenSeat;

        public override Outcome Choose(string key)
        {
            if (key != "welcome" || Sim == null) return Outcome.Done;
            bool vipSeat = Sim.Plan.tables.Exists(t => t.open && t.vip && t.HasSeat);
            var guest = Sim.Bring(vipSeat ? GuestType.Whale : GuestType.Gambler, 1, vipSeat).FirstOrDefault();
            if (guest != null)
            {
                int tier = G.Venue?.tier ?? 1;
                int bankroll = Mathf.Max(guest.wallet, StaffEventTuning.ByTier(StoryArcTuning.LastChancePocket, tier));
                guest.budget = bankroll;
                guest.wallet = bankroll;
                guest.bet = Mathf.Max(guest.bet, StaffEventTuning.ByTier(StoryArcTuning.LastChanceBet, tier));
            }
            return Outcome.Done;
        }
    }

    /// 11.4 Nakit sıkışıkken kaçakçı peşin $2,000 karşılığı arka odada masa ister: kabul edersen borç kapanır ama ısı ve müşteri kaybı kalıcı olur; reddedersen adamları 1 hafta müşteri kaçırır.
    public class SmugglerOfferEvent : CardEvent
    {
        public override string Id => "13.4";
        public override string Default => "refuse";
        public override int Cooldown => 15;

        StoryArcs Story => G.Find<StoryArcs>();
        Debt Debt => G.Find<Debt>();
        bool HasDebt => Debt != null && (Debt.Of(Lender.Bank).left > 0 || Debt.Of(Lender.Shark).left > 0);

        public override bool CanHappen() => Story != null && !Story.Data.smugglerAccepted && (G.Cash < 500 || HasDebt);
        public override bool Prepare() => Story != null;

        public override string Fill(string text) => text.Replace("{cost}", Lang.Money(StoryArcTuning.SmugglerCash));

        public override StatChange[] Effects(string key) => key == "accept"
            ? new[] { Change(Stat.Cash, StoryArcTuning.SmugglerCash), Change(Stat.Heat, StoryArcTuning.SmugglerHeat) }
            : None;

        public override Outcome Choose(string key)
        {
            if (key == "accept")
            {
                Story.Data.smugglerAccepted = true;
                G.Add(Stat.Cash, StoryArcTuning.SmugglerCash, Text.title);
                G.Add(Stat.Heat, StoryArcTuning.SmugglerHeat, Text.title);
                if (Debt != null)
                {
                    Debt.Forgive(Lender.Bank);
                    Debt.Forgive(Lender.Shark, Debt.BySmuggler);
                }
            }
            else
            {
                Story.Data.smugglerHarassUntil = StaffEventTuning.Until(G, StoryArcTuning.SmugglerHarassNights);
            }
            return Outcome.Done;
        }
    }
}
