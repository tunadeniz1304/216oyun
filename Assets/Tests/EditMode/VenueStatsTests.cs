using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Mekânın beş değeri: panelde yazan sayı gecenin hesabının kullandığıdır ve hiçbir etki iki kere sayılmaz.
    public class VenueStatsTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData Put(Game g, string type, float len = 0) { var d = Catalog.Get(type).NewData(); if (len > 0) d.len = len; d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); return d; }
        static VenueValue Value(string name) => VenueStats.Five.Single(v => v.name == name);
        static float Total(Game g, string name) => g.Find<VenueStats>().Total(Value(name));
        static void Buy(Game g, params RenovationKind[] kinds) { foreach (var k in kinds) Assert.IsTrue(g.Find<Renovation>().Buy(Renovation.Of(k)), k.ToString()); }
        static void Buy(Game g, params RoomKind[] kinds) { foreach (var k in kinds) Assert.IsTrue(g.Find<Rooms>().Buy(RoomDefs.Of(k)), k.ToString()); }

        /// Oyunun bütün sistemleriyle, boş bir 1. mekân.
        static Game Everything(int seed = 5)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 1500); g.SkipNight(); g.NextDay(); g.Venue.hall.items.Clear(); g.Set(Stat.Cash, 20000, "test"); return g;
        }
        /// Eşya, oda, tadilat ve personel bir arada; bir masa krupiyesiz, bir makine sırası elektriksiz.
        static Game Mixed(int seed = 5)
        {
            var g = Everything(seed); var staff = g.Find<Staff>(); Buy(g, RenovationKind.Walls, RenovationKind.Floor, RenovationKind.Water, RenovationKind.Paint); Buy(g, RoomKind.Toilet, RoomKind.Bar, RoomKind.Front);
            var one = Put(g, "hilo"); Put(g, "barbut"); Put(g, "slot", 2); Put(g, "slot", 3); foreach (var t in new[] { "bar", "neon", "plant", "plant", "jukebox", "sofa", "camera", "payphone", "wc" }) Put(g, t);
            staff.ForceHire(Role.Janitor); staff.ForceHire(Role.Guard); staff.ForceHire(Role.Bartender); staff.Assign(staff.All.First(w => w.Role == Role.Dealer), one.id); return g;
        }

        // ---------- panel = hesap ----------
        [Test] public void The_panel_shows_the_numbers_the_night_uses()
        {
            var g = Mixed(); var staff = g.Find<Staff>(); var cleaner = staff.All.Single(w => w.Role == Role.Janitor); var guard = staff.All.Single(w => w.Role == Role.Guard); var show = VenueStats.Five.ToDictionary(v => v.name, v => g.Find<VenueStats>().Total(v));
            // elle: tadilat, oda, eşya, personel. Masalar cazibeye yalnız NightNumbers.GameAppeal kadar girer
            Assert.AreEqual(4 + 3 + 2 * NightNumbers.GameAppeal + 6 + 1.5f + 3 + 1, show["Appeal"], "Appeal: zemin, boya, açık iki oyun, neon, iki bitki (ikincisi yarım), müzik kutusu, telefon");
            Assert.AreEqual(5 + 4 + 5 + 2 + 3 + 4 + (2 + cleaner.skill) * Staff.Pace(cleaner), show["Comfort"], .001f, "Comfort: duvar, tuvalet, tezgâh, müzik kutusu, kanepe, lavabo, temizlikçi");
            Assert.AreEqual(5 + (5 + guard.skill) * Staff.Pace(guard), show["Security"], .001f, "Security: kamera, fedai"); Assert.AreEqual(5 + 5 - 4 + 1, show["Privacy"], "Privacy: bina, kahvehane, neon, telefon");

            var fight = (BrawlEvent)g.Find<Events>().Find("1.2"); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); var plan = g.Find<NightShift>().Sim.Plan;
            Assert.AreEqual(show["Comfort"], plan.comfort); Assert.AreEqual(show["Capacity"], plan.tables.Where(t => t.open).Sum(t => t.seats)); Assert.Greater(show["Capacity"], 0);
            int seats = (int)show["Capacity"]; Assert.AreEqual(NightNumbers.Demand(1, g.Get(Stat.Reputation), show["Appeal"], g.Value(Mod.Demand), seats), plan.guests); Assert.Less(NightNumbers.Demand(1, g.Get(Stat.Reputation), 0, g.Value(Mod.Demand), seats), plan.guests, "cazibe müşteri getirir");
            Assert.AreEqual(Mathf.Clamp(HallTuning.FightBase + plan.guests * HallTuning.FightPerGuest - show["Security"] * HallTuning.FightPerSecurity, HallTuning.FightLeast, HallTuning.FightMost), fight.Chance, 1e-5f, "güvenlik kavgayı azaltır"); Assert.AreEqual(show["Privacy"], g.Value(Mod.Privacy), "ısı (#322) bunu okur");
        }
        [Test] public void The_reasons_under_a_value_add_up_to_it()
        {
            var g = Mixed(); foreach (var v in VenueStats.Five) { var from = g.Find<VenueStats>().Sources(v); Assert.IsNotEmpty(from, v.name); Assert.AreEqual(from.Count, from.Select(s => s.why).Distinct().Count(), v.name + ": aynı neden iki kere"); float sum = from.Sum(s => float.Parse(s.amount.Replace("−", "-"), System.Globalization.CultureInfo.InvariantCulture)); Assert.AreEqual(g.Find<VenueStats>().Total(v), sum, .001f, v.name); }
            foreach (var v in VenueStats.Five) { Assert.IsNotEmpty(v.about); Assert.AreEqual(1, v.about.Count(c => c == '.'), v.name + ": tek cümle"); }
        }
        [Test] public void The_panel_follows_a_change_at_once() { var g = Everything(); float before = Total(g, "Appeal"); Put(g, "jukebox"); Assert.AreEqual(before + 3, Total(g, "Appeal")); Buy(g, RenovationKind.Paint); Assert.AreEqual(before + 6, Total(g, "Appeal")); }

        // ---------- iki kere sayma ----------
        [Test] public void Tables_give_only_the_appeal_the_night_already_counts()
        {
            var g = Everything(); float empty = Total(g, "Appeal"); var staff = g.Find<Staff>(); var t = Put(g, "hilo"); Assert.AreEqual(empty, Total(g, "Appeal"), "krupiyesiz masa kapalı"); staff.Assign(staff.All[0], t.id); Assert.AreEqual(empty + NightNumbers.GameAppeal, Total(g, "Appeal")); Put(g, "slot", 2); Assert.AreEqual(empty + 2 * NightNumbers.GameAppeal, Total(g, "Appeal"), "sıra tek oyun sayılır"); Assert.AreEqual("Games", g.Explain(Mod.Appeal).Single().why);
        }
        [Test] public void The_cleaner_counts_once() { var g = Everything(); float before = Total(g, "Comfort"); var w = g.Find<Staff>().ForceHire(Role.Janitor); Assert.AreEqual(before + (2 + w.skill) * Staff.Pace(w), Total(g, "Comfort")); Assert.AreEqual("Cleaner", g.Explain(Mod.Comfort).Single().why); var two = g.Find<Staff>().ForceHire(Role.Janitor); Assert.AreEqual(("Cleaner", VenueStats.Signed((2 + w.skill) * Staff.Pace(w) + (2 + two.skill) * Staff.Pace(two))), g.Find<VenueStats>().Sources(Value("Comfort")).Single(), "iki temizlikçi tek satırda"); }
        [Test] public void The_bar_room_itself_gives_no_comfort_the_counter_does() { var g = Everything(); Buy(g, RoomKind.Bar); Assert.AreEqual(0, Total(g, "Comfort")); Put(g, "bar"); Assert.AreEqual(0, Total(g, "Comfort"), "barmensiz tezgâh kapalı"); g.Find<Staff>().ForceHire(Role.Bartender); Assert.AreEqual(5, Total(g, "Comfort")); }

        // ---------- çalışmayan eşya ----------
        class Broken : GameSystem { public string type; public override string OutOfUse(ItemData d) => d.type == type ? "Broken" : null; }
        [Test] public void Things_out_of_use_give_nothing_good_or_bad()
        {
            var broken = new Broken(); var g = Make.Day(new VenueStats(), new Renovation(), broken); foreach (var t in new[] { "neon", "aircon", "camera", "wc" }) Put(g, t); Assert.AreEqual(6, g.Value(Mod.Appeal)); Assert.AreEqual(1, g.Value(Mod.Privacy)); Assert.AreEqual(6, g.Value(Mod.Comfort), "lavabo susuz"); Assert.AreEqual(5, g.Value(Mod.Security));
            broken.type = "neon"; Assert.AreEqual(0, g.Value(Mod.Appeal)); Assert.AreEqual(5, g.Value(Mod.Privacy), "sönük neon kimseye görünmez"); broken.type = "aircon"; Assert.AreEqual(0, g.Value(Mod.Comfort)); broken.type = "camera"; Assert.AreEqual(0, g.Value(Mod.Security));
        }

        // ---------- neon ----------
        [Test] public void A_neon_sign_brings_guests_and_costs_privacy() { var g = Make.Day(new VenueStats()); Assert.AreEqual(5, g.Value(Mod.Privacy), "binanın kendi gizliliği"); Put(g, "neon"); Assert.AreEqual(6, g.Value(Mod.Appeal)); Assert.AreEqual(1, g.Value(Mod.Privacy)); Put(g, "neon"); Assert.AreEqual(9, g.Value(Mod.Appeal), "ikincisi yarım"); Assert.AreEqual(0, g.Value(Mod.Privacy), "eksiye düşmez"); }
        [Test] public void Each_building_has_its_own_privacy([Values(1, 2, 3)] int tier) { var g = Make.Map(new VenueStats()); g.MoveIn(Make.Room(tier), 0); Assert.AreEqual(new[] { 5, 12, 20 }[tier - 1], g.Value(Mod.Privacy)); Assert.AreEqual(0, g.Value(Mod.Security), "korumasız başlar"); }

        // ---------- tuvalet ----------
        [Test] public void Guests_are_happier_with_a_toilet_on_the_same_night()
        {
            float with = 0, without = 0; const int nights = 25;
            for (int seed = 0; seed < nights; seed++)
            {
                float Joy(bool toilet) { var g = Make.Map(new VenueStats(), new Renovation(), new Rooms(), new NightShift()); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 0); g.Set(Stat.Cash, 9000, "test"); Put(g, "hilo"); Buy(g, RenovationKind.Water); if (toilet) Buy(g, RoomKind.Toilet); g.SkipNight(); return g.Get(Stat.Satisfaction); }
                float a = Joy(true), b = Joy(false); Assert.Greater(a, b, "gece " + seed); with += a; without += b;
            }
            Assert.That((with - without) / nights, Is.InRange(.8f, 1.2f), "4 konfor, puanı çeyrek keyif");
        }
        [Test] public void A_new_floor_and_paint_bring_guests_and_new_walls_please_them()
        {
            (int guests, float joy) Night(params RenovationKind[] kinds) { var g = Make.Map(new VenueStats(), new Renovation(), new NightShift()); g.Core.seed = 4; g.MoveIn(VenueDefs.Of(1).Make(), 0); Put(g, "hilo"); Put(g, "barbut"); g.Set(Stat.Cash, 9000, "test"); Buy(g, kinds); g.SkipNight(); return (g.Find<NightShift>().Sim.Guests.Count, g.Get(Stat.Satisfaction)); }
            var old = Night(); Assert.Greater(Night(RenovationKind.Floor, RenovationKind.Paint).guests, old.guests); var walls = Night(RenovationKind.Walls); Assert.AreEqual(old.guests, walls.guests); Assert.Greater(walls.joy, old.joy); Assert.AreEqual(old, Night(RenovationKind.Electricity, RenovationKind.Water), "puanı olmayan tadilat geceyi değiştirmez");
        }

        // ---------- odalar ----------
        [Test] public void Rooms_add_what_the_table_says() { var g = Everything(); Buy(g, RenovationKind.Water); var before = VenueStats.Five.ToDictionary(v => v.name, v => g.Find<VenueStats>().Total(v)); Buy(g, RoomKind.Toilet, RoomKind.Front); Assert.AreEqual(before["Comfort"] + 4, Total(g, "Comfort")); Assert.AreEqual(before["Privacy"] + 5, Total(g, "Privacy")); Assert.AreEqual(before["Appeal"], Total(g, "Appeal")); Assert.AreEqual(" Comfort\u00A0+4.", VenueStats.Gain(RoomKind.Toilet)); Assert.AreEqual("", VenueStats.Gain(RoomKind.Bar)); }

        [Test] public void Without_a_venue_nothing_is_counted() { var g = Make.Map(new VenueStats(), new Renovation(), new NightShift()); foreach (var v in VenueStats.Five) { Assert.AreEqual(0, g.Find<VenueStats>().Total(v)); Assert.IsEmpty(g.Find<VenueStats>().Sources(v)); } }
    }
}
