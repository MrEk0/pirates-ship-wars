using System;
using System.IO;
using PSW.Domain;
using PSW.Unity;
using UnityEditor;
using UnityEngine;

namespace PSW.Editor
{
    internal sealed class PlaytestWindow : EditorWindow
    {
        private int _slot;
        private string _error;

        [MenuItem("Pirates Ship Wars/M4/Парные матчи")]
        private static void Open()
        {
            GetWindow<PlaytestWindow>("M4 · Парные матчи");
        }

        private void OnEnable()
        {
            minSize = new Vector2(315, 240);
            ReadProgress();
        }

        private void OnFocus()
        {
            ReadProgress();
        }

        private void OnInspectorUpdate()
        {
            Repaint();
        }

        private void ReadProgress()
        {
            try
            {
                _slot = PlaytestSeries.Count(PlaytestSeries.ResultsPath);
                _error = null;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                _error = error.Message;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField($"Завершено {_slot} из {PlaytestSeries.Matches}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(PlaytestSeries.ResultsPath, EditorStyles.miniLabel);
            if (_error != null)
            {
                EditorGUILayout.HelpBox(_error, MessageType.Error);
                return;
            }

            if (_slot == PlaytestSeries.Matches)
            {
                EditorGUILayout.HelpBox("Серия завершена. Все партии сохранены локально.", MessageType.Info);
                return;
            }

            int slot = _slot;
            uint seed = PlaytestSeries.Seed(slot);
            Team first = PlaytestSeries.Initiative(slot);
            string starter = first == Team.A ? "игрок" : "бот";
            EditorGUILayout.LabelField($"Карта {seed}   ·   Первым ходит {starter}");
            BattleBootstrap battle = EditorApplication.isPlaying
                ? FindFirstObjectByType<BattleBootstrap>() : null;
            if (battle == null)
            {
                EditorGUILayout.HelpBox("Запустите Play и войдите в бой. Затем начните партию из этого окна.",
                    MessageType.Info);
                return;
            }

            if (battle.Studying)
            {
                EditorGUILayout.HelpBox("Идёт запись. Завершите бой, затем начните следующую партию здесь. "
                    + "Выход в меню до результата отменяет запись.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox("Старт заменит текущий бой. Вы играете за синих. Записывается только итог "
                + "завершённой партии. Для второй игры пары вернитесь в это окно.", MessageType.Info);
            using (new EditorGUI.DisabledScope(battle.IsAnimating))
            {
                if (GUILayout.Button($"Начать партию {slot + 1}", GUILayout.Height(32)))
                {
                    battle.StartPlaytest(seed, first, metrics => Save(slot, metrics));
                }
            }
        }

        private void Save(int slot, MatchMetrics metrics)
        {
            try
            {
                PlaytestSeries.Save(PlaytestSeries.ResultsPath, slot, metrics);
                ReadProgress();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                _error = $"Не удалось записать результат партии {slot + 1}. {error.Message}";
                Debug.LogError(_error + "\n" + metrics.Csv(true));
            }
        }
    }
}
