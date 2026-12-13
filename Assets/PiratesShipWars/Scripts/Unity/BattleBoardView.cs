using System;
using System.Collections.Generic;
using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    [System.Serializable]
    internal sealed class BattleBoardView
    {
        [SerializeField] private BattleOcean _ocean;
        [SerializeField] private RectTransform[] _pieces = new RectTransform[Board.ShipCount];
        [SerializeField] private Image[] _badges = new Image[Board.ShipCount];
        [SerializeField] private TMP_Text[] _health = new TMP_Text[Board.ShipCount];

        private readonly List<RectTransform> _terrain = new List<RectTransform>();

        internal void Bind(Action<int> select)
        {
            _ocean.Bind(select);
        }

        internal void LoadMap(BattleArt art, Board board)
        {
            foreach (RectTransform obstacle in _terrain)
            {
                obstacle.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(obstacle.gameObject);
            }

            _terrain.Clear();
            for (int cell = 0; cell < Board.Size; cell++)
            {
                if (board[cell] == PSW.Domain.Terrain.Water)
                {
                    continue;
                }

                RectTransform obstacle = UnityEngine.Object.Instantiate(art.Obstacle(board[cell]), _ocean.transform);
                obstacle.SetAsFirstSibling();
                obstacle.anchoredPosition = Position(cell);
                _terrain.Add(obstacle);
            }
        }

        private static Vector2 Position(int cell)
        {
            return BattleOcean.Step * new Vector2(cell % Board.Width + 0.5f, cell / Board.Width - Board.Height + 0.5f);
        }

        internal void Display(BattleSnapshot state, BattleSelection selection, bool inspectOnly, int inspected)
        {
            _ocean.Display(state, selection, inspectOnly, inspected);
            foreach (ShipSnapshot ship in state.Ships)
            {
                int id = ship.Id;
                RectTransform piece = _pieces[id];
                piece.gameObject.SetActive(ship.IsAlive);
                if (!ship.IsAlive)
                {
                    continue;
                }

                piece.anchoredPosition = Position(ship.Cell);
                _badges[id].color = ship.IsArmored ? BattleUi.Mint
                    : ship.Team == Team.A ? BattleUi.Rgb(0x10385F) : BattleUi.Rgb(0x742D37);
                _health[id].color = ship.IsArmored ? BattleUi.Ink : BattleUi.White;
                _health[id].text = (ship.IsArmored ? "+" : "") + BattleHud.ClassName(ship.Class)[0] + " " + ship.Health;
            }
        }
    }
}
