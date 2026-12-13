using System;
using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    [System.Serializable]
    internal sealed class FleetQueue
    {
        [SerializeField] private Team _team;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _empty;
        [SerializeField] private Button[] _buttons = new Button[Board.FleetSize];
        [SerializeField] private TMP_Text[] _labels = new TMP_Text[Board.FleetSize];
        private readonly int[] _ids = new int[Board.FleetSize];

        internal void Bind(Action<int> choose)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                int slot = i;
                _buttons[i].onClick.AddListener(() => choose(_ids[slot]));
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
