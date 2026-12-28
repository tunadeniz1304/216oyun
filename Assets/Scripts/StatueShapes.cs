using UnityEngine;

namespace Casino
{
    /// Kumarhanenin heykelleri, çiçek kulesi ve ayaklı saati (#983). Kartları PackStatues.cs'te.
    public static partial class Shapes
    {
        static void Statue(Shape s, string file, float w, float d, float height) { FromFile(s, file); s.Foot(w, d); s.o.height = height; }

        public static void GoldenLion(Shape s) => Statue(s, "goldenlion", .74f, 1.04f, 1.56f);
        /// Yedi geceden sonra kurumuş hâli (ShortLived).
        public static void FlowerTower(Shape s) => Statue(s, Tycoon.ShortLived.Wilted(s.d) ? "flowertowerdry" : "flowertower", .9f, .9f, 1.73f);
        public static void MarbleBust(Shape s) => Statue(s, "marblebust", .54f, .5f, 1.72f);
        public static void IceSwan(Shape s) => Statue(s, "iceswan", 1.02f, .82f, 1.52f);
        public static void GrandClock(Shape s)
        {
            Statue(s, "grandclock", .64f, .44f, 2.22f); // akrep ve yelkovanı PlacedItem döndürür
            var hour = s.Part("hour", V(0, 1.645f, -.207f)); hour.Box(V(0, .042f, 0), V(.016f, .1f, .005f), Pal.Black, .001f);
            var minute = s.Part("minute", V(0, 1.645f, -.213f)); minute.Box(V(0, .062f, 0), V(.01f, .145f, .005f), Pal.Black, .001f);
            minute.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); minute.Cylinder(Vector3.zero, .014f, .008f, Pal.Gold, 10, .002f); minute.Pop();
        }
    }
}
