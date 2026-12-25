using UnityEngine;

namespace Casino
{
    /// Çıkmadan önce kasaya uğramak (#693, yalnız House Edge) ve verilen noktaya tam olarak gitmek.
    public partial class Agent
    {
        /// Kasadan alacağı parası var: gişeye varınca ya da vazgeçince biter.
        public bool HasChips { get; private set; }
        /// Parası kalan müşteri hesaptan ayrıldı (NightFloor). Yolda bara ya da tuvalete uğrarsa unutmaz.
        public void KeepChips() => HasChips = role == Role.Guest;

        /// Kapıdan önce kasa. true: gişeye ya da sıraya gidiyor.
        bool CashFirst()
        {
            if (!HasChips) return false;
            if (Tycoon.Game.I?.Find<Tycoon.CashLine>()?.Next(this) == true) return true;
            HasChips = false;
            return false;
        }

        /// Boş gişeye yürür. Yol yoksa false, doğru kapıya gider.
        public bool TakeWindow(Seat s)
        {
            HasChips = false;
            cashing = true;
            GoSeat(s);
            return cashing = seat == s;
        }

        /// Noktanın kendisine gider, yakınına değil. Yürünemiyorsa false.
        public bool GoExactly(Vector2 p, Act a, float sec, Vector3? face = null)
        {
            if (!Nav.IsFree(p) || !Go(p, () => { body.act = a; timer = sec; if (face is { } f) Face(f); })) return false;
            if (path.Count > 0) path.RemoveAt(path.Count - 1); // yol karenin ortasında biter, son adım noktanın kendisidir
            path.Add(p);
            return true;
        }

        /// Oradaysa durup bekler, değilse gider.
        public bool StandAt(Vector2 p, Act a, float sec, Vector3 face)
        {
            if ((pos - p).sqrMagnitude > .03f) return GoExactly(p, a, sec, face);
            body.act = a;
            timer = sec;
            Face(face);
            return true;
        }
    }
}
