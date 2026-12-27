using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Gece raporunun "By day" bölümü: gündüz harcaması satırlara ayrılır (#504).
    public class ReportShoppingTests
    {
        Game g;
        [OneTimeSetUp] public void Names() => ItemNames.Register(); // oyunda sahneden önce yüklenir
        [TearDown] public void Down() => Game.Close();

        static NightReport Page(params (string why, float amount, bool day)[] lines)
        {
            var r = new NightReport { night = 3 };
            foreach (var (why, amount, day) in lines) r.lines.Add(new ReportLine { stat = Stat.Cash, why = why, amount = amount, day = day, times = 1 });
            return r;
        }
        static ReportSheet Day(params (string why, float amount)[] lines) => new(Page(lines.Select(l => (l.why, l.amount, true)).ToArray()));
        static string Rows(ReportSheet s) => string.Join(", ", s.day.Select(x => $"{x.name} {x.amount}"));
        static int Sum(ReportSheet s) => s.day.Sum(x => x.amount);

        // ---------- adlar ----------
        [Test] public void Every_row_has_its_own_names()
        {
            Assert.AreEqual("Floor and walls -120", Rows(Day(("Floor and walls", -120))));
            foreach (var r in VenueNumbers.Renovations) Assert.AreEqual("Renovations -300", Rows(Day((r.name, -300))), r.name);
            var rooms = RoomDefs.All.Concat(VenueDefs.All.Select(v => RoomDefs.FrontOf(v.tier))).Select(r => r.name).Append(Rooms.WiderName);
            foreach (var name in rooms) Assert.AreEqual("Rooms -900", Rows(Day((name, -900))), name);
            foreach (var d in Catalog.All)
            {
                Assert.AreEqual("Items -400", Rows(Day((Lang.T(d.name), -400))), d.key);
                Assert.AreEqual("Sold 200", Rows(Day((Lang.T(d.name), 200))), d.key);
            }
            foreach (var v in VenueDefs.All) Assert.AreEqual("Sold 900", Rows(Day(($"Sold the {v.name.ToLowerInvariant()}", 900))), v.name);
        }

        [Test] public void Unknown_names_are_not_lost()
        {
            var s = Day(("Job ad", -50), ("Back room", -1500), ("Something new", -7), ("Bar counter", -900));
            Assert.AreEqual("Venue -1500, Items -900, Other -57", Rows(s));
            Assert.AreEqual(s.shopping, Sum(s));
        }

        [Test] public void The_building_bought_at_night_is_there_too()
        {
            var s = new ReportSheet(Page(("The building", -9000, false), ("Hi-Lo", 500, false)));
            Assert.AreEqual("Venue -9000", Rows(s));
            Assert.AreEqual(s.shopping, Sum(s));
        }

        // ---------- toplam ----------
        [Test] public void The_rows_add_up_to_the_old_single_row()
        {
            var s = Day(("Sofa", -400), ("Bar", -1200), ("Hi-Lo table", 200), ("Plumbing", -500), ("New floor", -400), ("Floor and walls", -36), ("Wider hall", -80000), ("Job ad", -50), ("Haydar drops by", -200), ("Bank loan", 700));
            Assert.AreEqual("Floor and walls -36, Renovations -900, Rooms -81200, Items -400, Sold 200, Other -50", Rows(s));
            Assert.AreEqual(-82386, s.shopping);
            Assert.AreEqual(s.shopping, Sum(s));
        }

        /// Gündüz tamiri eski satırda yoktu, Upkeep'teydi: hesap değişmez, para yalnız bir yerde yazılır.
        [Test] public void Repairs_by_day_are_written_once()
        {
            var s = new ReportSheet(Page(("Repairs", -140, true), ("Maintenance", -10, false), ("Sofa", -400, true)));
            Assert.AreEqual("Items -400, Repairs -140", Rows(s));
            var upkeep = s.costs.Single(c => c.name == ReportSheet.Upkeep);
            Assert.AreEqual(-150, upkeep.amount);
            Assert.AreEqual(-10, s.Shown(upkeep));
            Assert.AreEqual(-400, s.shopping);
            Assert.AreEqual(s.shopping + s.repairs, Sum(s));
            Assert.AreEqual(s.total, s.costs.Sum(s.Shown) + Sum(s));
        }

        // ---------- ekran ----------
        static string[] Drawn(ReportSheet s)
        {
            var list = new VisualElement();
            ReportScreen.ByDay(list, s);
            return list.Query<Label>().ToList().Select(l => l.text).ToArray();
        }

        [Test] public void Only_rows_with_money_are_drawn()
        {
            CollectionAssert.AreEqual(new[] { "By day", "-$200", "+", "Items", "-$400", "Sold", "+$200" }, Drawn(Day(("Sofa", -400), ("Hi-Lo table", 200))));
            CollectionAssert.IsEmpty(Drawn(Day()));
            CollectionAssert.IsEmpty(Drawn(Day(("Dev menu", 400), ("Job ad", -400))), "birbirini götüren satır yazılmaz");
            CollectionAssert.AreEqual(new[] { "By day", "–", "+", "Items", "-$400", "Sold", "+$400" }, Drawn(Day(("Sofa", -400), ("Hi-Lo table", 400))), "alış ve satış eşitse ikisi de görünür");
        }

        // ---------- oyunun kendisi ----------
        void Open(int cash)
        {
            g = Game.Open(new Shop(), new ItemShop(), new Wear(), new Renovation(), new Rooms(), new ReportScreen());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            g.SkipNight();
            g.NextDay();
            g.Set(Stat.Cash, cash, "Dev menu");
        }
        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            g.Find<Shop>().Settle();
            return d;
        }
        void Take(ItemData d) { g.Venue.hall.items.Remove(d); g.Find<Shop>().Settle(); }
        ReportSheet Today => new(g.Core.today);
        int Of(string row) => Today.day.Find(x => x.name == row)?.amount ?? 0;

        [Test] public void A_day_in_the_game_is_split()
        {
            Open(20000);
            var old = Put("sofa");
            g.SkipNight();
            g.NextDay();

            Take(Put("jukebox")); // alındı, geri alındı: ne alış ne satış
            Assert.IsEmpty(Today.day);

            var lamp = Put("lamp");
            Take(old);
            g.Venue.hall.decor += 60;
            g.Find<Shop>().Settle();
            var works = g.Find<Renovation>();
            var paint = Renovation.Of(RenovationKind.Paint);
            Assert.IsTrue(works.Buy(paint), works.WhyNot(paint));
            var rooms = g.Find<Rooms>();
            var bar = Rooms.Def(RoomKind.Bar);
            Assert.IsTrue(rooms.Buy(bar), rooms.WhyNot(bar));

            Assert.AreEqual(-ItemStats.Price(lamp), Of("Items"));
            Assert.AreEqual(200, Of("Sold"), "dünden kalan eşya yarı fiyatına");
            Assert.AreEqual(-60, Of("Floor and walls"));
            Assert.AreEqual(-paint.price, Of("Renovations"));
            Assert.AreEqual(g.Cash - g.Core.today.Start(Stat.Cash), Sum(Today));
            Assert.Less(Of("Rooms"), 0);
            Assert.AreEqual(0, Of("Other"));
        }

        [Test] public void Repairing_by_day_is_a_row()
        {
            Open(5000);
            var d = Put("jukebox");
            g.SkipNight();
            g.NextDay();
            d.wear = 80;
            int price = Wear.RepairPrice(d);
            Assert.IsTrue(g.Find<Wear>().Repair(d));
            Assert.AreEqual($"Repairs {-price}", Rows(Today));
        }

        [Test] public void An_older_report_opens_with_the_rows()
        {
            var r = JsonUtility.FromJson<NightReport>(JsonUtility.ToJson(Page(("Sofa", -400, true), ("Floor and walls", -30, true))));
            Assert.AreEqual("Floor and walls -30, Items -400", Rows(new ReportSheet(r)));
        }

        // ---------- kontrast ----------
        static Color Read(string rule, string field)
        {
            string uss = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Report.uss"));
            var m = Regex.Match(uss, "(?m)^" + Regex.Escape(rule) + @"\s*\{[^}]*?(?<![\w-])" + field + @":\s*(#[0-9A-Fa-f]{6})");
            Assert.IsTrue(m.Success, $"{rule} {field}");
            Assert.IsTrue(ColorUtility.TryParseHtmlString(m.Groups[1].Value, out var c));
            return c;
        }
        /// WCAG parlaklığı.
        static float Light(Color c)
        {
            static float Part(float v) => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Part(c.r) + .7152f * Part(c.g) + .0722f * Part(c.b);
        }

        [Test] public void Empty_rows_are_readable_on_the_paper()
        {
            float paper = Light(Read(".rp", "background-color")), text = Light(Read(".rp-row.none", "color"));
            Assert.GreaterOrEqual((paper + .05f) / (text + .05f), 4.5f);
        }
    }
}
