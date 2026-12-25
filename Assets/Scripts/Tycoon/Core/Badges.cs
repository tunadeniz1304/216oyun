using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Bir rozet: nasıl kazanıldığı oyuncuya yazar.
    public class Badge
    {
        public string key, name, how;
        public Ico icon;
        /// Duvardaki madalyanın ve özetin rengi.
        public Pal colour;
        /// Yalnız 60. gecenin sonunda bakılır: "hiç" diyenler sonradan kazanılmaz.
        public bool atTheEnd;
        public Func<Game, CareerBook, bool> done;
    }

    /// 60 geceyi bitirince verilen rozetler (#672). Oyuna etkisi yoktur: özette ve salonun duvarındaki çerçevede görünür (Trophies.Board).
    /// Kazanılan geri alınmaz. Yeni rozet listenin sonuna eklenir: duvardaki yeri sırasından gelir.
    public static class Badges
    {
        // eşikler öneridir
        public const int BackRoomNights = 20, Whales = 3, Crowd = 120, Fortune = 250000, Run = 20;

        public static readonly Badge[] All =
        {
            new() { key = "no-loan", name = "No strings", how = "Never take a loan", icon = Ico.Coin, colour = Pal.Green, atTheEnd = true, done = (_, b) => b.WholeStory && !b.Data.borrowed },
            new() { key = "no-bribe", name = "Clean hands", how = "Never pay a bribe", icon = Ico.Shield, colour = Pal.Blue, atTheEnd = true, done = (_, b) => b.WholeStory && b.Data.bribes == 0 },
            new() { key = "no-raid", name = "Quiet door", how = "Finish without a police raid", icon = Ico.Door, colour = Pal.Navy, atTheEnd = true, done = (g, _) => g.CountOf(Police.Counter) == 0 },
            new() { key = "back-room", name = "Old neighbour", how = $"Spend {BackRoomNights} nights in the back room", icon = Ico.Tea, colour = Pal.Orange, done = BackRoom },
            new() { key = "whales", name = "Whale watcher", how = $"Host {Whales} whales", icon = Ico.Seven, colour = Pal.Teal, done = (g, _) => g.Find<Goals>()?.Whales >= Whales },
            new() { key = "first", name = "Top of the city", how = "Become number one in the city", icon = Ico.Star, colour = Pal.Red, done = (g, _) => g.Find<Goals>()?.IsDone(Goals.NumberOne) == true },
            new() { key = "crowd", name = "Full house", how = $"Welcome {Crowd} guests in one night", icon = Ico.Queue, colour = Pal.Purple, done = (_, b) => b.Data.nights.Exists(n => n.guests >= Crowd) },
            new() { key = "fortune", name = "Deep pockets", how = $"Hold {Lang.Money(Fortune)} in cash", icon = Ico.Lock, colour = Pal.GreenDark, done = (g, _) => g.Cash >= Fortune },
            new() { key = "steady", name = "Steady hand", how = $"Make a profit {Run} nights in a row", icon = Ico.Moon, colour = Pal.Charcoal, done = (_, b) => NightLog.BestRun(b.Data.nights) >= Run },
            new() { key = "hasan", name = "Good neighbour", how = "Give Hasan Amca his old paper back", icon = Ico.Heart, colour = Pal.Pink, done = (g, _) => g.Find<CoffeeHouse>()?.Data.paper == CoffeeHouse.Give },
            new() { key = "trust", name = "Fair name", how = "Finish with high customer trust", icon = Ico.Guest, colour = Pal.Yellow, atTheEnd = true, done = (g, _) => g.Trust == TrustLevel.High },
            new() { key = "hot-summer", name = "Hot summer", how = "Finish on Hot summer", icon = Ico.Heat, colour = Pal.RedDark, atTheEnd = true, done = (g, _) => g.Core.difficulty == Level.HotSummer },
        };

        public static Badge Of(string key) => Array.Find(All, b => b.key == key);

        /// Defter başından beri tutuluyorsa gecelerden sayılır. Eski kayıtta kulübün ilk gecesinden önceki bütün geceler arka odanındır.
        static bool BackRoom(Game g, CareerBook book)
        {
            int nights = book.Data.nights.Count(n => n.tier == 1);
            if (!book.WholeStory) nights = Math.Max(nights, (book.NightOf(CareerBook.Opening(2)) is var next and > 0 ? next : g.Venue is { tier: 1 } ? g.Night : g.Venue?.moved ?? 1) - 1);
            return nights >= BackRoomNights;
        }

        /// Şimdi kazanılan ve daha verilmemiş rozetler. finished: 60. gece şu an bitti.
        public static List<Badge> New(Game g, CareerBook book, bool finished) =>
            All.Where(b => !book.Data.badges.Contains(b.key) && (finished || !b.atTheEnd) && b.done(g, book)).ToList();

        /// Duvardaki çerçevenin hangi madalyaları dolu? Her bit listedeki sıradır.
        public static int Mask(Game g)
        {
            var earned = g?.Find<CareerBook>()?.Data.badges;
            int mask = 0;
            if (earned != null) for (int i = 0; i < All.Length; i++) if (earned.Contains(All[i].key)) mask |= 1 << i;
            return mask;
        }
    }
}
