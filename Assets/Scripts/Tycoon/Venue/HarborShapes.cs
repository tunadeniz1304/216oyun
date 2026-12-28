using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kahvehanenin liman ve duvar süsleri (#975). Modeller Tools/make_item_models.py'den gelir.
    public static partial class Shapes
    {
        public static void UmbrellaStand(Shape s)
        {
            FromFile(s, "umbrella");
            s.Foot(.34f, .34f);
            s.o.height = .86f;
        }

        /// Duvar işi: modelin arkası duvara sıfıra oturur.
        public static void Dartboard(Shape s)
        {
            s.k.Push(V(0, 0, -.03f));
            FromFile(s, "dartboard");
            s.k.Pop();
            s.Foot(.92f, .92f);
            s.o.height = .9f;
        }

        public static void CanaryCage(Shape s)
        {
            FromFile(s, "birdcage");
            s.Foot(.44f, .44f);
            s.o.height = 1.62f;
        }

        public static void ShipWheel(Shape s)
        {
            s.k.Push(V(0, 0, -.04f));
            FromFile(s, "shipwheel");
            s.k.Pop();
            s.Foot(.96f, .96f);
            s.o.height = .94f;
        }

        public static void FishingNet(Shape s)
        {
            s.k.Push(V(0, 0, -.06f));
            FromFile(s, "fishnet");
            s.k.Pop();
            s.Foot(1.30f, .96f);
            s.o.height = .94f;
        }

        public static void ModelShip(Shape s)
        {
            s.k.Push(V(-.03f, 0, 0));
            FromFile(s, "modelship");
            s.k.Pop();
            s.Foot(.94f, .30f);
            s.o.height = .71f;
        }

        public static void Boombox(Shape s)
        {
            s.k.Push(V(.07f, 0, .035f));
            FromFile(s, "boombox");
            s.k.Pop();
            s.Foot(.80f, .22f);
            s.o.height = .54f;
        }

        public static void WallCalendar(Shape s)
        {
            // Modeli duvara sıfırla, ortala; yaprak ayrı parça olarak gecenin numarasını çizer.
            s.k.Push(V(-.145f, -.05f, -.02f));
            FromFile(s, "wallcal");
            s.k.Pop();
            var page = s.Part(Tycoon.HarborPage.Part, V(-.145f, -.032f, -.040f));
            Tycoon.HarborPage.Static(page, 1);
            s.Foot(.72f, .70f);
            s.o.height = .66f;
        }
    }
}
