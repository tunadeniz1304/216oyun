using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Sabah bir çalışan konuşur. Pencereyi açmak bekleme süresini değiştirmez.
    public class StaffTips : GameSystem<StaffTips.Save>
    {
        [Serializable] public class Seen { public string key; public int night; }
        [Serializable] public class Save { public List<Seen> seen = new(); }

        static readonly string[] Keys = { "wages", "tables", "power" };
        static readonly string[] Numbers = { "no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten" };
        static string Number(int n) => n < Numbers.Length ? Numbers[n] : n.ToString();

        Staff S => G.Find<Staff>();
        bool CanSpeak => G.Venue != null && S != null && S.All.Count > 0 && G.Find<FirstNight>()?.Guiding != true;
        Seen Picked => Data.seen.FindLast(s => s.night == G.Night);
        public string Today => G.Phase == Phase.Day && CanSpeak && Picked is { } tip ? Text(tip.key) : null;

        string Text(string key)
        {
            switch (key)
            {
                case "wages":
                    return G.Cash < S.Wages ? "Wages are due tonight. We are short." : null;
                case "tables":
                    int empty = S.EmptyTables().Count;
                    if (empty == 0) return null;
                    int tables = S.Tables().Count, dealers = S.Count(Role.Dealer);
                    if (dealers > tables - empty) return "A table has no dealer. Fill the tables.";
                    string count = Number(tables);
                    return $"{char.ToUpperInvariant(count[0])}{count.Substring(1)} {(tables == 1 ? "table" : "tables")}, " +
                        $"{Number(dealers)} {(dealers == 1 ? "dealer" : "dealers")}. Hire {Number(empty)}.";
                case "power":
                    return G.Venue.hall.items.Exists(d => G.OutOfUse(d) == Renovation.NoPower) ? "New wiring runs all machines." : null;
                default: return null;
            }
        }

        public override void DayStart() => Pick(false);

        void Pick(bool force)
        {
            if (!CanSpeak || !force && Picked != null) return;
            foreach (string key in Keys)
            {
                var last = Data.seen.Find(s => s.key == key);
                if (!force && last != null && G.Night - last.night < 5) continue;
                if (Text(key) is not { } tip) continue;
                if (last != null) Data.seen.Remove(last);
                Data.seen.Add(new Seen { key = key, night = G.Night });
                Hud.I?.Toast($"{S.All[0].name}: {tip}", key != "wages"); // yalnız maaş uyarısı kırmızı
                return;
            }
        }

        public override void Dev(DevMenu m) => m.Button("Staff tip now", () => { if (G.Phase == Phase.Day) Pick(true); });
    }
}
