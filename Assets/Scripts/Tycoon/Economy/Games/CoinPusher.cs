using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Jeton itici (#969): atılan jeton rafa düşer, raf öne gider, kenardan düşen jetonlar oyuncunundur. Çalışan istemez.
    public class CoinPusher : GamePack
    {
        public override string Key => "coinpusher";
        public override string EnglishName => "Coin pusher";
        public override int Venue => 2;
        public override string Does => "Coins that fall off the edge go to the player. You set the payout.";
        public override bool NeedsDealer => false;
        // Camın ardında gerçek jetonlar var, ekran yok.
        public override bool HasScreen => false;
        public override string Model => "videopoker";
        public override string HandSound => "coinpusher";
        public override string WinSound => "slot";
        /// Ödeme yüzdeyle ayarlanır, slot gibi. Sayılar öneridir.
        public override HouseEdge.GameInfo MakeGame() => new()
        {
            machine = true, pace = 2.2f, stake = .14f, minPayout = 86, maxPayout = 96, start = 92,
            wins = new HouseEdge.Win[] { new() { share = .65f, pays = 1 }, new() { share = .28f, pays = 3 }, new() { share = .07f, pays = 8 } }
        };
        public override ItemDef MakeCard()
        {
            var card = Catalog.GameCard(Model);
            card.a = new Swatch(card.a.label, new[] { Pal.Purple, Pal.Navy, Pal.RedDark, Pal.GreenDark, Pal.Charcoal });
            card.build = Shapes.CoinPusher;
            return card;
        }
        public override ItemStat MakeStats() => new() { price = 900, nightly = 15, breaks = true };
        public override PackRound MakeRound(Transform visual, Built built, int seats) => new CoinRound(visual);
    }

    /// Makinedeki el: jeton rafa düşer, raf öne gidip gelir, kazanınca kenardaki jetonlar tepsiye dökülür.
    /// "Fewer effects" açıkken raf yerinde durur, jetonlar yerinde belirir.
    public class CoinRound : PackRound
    {
        const float Drop = .3f, Out = .4f, Edge = .85f, Gap = .07f, Fall = .22f, Land = 1.35f, Back = 1.7f, Rest = .4f, Reach = .1f;
        public const int Prize = 5;
        protected override (float land, float seconds, float rest) Times => (Land, Back, Rest);

        public const string Shelf = "shelf";
        public static string Thrown => TableBets.Live + "coin";
        public static string Won(int i) => $"{TableBets.Live}won{i}";

        readonly Transform shelf, thrown; readonly Vector3 shelfAt, thrownAt;
        readonly Transform[] won = new Transform[Prize]; readonly Vector3[] wonAt = new Vector3[Prize];
        bool prize;

        public CoinRound(Transform visual)
        {
            shelf = visual.Find(Shelf); shelfAt = shelf.localPosition; thrown = visual.Find(Thrown); thrownAt = thrown.localPosition;
            for (int i = 0; i < Prize; i++) { won[i] = visual.Find(Won(i)); wonAt[i] = won[i].localPosition; }
            Clear();
        }

        /// Tepsiye kaç jeton düştü ve raf ne kadar önde (testler).
        public int Fallen { get { int n = 0; foreach (var w in won) if (w.gameObject.activeSelf) n++; return n; } }
        public float Pushed01 => (shelfAt.z - shelf.localPosition.z) / Reach;

        public override void Begin(IReadOnlyList<int?> results, System.Random dice)
        {
            Clear(); t = 0;
            prize = results.Count > 0 && results[0] is > 0;
        }

        public override void Step(float dt)
        {
            if (t >= Back + Rest) return;
            before = t; t += dt;
            bool still = Effects.Fewer;
            float ahead = still ? 0 : Mathf.SmoothStep(0, 1, (t - Out) / (Edge - Out)) * (1 - Mathf.SmoothStep(0, 1, (t - Land) / (Back - Land)));
            var push = Vector3.back * (Reach * ahead);
            shelf.localPosition = shelfAt + push;
            TableBets.Set(thrown, true);
            float drop = still ? 0 : 1 - Mathf.Clamp01(t / Drop);
            thrown.localPosition = thrownAt + push + Vector3.up * (.4f * (1 - (1 - drop) * (1 - drop)));
            if (Just(Drop)) Say("coinpusher");
            if (!prize) return;
            for (int i = 0; i < Prize; i++)
            {
                float k = (t - Edge - i * Gap) / Fall;
                if (k <= 0) continue;
                if (i == 0 && Just(Edge)) Say("chips", 1.15f);
                TableBets.Set(won[i], true);
                // Yatağın kenarından tepsiye: önce öne kayar, sonra hızlanarak düşer
                k = still ? 1 : Mathf.Clamp01(k);
                won[i].localPosition = wonAt[i] + new Vector3(0, .09f * (1 - k * k), .1f * (1 - k));
            }
        }

        public override void Hide(int seat) => Clear();
        public override void Clear()
        {
            t = float.MaxValue; prize = false; shelf.localPosition = shelfAt;
            TableBets.Set(thrown, false);
            foreach (var w in won) TableBets.Set(w, false);
        }
    }
}
