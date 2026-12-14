using System;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    [System.Serializable]
    internal sealed class BattleDialogs
    {
        [SerializeField] private GameObject _shade;
        [SerializeField] private GameObject _pause;
        [SerializeField] private GameObject _result;
        [SerializeField] private TMP_Text _pausedTeam;
        [SerializeField] private TMP_Text _winner;
        [SerializeField] private TMP_Text _summary;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField] private GameObject _debug;
        [SerializeField] private TMP_InputField _seed;
        [SerializeField] private TMP_InputField _health;
        [SerializeField] private TMP_Text _ship;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private TMP_Text _mode;
        [SerializeField] private Button _speed;
        [SerializeField] private TMP_Text _speedLabel;
        private BattleSnapshot _snapshot;
        private int _id;
#endif

        [SerializeField] private Button _resume;
        [SerializeField] private Button _surrender;
        [SerializeField] private Button _rematch;
        [SerializeField] private Button _menu;
        [SerializeField] private Button _start;
        [SerializeField] private Button _manual;
        [SerializeField] private Button _choose;
        [SerializeField] private Button _apply;
        [SerializeField] private Button _changeMode;
        [SerializeField] private Button _close;

        internal void Bind(BattleBootstrap owner)
        {
            _resume.onClick.AddListener(owner.Resume);
            _surrender.onClick.AddListener(owner.Surrender);
            _rematch.onClick.AddListener(owner.Rematch);
            _menu.onClick.AddListener(owner.ReturnToMenu);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _start.onClick.AddListener(() => StartSeed(owner, false));
            _manual.onClick.AddListener(() => StartSeed(owner, true));
            _choose.onClick.AddListener(NextShip);
            _apply.onClick.AddListener(() =>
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
            _changeMode.onClick.AddListener(() =>
                owner.DebugCommand(CommandKind.SetShotOverride, -1, ((int)_snapshot.ShotOverride + 1) % 3));
            _speed.onClick.AddListener(() =>
            {
                owner.ToggleSpeed();
                SpeedLabel(owner.FastForward);
            });
            _close.onClick.AddListener(owner.Resume);
#endif
            Hide();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void StartSeed(BattleBootstrap owner, bool manual)
        {
            if (uint.TryParse(_seed.text, out uint seed))
            {
                owner.StartMatch(seed, manual);
            }
            else
            {
                _hint.text = "Seed должен быть от 0 до 4294967295.";
            }
        }
#endif

        internal void Hide()
        {
            _shade.SetActive(false);
            _pause.SetActive(false);
            _result.SetActive(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debug.SetActive(false);
#endif
        }

        internal void Pause(BattleSnapshot state, bool finished)
        {
            Hide();
            _surrender.interactable = !finished;
            _pausedTeam.text = $"Ход {state.Turn}     {BattleHud.TeamName(state.Team)}";
            _pause.SetActive(true);
            _shade.SetActive(true);
        }

        internal void Result(BattleSnapshot state, bool againstBot)
        {
            Hide();
            _winner.text = state.Result == MatchResult.Draw ? "Ничья"
                : state.Result == MatchResult.VictoryA ? "Победа синих" : "Победа красных";
            if (againstBot && state.Result != MatchResult.Draw)
            {
                _winner.text = state.Result == MatchResult.VictoryA ? "Победа" : "Поражение";
            }

            _summary.text = $"Ход {state.Turn}     Полных пар ходов {state.Pairs}";
            _result.SetActive(true);
            _shade.SetActive(true);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void SpeedLabel(bool fast)
        {
            _speedLabel.text = fast ? "Скорость x6" : "Скорость x1";
        }

        internal void DebugPanel(BattleSnapshot state, uint seed, int selected, bool fast)
        {
            SpeedLabel(fast);
            Hide();
            _snapshot = state;
            _id = (uint)selected < Board.ShipCount && state.Ships[selected].IsAlive ? selected : state.ActiveId;
            _seed.text = seed.ToString();
            _hint.text = "HP 0 потопит корабль. Для новой партии выберите режим.";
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
