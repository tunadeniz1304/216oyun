using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Babanin masadaki hamlesi.
    public enum BossAction { Check, Raise }

    /// Babanin gozlemlenebilir ipucu: blof yaparken altin yuzugunu cevirir.
    public enum BossTell { Steady, RingTwist }

    /// Oyuncunun tek eldeki secimi.
    public enum BossMove { Call, Bluff, Fold }

    /// Tek el duellosunun sonucu.
    public enum BossDuelResult { Pending, Won, Lost, Folded }

    /// Standart 52'lik desteden tek kart.
    public readonly struct PlayingCard
    {
        public readonly int Rank; // 2..14 (11=J, 12=Q, 13=K, 14=A)
        public readonly int Suit; // 0=Spades, 1=Hearts, 2=Diamonds, 3=Clubs

        public PlayingCard(int rank, int suit)
        {
            Rank = rank;
            Suit = suit;
        }

        public string RankText => Rank switch
        {
            14 => "A",
            13 => "K",
            12 => "Q",
            11 => "J",
            _ => Rank.ToString()
        };

        public string SuitText => Suit switch
        {
            0 => "S",
            1 => "H",
            2 => "D",
            _ => "C"
        };

        public string Label => RankText + SuitText;
        public bool IsRed => Suit == 1 || Suit == 2;
    }

    /// Birebir gercekci tek el kumar/blof mantigi (saf C#, EditMode testleriyle dogrulanir).
    public class BossHandGame
    {
        public readonly PlayingCard[] PlayerHand = new PlayingCard[2];
        public readonly PlayingCard[] BossHand = new PlayingCard[2];
        public readonly BossAction BossMoveChoice;
        public readonly bool BossIsBluffing;
        public readonly BossTell Tell;

        public BossDuelResult Result { get; private set; } = BossDuelResult.Pending;
        public BossMove? PlayerMove { get; private set; }
        public string Summary { get; private set; } = "";

        public int PlayerScore => ScoreOf(PlayerHand[0], PlayerHand[1]);
        public int BossScore => ScoreOf(BossHand[0], BossHand[1]);

        public BossHandGame(System.Random rng, bool? forceBluff = null)
        {
            var deck = new List<PlayingCard>(52);
            for (int s = 0; s < 4; s++)
                for (int r = 2; r <= 14; r++)
                    deck.Add(new PlayingCard(r, s));

            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }

            PlayerHand[0] = deck[0];
            PlayerHand[1] = deck[1];

            if (forceBluff.HasValue)
            {
                // Test ve F1 denemesi icin kontrollu el secimi
                bool wantBluff = forceBluff.Value;
                int b0 = -1, b1 = -1;
                for (int i = 2; i < deck.Count && b0 < 0; i++)
                {
                    for (int j = i + 1; j < deck.Count; j++)
                    {
                        int sc = ScoreOf(deck[i], deck[j]);
                        bool weak = sc < 155 && deck[i].Rank != deck[j].Rank;
                        bool strong = sc >= 175 || deck[i].Rank == deck[j].Rank;
                        if ((wantBluff && weak) || (!wantBluff && strong))
                        {
                            b0 = i; b1 = j; break;
                        }
                    }
                }
                BossHand[0] = b0 >= 0 ? deck[b0] : deck[2];
                BossHand[1] = b1 >= 0 ? deck[b1] : deck[3];
                BossMoveChoice = BossAction.Raise;
                BossIsBluffing = wantBluff;
                Tell = wantBluff ? BossTell.RingTwist : BossTell.Steady;
                return;
            }

            BossHand[0] = deck[2];
            BossHand[1] = deck[3];
            int bossScore = BossScore;

            if (bossScore >= 165)
            {
                BossMoveChoice = rng.NextDouble() < 0.85 ? BossAction.Raise : BossAction.Check;
                BossIsBluffing = false;
                Tell = BossTell.Steady;
            }
            else
            {
                bool bluff = rng.NextDouble() < 0.58;
                BossMoveChoice = bluff ? BossAction.Raise : BossAction.Check;
                BossIsBluffing = bluff;
                Tell = bluff ? BossTell.RingTwist : BossTell.Steady;
            }
        }

        public static int ScoreOf(PlayingCard a, PlayingCard b)
        {
            if (a.Rank == b.Rank) return 200 + a.Rank * 15;
            int hi = Math.Max(a.Rank, b.Rank);
            int lo = Math.Min(a.Rank, b.Rank);
            return hi * 14 + lo;
        }

        public BossDuelResult Play(BossMove move)
        {
            if (Result != BossDuelResult.Pending) return Result;
            PlayerMove = move;

            if (move == BossMove.Fold)
            {
                Result = BossDuelResult.Folded;
                Summary = "You pushed the ledger back and paid the standard tribute.";
                return Result;
            }

            if (move == BossMove.Bluff)
            {
                if (BossIsBluffing)
                {
                    Result = BossDuelResult.Won;
                    Summary = "The Boss flinched and folded. You called his bluff.";
                    return Result;
                }
                // Baba blof yapmiyorsa guclu eliyle blofunu yakalar
                Result = BossDuelResult.Lost;
                Summary = "He was not bluffing. He snapped your raise and took the ledger.";
                return Result;
            }

            // Call
            Result = PlayerScore >= BossScore ? BossDuelResult.Won : BossDuelResult.Lost;
            Summary = Result == BossDuelResult.Won
                ? "Your hand beat the Boss on the table."
                : "The Boss turned over the stronger hand.";
            return Result;
        }
    }

    /// Babanin harac defteri masada: kazanirsan donem boyu harac yok, kaybedersen uc kati.
    public class BossTribute : GameSystem<BossTribute.Save>
    {
        [Serializable]
        public class Save
        {
            public int waivedTier;
            public int tripledTier;
            public int wonCount;
            public int lostCount;
            public int lastOutcome; // 0: yok/fold, 1: kazandi, -1: kaybetti
            public int lastVenuePlayed;
            public int invitedTier;
        }

        public const string WonCounter = "boss_duel_won";
        public const string LostCounter = "boss_duel_lost";

        bool dismissedToday;
        UnityEngine.UIElements.VisualElement offerPanel;
        UnityEngine.UIElements.Label offerSub;

        int Tier => Math.Clamp(G?.Venue?.tier ?? 1, 1, DebtNumbers.Protection.Length);
        public int BaseProtection => DebtNumbers.Protection[Tier - 1];

        /// Bu donemde (mekanda) harac indirimi kazanildi mi?
        public bool WaivedThisVenue => G?.Venue != null && Data.waivedTier == Tier;

        /// Bu donemde (mekanda) harac uc katina cikti mi?
        public bool TripledThisVenue => G?.Venue != null && Data.tripledTier == Tier;

        /// Oyuncu su an babanin davetini kabul edip masaya oturabilir mi?
        public bool CanAcceptDuel => G?.Venue != null && GameMode.HouseEdge && Data.invitedTier == Tier && Data.lastVenuePlayed < Tier && !dismissedToday;

        bool ShouldShowOffer() => CanAcceptDuel && !BossTributeScene.On && (Hud.I == null || !Hud.I.CardOpen);

        /// Dis sistemlerin (orn. GangEvent) harac carpanini okumasi icin.
        public static bool IsWaived(Game g) => g?.Find<BossTribute>()?.WaivedThisVenue == true;
        public static bool IsTripled(Game g) => g?.Find<BossTribute>()?.TripledThisVenue == true;
        public static float Factor(Game g) => IsWaived(g) ? 0.5f : IsTripled(g) ? 3f : 1f;
        public static int Multiplier(Game g) => IsWaived(g) ? 1 : IsTripled(g) ? 3 : 1;

        public override void MovedIn()
        {
            Data.waivedTier = 0;
            Data.tripledTier = 0;
            Data.invitedTier = 0;
            dismissedToday = false;
            RefreshOfferUI();
        }

        public override void Loaded()
        {
            BossTributeScene.ForceClose();
            dismissedToday = false;
            RefreshOfferUI();
        }

        public override void DayStart()
        {
            dismissedToday = false;
            // DayStart icinde faz henuz Day'e gecmedigi icin Phase.Day aranmaz; davet acilir, oyuncu elle kabul eder
            if (G.Venue != null && Data.lastVenuePlayed < Tier && G.Night >= 5 && !G.Skipping && !G.OnBoat && GameMode.HouseEdge)
            {
                Data.invitedTier = Tier;
            }
            RefreshOfferUI();
        }

        /// Oyuncu gunduz panelinden daveti kabul edip duelloyu baslatir.
        public bool AcceptDuel()
        {
            if (!CanAcceptDuel || G.Phase != Phase.Day || BossTributeScene.On) return false;
            Data.lastVenuePlayed = Tier;
            Data.invitedTier = 0;
            RefreshOfferUI();
            if (BossTributeScene.I != null) BossTributeScene.I.Begin(this);
            return true;
        }

        /// Oyuncu bugunluk daveti erteler; ertesi sabah tekrar sorulabilir.
        public void DeclineDuelToday()
        {
            dismissedToday = true;
            RefreshOfferUI();
        }

        /// Duello sonucunu dogrudan ekonomiye ve donem haracina isler.
        public void ApplyResult(BossDuelResult result)
        {
            int tier = Tier;
            Data.lastVenuePlayed = Math.Max(Data.lastVenuePlayed, tier);

            if (result == BossDuelResult.Won)
            {
                Data.waivedTier = tier;
                Data.tripledTier = 0;
                Data.wonCount++;
                Data.lastOutcome = 1;
                G.Count(WonCounter);
                Hud.I?.Toast("You won! Tribute halved for this venue.", true);
            }
            else if (result == BossDuelResult.Lost)
            {
                Data.tripledTier = 0;
                Data.waivedTier = 0;
                Data.lostCount++;
                Data.lastOutcome = -1;
                G.Count(LostCounter);
                int penalty = BaseProtection * 3;
                G.Add(Stat.Cash, -penalty, "Boss tribute (3x)");
                Hud.I?.Toast($"Lost! Paid 3x tribute ({Lang.Money(penalty)}).", false);
            }
            else if (result == BossDuelResult.Folded)
            {
                Data.lastOutcome = 0;
                int normal = BaseProtection;
                G.Add(Stat.Cash, -normal, "Protection money");
                Hud.I?.Toast($"Folded. Paid {Lang.Money(normal)}.", false);
            }
        }

        public void ResetStatus()
        {
            Data.waivedTier = 0;
            Data.tripledTier = 0;
            Data.lastOutcome = 0;
            Data.lastVenuePlayed = 0;
            Data.invitedTier = 0;
            dismissedToday = false;
            RefreshOfferUI();
        }

        public override void BuildUI(TycoonHud hud)
        {
            offerPanel = hud.Panel("BossTributeOffer", Slot.Right, When.Day, "BossTribute", ShouldShowOffer);
            offerPanel.AddToClassList("bt-offer");
            offerPanel.Add(Hud.Text("THE BOSS'S LEDGER", "bt-offer-title"));
            offerSub = Hud.Text("", "bt-offer-sub");
            offerPanel.Add(offerSub);
            var row = TycoonHud.Box("bt-offer-row", offerPanel);
            row.Add(Hud.Btn(null, "Sit down", () =>
            {
                if (!AcceptDuel()) Hud.I?.Toast("Only available by day");
            }, null, "bt-offer-btn bt-offer-main"));
            row.Add(Hud.Btn(null, "Later", DeclineDuelToday, null, "bt-offer-btn"));
            RefreshOfferUI();
        }

        void RefreshOfferUI()
        {
            if (offerPanel == null) return;
            bool show = ShouldShowOffer();
            offerPanel.style.display = show ? UnityEngine.UIElements.DisplayStyle.Flex : UnityEngine.UIElements.DisplayStyle.None;
            if (show && offerSub != null)
                offerSub.text = $"One hand: win 50% off tribute, lose 3x ({Lang.Money(BaseProtection * 3)}).";
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Venue tribute", () => WaivedThisVenue ? "Halved (50%)" : TripledThisVenue ? "Tripled (3x)" : $"Normal ({Lang.Money(BaseProtection)})");
            m.Row("Boss Ledger record", () => $"W:{Data.wonCount} L:{Data.lostCount} Last:{Data.lastOutcome}");
            m.Button("Show Boss Ledger Invite", () => { Data.lastVenuePlayed = 0; Data.invitedTier = Tier; dismissedToday = false; RefreshOfferUI(); CloseDev(); });
            m.Button("Play Boss Tribute (FPS)", () => { CloseDev(); BossTributeScene.StartFromDev(this); });
            m.Button("Boss Tribute: Force Bluff", () => { CloseDev(); BossTributeScene.StartFromDev(this, forceBluff: true); });
            m.Button("Boss Tribute: Force Strong", () => { CloseDev(); BossTributeScene.StartFromDev(this, forceBluff: false); });
            m.Button("Reset Tribute Status", ResetStatus);
        }

        static void CloseDev()
        {
            var dev = UnityEngine.Object.FindFirstObjectByType<DevMenu>();
            if (dev && DevMenu.On) dev.Toggle();
        }
    }
}
