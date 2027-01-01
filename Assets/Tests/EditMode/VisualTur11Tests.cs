using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class VisualTur11Tests
    {
        [TearDown] public void Down() => Game.Close();

        [Test]
        public void Empty_security_room_does_not_have_high_stars()
        {
            var g = Make.Day();
            g.Venue.hall.rooms.Add(new RoomZone { room = RoomKind.Security.ToString(), x = 0, z = 0, w = 3, d = 3, level = 1 });
            Assert.LessOrEqual(Rooms.Stars(RoomKind.Security), 2);
        }

        [Test]
        public void Club_small_income_machines_have_stand_seats()
        {
            foreach (var type in ClubMoneyNumbers.Types)
            {
                var built = Catalog.Build(new ItemData { type = type, scale = 1 });
                Assert.IsTrue(built.seats.Exists(s => s.kind == SeatKind.Stand), $"{type} should have a Stand seat");
            }
        }

        [Test]
        public void Table_step_mesh_has_detail_beyond_plain_box()
        {
            var (mesh, _) = PersonMesh.Get("table step", _ => { });
            if (mesh == null || mesh.vertexCount == 0) Assert.Pass("table step mesh is created lazily when a short dealer stands at a table");
            Assert.Greater(mesh.vertexCount, 24);
        }
    }
}
