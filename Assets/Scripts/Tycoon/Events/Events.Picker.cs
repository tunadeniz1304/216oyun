using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hangi kart ne zaman gelecek: sabit geceler, olasılık ve bekleme.
    public partial class Events
    {
        const float FixedAt = 8, First = 14, Last = 62, Gap = 12;

        /// Bu gece gelecek kartlar: saniye ve numara. id null: anı gelince seçilir.
        readonly List<(float at, string id)> planned = new();
        System.Random pickDice;

        void PlanDay()
        {
            Data.waiting.Clear();
            Data.nightCards = 0;

            var fix = FixedTonight();
            if (fix != null && fix.Morning) Data.waiting.Add(fix.Id);

            var dice = G.Dice("cards");
            int count = 0;
            if (G.Night > 2) // ilk iki gece rastgele kart yok
            {
                double r = dice.NextDouble();
                count = r < .3 ? 0 : r < .75 ? 1 : 2;
            }
            if (fix != null) count = Mathf.Min(count, 1);

            for (int i = 0; i < count; i++)
            {
                var card = PickRandom(dice, c => true);
                if (card == null) break;
                if (card.Morning) Data.waiting.Add(card.Id);
                else Data.nightCards++;
            }
        }

        /// Bu gecenin yeri belli kartı: sabit olay ya da kahvehane hikâyesinin sıradaki kartı.
        CardEvent FixedTonight() => Find(EventCalendar.Fixed(G.Night) ?? EventCalendar.StoryOn(G.Night, G.Venue?.tier ?? 0, NightSeen)) as CardEvent;

        /// Şartı tutan kartlardan ağırlığa göre biri, yoksa null.
        CardEvent PickRandom(System.Random dice, Predicate<CardEvent> also)
        {
            var fit = new List<CardEvent>();
            float total = 0;
            foreach (var e in events)
            {
                if (e is not CardEvent c || !Eligible(c) || !also(c)) continue;
                fit.Add(c);
                total += c.Weight;
            }
            if (fit.Count == 0) return null;

            double at = dice.NextDouble() * total;
            foreach (var c in fit)
            {
                at -= c.Weight;
                if (at < 0) return c;
            }
            return fit[^1];
        }

        bool Eligible(CardEvent c)
        {
            if (c.Weight <= 0 || (G.Venue?.tier ?? 0) < c.MinTier) return false;
            if (EventCalendar.OnlyFixed(c.Id)) return false;
            int first = EventCalendar.FirstNight(c.Id);
            if (first > 0 && G.Night <= first) return false;
            if (Data.waiting.Contains(c.Id) || Card?.what == c || queue.Contains(c)) return false;
            var seen = Data.seen.Find(s => s.id == c.Id);
            if (seen != null && (seen.night == G.Night || G.Night - seen.night < c.Cooldown)) return false;
            return c.CanHappen();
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

            while (Data.waiting.Count > 0)
            {
                if (Open(Data.waiting[0])) return;
                Data.waiting.RemoveAt(0); // yazılmamış ya da artık olamaz
            }
        }
    }
}
