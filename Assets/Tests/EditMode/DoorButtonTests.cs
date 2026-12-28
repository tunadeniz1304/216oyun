using System.IO;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Bordo kapı düğmesinin kısa yazısı ve gece düğmelerinin yeri (#839). Uzun satırın kuralları DoorLineTests içinde.
    public class DoorButtonTests
    {
        Game g; Costs costs;
        [SetUp] public void Up()
        {
            g = Make.Map(costs = new Costs(), new Staff(), new Police(), new Heat());
            g.MoveIn(Make.Room(1), 0);
            g.Set(Stat.Cash, 50000, "test");
        }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static string Uss(string file) => File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", file));

        [Test] public void A_usual_night_shows_only_the_total()
        {
            var (text, look) = TycoonHud.DoorLine(g);
            Assume.That(look, Is.EqualTo(TycoonHud.DoorLook.Ready), text);
            Assert.AreEqual($"Costs tonight: {Lang.Money(costs.Tonight)}", TycoonHud.DoorShort(g));
            StringAssert.Contains(Lang.Money(costs.Tonight), costs.Bill, "dökümü ipucunda");
        }

        [Test] public void The_raid_warning_is_not_shortened()
        {
            g.Core.night = PoliceNumbers.SafeNights + 1;
            g.Set(Stat.Heat, 80, "test");
            StringAssert.StartsWith("Raid risk ", TycoonHud.DoorShort(g));
            Assert.AreEqual(TycoonHud.DoorLine(g).text, TycoonHud.DoorShort(g));
        }

        [Test] public void An_empty_till_still_asks()
        {
            g.Set(Stat.Cash, 0, "test");
            Assert.AreEqual(TycoonHud.DoorLine(g).text, TycoonHud.DoorShort(g));
            Assert.AreNotEqual(TycoonHud.DoorLook.Ready, TycoonHud.DoorLine(g).look);
        }

        [Test] public void Night_buttons_share_the_bottom_row()
        {
            StringAssert.DoesNotContain("night-corner", Uss("EarlyClose.uss"));
            StringAssert.Contains("flex-wrap: wrap", Uss("Core.uss"), "sığmayan ikinci sıraya geçer");
        }
    }
}
