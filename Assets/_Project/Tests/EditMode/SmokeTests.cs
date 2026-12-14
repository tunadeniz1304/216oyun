using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

namespace HouseEdge.Tests
{
    public class SmokeTests
    {
        private static readonly string[] ExpectedScenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Street.unity",
            "Assets/_Project/Scenes/CityMap.unity",
            "Assets/_Project/Scenes/Venue.unity",
            "Assets/_Project/Scenes/CareerSummary.unity"
        };

        [Test]
        public void UrpAssetIsAssignedAsDefaultRenderPipeline()
        {
            Assert.IsNotNull(
                GraphicsSettings.defaultRenderPipeline,
                "Varsayılan render pipeline (GraphicsSettings) atanmamış.");
            Assert.AreEqual(
                "UniversalRenderPipelineAsset",
                GraphicsSettings.defaultRenderPipeline.GetType().Name,
                "Varsayılan render pipeline bir URP asset'i olmalı.");
        }

        [Test]
        public void AllScenesAreInBuildSettingsInOrder()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(ExpectedScenes.Length, scenes.Length, "Build Settings sahne sayısı yanlış.");

            for (int i = 0; i < ExpectedScenes.Length; i++)
            {
                Assert.IsTrue(scenes[i].enabled, "Sahne etkin değil: " + ExpectedScenes[i]);
                Assert.AreEqual(ExpectedScenes[i], scenes[i].path, $"Sahne sırası yanlış (index {i}).");
            }
        }
    }
}
