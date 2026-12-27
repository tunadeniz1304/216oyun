using UnityEngine;

namespace Casino.Tycoon
{
    /// Nehir gemisinin yolculuğu (#838): 23:00'te iskeleden ayrılır, 03:00'te döner. Yalnız hesaptır: aynı an hep aynı yeri verir, kayda bir şey yazmaz.
    /// Gemi önce yana açılır, sonra ilerler; dönüşte önce durur, sonra yanaşır. Böylece iskele çarka hiç çarpmaz.
    public static class RiverVoyage
    {
        /// Kalkış ve dönüş, saniye: gecenin üçte birinde ayrılır, kapanışta döner. Yazılan saat ilk mekânın saatidir (Tuning.MinutesOpen).
        public const float Leaves = Tuning.NightLength * 2 / 6, Returns = Tuning.NightLength, Seconds = Returns - Leaves;
        /// Yanaşma ve açılma payı, hızlanma payı (yolun oranı), iskeleden açıldığı uzaklık (metre).
        const float Berth = .12f, Rest = .04f, Ramp = .14f; public const float Away = 4;

        /// Gecenin bu saniyesinde yolun neresinde? 0 ve 1: iskelede.
        public static float At(float clock) => Mathf.InverseLerp(Leaves, Returns, clock);
        static float Under(float t) => Mathf.Clamp01((t - Rest) / (1 - 2 * Rest));
        /// Aldığı yol, metre. 1'de tam bir turdur: aynı iskeleye döner.
        public static float Gone(float t)
        {
            float u = Under(t), top = 1 / (1 - Ramp);
            return RiverShoreShapes.Route * (u < Ramp ? top * u * u / (2 * Ramp) : u > 1 - Ramp ? 1 - top * (1 - u) * (1 - u) / (2 * Ramp) : top * (u - Ramp / 2));
        }
        /// Makinenin gücü, 0-1.
        public static float Power(float t) { float u = Under(t); return Mathf.Clamp01(Mathf.Min(u, 1 - u) / Ramp); }
        /// Kıyının gemiden uzaklaştığı ara, metre.
        public static float Off(float t) => Away * Mathf.SmoothStep(0, 1, t / Berth) * Mathf.SmoothStep(0, 1, (1 - t) / Berth);
        /// Bu kadar yol alınınca kıyı diliminin yeri. Burun -x'te: kıyı +x'e akar, sona gelen dilim başa geçer.
        public static float SliceX(int slice, float gone)
        {
            const float half = RiverShoreShapes.Route / 2;
            return Mathf.Repeat(gone - slice * RiverShoreShapes.Step + half, RiverShoreShapes.Route) - half;
        }
    }
}
