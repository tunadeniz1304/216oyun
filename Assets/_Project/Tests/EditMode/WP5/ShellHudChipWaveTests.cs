using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;

namespace HouseEdge.Tests.WP5Visual
{
    /// <summary>
    /// WP-5 görsel denetim dalgası (V60, V65, V66): Shell akışı, HUD $500 hedefi
    /// ve tek etkileşimli çip seçici için saf kural/metin/yerleşim testleri.
    /// </summary>
    [TestFixture]
    public class ShellHudChipWaveTests
    {
        // ------------------------------------------------------------ V60: Shell

        // ------------------------------------------------------------ V66: çipler

        // ------------------------------------------------------------ V65: HUD + tutorial

        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '\u00b7' || c == '\u2014' || c == '\u2013') width += 0.60f;
                else if (char.IsUpper(c)) width += 0.70f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.56f;
            }
            return width * fontSize + UnityEngine.Mathf.Max(0, text.Length - 1) * spacing;
        }
    }
}
