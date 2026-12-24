using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bir işin değiştirdiği gösterge. amount üstteki göstergede okunan farktır: 9,6 artan ısı 0'dan 10'a çıktıysa 10.
    public struct StatChange
    {
        public Stat stat;
        public int amount;

        /// Isının artması kötüdür, ötekilerin iyi.
        public bool Good => amount > 0 != (stat == Stat.Heat);
        public string Name => stat == Stat.Cash ? "Cash" : stat.ToString();
        /// "Heat +8", "Cash −$60"
        public override string ToString() => $"{Name} {(amount < 0 ? "−" : "+")}{(stat == Stat.Cash ? Lang.Money(Mathf.Abs(amount)) : Mathf.Abs(amount).ToString())}";
    }

    /// Bir işin göstergelerde neyi değiştirdiği. Sayılar elle yazılmaz, G.Changed'den toplanır:
    /// var list = StatChanges.During(G, () => ...);
    public static class StatChanges
    {
        public static List<StatChange> During(Game g, Action act)
        {
            var sum = new Dictionary<Stat, float>();
            void Collect(Stat s, float amount, string why) => sum[s] = sum.GetValueOrDefault(s) + amount;
            g.Changed += Collect;
            try { act(); }
            finally { g.Changed -= Collect; }

            var list = new List<StatChange>();
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                if (!sum.TryGetValue(s, out float amount)) continue;
                int seen = Shown(g.Get(s)) - Shown(g.Get(s) - amount);
                if (seen != 0) list.Add(new StatChange { stat = s, amount = seen });
            }
            return list;
        }

        /// Göstergede yazan sayı (TycoonHud ile aynı yuvarlama).
        static int Shown(float v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        /// Tek cümle: "Trust −2, reputation −1." Değişen yoksa boş.
        public static string Sentence(List<StatChange> list)
        {
            if (list.Count == 0) return "";
            string text = string.Join(", ", list).ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text[1..] + ".";
        }
    }
}
