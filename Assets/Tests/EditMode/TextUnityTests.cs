using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Tek şeye tek ad, tek yazım (#908): Mood, Ranking, Heat −8, +50%.
    public class TextUnityTests
    {
        static readonly Regex Literal = new("\"((?:[^\"\\\\]|\\\\.)*)\"");
        static string Root => Path.Combine(UnityEngine.Application.dataPath, "Scripts", "Tycoon");

        static IEnumerable<(string file, int line, string text)> Texts(string path)
        {
            int n = 0;
            foreach (var raw in File.ReadLines(path))
            {
                n++;
                if (Regex.IsMatch(raw, @"^\s*//|Debug\.Log|Exception\(")) continue;
                foreach (Match m in Literal.Matches(raw))
                {
                    int note = raw.IndexOf(" //", StringComparison.Ordinal);
                    if ((note < 0 || m.Index < note) && !m.Value.EndsWith(".json\"")) yield return (Path.GetFileName(path), n, m.Groups[1].Value);
                }
            }
        }

        static IEnumerable<(string file, int line, string text)> AllTexts() =>
            Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal).SelectMany(Texts);

        [Test] public void Stat_names_and_rail_have_one_spelling()
        {
            Assert.AreEqual("Mood", StatNames.Of(Stat.Satisfaction));
            Assert.AreEqual("Mood +3", new StatChange { stat = Stat.Satisfaction, amount = 3 }.ToString());
            Assert.AreEqual("Mood −2", new StatChange { stat = Stat.Satisfaction, amount = -2 }.ToString());
            Assert.AreEqual("Mood −2.", StatNames.Say(new List<StatChange> { new() { stat = Stat.Satisfaction, amount = -2 } }));
            Assert.AreEqual("Mood", TycoonHud.Gauges.Single(g => g.stat == Stat.Satisfaction).name);
            Assert.AreEqual("Ranking", GaugeInfo.RailName("Ranking"));

            var order = new DailyOrder();
            order.Data.kind = DailyOrder.Kind.Satisfaction;
            order.Data.target = 70;
            Assert.AreEqual("Reach 70% Mood.", order.Sentence);
        }

        [Test] public void Heat_difficulty_and_poster_use_signed_percent()
        {
            Assert.AreEqual("Nightly Heat −20%", Difficulty.Of(Level.QuietStreet).effect);
            Assert.AreEqual("Normal Heat and rent", Difficulty.Of(Level.Harbor).effect);
            Assert.AreEqual("Nightly Heat +40%\nRent +25%", Difficulty.Of(Level.HotSummer).effect);

            var poster = new NightPoster();
            Assert.AreEqual("Shopkeepers +50% · Demand +15% · Bets −10%", poster.Tags(Poster.Neighbours));
            Assert.AreEqual("Demand +10% · Comfort +1 · Drink income −40%", poster.Tags(Poster.Two));
            StringAssert.DoesNotContain("x1.", poster.Tags(Poster.Neighbours));
            StringAssert.DoesNotContain("x0.", poster.Tags(Poster.Two));
        }

        [Test] public void Old_spellings_are_gone_from_players_texts()
        {
            var bad = new List<string>();
            foreach (var (file, line, text) in AllTexts())
                if (text.Contains("Satisfaction") || text.Contains("City ranking") || text == "Rank" ||
                    Regex.IsMatch(text, @"\bx[01]\.|\bheat [-+]|Heat -"))
                    bad.Add($"{file}:{line} \"{text}\"");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test] public void Minus_signs_in_target_labels_are_real()
        {
            var files = new[] { "Economy/LateGoals.cs", "Events/GuestEvents.cs", "Core/Difficulty.cs", "Economy/LoanView.cs", "Economy/NightPoster.cs" };
            var bad = new List<string>();
            foreach (var rel in files)
                foreach (var (file, line, text) in Texts(Path.Combine(Root, rel)))
                    if (Regex.IsMatch(text, @"[ (]-[\d{$]"))
                        bad.Add($"{file}:{line} \"{text}\"");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
