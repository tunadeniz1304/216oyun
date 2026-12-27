using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gece hamleleri ve tema afişi dengesi, Quiet hour son 15 sn ve move-row ayrımı (#739).
    public class NightMovesBalanceTests
    {
        Game g; NightMoves moves; NightPoster poster; NightShift shift;

        class OutOfUseBar : GameSystem
        {
            public bool broken;
            public override string OutOfUse(ItemData d) => broken && d.type == "bar" ? "Broken" : null;
        }

        [SetUp] public void Up() => Sim.Hold = false;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Start(int tier = 1, int night = 2, int tables = 2, bool withBar = false, params GameSystem[] extra)
        {
            shift = new NightShift();
            moves = new NightMoves();
            poster = new NightPoster();
            var list = new List<GameSystem> { shift, moves, poster };
            list.AddRange(extra);
            g = Make.Map(list.ToArray());
            g.MoveIn(Make.Room(tier), 0);
            (g.Core.seed, g.Core.night) = (9, night);
            for (int i = 0; i < tables; i++)
            {
                var d = Catalog.Get("hilo").NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            if (withBar) AddBar();
            g.Set(Stat.Cash, 5000, "test");
            g.Set(Stat.Heat, 40, "test");
        }

        void AddBar()
        {
            var bar = Catalog.Get("bar").NewData();
            bar.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(bar);
        }

        void Run(float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds / .1f); i++) g.Tick(.1f); }

        // ---------- Quiet hour son 15 sn ----------
        [Test] public void Quiet_hour_allows_exact_15s_boundary_and_blocks_after()
        {
            Start();
            g.OpenNight();
            Run(Tuning.NightLength - NightMoveNumbers.Seconds); // tam 60. saniye
            float heat = g.Get(Stat.Heat);
            Assert.IsFalse(moves.TooLateForQuiet);
            Assert.IsNull(moves.WhyNot(NightMove.Quiet));
            Assert.IsTrue(moves.Use(NightMove.Quiet));
            for (int i = 0; i < 400 && g.Phase == Phase.Night; i++) g.Tick(.1f);
            Assert.AreEqual(heat + NightMoveNumbers.Heat, g.Get(Stat.Heat), .001f);

            Down();
            Start();
            g.OpenNight();
            Run(Tuning.NightLength - NightMoveNumbers.Seconds + .5f); // son 14,5 sn
            Assert.IsTrue(moves.TooLateForQuiet);
            Assert.AreEqual("Too late for full quiet hour", moves.WhyNot(NightMove.Quiet));
            Assert.IsFalse(moves.Use(NightMove.Quiet));
            Assert.AreEqual(1, shift.Sim.BetMultiplier, .001f);
        }

        // ---------- ikram: boş salonda kapalı + müşteri kalma süresi ----------
        [Test] public void Round_on_the_house_blocks_when_empty_and_extends_guest_stay()
        {
            Start();
            g.OpenNight();
            Assert.AreEqual(0, moves.Cost);
            Assert.AreEqual("No guests inside", moves.WhyNot(NightMove.Round));
            Assert.IsFalse(moves.Use(NightMove.Round));
            Down();

            // Aynı tohumla iki koşu: ikram basılan gecede içeridekiler daha uzun kalır.
            float AverageLeaveTime(bool useRound)
            {
                Start(tables: 4);
                g.OpenNight();
                var tracked = new HashSet<int>();
                var leftAt = new Dictionary<int, float>();
                shift.Sim.Left += guest => { if (tracked.Contains(guest.no)) leftAt[guest.no] = shift.Sim.Time; };
                Run(20);
                foreach (var guest in shift.Sim.Inside) tracked.Add(guest.no);
                Assert.Greater(tracked.Count, 0);
                if (useRound) Assert.IsTrue(moves.Use(NightMove.Round));
                for (int i = 0; i < 1000 && g.Phase == Phase.Night; i++) g.Tick(.1f);
                float avg = tracked.Average(no => leftAt.TryGetValue(no, out var t) ? t : Tuning.NightLength);
                Down();
                return avg;
            }

            float plain = AverageLeaveTime(false);
            float rounded = AverageLeaveTime(true);
            Assert.Greater(rounded, plain + 2f, "ikram içerideki müşterilerin kalma süresini uzatmalı");
        }

        // ---------- limit yükseltme mekâna göre ısı ölçeği ----------
        [TestCase(1, 1)] [TestCase(2, 2)] [TestCase(3, 4)]
        public void Raise_limit_scales_heat_by_venue_tier_and_keeps_calm_night(int tier, int expectedHeat)
        {
            Start(tier: tier, extra: new Heat());
            g.OpenNight();
            Run(10);
            float before = g.Get(Stat.Heat);
            Assert.AreEqual(expectedHeat, moves.RaiseHeatNow);
            Assert.IsTrue(moves.Use(NightMove.Raise));
            Assert.AreEqual(before + expectedHeat, g.Get(Stat.Heat), .001f);
            Assert.AreEqual(expectedHeat, g.Core.today.lines.Where(l => l.stat == Stat.Heat && l.why == NightMoves.Raised).Sum(l => l.amount), .001f);
            g.SkipNight();
            Assert.AreEqual(-PoliceNumbers.CalmNight, g.Report.lines.Where(l => l.stat == Stat.Heat && l.why == "Calm night").Sum(l => l.amount), .01f);
        }

        // ---------- Shopkeepers / Locals birleşimi ----------
        [Test] public void Neighbours_poster_uses_Shopkeepers_instead_of_Locals()
        {
            Start();
            string tags = poster.Tags(Poster.Neighbours);
            StringAssert.Contains("Shopkeepers x1.5", tags);
            StringAssert.DoesNotContain("Locals", tags);
        }

        // ---------- Two for one açık bar şartı ----------
        [Test] public void Two_for_one_requires_an_open_bar()
        {
            var barCheck = new OutOfUseBar { broken = true };
            Start(withBar: false, extra: barCheck);
            Assert.IsFalse(poster.HasOpenBar);
            Assert.AreEqual("Needs an open bar", poster.WhyNot(Poster.Two));
            Assert.IsFalse(poster.Pick(Poster.Two));

            // Kayıttan ya da gündüz sonradan bar satıldığında da bedava konfor vermemeli.
            float baseComfort = g.Value(Mod.Comfort);
            poster.Data.tonight = Poster.Two;
            Assert.AreEqual(baseComfort, g.Value(Mod.Comfort), .001f);
            g.OpenNight();
            Assert.AreEqual(Poster.None, poster.Data.tonight);
            g.SkipNight();
            g.NextDay();

            // Bozuk/kapalı bar da yetmez.
            AddBar();
            Assert.IsFalse(poster.HasOpenBar);
            Assert.AreEqual("Needs an open bar", poster.WhyNot(Poster.Two));
            Assert.IsFalse(poster.Pick(Poster.Two));

            // Bar açılınca seçilebilir ve tam konfor verir.
            barCheck.broken = false;
            Assert.IsTrue(poster.HasOpenBar);
            Assert.IsNull(poster.WhyNot(Poster.Two));
            Assert.IsTrue(poster.Pick(Poster.Two));
            Assert.AreEqual(baseComfort + 1f, g.Value(Mod.Comfort), .001f);
        }

        // ---------- tekrar edilen afişte konfor sıfırlama ve üçüncü gece soğuma ----------
        [Test] public void Repeated_poster_drops_comfort_on_second_night_and_cools_down_on_third()
        {
            Start(withBar: true);
            float baseComfort = g.Value(Mod.Comfort);

            // 1. gece: tam etki
            Assert.IsTrue(poster.Pick(Poster.Two));
            Assert.AreEqual(baseComfort + 1f, g.Value(Mod.Comfort), .001f);
            Assert.AreEqual(.6f, g.Value(Mod.DrinkIncome), .001f);
            g.SkipNight(); g.NextDay();

            // 2. gece: çeyrek etki, konfor kesirli değil 0
            Assert.AreEqual(PosterNumbers.Quarter, poster.Strength(Poster.Two));
            Assert.IsNull(poster.WhyNot(Poster.Two));
            Assert.IsTrue(poster.Pick(Poster.Two));
            Assert.AreEqual(baseComfort, g.Value(Mod.Comfort), .001f);
            Assert.AreEqual(.9f, g.Value(Mod.DrinkIncome), .001f);
            StringAssert.DoesNotContain("Comfort", poster.Tags(Poster.Two));
            g.SkipNight(); g.NextDay();

            // 3. gece: soğuma, seçilemez
            Assert.AreEqual(0f, poster.Strength(Poster.Two));
            Assert.AreEqual("Needs a night off", poster.WhyNot(Poster.Two));
            Assert.IsFalse(poster.Pick(Poster.Two));
            Assert.AreEqual("No effect tonight", poster.Tags(Poster.Two));

            // Farklı afişle bir gece geçince tekrar tam güçte açılır
            Assert.IsTrue(poster.Pick(Poster.High));
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(1f, poster.Strength(Poster.Two));
            Assert.IsNull(poster.WhyNot(Poster.Two));
        }

        // ---------- move-row çakışması ayrımı ve USS ----------
        [Test] public void NightMoves_class_is_separated_from_MoveView_and_ClubGallery_is_scoped()
        {
            string movesCs = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Tycoon", "Economy", "NightMoves.cs"));
            string earlyUss = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "EarlyClose.uss"));
            string galleryCs = File.ReadAllText(Path.Combine(Application.dataPath, "Editor", "ClubGallery.cs"));
            string posterUssPath = Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "NightPoster.uss");

            StringAssert.Contains("night-move-row", movesCs);
            StringAssert.DoesNotContain("rig move-row", movesCs);
            StringAssert.Contains(".night-move-row", earlyUss);
            StringAssert.DoesNotContain(".move-row", earlyUss);
            StringAssert.Contains("MoveWindow.Query(className: \"move-row\")", galleryCs);
            StringAssert.DoesNotContain("Root.Query(className: \"move-row\")", galleryCs);
            Assert.IsTrue(File.Exists(posterUssPath), "NightPoster.uss bulunamadı");
        }
    }
}
