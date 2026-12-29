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
    /// Personel ekranında kilitli rol okunur, sahne rolünün tek adı vardır (#505).
    public class StaffScreenTests
    {
        const float Readable = 4.5f;

        // ---------- stil dosyalarından ekrandaki renk ----------
        class Rule { public string[] path; public int weight, order; public Dictionary<string, string> values; }

        /// Pencerede uygulanan dosyalar, oyundaki sırayla.
        static List<Rule> Rules()
        {
            var all = new List<Rule>();
            foreach (var file in new[] { "Hud.uss", "Tycoon/Core.uss", "Tycoon/Staff.uss" })
            {
                string text = ContrastTests.WithTokens(Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", file)), @"/\*.*?\*/", "", RegexOptions.Singleline));
                foreach (Match m in Regex.Matches(text, @"([^{}]+)\{([^}]*)\}"))
                {
                    var values = m.Groups[2].Value.Split(';').Select(v => v.Split(new[] { ':' }, 2)).Where(v => v.Length == 2).GroupBy(v => v[0].Trim()).ToDictionary(v => v.Key, v => v.Last()[1].Trim());
                    foreach (var selector in m.Groups[1].Value.Split(','))
                        all.Add(new Rule { path = selector.Trim().Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries), weight = Regex.Matches(selector, @"[.:]").Count, order = all.Count, values = values });
                }
            }
            return all;
        }

        /// "a b:hover" gibi yazılmış elemana ".a:hover" parçası uyuyor mu?
        static bool Fits(string part, string element)
        {
            var has = Regex.Matches(element, @":?[\w-]+").Select(m => m.Value).ToList();
            return Regex.IsMatch(part, @"^([.:][\w-]+)+$") && Regex.Matches(part, @"[.:][\w-]+").All(m => has.Contains(m.Value.TrimStart('.')));
        }

        static string Value(string name, string[] tree, int at)
        {
            bool Match(Rule r)
            {
                if (!Fits(r.path[^1], tree[at])) return false;
                int left = r.path.Length - 2;
                for (int i = at - 1; i >= 0 && left >= 0; i--) if (Fits(r.path[left], tree[i])) left--;
                return left < 0;
            }
            return Rules().Where(r => r.values.ContainsKey(name) && Match(r)).OrderBy(r => r.weight).ThenBy(r => r.order).LastOrDefault()?.values[name];
        }

        static Color Parse(string value)
        {
            if (value == null) return Color.clear;
            if (ColorUtility.TryParseHtmlString(value, out var c)) return c;
            var n = Regex.Matches(value, @"[\d.]+").Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
            Assert.IsTrue(value.StartsWith("rgb") && n.Length >= 3, value);
            return new Color(n[0] / 255, n[1] / 255, n[2] / 255, n.Length > 3 ? n[3] : 1);
        }

        static Color Over(Color top, Color under) { var c = Color.Lerp(under, top, top.a); c.a = 1; return c; }

        /// Ekrandaki renk: zeminler üst üste biner, her elemanın saydamlığı içindekilerle birlikte sayılır.
        static Color Seen(string[] tree, bool text, Color under, int at = 0)
        {
            var c = Over(Parse(Value("background-color", tree, at)), under);
            if (at < tree.Length - 1) c = Seen(tree, text, c, at + 1);
            else if (text) c = Over(Parse(Value("color", tree, at)), c);
            return Color.Lerp(under, c, float.Parse(Value("opacity", tree, at) ?? "1", CultureInfo.InvariantCulture));
        }

        static float Light(Color c)
        {
            static float Part(float v) => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Part(c.r) + .7152f * Part(c.g) + .0722f * Part(c.b);
        }
        static float Contrast(Color a, Color b) => (Mathf.Max(Light(a), Light(b)) + .05f) / (Mathf.Min(Light(a), Light(b)) + .05f);

        static string[] Tree(string state, string label) => new[] { "scrim he-dim", "panel he-window", "staff-body", "staff-roles", "staff-role-btn " + state, label };
        static Color Back(string state) => Seen(Tree(state, "staff-role-name"), false, Color.black);

        // ---------- okunurluk ----------
        [Test] public void The_ratio_is_the_known_one()
        {
            Assert.AreEqual(21, Contrast(Color.black, Color.white), .01f);
            Assert.AreEqual(4.54f, Contrast(Parse("#767676"), Color.white), .01f);
        }

        [Test] public void Every_role_button_can_be_read([Values("", ":hover", "on", "on :hover", "locked", "locked :hover", "on locked", "on locked :hover")] string state, [Values("staff-role-name", "staff-role-why")] string label)
        {
            var tree = Tree(state, label);
            float ratio = Contrast(Seen(tree, true, Color.black), Seen(tree, false, Color.black));
            TestContext.WriteLine($"{ratio:0.00}");
            Assert.GreaterOrEqual(ratio, Readable, $"'{state}' {label}");
        }

        [Test] public void A_locked_role_still_looks_locked([Values("", ":hover")] string over)
        {
            Assert.Greater(Contrast(Back("locked " + over), Back(over)), 1.2f);
            Assert.Greater(Contrast(Back("on locked " + over), Back("on " + over)), 1.2f);
            Assert.AreEqual(Back("locked"), Back("locked " + over), "üstüne gelince açık rol gibi parlamaz");
        }

        [Test] public void A_role_button_has_room_for_the_name_and_one_short_mark()
        {
            var tree = Tree("", "staff-role-why");
            Assert.AreEqual(54f, float.Parse(Value("height", tree, 4).Replace("px", ""), CultureInfo.InvariantCulture));
            Assert.AreEqual(18f, float.Parse(Value("font-size", tree, 5).Replace("px", ""), CultureInfo.InvariantCulture));
        }

        // ---------- rolün adı ----------
        [Test] public void The_guide_uses_the_name_in_the_hire_list()
        {
            string name = StaffTuning.Title(Role.Singer);
            Assert.AreEqual("Performer", name);
            Assert.AreEqual($"Choose {name}.", GuideView.ChoosePerformer);
            Assert.AreEqual($"Your stage needs a {name.ToLowerInvariant()}. Open Staff.", GuideView.NeedPerformer);
            Assert.AreEqual($"Hire a {name.ToLowerInvariant()}.", GuideView.HirePerformer);
        }

        [Test] public void The_team_list_says_the_role_first([Values] bool pianist)
        {
            var w = new Worker { role = nameof(Role.Singer), pianist = pianist };
            Assert.AreEqual(pianist ? "Performer, pianist" : "Performer, singer", StaffPanel.TitleOf(w));
            Assert.AreEqual(pianist ? "Pianist" : "Singer", StaffTuning.Title(w), "adayın kartı");
            Assert.AreEqual("Dealer, apprentice", StaffPanel.TitleOf(new Worker { role = nameof(Role.Dealer), apprentice = true }));
            Assert.AreEqual("Bouncer", StaffPanel.TitleOf(new Worker { role = nameof(Role.Guard) }));
        }
    }
}
