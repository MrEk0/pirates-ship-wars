using System;
using System.Collections.Generic;
using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    [Serializable]
    internal sealed class BattleBoardView
    {
        [SerializeField] private BattleOcean _ocean;
        private readonly List<RectTransform> _terrain = new List<RectTransform>();

        internal BattleOcean Ocean => _ocean;

        internal void LoadMap(BattleArt art, Board board)
        {
            _ocean.ResetMap();
            foreach (RectTransform obstacle in _terrain)
            {
                obstacle.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(obstacle.gameObject);
            }

            _terrain.Clear();
            foreach (int cell in board.Obstacles)
            {
                RectTransform obstacle = UnityEngine.Object.Instantiate(art.Obstacle(board[cell]), _ocean.transform);
                obstacle.SetAsFirstSibling();
                obstacle.anchorMin = obstacle.anchorMax = Vector2.one * 0.5f;
                obstacle.anchoredPosition = BattleOcean.Center(cell);
                _terrain.Add(obstacle);
            }
        }
    }
}
