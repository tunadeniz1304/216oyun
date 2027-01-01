using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 3. mekân yüksek itibar risk zincirinin (11.1–11.3) sayıları (#1287).
    public static class SyndicateTuning
    {
        public const int MinTier = 3, Cooldown = 6;
        public const float MinReputation = 65f, Weight = 1.4f, ChainWeight = 4.5f;

        // 11.1 sendika gecesi
        public const int JunketDeposit = 3000, JunketHeat = 8, JunketVips = 3;
        public const float JunketDemand = 1.25f;
        public const int VipOnlyCost = 1500, VipOnlyHeat = 3, VipOnlyVips = 2;
        public const float VipOnlyDemand = 1.1f;
        public const int DeclineReputation = -2;

        // 11.2 yüksek pot
        public const int PotStake = 6000, PotWinCash = 14000, PotWinHeat = 6, PotFailReputation = -4, PotFailHeat = 4;
        public const float PotChance = .6f;
        public const int CapCash = 1500, CapHeat = 2, CutReputation = -3;

        // 11.3 son uzlaşma
        public const int BribeCost = 5000, BribeWinCash = 16000, BribeWinReputation = 3, BribeFailHeat = 12, BribeFailReputation = -3;
        public const float BribeChance = .7f;
        public const int BluffWinCash = 12000, BluffWinReputation = 5, BluffFailFine = 8000, BluffFailHeat = 10, BluffFailReputation = -5;
        public static float BluffChance(float reputation) => Mathf.Clamp(reputation / 110f, .35f, .8f);
        public const int CloseHeat = -8, CloseReputation = -2;
    }

    /// Gece ikili ikilem kartlarının (12.1–12.2) sayıları (#1287).
    public static class DualCrisisTuning
    {
        public const int MinTier = 2, Cooldown = 6;
        public const float Weight = 1.1f;

        // 12.1 VIP masası veya arka kapı su baskını
        public const int VipReputation = 3, VipTrust = 2;
        public static readonly int[] BackdoorLoss = { 0, 1200, 4500 };
        public static readonly int[] FloorCash = { 0, 600, 1800 };
        public const int FloorReputation = -5, FloorTrust = -3;

        // 12.2 devriye veya kasa hırsızı
        public const int PoliceHeat = -8;
        public static readonly int[] ThiefLoss = { 0, 1800, 6000 };
        public const int CatchTrust = 2, CatchHeat = 10, CatchReputation = -2;
    }

    /// 3. mekân yüksek itibar risk zincirinin durumunu kayıtta tutar (#1287).
    public class SyndicateChain : GameSystem<SyndicateChain.Save>
    {
        [Serializable]
        public class Save
        {
            /// 0: yok, 1: 11.2 bekliyor, 2: 11.3 bekliyor.
            public int stage;
            /// Son zincir adımının gerçekleştiği gece.
            public int stageNight;
            /// 11.1 etkisinin geçerli olduğu gece, 0: yok.
            public int junketNight, vipOnlyNight;
            /// Zincirin en son kapandığı gece.
            public int lastChainNight;
        }

        public override int Order => 30;

        public override void MovedIn()
        {
            Data.stage = 0;
            Data.stageNight = Data.junketNight = Data.vipOnlyNight = Data.lastChainNight = 0;
        }

        public override void Mods(ModSheet m)
        {
            if (Data.junketNight == G.Night)
            {
                m.Times(Mod.Demand, SyndicateTuning.JunketDemand, "Syndicate junket");
                m.Add(VipRoom.Guests, SyndicateTuning.JunketVips, "Syndicate junket");
            }
            else if (Data.vipOnlyNight == G.Night)
            {
                m.Times(Mod.Demand, SyndicateTuning.VipOnlyDemand, "VIP syndicate");
                m.Add(VipRoom.Guests, SyndicateTuning.VipOnlyVips, "VIP syndicate");
            }
        }

        public override void Dev(DevMenu m) =>
            m.Row("Syndicate stage", () => Data.stage.ToString(), ("Reset", () => Data.stage = 0));
    }

    /// 11.1 Yüksek itibarlı 3. mekânda sendika gecesi teklifi (#1287).
    public class SyndicateJunketEvent : CardEvent
    {
        public override string Id => "11.1";
        public override string Default => "decline";
        public override int MinTier => SyndicateTuning.MinTier;
        public override int Cooldown => SyndicateTuning.Cooldown;
        public override float Weight => SyndicateTuning.Weight;
        public override bool Morning => true;

        SyndicateChain Chain => G.Find<SyndicateChain>();
        bool HasVip => Rooms.Has(RoomKind.Vip);

        public override bool CanHappen() =>
            G.Venue != null && G.Venue.tier >= MinTier &&
            G.Get(Stat.Reputation) >= SyndicateTuning.MinReputation &&
            Chain is { Data: { stage: 0 } d } &&
            (d.lastChainNight == 0 || G.Night - d.lastChainNight >= Cooldown);

        public override int Cost(string key) => key switch
        {
            "accept" => SyndicateTuning.JunketDeposit,
            "vip" => SyndicateTuning.VipOnlyCost,
            _ => 0
        };

        public override string WhyNot(string key) => key == "vip" && !HasVip ? "" : null;

        public override StatChange[] Effects(string key) => key switch
        {
            "accept" => new[] { Change(Stat.Heat, SyndicateTuning.JunketHeat) },
            "vip" => new[] { Change(Stat.Heat, SyndicateTuning.VipOnlyHeat) },
            "decline" => new[] { Change(Stat.Reputation, SyndicateTuning.DeclineReputation) },
            _ => None
        };

        public override string Note(string key) => key switch
        {
            "accept" when Chain != null => Forecast(ref Chain.Data.junketNight, 0, G.Night, SyndicateTuning.JunketDemand) + $". +{SyndicateTuning.JunketVips} VIPs",
            "vip" when Chain != null => Forecast(ref Chain.Data.vipOnlyNight, 0, G.Night, SyndicateTuning.VipOnlyDemand) + $". +{SyndicateTuning.VipOnlyVips} VIPs",
            _ => null
        };

        public override Outcome Choose(string key)
        {
            if (key == "accept")
            {
                G.Add(Stat.Heat, SyndicateTuning.JunketHeat, Text.title);
                if (Chain != null)
                {
                    Chain.Data.junketNight = G.Night;
                    Chain.Data.stage = 1;
                    Chain.Data.stageNight = G.Night;
                }
            }
            else if (key == "vip")
            {
                G.Add(Stat.Heat, SyndicateTuning.VipOnlyHeat, Text.title);
                if (Chain != null)
                {
                    Chain.Data.vipOnlyNight = G.Night;
                    Chain.Data.stage = 1;
                    Chain.Data.stageNight = G.Night;
                }
            }
            else G.Add(Stat.Reputation, SyndicateTuning.DeclineReputation, Text.title);
            return Outcome.Done;
        }
    }

    /// 11.2 Sendika zincirinin ikinci halkası: yüksek pot bahsi (#1287).
    public class SyndicateMarkerEvent : CardEvent
    {
        public override string Id => "11.2";
        public override string Default => "cut";
        public override int MinTier => SyndicateTuning.MinTier;
        public override int Cooldown => 1;
        public override float Weight => SyndicateTuning.ChainWeight;
        public override bool Morning => true;

        SyndicateChain Chain => G.Find<SyndicateChain>();

        public override bool CanHappen() =>
            G.Venue != null && G.Venue.tier >= MinTier &&
            Chain is { Data: { stage: 1 } d } && G.Night > d.stageNight;

        public override int Cost(string key) => 0;
        public override string WhyNot(string key) => key == "double" && G.Cash < SyndicateTuning.PotStake ? "Not enough cash" : null;
        public override float? Chance(string key) => key == "double" ? SyndicateTuning.PotChance : null;

        public override StatChange[] Effects(string key) => key switch
        {
            "double" => new[] { Change(Stat.Cash, SyndicateTuning.PotWinCash - SyndicateTuning.PotStake), Change(Stat.Heat, SyndicateTuning.PotWinHeat) },
            "cap" => new[] { Change(Stat.Cash, SyndicateTuning.CapCash), Change(Stat.Heat, SyndicateTuning.CapHeat) },
            "cut" => new[] { Change(Stat.Reputation, SyndicateTuning.CutReputation) },
            _ => None
        };

        public override StatChange[] FailEffects(string key) => key == "double"
            ? new[] { Change(Stat.Cash, -SyndicateTuning.PotStake), Change(Stat.Reputation, SyndicateTuning.PotFailReputation), Change(Stat.Heat, SyndicateTuning.PotFailHeat) }
            : None;

        public override Outcome Choose(string key)
        {
            if (key == "double")
            {
                if (G.Dice("syndicate pot").NextDouble() < SyndicateTuning.PotChance)
                {
                    G.Add(Stat.Cash, SyndicateTuning.PotWinCash - SyndicateTuning.PotStake, Text.title);
                    G.Add(Stat.Heat, SyndicateTuning.PotWinHeat, Text.title);
                    if (Chain != null)
                    {
                        Chain.Data.stage = 2;
                        Chain.Data.stageNight = G.Night;
                    }
                    return Outcome.Done;
                }
                G.Add(Stat.Cash, -SyndicateTuning.PotStake, Text.title);
                G.Add(Stat.Reputation, SyndicateTuning.PotFailReputation, Text.title);
                G.Add(Stat.Heat, SyndicateTuning.PotFailHeat, Text.title);
                CloseChain();
                return Outcome.Failed;
            }
            if (key == "cap")
            {
                G.Add(Stat.Cash, SyndicateTuning.CapCash, Text.title);
                G.Add(Stat.Heat, SyndicateTuning.CapHeat, Text.title);
            }
            else G.Add(Stat.Reputation, SyndicateTuning.CutReputation, Text.title);
            CloseChain();
            return Outcome.Done;
        }

        void CloseChain()
        {
            if (Chain == null) return;
            Chain.Data.stage = 0;
            Chain.Data.lastChainNight = G.Night;
        }
    }

    /// 11.3 Sendika zincirinin son halkası: müfettişler ve kapanış uzlaşması (#1287).
    public class SyndicateSettlementEvent : CardEvent
    {
        public override string Id => "11.3";
        public override string Default => "close";
        public override int MinTier => SyndicateTuning.MinTier;
        public override int Cooldown => 1;
        public override float Weight => SyndicateTuning.ChainWeight;
        public override bool Morning => true;

        SyndicateChain Chain => G.Find<SyndicateChain>();
        float BluffOdds => SyndicateTuning.BluffChance(G.Get(Stat.Reputation));

        public override bool CanHappen() =>
            G.Venue != null && G.Venue.tier >= MinTier &&
            Chain is { Data: { stage: 2 } d } && G.Night > d.stageNight;

        public override int Cost(string key) => 0;
        public override string WhyNot(string key) => key == "bribe" && G.Cash < SyndicateTuning.BribeCost ? "Not enough cash" : null;
        public override bool OnCredit(string key) => key == "bluff";

        public override float? Chance(string key) => key switch
        {
            "bribe" => SyndicateTuning.BribeChance,
            "bluff" => BluffOdds,
            _ => null
        };

        public override StatChange[] Effects(string key) => key switch
        {
            "bribe" => new[] { Change(Stat.Cash, SyndicateTuning.BribeWinCash - SyndicateTuning.BribeCost), Change(Stat.Reputation, SyndicateTuning.BribeWinReputation) },
            "bluff" => new[] { Change(Stat.Cash, SyndicateTuning.BluffWinCash), Change(Stat.Reputation, SyndicateTuning.BluffWinReputation) },
            "close" => new[] { Change(Stat.Heat, SyndicateTuning.CloseHeat), Change(Stat.Reputation, SyndicateTuning.CloseReputation) },
            _ => None
        };

        public override StatChange[] FailEffects(string key) => key switch
        {
            "bribe" => new[] { Change(Stat.Cash, -SyndicateTuning.BribeCost), Change(Stat.Heat, SyndicateTuning.BribeFailHeat), Change(Stat.Reputation, SyndicateTuning.BribeFailReputation) },
            "bluff" => new[] { Change(Stat.Cash, -SyndicateTuning.BluffFailFine), Change(Stat.Heat, SyndicateTuning.BluffFailHeat), Change(Stat.Reputation, SyndicateTuning.BluffFailReputation) },
            _ => None
        };

        public override Outcome Choose(string key)
        {
            CloseChain();
            if (key == "bribe")
            {
                if (G.Dice("syndicate bribe").NextDouble() < SyndicateTuning.BribeChance)
                {
                    G.Add(Stat.Cash, SyndicateTuning.BribeWinCash - SyndicateTuning.BribeCost, Text.title);
                    G.Add(Stat.Reputation, SyndicateTuning.BribeWinReputation, Text.title);
                    return Outcome.Done;
                }
                G.Add(Stat.Cash, -SyndicateTuning.BribeCost, Text.title);
                G.Add(Stat.Heat, SyndicateTuning.BribeFailHeat, Text.title);
                G.Add(Stat.Reputation, SyndicateTuning.BribeFailReputation, Text.title);
                return Outcome.Failed;
            }
            if (key == "bluff")
            {
                if (G.Dice("syndicate bluff").NextDouble() < BluffOdds)
                {
                    G.Add(Stat.Cash, SyndicateTuning.BluffWinCash, Text.title);
                    G.Add(Stat.Reputation, SyndicateTuning.BluffWinReputation, Text.title);
                    return Outcome.Done;
                }
                G.Add(Stat.Cash, -SyndicateTuning.BluffFailFine, Text.title);
                G.Add(Stat.Heat, SyndicateTuning.BluffFailHeat, Text.title);
                G.Add(Stat.Reputation, SyndicateTuning.BluffFailReputation, Text.title);
                return Outcome.Failed;
            }
            G.Add(Stat.Heat, SyndicateTuning.CloseHeat, Text.title);
            G.Add(Stat.Reputation, SyndicateTuning.CloseReputation, Text.title);
            return Outcome.Done;
        }

        void CloseChain()
        {
            if (Chain == null) return;
            Chain.Data.stage = 0;
            Chain.Data.lastChainNight = G.Night;
        }
    }

    /// 12.1 Gece ikili ikilemi: VIP masası öfkeli ve arka kapıda su basıyor (#1287).
    public class TwoCrisesEvent : CardEvent
    {
        public override string Id => "12.1";
        public override string Default => "floor";
        public override int MinTier => DualCrisisTuning.MinTier;
        public override int Cooldown => DualCrisisTuning.Cooldown;
        public override float Weight => DualCrisisTuning.Weight;
        public override Urgency Urgency => Urgency.Urgent;

        int Tier => G.Venue?.tier ?? 2;
        int BackdoorCost => StaffEventTuning.ByTier(DualCrisisTuning.BackdoorLoss, Tier);
        int FloorGain => StaffEventTuning.ByTier(DualCrisisTuning.FloorCash, Tier);

        /// Öfkelenecek bir VIP masası olmalı: oda açık, içinde çalışan bir masa var.
        public override bool MayHappen() => G.Venue != null && G.Venue.tier >= MinTier && Rooms.Works(RoomKind.Vip) && G.Venue.hall.items.Exists(d => VipRoom.Holds(d) && G.OutOfUse(d) == null);
        public override bool CanHappen() => MayHappen() && GuestsToday;

        public override int Cost(string key) => key == "vip" ? BackdoorCost : 0;
        public override string WhyNot(string key) => key == "vip" && G.Cash < BackdoorCost ? "Not enough cash" : null;

        public override StatChange[] Effects(string key) => key == "vip"
            ? new[]
            {
                Change(Stat.Reputation, DualCrisisTuning.VipReputation),
                Change(Stat.Trust, DualCrisisTuning.VipTrust),
                Change(Stat.Cash, -BackdoorCost)
            }
            : new[]
            {
                Change(Stat.Cash, FloorGain),
                Change(Stat.Reputation, DualCrisisTuning.FloorReputation),
                Change(Stat.Trust, DualCrisisTuning.FloorTrust)
            };

        public override Outcome Choose(string key)
        {
            if (key == "vip")
            {
                G.Add(Stat.Reputation, DualCrisisTuning.VipReputation, Text.title);
                G.Add(Stat.Trust, DualCrisisTuning.VipTrust, Text.title);
                G.Add(Stat.Cash, -BackdoorCost, Text.title);
            }
            else
            {
                G.Add(Stat.Cash, FloorGain, Text.title);
                G.Add(Stat.Reputation, DualCrisisTuning.FloorReputation, Text.title);
                G.Add(Stat.Trust, DualCrisisTuning.FloorTrust, Text.title);
            }
            return Outcome.Done;
        }
    }

    /// 12.2 Gece ikili ikilemi: kapıda devriye ve kasada hırsız (#1287).
    public class RaidAndThiefEvent : CardEvent
    {
        public override string Id => "12.2";
        public override string Default => "police";
        public override int MinTier => DualCrisisTuning.MinTier;
        public override int Cooldown => DualCrisisTuning.Cooldown;
        public override float Weight => DualCrisisTuning.Weight;
        public override Urgency Urgency => Urgency.Urgent;

        int Tier => G.Venue?.tier ?? 2;
        int Stolen => StaffEventTuning.ByTier(DualCrisisTuning.ThiefLoss, Tier);

        /// Hırsızın el uzatacağı bir kasa bankosu olmalı.
        public override bool MayHappen() => G.Venue != null && G.Venue.tier >= MinTier && G.Venue.hall.items.Exists(Staff.IsDesk);
        public override bool CanHappen() => MayHappen() && GuestsToday;

        public override int Cost(string key) => key == "police" ? Stolen : 0;
        public override string WhyNot(string key) => key == "police" && G.Cash < Stolen ? "Not enough cash" : null;

        public override StatChange[] Effects(string key) => key == "police"
            ? new[]
            {
                Change(Stat.Heat, DualCrisisTuning.PoliceHeat),
                Change(Stat.Cash, -Stolen)
            }
            : new[]
            {
                Change(Stat.Trust, DualCrisisTuning.CatchTrust),
                Change(Stat.Heat, DualCrisisTuning.CatchHeat),
                Change(Stat.Reputation, DualCrisisTuning.CatchReputation)
            };

        public override Outcome Choose(string key)
        {
            if (key == "police")
            {
                G.Add(Stat.Heat, DualCrisisTuning.PoliceHeat, Text.title);
                G.Add(Stat.Cash, -Stolen, Text.title);
            }
            else
            {
                G.Add(Stat.Trust, DualCrisisTuning.CatchTrust, Text.title);
                G.Add(Stat.Heat, DualCrisisTuning.CatchHeat, Text.title);
                G.Add(Stat.Reputation, DualCrisisTuning.CatchReputation, Text.title);
            }
            return Outcome.Done;
        }
    }
}
