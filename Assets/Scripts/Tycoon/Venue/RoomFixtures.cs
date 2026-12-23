using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odayla birlikte gelen, taşınamayan parçalar nerede duruyor? Kaydedilmez, odanın ölçüsünden ve kapısının yerinden hesaplanır.
    /// Yürüme, yerleştirme ve çizim (RoomParts) aynı yere bakar. solid false: üstünden yürünür ama üstüne eşya konmaz.
    public static class RoomFixtures
    {
        const float Leaf = 1.02f;

        public static bool Is(this RoomZone z, RoomKind kind) => z.room == kind.ToString();

        public static IEnumerable<(Rect area, bool solid)> Of(RoomZone z)
        {
            if (z.Is(RoomKind.Vault))
            {
                yield return (Boxes(z), true);
                yield return (DoorLeaf(z, .16f), true);
            }
            else if (z.Is(RoomKind.SecretEntrance))
            {
                yield return (Hatch(z), false);
                yield return (Crates(z), true);
                yield return (DoorLeaf(z, .24f), true);
            }
            else if (z.Is(RoomKind.Vip))
            {
                foreach (int e in new[] { -1, 1 })
                {
                    yield return (Around(Post(z, e), .16f), true);
                    yield return (Around(Lamp(z, e), .3f), true);
                }
            }
        }
        static Rect Around(Vector2 c, float size) => new(c.x - size / 2, c.y - size / 2, size, size);

        /// Kasa odasının kiralık kasaları, sağ duvarda.
        public static Rect Boxes(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .42f, r.yMin + .1f, .42f, 2.7f); }
        /// Tünelin kapağı. Binanın kenarından uzakta: yakın olsaydı inenlerin ayakları zeminin altından görünürdü.
        public static Rect Hatch(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMin + .1f, r.yMin + 1.5f, 1.05f, 1.05f); }
        public static Rect Crates(RoomZone z) { var r = HallPlan.Of(z); return new Rect(r.xMax - .58f, r.yMin + .15f, .54f, 1.25f); }
        /// İçeri açık duran kapı kanadı, kapının sağında.
        public static Rect DoorLeaf(RoomZone z, float thick) { var r = HallPlan.Of(z); return new Rect(Mathf.Min(z.door + HallPlan.Doorway / 2 + .03f, r.xMax - thick - .01f), r.yMax - Leaf, thick, Leaf); }
        /// VIP odanın kapısındaki yaldızlı direkler ve sokak tarafındaki köşelerin lambaları. e: -1 sol, 1 sağ.
        public static Vector2 Post(RoomZone z, int e) => new(z.door + e * .8f, HallPlan.Of(z).yMax - .4f);
        public static Vector2 Lamp(RoomZone z, int e) { var r = HallPlan.Of(z); return new Vector2(r.center.x + e * (r.width / 2 - .22f), r.yMin + .22f); }
    }
}
