using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    public class GeneratedPanelTests
    {
        [TestCase("MainMenuPanel", "LoadButton")]
        [TestCase("PauseSettingsPanel", "SaveGameButton")]
        [TestCase("SaveSlotsPanel", "CardsRoot")]
        [TestCase("CharacterCreationPanel", "TitleText")]
        public void GeneratedPanel_HasRequiredControlAndNoMissingScripts(string panel, string control)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/" + panel + ".prefab");
            Assert.IsNotNull(root, panel);
            Assert.IsNotNull(HouseEdge.UI.UiLookup.FindChild(root.transform, control), control);
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    panel + "/" + child.name);
            }
        }
    }
}
