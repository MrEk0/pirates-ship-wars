using System;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    internal sealed class BattleDialogs
    {
        private readonly GameObject _shade;
        private readonly GameObject _pause;
        private readonly GameObject _result;
        private readonly TMP_Text _pausedTeam;
        private readonly TMP_Text _winner;
        private readonly TMP_Text _summary;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private readonly GameObject _debug;
        private readonly TMP_InputField _seed;
        private readonly TMP_InputField _health;
        private readonly TMP_Text _ship;
        private readonly TMP_Text _hint;
        private readonly TMP_Text _mode;
        private BattleSnapshot _snapshot;
        private int _id;
#endif

        internal BattleDialogs(BattleUi ui, Transform parent, BattleBootstrap owner)
        {
            Image shade = ui.Box(parent, "Shade", 0, 0, 1760, 1000, new Color(0.01f, 0.06f, 0.12f, 0.84f), 0);
            shade.raycastTarget = true;
            _shade = shade.gameObject;

            Transform pause = ui.Box(shade.transform, "Pause panel", 530, 249, 700, 502, BattleUi.Panel, 24).transform;
            _pause = pause.gameObject;
            BattleUi.Label(pause, "Title", 24, 35, 652, 78, "Пауза", 56, BattleUi.White);
            _pausedTeam = BattleUi.Label(pause, "Team", 20, 118, 660, 54, "", 29, BattleUi.Muted);
            ui.Button(pause, "Resume", 50, 201, 600, 98, "Продолжить", owner.Resume, true, 34);
            ui.Button(pause, "Surrender", 50, 321, 600, 88, "Сдаться", owner.Surrender, size: 31);
            BattleUi.Label(pause, "Warning", 20, 421, 660, 52, "Сдача завершит матч поражением.", 24,
                BattleUi.Muted, bold: false);

            Transform result = ui.Box(shade.transform, "Result", 530, 249, 700, 502, BattleUi.Panel, 24).transform;
            _result = result.gameObject;
            BattleUi.Label(result, "Title", 24, 36, 652, 55, "МАТЧ ОКОНЧЕН", 25, BattleUi.Gold);
            _winner = BattleUi.Label(result, "Winner", 20, 94, 660, 90, "", 51, BattleUi.White);
            _summary = BattleUi.Label(result, "Summary", 20, 188, 660, 55, "", 27, BattleUi.Muted);
            ui.Button(result, "Rematch", 50, 270, 600, 90, "Реванш", owner.Rematch, true, 32);
            ui.Button(result, "Back to menu", 50, 378, 600, 82, "В меню", owner.ReturnToMenu, size: 30);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Transform debug = ui.Box(shade.transform, "Debug panel", 448, 130, 864, 740, BattleUi.Panel, 24).transform;
            _debug = debug.gameObject;
            BattleUi.Label(debug, "Title", 24, 25, 816, 74, "Отладка матча", 44, BattleUi.White);
            BattleUi.Label(debug, "Seed label", 40, 131, 167, 64, "Seed", 26, BattleUi.Muted);
            _seed = ui.Number(debug, "Seed input", 217, 131, 328, 10);
            ui.Button(debug, "New seed", 569, 131, 246, 64, "Начать заново", () =>
            {
                if (uint.TryParse(_seed.text, out uint seed))
                {
                    owner.StartMatch(seed);
                }
                else
                {
                    _hint.text = "Seed должен быть от 0 до 4294967295.";
                }
            }, true);

            Button ship = ui.Button(debug, "Next ship", 49, 239, 496, 68, "", () => NextShip());
            _ship = ship.GetComponentInChildren<TMP_Text>();
            BattleUi.Label(debug, "Switch tip", 559, 239, 266, 68, "Нажмите для смены", 23, BattleUi.Muted);
            BattleUi.Label(debug, "HP label", 40, 329, 167, 64, "HP", 26, BattleUi.Muted);
            _health = ui.Number(debug, "HP input", 217, 329, 328, 4);
            ui.Button(debug, "Apply HP", 569, 329, 246, 64, "Изменить HP", () =>
            {
                int max = _snapshot.Config.Stats(_snapshot.Ships[_id].Class).MaxHealth;
                if (int.TryParse(_health.text, out int hp) && hp >= 0 && hp <= max)
                {
                    owner.DebugCommand(CommandKind.SetHealth, _id, hp);
                }
                else
                {
                    _hint.text = $"Укажите HP от 0 до {max}.";
                }
            });
            Button mode = ui.Button(debug, "Shot mode", 49, 438, 766, 75, "", () =>
                owner.DebugCommand(CommandKind.SetShotOverride, -1, ((int)_snapshot.ShotOverride + 1) % 3));
            _mode = mode.GetComponentInChildren<TMP_Text>();
            _hint = BattleUi.Label(debug, "Hint", 32, 529, 800, 69, "", 25, BattleUi.Muted, bold: false);
            ui.Button(debug, "Close debug", 49, 620, 766, 78, "Вернуться к бою", owner.Resume, true, 30);
#endif
            Hide();
        }

        internal void Hide()
        {
            _shade.SetActive(false);
            _pause.SetActive(false);
            _result.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug.SetActive(false);
#endif
        }

        internal void Pause(BattleSnapshot state)
        {
            Hide();
            _pausedTeam.text = $"Ход {state.Turn}     {BattleHud.TeamName(state.Team)}";
            _pause.SetActive(true);
            _shade.SetActive(true);
        }

        internal void Result(BattleSnapshot state)
        {
            Hide();
            _winner.text = state.Result == MatchResult.Draw ? "Ничья"
                : state.Result == MatchResult.VictoryA ? "Победа синих" : "Победа красных";
            _summary.text = $"Ход {state.Turn}     Полных пар ходов {state.Pairs}";
            _result.SetActive(true);
            _shade.SetActive(true);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void DebugPanel(BattleSnapshot state, uint seed, int selected)
        {
            Hide();
            _snapshot = state;
            _id = (uint)selected < Board.ShipCount && state.Ships[selected].IsAlive ? selected : state.ActiveId;
            _seed.text = seed.ToString();
            _hint.text = "HP 0 потопит корабль. Новый seed начнёт матч заново.";
            _mode.text = "Атаки     /     " + ModeName(state.ShotOverride);
            DisplayShip();
            _debug.SetActive(true);
            _shade.SetActive(true);
        }

        internal static string ModeName(ShotOverride mode)
        {
            return mode == ShotOverride.Hit ? "Всегда попадание"
                : mode == ShotOverride.Miss ? "Всегда промах" : "По вероятности";
        }

        private void NextShip()
        {
            do
            {
                _id = (_id + 1) % Board.ShipCount;
            }
            while (!_snapshot.Ships[_id].IsAlive);

            DisplayShip();
        }

        private void DisplayShip()
        {
            ShipSnapshot ship = _snapshot.Ships[_id];
            _ship.text = BattleHud.TeamName(ship.Team) + "     /     " + BattleHud.ClassName(ship.Class);
            _health.text = ship.Health.ToString();
        }
#endif
    }
}
