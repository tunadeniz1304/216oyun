using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Her masa ve makinenin bu salondaki son yedi gecesi.
    public class TableBook : GameSystem<TableBook.Save>
    {
        [Serializable] public class Save { public List<Book> books = new(); }
        [Serializable] public class Book
        {
            public int id;
            public string type;
            public List<Entry> nights = new();
            public int Total => nights.Sum(n => n.take);
        }
        [Serializable] public class Entry
        {
            public int night, take, occupancy, mood;
            public string closed;
        }

        public override void MovedIn() => Data.books.Clear();
        public override void Loaded() { Data.books ??= new(); DropSold(); }

        bool InHall(Book b) => G.Venue?.hall is { } h && (h.items.Exists(d => d.id == b.id && d.type == b.type) || h.box.Exists(d => d.id == b.id && d.type == b.type));
        /// Gündüz satılanın kaydı gece sonuna kadar durur: satış geri alınırsa geçmişi de gelsin.
        void DropSold() => Data.books.RemoveAll(b => !InHall(b));

        public Book Of(int id) => Data.books.Find(b => b.id == id && InHall(b));

        void Record(ItemData d, Entry entry)
        {
            var book = Data.books.Find(b => b.id == d.id);
            if (book == null) Data.books.Add(book = new Book { id = d.id, type = d.type });
            book.nights.Add(entry);
            if (book.nights.Count > Game.WeekNights) book.nights.RemoveAt(0);
        }

        // Her müşteri masada oynadığı son eldeki keyfiyle bir kez sayılır.
        readonly Dictionary<int, Dictionary<Guest, float>> moods = new();
        public override int Order => 1;
        public override void NightStart()
        {
            moods.Clear();
            if (G.Find<NightShift>()?.Sim is { } sim) sim.Played += (guest, table, _) =>
            {
                if (!moods.TryGetValue(table.id, out var at)) moods[table.id] = at = new();
                at[guest] = guest.mood;
            };
        }

        public override void NightEnd(NightReport report)
        {
            if (G.OnBoat) return; // salonun defteri olduğu gibi kalır (#844)
            DropSold();
            if (G.Find<NightShift>()?.Sim is not { } sim) return;
            foreach (var t in sim.Plan.tables)
            {
                var d = G.Venue.hall.items.Find(x => x.id == t.id && x.type == t.type);
                if (d == null) continue;
                Record(d, new Entry { night = G.Night, take = t.take, occupancy = t.Occupancy,
                    mood = moods.TryGetValue(t.id, out var at) ? Math.Max(1, (int)Math.Round(at.Values.Average())) : 0,
                    closed = t.open ? null : G.OutOfUse(d) ?? "Closed" });
            }
            moods.Clear();
        }

        public override void Dev(DevMenu m)
        {
            if (G.Venue == null) return;
            m.Row("Last 7 nights", () =>
            {
                if (!Data.books.Exists(InHall)) return "No nights played yet.";
                var sorted = Data.books.Where(InHall).OrderBy(b => b.Total).ToList();
                string Name(Book b) => $"{HouseEdge.Of(b.type).name} #{b.id} {Lang.Money(b.Total)}";
                return $"Best {Name(sorted.Last())}, worst {Name(sorted.First())}";
            });
            m.Button("Heat map", () => { if (TycoonHud.I && TycoonHud.I.TryGetComponent<HeatMap>(out var map)) map.Toggle(); });
            m.Button("Fill 7 nights", () =>
            {
                Data.books.Clear();
                foreach (var d in G.Venue.hall.items)
                {
                    if (HouseEdge.Of(d.type) == null) continue;
                    int occupancy = 15 + Data.books.Count % 3 * 38;
                    for (int i = Game.WeekNights; i > 0; i--)
                        Record(d, new Entry { night = G.Night - i, take = occupancy * 6 - 160 + i * 10, occupancy = occupancy, mood = 20 + occupancy / 2 });
                }
            });
        }
    }
}
