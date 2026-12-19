using System;
using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    [CreateAssetMenu(menuName = "Pirates Ship Wars/Ship", fileName = "NewShip")]
    public sealed class ShipDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName;
        [SerializeField] private ShipView _prefab;
        [SerializeField, Min(1)] private int _health = 65;
        [SerializeField, Min(1)] private int _damage = 20;
        [SerializeField, Range(1, 6)] private int _range = 4;
        [SerializeField, Min(1)] private int _moveCost = 1;
        [SerializeField, Min(1)] private int _maxRoute = 4;

        public ShipView Prefab => _prefab;

        public ShipStats Copy()
        {
            if (string.IsNullOrWhiteSpace(_displayName) || _prefab == null)
            {
                throw new InvalidOperationException($"Ship '{name}' requires a display name and a ShipView prefab.");
            }

            return new ShipStats(name, _displayName.Trim(), _health, _damage, _range, _moveCost, _maxRoute);
        }
    }
}
