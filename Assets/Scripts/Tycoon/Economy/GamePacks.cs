using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    public abstract class GamePack : ItemPack
    {
        public abstract HouseEdge.GameInfo MakeGame();
        public virtual bool NeedsDealer => true;
        /// Yalnız kendi mekânının dükkânında mı satılır (#1009)? Sonraki mekâna kutuyla götürülen yine çalışır.
        public virtual bool OnlyHere => true;
        /// Masa kaç krupiyeyle açılır?
        public virtual int Dealers => 1;
        // Aynı atışta bütün bahisler aynı tam katla ödenir.
        public virtual bool SharedRoll => false;
        /// Herkes aynı anda aynı yarışı izler ama kendi bahsine oynar (#932): sonuç bir kez çekilir (DrawResult), her bahis ona göre ayrı ödenir (Settle).
        public virtual bool SharedRace => false;
        public virtual int DrawResult(Random dice) => 0;
        /// Dönen sayı kasanın kazancıdır.
        public virtual int Settle(int result, int bet, float edge, Random dice) => bet;
        /// Saat kaç dakikada bir çekiliş yapar? 0: her müşterinin eli kendi sırasında oynanır.
        public virtual int DrawMinutes => 0;
        /// Yer bulamayıp barda bekleyen de buradan oynar mı? Yalnız DrawMinutes ile.
        public virtual bool FromBar => false;
        /// Oynanırken çevresine seyirci toplar mı?
        public virtual bool DrawsCrowd => false;
        public virtual bool HasScreen => !NeedsDealer;
        /// Elektrikle mi çalışır? Krupiyesiz masa makine sayılmaz (Renovation.IsMachine).
        public virtual bool Machine => !NeedsDealer;
        public virtual string Model => HasScreen ? "videopoker" : "hilo";
        /// Krupiyenin el hareketleri (PersonBody.DealerMoves). Model başka bir oyununsa oyun kendi adını verir (#1172).
        public virtual string DealerKind => Model;
        public override ItemDef MakeCard() => Catalog.GameCard(Model);
        public override ItemStat MakeStats() => new() { price = 500, breaks = true };
        public virtual string HandSound => HasScreen ? "beep" : TableSounds.Of(Model) ?? "flip";
        public virtual string WinSound => HasScreen ? "beep" : WinSignature.Sound(Model) ?? "chips";
        public virtual float? BigPay => null;

        // Boşsa modelin kartı, zarı ya da çarkı kullanılır.
        public virtual PackRound MakeRound(Transform visual, Built built, int seats) => null;

        // Varsayılan ekran kabinin camında üç makara gösterir.
        public virtual ScreenFrame Frame
        {
            get { var f = ScreenArt.Frame(Model); f.cols = 36; f.rows = 33; return f; }
        }
        public virtual MachineRound ScreenHand(float pays, Random dice) => MachineGames.Reels(pays, dice);
        public virtual void Draw(ScreenCanvas canvas, MachineRound hand, float time, int look) =>
            ScreenArt.Draw(canvas, "slot", hand, time, look);
        /// Camın dışında oynayan parçalar (kol, ampul) ve uzanan eller. Her kare çağrılır; el bitince hand boş gelir. item galeride boş olabilir.
        public virtual void Pose(Transform visual, PlacedItem item, MachineRound hand, float time, float dt) { }
    }

    // Her masaya bir kez kurulur. Sonuçlar koltuk sırasıyla gelir, boş yer null.
    public class PackRound : TableRound
    {
        /// Zarı atan oyuncunun eli nereye uzanır?
        public virtual Vector3? ThrowerHand(int seat) => null;
        /// Uzanan el sol el mi? Tutulacak şey oyuncunun solundaysa (#1172).
        public virtual bool LeftHand(int seat) => false;
        /// Hesabın çektiği ortak sonuç (GamePack.SharedRace): sıradaki el bunu gösterir.
        public virtual void Expect(int result) { }
        internal float ResultAt => Times.land;
        /// Sonuç 0 ise bahis kasaya gitmez, oyuncuya geri döner.
        public virtual bool TieReturns => false;
        /// Bu elde kaybedenlerin bahsinin yarısı geri mi döner (Under and over 7, #1126)? Begin'den sonra bellidir.
        public virtual bool HalfBack => false;
        public virtual void Begin(IReadOnlyList<int?> results, Random dice) => t = 0;
        protected override (float land, float seconds, float rest) Times => (.5f, 1f, 1f);
        public override Vector3? Hand => null;
        public override void Step(float dt) => t += dt;
        public override void Clear() => t = float.MaxValue;
    }

    public static class GamePacks
    {
        static int version = -1;
        static HouseEdge.GameInfo[] games;
        static readonly Dictionary<string, GamePack> packs = new();

        internal static HouseEdge.GameInfo[] Games
        {
            get
            {
                if (Catalog.OldMode) return HouseEdge.BuiltIn;
                Refresh();
                return games;
            }
        }

        static void Refresh()
        {
            if (version == ItemPacks.Version) return;
            var list = new List<HouseEdge.GameInfo>(HouseEdge.BuiltIn);
            packs.Clear();
            foreach (var item in ItemPacks.All)
            {
                if (item is not GamePack pack) continue;
                if (list.Exists(g => g.key == pack.Key)) throw new System.InvalidOperationException("Duplicate game key: " + pack.Key);
                var game = pack.MakeGame();
                if (game.wins is not { Length: > 0 } && (game.play == null || pack.BigPay == null))
                    throw new System.InvalidOperationException("Provide wins or play and BigPay for " + pack.Key);
                game.key = pack.Key;
                game.name = pack.EnglishName;
                list.Add(game);
                packs.Add(game.key, pack);
            }
            games = list.ToArray();
            version = ItemPacks.Version;
        }

        public static GamePack Of(string key)
        {
            if (key == null || Catalog.OldMode) return null;
            Refresh();
            return packs.TryGetValue(key, out var pack) ? pack : null;
        }

        public static string ModelOf(string key) => Of(key)?.Model ?? key;
    }
}
