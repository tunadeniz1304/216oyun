using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Yeni arayüzün simgeleri (#818).
    public class NewIconsTests
    {
        [Test] public void Every_build_group_has_its_own_picture()
        {
            var icons = System.Array.ConvertAll(Catalog.Categories, Icon.OfCategory);
            CollectionAssert.AllItemsAreUnique(icons);
            CollectionAssert.DoesNotContain(icons, Ico.Box);
        }

        [Test] public void Face_and_scale_stand_out_on_the_green_bar()
        {
            ColorUtility.TryParseHtmlString("#1D4637", out var bar);
            for (int mood = 0; mood < 3; mood++) Assert.GreaterOrEqual(Contrast(TycoonHud.FaceColour(mood), bar), 3, "yüz " + mood);
            foreach (TrustLevel level in System.Enum.GetValues(typeof(TrustLevel))) Assert.GreaterOrEqual(Contrast(TycoonHud.ScaleColour(level), bar), 3, "terazi " + level);
        }

        static float Contrast(Color a, Color b)
        {
            static float Light(Color c) => .2126f * c.linear.r + .7152f * c.linear.g + .0722f * c.linear.b;
            float x = Light(a), y = Light(b);
            return (Mathf.Max(x, y) + .05f) / (Mathf.Min(x, y) + .05f);
        }
    }
}
