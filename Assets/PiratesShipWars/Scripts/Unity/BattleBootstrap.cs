using System;
using PSW.AI;
using PSW.Application;
using PSW.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    [DisallowMultipleComponent]
    public sealed class BattleBootstrap : MonoBehaviour, IMatchClock
    {
        [SerializeField] private BattleRulesAsset _rules;
        [SerializeField] private BattleArt _art;
        [SerializeField] private Button _return;

        [SerializeField] private BotWeightsAsset _weights;
        [SerializeField] private BattleHud _hud;
        [SerializeField] private BattleDialogs _dialogs;
        [SerializeField] private RectTransform _layout;
        private BattleSession _session;
        private BotPlanner _bot;
        private double _thinkAt;
        private int _inspected;
        private Rect _safeArea;
        private uint _seed;
        private string _message;
        private double _nextAction;
        private bool _background;

        public BattleSnapshot Snapshot => _session.Snapshot;
        public GeneratedMap Map { get; private set; }
        public bool IsBotTurn => _bot != null && !Snapshot.Finished && Snapshot.Team == Team.B;
        public uint Seed => _seed;
        public double RemainingSeconds => _session.RemainingSeconds;
        double IMatchClock.Seconds => Time.realtimeSinceStartupAsDouble;

        private void Start()
        {
            Canvas.ForceUpdateCanvases();
            Fit();
            _hud.Bind(this, _art);
            _dialogs.Bind(this);
            StartMatch(NewSeed());
        }

        private void Fit()
        {
            Rect canvas = ((RectTransform)transform).rect;
            _safeArea = Screen.safeArea;
            Vector2 ratio = new Vector2(canvas.width / Screen.width, canvas.height / Screen.height);
            Vector2 area = Vector2.Scale(_safeArea.size, ratio);
            _layout.localScale = Vector3.one * Mathf.Min(area.x / _layout.rect.width, area.y / _layout.rect.height);
            _layout.anchoredPosition = Vector2.Scale(_safeArea.center, ratio) - canvas.size * 0.5f;
        }

        private static uint NewSeed()
        {
            return unchecked((uint)DateTime.UtcNow.Ticks);
        }

        internal void StartMatch(uint seed, bool manual = false, GeneratedMap previous = null)
        {
            ReleaseMatch();
            BattleConfig config = _rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder);
            try
            {
                Map = manual ? null : previous == null ? MapGenerator.Generate(seed, config)
                    : MapGenerator.Rematch(seed, config, previous);
                config = Map?.Config ?? config;
                _seed = Map?.Seed ?? seed;
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError(exception.Message);
                enabled = false;
                SceneNavigationButton.ShowMapErrorOnReturn();
                ReturnToMenu();
                return;
            }

            if (Map != null)
            {
                MapRecord.Save(Map);
            }

            _bot = manual ? null : new BotPlanner(_weights.Copy());
            _inspected = -1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            const bool diagnostics = true;
#else
            const bool diagnostics = false;
#endif
            CommandProcessor processor = new CommandProcessor(config, _seed, diagnostics, manual ? (Team?)null : Team.A);
            _session = new BattleSession(processor, this);
            _session.Changed += OnChanged;
            _session.SetPaused(PauseReason.Background, _background);
            _hud.LoadMap(config.Board);
            _dialogs.Hide();
            _nextAction = 0;
            _message = manual ? "Ручной режим M1. Вы управляете обоими флотами."
                : "Вы играете за синих. Для перестановки нажмите второй корабль в своей очереди.";
            DelayBot();
            Refresh();
        }

        internal void SelectCell(int cell)
        {
            if (IsBotTurn)
            {
                _inspected = Snapshot.Occupant(cell);
                Refresh();
                return;
            }

            int version = Snapshot.Version;
            _session.SelectCell(cell);
            if (version == Snapshot.Version)
            {
                Refresh();
            }
        }

        internal void SelectQueue(int id)
        {
            if (IsBotTurn)
            {
                _inspected = id;
                Refresh();
                return;
            }

            int version = Snapshot.Version;
            _session.SelectQueue(id);
            if (version == Snapshot.Version)
            {
                Refresh();
            }
        }

        internal void Confirm()
        {
            if (IsBotTurn || !_session.CanAct || Time.unscaledTimeAsDouble < _nextAction)
            {
                return;
            }

            BattleSelection selection = _session.Selection;
            if (selection?.Command != null)
            {
                _session.Confirm();
            }
            else if (selection == null || selection.Ship == Snapshot.ActiveId)
            {
                Submit(CommandKind.Defend);
            }
            else
            {
                SelectCell(-1);
            }

            _nextAction = Time.unscaledTimeAsDouble + 0.25;
        }

        internal void EndTurn()
        {
            if (!IsBotTurn && _session.CanAct)
            {
                Submit(CommandKind.EndTurn);
            }
        }

        internal void Pause()
        {
            _session.SetPaused(PauseReason.User, true);
            if (!Snapshot.Finished)
            {
                _dialogs.Pause(Snapshot);
            }
        }

        internal void Resume()
        {
            _dialogs.Hide();
            _session.SetPaused(PauseReason.User, false);
            Refresh();
        }

        internal void Surrender()
        {
            Submit(CommandKind.Surrender);
        }

        internal void Rematch()
        {
            uint seed = NewSeed();
            StartMatch(seed == _seed ? unchecked(seed + 1) : seed, _bot == null, Map);
        }

        internal void ReturnToMenu()
        {
            _return.onClick.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ShowDebug()
        {
            _session.SetPaused(PauseReason.User, true);
            if (!Snapshot.Finished)
            {
                _dialogs.DebugPanel(Snapshot, _seed, _session.Selection?.Ship ?? _inspected);
            }
        }

        internal void DebugCommand(CommandKind kind, int id, int value)
        {
            Resume();
            Submit(kind, id, value);
        }
#endif

        private void Submit(CommandKind kind, int target = -1, int value = 0)
        {
            _session.Submit(BattleCommand.Create(Snapshot, kind, target, value));
        }

        private void Update()
        {
            if (Screen.safeArea != _safeArea)
            {
                Fit();
            }

            _session.Tick();
            _hud.UpdateClock(RemainingSeconds);
            if (IsBotTurn && _session.CanAct && RemainingSeconds <= _thinkAt)
            {
                // One decision per settled snapshot. No queued tail survives an attack or a new turn.
                BattleCommand? command = _bot.Choose(Snapshot, Math.Min(90, RemainingSeconds * 1000));
                if (command.HasValue)
                {
                    CommandResult result = _session.Submit(command.Value);
                    if (!result.Accepted && IsBotTurn && _session.CanAct)
                    {
                        Submit(CommandKind.EndTurn);
                    }
                }
            }
        }

        private void DelayBot()
        {
            _thinkAt = Math.Max(0, RemainingSeconds - 0.6);
        }

        private void OnApplicationPause(bool paused)
        {
            _background = paused;
            _session?.SetPaused(PauseReason.Background, paused);
        }

        private void OnChanged(CommandResult result)
        {
            DelayBot();
            _inspected = -1;
            BattleEvent first = result.Events[0];
            if (_bot != null && first.Ship < Board.FleetSize)
            {
                TutorialHints.Record(first.Kind);
            }
            string actor = BattleHud.ClassName(Snapshot.Ships[first.Ship].Class);
            switch (first.Kind)
            {
                case BattleEventKind.ShipMoved:
                    _message = $"{actor} завершил перемещение. Длина маршрута   {first.Path.Count} кл.";
                    break;
                case BattleEventKind.AttackResolved:
                    _message = !first.Hit ? $"Промах. Шанс попадания   {first.Chance}%."
                        : first.HealthAfter == 0 ? $"Корабль потоплен. Урон   {first.Damage} HP."
                        : $"Попадание. Урон   {first.Damage} HP. У цели осталось   {first.HealthAfter} HP.";
                    break;
                case BattleEventKind.QueueSwapped:
                    _message = $"Очередь изменена. Сейчас ходит {actor.ToLowerInvariant()}.";
                    break;
                case BattleEventKind.ArmorChanged:
                    _message = $"{actor} укрепил корпус до первого попадания или конца следующего хода.";
                    break;
                case BattleEventKind.TimedOut:
                    _message = "Время вышло. Выбор сброшен, ход перешёл сопернику.";
                    break;
                case BattleEventKind.HealthChanged:
                    _message = $"Отладка. {actor}   {first.Value} HP.";
                    break;
                default:
                    _message = $"Завершено пар ходов   {Snapshot.Pairs}. Подряд без урона   {Snapshot.QuietPairs}.";
                    break;
            }

            Refresh();
            if (Snapshot.Finished)
            {
                _dialogs.Result(Snapshot, _bot != null);
            }
        }

        private void Refresh()
        {
            string message = _message;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Snapshot.ShotOverride != ShotOverride.Normal)
            {
                message = "Отладка   /   " + BattleDialogs.ModeName(Snapshot.ShotOverride) + "     " + message;
            }
#endif
            _hud.Display(Snapshot, _session.Selection, _seed, message, IsBotTurn, _inspected,
                _bot != null ? TutorialHints.Next(Snapshot) : null);
            _hud.UpdateClock(RemainingSeconds);
        }

        private void ReleaseMatch()
        {
            if (_session != null)
            {
                _session.Changed -= OnChanged;
                _session.Dispose();
                _session = null;
                _bot = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseMatch();
        }
    }
}
