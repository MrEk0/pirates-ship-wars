using NUnit.Framework;
using PSW.Domain;
using PSW.Unity;
using UnityEditor;
using UnityEngine;
using Terrain = PSW.Domain.Terrain;

namespace PSW.Tests.EditMode
{
    public sealed class BattleConfigTests
    {
        private const string AssetPath = "Assets/PiratesShipWars/Configs/Rules/BattleRules.asset";

        [Test]
        public void BattleRules_WhenEditedAfterLaunch_AffectOnlySubsequentMatches()
        {
            BattleRulesAsset source = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(AssetPath);
            Assert.That(source, Is.Not.Null);
            BattleRulesAsset asset = Object.Instantiate(source);
            try
            {
                Board board = new Board(new Terrain[Board.Size]);
                BattleConfig first = asset.CreateConfig(board, BattleFixture.Order);
                SerializedObject inspector = new SerializedObject(asset);
                inspector.FindProperty("_turnSeconds").intValue = 15;
                inspector.FindProperty("_sloop._health").intValue = 20;
                inspector.FindProperty("_close._accuracy").intValue = 80;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                BattleConfig second = asset.CreateConfig(board, BattleFixture.Order);
                Assert.That(first.TurnSeconds, Is.EqualTo(60));
                Assert.That(first.Stats(ShipClass.Sloop).MaxHealth, Is.EqualTo(65));
                Assert.That(first.Band(1).Accuracy, Is.EqualTo(95));
                Assert.That(second.TurnSeconds, Is.EqualTo(15));
                Assert.That(second.Stats(ShipClass.Sloop).MaxHealth, Is.EqualTo(20));
                Assert.That(second.Band(1).Accuracy, Is.EqualTo(80));
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }

        [TestCase(1, false, false, 95, 38)]
        [TestCase(2, false, true, 95, 28)]
        [TestCase(2, true, true, 75, 28)]
        [TestCase(3, true, false, 60, 30)]
        [TestCase(4, false, true, 80, 23)]
        [TestCase(5, false, false, 60, 23)]
        [TestCase(6, true, true, 40, 17)]
        public void Frigate_UsesRangeAndCover_RoundingOnlyOnce(int distance, bool cover, bool armor,
            int chance, int damage)
        {
            AttackValues values = new AttackValues(BattleFixture.Rules(), ShipClass.Frigate, distance, cover, armor);
            Assert.That(values.Chance, Is.EqualTo(chance));
            Assert.That(values.Damage, Is.EqualTo(damage));
        }

        [Test]
        public void Attacker_CannotUseRangeOfAnotherClass()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new AttackValues(BattleFixture.Rules(), ShipClass.Sloop, 5, false, false));
        }
    }
}
