using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public static partial class Shapes
    {
        /// Rozet çerçevesi (#672): ahşap çerçeve, krem pano, on iki yer. Kazanılan rozet renkli altın madalyadır, ötekinin yeri boş halkadır.
        public static void BadgeBoard(Shape s)
        {
            var k = s.k; const float W = 1.56f, H = 1.06f; int mask = Tycoon.Badges.Mask(Tycoon.Game.I);
            k.Box(V(0, 0, -.022f), V(W, H, .044f), Pal.WoodDark, .016f); k.Box(V(0, 0, -.046f), V(W - .1f, H - .1f, .012f), Pal.Gold, .005f); k.Box(V(0, 0, -.052f), V(W - .15f, H - .15f, .012f), Pal.Cream, .003f);
            for (int i = 0; i < Tycoon.Badges.All.Length; i++)
            {
                float x = (i % 4 - 1.5f) * .345f, y = .3f - i / 4 * .3f;
                if ((mask & 1 << i) == 0) { Facing(k, x, y - .015f, -.056f); Ring(k, V(0, .004f, 0), .088f, .088f, .007f, Pal.BeigeDark, 20); k.Pop(); continue; }
                var c = Tycoon.Badges.All[i].colour;
                foreach (int e in new[] { -1, 1 }) { k.Push(V(x + e * .03f, y + .085f, -.062f), Quaternion.Euler(0, 0, e * -16)); k.Box(Vector3.zero, V(.042f, .1f, .01f), c, .003f); k.Pop(); } // kurdele
                Facing(k, x, y - .015f, -.058f); k.Cylinder(Vector3.zero, .098f, .024f, Pal.Gold, 24, .007f); k.Cylinder(V(0, .02f, 0), .076f, .009f, c, 24, .003f);
                k.Push(V(0, .027f, 0)); k.Loft(StarOutline(.056f, .024f), new[] { P(0, 0), P(0, .006f), P(-.008f, .011f) }, Pal.Gold); k.Pop(); k.Pop();
            }
            s.Light(V(0, .1f, -.6f), Pal.GlowWarm, 1.8f, .8f); s.Foot(W, H); s.o.height = .5f;
        }

        /// Beş köşeli yıldızın dış hattı, bir ucu yukarı bakar.
        static Vector2[] StarOutline(float r, float inner)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < 10; i++) { float a = PI / 2 + i * PI / 5, q = i % 2 == 0 ? r : inner; o.Add(new Vector2(Cos(a) * q, Sin(a) * q)); }
            return o.ToArray();
        }
    }
}
