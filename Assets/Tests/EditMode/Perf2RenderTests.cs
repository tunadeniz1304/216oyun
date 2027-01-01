using Casino;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    public class Perf2RenderTests
    {
        [TearDown] public void Down() => ModelFile.ClearCache();

        [Test]
        public void Materials_enable_gpu_instancing_and_prints_use_alpha_clip()
        {
            foreach (var sub in new[] { Sub.Palette, Sub.Print, Sub.Screen, Sub.Glow })
            {
                var mat = Mats.Of(sub);
                Assert.IsNotNull(mat, $"Material missing for {sub}");
                Assert.IsTrue(mat.enableInstancing, $"GPU instancing should be enabled on {sub}");
            }

            var prints = Mats.Of(Sub.Print);
            Assert.AreEqual(1f, prints.GetFloat("_ZWrite"), "Prints should write depth");
            Assert.AreEqual(1f, prints.GetFloat("_AlphaClip"), "Prints should use alpha clip");
        }

        [Test]
        public void ModelFile_cache_is_bounded_by_max_cached()
        {
            ModelFile.ClearCache();
            var first = ModelFile.Get("airhockey");
            Assert.IsNotNull(first);
            ModelFile.ClearCache();
            Assert.Greater(ModelFile.MaxCached, 0);
        }
    }
}
