using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PSW.Tests.EditMode
{
    public sealed class PrefabLayoutTests
    {
        private const string Root = "Assets/PiratesShipWars/";

        [TestCase("MainMenu", "MainMenu")]
        [TestCase("MainMenu", "Loading")]
        [TestCase("Battle", "BattleHUD")]
        [TestCase("Battle", "BattleBoard")]
        [TestCase("Battle", "FleetQueue")]
        [TestCase("Battle", "Orders")]
        [TestCase("Battle", "PauseDialog")]
        [TestCase("Battle", "ResultDialog")]
        [TestCase("Battle", "DebugDialog")]
        public void Scene_RetainsEditablePrefabLinks(string scene, string prefab)
        {
            string asset = Root + "Prefabs/UI/" + prefab + ".prefab";
            string[] dependencies = AssetDatabase.GetDependencies(Root + "Scenes/" + scene + ".unity");
            Assert.That(dependencies, Does.Contain(asset));
            GameObject layout = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            Assert.That(layout, Is.Not.Null);
            foreach (Transform child in layout.GetComponentsInChildren<Transform>(true))
            {
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    Is.Zero, child.name);
            }
        }
    }
}
