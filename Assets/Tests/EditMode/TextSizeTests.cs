using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Panellerdeki yazılar okunur boyda (#448). Ekranların taşıp taşmadığına Casino > Dil Galerisi bakar.
    public class TextSizeTests
    {
        /// 1080p için okunur sınır.
        const float Smallest = 18;

        TextSize old;
        [SetUp] public void Up() => old = Settings.Text;
        [TearDown] public void Down() => Settings.Text = old;

        static IEnumerable<string> Sheets => Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "UI"), "*.uss", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(Path.Combine(Application.dataPath, "Resources", "UI"), f).Replace('\\', '/'));

        [TestCaseSource(nameof(Sheets))]
        public void No_style_has_text_smaller_than_18(string file)
        {
            var small = new List<string>();
            var lines = File.ReadAllLines(Path.Combine(Application.dataPath, "Resources", "UI", file));
            for (int i = 0; i < lines.Length; i++)
                foreach (Match m in Regex.Matches(lines[i], @"font-size:\s*([\d.]+)"))
                    if (float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) < Smallest) small.Add($"{Path.GetFileName(file)}:{i + 1} {m.Value}");
            CollectionAssert.IsEmpty(small);
        }

        [Test] public void No_code_sets_a_text_size()
        {
            foreach (var f in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs", SearchOption.AllDirectories))
                StringAssert.DoesNotContain("style.fontSize", File.ReadAllText(f), f);
        }

        [Test] public void Text_size_is_remembered()
        {
            Settings.Text = TextSize.Large;
            Settings.Load();
            Assert.AreEqual(TextSize.Large, Settings.Text);
            Settings.Text = TextSize.Normal;
            Settings.Load();
            Assert.AreEqual(TextSize.Normal, Settings.Text);
        }

        [Test] public void Large_text_is_at_least_30_percent_larger_and_only_in_House_Edge()
        {
            Settings.Text = TextSize.Normal;
            Assert.AreEqual(1, Settings.TextScale(true));
            Settings.Text = TextSize.Large;
            Assert.GreaterOrEqual(Settings.TextScale(true), 1.3f);
            Assert.AreEqual(1, Settings.TextScale(false), "eski modların ekranı büyümez");
        }
    }
}
