using UnityEngine;

namespace Casino.Tycoon
{
    /// Rulet çarkı ve topu (#422, yalnız House Edge). El oynanınca top çarkın tersine atılır, üç saniyede yavaşlayıp bir göze düşer ve çarkla birlikte döner.
    /// Topu krupiye alıp atar (#557): önce çarkın krupiyeye yakın kenarına, eline gelir. Gelen gözün rengi elin sonucuna uyar, onu masa seçer (TableBets.Aim).
    /// Masa boşalınca çark yavaşlayıp durur. Zamanı dışarıdan alır: 3x hızda hızlanır, duraklatınca durur.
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
        const float Track = .322f, Pocket = .238f, TrackHigh = .05f, PocketHigh = .033f, Fall = .6f, Low = .88f;
        /// Krupiyenin topu alması (saniye), topu bıraktığı yer (masada, +z'den derece) ve durduğu yer, çarkın ortasından.
        public const float Grab = .28f, Launch = 12, Stand = .22f;
        /// Gözün rengi: yeşil tek gözdür, sonra kırmızı ve siyah sırayla gelir (Shapes.Roulette).
        public enum Colour { Green, Red, Black }
        public static Colour ColourOf(int pocket) => pocket == 0 ? Colour.Green : pocket % 2 == 0 ? Colour.Red : Colour.Black;

        readonly Transform wheel, ball;
        readonly Vector3 centre;
        float speed, turned, t = float.MaxValue, from, to, lay; bool flung = true;

        /// Son düştüğü ya da düşeceği göz.
        public int Number { get; private set; }
        public bool Spinning => t < Seconds;
        /// Atıştan beri geçen saniye.
        public float Time => t;
        /// Yeni atış yapılabilir.
        public bool Ready => t >= Seconds + Rest;
        /// Bu atışın gözü masadaki bahislere göre seçildi mi?
        public bool Aimed { get; private set; }
        /// Krupiyenin elinin olması gereken yer: topu alırken ve atarken. Sonra null.
        public Vector3? Hand => t < Grab + .14f ? centre + Out(Launch, Track, TrackHigh + .03f) : null;
        /// Çarkın hızı, derece/sn.
        public float Speed => speed;
        /// Topun çarka göre açısı, 0-360.
        public float Angle => Mathf.Repeat(flung ? At(Share, from, to).angle : Mathf.LerpAngle(lay, Launch - turned, t / Grab), 360);
        float Share => Mathf.Clamp01((t - Grab) / (Seconds - Grab));

        public RouletteBall(Transform wheel, Transform ball, int seed)
        {
            (this.wheel, this.ball, centre) = (wheel, ball, wheel.localPosition);
            Number = (int)Mathf.Repeat(seed * 7, Pockets);
            turned = wheel.localEulerAngles.y;
            from = to = lay = Middle(Number);
            ball.localScale = Vector3.one * 1.3f; // uzaktan seçilsin
            Place();
        }
        static float Middle(int pocket) => (pocket + .5f) * 360 / Pockets;

        /// El oynandı. Top dönerken ya da yeni düşmüşken gelen eller aynı atıştan sayılır.
        public void Throw(int pocket)
        {
            if (!Ready) return;
            lay = Angle; t = 0; flung = Aimed = false; Land(pocket);
        }
        /// Atılan topun gözünü masanın sonucuna göre değiştirir. Atış başına bir kez.
        public void Aim(int pocket) { if (Aimed || !Spinning) return; Aimed = true; Land(pocket); Place(); }
        void Land(int pocket) { Number = (int)Mathf.Repeat(pocket, Pockets); to = Middle(Number); }

        /// playing: masada oynayan var.
        public void Step(float dt, bool playing)
        {
            if (dt <= 0) return;
            speed = Mathf.MoveTowards(speed, playing || Spinning ? WheelSpeed : 0, Pull * dt);
            turned = Mathf.Repeat(turned + speed * dt, 360);
            if (t < float.MaxValue) t += dt;
            if (!flung && t >= Grab) { flung = true; from = Mathf.Repeat(Launch - turned, 360); }
            Place();
        }

        void Place()
        {
            wheel.localRotation = Quaternion.Euler(0, turned, 0);
            if (!flung) { ball.localPosition = centre + TableBets.Slide(Out(turned + lay, Pocket, PocketHigh), Out(Launch, Track, TrackHigh), t / Grab); return; }
            var (angle, radius, height) = At(Share, from, to);
            ball.localPosition = centre + Out(turned + angle, radius, height);
        }
        static Vector3 Out(float angle, float radius, float height) { float a = angle * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius); }

        /// Atışın k anında (0-1) topun çarka göre açısı, uzaklığı ve yüksekliği. Açı azalır: top çarkın tersine döner.
        public static (float angle, float radius, float height) At(float k, float from, float to)
        {
            float way = Turns + Mathf.Repeat(from - to, 360), left = 1 - k;
            float high = 1 - Mathf.SmoothStep(0, 1, (k - Fall) / (Low - Fall));
            // göze düşerken iki küçük sekme
            float hop = k > Fall && k < 1 ? Mathf.Abs(Mathf.Sin((k - Fall) / (1 - Fall) * Mathf.PI * 3)) * (1 - k) * .1f : 0;
            return (to + way * left * left, Mathf.Lerp(Pocket, Track, high), Mathf.Lerp(PocketHigh, TrackHigh, high) + hop);
        }
    }
}
