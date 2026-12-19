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
        [SerializeField] private BattleArt _art;
        [SerializeField] private Button _return;

        [SerializeField] private BattleHud _hud;
        [SerializeField] private BattleDialogs _dialogs;
        [SerializeField] private BattleLayout _layout;
        private BattleRulesAsset _rules;
        private BotWeightsAsset _weights;
        private BattlePlayback _action;
        private bool _modal;
        private Vector2 _screen;
        private double _lastFrame;
        internal BattlePlayback Playback => _action;
        internal bool FastForward { get; private set; }
        public bool IsAnimating => _action != null;
        private BattleSession _session;
        private BotPlanner _bot;
        private double _thinkAt;
        private int _inspected;
        private Rect _safeArea;
        private uint _seed;
        private string _message;
        private double _nextAction;
        private bool _background;
#if UNITY_EDITOR
        private MatchMetrics _study;
        private Action<MatchMetrics> _saveStudy;
        internal bool Studying => _study != null;
#endif

        public BattleSnapshot Snapshot => _session.Snapshot;
        public GeneratedMap Map { get; private set; }
        public bool IsBotTurn => _bot != null && !Snapshot.Finished && Snapshot.Team == Team.B;
        public uint Seed => _seed;
        public double RemainingSeconds => _session.RemainingSeconds;
        double IMatchClock.Seconds => Time.realtimeSinceStartupAsDouble;

        internal void Initialize(BattleRulesAsset rules, BotWeightsAsset weights)
        {
            _rules = rules;
            _weights = weights;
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
            _screen = new Vector2(Screen.width, Screen.height);
            Vector2 ratio = canvas.size / _screen;
            _layout.Fit(new Rect(Vector2.Scale(_safeArea.min, ratio) - canvas.size * 0.5f,
                Vector2.Scale(_safeArea.size, ratio)));
        }

        private static uint NewSeed()
        {
            return unchecked((uint)DateTime.UtcNow.Ticks);
        }

#if UNITY_EDITOR
        internal void StartPlaytest(uint seed, Team initiative, Action<MatchMetrics> save)
        {
            FastForward = false;
            StartMatch(seed, initiative: initiative);
            if (_session != null)
            {
                _study = new MatchMetrics(seed, Snapshot);
                _saveStudy = save;
            }
        }
