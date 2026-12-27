using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kasa bankosunun kasiyerleri (#693): işe alınır, maaş alır ve bir bankoya atanır. Banko, gişesi kadar kasiyer alır.
    /// Krupiye gibi Worker.table bankonun numarasıdır.
    public partial class Staff
    {
        public static bool IsDesk(ItemData d) => d.type == "cashier";
        /// Bankonun gişe sayısı (ItemShapes.Cashier ile aynı).
        public static int Windows(ItemData d) => Mathf.Max(1, Mathf.RoundToInt(d.len / 1.4f));

        /// Salondaki bankolar, alınış sırasıyla.
        public List<ItemData> Desks()
        {
            var list = G.Venue?.hall.items.FindAll(IsDesk) ?? new List<ItemData>();
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }
        public List<Worker> CashiersOf(int desk) => desk == 0 ? new() : Data.workers.FindAll(w => w.Role == Role.Cashier && w.table == desk);
        /// Bankosu olan ve onu bekleyen kasiyer.
        bool AtDesk(Worker w) => w.Role == Role.Cashier && w.table != 0 && G.Venue?.hall.items.Exists(d => d.id == w.table && IsDesk(d)) == true;

        /// Çalışan bankolardaki kasiyerlerin yeteneği (#850).
        public List<int> Tellers()
        {
            var list = new List<int>();
            foreach (var d in Desks()) if (G.OutOfUse(d) == null) foreach (var w in CashiersOf(d.id)) list.Add(w.skill);
            return list;
        }

        int AllWindows() { int n = 0; foreach (var d in Desks()) n += Windows(d); return n; }
        /// Boş gişesi olan ilk banko.
        ItemData OpenDesk() => Desks().Find(d => CashiersOf(d.id).Count < Windows(d));
        /// Kasiyeri olmayan gişeler.
        public int EmptyWindows() { int n = 0; foreach (var d in Desks()) n += Mathf.Max(0, Windows(d) - CashiersOf(d.id).Count); return n; }

        /// desk 0: bankodan al. Bütün gişeler doluysa en az yetenekli olan yerini bırakır.
        void SeatAtDesk(Worker w, int desk)
        {
            if (desk != 0 && w.table != desk && G.Venue?.hall.items.Find(d => d.id == desk && IsDesk(d)) is { } d)
            {
                var there = CashiersOf(desk);
                there.Sort((a, b) => a.skill != b.skill ? a.skill.CompareTo(b.skill) : a.id.CompareTo(b.id));
                for (int i = 0; i <= there.Count - Windows(d); i++) there[i].table = 0;
            }
            w.table = desk;
            Changed?.Invoke();
        }

        /// Boştaki kasiyerleri boş gişelere yollar. Kaç kişi yerleşti?
        public int FillDesks()
        {
            int n = 0;
            foreach (var w in Data.workers)
            {
                if (w.Role != Role.Cashier || AtDesk(w)) continue;
                if (OpenDesk() is not { } desk) break;
                w.table = desk.id;
                n++;
            }
            if (n > 0) Changed?.Invoke();
            return n;
        }
    }
}
