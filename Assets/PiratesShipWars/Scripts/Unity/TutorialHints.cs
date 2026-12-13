using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    internal static class TutorialHints
    {
        private const string Key = "PSW.Tutorial.Completed";
        private const int Move = 1;
        private const int Attack = 2;
        private const int Defend = 4;
        private const int Pass = 8;

        internal static void Record(BattleEventKind action)
        {
            int flag;
            switch (action)
            {
                case BattleEventKind.ShipMoved:
                    flag = Move;
                    break;
                case BattleEventKind.AttackResolved:
                    flag = Attack;
                    break;
                case BattleEventKind.ArmorChanged:
                    flag = Defend;
                    break;
                case BattleEventKind.TurnEnded:
                    flag = Pass;
                    break;
                default:
                    return;
            }

            int completed = PlayerPrefs.GetInt(Key);
            if ((completed & flag) == 0)
            {
                PlayerPrefs.SetInt(Key, completed | flag);
            }
        }

        internal static string Next(BattleSnapshot state)
        {
            int completed = PlayerPrefs.GetInt(Key);
            if ((completed & Attack) == 0)
            {
                for (int id = Board.FleetSize; id < Board.ShipCount; id++)
                {
                    if (CombatRules.Preview(state, id).CanAttack)
                    {
                        return "Нажмите на красный\nкорабль и подтвердите\nатаку.";
                    }
                }
            }

            if ((completed & Move) == 0 && state.Moves.Count > 0)
            {
                return "Для движения нажмите\nголубую клетку дважды\nили подтвердите маршрут.";
            }

            if ((completed & Defend) == 0 && TurnRules.CanDefend(state))
            {
                return "Укрепление снижает урон\nпервого попадания\nи завершает ход.";
            }

            return (completed & Pass) == 0 ? "Завершите ход, чтобы\nпередать очередь боту.\nОстаток ОД сгорит." : null;
        }
    }
}
