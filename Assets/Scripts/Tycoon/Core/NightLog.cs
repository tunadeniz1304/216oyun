using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Geçmiş bir gecenin özeti (#672). Kariyer defteri (CareerBook) tutar. Alan eklenir, silinmez, adı değişmez.
    [Serializable]
    public class NightPast
    {
        public int night, tier, income, cost, profit, cash;
        /// -1: bilinmiyor. Defterden önceki kayıtta gecelerin yalnız kârı vardır.
        public int guests = -1, satisfaction = -1, heat = -1;
        /// O gece baskın geldi mi?
        public bool raid;
        public bool Known => guests >= 0;
    }

    /// Geçmiş gecelerden okunanlar. Ekrandan bağımsızdır, testte de çalışır.
    public static class NightLog
    {
        /// Sınırsız oyunda kayıt büyümesin diye tutulan en çok gece.
        public const int Most = 400;

        /// Biten gecenin satırı. guests: o gece gelen müşteri.
        public static NightPast Of(Game g, NightReport r, int guests, bool raid)
        {
            float income = r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.amount > 0 && l.why != Debt.BankLoan && l.why != Debt.SharkLoan).Sum(l => l.amount);
            int earned = Mathf.RoundToInt(income), profit = r.Profit;
            return new NightPast
            {
                night = r.night, tier = g.Venue?.tier ?? 1, income = earned, cost = earned - profit, profit = profit, cash = g.Cash,
                guests = guests, satisfaction = Mathf.RoundToInt(g.Get(Stat.Satisfaction)), heat = Mathf.RoundToInt(g.Get(Stat.Heat)), raid = raid
            };
        }

        /// Aynı gece iki kere yazılmaz, sıra bozulmaz.
        public static void Write(List<NightPast> all, NightPast night)
        {
            all.RemoveAll(n => n.night >= night.night);
            all.Add(night);
            if (all.Count > Most) all.RemoveRange(0, all.Count - Most);
        }

        /// Defterden önceki kayıt: yalnız bilinen son gecelerin kârı yazılır (CoreData.week).
        public static void FromWeek(List<NightPast> all, Game g)
        {
            if (all.Count > 0 || g.Report is not { } last) return;
            var week = g.Core.week;
            for (int i = 0; i < week.Count; i++)
            {
                int night = last.night - week.Count + 1 + i;
                if (night > 0) all.Add(new NightPast { night = night, tier = TierOn(g, night), profit = week[i] });
            }
        }

        /// O gece hangi mekândaydık? Satılan mekân kayıttan silinir (OldVenues): o zaman bir önceki mekân sayılır.
        public static int TierOn(Game g, int night)
        {
            foreach (var v in g.Core.past) if (night >= v.moved && night < v.left) return v.tier;
            return g.Venue is not { } now ? 1 : night >= now.moved ? now.tier : Math.Max(1, now.tier - 1);
        }

        /// nights: son kaç gece, 0 hepsi. tier: hangi mekân, 0 hepsi.
        public static List<NightPast> Pick(IReadOnlyList<NightPast> all, int nights, int tier)
        {
            var list = all.Where(n => tier == 0 || n.tier == tier).ToList();
            if (nights > 0 && list.Count > 0) { int from = list[^1].night - nights; list.RemoveAll(n => n.night <= from); }
            return list;
        }

        /// Arka arkaya en çok kaç gece kâr edildi?
        public static int BestRun(IReadOnlyList<NightPast> all)
        {
            int best = 0, run = 0;
            for (int i = 0; i < all.Count; i++)
            {
                run = all[i].profit <= 0 ? 0 : i > 0 && all[i].night == all[i - 1].night + 1 ? run + 1 : 1;
                best = Math.Max(best, run);
            }
            return best;
        }

        /// Eksenin yuvarlak sayıları: sıfır hep içeride, en çok dört aralık.
        public static (float low, float high, float step) Scale(float min, float max)
        {
            min = Mathf.Min(0, min);
            max = Mathf.Max(0, max);
            if (max - min < 1) max = min + 4;
            for (double ten = 1; ; ten *= 10)
                foreach (double k in new[] { 1, 2, 2.5, 5 })
                {
                    double step = ten * k;
                    if (step != Math.Floor(step)) continue; // 2.5 dolar olmasın
                    double low = Math.Floor(min / step) * step, high = Math.Ceiling(max / step) * step;
                    if ((high - low) / step <= 4) return ((float)low, (float)high, (float)step);
                }
        }
    }
}
