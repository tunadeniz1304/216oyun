using UnityEngine;

namespace Casino.Tycoon
{
    /// Rulet çarkı ve topu (#422, yalnız House Edge). El oynanınca top çarkın tersine atılır, üç saniyede yavaşlayıp bir göze düşer ve çarkla birlikte döner.
    /// Masa boşalınca çark yavaşlayıp durur. Gelen göz kazanca bağlı değildir. Zamanı dışarıdan alır: 3x hızda hızlanır, duraklatınca durur.
    public class RouletteBall
    {
        public const float Seconds = 3;
        /// Top gözde en az bu kadar bekler, sonra sıradaki el yeni atış başlatır.
        public const float Rest = 1.1f;
        /// Çarkın hızı (derece/sn), oynayan varken; hızlanma ve yavaşlama ivmesi.
        const float WheelSpeed = 75, Pull = 45;
        /// Atış boyunca çarka göre en az üç tur.
        const float Turns = 3 * 360;
        /// Göz: çarkın renkli halkasındaki 36 dilim (Shapes.Roulette). Topun koştuğu kenar, düştüğü göz, atışın ve düşüşün payları.
        public const int Pockets = 36;
        const float Track = .322f, Pocket = .238f, TrackHigh = .05f, PocketHigh = .033f, Lift = .08f, Fall = .6f, Land = .88f;

        readonly Transform wheel, ball;
        readonly Vector3 centre;
        float speed, turned, t = float.MaxValue, from, to;

        /// Son düştüğü ya da düşeceği göz.
        public int Number { get; private set; }
        public bool Spinning => t < Seconds;
        /// Çarkın hızı, derece/sn.
        public float Speed => speed;
        /// Topun çarka göre açısı, 0-360.
        public float Angle => Mathf.Repeat(At(Mathf.Clamp01(t / Seconds), from, to).angle, 360);

        public RouletteBall(Transform wheel, Transform ball, int seed)
        {
            (this.wheel, this.ball, centre) = (wheel, ball, wheel.localPosition);
            Number = (int)Mathf.Repeat(seed * 7, Pockets);
            turned = wheel.localEulerAngles.y;
            from = to = Middle(Number);
            ball.localScale = Vector3.one * 1.3f; // uzaktan seçilsin
            Place();
        }
        static float Middle(int pocket) => (pocket + .5f) * 360 / Pockets;

        /// El oynandı. Top dönerken ya da yeni düşmüşken gelen eller aynı atıştan sayılır.
        public void Throw(int pocket)
        {
            if (t < Seconds + Rest) return;
            from = Angle;
            Number = (int)Mathf.Repeat(pocket, Pockets);
            to = Middle(Number);
            t = 0;
        }

        /// playing: masada oynayan var.
        public void Step(float dt, bool playing)
        {
            if (dt <= 0) return;
            speed = Mathf.MoveTowards(speed, playing || Spinning ? WheelSpeed : 0, Pull * dt);
            turned = Mathf.Repeat(turned + speed * dt, 360);
            if (t < float.MaxValue) t += dt;
            Place();
        }

        void Place()
        {
            wheel.localRotation = Quaternion.Euler(0, turned, 0);
            var (angle, radius, height) = At(Mathf.Clamp01(t / Seconds), from, to);
            float a = (turned + angle) * Mathf.Deg2Rad;
            ball.localPosition = centre + new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
        }

        /// Atışın k anında (0-1) topun çarka göre açısı, uzaklığı ve yüksekliği. Açı azalır: top çarkın tersine döner.
        public static (float angle, float radius, float height) At(float k, float from, float to)
        {
            float way = Turns + Mathf.Repeat(from - to, 360), left = 1 - k;
            float up = Mathf.SmoothStep(0, 1, k / Lift), down = Mathf.SmoothStep(0, 1, (k - Fall) / (Land - Fall)), high = up * (1 - down);
            // göze düşerken iki küçük sekme
            float hop = k > Fall && k < 1 ? Mathf.Abs(Mathf.Sin((k - Fall) / (1 - Fall) * Mathf.PI * 3)) * (1 - k) * .1f : 0;
            return (to + way * left * left, Mathf.Lerp(Pocket, Track, high), Mathf.Lerp(PocketHigh, TrackHigh, high) + hop);
        }
    }
}
