using System;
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

        private BattleUi _ui;
        private BattleSession _session;
        private BattleHud _hud;
        private BattleDialogs _dialogs;
        private RectTransform _layout;
        private Rect _safeArea;
        private uint _seed;
        private string _message;
        private double _nextAction;
        private bool _background;

        public BattleSnapshot Snapshot => _session.Snapshot;
        public uint Seed => _seed;
        public double RemainingSeconds => _session.RemainingSeconds;
        double IMatchClock.Seconds => Time.realtimeSinceStartupAsDouble;

        private void Start()
        {
            _ui = new BattleUi();
            RectTransform backdrop = _ui.Box(transform, "Backdrop", 0, 0, 0, 0, BattleUi.Ink, 0).rectTransform;
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            _layout = BattleUi.Node(transform, "Battle", 0, 0, 1760, 1000);
            _layout.anchorMin = _layout.anchorMax = Vector2.one * 0.5f;
            Canvas.ForceUpdateCanvases();
            Fit();
            _return.transform.SetParent(_layout, false);
            BattleUi.Place((RectTransform)_return.transform, 1536, 24, 192, 90);
            _return.image.sprite = _ui.RoundedSprite;
            _return.image.type = Image.Type.Sliced;
            _return.image.pixelsPerUnitMultiplier = 2;
            _return.image.color = BattleUi.Slate;
            _return.navigation = new Navigation { mode = Navigation.Mode.None };
            StartMatch(NewSeed());
        }

        private void Fit()
        {
            Rect canvas = ((RectTransform)transform).rect;
            _safeArea = Screen.safeArea;
            Vector2 ratio = new Vector2(canvas.width / Screen.width, canvas.height / Screen.height);
            Vector2 area = Vector2.Scale(_safeArea.size, ratio);
            _layout.localScale = Vector3.one * Mathf.Min(area.x / 1760, area.y / 1000);
            _layout.anchoredPosition = Vector2.Scale(_safeArea.center, ratio) - canvas.size * 0.5f;
        }

        private static uint NewSeed()
        {
            return unchecked((uint)DateTime.UtcNow.Ticks);
        }

        internal void StartMatch(uint seed)
        {
            ReleaseMatch();
            _seed = seed;
            BattleConfig config = _rules.CreateConfig(BattleMap.Create(), BattleMap.NeighborOrder);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            const bool diagnostics = true;
#else
            const bool diagnostics = false;
#endif
            CommandProcessor processor = new CommandProcessor(config, seed, diagnostics);
            _session = new BattleSession(processor, this);
            _session.Changed += OnChanged;
            _session.SetPaused(PauseReason.Background, _background);
            if (_hud == null)
            {
                _hud = new BattleHud(_ui, _layout, _art, this, Snapshot);
                _dialogs = new BattleDialogs(_ui, _layout, this);
            }

            _dialogs.Hide();
            _nextAction = 0;
            _message = "Вы управляете обоими флотами. Нажмите второй корабль для перестановки.";
            Refresh();
        }

        internal void SelectCell(int cell)
        {
            int version = Snapshot.Version;
            _session.SelectCell(cell);
            if (version == Snapshot.Version)
            {
                Refresh();
            }
        }

        internal void SelectQueue(int id)
        {
            int version = Snapshot.Version;
            _session.SelectQueue(id);
            if (version == Snapshot.Version)
            {
                Refresh();
            }
        }

        internal void Confirm()
        {
            if (!_session.CanAct || Time.unscaledTimeAsDouble < _nextAction)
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
            if (_session.CanAct)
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
            StartMatch(NewSeed());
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
                _dialogs.DebugPanel(Snapshot, _seed, _session.Selection?.Ship ?? -1);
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
        }

        private void OnApplicationPause(bool paused)
        {
            _background = paused;
            _session?.SetPaused(PauseReason.Background, paused);
        }

        private void OnChanged(CommandResult result)
        {
            BattleEvent first = result.Events[0];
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
                _dialogs.Result(Snapshot);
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
            _hud.Display(Snapshot, _session.Selection, _seed, message);
            _hud.UpdateClock(RemainingSeconds);
        }

        private void ReleaseMatch()
        {
            if (_session != null)
            {
                _session.Changed -= OnChanged;
                _session.Dispose();
                _session = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseMatch();
            _ui?.Dispose();
        }
    }
}
