using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Dış görünüş (#734): kumarhane ön yazısı, arka otel çatıları, çarşı tabelaları ve sahil çevresi.
    public class ExteriorVisualTests
    {
        [TearDown] public void Down() => Game.Close();

        static Vector3[] Points(MeshKit k) => k.Empty ? new Vector3[0] : k.ToMesh("test", out _).vertices;
        static int VertexCount(MeshKit k) => k.Empty ? 0 : k.ToMesh("test", out _).vertexCount;

        static Site Make(int tier, float more = 0)
        {
            var v = VenueDefs.Of(tier);
            var r = v.hall().room;
            var s = new Site(new RoomData { w = r.w + more, d = r.d + more });
            SurroundingShapes.Build(v.district, s);
            return s;
        }

        static bool SamePoints(MeshKit a, MeshKit b)
        {
            var pa = Points(a);
            var pb = Points(b);
            if (pa.Length != pb.Length) return false;
            for (int i = 0; i < pa.Length; i++)
                if ((pa[i] - pb[i]).magnitude > 1e-4f) return false;
            return true;
        }

        /// Noktanın doğru parçasına en kısa uzaklığı.
        static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-8f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        /// İki nokta arasındaki yatay (x, z) uzaklığı.
        static float FlatDistance(Vector3 a, Vector3 b) =>
            Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [Test] public void Casino_front_defaults_to_CASINO_not_HOTEL()
        {
            const float wallT = .26f;
            var g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(1).Make(), 1500);
            Assert.IsNull(g.Find<Moving>().Jump(3));

            var kDefault = new MeshKit();
            Branding.Set(Branding.Reset);
            Shapes.HotelFront(kDefault, wallT);

            var kCasino = new MeshKit();
            Branding.Set(s => { s.sign = "CASINO"; s.font = 0; s.neon = 2; });
            Shapes.HotelFront(kCasino, wallT);

            var kHotel = new MeshKit();
            Branding.Set(s => { s.sign = "HOTEL"; s.font = 0; s.neon = 2; });
            Shapes.HotelFront(kHotel, wallT);

            var kCustom = new MeshKit();
            Branding.Set(s => { s.sign = "Lucky Ace"; s.font = 0; s.neon = 1; });
            Shapes.HotelFront(kCustom, wallT);

            Assert.IsFalse(kDefault.Empty);
            Assert.IsTrue(SamePoints(kDefault, kCasino), "boş ad varsayılan olarak CASINO çizilmeli");
            Assert.IsFalse(SamePoints(kDefault, kHotel), "HOTEL yazısı CASINO'dan farklı olmalı");
            Assert.IsFalse(SamePoints(kDefault, kCustom), "özel ad CASINO'dan farklı olmalı");
        }

        [Test] public void Background_hotel_has_roof_details_on_both_wings()
        {
            var s = Make(3);

            var wing = Points(s.tall[1]);
            Assert.IsTrue(wing.Any(p => p.y > 5.4f && p.x > s.right + 19 && p.x < s.right + 26 && p.z > s.front && p.z < s.back + 3), "yan otel kanadının çatısında havalandırma/parapet yok");

            var main = Points(s.tall[0]);
            Assert.IsTrue(main.Any(p => p.y > 7.7f && p.z > s.back + 20.2f && p.z < s.back + 25 && p.x > s.left && p.x < s.right),
                "ana otelin arka çatı bandında havalandırma/kule yok");
        }

        [Test] public void Nightclub_blade_signs_align_to_building_seams_and_have_brackets()
        {
            var s = Make(2);

            Assert.GreaterOrEqual(s.bladeSigns.Count, 4);
            Assert.GreaterOrEqual(s.bladeSigns.Count(b => b.wall == 0), 2);
            Assert.GreaterOrEqual(s.bladeSigns.Count(b => b.wall == 1), 1);
            Assert.GreaterOrEqual(s.bladeSigns.Count(b => b.wall == 3), 1);

            foreach (var b in s.bladeSigns)
                Assert.IsTrue(s.buildingSeams.Any(q => q.wall == b.wall && FlatDistance(q.at, b.at) < .05f),
                    $"duvar {b.wall} tabelası {b.at} binanın derzine denk gelmiyor");

            Assert.IsFalse(s.signs[0, 0].Empty);
            Assert.IsFalse(s.signs[1, 0].Empty);
            Assert.IsFalse(s.signs[3, 0].Empty);
        }

        [Test] public void Coast_rear_angle_promenade_and_boardwalk_have_props_without_blocking_walks()
        {
            var s = Make(3);
            float deck = s.front - 1.4f, sand = deck - 2.2f, sea = sand - 5.2f, other = s.left - 4.6f - 4.2f;
            var props = Points(s.props);

            int boardwalk = props.Count(p => p.z > sand && p.z < deck && p.y > .2f);
            int beach = props.Count(p => p.x < s.left - 3f && p.z > sea && p.z < sand && p.y > .2f);
            int park = props.Count(p => p.x < other - 4f && p.z > deck && p.y > .2f);
            Assert.GreaterOrEqual(boardwalk, 20, "tahta gezinti yolunda yeterli eşya yok");
            Assert.GreaterOrEqual(beach, 20, "batı kumsalında yeterli eşya yok");
            Assert.GreaterOrEqual(park, 20, "yolun karşısındaki batı sahil parkında yeterli eşya yok");

            foreach (var p in props)
            {
                if (p.y <= .05f || p.y >= 2.2f) continue; // yüksek palmiye dalları ve lamba kolları yayaların başının üstündedir
                var q = new Vector2(p.x, p.z);
                foreach (var (a, b) in s.walks)
                    if (DistToSegment(q, a, b) < .18f)
                        Assert.Fail($"eşya {p} yürüyüş çizgisi {a}-{b} üstünde");
            }

            int Total(Site site) => site.tall.Append(site.props).Append(site.ground).Append(site.town).Sum(VertexCount);
            Assert.Less(Total(s), 275000, "Coast: çok ağır");
            Assert.Less(Total(Make(3, 9)), 340000, "Coast +9: çok ağır");
        }
    }
}
