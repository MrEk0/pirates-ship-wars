using System;
using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    [Serializable]
    internal sealed class BattleArt
    {
        [SerializeField] private Sprite _blue;
        [SerializeField] private Sprite _red;
        internal Sprite Ship(Team team)
        {
            return team == Team.A ? _blue : _red;
        }

        [SerializeField] private RectTransform _rockPrefab;
        [SerializeField] private RectTransform _islandPrefab;

        internal RectTransform Obstacle(PSW.Domain.Terrain tile)
        {
            return tile == PSW.Domain.Terrain.Island ? _islandPrefab : _rockPrefab;
        }
    }
}
