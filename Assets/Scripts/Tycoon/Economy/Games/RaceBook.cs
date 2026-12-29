using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Bahis salonunun gişesi (#1008): üç kişi duvardaki ekranlardan aynı yarışı izler, herkes kendi atına oynar. Yalnız "Race book" odasına konur.
    /// Derbi gecesinde kart "maça bahis al" derse o gece bütün salon maça oynar (DerbyEvent, Match).
    public class RaceBookPack : GamePack
    {
        public const string Id = "racebook";
        public override string Key => Id;
        public override string EnglishName => "Race book desk";
        public override string Does => "Guests pick the winner of six horses. Busiest on derby nights.";
        public override int Venue => 3;
        public override bool NeedsDealer => false;
        // Kâğıt kuponla oynanan masadır, dükkânda da masaların yanında durur.
        public override bool Machine => false;
        public override bool HasScreen => false; // ekranı makine ekranı değil, duvarın kendisi (RaceBookRound)
        public override bool SharedRace => true;
        public override string Model => "videopoker";
        public override string HandSound => "derbybell";
        public override string WinSound => "beep";
        public override float? BigPay => Odds[^1];
        public override ItemStat MakeStats() => new() { price = 1500, nightly = 15, appeal = 3, breaks = true };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard("hilo");
            (card.len, card.wid, card.seatsAdjustable, card.variantLabel, card.variants) = (null, null, false, null, null);
            card.a = new Swatch(PackWords.Cloth, new[] { Pal.Red, Pal.GreenDark, Pal.Navy, Pal.Purple, Pal.Charcoal });
            card.b = new Swatch(PackWords.Wood, Palette.Woods);
            card.build = Shapes.RaceBook;
            return card;
        }

        public static readonly string[] Horses = { "RED STAR", "SEA WIND", "BOSPHORUS", "IRON DUKE", "MIDNIGHT", "LUCKY JIM" };
        /// Tahtada yazan oran: 1 koyan kazanınca bunu alır, bahsi de geri döner.
        public static readonly int[] Odds = { 2, 3, 4, 7, 9, 12 };
        static readonly double Sum = Odds.Sum(o => 1.0 / (o + 1));
        /// Atın kazanma ihtimali ödemesiyle ters orantılıdır: hangisine oynanırsa oynansın kasanın payı aynıdır, %7,9.
        public static double Chance(int horse) => 1 / ((Odds[horse] + 1) * Sum);
        public static readonly float Edge = (float)(1 - 1 / Sum);

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 6, stake = .3f, leash = 60,
            rules = new HouseEdge.Rule[] { new() { name = "Fixed odds", edge = Edge } },
            play = (bet, edge, _, dice) => Settle(DrawResult(dice), bet, edge, dice)
        };

        public override int DrawResult(Random dice)
        {
            double pick = dice.NextDouble();
            for (int i = 0; i < Odds.Length; i++) if ((pick -= Chance(i)) < 0) return i;
            return 0;
        }
        /// Oyuncu atını kazanma ihtimaline göre seçer. Gecenin şans düzeltmesi (edge) yalnız bu ihtimali oynatır, ödenen kat değişmez (DerbyPack ile aynı).
        public override int Settle(int result, int bet, float edge, Random dice) =>
            dice.NextDouble() < Chance(result) * (1 - edge) / (1 - Edge) ? -bet * Odds[result] : bet;

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new RaceBookRound(visual, seats);

        /// Odanın sağ duvarında yer arar: ekranlar varsayılan kameraya baksın.
        public static bool FindWall(World w, ItemData d)
        {
            if (Rooms.Area(RoomKind.RaceBook) is not { } room) return false;
            for (float z = room.yMin; z <= room.yMax; z += .05f)
            {
                (d.x, d.z) = (room.xMax - .95f, z);
                w.ClampToRoom(d);
                if (d.rot == 90 && w.CanPlace(d, out _)) return true;
            }
            return false;
        }

        // ---------- derbi gecesi ----------
        /// Maça bahis alınan gece gişe kaç kat çekici ve gelen her müşterinin maç bahsinden kasaya kalan. Öneri.
        /// Üç koltuktaki yarış şansa çok bağlıdır; derbinin kazancı bütün salonun oynadığı maçtan gelir, her zaman artıdır.
        public const int MatchBet = 15;
        /// Öneri (#1167): maça bahis almanın ısısı. Komisere bu kadar ısı düşürtmek kumarhanede ~$1.000, bir derbinin bahsi kadar.
        public const int MatchHeat = 5;
        /// Rapordaki satırı.
        public const string Match = "Match bets";
        public const float DerbyPull = 6;
        public static bool Usable(Game g, ItemData d) => d.type == Id && !d.broken && g.OutOfUse(d) == null;
        /// Çalışan bir gişe var mı?
        public static bool Open(Game g) => g.Venue != null && g.Venue.hall.items.Exists(d => Usable(g, d));
    }

    /// Duvardaki yarış: zil çalar, altı at soldan sağa koşar, kazanan çizgiyi geçince tahtadaki satırı yanar.
    /// "Fewer effects" açıkken atlar sallanmadan kayar, maçtaki top durur.
    public class RaceBookRound : PackRound
    {
        public const float Run = 3.4f;
        /// Resim saniyede bu kadar kez yenilenir.
        const float Frame = 1 / 15f, Stride = .16f;
        protected override (float land, float seconds, float rest) Times => (Run, 4.2f, 1.1f);

        public const string Board = "raceboard";
        public static string Glow(int seat) => TableBets.Live + "bookglow" + seat;

        /// Son dört kazanan, en yenisi başta.
        public readonly List<int> Last = new() { 1, 0, 3, 0 };
        public int Winner { get; private set; } = -1;
        readonly float[] end = new float[RaceBookPack.Odds.Length], sway = new float[RaceBookPack.Odds.Length];
        readonly ScreenCanvas canvas = new(RaceWall.Glass);
        readonly Mesh mesh;
        readonly Transform[] glows;
        readonly bool[] won;
        int next = -1;
        float drawn;

        public RaceBookRound(Transform visual, int seats)
        {
            var part = visual.Find(Board);
            mesh = new Mesh { name = Board };
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<OwnMesh>().mesh = mesh;
            (glows, won) = (new Transform[seats], new bool[seats]);
            for (int i = 0; i < seats; i++) glows[i] = visual.Find(Glow(i));
            Dark();
            Draw();
        }
        /// Tahtanın kendi resmi, eşya kalkınca silinir.
        class OwnMesh : MonoBehaviour { public Mesh mesh; void OnDestroy() => Destroy(mesh); }

        /// Atın aldığı yol: 0 çıkış, 1 çizgi.
        public float Along(int horse)
        {
            float u = Mathf.Clamp01(t / Run);
            return Winner < 0 ? 0 : end[horse] * Mathf.Lerp(u, u * u * (3 - 2 * u), .5f) + sway[horse] * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * 2.5f * u);
        }
        public bool Told => Winner >= 0 && t >= Run;

        public override void Expect(int result) => next = result;

        public override void Begin(IReadOnlyList<int?> results, Random dice)
        {
            Dark();
            // F1'deki denemede hesap yoktur, kazanan burada çekilir
            Winner = next >= 0 ? next : dice.Next(end.Length); next = -1;
            for (int i = 0; i < won.Length; i++) won[i] = i < results.Count && results[i] is > 0;
            for (int i = 0; i < end.Length; i++)
            {
                end[i] = i == Winner ? 1.05f : .82f + .15f * (float)dice.NextDouble();
                sway[i] = .03f + .07f * (float)dice.NextDouble() * (dice.Next(2) * 2 - 1);
            }
            (t, before, drawn) = (0, 0, 0);
            Draw();
        }

        public override void Step(float dt)
        {
            if (t >= Times.seconds + Times.rest) return;
            before = t; t += dt;
            if (before < Run && Mathf.Floor(t / Stride) > Mathf.Floor(before / Stride)) Say("peg", .75f + .1f * (Mathf.FloorToInt(t / Stride) % 3));
            bool told = Just(Run);
            if (told)
            {
                Last.Insert(0, Winner);
                Last.RemoveAt(Last.Count - 1);
                for (int i = 0; i < glows.Length; i++) TableBets.Set(glows[i], won[i]);
            }
            if (!told && t - drawn < Frame) return;
            drawn = t;
            Draw();
        }

        void Draw()
        {
            canvas.Clear();
            RaceWall.Draw(canvas, this, t == float.MaxValue ? 0 : t);
            canvas.Into(mesh);
        }

        void Dark() { foreach (var g in glows) TableBets.Set(g, false); }
        public override void Hide(int seat) { if (seat >= 0 && seat < glows.Length) { won[seat] = false; TableBets.Set(glows[seat], false); } }
        /// Herkes kalkınca atlar çıkışa döner, sonuçlar tahtada kalır.
        public override void Clear()
        {
            if (t == float.MaxValue) return;
            (t, next, Winner) = (float.MaxValue, -1, -1);
            Dark();
            Draw();
        }
    }
}
