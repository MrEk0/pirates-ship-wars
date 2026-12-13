using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    internal sealed class BattleHud
    {
        private readonly BattleArt _art;
        private readonly BattleBoardView _board;
        private readonly FleetQueue _blue;
        private readonly FleetQueue _red;
        private readonly TMP_Text _turn;
        private readonly TMP_Text _clock;
        private readonly TMP_Text _team;
        private readonly TMP_Text _name;
        private readonly TMP_Text _health;
        private readonly TMP_Text _stats;
        private readonly TMP_Text _points;
        private readonly BattleUi _ui;
        private Image[] _pips;
        private readonly Image _portrait;
        private readonly TMP_Text _heading;
        private readonly TMP_Text _preview;
        private readonly Button _action;
        private readonly TMP_Text _caption;
        private readonly TMP_Text _message;
        private readonly TMP_Text _seed;
        private int _seconds = -1;

        internal BattleHud(BattleUi ui, Transform parent, BattleArt art, BattleBootstrap owner, BattleSnapshot state)
        {
            _ui = ui;
            _art = art;
            _board = new BattleBoardView(ui, parent, art, state.Config.Board, owner.SelectCell);
            _blue = new FleetQueue(ui, parent, Team.A, 32, owner.SelectQueue);
            _red = new FleetQueue(ui, parent, Team.B, 780, owner.SelectQueue);
            _turn = BattleUi.Label(parent, "Turn", 557, 19, 222, 38, "", 23, BattleUi.Muted);
            _clock = BattleUi.Label(parent, "Clock", 557, 49, 222, 64, "", 49, BattleUi.White);
            ui.Button(parent, "Pause", 1328, 24, 192, 90, "Пауза", owner.Pause);

            Transform side = ui.Box(parent, "Orders", 1328, 136, 400, 742, BattleUi.Panel, 18).transform;
            _team = BattleUi.Label(side, "Active team", 24, 18, 352, 40, "", 24, BattleUi.Blue,
                TextAlignmentOptions.Left);
            _name = BattleUi.Label(side, "Class", 24, 61, 235, 60, "", 46, BattleUi.White, TextAlignmentOptions.Left);
            _health = BattleUi.Label(side, "Health", 24, 124, 252, 37, "", 25, BattleUi.Mint,
                TextAlignmentOptions.Left);
            _portrait = BattleUi.Picture(side, art.Ship(Team.A), 285, 34, 79, 129, -25);
            _stats = BattleUi.Label(side, "Stats", 24, 172, 352, 39, "", 23, BattleUi.Muted,
                TextAlignmentOptions.Left, false);
            _points = BattleUi.Label(side, "Points", 24, 224, 120, 44, "", 26, BattleUi.White,
                TextAlignmentOptions.Left);

            ui.Box(side, "Preview area", 20, 286, 360, 221, BattleUi.Ink);
            _heading = BattleUi.Label(side, "Order", 30, 302, 340, 42, "", 29, BattleUi.Gold);
            _preview = BattleUi.Label(side, "Details", 30, 347, 340, 141, "", 25, BattleUi.White,
                TextAlignmentOptions.Center, false);
            _preview.lineSpacing = 6;
            _action = ui.Button(side, "Action", 20, 528, 360, 90, "", owner.Confirm, true, 28);
            _caption = _action.GetComponentInChildren<TMP_Text>();
            ui.Button(side, "End turn", 20, 634, 360, 86, "Завершить ход", owner.EndTurn, size: 28);

            _message = BattleUi.Label(parent, "Last event", 34, 902, 1130, 72, "", 27, BattleUi.White,
                TextAlignmentOptions.Left, false);
            _message.enableAutoSizing = true;
            _message.fontSizeMin = 18;
            _message.fontSizeMax = 27;
            _seed = BattleUi.Label(parent, "Seed", 1164, 902, 326, 72, "", 24, BattleUi.Muted,
                TextAlignmentOptions.Right);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ui.Button(parent, "Diagnostics", 1520, 902, 208, 72, "Отладка", owner.ShowDebug);
#endif
        }

        internal static string TeamName(Team team)
        {
            return team == Team.A ? "Синие" : "Красные";
        }

        internal static string ClassName(ShipClass type)
        {
            return type == ShipClass.Sloop ? "Шлюп" : type == ShipClass.Frigate ? "Фрегат" : "Галеон";
        }

        internal void UpdateClock(double remaining)
        {
            int seconds = Mathf.CeilToInt((float)remaining);
            if (_seconds == seconds)
            {
                return;
            }

            _seconds = seconds;
            _clock.text = $"{seconds / 60:00}:{seconds % 60:00}";
            _clock.color = seconds <= 10 ? BattleUi.Red : BattleUi.White;
        }

        internal void Display(BattleSnapshot state, BattleSelection selection, uint seed, string message)
        {
            _board.Display(state, selection);
            _blue.Display(state, selection);
            _red.Display(state, selection);
            _turn.text = "ХОД  " + state.Turn;
            _message.text = message;
            _seed.text = "Seed   " + seed;
            ShipSnapshot actor = state.Active;
            ShipStats stats = state.Config.Stats(actor.Class);
            _team.text = state.Team == Team.A ? "ХОД СИНИХ" : "ХОД КРАСНЫХ";
            _team.color = state.Team == Team.A ? BattleUi.Blue : BattleUi.Red;
            _portrait.sprite = _art.Ship(actor.Team);
            _name.text = ClassName(actor.Class);
            _health.text = $"HP   {actor.Health} / {stats.MaxHealth}";
            _stats.text = $"Дальность {stats.Range}   Урон {stats.Damage}   Шаг {stats.MoveCost} ОД";
            if (_pips == null || _pips.Length != state.Config.ActionPoints)
            {
                BuildPointIndicators(state.Config.ActionPoints);
            }

            _points.text = $"ОД   {state.Points}/{_pips.Length}";
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].color = i < state.Points ? BattleUi.Gold : BattleUi.Slate;
            }

            DisplayPreview(state, selection);
        }

        private void BuildPointIndicators(int count)
        {
            if (_pips != null)
            {
                foreach (Image pip in _pips)
                {
                    Object.Destroy(pip.gameObject);
                }
            }

            _pips = new Image[count];
            float step = 226f / count;
            for (int i = 0; i < count; i++)
            {
                _pips[i] = _ui.Box(_points.transform.parent, "AP " + i,
                    153 + step * i, 235, step - 6, 23, BattleUi.Gold, 6);
            }
        }

        private void DisplayPreview(BattleSnapshot state, BattleSelection selection)
        {
            if (selection == null || selection.Ship == state.ActiveId)
            {
                _heading.text = "Ваш приказ";
                _preview.text = state.Moved ? "Выберите цель в радиусе\nатаки или укрепитесь.\nЗащита завершает ход."
                    : "Нажмите на клетку\nдля движения или на\nврага для атаки.";
                _caption.text = $"Укрепиться   {state.Config.DefendCost} ОД";
                _action.interactable = TurnRules.CanDefend(state);
                return;
            }

            _action.interactable = true;
            if (selection.Command.HasValue)
            {
                int cost = selection.Cost;
                string budget = $"{cost} ОД    /    останется {selection.PointsAfter}";
                switch (selection.Command.Value.Kind)
                {
                    case CommandKind.Move:
                        _heading.text = "Маршрут";
                        string opportunity = CombatRules.CanAttackAfterMove(state, selection.Cell)
                            ? "Будет цель для атаки" : "Повторите нажатие";
                        _preview.text = $"Длина пути   {selection.Path.Count} кл.\n{budget}\n{opportunity}";
                        _caption.text = "Переместиться";
                        return;
                    case CommandKind.Attack:
                        AttackPreview shot = selection.Attack.Value;
                        ShipSnapshot enemy = state.Ships[selection.Ship];
                        _heading.text = ClassName(enemy.Class) + "   " + enemy.Health + " HP";
                        string cover = shot.Cover ? "Укрытие" : "Без укрытия";
                        string armor = shot.Armor ? "броня" : "без брони";
                        _preview.text = $"{shot.Chance}%   /   урон {shot.Damage}\n{cover}, {armor}\n{budget}";
                        _caption.text = "Атаковать";
                        return;
                    case CommandKind.Swap:
                        _heading.text = "Перестановка";
                        _preview.text = ClassName(state.Ships[selection.Ship].Class) + " ходит сейчас\n"
                            + budget + "\nТаймер продолжит отсчёт";
                        _caption.text = "Сменить очередь";
                        return;
                }
            }

            _caption.text = "Снять выбор";
            if (selection.Ship >= 0)
            {
                ShipSnapshot other = state.Ships[selection.Ship];
                _heading.text = ClassName(other.Class) + "   " + other.Health + " HP";
                string armor = other.IsArmored ? "\nЕсть броня" : "";
                if (other.Team == state.Team)
                {
                    _preview.text = (selection.Reason == RejectReason.SwapUnavailable
                        ? "Сейчас нельзя\nизменить очередь." : "Союзный корабль") + armor;
                    return;
                }

                _preview.text = Error(selection.Reason) + armor;
                return;
            }

            PSW.Domain.Terrain tile = state.Config.Board[selection.Cell];
            _heading.text = tile == PSW.Domain.Terrain.Island ? "Остров"
                : tile == PSW.Domain.Terrain.Rock ? "Скала" : "Нет маршрута";
            _preview.text = tile == PSW.Domain.Terrain.Island ? "Блокирует движение\nи линию атаки."
                : tile == PSW.Domain.Terrain.Rock ? "Даёт укрытие соседу\nна линии атаки."
                : state.Moved ? "Перемещение\nуже использовано." : "Клетка недоступна\nв этом ходу.";
        }

        private static string Error(RejectReason reason)
        {
            switch (reason)
            {
                case RejectReason.OutOfRange:
                    return "Цель вне дальности";
                case RejectReason.Blocked:
                    return "Остров закрывает цель";
                case RejectReason.AlreadyFired:
                    return "Атака уже использована";
                case RejectReason.NotEnoughPoints:
                    return "Недостаточно ОД";
                default:
                    return "Цель недоступна";
            }
        }
    }
}