#endif

        internal void StartMatch(uint seed, bool manual = false, GeneratedMap previous = null, Team? initiative = null)
        {
            ReleaseMatch();
            _modal = false;
            _lastFrame = Time.realtimeSinceStartupAsDouble;
            BattleConfig config;
            ShipView[] prefabs;
            try
            {
                config = _rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder, out prefabs);
                Map = manual ? null : previous == null ? MapGenerator.Generate(seed, config)
                    : MapGenerator.Rematch(seed, config, previous);
                config = Map?.Config ?? config;
                _seed = Map?.Seed ?? seed;
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException)
            {
                Debug.LogError(exception.Message);
                enabled = false;
                SceneNavigationButton.ShowBattleErrorOnReturn();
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
            bool diagnostics = !initiative.HasValue;
            _hud.SetDiagnostics(diagnostics);
#else
            const bool diagnostics = false;
#endif
            CommandProcessor processor = new CommandProcessor(config, _seed, diagnostics,
                manual ? (Team?)null : Team.A, initiative);
            _session = new BattleSession(processor, this);
            _session.Changed += OnChanged;
            _session.SetPaused(PauseReason.Background, _background);
            _hud.LoadMap(Snapshot, prefabs);
            _dialogs.Hide();
            _nextAction = 0;
            _message = manual ? "Ручной режим M1. Вы управляете обоими флотами."
                : "Вы играете за синих. Для перестановки нажмите второй корабль в своей очереди.";
            DelayBot();
            Refresh();
        }

        internal void SelectCell(int cell)
        {
            if (!_session.CanAct)
            {
                return;
            }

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
            if (!_session.CanAct)
            {
                return;
            }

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
            if (!Snapshot.Finished || IsAnimating)
            {
                _modal = true;
                _dialogs.Pause(_hud.Ocean.Presented, Snapshot.Finished);
            }
        }

        internal void Resume()
        {
            _dialogs.Hide();
            _modal = false;
            _lastFrame = Time.realtimeSinceStartupAsDouble;
            _session.SetPaused(PauseReason.User, false);
            if (!IsAnimating)
            {
                Refresh();
            }
        }

        internal void Surrender()
        {
            if (Snapshot.Finished)
            {
                return;
            }

            CancelPlayback();
            _modal = false;
            Submit(CommandKind.Surrender);
        }

        internal void Rematch()
        {
            uint seed = NewSeed();
            StartMatch(seed == _seed ? unchecked(seed + 1) : seed, _bot == null, Map);
        }

        internal void ReturnToMenu()
        {
            CancelPlayback();
            _return.onClick.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ToggleSpeed()
        {
            FastForward = !FastForward;
        }

        internal void ShowDebug()
        {
            if (IsAnimating)
            {
                return;
            }

            _session.SetPaused(PauseReason.User, true);
            if (!Snapshot.Finished)
            {
                _modal = true;
                _dialogs.DebugPanel(Snapshot, _seed, _session.Selection?.Ship ?? _inspected, FastForward);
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
            if (Screen.safeArea != _safeArea || Screen.width != _screen.x || Screen.height != _screen.y)
            {
                Fit();
            }

            double now = Time.realtimeSinceStartupAsDouble;
            float seconds = (float)(now - _lastFrame);
            _lastFrame = now;
            if (_modal || _background)
            {
                return;
            }

#if UNITY_EDITOR
            if (_study != null)
            {
                _study.Seconds += seconds;
            }
#endif
            if (IsAnimating)
            {
                StepPlayback(seconds);
                return;
            }

            _hud.Ocean.Tick(seconds);
            _session.Tick();
            _hud.UpdateClock(RemainingSeconds);
            if (IsBotTurn && _session.CanAct && RemainingSeconds <= _thinkAt)
            {
                // One decision per settled snapshot. No queued tail survives an attack or a new turn.
#if UNITY_EDITOR
                double started = Time.realtimeSinceStartupAsDouble;
#endif
                BattleCommand? command = _bot.Choose(Snapshot, Math.Min(90, RemainingSeconds * 1000));
#if UNITY_EDITOR
                _study?.Decision((Time.realtimeSinceStartupAsDouble - started) * 1000);
#endif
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
            _thinkAt = Math.Max(0, RemainingSeconds - (FastForward ? 0.1 : 0.6));
        }

        private void OnApplicationPause(bool paused)
        {
            _lastFrame = Time.realtimeSinceStartupAsDouble;
            _background = paused;
            _session?.SetPaused(PauseReason.Background, paused);
        }

        private void OnChanged(CommandResult result)
        {
#if UNITY_EDITOR
            _study?.Record(result);
#endif
            DelayBot();
            _inspected = -1;
            BattleEvent first = result.Events[0];
            if (_bot != null && first.Ship < Board.FleetSize)
            {
                TutorialHints.Record(first.Kind);
            }
            string actor = Snapshot.Ships[first.Ship].Stats.DisplayName;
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

            if (first.Kind == BattleEventKind.ShipMoved || first.Kind == BattleEventKind.AttackResolved)
            {
                _session.SetPaused(PauseReason.Presentation, true);
                _lastFrame = Time.realtimeSinceStartupAsDouble;
                _action = new BattlePlayback(_hud.Ocean, first, Snapshot);
                _hud.BlockOrders(_action.Moving);
                return;
            }

            PresentSnapshot();
        }

        internal void StepPlayback(float seconds)
        {
            BattlePlayback current = _action;
            if (current == null || _modal || _background)
            {
                return;
            }

            float speed = FastForward ? 6 : 1;
            try
            {
                _hud.Ocean.Tick(seconds * speed);
                if (!current.Advance(seconds, speed))
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                CancelPlayback();
                return;
            }

            Complete(current);
        }

        internal void CancelPlayback()
        {
            if (_action != null)
            {
                _hud.Ocean.Effects.ResetEffects();
                Complete(_action);
            }
        }

        internal void Complete(BattlePlayback current)
        {
            // The instance identifies a single committed snapshot, even across a rematch.
            if (current == null || current != _action || !current.IsCurrent(Snapshot))
            {
                return;
            }

            _action = null;
            _session.SetPaused(PauseReason.Presentation, false);
            PresentSnapshot();
        }

        private void PresentSnapshot()
        {
            Refresh();
            if (Snapshot.Finished)
            {
                _dialogs.Result(Snapshot, _bot != null);
#if UNITY_EDITOR
                if (_study != null)
                {
                    MatchMetrics complete = _study;
                    _study = null;
                    Action<MatchMetrics> save = _saveStudy;
                    _saveStudy = null;
                    save(complete);
                }
#endif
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
#if UNITY_EDITOR
            _study = null;
            _saveStudy = null;
#endif
            if (_session != null)
            {
                _action = null;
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
