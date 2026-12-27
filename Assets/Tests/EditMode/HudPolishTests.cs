using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #674 üst göstergeler, eşik çizgileri, misafir sayacı, dağıtılmış gündüz menüsü,
    /// gece olay şeridi, mekân arayüz temaları, fotoğraf modu ve harita MARKET kontrastı testleri.
    public class HudPolishTests
    {
        [TearDown] public void Down() => Game.Close();

        // ---------- üst göstergeler ve tek kaynak eşikler ----------
        [Test] public void Thresholds_come_from_single_constants()
        {
            CollectionAssert.AreEqual(new[] { 30f, 60f, 80f }, GaugeInfo.HeatThresholds);
            CollectionAssert.AreEqual(PoliceNumbers.RaidThresholds, RaidRisk.Thresholds);
            CollectionAssert.AreEqual(new[] { NightNumbers.JoyLow, NightNumbers.JoyHigh }, GaugeInfo.JoyThresholds);
            CollectionAssert.AreEqual(new[] { Tuning.TrustLow, Tuning.TrustHigh }, GaugeInfo.TrustThresholds);
        }

        [Test] public void Heat_and_satisfaction_states_have_text_labels()
        {
            Assert.AreEqual((0, "Calm"), (GaugeInfo.HeatZone(0), GaugeInfo.HeatState(0)));
            Assert.AreEqual((0, "Calm"), (GaugeInfo.HeatZone(29.9f), GaugeInfo.HeatState(29.9f)));
            Assert.AreEqual((1, "Watch"), (GaugeInfo.HeatZone(30), GaugeInfo.HeatState(30)));
            Assert.AreEqual((2, "Hot"), (GaugeInfo.HeatZone(60), GaugeInfo.HeatState(60)));
            Assert.AreEqual((3, "Danger"), (GaugeInfo.HeatZone(80), GaugeInfo.HeatState(80)));

            Assert.AreEqual((0, "Low"), (GaugeInfo.JoyZone(59.9f), GaugeInfo.JoyState(59.9f)));
            Assert.AreEqual((1, "Okay"), (GaugeInfo.JoyZone(60), GaugeInfo.JoyState(60)));
            Assert.AreEqual((1, "Okay"), (GaugeInfo.JoyZone(78), GaugeInfo.JoyState(78)));
            Assert.AreEqual((2, "Happy"), (GaugeInfo.JoyZone(78.1f), GaugeInfo.JoyState(78.1f)));

            Assert.AreEqual(1, GaugeInfo.TrustSegments(TrustLevel.Low));
            Assert.AreEqual(2, GaugeInfo.TrustSegments(TrustLevel.Medium));
            Assert.AreEqual(3, GaugeInfo.TrustSegments(TrustLevel.High));
        }

        [Test] public void Guests_gauge_counts_open_seats_by_day_and_inside_by_night()
        {
            var g = Make.Day(new NightShift(), new VenueStats(), new Staff());
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            var staff = g.Find<Staff>();
            staff.ForceHire(Role.Dealer);
            staff.FillTables();

            var (dayInside, daySeats) = GaugeInfo.GuestsNow(g);
            Assert.AreEqual(0, dayInside);
            Assert.Greater(daySeats, 0);

            Assert.IsTrue(g.OpenNight());
            for (int i = 0; i < 40; i++) g.Tick(.5f);
            var (nightInside, nightSeats) = GaugeInfo.GuestsNow(g);
            Assert.AreEqual(daySeats, nightSeats);
            Assert.Greater(nightInside, 0);
        }

        // ---------- gündüz menü dağılımı ----------
        [Test] public void Day_menu_buttons_route_to_four_distinct_zones()
        {
            Assert.AreEqual("map", GaugeInfo.MenuZoneOf("City map"));
            Assert.AreEqual("rank", GaugeInfo.MenuZoneOf("Ranking"));
            Assert.AreEqual("last", GaugeInfo.MenuZoneOf("Last night"));
            foreach (var name in new[] { "Rooms", "Staff", "Venue", "Loans", "Career" })
                Assert.AreEqual("dock", GaugeInfo.MenuZoneOf(name));
        }

        // ---------- gece olay şeridi ----------
        class StubEvent : InstantEvent
        {
            readonly string id; readonly Ico icon; readonly float secs;
            public StubEvent(string id, Ico icon, float secs = 20) { this.id = id; this.icon = icon; this.secs = secs; }
            public override string Id => id;
            public override Ico Icon => icon;
            public override float Seconds => secs;
        }

        [Test] public void Event_strip_sorts_by_priority_and_urgency_and_caps_at_three()
        {
            var quietLive = new Live { what = new StubEvent("1.5", Ico.Litter), left = 2f };
            typeof(Live).GetProperty(nameof(Live.Quiet)).SetValue(quietLive, true);
            var lives = new List<Live>
            {
                new() { what = new StubEvent("1.5", Ico.Litter), left = 12f },         // Work
                new() { what = new StubEvent("2.5", Ico.Drop), left = 4f },            // Work (more urgent)
                new() { what = new StubEvent("6.2", Ico.Star), left = 15f },           // Vip
                new() { what = new StubEvent("1.2", Ico.Punch), left = 10f },          // Danger
                new() { what = new StubEvent("4.3", Ico.Alarm), left = 6f },           // Danger (more urgent)
                quietLive                                                               // Quiet (excluded)
            };

            var (shown, overflow) = EventStrip.Pick(lives);
            Assert.AreEqual(EventStrip.MaxRows, shown.Count);
            Assert.AreEqual(2, overflow);
            Assert.AreEqual("4.3", shown[0].what.Id);
            Assert.AreEqual("1.2", shown[1].what.Id);
            Assert.AreEqual("6.2", shown[2].what.Id);

            Assert.AreEqual("6s", EventStrip.TimeText(shown[0]));
            Assert.AreEqual("Active", EventStrip.TimeText(new Live { what = new StubEvent("5.2", Ico.Badge, 1e9f), left = 1e9f }));
        }

        // ---------- mekân teması ve fotoğraf modu ----------
        [Test] public void Venue_theme_and_photo_mode_helpers()
        {
            Assert.AreEqual("venue-coffee", GaugeInfo.VenueTheme(1));
            Assert.AreEqual("venue-club", GaugeInfo.VenueTheme(2));
            Assert.AreEqual("venue-casino", GaugeInfo.VenueTheme(3));

            Assert.AreEqual("THE BACK ROOM  ·  NIGHT 4", PhotoMode.StampText("The Back Room", 4));
            var file = PressPhoto.BuildFileName("The Back Room!", 4, new DateTime(2026, 12, 25, 21, 30, 0));
            Assert.AreEqual("HouseEdge_the-back-room_Night4_20261225_213000.png", file);
            Assert.IsTrue(TycoonHud.HelpKeys.Any(k => k.Item1 == "P" && k.Item2 == "Photo mode"));

            var g = Make.Day();
            Assert.IsTrue(PhotoMode.CanOpen(g));
            g.OpenMap();
            Assert.IsFalse(PhotoMode.CanOpen(g));
        }

        // ---------- R1 kontrast doğrulamaları (mekân temaları, olay şeridi, fotoğraf modu, harita MARKET) ----------
        [TestCase("Tycoon/Core.uss|.venue-coffee .he-stat .stat-name", "Tycoon/Core.uss|.venue-coffee .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-coffee .he-stat .stat-value", "Tycoon/Core.uss|.venue-coffee .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-coffee .he-stat .he-low", "Tycoon/Core.uss|.venue-coffee .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-coffee .btn.he-menu", "Tycoon/Core.uss|.venue-coffee .btn.he-menu")]
        [TestCase("Tycoon/Core.uss|.venue-coffee .btn.he-map-btn", "Tycoon/Core.uss|.venue-coffee .btn.he-map-btn")]
        [TestCase("Tycoon/Core.uss|.venue-club .he-stat .stat-name", "Tycoon/Core.uss|.venue-club .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-club .he-stat .stat-value", "Tycoon/Core.uss|.venue-club .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-club .he-stat .he-low", "Tycoon/Core.uss|.venue-club .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-club .btn.he-menu", "Tycoon/Core.uss|.venue-club .btn.he-menu")]
        [TestCase("Tycoon/Core.uss|.venue-club .btn.he-map-btn", "Tycoon/Core.uss|.venue-club .btn.he-map-btn")]
        [TestCase("Tycoon/Core.uss|.venue-casino .he-stat .stat-name", "Tycoon/Core.uss|.venue-casino .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-casino .he-stat .stat-value", "Tycoon/Core.uss|.venue-casino .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-casino .he-stat .he-low", "Tycoon/Core.uss|.venue-casino .he-topbar")]
        [TestCase("Tycoon/Core.uss|.venue-casino .btn.he-menu", "Tycoon/Core.uss|.venue-casino .btn.he-menu")]
        [TestCase("Tycoon/Core.uss|.venue-casino .btn.he-map-btn", "Tycoon/Core.uss|.venue-casino .btn.he-map-btn")]
        [TestCase("Tycoon/Core.uss|.he-badge", "Tycoon/Core.uss|.he-badge")]
        [TestCase("Tycoon/Core.uss|.he-badge.warn", "Tycoon/Core.uss|.he-badge.warn")]
        [TestCase("Tycoon/Core.uss|.he-badge.good", "Tycoon/Core.uss|.he-badge.good")]
        [TestCase("Tycoon/Report.uss|.rp.venue-coffee .rp-title", "Tycoon/Report.uss|.rp.venue-coffee .rp-head")]
        [TestCase("Tycoon/Report.uss|.rp.venue-coffee .rp-place", "Tycoon/Report.uss|.rp.venue-coffee .rp-head")]
        [TestCase("Tycoon/Report.uss|.rp.venue-club .rp-title", "Tycoon/Report.uss|.rp.venue-club .rp-head")]
        [TestCase("Tycoon/Report.uss|.rp.venue-club .rp-place", "Tycoon/Report.uss|.rp.venue-club .rp-head")]
        [TestCase("Tycoon/Report.uss|.rp.venue-casino .rp-title", "Tycoon/Report.uss|.rp.venue-casino .rp-head")]
        [TestCase("Tycoon/Report.uss|.rp.venue-casino .rp-place", "Tycoon/Report.uss|.rp.venue-casino .rp-head")]
        [TestCase("Tycoon/Events.uss|.ev-strip-row", "Tycoon/Events.uss|.ev-strip-row")]
        [TestCase("Tycoon/Events.uss|.ev-strip-row.urgent", "Tycoon/Events.uss|.ev-strip-row.urgent")]
        [TestCase("Tycoon/Events.uss|.ev-strip-row.busy", "Tycoon/Events.uss|.ev-strip-row.busy")]
        [TestCase("Tycoon/PhotoMode.uss|.pm-stamp-text", "Tycoon/PhotoMode.uss|.pm-stamp")]
        [TestCase("Tycoon/PhotoMode.uss|.pm-hint-text", "Tycoon/PhotoMode.uss|.pm-hint")]
        public void New_ui_themes_and_elements_pass_R1_contrast(string text, string back) =>
            new ContrastTests().Text_stands_out_from_its_background(text, back);

        [Test] public void City_map_district_plaque_keeps_R1_contrast_over_bright_market_roofs()
        {
            string uss = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "CityMap.uss"));
            var block = Regex.Match(uss, @"\.map-district\s*\{([^}]*)\}");
            Assert.IsTrue(block.Success, ".map-district kuralı bulunamadı");
            var colorM = Regex.Match(block.Groups[1].Value, @"(?:^|;)\s*color:\s*(#[0-9A-Fa-f]{6})");
            var bgM = Regex.Match(block.Groups[1].Value, @"background-color:\s*rgba\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*([\d.]+)\s*\)");
            Assert.IsTrue(colorM.Success && bgM.Success, "koyu levha ve metin rengi tanımlı olmalı");
            Assert.IsTrue(ColorUtility.TryParseHtmlString(colorM.Groups[1].Value, out var fg));
            float a = float.Parse(bgM.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture);
            var bg = new Color(int.Parse(bgM.Groups[1].Value) / 255f, int.Parse(bgM.Groups[2].Value) / 255f, int.Parse(bgM.Groups[3].Value) / 255f, 1f);
            // En açık çatı (#FFFFFF) üstünde bile yarı saydam koyu levha 4.5:1 üstünde kalmalı
            var overWhite = Color.Lerp(Color.white, bg, a);
            static float L(Color c) { static float F(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f); return .2126f * F(c.r) + .7152f * F(c.g) + .0722f * F(c.b); }
            float ratio = (Mathf.Max(L(fg), L(overWhite)) + .05f) / (Mathf.Min(L(fg), L(overWhite)) + .05f);
            Assert.GreaterOrEqual(ratio, 4.5f, $"MARKET levha kontrastı: {ratio:0.00}");
        }
    }
}
