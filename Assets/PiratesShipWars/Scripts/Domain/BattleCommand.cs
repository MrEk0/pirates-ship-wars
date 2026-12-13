using System;

namespace PSW.Domain
{
    public readonly struct BattleCommand
    {
        public BattleCommand(int turn, int version, Team team, int actor, CommandKind kind, int target = -1,
            int value = 0)
        {
            Turn = turn;
            Version = version;
            Team = team;
            Actor = actor;
            Kind = kind;
            Target = target;
            Value = value;
        }

        public int Turn { get; }
        public int Version { get; }
        public Team Team { get; }
        public int Actor { get; }
        public CommandKind Kind { get; }
        public int Target { get; }
        public int Value { get; }

        public static BattleCommand Create(BattleSnapshot snapshot, CommandKind kind, int target = -1, int value = 0)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new BattleCommand(snapshot.Turn, snapshot.Version, snapshot.Team, snapshot.ActiveId,
                kind, target, value);
        }
    }
}
