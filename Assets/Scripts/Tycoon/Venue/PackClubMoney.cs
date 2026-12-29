using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kulübün küçük gelir makineleri (#981). Sayılar öneridir.
    public static class ClubMoneyNumbers
    {
        public const int CashBase = 16, CashFee = 4;
        public const int PhotoBase = 20, CigaretteIncome = 10, PopcornIncome = 8, KaraokeIncome = 26;
        public const float PhotoReputation = .2f, PhotoReputationMost = .4f;
        /// Parası biten müşterinin bu kadarı para çekip oyuna döner, bir kez.
        public const float WithdrawChance = .15f, WithdrawShare = .5f, WithdrawTrust = .1f;
        public const int WithdrawMin = 20, WithdrawMost = 400;
        /// Her patlamış mısır arabası çöp ihtimalini biraz artırır.
        public const float LitterEach = .15f, LitterMost = .3f;
        /// Her türden kaç tanesi para kazandırır? Fazlası dekor sayılır (#1162).
        public const int Most = 2;
        /// Dükkân kartında, eşya panelinde ve 3. makine konunca yazılan bilgi.
        public const string ExtraDecorHint = "Up to 2 earn cash; extra ones are decor only.";
        /// Dükkân kartının kısa satırı (en çok 26 harf).
        public const string ExtraDecorShort = "2 earn cash; extra decor";
        public static readonly string[] Types = { "cashmachine", "photobooth", "cigmachine", "popcorn", "karaoke" };

        public static int Income(string type) => type switch
        {
            "cashmachine" => CashBase,
            "photobooth" => PhotoBase,
            "cigmachine" => CigaretteIncome,
            "popcorn" => PopcornIncome,
            "karaoke" => KaraokeIncome,
            _ => 0
        };
    }

    /// Para çekme makinesi. Parası biten müşterinin bir kısmı para çekip oyuna döner; güven biraz düşer.
    public class CashMachinePack : ItemPack
    {
        public override string Key => "cashmachine";
        public override string EnglishName => "Cash machine";
        public override int Venue => 2;
        public override string Does => "Some broke guests withdraw cash and play on; trust drops a little.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.CashMachine };
        public override ItemStat MakeStats() => new() { price = 600, most = ClubMoneyNumbers.Most };
    }

    /// Fotoğraf kabini: küçük gelir ve biraz itibar.
    public class PhotoBoothPack : ItemPack
    {
        public override string Key => "photobooth";
        public override string EnglishName => "Photo booth";
        public override int Venue => 2;
        public override string Does => "Earns a little money and reputation every night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.PhotoBooth };
        public override ItemStat MakeStats() => new() { price = 300, most = ClubMoneyNumbers.Most };
    }

    /// Sigara makinesi: duvar kenarında küçük, sabit gelir.
    public class CigaretteMachinePack : ItemPack
    {
        public override string Key => "cigmachine";
        public override string EnglishName => "Cigarette machine";
        public override int Venue => 2;
        public override string Does => "Earns a small, steady income every night.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, b = new Swatch(PackWords.Wood, Palette.Woods), build = Shapes.CigaretteMachine };
        public override ItemStat MakeStats() => new() { price = 150, most = ClubMoneyNumbers.Most };
    }

    /// Patlamış mısır arabası: küçük gelir, biraz çöp.
    public class PopcornCartPack : ItemPack
    {
        public override string Key => "popcorn";
        public override string EnglishName => "Popcorn cart";
        public override int Venue => 2;
        public override string Does => "Earns a little money and makes a little more litter.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.PopcornCart };
        public override ItemStat MakeStats() => new() { price = 120, most = ClubMoneyNumbers.Most };
    }

    /// Karaoke köşesi: sahnesi olmayan mekânda küçük gösteri.
    public class KaraokePack : ItemPack
    {
        public override string Key => "karaoke";
        public override string EnglishName => "Karaoke corner";
        public override int Venue => 2;
        public override string Does => "Earns money as a small show, unless the venue has a stage.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.Karaoke };
        public override ItemStat MakeStats() => new() { price = 400, most = ClubMoneyNumbers.Most };
    }

    /// Beş küçük gelir makinesinin kuralı: gece geliri tek satırda toplanır,
    /// para çekme makinesi parası biteni oyuna döndürür, fotoğraf kabini itibar verir,
    /// patlamış mısır çöpü artırır, karaoke sahne varsa çalışmaz.
    public class ClubMoney : GameSystem
    {
        public const string KaraokeBlocked = "Stage is here";

        NightSim sim;
        System.Random dice;
        readonly HashSet<Guest> withdrew = new();
        int fees;
        /// Bu gece kaç müşteri para çekip oyuna döndü?
        public int Withdrawals { get; private set; }

        // NightShift (0) sonrası, NightFloor (10) öncesi: hesap hazır, görüntü henüz bağlanmadı.
        public override int Order => 9;

        public override string OutOfUse(ItemData d) => d?.type == "karaoke" && HasStage ? KaraokeBlocked : null;

        bool HasStage => G?.Venue?.hall is { } hall && (Rooms.Ready(RoomKind.Stage) || hall.items.Exists(i => i.type == "stage" && G.OutOfUse(i) != Rooms.OpensLater)); // yapılan odadaki sahne sayılmaz (#1163)

        public override void Mods(ModSheet m)
        {
            if (G?.Venue?.hall is not { } hall) return;
            int carts = 0, most = ItemStats.Of("popcorn") is { most: > 0 } stat ? stat.most : ClubMoneyNumbers.Most;
            foreach (var d in hall.items) if (d.type == "popcorn" && G.OutOfUse(d) == null && ++carts >= most) break;
            if (carts > 0) m.Times(Decor.LitterTimes, 1 + Mathf.Min(ClubMoneyNumbers.LitterMost, carts * ClubMoneyNumbers.LitterEach), "Popcorn cart");
        }

        public override void NightStart()
        {
            Unhook();
            withdrew.Clear(); fees = 0; Withdrawals = 0;
            dice = G.Dice("clubmoney");
            sim = G.Find<NightShift>()?.Sim;
            if (sim != null) sim.Played += OnPlayed;
        }

        public override void NightEnd(NightReport report)
        {
            Unhook();
            if (BoatNight.Tonight || G?.Venue?.hall is not { } hall || G.Find<NightShift>()?.Sim is not { } night) return;
            // Vending gibi mekândaki müşteri kadar satar: her türden ItemStat.most kadar (iki) sayılır.
            float share = Mathf.Clamp01(night.Guests.Count / (11f - G.Venue.tier));
            int income = fees, booths = 0;
            foreach (var type in ClubMoneyNumbers.Types)
            {
                int count = 0, most = ItemStats.Of(type) is { most: > 0 } stat ? stat.most : ClubMoneyNumbers.Most;
                foreach (var d in hall.items)
                {
                    if (d.type != type || G.OutOfUse(d) != null) continue;
                    if (++count >= most) break;
                }
                income += count * Mathf.RoundToInt(ClubMoneyNumbers.Income(type) * share);
                if (type == "photobooth") booths = count;
            }
            if (income > 0) G.Add(Stat.Cash, income, Vending.Income);
            if (booths > 0 && share > 0)
            {
                float reputation = Mathf.Min(ClubMoneyNumbers.PhotoReputationMost, booths * ClubMoneyNumbers.PhotoReputation) * share;
                G.Add(Stat.Reputation, reputation, "Photo booth");
            }
        }

        void OnPlayed(Guest g, GameTable t, int gain)
        {
            if (g.why != Leave.None || g.wallet >= 2 || withdrew.Contains(g) || g.kind == GuestType.Whale) return;
            if (!HasWorking("cashmachine")) return;
            if (dice.NextDouble() >= ClubMoneyNumbers.WithdrawChance) return;
            withdrew.Add(g);
            int cash = Mathf.Clamp(Mathf.RoundToInt(g.budget * ClubMoneyNumbers.WithdrawShare), ClubMoneyNumbers.WithdrawMin, ClubMoneyNumbers.WithdrawMost);
            g.wallet += cash;
            Withdrawals++;
            fees += ClubMoneyNumbers.CashFee;
            G.Add(Stat.Trust, -ClubMoneyNumbers.WithdrawTrust, "Cash machine");
        }

        bool HasWorking(string type)
        {
            if (G?.Venue?.hall is not { } hall) return false;
            foreach (var d in hall.items) if (d.type == type && G.OutOfUse(d) == null) return true;
            return false;
        }

        void Unhook()
        {
            if (sim != null) sim.Played -= OnPlayed;
            sim = null;
        }
    }
}
