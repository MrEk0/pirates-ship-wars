using System;
using System.Collections.Generic;
using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    [CreateAssetMenu(menuName = "Pirates Ship Wars/Battle Rules", fileName = "BattleRules")]
    public sealed class BattleRulesAsset : ScriptableObject
    {
        [Serializable]
        private sealed class BandDefinition
        {
            [SerializeField] private int _accuracy;
            [SerializeField] private int _damagePercent;

            public BandDefinition(int accuracy, int damagePercent)
            {
                _accuracy = accuracy;
                _damagePercent = damagePercent;
            }

            public RangeBand Copy()
            {
                return new RangeBand(_accuracy, _damagePercent);
            }
        }

        [Header("Флот обеих сторон")]
        [Tooltip("Три корабля в порядке начальной очереди. Один тип можно выбрать несколько раз.")]
        [SerializeField] private ShipDefinition[] _activeShips = new ShipDefinition[Board.FleetSize];

        [Header("Turn")]
        [SerializeField] private int _actionPoints = 4;
        [SerializeField] private int _attackCost = 2;
        [SerializeField] private int _swapCost = 1;
        [SerializeField] private int _defendCost = 1;
        [SerializeField] private int _turnSeconds = 60;
        [SerializeField] private int _pairLimit = 60;
        [SerializeField] private int _quietLimit = 15;

        [Header("Combat")]
        [SerializeField] private int _coverPenalty = 20;
        [SerializeField] private int _armorPercent = 75;
        [SerializeField] private BandDefinition _close = new BandDefinition(95, 125);
        [SerializeField] private BandDefinition _medium = new BandDefinition(80, 100);
        [SerializeField] private BandDefinition _far = new BandDefinition(60, 75);

        public BattleConfig CreateConfig(Board board, IReadOnlyList<Direction> neighborOrder)
        {
            return CreateConfig(board, neighborOrder, out _);
        }

        internal BattleConfig CreateConfig(Board board, IReadOnlyList<Direction> neighborOrder,
            out ShipView[] prefabs)
        {
            if (_activeShips == null || _activeShips.Length != Board.FleetSize)
            {
                throw new InvalidOperationException($"Active Ships must contain {Board.FleetSize} ships.");
            }

            var stats = new ShipStats[Board.FleetSize];
            prefabs = new ShipView[Board.FleetSize];
            for (int slot = 0; slot < _activeShips.Length; slot++)
            {
                ShipDefinition ship = _activeShips[slot];
                if (ship == null)
                {
                    throw new InvalidOperationException($"Active Ships slot {slot + 1} is empty.");
                }

                stats[slot] = ship.Copy();
                prefabs[slot] = ship.Prefab;
            }

            return new BattleConfig(board, stats,
                neighborOrder, _actionPoints, _attackCost, _swapCost, _defendCost, _turnSeconds,
                _pairLimit, _quietLimit, _coverPenalty, _armorPercent, _close.Copy(), _medium.Copy(), _far.Copy());
        }
    }
}
