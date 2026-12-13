using System;
using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    internal sealed class BattleBoardView
    {
        private readonly BattleOcean _ocean;
        private readonly RectTransform[] _pieces = new RectTransform[Board.ShipCount];
        private readonly Image[] _badges = new Image[Board.ShipCount];
        private readonly TMP_Text[] _health = new TMP_Text[Board.ShipCount];

        internal BattleBoardView(BattleUi ui, Transform parent, BattleArt art, Board board, Action<int> select)
        {
            const int size = BattleOcean.Step;
            ui.Box(parent, "Chart edge", 29, 133, Board.Width * size + 6, Board.Height * size + 6,
                BattleUi.Slate, 0);
            RectTransform sea = BattleUi.Node(parent, "Sea", 32, 136, Board.Width * size, Board.Height * size);
            _ocean = sea.gameObject.AddComponent<BattleOcean>();
            _ocean.Bind(select);

            for (int cell = 0; cell < Board.Size; cell++)
            {
                art.DrawObstacle(sea, cell, board[cell]);
            }

            for (int id = 0; id < Board.ShipCount; id++)
            {
                Team team = (Team)(id / Board.FleetSize);
                RectTransform piece = BattleUi.Node(sea, "Ship " + id, 0, 0, size, size);
                _pieces[id] = piece;
                int length = 72 + id % Board.FleetSize * 10;
                ui.Box(piece, "Shadow", (size - length) / 2f, 47, length, 38, new Color(0, 0.1f, 0.15f, 0.31f), 18);
                BattleUi.Picture(piece, art.Ship(team), 23, 60 - length / 2f, 60, length, team == Team.A ? -90 : 90);
                _badges[id] = ui.Box(piece, "Hull", 13, 1, 80, 29, BattleUi.Ink, 10);
                _health[id] = BattleUi.Label(piece, "HP", 13, 1, 80, 29, "", 21, BattleUi.White);
            }
        }

        internal void Display(BattleSnapshot state, BattleSelection selection)
        {
            _ocean.Display(state, selection);
            foreach (ShipSnapshot ship in state.Ships)
            {
                int id = ship.Id;
                RectTransform piece = _pieces[id];
                piece.gameObject.SetActive(ship.IsAlive);
                if (!ship.IsAlive)
                {
                    continue;
                }

                const int size = BattleOcean.Step;
                BattleUi.Place(piece, ship.Cell % Board.Width * size,
                    (Board.Height - 1 - ship.Cell / Board.Width) * size, size, size);
                _badges[id].color = ship.IsArmored ? BattleUi.Mint
                    : ship.Team == Team.A ? BattleUi.Rgb(0x10385F) : BattleUi.Rgb(0x742D37);
                _health[id].color = ship.IsArmored ? BattleUi.Ink : BattleUi.White;
                _health[id].text = (ship.IsArmored ? "+" : "") + BattleHud.ClassName(ship.Class)[0] + " " + ship.Health;
            }
        }
    }
}
