using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Balina'nın Uğurlu Sayısı (#1264): sayılar ve ayarlar.
    public static class WhaleLuckyTuning
    {
        /// Yalnız bu tutarda ya da üstündeki rulet bahislerinde tetiklenebilir.
        public const int MinWhaleBet = 120, MinBigBet = 400;
        /// Aynı olayın tekrar gelebilmesi için geçmesi gereken gece sayısı.
        public const int Cooldown = 6;
        /// Nitelikli büyük rulet elinde tetiklenme olasılığı (nadir).
        public const float TriggerChance = .25f;
        /// Bahis ve ödeme sınırları.
        public const int MinStake = 800, MaxStake = 4000;
        /// Kasa kazanma ihtimali; kaybettiğinde ödemesi bahsin bu kadarıdır (+%5 kasa beklenen değeri, dengeli risk/ödül).
        public const float HouseWinChance = .62f, PayoutRatio = 1.5f;
        public const int WhaleWinRep = 1;
    }

    /// Balina'nın Uğurlu Sayısı (#1264): rulette büyük bahis oynandığında nadir bir karar kartı açar;
    /// oyuncu isterse kısa ve gerilimli rulet bırakma anını oynatır, sonuç gerçek hasılata yansır.
    public class WhaleLuckyNumber : GameSystem<WhaleLuckyNumber.Save>
    {
        [Serializable] public class Save { public int lastNight; }

        public const string EventId = "whale.lucky";
        public const string Why = "Whale's lucky spin";

        public override int Order => 25;

        NightSim Sim => G.Phase == Phase.Night ? G.Find<NightShift>()?.Sim : null;

        bool askedTonight;
        public bool HasPending { get; private set; }
        public bool Accepted { get; private set; }
        public bool Resolved { get; private set; }
        public bool LastWonHouse { get; private set; }
        public int LastDelta { get; private set; }
        public int LuckyNumber { get; private set; } = 17;
        public int Stake { get; private set; } = 1000;
        public int WinAmount => Stake;
        public int LossAmount => Mathf.RoundToInt(Stake * WhaleLuckyTuning.PayoutRatio / 50f) * 50;

        /// Gözün rengi ve adı ("17 Black").
        public string NumberLabel => $"{LuckyNumber} {(IsRed(LuckyNumber) ? "Red" : "Black")}";

        public static bool IsRed(int number) => number switch
        {
            1 or 3 or 5 or 7 or 9 or 12 or 14 or 16 or 18 or 19 or 21 or 23 or 25 or 27 or 30 or 32 or 34 or 36 => true,
            _ => false
        };

        public override void NightStart()
        {
            askedTonight = HasPending = Accepted = Resolved = false;
            LastDelta = 0;
            if (Sim is not { } sim) return;
            sim.Played += OnPlayed;
        }

        void OnPlayed(Guest guest, GameTable table, int gain)
        {
            if (askedTonight || G.Skipping || table == null || table.type != "roulette") return;
            if (!IsBigRouletteBet(guest)) return;
            if (Data.lastNight > 0 && G.Night - Data.lastNight < WhaleLuckyTuning.Cooldown) return;
            if (G.Dice("whale lucky").NextDouble() >= WhaleLuckyTuning.TriggerChance) return;
            if (G.Find<Events>() is not { Card: null } events) return;

            PrepareBet(guest.bet);
            askedTonight = true;
            Data.lastNight = G.Night;
            events.Open(EventId);
        }

        /// Gerçekten büyük bir bahis mi? Balinanın büyük eli ya da çok yüksek masa bahsi.
        public static bool IsBigRouletteBet(Guest g) =>
            g != null && (g.kind == GuestType.Whale && g.bet >= WhaleLuckyTuning.MinWhaleBet || g.bet >= WhaleLuckyTuning.MinBigBet);

        internal void PrepareBet(int bet)
        {
            var d = G.Dice("whale lucky num");
            LuckyNumber = 1 + d.Next(36);
            int raw = Mathf.Clamp(Mathf.RoundToInt(bet * 4f / 50f) * 50, WhaleLuckyTuning.MinStake, WhaleLuckyTuning.MaxStake);
            int tierScale = G.Venue?.tier switch { 1 => 600, 2 => 1500, _ => raw };
            Stake = G.Venue?.tier >= 3 ? raw : Mathf.Min(raw, tierScale);
            HasPending = true;
            Accepted = Resolved = false;
            LastDelta = 0;
        }

        internal void ClearPending() => HasPending = false;

        internal void AcceptSpin()
        {
            HasPending = false;
            Accepted = true;
        }

        /// Rulet bırakma anının sonucunu belirler ve gerçek hasılata yansıtır.
        public bool ResolveSpin(bool? forcedHouseWin = null)
        {
            if (Resolved) return LastWonHouse;
            bool houseWins = forcedHouseWin ?? G.Dice("whale lucky spin").NextDouble() < WhaleLuckyTuning.HouseWinChance;
            int delta = houseWins ? WinAmount : -LossAmount;
            G.Add(Stat.Cash, delta, Why);
            if (!houseWins) G.Add(Stat.Reputation, WhaleLuckyTuning.WhaleWinRep, Why);
            Resolved = true;
            LastWonHouse = houseWins;
            LastDelta = delta;
            return houseWins;
        }

        public override void BuildUI(TycoonHud hud) => WhaleLuckyMoment.Stage = sys => WhaleLuckyMoment.Play(hud, sys);

        public override void Dev(DevMenu m)
        {
            m.Button("Whale's lucky number (card)", () =>
            {
                PrepareBet(600);
                G.Find<Events>()?.Open(EventId);
            });
            m.Button("Whale's lucky number (spin)", () =>
            {
                PrepareBet(600);
                AcceptSpin();
                if (WhaleLuckyMoment.Stage == null || !WhaleLuckyMoment.Stage(this)) ResolveSpin();
            });
        }
    }

    /// Balina'nın Uğurlu Sayısı karar kartı. Rastgele takvimden gelmez; yalnız büyük rulet bahsinde açılır.
    public class WhaleLuckyEvent : CardEvent
    {
        static readonly EventText text = new()
        {
            id = WhaleLuckyNumber.EventId,
            title = "Whale's lucky number",
            speaker = Speaker.Celebrity,
            intros = new[]
            {
                "A whale slides {cost} onto {number} at the roulette table. \"One private spin, boss. Take it or leave it.\""
            },
            options = new[]
            {
                new EventOption
                {
                    key = "accept",
                    label = "Spin for it",
                    result = "You signal the croupier. The hall goes quiet as the ball drops."
                },
                new EventOption
                {
                    key = "decline",
                    label = "Keep standard limits",
                    result = "You keep the table at standard limits. The whale shrugs and plays on."
                }
            }
        };

        public override string Id => WhaleLuckyNumber.EventId;
        public override EventText Text => text;
        public override string Default => "decline";
        public override float Weight => 0;
        public override int Cooldown => WhaleLuckyTuning.Cooldown;

        WhaleLuckyNumber Sys => G.Find<WhaleLuckyNumber>();

        public override bool CanHappen() => false;
        public override bool Prepare() => Sys is { HasPending: true };

        public override string Fill(string s) => Sys == null ? s : s
            .Replace("{cost}", Lang.Money(Sys.Stake))
            .Replace("{number}", Sys.NumberLabel);

        public override string Note(string key)
        {
            if (key != "accept" || Sys == null) return null;
            int winPct = Mathf.RoundToInt(WhaleLuckyTuning.HouseWinChance * 100f);
            return $"{winPct}% win {Lang.Money(Sys.WinAmount)} · {100 - winPct}% lose {Lang.Money(Sys.LossAmount)} (+{WhaleLuckyTuning.WhaleWinRep} Rep).";
        }

        public override Outcome Choose(string key)
        {
            if (Sys == null) return Outcome.Done;
            if (key == "accept")
            {
                Sys.AcceptSpin();
                if (G.Skipping || WhaleLuckyMoment.Stage == null || !WhaleLuckyMoment.Stage(Sys))
                    Sys.ResolveSpin();
            }
            else
            {
                Sys.ClearPending();
            }
            return Outcome.Done;
        }
    }
}
