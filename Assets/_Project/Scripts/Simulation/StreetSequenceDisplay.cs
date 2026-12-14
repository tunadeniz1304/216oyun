using System.Collections.Generic;

namespace HouseEdge.Simulation
{
    /// <summary>Üç kâğıt hile dizisinde tek tuşun gösterim durumu (H-07).</summary>
    public enum StreetSequenceKeyState
    {
        Pending = 0,
        Correct = 1,
        Wrong = 2
    }

    public class StreetSequenceKey
    {
        public char Key;
        public StreetSequenceKeyState State;
    }

    /// <summary>
    /// Hile tuş dizisinin ekranda gösterimi için saf model (H-07):
    /// hedef dizi harf harf tuşlara bölünür, girilen harf doğru/yanlış boyanır.
    /// Normalizasyon ReflexChallengeSession ile aynı kuralları izler
    /// (büyük harf; boşluk, tire ve alt çizgi yoksayılır).
    /// </summary>
    public static class StreetSequenceDisplay
    {
        public static string Normalize(string sequence)
        {
            if (string.IsNullOrEmpty(sequence)) return "";
            string upper = sequence.Trim().ToUpperInvariant();
            var kept = new char[upper.Length];
            int count = 0;
            for (int i = 0; i < upper.Length; i++)
            {
                char c = upper[i];
                if (c != ' ' && c != '-' && c != '_') kept[count++] = c;
            }
            return new string(kept, 0, count);
        }

        /// <summary>Hedef diziyi tek tek tuş gösterimlerine çevirir; girilen harf konumuna göre işaretler.</summary>
        public static List<StreetSequenceKey> Build(string targetSequence, string enteredSequence)
        {
            string target = Normalize(targetSequence);
            string entered = Normalize(enteredSequence);
            var keys = new List<StreetSequenceKey>(target.Length);
            for (int i = 0; i < target.Length; i++)
            {
                var key = new StreetSequenceKey();
                key.Key = target[i];
                if (i < entered.Length)
                    key.State = entered[i] == target[i]
                        ? StreetSequenceKeyState.Correct
                        : StreetSequenceKeyState.Wrong;
                else
                    key.State = StreetSequenceKeyState.Pending;
                keys.Add(key);
            }
            return keys;
        }

        /// <summary>"A B 3 K" biçiminde aralıklı metin (tek satırlık yedek gösterim).</summary>
        public static string FormatTarget(string targetSequence)
        {
            string target = Normalize(targetSequence);
            if (target.Length == 0) return "";
            var chars = new char[target.Length * 2 - 1];
            for (int i = 0; i < target.Length; i++)
            {
                chars[i * 2] = target[i];
                if (i * 2 + 1 < chars.Length) chars[i * 2 + 1] = ' ';
            }
            return new string(chars);
        }
    }
}
