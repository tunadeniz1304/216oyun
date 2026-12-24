using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rapordaki tek satır: hangi gösterge, neden, ne kadar.
    [Serializable] public class ReportLine { public Stat stat; public string why; public float amount; public int times; public bool day; }

    /// Aynı türden eşyaların bir gecede yaktığı elektrik.
    [Serializable] public class PowerLine { public string type; public int count, amount; }

    /// Bir günün defteri. Sabahtan gecenin sonuna kadar her değişiklik nedeniyle birlikte buraya yazılır.
    [Serializable]
    public class NightReport
    {
        public int night;
        public float[] start = new float[5], end = new float[5];
        public List<ReportLine> lines = new();
        /// O gün ilgilenilen olayların adları.
        public List<string> solved = new();
        /// Elektriği yakan eşyalar, en çok yakandan başlayarak.
        public List<PowerLine> power = new();
        /// Oyuncunun kaçırmaması gereken kısa cümleler: ödenmeyen maaş, ayrılan çalışan.
        public List<string> notes = new();
        /// Sevindiren kısa cümleler: ödenen senet.
        public List<string> good = new();

        public float Start(Stat s) => start[(int)s];
        public float End(Stat s) => end[(int)s];

        public float Total(Stat s) { float t = 0; foreach (var l in lines) if (l.stat == s) t += l.amount; return t; }
        /// day = true: gündüz alışverişi, false: gecenin kendisi.
        public float Total(Stat s, bool day) { float t = 0; foreach (var l in lines) if (l.stat == s && l.day == day) t += l.amount; return t; }

        /// Gecenin kârı: gecenin para toplamı, alınan ve ödenen anapara sayılmaz. Faiz giderdir.
        /// Ünlü şarkıcının ücreti ve borcu gündüz kapatanın faizi (#544) gündüz ödenir ama gecenin gideridir.
        public int Profit
        {
            get
            {
                float t = 0;
                foreach (var l in lines)
                    if (l.stat == Stat.Cash && (!l.day || l.why is StarNight.Fee or Debt.Interest) && l.why != Debt.BankLoan && l.why != Debt.SharkLoan) t += l.amount;
                return Mathf.RoundToInt(t);
            }
        }

        /// Aynı nedenin satırları birleşir. Birbirini götüren satır (al, geri al) silinir.
        internal void Write(Stat s, float amount, string why, bool day)
        {
            var l = lines.Find(x => x.stat == s && x.day == day && x.why == why);
            if (l == null) lines.Add(l = new ReportLine { stat = s, why = why, day = day });
            l.amount += amount; l.times++;
            if (day && Math.Abs(l.amount) < .001f) lines.Remove(l);
        }
    }
}
