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

        }

        // ---------- renk adları (#1332) ----------
        [TestCase(Pal.FeltGreen, "Green")] [TestCase(Pal.WoodDark, "Dark wood")] [TestCase(Pal.RedDark, "Dark red")] [TestCase(Pal.Charcoal, "Charcoal")] [TestCase(Pal.GlowWarm, "Warm")]
        public void A_colour_has_a_plain_name(Pal colour, string name) => Assert.AreEqual(name, Palette.NameOf(colour));

        [Test] public void Two_colours_of_one_item_never_share_a_name()
        {
            foreach (var d in Catalog.All)
                foreach (var s in new[] { d.a, d.b })
                    if (s != null) CollectionAssert.AllItemsAreUnique(s.options.Select(Palette.NameOf), d.key);
        }

        [Test] public void The_help_teaches_clicking_guests_and_tables()
        {
            var keys = TycoonHud.HelpGame.Select(h => h.Item1).ToList();
            CollectionAssert.Contains(keys, "Click a guest"); CollectionAssert.Contains(keys, "Click a table");
        }

        // ---------- üst şerit ve siren (#1156) ----------
        [TestCase(10, Ico.SirenOff)] [TestCase(29.9f, Ico.SirenOff)] [TestCase(30, Ico.SirenAmber)] [TestCase(45, Ico.SirenAmber)] [TestCase(70, Ico.Alarm)] [TestCase(85, Ico.Alarm)]
        public void The_siren_follows_the_heat(float heat, Ico look)
        {
            var s = new Siren(); s.Set(GaugeInfo.Siren(heat, false));
            Assert.AreEqual(look, s.Look); Assert.IsNotNull(Icon.TextureOf(look), "simgesi yok");
            s.Set(GaugeInfo.Siren(heat, true)); Assert.AreEqual(3, s.Level, "baskında ısı ne olursa olsun alarm");
        }

        [Test] public void The_alarm_turns_unless_the_player_wants_fewer_flashes()
        {
            bool was = Settings.FewerFlashes;
            try
            {
                var s = new Siren(); s.Set(2); Settings.FewerFlashes = false; Assert.IsFalse(s.Moving, "alarm değilken durgun");
                s.Set(3); Assert.IsTrue(s.Moving);
                Settings.FewerFlashes = true; Assert.IsFalse(s.Moving);
            }
            finally { Settings.FewerFlashes = was; }
        }

        [Test] public void Every_digit_is_equally_wide()
        {
            var wide = "0123456789".Select(c => EvenDigits.Asset.characterLookupTable[c].glyph.metrics.horizontalAdvance).Distinct().ToList();
            Assert.AreEqual(1, wide.Count);
            StringAssert.Contains("-unity-text-generator: standard", File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Core.uss")), "yoksa yazı tipindeki en okunmaz");
        }

        [Test] public void The_cash_text_never_outgrows_its_place()
        {
            Assert.AreEqual("$1,248,200", GaugeInfo.CashText(1248200)); Assert.AreEqual("$9,999,999", GaugeInfo.CashText(9999999)); Assert.AreEqual("$12.3M", GaugeInfo.CashText(12345678)); Assert.AreEqual("-$12.3M", GaugeInfo.CashText(-12345678));
            Assert.AreEqual("$999,999", GaugeInfo.CashText(999999, true)); Assert.AreEqual("$1.25M", GaugeInfo.CashText(1248200, true));
        }

        /// Göz enleri stilde sabittir; toplamları, şeridin ne zaman daralacağını söyleyen sayıyla aynı.
        [Test] public void Every_gauge_has_a_fixed_width_and_the_bar_knows_the_sum()
        {
            string core = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Core.uss")), large = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Large.uss"));
            string tokens = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Tokens.uss"));
            float Wide(string sheet, string rule) // en sayı ya da ortak ölçüdür: var(--press)
            {
                var m = Regex.Match(sheet, @"(?m)^" + Regex.Escape(rule) + @"(?:,[^{]*)? \{[^}]*?width: (?:(\d+)px|var\((--[\w-]+)\))");
                return float.Parse(m.Groups[1].Success ? m.Groups[1].Value : Regex.Match(tokens, Regex.Escape(m.Groups[2].Value) + @": (\d+)px").Groups[1].Value);
            }
            var cells = new[] { "night", "cash", "rep", "heat", "joy", "trust", "guests" };
            float around = 7 * (1 + 2) + Wide(core, ".he-top-btn") + 2 * 6 + 2 * 2, day = cells.Sum(c => Wide(core, ".g-" + c)) + around;
            Assert.AreEqual(TycoonHud.DayBar, day); Assert.AreEqual(TycoonHud.NightBar, day - Wide(core, ".g-night") + Wide(core, ".g-night.dark"));
            foreach (var c in cells) Assert.IsTrue(large.Contains($".he-tight .g-{c}"), "dar şeritte eni yok: " + c);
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

        // ---------- sol ray rozetleri (#905) ----------
        static void HiddenBadge((string text, string kind) badge)
        {
            Assert.IsNull(badge.text);
            Assert.IsNull(badge.kind);
        }

        static ItemData Put(Game g, string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            return d;
        }

        [Test] public void Staff_badge_only_counts_tables_without_a_dealer()
        {
            var staff = new Staff();
            var g = Make.Day(staff);
            HiddenBadge(TycoonHud.StaffBadge(staff));

            Put(g, "hilo");
            var badge = TycoonHud.StaffBadge(staff);
            Assert.AreEqual("1", badge.text);
            Assert.AreEqual("warn", badge.kind);

            staff.FillTables();
            HiddenBadge(TycoonHud.StaffBadge(staff)); // toplam çalışan sayısı rozet olmaz
            staff.ForceHire(Role.Guard);
            HiddenBadge(TycoonHud.StaffBadge(staff));

            Put(g, "barbut");
            badge = TycoonHud.StaffBadge(staff);
            Assert.AreEqual("1", badge.text);
            Assert.AreEqual("warn", badge.kind);
        }

        [Test] public void Rooms_badge_shows_only_when_a_room_can_be_bought()
        {
            var rooms = new Rooms();
            var g = Make.Day(rooms);
            g.Set(Stat.Cash, 0, "test");
            HiddenBadge(TycoonHud.RoomsBadge(rooms));

            g.Set(Stat.Cash, 500, "test");
            var badge = TycoonHud.RoomsBadge(rooms);
            Assert.AreEqual("0/3", badge.text);
            Assert.AreEqual("good", badge.kind);

            g.Set(Stat.Cash, 5000, "test");
            foreach (var r in Rooms.OnSale.ToList()) if (!Rooms.Has(r.kind)) Assert.IsTrue(rooms.Buy(r), rooms.WhyNot(r));
            HiddenBadge(TycoonHud.RoomsBadge(rooms));
        }

        [Test] public void Venue_badge_shows_only_broken_items_or_ready_renovations()
        {
            var reno = new Renovation();
            var g = Make.Day(reno);
            g.Set(Stat.Cash, 0, "test");
            HiddenBadge(TycoonHud.VenueBadge(g));

            g.Set(Stat.Cash, 5000, "test");
            int ready = 0;
            foreach (var r in VenueNumbers.Renovations) if (!Renovation.Has(r.kind) && reno.WhyNot(r) == null) ready++;
            Assert.Greater(ready, 0);
            var badge = TycoonHud.VenueBadge(g);
            Assert.AreEqual(ready.ToString(), badge.text);
            Assert.AreEqual("good", badge.kind);

            reno.DoAll();
            HiddenBadge(TycoonHud.VenueBadge(g));

            Put(g, "aircon").broken = true;
            badge = TycoonHud.VenueBadge(g);
            Assert.AreEqual("1", badge.text);
            Assert.AreEqual("warn", badge.kind);
        }

        [Test] public void Loans_badge_warns_only_for_missed_payments()
        {
            var debt = new Debt();
            Make.Day(debt);
            HiddenBadge(TycoonHud.LoansBadge(debt));

            Assert.IsTrue(debt.Borrow(Lender.Bank, 400));
            HiddenBadge(TycoonHud.LoansBadge(debt)); // düzenli borç rozet değil

            debt.Of(Lender.Bank).misses = 1;
            var badge = TycoonHud.LoansBadge(debt);
            Assert.AreEqual("1", badge.text);
            Assert.AreEqual("warn", badge.kind);

            Assert.IsTrue(debt.Borrow(Lender.Shark, 500));
            Assert.AreEqual("1", TycoonHud.LoansBadge(debt).text); // yalnız kaçmış taksitli borç sayılır
            debt.Of(Lender.Shark).misses = 1;
            Assert.AreEqual("2", TycoonHud.LoansBadge(debt).text);

            debt.Of(Lender.Bank).misses = 0;
            debt.Of(Lender.Shark).misses = 0;
            HiddenBadge(TycoonHud.LoansBadge(debt));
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
        [TestCase("Tycoon/Core.uss|.he-stat .stat-value", "Tycoon/Core.uss|.he-topbar")]
        [TestCase("Tycoon/Core.uss|.he-stat .he-low", "Tycoon/Core.uss|.he-topbar")]
        [TestCase("Tycoon/Core.uss|.btn.he-menu", "Tycoon/Core.uss|.btn.he-menu")]
        [TestCase("Tycoon/Core.uss|.he-tile .btn-text", "Tycoon/Core.uss|.btn.he-tile")]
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
