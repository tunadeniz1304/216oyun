using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Tombala (#966): herkes kart alır, kafesten numara çekilir, kartını dolduran ortadaki parayı alır. Çalışan istemez.
    public class Tombala : GamePack
    {
        /// Kasa her kart parasının bu kadarını tutar. Öneridir: esnaf %8e kadar aldırmaz, kumarbaz daha fazlasına da (NightNumbers.Types).
        public const float HouseShare = .08f;
        /// Kazanan bahsinin dört katını alır. Bu büyük kazançtır: bağırır, salon dönüp bakar (HallCheer).
        public const int Prize = 4, Players = 4;

        public const string Sound = "tombala";
        public override string Key => "tombala";
        public override string EnglishName => "Tombala";
        public override int Venue => 1;
        public override string Does => "Everyone buys a card. The first full card wins the pot. No dealer needed.";
        public override bool NeedsDealer => false;
        public override bool HasScreen => false;
        // Kafes elle çevrilir, elektrik istemez.
        public override bool Machine => false;
        public override string Model => "hilo";
        public override string HandSound => Sound;
        public override string WinSound => "cheer";
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 4, stake = .1f,
            rules = new HouseEdge.Rule[] { new() { name = "House keeps 8%", edge = HouseShare } },
            wins = new HouseEdge.Win[] { new() { share = 1, pays = Prize } }
        };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard("hilo");
            (card.len, card.wid, card.seatsAdjustable, card.build) = (null, null, false, Shapes.Tombala);
            return card;
        }
        public override ItemStat MakeStats() => new() { price = 450, appeal = 2, breaks = true };
        public override PackRound MakeRound(Transform visual, Built built, int seats) => new TombalaRound(visual, seats, turners: new[] { 2, 0 });
    }

    /// Masadaki el: kafesi yanındaki oyuncu (bingoda çağırıcı) kolundan çevirir (#1172), toplar sırayla oluğa iner, herkesin kartında işaretler birikir, kazananın kartı dolar.
    /// Kola yakın iki sandalye de boşsa kafes kendi kendine dönmez, toplar yine iner. "Fewer effects" açıkken kafes dönmez, toplar yerinde belirir.
    public class TombalaRound : PackRound
    {
        const float Spin = 1.1f, First = .5f, Gap = .28f, Land = 2.1f, Seconds = 2.6f, Rest = 1.4f;
        /// El kola bu kadar saniyede varır, kafes ondan sonra döner; el Turned'e kadar koldadır.
        public const float Grab = .15f, Turned = Grab + Spin;
        /// Kolun tutulacak yeri, kafesin kendi ölçüsünde.
        public static readonly Vector3 TombalaGrip = new(.277f, 0, .05f), BingoGrip = new(-.37f, 0, .07f);
        public const int Balls = 5, Marks = 5;
        protected override (float land, float seconds, float rest) Times => (Land, Seconds, Rest);

        public const string Cage = "cage";
        public static string Ball(int i) => $"{TableBets.Live}ball{i}";
        public static string Mark(int seat, int i) => $"{TableBets.Live}{seat}mark{i}";
        /// Dolu kartın altın çerçevesi.
        public static string Full(int seat) => $"{TableBets.Live}{seat}full";

        readonly Transform cage; readonly Transform[] balls = new Transform[Balls]; readonly Vector3[] at = new Vector3[Balls];
        readonly Transform[][] marks; readonly Transform[] full; readonly int[] want;
        /// Kartın dolması için kaç işaret gerekir, top kaç saniyede yerine varır (bingo ikisini de değiştirir).
        readonly int need; readonly float fall; readonly string sound;


        /// Kola eli yeten sandalyeler, öncelik sırasıyla. null: kafesi görevli çevirir.
        readonly int[] turners;
        /// Bu el kafesi çeviren sandalye, yoksa -1.
        public int Turner { get; private set; } = -1;
        bool Turns => (turners == null || Turner >= 0) && !Effects.Fewer;

        public TombalaRound(Transform visual, int count, int need = Marks, float fall = .22f, string sound = Tombala.Sound, int[] turners = null)
        {
            this.turners = turners;
            (this.need, this.fall, this.sound) = (need, fall, sound);
            cage = visual.Find(Cage);
            for (int i = 0; i < Balls; i++) { balls[i] = visual.Find(Ball(i)); at[i] = balls[i].localPosition; }
            marks = new Transform[count][]; full = new Transform[count]; want = new int[count];
            for (int i = 0; i < count; i++)
            {
                marks[i] = new Transform[need]; full[i] = visual.Find(Full(i));
                for (int m = 0; m < need; m++) marks[i][m] = visual.Find(Mark(i, m));
            }
            Clear();
        }

        /// Karttaki işaret sayısı ve kartın dolup dolmadığı (testler).
        public int Marked(int seat) { int n = 0; foreach (var m in marks[seat]) if (m.gameObject.activeSelf) n++; return n; }
        public bool IsFull(int seat) => full[seat].gameObject.activeSelf;

        public override void Begin(IReadOnlyList<int?> results, System.Random dice)
        {
            Clear(); t = 0;
            if (turners != null) foreach (int s in turners) if (Turner < 0 && s < results.Count && results[s] != null) Turner = s;
            for (int i = 0; i < want.Length; i++)
                want[i] = i < results.Count && results[i] is { } r ? r > 0 ? need : dice.Next(1, need) : 0;
        }

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt;
            bool still = Effects.Fewer;
            if (Turns && t < Turned + dt) cage.localRotation = Quaternion.Euler(360 * Mathf.SmoothStep(0, 1, (t - Grab) / Spin), 0, 0);
            for (int i = 0; i < Balls; i++)
            {
                float k = (t - First - i * Gap) / fall;
                if (k <= 0) continue;
                if (Just(First + i * Gap)) Say(sound, 1 + i * .06f);
                TableBets.Set(balls[i], true);
                balls[i].localPosition = still || k >= 1 ? at[i] : TableBets.Slide(new Vector3(cage.localPosition.x + .1f, at[i].y + .06f, at[i].z), at[i], k);
                if (k < 1) continue;
                // Her top en çok bir işaret koyar; sonuncusu kazananın kartını doldurur.
                for (int s = 0; s < want.Length; s++) if (i + need >= Balls && i + need - Balls < want[s]) TableBets.Set(marks[s][i + need - Balls], true);
            }
            if (t >= Land) for (int s = 0; s < want.Length; s++) if (want[s] == need) TableBets.Set(full[s], true);
        }

        /// Çevirenin eli kolla birlikte döner.
        public override Vector3? ThrowerHand(int seat) => seat == Turner && Turns && t < Turned ? cage.localPosition + cage.localRotation * TombalaGrip : null;

        /// Kol, öndeki oyuncunun solundadır.
        public override bool LeftHand(int seat) => seat == 0 && ThrowerHand(seat) != null;

        public override void Hide(int seat)
        {
            want[seat] = 0;
            if (seat == Turner) Turner = -1; // kalktı: kol olduğu yerde kalır
            foreach (var m in marks[seat]) TableBets.Set(m, false);
            TableBets.Set(full[seat], false);
        }
        public override void Clear()
        {
            t = float.MaxValue; cage.localRotation = Quaternion.identity;
            foreach (var b in balls) TableBets.Set(b, false);
            for (int i = 0; i < want.Length; i++) Hide(i);
        }
    }
}
