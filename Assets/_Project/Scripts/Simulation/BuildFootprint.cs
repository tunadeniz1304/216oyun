namespace HouseEdge.Simulation
{
    /// <summary>
    /// Eşya ayak izi (footprint) rotasyon matematiği. 1 kare = 1 slot makinesi,
    /// 2x2 = rulet masası (MASTER). Rotasyon çeyrek tur (0-3) cinsindendir;
    /// tek (1 ve 3) turlarda genişlik/yükseklik takas edilir.
    /// </summary>
    public static class BuildFootprint
    {
        public static int NormalizeQuarterTurns(int rotationQuarterTurns)
        {
            int normalized = rotationQuarterTurns % 4;
            return normalized < 0 ? normalized + 4 : normalized;
        }

        /// <summary>Çeyrek turlar sonrası etkin ayak izi (w, h).</summary>
        public static void GetRotatedFootprint(int widthCells, int heightCells, int rotationQuarterTurns,
            out int rotatedWidth, out int rotatedHeight)
        {
            if (NormalizeQuarterTurns(rotationQuarterTurns) % 2 == 1)
            {
                rotatedWidth = heightCells;
                rotatedHeight = widthCells;
            }
            else
            {
                rotatedWidth = widthCells;
                rotatedHeight = heightCells;
            }
        }

        public static bool RectanglesOverlap(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh)
        {
            return ax < bx + bw && bx < ax + aw && ay < by + bh && by < ay + ah;
        }
    }
}
