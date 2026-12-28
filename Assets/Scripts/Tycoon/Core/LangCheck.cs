using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Ekranda kalmış Türkçe yazıyı bulur. LangScreenTests, Dil Galerisi ve F1 menüsü kullanır.
    /// Özel adlar (kişi, rakip, mahalle) Türkçe kalır, onlara bakmaz.
    public static class LangCheck
    {
        static readonly Regex Letters = new("[çğıöşüÇĞİÖŞÜ]");
        /// Türkçe harfi olmayan sık sözcükler. İngilizcede de olanlar (bar, on, an) burada yok.
        static readonly Regex Words = new(@"\b(ve|bir|bu|gece|gecelik|kasa|masa|masalar|misafir|devam|yok|evet|geri|salon|sahne|dekor|ses|taksit|hedef|gider)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        static readonly string[] Names = StaffTuning.Names.Concat(Rivals.StarNames).Concat(new[] { "Rıza", "Altın Saray", "Kadife Kulüp", "Liman Kahvesi", "Hasan Amca" }).OrderByDescending(n => n.Length).ToArray();
        static readonly Regex Known = new(@"(?<!\w)(" + string.Join("|", Names.Select(Regex.Escape)) + @")(?!\w)");

        public static bool IsTurkish(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || Names.Contains(text)) return false; // Deniz ve Işık hem ad hem sözlükte
            if (Lang.English && Lang.T(text) != text) return true; // sözlükte var ama ekrana çevrilmeden gelmiş
            text = Known.Replace(text, "");
            return Letters.IsMatch(text) || Words.IsMatch(text);
        }

        /// Bu öğenin altındaki Türkçe yazılar. onlyShown: gizli panellere bakma.
        public static List<string> In(VisualElement root, bool onlyShown = false)
        {
            var found = new List<string>();
            Look(root, onlyShown, found);
            return found;
        }

        static void Look(VisualElement e, bool onlyShown, List<string> found)
        {
            if (onlyShown && e.resolvedStyle.display == DisplayStyle.None) return;
            if (e is TextElement t && IsTurkish(t.text)) found.Add(t.text);
            if (IsTurkish(e.tooltip)) found.Add(e.tooltip);
            foreach (var c in e.hierarchy.Children()) Look(c, onlyShown, found);
        }
    }
}
