using NUnit.Framework;
using PSW.Application;
using PSW.Domain;
using PSW.Unity;
using UnityEditor;

namespace PSW.Tests.EditMode
{
    public sealed class MatchTests
    {
        private sealed class Clock : IMatchClock
        {
            public double Seconds => 0;
        }

        [Test]
        public void FullMatch_OnOpenWater_EndsWithEliminationThroughOrdinaryCommands()
        {
            BattleRulesAsset asset = AssetDatabase.LoadAssetAtPath<BattleRulesAsset>(
                "Assets/PiratesShipWars/Configs/Rules/BattleRules.asset");
            Board board = new Board(new Terrain[Board.Size]);
            BattleConfig config = asset.CreateConfig(board, BattleFixture.Order);
            int rolls = 0;
            CommandProcessor processor = new CommandProcessor(config, Team.A, () =>
            {
                rolls++;
                return 0.1;
            });

            using (BattleSession match = new BattleSession(processor, new Clock()))
            {
                // Use only normal controls, including automatic turn changes when AP run out.
                PlayTurn(match, 0, Board.Cell(5, 1));
                PlayTurn(match, 3, Board.Cell(6, 5));
                PlayTurn(match, 1, Board.Cell(3, 3), 3);
                PlayTurn(match, 4, Board.Cell(7, 3));
                PlayTurn(match, 2, Board.Cell(2, 5), 3);
                PlayTurn(match, 5, Board.Cell(8, 1));

                PlayTurn(match, 0, Board.Cell(7, 1), 5);
                PlayTurn(match, 3);
                PlayTurn(match, 1, Board.Cell(5, 3), 4);
                PlayTurn(match, 4);
                PlayTurn(match, 2, target: 3);
                PlayTurn(match, 5);
                Assert.That(match.Snapshot.Ships[3].IsAlive, Is.False);

                PlayTurn(match, 0, target: 5);
                PlayTurn(match, 4);
                PlayTurn(match, 1, target: 4);
                PlayTurn(match, 5);
                PlayTurn(match, 2);
                PlayTurn(match, 4);

                PlayTurn(match, 0, target: 5);
                PlayTurn(match, 5);
                PlayTurn(match, 1, target: 4);
                PlayTurn(match, 5);
                Assert.That(match.Snapshot.Ships[4].IsAlive, Is.False);
                PlayTurn(match, 2);
                PlayTurn(match, 5);
                PlayTurn(match, 0, target: 5);
                PlayTurn(match, 5);
                PlayTurn(match, 1, target: 5);

                Assert.That(match.Snapshot.Result, Is.EqualTo(MatchResult.VictoryA));
                Assert.That(match.Snapshot.Turn, Is.EqualTo(27));
                Assert.That(match.Snapshot.QuietPairs, Is.Zero);
                Assert.That(match.RemainingSeconds, Is.Zero);
                Assert.That(match.CanAct, Is.False);
                Assert.That(rolls, Is.EqualTo(11));
            }
        }

        private static void PlayTurn(BattleSession match, int actor, int destination = -1, int target = -1)
        {
            int turn = match.Snapshot.Turn;
            Assert.That(match.Snapshot.ActiveId, Is.EqualTo(actor), "Turn " + turn);
            if (destination >= 0)
            {
                match.SelectCell(destination);
                Assert.That(match.Confirm().Accepted, Is.True, "Move on turn " + turn);
            }

            if (target >= 0)
            {
                match.SelectCell(match.Snapshot.Ships[target].Cell);
                Assert.That(match.Selection.Attack.Value.CanAttack, Is.True, "Attack on turn " + turn);
                Assert.That(match.Confirm().Accepted, Is.True);
            }

            if (match.Snapshot.Turn == turn && !match.Snapshot.Finished)
            {
                BattleCommand pass = BattleCommand.Create(match.Snapshot, CommandKind.EndTurn);
                Assert.That(match.Submit(pass).Accepted, Is.True);
            }
        }
    }
}
