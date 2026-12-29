using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Dev slot (#973): iki kişi aynı dönüşe oynar. Sağdaki kolu iki eliyle çeker, soldaki düğmeye basar. Seyirci toplar.
    public class GiantSlotPack : GamePack
    {
        public const string Id = "giantslot";
        public override string Key => Id;
        public override string EnglishName => "Giant slot";
        public override string Does => "Two guests share every spin and a crowd gathers. You set the payout.";
        public override int Venue => 3;
        public override bool NeedsDealer => false;
        public override bool SharedRoll => true;
        public override bool DrawsCrowd => true;
        public override string HandSound => "giantslot";
        public override ItemStat MakeStats() => new() { price = 2500, nightly = 40, appeal = 6, breaks = true };
        public override ItemDef MakeCard()
        {
            var card = base.MakeCard();
            card.a = new Swatch(card.a.label, Palette.Machines, Array.IndexOf(Palette.Machines, Pal.Red));
            card.build = Shapes.GiantSlot;
            return card;
        }

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Koltuk başına saniyede bahis küçük slotla aynı: 3 saniyede bir el, üç katı bahis.
            machine = true, pace = 3, stake = .27f, minPayout = 85, maxPayout = 95, start = 90,
            wins = new HouseEdge.Win[] { new() { share = .5f, pays = 2 }, new() { share = .35f, pays = 5 }, new() { share = .15f, pays = 20 } }
        };

        public override ScreenFrame Frame => GiantReels.Glass;
        public override MachineRound ScreenHand(float pays, Random dice)
        {
            var r = MachineGames.Reels(pays, dice);
            return new GiantRound { pays = r.pays, stops = r.stops };
        }
        public override void Draw(ScreenCanvas canvas, MachineRound hand, float time, int look) => GiantReels.Draw(canvas, hand as GiantRound, time, look);
        public override void Pose(Transform visual, PlacedItem item, MachineRound hand, float time, float dt) => GiantReels.Pose(visual, item, hand as GiantRound, time, dt);
    }

    /// Büyük makaralar ağır döner, soldan sağa durur.
    public class GiantRound : SlotRound
    {
        public static float Stop(int reel) => .9f + reel * .5f;
        public override float? EndAt => Stop(2);
        public override float Hold => .8f;
    }

    /// Keno (#973): seksen sayılı duvar panosu. Saat her on dakika ilerlediğinde yirmi sayı çekilir, barda bekleyen de oynar.
    public class KenoPack : GamePack
    {
        public const string Id = "kenoboard";
        public override string Key => Id;
        public override string EnglishName => "Keno";
        public override string Does => "Draws every ten minutes. Guests waiting at the bar play too.";
        public override int Venue => 3;
        public override bool NeedsDealer => false;
        public override int DrawMinutes => 10;
        public override bool FromBar => true;
        public override float? BigPay => Three - 1;
        public override string HandSound => "keno";
        public override ItemStat MakeStats() => new() { price = 1500, nightly = 15, appeal = 2, breaks = true };
        public override ItemDef MakeCard()
        {
            var card = base.MakeCard();
            card.a = new Swatch(PackWords.Frame, Palette.Frames);
            card.build = Shapes.KenoBoard;
            return card;
        }

        public const int Numbers = 80, Drawn = 20, Picks = 3;
        /// Üç sayıdan ikisi ya da üçü çıkana ödenen kat, bahis dahil.
        const int Two = 4, Three = 26;
        /// Yirmi sayı çekilirken üç sayının üçünün ve tam ikisinin çıkma ihtimali.
        const double HitThree = 20.0 * 19 * 18 / (80.0 * 79 * 78), HitTwo = 3 * 20.0 * 19 * 60 / (80.0 * 79 * 78);
        /// %8,4: esnafın ve gece vardiyasının katlandığı kadar.
        public const float Edge = (float)(1 - Two * HitTwo - Three * HitThree);

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            // Büyük ödemesi seyrek: şans düzeltmesi video poker gibi uzun.
            pace = Tuning.NightLength * 10 / Tuning.MinutesOpen(3), stake = .06f, leash = 60,
            rules = new HouseEdge.Rule[] { new() { name = "Pick 3 numbers", edge = Edge } },
            play = Ticket
        };

        static int Hits(Random dice)
        {
            int hits = 0;
            for (int i = 0; i < Picks; i++) if (dice.Next(Numbers - i) < Drawn - hits) hits++;
            return hits;
        }

        static int Ticket(int bet, float edge, float setting, Random dice)
        {
            // Geceki şans düzeltmesi bazı kazançları ya da kayıpları yeniden çeker (plinko gibi).
            double luck = (1 - edge) / (1 - Edge);
            int hits = Hits(dice);
            if (hits > 1 && dice.NextDouble() > luck) hits = 0;
            else if (hits < 2 && dice.NextDouble() < (luck - 1) / (1 - HitTwo - HitThree)) hits = Hits(dice);
            return bet - bet * (hits switch { 3 => Three, 2 => Two, _ => 0 });
        }

        public override ScreenFrame Frame => KenoLights.Glass;
        public override MachineRound ScreenHand(float pays, Random dice)
        {
            var left = new List<int>();
            for (int i = 1; i <= Numbers; i++) left.Add(i);
            var drawn = new int[Drawn];
            for (int i = 0; i < Drawn; i++)
            {
                int at = dice.Next(left.Count);
                drawn[i] = left[at];
                left.RemoveAt(at);
            }
            return new KenoRound { pays = pays, numbers = drawn };
        }
        public override void Draw(ScreenCanvas canvas, MachineRound hand, float time, int look) => KenoLights.Draw(canvas, hand as KenoRound, time);
    }

    /// numbers: çıkan yirmi sayı, yanma sırasıyla.
    public class KenoRound : MachineRound
    {
        public const float Start = .08f, Gap = .045f;
        public int[] numbers;
        public override float? EndAt => Start + Gap * numbers.Length;
        public override float Hold => .3f; // sıradaki çekilişten önce biter
        /// Bu anda kaç sayı yanıyor?
        public int Lit(float time) => time < Start ? 0 : Effects.Fewer ? numbers.Length : Mathf.Min(numbers.Length, 1 + (int)((time - Start) / Gap));
    }
}
