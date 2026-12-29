using UnityEngine;

namespace Casino.Tycoon
{
    /// Bingo (#984): tombalanın büyüğü. Sahnedeki çağırıcı topları okur, yirmi kişi aynı çekilişe oynar.
    public class Bingo : GamePack
    {
        /// Kasa her kart parasının bu kadarını tutar; tombaladaki gibi esnafın aldırmadığı en yüksek pay. Öneridir.
        public const float HouseShare = .08f;
        public const int Players = 20, Marks = 3;

        public const string Sound = "bingo";
        public override string Key => "bingo";
        public override string EnglishName => "Bingo";
        public override int Venue => 2;
        public override string Does => "Twenty seats, one caller on stage. Needs a lot of floor.";
        // Kendi adı: krupiye kart dağıtmaz, sahnede durur.
        public override string Model => Key;
        public override string HandSound => Sound;
        public override string WinSound => "cheer";
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 6, stake = .1f,
            rules = new HouseEdge.Rule[] { new() { name = "House keeps 8%", edge = HouseShare } },
            wins = new HouseEdge.Win[] { new() { share = .75f, pays = 4 }, new() { share = .25f, pays = 14 } }
        };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard("hilo");
            (card.len, card.wid, card.seatsAdjustable, card.build) = (null, null, false, Shapes.Bingo);
            (card.variantLabel, card.variants) = (null, null);
            return card;
        }
        public override ItemStat MakeStats() => new() { price = 2000, breaks = true };
        public override PackRound MakeRound(Transform visual, Built built, int seats) => new TombalaRound(visual, seats, Marks, .45f, Sound);
    }
}
