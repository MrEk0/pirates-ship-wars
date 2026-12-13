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
        private sealed class ShipDefinition
        {
            [SerializeField] private int _health;
            [SerializeField] private int _damage;
            [SerializeField] private int _range;
            [SerializeField] private int _moveCost;
            [SerializeField] private int _maxRoute;

            public ShipDefinition(int health, int damage, int range, int cost, int maxRoute)
            {
                _health = health;
                _damage = damage;
                _range = range;
                _moveCost = cost;
                _maxRoute = maxRoute;
            }

            public ShipStats Copy()
            {
                return new ShipStats(_health, _damage, _range, _moveCost, _maxRoute);
            }
        }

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

        [Header("Ships")]
        [SerializeField] private ShipDefinition _sloop = new ShipDefinition(65, 20, 4, 1, 4);
        [SerializeField] private ShipDefinition _frigate = new ShipDefinition(90, 30, 6, 1, 3);
        [SerializeField] private ShipDefinition _galleon = new ShipDefinition(120, 40, 5, 2, 2);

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
            return new BattleConfig(board, _sloop.Copy(), _frigate.Copy(), _galleon.Copy(),
                neighborOrder, _actionPoints, _attackCost, _swapCost, _defendCost, _turnSeconds,
                _pairLimit, _quietLimit, _coverPenalty, _armorPercent, _close.Copy(), _medium.Copy(), _far.Copy());
        }
    }
}
