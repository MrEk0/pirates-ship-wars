using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    [System.Serializable]
    internal sealed class BattleHud
    {
        private BattleArt _art;
        [SerializeField] private BattleBoardView _board;
        [SerializeField] private FleetQueue _blue;
        [SerializeField] private FleetQueue _red;
        [SerializeField] private TMP_Text _turn;
        [SerializeField] private TMP_Text _clock;
        [SerializeField] private TMP_Text _team;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _health;
        [SerializeField] private TMP_Text _stats;
        [SerializeField] private TMP_Text _points;
        [SerializeField] private Image[] _pips;
        [SerializeField] private Button _pause;
        [SerializeField] private Button _end;
        [SerializeField] private Button _diagnostics;
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _heading;
        [SerializeField] private TMP_Text _preview;
        [SerializeField] private Button _action;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private TMP_Text _seed;
        private int _seconds = -1;

        internal void Bind(BattleBootstrap owner, BattleArt art)
        {
            _art = art;
            Ocean.Bind(owner.SelectCell);
            _blue.Bind(owner.SelectQueue);
            _red.Bind(owner.SelectQueue);
            _action.onClick.AddListener(owner.Confirm);
            _end.onClick.AddListener(owner.EndTurn);
            _pause.onClick.AddListener(owner.Pause);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _diagnostics.onClick.AddListener(owner.ShowDebug);
#else
            _diagnostics.gameObject.SetActive(false);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void SetDiagnostics(bool enabled)
        {
            _diagnostics.gameObject.SetActive(enabled);
        }
#endif

        internal BattleOcean Ocean => _board.Ocean;

        internal void BlockOrders(bool moving)
        {
            _end.interactable = _action.interactable = _diagnostics.interactable = false;
            _heading.text = moving ? "Манёвр" : "Залп";
            _preview.text = moving ? "Корабль идёт\nпо маршруту." : "Корабль атакует.";
            _caption.text = "Выполняется";
        }

        internal void LoadMap(Board board)
        {
            _board.LoadMap(_art, board);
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

        internal void Display(BattleSnapshot state, BattleSelection selection, uint seed, string message,
            bool botTurn, int inspected, string tip)
        {
            _diagnostics.interactable = true;
            Ocean.Display(state, selection, botTurn, inspected);
            _blue.Display(state, selection);
            _red.Display(state, selection);
            _turn.text = "ХОД  " + state.Turn;
            _message.text = message;
            _seed.text = "Seed   " + seed;
            ShipSnapshot actor = state.Active;
            ShipStats stats = state.Config.Stats(actor.Class);
            _team.text = state.Team == Team.A ? "ХОД СИНИХ" : "ХОД КРАСНЫХ";
            if (botTurn)
            {
                _team.text = "ХОД БОТА";
            }

            _team.color = state.Team == Team.A ? BattleUi.Blue : BattleUi.Red;
            _portrait.sprite = Ocean.Ships[actor.Id].Portrait;
            _name.text = ClassName(actor.Class);
            _health.text = $"HP   {actor.Health} / {stats.MaxHealth}";
            _stats.text = $"Дальность {stats.Range}   Урон {stats.Damage}   Шаг {stats.MoveCost} ОД";
            _points.text = $"ОД   {state.Points}/{state.Config.ActionPoints}";
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].color = i < state.Points ? BattleUi.Gold : BattleUi.Slate;
            }

            _end.interactable = !botTurn;
            if (botTurn)
            {
                _action.interactable = false;
                _caption.text = "Ход бота";
                _heading.text = "Бот выбирает ход";
                _preview.text = "Нажмите на корабль,\nчтобы осмотреть его.";
                if ((uint)inspected < Board.ShipCount)
                {
                    ShipSnapshot ship = state.Ships[inspected];
                    ShipStats info = state.Config.Stats(ship.Class);
                    _heading.text = ClassName(ship.Class) + "   " + ship.Health + " HP";
                    _preview.text = $"Урон {info.Damage}    Дальность {info.Range}\n"
                        + (ship.IsArmored ? "Есть броня" : "Без брони");
                }
            }
            else
            {
                DisplayPreview(state, selection);
                if (tip != null && selection == null)
                {
                    _heading.text = "Подсказка";
                    _preview.text = tip;
                }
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
