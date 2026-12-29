using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Servis eşyaları, küçük makineler ve bingo koltukları (#1171).
    public class MachineModelTests
    {
        static readonly string[] Renewed = { "cigmachine", "cashmachine", "goldphone", "cigarcabinet", "champagne", "changemachine", "ticketkiosk", "photobooth", "arcade", "airhockey", "pinball", "foosball" };

        static Built Build(string key) => Catalog.Build(Catalog.Get(key).NewData());

        /// Kutu gibi duran eşya kalmasın, ama hiçbiri piyanodan ağır da olmasın.
        [Test] public void Renewed_items_are_detailed_but_not_heavy([ValueSource(nameof(Renewed))] string key)
        {
            var b = Build(key);
            int tris = Count(b.mesh) + b.partMeshes.Sum(p => Count(p.mesh));
            Assert.That(tris, Is.InRange(4900, 9300), key);
        }
        static int Count(Mesh m) { int n = 0; for (int i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3; return n; }

        /// Model kendi yerine sığar: yanındaki eşyanın içine girmez.
        [Test] public void Renewed_items_stay_on_their_own_floor([ValueSource(nameof(Renewed))] string key)
        {
            var b = Build(key); var box = b.mesh.bounds; var floor = new Rect(b.footC - b.footS / 2, b.footS);
            Assert.GreaterOrEqual(box.min.x, floor.xMin - .03f, "sol"); Assert.LessOrEqual(box.max.x, floor.xMax + .03f, "sağ");
            Assert.GreaterOrEqual(box.min.z, floor.yMin - .03f, "ön"); Assert.LessOrEqual(box.max.z, floor.yMax + .03f, "arka");
        }

        /// Puro dolabının camı, altın kulpları ve tabelası ön yüzdedir (-z). Çevrilmeden konunca kameraya bakar.
        [Test] public void The_cigar_cabinet_shows_its_glass_to_the_camera()
        {
            var m = ModelFile.Get("cigarcabinet"); int glass = System.Array.IndexOf(m.slots, "GlassClear"), seen = 0;
            Assert.GreaterOrEqual(glass, 0, "camı yok");
            for (int i = 0; i < m.corners.Length; i++) if (m.colours[i / 3] == glass) { seen++; Assert.Less(m.points[m.corners[i]].z, -.2f); }
            Assert.Greater(seen, 0);
        }

        /// Yirmi oyuncunun hepsi panoya ve çağırıcıya bakar.
        [Test] public void Nobody_at_bingo_sits_with_their_back_to_the_board()
        {
            var b = Build("bingo"); var caller = b.seats.Single(s => s.kind == SeatKind.Dealer);
            var players = b.seats.Where(s => s.kind == SeatKind.Table).ToList();
            Assert.AreEqual(20, players.Count);
            foreach (var p in players)
            {
                var look = Quaternion.Euler(0, p.yaw, 0) * Vector3.forward;
                Assert.Greater(look.z, .1f, $"{p.pos} panoya sırtını dönmüş");
                Assert.Greater(Vector3.Dot(look, (caller.pos - p.pos).normalized), 0, $"{p.pos} çağırıcıyı görmüyor");
            }
            for (int i = 0; i < players.Count; i++) for (int j = 0; j < i; j++) Assert.Greater(Vector3.Distance(players[i].pos, players[j].pos), .4f, "sandalyeler iç içe");
        }
    }
}
