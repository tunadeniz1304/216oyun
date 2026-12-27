using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hangi kart ne zaman gelecek: sabit geceler, olasılık ve bekleme.
    public partial class Events
    {
        const float FixedAt = 8, First = 14, Last = 62, Gap = 12;

        // ---------- sıklık (#499, ölçümü BalanceReport'ta) ----------
        /// Bu geceden sonra daha çok kart gelir: oyunun sonu boş geçmesin.
        public const int LateFrom = Tuning.Nights - 15;
        /// Hiç kartsız gece ve en çok tek kartlı gece ihtimali; kalanı iki kart.
        const double None = .3, One = .75, LateNone = .1, LateOne = .5;

        /// Bu gece kaç rastgele kart? r: 0 ile 1 arası zar.
        public static int CardsOn(int night, double r)
        {
            if (night <= 2) return 0; // ilk iki gece rastgele kart yok
            bool late = night > LateFrom;
            return r < (late ? LateNone : None) ? 0 : r < (late ? LateOne : One) ? 1 : 2;
        }

        /// Az görülen kart öne geçer: hiç gelmemişin payı üç, bir kez gelmişin bir buçuk katıdır.
        public static float Rare(int times) => times switch { 0 => 3, 1 => 1.5f, _ => 1 };
        float Share(CardEvent c) => c.Weight * Rare(TimesSeen(c.Id));

        /// Aynı kart her gelişinde bir sonrakini geciktirir: ikinci bekleyiş iki, üçüncüsü üç katıdır (#552).
        /// gap: ilk bekleyiş, gece. Hiç gelmediyse beklemez.
        public bool Rested(string id, int gap) =>
            Data.seen.Find(s => s.id == id) is not { } seen || seen.night != G.Night && G.Night - seen.night >= gap * Mathf.Max(1, seen.times) + seen.rest;

        /// Kartın bir sonraki gelişini bu kadar gece daha geciktirir (3.1'in zammı ve bonusu, #600, #645). 0: olağan bekleyiş.
        internal void RestMore(string id, int nights) { if (Data.seen.Find(s => s.id == id) is { } seen) seen.rest = nights; }

        /// Bu gece gelecek kartlar: saniye ve numara. id null: anı gelince seçilir.
        readonly List<(float at, string id)> planned = new();
        System.Random pickDice;

        void PlanDay()
        {
            Data.waiting.Clear();
            Data.nightCards = 0;

            var fix = FixedTonight();
            if (fix != null && fix.Morning) Data.waiting.Add(fix.Id);

            bool boat = Find(BoatNight.Card)?.CanHappen() == true && BoatNumbers.Due(G.Night, G.Venue?.tier ?? 0);
            if (boat) Data.waiting.Add(BoatNight.Card);

            var dice = G.Dice("cards");
            int count = CardsOn(G.Night, dice.NextDouble());
            if (fix != null || boat) count = Mathf.Min(count, 1);

            for (int i = 0; i < count; i++)
            {
                var card = PickRandom(dice, c => true);
                if (card == null) break;
                if (card.Morning) Data.waiting.Add(card.Id);
                else Data.nightCards++;
            }
        }

        /// Bu gecenin yeri belli kartı: sabit olay ya da kahvehane hikâyesinin sıradaki kartı.
        CardEvent FixedTonight()
        {
            int tier = G.Venue?.tier ?? 0;
            var card = Find(EventCalendar.Fixed(G.Night, tier) ?? EventCalendar.StoryOn(G.Night, tier, NightSeen)) as CardEvent;
            // rastgele de gelebilen kart yeni gelmişse o gece ikinci kez gelmez
            return card == null || EventCalendar.OnlyFixed(card.Id) || EventCalendar.FirstNight(card.Id) > 0 || Rested(card.Id, card.Cooldown) ? card : null;
        }

        /// Şartı tutan kartlardan ağırlığa göre biri, yoksa null.
        CardEvent PickRandom(System.Random dice, Predicate<CardEvent> also)
        {
            var fit = new List<CardEvent>();
            float total = 0;
            foreach (var e in events)
            {
                if (e is not CardEvent c || !Eligible(c) || !also(c)) continue;
                fit.Add(c);
                total += Share(c);
            }
            if (fit.Count == 0) return null;

            double at = dice.NextDouble() * total;
            foreach (var c in fit)
            {
                at -= Share(c);
                if (at < 0) return c;
            }
            return fit[^1];
        }

        bool Eligible(CardEvent c)
        {
            if (c.Weight <= 0 || (G.Venue?.tier ?? 0) < c.MinTier) return false;
            if (EventCalendar.OnlyFixed(c.Id) || c.Unspoken) return false;
            int first = EventCalendar.FirstNight(c.Id);
            if (first > 0 && G.Night <= first) return false;
            if (Data.waiting.Contains(c.Id) || Card?.what == c || queue.Contains(c)) return false;
            return Rested(c.Id, c.Cooldown) && c.CanHappen();
        }

        void PlanNight()
        {
            planned.Clear();
            if (G.Skipping)
            {
                Data.waiting.Clear();
                return;
            }

            var fix = FixedTonight();
            if (fix != null && !fix.Morning) planned.Add((FixedAt, fix.Id));

            var dice = G.Dice("card times");
            var times = new List<float>();
            for (int tries = 0; tries < 100 && times.Count < Data.nightCards; tries++)
            {
                float at = First + (float)dice.NextDouble() * (Last - First);
                if (times.Exists(t => Mathf.Abs(t - at) < Gap)) continue;
                times.Add(at);
                planned.Add((at, null));
            }
            pickDice = G.Dice("card pick");
        }

        void TickCards()
        {
            for (int i = 0; i < planned.Count; i++)
            {
                if (G.Clock < planned[i].at) continue;
                var id = planned[i].id ?? PickRandom(pickDice, c => !c.Morning)?.Id;
                planned.RemoveAt(i--);
                if (id != null) Open(id);
            }
        }

        /// Bekleyen gündüz kartını açar. Ekranda EventView her kare çağırır.
        public void Step()
        {
            if (G.Phase is Phase.Over or Phase.Report) Drop();
            if (G.Phase != Phase.Day || G.Skipping || Card != null) return;

            if (G.Find<HouseWay>()?.Asks == true && Open(HouseWay.Card)) return; // yeni mekânın ilk sabahı (#849)
            while (Data.waiting.Count > 0)
            {
                if (Open(Data.waiting[0])) return;
                Data.waiting.RemoveAt(0); // yazılmamış ya da artık olamaz
            }
        }
    }
}
