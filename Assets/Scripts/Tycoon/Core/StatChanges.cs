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
        /// Doluysa üstteki göstergelerden değil, özel bir değerdir (ör. "Deniz loyalty").
        public string label;

        /// Isının artması kötüdür, ötekilerin iyi.
        public bool Good => label != null ? amount > 0 : amount > 0 != (stat == Stat.Heat);
        public string Name => label ?? (stat == Stat.Cash ? "Cash" : stat == Stat.Satisfaction ? "Mood" : stat.ToString());
        /// "Heat +8", "Cash −$60", "Deniz loyalty −1"
        public override string ToString() => $"{Name} {(amount < 0 ? "−" : "+")}{(label == null && stat == Stat.Cash ? Lang.Money(Mathf.Abs(amount)) : Mathf.Abs(amount).ToString())}";
    }

    /// Bir işin göstergelerde neyi değiştirdiği. Sayılar elle yazılmaz, G.Changed'den toplanır:
    /// var list = StatChanges.During(G, () => ...);
    public static class StatChanges
    {
        public static List<StatChange> During(Game g, Action act)
        {
            var sum = new Dictionary<Stat, float>();
            void Collect(Stat s, float amount, string why) => sum[s] = sum.GetValueOrDefault(s) + amount;
            var staff = g.Find<Staff>();
            var loyalty = new List<(Worker who, int amount)>();
            void Loyalty(Worker who, int diff)
            {
                int i = loyalty.FindIndex(x => x.who == who);
                if (i >= 0) loyalty[i] = (who, loyalty[i].amount + diff);
                else loyalty.Add((who, diff));
            }
            g.Changed += Collect;
            if (staff != null) staff.LoyaltyChanged += Loyalty;
            try { act(); }
            finally
            {
                g.Changed -= Collect;
                if (staff != null) staff.LoyaltyChanged -= Loyalty;
            }

            var list = new List<StatChange>();
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                if (!sum.TryGetValue(s, out float amount)) continue;
                int seen = Shown(g.Get(s)) - Shown(g.Get(s) - amount);
                if (seen != 0) list.Add(new StatChange { stat = s, amount = seen });
            }
            loyalty.RemoveAll(x => x.amount == 0);
            if (loyalty.Count > 3 && staff != null && loyalty.Count == staff.All.Count && loyalty.TrueForAll(x => x.amount == loyalty[0].amount))
                list.Add(new StatChange { stat = (Stat)(-1), amount = loyalty[0].amount, label = "All staff loyalty" });
            else
                foreach (var (who, diff) in loyalty)
                    list.Add(new StatChange { stat = (Stat)(-1), amount = diff, label = $"{who.name} loyalty" });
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
