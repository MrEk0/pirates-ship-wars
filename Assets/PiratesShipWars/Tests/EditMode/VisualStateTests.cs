using NUnit.Framework;
using PSW.Unity;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace PSW.Tests.EditMode
{
    public sealed class VisualStateTests
    {
        private const string Root = "Assets/PiratesShipWars/";

        [TestCase(100, 100, 0)]
        [TestCase(76, 100, 0)]
        [TestCase(75, 100, 1)]
        [TestCase(31, 100, 1)]
        [TestCase(30, 100, 2)]
        [TestCase(1, 100, 2)]
        [TestCase(0, 100, 3)]
        [TestCase(49, 65, 0)]
        [TestCase(48, 65, 1)]
        [TestCase(20, 65, 1)]
        [TestCase(19, 65, 2)]
        public void DamageThresholds_UseExactRatio(int hp, int maximum, int stage)
        {
            Assert.That(ShipView.DamageLevel(hp, maximum), Is.EqualTo(stage));
        }

        [TestCase("Coast")]
        [TestCase("Fleet")]
        public void Atlas_PreservesSpriteOrientation(string name)
        {
            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(Root + "Art/Atlases/" + name + ".spriteatlasv2");
            Assert.That(importer.includeInBuild, Is.True);
            Assert.That(importer.packingSettings.enableRotation, Is.False);
            Assert.That(importer.packingSettings.enableTightPacking, Is.False);
            Assert.That(importer.textureSettings.generateMipMaps, Is.False);
        }

        [Test]
        public void Board_UsesShipAndEffectsPrefabsWithWaterMaterial()
        {
            string path = Root + "Prefabs/UI/BattleBoard.prefab";
            string[] dependencies = AssetDatabase.GetDependencies(path);
            Assert.That(dependencies, Does.Contain(Root + "Prefabs/Ships/Ship.prefab"));
            Assert.That(dependencies, Does.Contain(Root + "Prefabs/VFX/SeaEffects.prefab"));
            Assert.That(dependencies, Does.Contain(Root + "Art/Materials/Sea.mat"));
            GameObject board = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(board.GetComponentsInChildren<ShipView>(true), Has.Length.EqualTo(6));
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "Art/Shaders/Sea.shader");
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }
    }
}
