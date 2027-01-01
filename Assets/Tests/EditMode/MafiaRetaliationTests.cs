using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Mafya misillemesi (#1262): geçen arabanın farları, balyoz gecesi, çelik kepenk ve dış fedai kulübesi.
    public class MafiaRetaliationTests
    {
        Game g;
        MafiaRetaliation mafia;
        Events events;
        Staff staff;

        [TearDown]
        public void Down()
        {
            Game.Close();
            Sim.Hold = false;
        }

        void Open(int tier = 1, int cash = 10000)
        {
            mafia = new MafiaRetaliation();
            staff = new Staff();
            events = new Events(new GangEvent(), new DriveByAftermathEvent(), new SledgehammerEvent());
            g = Make.Map(mafia, staff, events);
            g.Core.seed = 42;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
            var table = Catalog.Get("blackjack").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
            staff.Assign(staff.ForceHire(Role.Dealer), table.id);
        }

        [Test]
        public void DriveBy_shatters_glass_cuts_lights_and_triggers_morning_choice()
        {
            Open();
            Assert.IsTrue(g.OpenNight());
            float joyBefore = g.Get(Stat.Satisfaction);
            float heatBefore = g.Get(Stat.Heat);
            float repBefore = g.Get(Stat.Reputation);

            Assert.IsTrue(mafia.TriggerDriveBy());
            Assert.IsTrue(mafia.DriveByActive);

            // Kurşunlama anına kadar ilerlet
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);
            Assert.IsTrue(g.LightsOff);
            Assert.IsTrue(mafia.Data.bulletHoles);
            Assert.IsTrue(mafia.Data.aftermathPending);
            Assert.AreEqual(joyBefore - MafiaNumbers.DriveBySatisfactionLoss, g.Get(Stat.Satisfaction), .01f);
            Assert.AreEqual(heatBefore + MafiaNumbers.DriveByHeat, g.Get(Stat.Heat), .01f);
            Assert.AreEqual(repBefore - MafiaNumbers.DriveByReputationLoss, g.Get(Stat.Reputation), .01f);

            // Işıklar geri gelir
            g.Tick(MafiaNumbers.DriveByLightsOutTime + .1f);
            Assert.IsFalse(g.LightsOff);

            // Ertesi sabah 7.4 kartı açılır
            g.CloseEarly();
            g.NextDay();
            events.Step();
            Assert.IsNotNull(events.Card);
            Assert.AreEqual("7.4", events.Card.what.Id);

            // Zırhlı cam taktır
            int cashBefore = g.Cash;
            events.Pick("armored");
            events.Continue();
            Assert.IsTrue(mafia.Data.armoredGlass);
            Assert.IsFalse(mafia.Data.bulletHoles);
            Assert.IsFalse(mafia.Data.aftermathPending);
            Assert.AreEqual(cashBefore - mafia.ArmoredGlassCost, g.Cash);

            // Zırhlı cam varken ikinci kurşunlama camı kırmaz
            Assert.IsTrue(g.OpenNight());
            Assert.IsTrue(mafia.TriggerDriveBy());
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);
            Assert.IsFalse(g.LightsOff);
            Assert.IsFalse(mafia.Data.bulletHoles);
            Assert.IsFalse(mafia.Data.aftermathPending);
        }

        [Test]
        public void Keeping_bullet_holes_gives_reputation_and_keeps_visual_flag()
        {
            Open();
            Assert.IsTrue(g.OpenNight());
            mafia.TriggerDriveBy();
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);
            g.CloseEarly();
            g.NextDay();
            events.Step();

            float repBefore = g.Get(Stat.Reputation);
            float heatBefore = g.Get(Stat.Heat);
            events.Pick("keep");
            events.Continue();

            Assert.IsTrue(mafia.Data.bulletHoles);
            Assert.IsFalse(mafia.Data.armoredGlass);
            Assert.IsFalse(mafia.Data.aftermathPending);
            Assert.AreEqual(repBefore + MafiaNumbers.BulletHolesKeepReputation, g.Get(Stat.Reputation), .01f);
            Assert.AreEqual(heatBefore + MafiaNumbers.BulletHolesKeepHeat, g.Get(Stat.Heat), .01f);
        }

        [Test]
        public void Moving_to_new_venue_resets_protection_and_bullet_holes()
        {
            Open();
            mafia.Data.armoredGlass = true;
            mafia.Data.steelShutter = true;
            mafia.Data.guardBooth = true;
            mafia.Data.shutterHits = 2;
            mafia.Data.bulletHoles = true;
            mafia.Data.aftermathPending = true;

            mafia.MovedIn();

            Assert.IsFalse(mafia.Data.armoredGlass);
            Assert.IsFalse(mafia.Data.steelShutter);
            Assert.IsFalse(mafia.Data.guardBooth);
            Assert.AreEqual(0, mafia.Data.shutterHits);
            Assert.IsFalse(mafia.Data.bulletHoles);
            Assert.IsFalse(mafia.Data.aftermathPending);
        }

        [Test]
        public void Steel_shutter_blocks_drive_by_and_wears_down_after_max_hits()
        {
            Open();
            Assert.IsTrue(mafia.BuySteelShutter());
            Assert.IsTrue(mafia.Data.steelShutter);
            Assert.AreEqual(MafiaNumbers.ShutterMaxHits, mafia.Data.shutterHits);
            Assert.AreEqual(MafiaNumbers.ShutterPrivacyBonus, g.Value(Mod.Privacy), .01f);

            Assert.IsTrue(g.OpenNight());
            float joyBefore = g.Get(Stat.Satisfaction);
            float heatBefore = g.Get(Stat.Heat);
            mafia.TriggerDriveBy();
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);

            Assert.IsTrue(mafia.ShutterClosed);
            Assert.IsFalse(g.LightsOff);
            Assert.IsFalse(mafia.Data.bulletHoles);
            Assert.IsFalse(mafia.Data.aftermathPending);
            Assert.AreEqual(joyBefore - MafiaNumbers.ShutterDriveBySatisfactionLoss, g.Get(Stat.Satisfaction), .01f);
            Assert.AreEqual(heatBefore + MafiaNumbers.ShutterDriveByHeat, g.Get(Stat.Heat), .01f);
            Assert.AreEqual(MafiaNumbers.ShutterMaxHits - 1, mafia.Data.shutterHits);
            Assert.IsTrue(mafia.Data.steelShutter);

            g.Tick(MafiaNumbers.DriveByDuration);
            Assert.IsFalse(mafia.ShutterClosed);
            Assert.IsFalse(mafia.DriveByActive);

            // Ikinci kursunlamada kepenk son hakkini kullanip yikilir
            mafia.TriggerDriveBy();
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);
            Assert.AreEqual(0, mafia.Data.shutterHits);
            Assert.IsFalse(mafia.Data.steelShutter);
        }

        [Test]
        public void Hostility_cools_down_after_retaliation_and_paying_gang()
        {
            Open();
            mafia.AddHostility(2);
            Assert.AreEqual(2, mafia.Data.hostility);

            // 7.1 harac odemek dusmanligi azaltir
            Assert.IsTrue(events.Open("7.1"));
            events.Pick("pay");
            events.Continue();
            Assert.AreEqual(1, mafia.Data.hostility);

            // Kursunlama sonrasi dusmanlik 0'a iner
            Assert.IsTrue(g.OpenNight());
            mafia.TriggerDriveBy();
            g.Tick(MafiaNumbers.DriveByShotTime + .1f);
            Assert.AreEqual(0, mafia.Data.hostility);
            Assert.IsFalse(mafia.Data.driveByPending);
        }

        [Test]
        public void Sledgehammer_event_has_nonzero_chance_when_hostile_and_halved_with_booth()
        {
            Open();
            var sledge = events.Find("7.5") as SledgehammerEvent;
            Assert.IsNotNull(sledge);
            Assert.AreEqual(0f, sledge.Chance, .001f);

            mafia.AddHostility(1);
            float chanceWithoutBooth = sledge.Chance;
            Assert.Greater(chanceWithoutBooth, 0f);

            Assert.IsTrue(mafia.BuyGuardBooth());
            Assert.AreEqual(chanceWithoutBooth * 0.5f, sledge.Chance, .001f);
        }

        [Test]
        public void Guard_booth_adds_security_and_resisting_gang_raises_hostility()
        {
            Open();
            Assert.IsTrue(mafia.BuyGuardBooth());
            Assert.IsTrue(mafia.Data.guardBooth);
            Assert.AreEqual(MafiaNumbers.BoothSecurityBonus, g.Value(Mod.Security), .01f);

            staff.ForceHire(Role.Guard);
            events.Try("7.1");
            events.Pick("resist");
            events.Continue();
            Assert.GreaterOrEqual(mafia.Data.hostility, 1);
            Assert.IsTrue(mafia.Data.driveByPending);
        }

        [Test]
        public void Sledgehammer_event_breaks_table_when_missed_and_saves_when_solved()
        {
            Open();
            Assert.IsTrue(g.OpenNight());
            var live = events.Start("7.5");
            Assert.IsNotNull(live);
            Assert.Greater(live.item, 0);
            var target = g.Venue.hall.items.Find(i => i.id == live.item);
            Assert.IsNotNull(target);

            // Durdurulursa masa sağlam kalır
            staff.ForceHire(Role.Guard);
            int cash = g.Cash;
            events.Attend(live);
            g.Tick(live.what.WorkSeconds + 1f);
            Assert.IsFalse(target.broken);
            Assert.AreEqual(cash, g.Cash, "fedai bedava durdurur");
            Assert.AreEqual(0, g.CountOf("fights"), "müşteri kavgası değildir (#1365)");

            // Kaçırılırsa masa kırılır
            var live2 = events.Start("7.5");
            Assert.IsNotNull(live2);
            var target2 = g.Venue.hall.items.Find(i => i.id == live2.item);
            g.Tick(MafiaNumbers.SledgehammerSeconds + 1f);
            Assert.IsTrue(target2.broken);
        }

        [Test]
        public void Without_a_bouncer_the_sledgehammer_crew_has_to_be_paid()
        {
            Open();
            Assert.IsTrue(g.OpenNight());
            var live = events.Start("7.5");
            int price = DebtNumbers.Protection[0], cash = g.Cash;
            StringAssert.Contains(Lang.Money(price), live.what.Hint(live));
            float heat = g.Get(Stat.Heat), reputation = g.Get(Stat.Reputation);
            events.Attend(live);
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual(cash - price, g.Cash);
            Assert.AreEqual((heat, reputation), (g.Get(Stat.Heat), g.Get(Stat.Reputation)), "kavga olmadı");
            Assert.AreEqual(0, g.CountOf("fights"));

            g.Set(Stat.Cash, price - 1, "test");
            live = events.Start("7.5");
            events.Attend(live);
            Assert.AreEqual(1, events.Lives.Count, "parası yetmeyen gönderemez");
        }

        [TestCase("mafiacar")]
        [TestCase("guardbooth")]
        [TestCase("steelshutter")]
        [TestCase("shuttercurtain")]
        [TestCase("bulletglass")]
        public void Blender_models_load_with_valid_geometry(string name)
        {
            var m = ModelFile.Get(name);
            Assert.IsNotNull(m, name + " yüklenemedi");
            Assert.Greater(m.points.Length, 10);
            Assert.Greater(m.corners.Length, 10);
            Assert.Greater(m.slots.Length, 0);
        }
    }
}
