using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Masa defteri, eksi kasada satış sorusu ve kapı uyarısı (#677). Resimler Builds/book_*.png.
    public static class TableBookGallery
    {
        [MenuItem("Casino/Masa Defteri Galerisi")]
        public static void Run() => PlayGallery.Run("DEFTER", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("book_" + name);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));

        static IEnumerator Walk()
        {
            CheckText = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            G.Set(Stat.Cash, 9000, "test");
            var ids = new int[2];
            for (int i = 0; i < 2; i++) { var d = Catalog.Get(i == 0 ? "roulette" : "slot").NewData(); (d.x, d.z) = (i * 3 - 1.5f, 0); World.I.Add(d); yield return 3; ids[i] = World.I.data.items.Last().id; }

            G.Find<Staff>().FillTables(); yield return 5;
            BuildController.I.Select(World.I.items[ids[0]]); yield return 15;
            Check(Says("No nights played yet."), "boş defter yazmıyor");
            var book = G.Find<TableBook>();
            foreach (int id in ids)
            {
                var b = new TableBook.Book { id = id, type = World.I.items[id].data.type };
                for (int n = 1; n <= 7; n++) b.nights.Add(new TableBook.Entry { night = n, take = id == ids[0] ? 12450 : -320, occupancy = id == ids[0] ? 91 : 64 });
                book.Data.books.Add(b);
            }
            BuildController.I.Select(null); yield return 5;
            BuildController.I.Select(World.I.items[ids[0]]); yield return 20;
            Check(Says("Often full"), "neden cümlesi yok");
            Shot("1_roulette"); yield return 5;
            BuildController.I.Select(World.I.items[ids[1]]); yield return 20;
            Shot("2_slot"); yield return 5;
            BuildController.I.Select(null); yield return 5;

            var costs = G.Find<Costs>();
            G.Set(Stat.Cash, (costs.BiggestBet + costs.BiggestWin) / 2, "test"); yield return 20;
            Check(Says("Low cash: biggest win"), "kapıda büyük kazanç uyarısı yok");
            Shot("3_door"); yield return 5;
            G.Set(Stat.Cash, 1, "test"); yield return 20;
            Shot("4_door_empty"); yield return 5;

            G.Set(Stat.Cash, -5000, "test"); yield return 30;
            var sell = Root.Q(className: "short-list")?.Query(className: "short-sell").ToList();
            Check(sell?.Count > 0, "satış listesi yok"); if (!(sell?.Count > 0)) yield break;
            int cash = G.Cash;
            Click(sell[0]); yield return 10;
            Check(G.Cash == cash && Says("Sure? Sell for"), "satış sormadı");
            Shot("5_sell"); yield return 5;
            Click(sell[0]); yield return 10;
            Check(G.Cash > cash && Says("Sold the"), "ikinci tık satmadı");
        }
    }
}
