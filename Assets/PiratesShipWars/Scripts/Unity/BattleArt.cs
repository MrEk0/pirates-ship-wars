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
        [SerializeField] private Sprite _rock;
        [SerializeField] private Sprite _smallRock;
        [SerializeField] private Sprite _palm;
        [SerializeField] private Sprite[] _shore;

        internal Sprite Ship(Team team)
        {
            return team == Team.A ? _blue : _red;
        }

        internal void DrawObstacle(Transform board, int cell, PSW.Domain.Terrain tile)
        {
            float x = cell % Board.Width * BattleOcean.Step;
            float y = (Board.Height - 1 - cell / Board.Width) * BattleOcean.Step;
            if (tile == PSW.Domain.Terrain.Island)
            {
                for (int i = 0; i < _shore.Length; i++)
                {
                    BattleUi.Picture(board, _shore[i], x + 5 + i % 2 * 47, y + 6 + i / 2 * 47, 48, 48);
                }

                BattleUi.Picture(board, _palm, x + 12, y + 8, 63, 63);
                BattleUi.Picture(board, _palm, x + 48, y + 46, 45, 45, -25);
            }
            else if (tile == PSW.Domain.Terrain.Rock)
            {
                BattleUi.Picture(board, _rock, x + 6, y + 6, 90, 90, cell % 2 == 0 ? 15 : -55);
                BattleUi.Picture(board, _smallRock, x + 43, y + 48, 64, 64, 30);
            }
        }
    }
}
