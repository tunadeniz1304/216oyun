using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Zamanlama çubuğunun 0..1 aralığındaki good/perfect bölgeleri (H-04).</summary>
    public struct StreetTimingBarZones
    {
        public float GoodMin;
        public float GoodMax;
        public float PerfectMin;
        public float PerfectMax;
        public float Target01;
    }

    /// <summary>
    /// Hile zamanlama çubuğunun görsel bölgeleri ve imleç konumu için saf model (H-04).
    /// TimingBar (Hi-Lo) döngüsel çubuğu ReflexKeyboardView BarPosition01'den alır;
    /// TimingStopwatch/ReflexWindow tek seferlik süpürmeyi hedef+hedef sonrası
    /// pencereden ölçekler. Bölgeler her zaman çubuk aralığına kırpılır.
    /// </summary>
    public static class StreetTimingBarModel
    {
        /// <summary>Tek seferlik süpürmenin toplam süresi: hedef an + good penceresinin 3 katı son pay.</summary>
        public static float SweepDuration(ReflexChallengeConfig config)
        {
            if (config == null) return 1f;
            float good = config.GoodWindowSeconds > 0f ? config.GoodWindowSeconds : 0.2f;
            float total = config.TargetSeconds + good * 3f;
            return total > 0.05f ? total : 0.05f;
        }

        public static StreetTimingBarZones ComputeZones(float target01, float perfectHalf01, float goodHalf01)
        {
            var zones = new StreetTimingBarZones();
            zones.Target01 = Clamp01(target01);
            float perfect = perfectHalf01 > 0f ? perfectHalf01 : 0f;
            float good = goodHalf01 > perfect ? goodHalf01 : perfect;
            zones.PerfectMin = Clamp01(zones.Target01 - perfect);
            zones.PerfectMax = Clamp01(zones.Target01 + perfect);
            zones.GoodMin = Clamp01(zones.Target01 - good);
            zones.GoodMax = Clamp01(zones.Target01 + good);
            return zones;
        }

        /// <summary>Refleks türüne göre görsel bölgeler.</summary>
        public static StreetTimingBarZones ZonesFor(
            ReflexKind kind, ReflexChallengeConfig config, float barPeriodSeconds, float barTarget01)
        {
            if (config == null) return ComputeZones(0f, 0f, 0f);
            if (kind == ReflexKind.TimingBar)
            {
                float period = barPeriodSeconds > 0f ? barPeriodSeconds : 2f;
                return ComputeZones(barTarget01,
                    config.PerfectWindowSeconds / period,
                    config.GoodWindowSeconds / period);
            }
            float sweep = SweepDuration(config);
            return ComputeZones(config.TargetSeconds / sweep,
                config.PerfectWindowSeconds / sweep,
                config.GoodWindowSeconds / sweep);
        }

        /// <summary>İmlecin çubuktaki 0..1 konumu.</summary>
        public static float SweepPosition(
            ReflexKind kind, float elapsedSeconds, float barPosition01,
            ReflexChallengeConfig config, float barPeriodSeconds)
        {
            if (kind == ReflexKind.TimingBar) return Clamp01(barPosition01);
            if (kind == ReflexKind.SequenceKeys) return 0f;
            return Clamp01(elapsedSeconds / SweepDuration(config));
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }
    }
}
