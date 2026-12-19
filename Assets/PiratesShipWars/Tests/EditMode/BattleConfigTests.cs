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
            ShipDefinition custom = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ShipDefinition>(
                "Assets/PiratesShipWars/Configs/Ships/Sloop.asset"));
            try
            {
                Board board = new Board(new Terrain[Board.Size]);
                using var inspector = new SerializedObject(asset);
                inspector.FindProperty("_activeShips").GetArrayElementAtIndex(0).objectReferenceValue = custom;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                BattleConfig first = asset.CreateConfig(board, BattleFixture.Order);
                using var ship = new SerializedObject(custom);
                ship.FindProperty("_health").intValue = 20;
                ship.ApplyModifiedPropertiesWithoutUndo();
                inspector.FindProperty("_turnSeconds").intValue = 15;
                inspector.FindProperty("_close._accuracy").intValue = 80;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                BattleConfig second = asset.CreateConfig(board, BattleFixture.Order);
                Assert.That(first.TurnSeconds, Is.EqualTo(60));
                Assert.That(first.Stats(0).MaxHealth, Is.EqualTo(65));
                Assert.That(first.Band(1).Accuracy, Is.EqualTo(95));
                Assert.That(second.TurnSeconds, Is.EqualTo(15));
                Assert.That(second.Stats(0).MaxHealth, Is.EqualTo(20));
                Assert.That(second.Band(1).Accuracy, Is.EqualTo(80));
            }
            finally
            {
                Object.DestroyImmediate(custom);
                Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void NewShip_ReplacesTwoSlotsOnBothSidesWithoutChangingTheScene()
        {
            var rules = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(AssetPath));
            var ship = Object.Instantiate(AssetDatabase.LoadAssetAtPath<ShipDefinition>(
                "Assets/PiratesShipWars/Configs/Ships/Galleon.asset"));
            var parent = new GameObject("Test Fleet", typeof(RectTransform));
            try
            {
                ship.name = "Brig";
                using var custom = new SerializedObject(ship);
                custom.FindProperty("_displayName").stringValue = "Бриг";
                custom.FindProperty("_health").intValue = 82;
                custom.FindProperty("_damage").intValue = 32;
                custom.FindProperty("_range").intValue = 4;
                custom.ApplyModifiedPropertiesWithoutUndo();
                using var inspector = new SerializedObject(rules);
                var active = inspector.FindProperty("_activeShips");
                active.GetArrayElementAtIndex(0).objectReferenceValue = ship;
                active.GetArrayElementAtIndex(1).objectReferenceValue = ship;
                inspector.ApplyModifiedPropertiesWithoutUndo();

                BattleConfig template = rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder, out var prefabs);
                BattleConfig config = MapGenerator.Generate(16, template).Config;
                var game = new CommandProcessor(config, 16u, allowDebug: true, initiative: Team.A);
                var views = ShipFactory.Spawn(parent.transform, prefabs, game.Snapshot);
                Assert.That(views, Has.Length.EqualTo(Board.ShipCount));
                foreach (int id in new[] { 0, 1, 3, 4 })
                {
                    ShipSnapshot vessel = game.Snapshot.Ships[id];
                    Assert.That(vessel.Stats.TypeId, Is.EqualTo("Brig"));
                    Assert.That(vessel.Stats.DisplayName, Is.EqualTo("Бриг"));
                    Assert.That(vessel.Health, Is.EqualTo(82));
                    Assert.That(prefabs[Board.FleetSlot(id)], Is.SameAs(ship.Prefab));
                    Assert.That(views[id].Position, Is.EqualTo(BattleOcean.Center(Board.StartCell(id))));
                }

                Assert.That(views[0], Is.Not.SameAs(views[3]));
                Assert.That(game.Snapshot.Moves.Cost(Board.Cell(0, 1)), Is.EqualTo(2));
                Assert.That(new AttackValues(config, game.Snapshot.Active.Stats, 4, false, false).Damage, Is.EqualTo(32));
                Assert.That(game.Snapshot.Ships[2].Stats.TypeId, Is.EqualTo("Galleon"));
                game.Apply(CommandKind.SetHealth, 0, 1);
                Assert.That(game.Snapshot.Ships[3].Health, Is.EqualTo(82));
                var swap = BattleCommand.Create(game.Snapshot, CommandKind.Swap, 1);
                Assert.That(CommandProcessor.Forecast(game.Snapshot, swap).Active.Stats.TypeId, Is.EqualTo("Brig"));
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(ship);
                Object.DestroyImmediate(rules);
            }
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void IncompleteOrOversizedFleet_FailsBeforeSpawning(int size)
        {
            var rules = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(AssetPath));
            try
            {
                using var inspector = new SerializedObject(rules);
                var active = inspector.FindProperty("_activeShips");
                active.arraySize = size;
                active.GetArrayElementAtIndex(1).objectReferenceValue = null;
                inspector.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<System.InvalidOperationException>(() =>
                    rules.CreateConfig(BattleMap.Create(), BattleFixture.Order));
            }
            finally
            {
                Object.DestroyImmediate(rules);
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
            BattleConfig rules = BattleFixture.Rules();
            AttackValues values = new AttackValues(rules, rules.Stats(1), distance, cover, armor);
            Assert.That(values.Chance, Is.EqualTo(chance));
            Assert.That(values.Damage, Is.EqualTo(damage));
        }

        [Test]
        public void Attacker_CannotUseRangeOfAnotherClass()
        {
            BattleConfig rules = BattleFixture.Rules();
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                new AttackValues(rules, rules.Stats(0), 5, false, false));
        }
    }
}
