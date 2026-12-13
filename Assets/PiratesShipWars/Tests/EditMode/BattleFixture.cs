using NUnit.Framework;
using PSW.Domain;

namespace PSW.Tests.EditMode
{
    internal static class BattleFixture
    {
        internal static Direction[] Order => new[] { Direction.West, Direction.East, Direction.North, Direction.South };

        internal static CommandProcessor Start(BattleConfig config, Team initiative, bool allowDebug = false)
        {
            return new CommandProcessor(config, initiative,
                () => throw new System.InvalidOperationException("Unexpected hit roll."), allowDebug);
        }

        internal static BattleConfig Rules(int pairLimit = 60, int quietLimit = 15, Terrain[] tiles = null,
            Direction[] order = null)
        {
            return new BattleConfig(new Board(tiles ?? new Terrain[Board.Size]),
                new ShipStats(65, 20, 4, 1, 4), new ShipStats(90, 30, 6, 1, 3), new ShipStats(120, 40, 5, 2, 2),
                order ?? Order, 4, 2, 1, 1, 60, pairLimit, quietLimit, 20, 75,
                new RangeBand(95, 125), new RangeBand(80, 100), new RangeBand(60, 75));
        }

        internal static CommandResult Apply(this CommandProcessor processor, CommandKind kind, int target = -1,
            int value = 0)
        {
            CommandResult result = processor.TryExecute(BattleCommand.Create(processor.Snapshot, kind, target, value));
            Assert.That(result.Accepted, Is.True, result.Reason.ToString());
            return result;
        }
    }
}
