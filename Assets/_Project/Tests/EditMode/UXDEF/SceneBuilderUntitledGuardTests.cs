using System;
using HouseEdge.Editor;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    [TestFixture]
    public class SceneBuilderUntitledGuardTests
    {
        private const string MainMenu = "Assets/_Project/Scenes/MainMenu.unity";
        private const string Venue = "Assets/_Project/Scenes/Venue.unity";

        [TestCase(null)]
        [TestCase("")]
        public void CleanUntitled_OpensFirstScene(string path)
        {
            Assert.AreEqual(MainMenu, SceneBuilder.GetRebuildStartScene(new[] { (path, false) }));
        }

        [Test]
        public void CleanSavedScenes_KeepCurrentSetup()
        {
            Assert.IsNull(SceneBuilder.GetRebuildStartScene(new[] { (MainMenu, false), (Venue, false) }));
        }

        [Test]
        public void CleanUntitledAlongsideSavedScene_OpensFirstScene()
        {
            Assert.AreEqual(MainMenu, SceneBuilder.GetRebuildStartScene(new[] { (Venue, false), ("", false) }));
        }

        [TestCase("", "Untitled")]
        [TestCase(Venue, Venue)]
        public void DirtyScene_StopsRebuildAndIdentifiesScene(string path, string expectedName)
        {
            var error = Assert.Throws<InvalidOperationException>(() =>
                SceneBuilder.GetRebuildStartScene(new[] { (path, true) }));
            StringAssert.Contains(expectedName, error.Message);
            StringAssert.Contains("kaydedin", error.Message);
        }

        [Test]
        public void CleanUntitled_DoesNotHideOtherDirtyScene()
        {
            var error = Assert.Throws<InvalidOperationException>(() =>
                SceneBuilder.GetRebuildStartScene(new[] { ("", false), (Venue, true) }));
            StringAssert.Contains(Venue, error.Message);
        }
    }
}
