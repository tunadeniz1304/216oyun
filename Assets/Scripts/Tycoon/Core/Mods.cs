using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Birden çok sistemin birlikte belirlediği değer.
    /// Örnek: konfor temizlikçiden, koltuktan ve tadilattan gelir. Kimse kimsenin dosyasına dokunmaz.
    /// Yeni bir tür gerekiyorsa kendi dosyanda aç: public static readonly Mod Luck = new("Luck");
    public class Mod
    {
        public readonly string Name; public readonly float Base;
        public Mod(string name, float start = 0) { Name = name; Base = start; }

        // 0'dan başlayanlar toplanır (Add)
        public static readonly Mod Appeal = new("Appeal"), Comfort = new("Comfort"), Security = new("Security"), Privacy = new("Privacy");
        // 1'den başlayanlar çarpılır (Times)
        public static readonly Mod Demand = new("Demand", 1), DrinkIncome = new("Drink income", 1), Costs = new("Costs", 1), HeatGain = new("Heat gain", 1), Breakdown = new("Breakdown", 1);
    }

    /// Bir değere yapılan tek katkı ve nedeni.
    public class ModLine { public Mod mod; public float add; public float times = 1; public string why; }

    /// Sistemlerin katkılarını yazdığı kâğıt.
    public class ModSheet
    {
        internal readonly List<ModLine> lines = new();
        public void Add(Mod mod, float amount, string why) { if (amount != 0) lines.Add(new ModLine { mod = mod, add = amount, why = why }); }
        public void Times(Mod mod, float factor, string why) { if (factor != 1) lines.Add(new ModLine { mod = mod, times = factor, why = why }); }

        /// Önce bütün toplamalar, sonra bütün çarpmalar. Sonuç eksiye düşmez.
        internal float Total(Mod mod)
        {
            float sum = mod.Base, times = 1;
            foreach (var l in lines) if (l.mod == mod) { sum += l.add; times *= l.times; }
            return UnityEngine.Mathf.Max(0, sum * times);
        }
    }
}
