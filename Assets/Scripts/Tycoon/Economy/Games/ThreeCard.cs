using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Üç kart pokeri (#968): 2. mekânda krupiyeli, hızlı kart masası. Ante + Play, kasanın payı %3,37.
    public class ThreeCard : GamePack
    {
        public const float EdgePct = .0337f;
        public override string Key => "threecard";
        public override string EnglishName => "Three card poker";
        public override int Venue => 2;
        // Krupiye kart masası hareketlerini kullanır (PersonDealer).
        public override string Model => "poker";
        public override string HandSound => "card";
        public override string WinSound => "chips";

        public override ItemDef MakeCard()
        {
            var d = Catalog.GameCard("blackjack");
            d.len = new Dim(PackWords.Length, 1.8f, 3.4f, .2f, 2.2f);
            d.wid = new Dim(PackWords.Width, 1.1f, 1.7f, .1f, 1.3f);
            d.a = new Swatch(PackWords.Cloth, Palette.Felts, 1);
            d.b = new Swatch(PackWords.Wood, Palette.Woods, 4);
            d.build = Shapes.ThreeCard;
            return d;
        }

        public override ItemStat MakeStats() => new() { price = 1700, breaks = true };

        public override HouseEdge.GameInfo MakeGame() => new()
        {
            pace = 1.4f, stake = .18f, start = 0,
            rules = new HouseEdge.Rule[] { new() { name = "Ante + Play", edge = EdgePct } },
            wins = new HouseEdge.Win[]
            {
                new() { share = .72f, pays = 1 },
                new() { share = .20f, pays = 2 },
                new() { share = .08f, pays = 5 },
            }
        };

        public override PackRound MakeRound(Transform visual, Built built, int seats) => new ThreeCardRound(visual, built, seats);
    }

    /// Üç kart pokerinin kısa ve sade masa canlandırması (#968).
    /// Kartlar kutudan gelir, yerinde açılır; "Fewer effects" açıkken uçmaz, olduğu yerde açılır.
    public class ThreeCardRound : PackRound
    {
        public const float Sweep = .05f, Dealt = .80f, Land = 1.15f, Seconds = 1.75f, Rest = 1.05f;
        const float Fly = .32f;
        const int CardCount = 3;
        protected override (float land, float seconds, float rest) Times => (Land, Seconds, Rest);

        class SeatHand
        {
            public Transform[] card = new Transform[CardCount];
            public Vector3[] at = new Vector3[CardCount];
            public Quaternion[] lies = new Quaternion[CardCount];
            public int[] face = new int[CardCount];
            public bool plays;
        }

        readonly SeatHand[] seats;
        readonly Mesh[] faces = new Mesh[TableCards.Faces];
        readonly Vector3 shoe;
        readonly List<(SeatHand hand, int card)> order = new();
        bool snapped;

        public ThreeCardRound(Transform visual, Built built, int count)
        {
            shoe = built.shoe;
            for (int i = 0; i < faces.Length; i++)
            {
                if (visual.Find(TableCards.Face(i)) is not { } f) continue;
                faces[i] = f.TryGetComponent(out MeshFilter m) ? m.sharedMesh : null;
                TableBets.Set(f, false);
            }
            seats = new SeatHand[count];
            for (int i = 0; i < count; i++)
            {
                var h = seats[i] = new SeatHand(); float yaw = built.seats[i].yaw;
                for (int c = 0; c < h.card.Length; c++)
                {
                    var t = visual.Find(TableBets.Cards(i, c)); h.card[c] = t;
                    if (t) { h.at[c] = t.localPosition; h.lies[c] = Quaternion.Euler(0, yaw, 0); }
                }
            }
            Clear();
        }

        public override void Begin(IReadOnlyList<int?> results, System.Random dice)
        {
            t = 0; order.Clear(); snapped = false;
            for (int i = 0; i < seats.Length; i++)
            {
                var h = seats[i]; h.plays = i < results.Count && results[i] != null;
                for (int c = 0; c < h.card.Length; c++) if (h.card[c]) TableBets.Set(h.card[c], false);
                if (!h.plays) continue;
                bool won = results[i] > 0;
                for (int c = 0; c < h.card.Length; c++)
                {
                    int face = dice.Next(TableCards.Faces);
                    if (won && c == 0) face = dice.Next(2); // kazananın ilk kartı as ya da papaz
                    h.face[c] = face;
                    if (faces[face] && h.card[c] && h.card[c].TryGetComponent(out MeshFilter m)) m.sharedMesh = faces[face];
                }
            }
            for (int c = 0; c < CardCount; c++)
                for (int i = 0; i < seats.Length; i++) if (seats[i].plays) order.Add((seats[i], c));
        }

        public override void Step(float dt)
        {
            if (t >= Seconds + Rest) return;
            before = t; t += dt;
            if (Effects.Fewer) { if (!snapped) Snap(); return; }
            if (order.Count == 0) return;
            if (Just(Land)) Say("flip");
            float one = (Dealt - Sweep) / order.Count;
            for (int i = 0; i < order.Count; i++)
            {
                var (h, c) = order[i]; var card = h.card[c];
                if (!card) continue;
                float k = (t - Sweep - i * one) / Fly;
                if (k <= 0) { TableBets.Set(card, false); continue; }
                TableBets.Set(card, true);
                card.localPosition = TableBets.Slide(shoe, h.at[c], k);
                float open = Mathf.Clamp01((k - .45f) / .5f);
                card.localRotation = h.lies[c] * Quaternion.Euler(0, 0, 180 * (1 - Mathf.SmoothStep(0, 1, open)));
            }
        }

        /// "Fewer effects": uçuş ve çevirme yok, kartlar yerinde açık durur.
        void Snap()
        {
            snapped = true;
            foreach (var (h, c) in order)
            {
                var card = h.card[c]; if (!card) continue;
                TableBets.Set(card, true);
                card.localPosition = h.at[c];
                card.localRotation = h.lies[c];
            }
        }

        public override Vector3? Hand
        {
            get
            {
                if (t >= Land + .1f) return null;
                if (t < Sweep || order.Count == 0) return shoe;
                float one = (Dealt - Sweep) / Mathf.Max(1, order.Count);
                int now = Mathf.Clamp((int)((t - Sweep) / Mathf.Max(.001f, one)), 0, order.Count - 1);
                var card = order[now].hand.card[order[now].card];
                return card && card.gameObject.activeSelf ? card.localPosition : shoe;
            }
        }

        public override void Hide(int seat)
        {
            if (seat < 0 || seat >= seats.Length) return;
            var h = seats[seat]; h.plays = false;
            for (int c = 0; c < h.card.Length; c++) if (h.card[c]) TableBets.Set(h.card[c], false);
        }

        public override void Clear()
        {
            t = float.MaxValue; order.Clear(); snapped = false;
            if (seats == null) return;
            for (int i = 0; i < seats.Length; i++)
            {
                var h = seats[i]; h.plays = false;
                for (int c = 0; c < h.card.Length; c++)
                {
                    var card = h.card[c]; if (!card) continue;
                    TableBets.Set(card, false);
                    card.localPosition = h.at[c]; card.localRotation = h.lies[c];
                }
            }
        }
    }
}
