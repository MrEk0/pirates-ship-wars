using System;
using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    internal sealed class FleetQueue
    {
        private readonly Team _team;
        private readonly TMP_Text _title;
        private readonly TMP_Text _empty;
        private readonly Button[] _buttons = new Button[Board.FleetSize];
        private readonly TMP_Text[] _labels = new TMP_Text[Board.FleetSize];
        private readonly int[] _ids = new int[Board.FleetSize];

        internal FleetQueue(BattleUi ui, Transform parent, Team team, int x, Action<int> choose)
        {
            _team = team;
            Transform row = ui.Box(parent, "Queue " + team, x, 24, 524, 90, BattleUi.Panel).transform;
            _title = BattleUi.Label(row, "Fleet", 5, 8, 134, 74, "", 21,
                team == Team.A ? BattleUi.Blue : BattleUi.Red);
            _empty = BattleUi.Label(row, "Cycle", 148, 12, 360, 66, "Цикл завершён", 22, BattleUi.Muted);
            for (int i = 0; i < _buttons.Length; i++)
            {
                int slot = i;
                Button button = ui.Button(row, "Slot " + i, 144 + 124 * i, 12, 116, 66, "",
                    () => choose(_ids[slot]), size: 23);
                _buttons[i] = button;
                _labels[i] = button.GetComponentInChildren<TMP_Text>();
            }
        }

        internal void Display(BattleSnapshot state, BattleSelection selection)
        {
            int count = 0;
            foreach (ShipSnapshot ship in state.Ships)
            {
                if (ship.Team == _team && ship.IsAlive)
                {
                    count++;
                }
            }

            _title.text = BattleHud.TeamName(_team) + " " + count;
            FleetSnapshot fleet = state.Fleets[(int)_team];
            _empty.gameObject.SetActive(fleet.Remaining.Count == 0);
            for (int i = 0; i < _buttons.Length; i++)
            {
                Button button = _buttons[i];
                button.gameObject.SetActive(i < fleet.Remaining.Count);
                if (i >= fleet.Remaining.Count)
                {
                    continue;
                }

                int id = fleet.Remaining[i];
                _ids[i] = id;
                bool active = state.ActiveId == id;
                bool selected = selection?.Ship == id;
                bool available = _team == state.Team && i == 1 && TurnRules.CanSwap(state);
                _labels[i].text = BattleHud.ClassName(state.Ships[id].Class);
                _labels[i].color = active || selected ? BattleUi.Ink : available ? BattleUi.Mint : BattleUi.White;
                button.image.color = active ? BattleUi.Gold : selected ? BattleUi.Mint : BattleUi.Slate;
            }
        }
    }
}
