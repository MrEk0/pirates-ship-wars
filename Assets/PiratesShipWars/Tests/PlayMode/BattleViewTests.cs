using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PSW.Domain;
using PSW.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PSW.Tests.PlayMode
{
    public sealed class BattleViewTests
    {
        private BattleBootstrap _battle;
        private RectTransform _sea;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Battle", LoadSceneMode.Single);
            yield return null;
            _battle = Object.FindFirstObjectByType<BattleBootstrap>();
            _sea = Object.FindFirstObjectByType<BattleOcean>().rectTransform;
            yield return SetSeed("7");
            yield return null;
            Assert.That(_battle.Seed, Is.EqualTo(7));
            Assert.That(_battle.Snapshot.ActiveId, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Controls_PreviewCancelSwapPauseSurrenderAndRestart()
        {
            BattleSnapshot initial = _battle.Snapshot;
            Click("Queue A/Slot 1");
            Assert.That(_battle.Snapshot, Is.SameAs(initial));
            Assert.That(Label("Action/Label"), Is.EqualTo("Сменить очередь"));
            Click("Queue A/Slot 1");
            Assert.That(_battle.Snapshot.ActiveId, Is.EqualTo(1));
            Assert.That(_battle.Snapshot.Points, Is.EqualTo(3));

            TapCell(2, 3);
            Assert.That(Label("Action/Label"), Is.EqualTo("Переместиться"));
            Click("Pause");
            yield return null;
            double remaining = _battle.RemainingSeconds;
            yield return null;
            Assert.That(_battle.RemainingSeconds, Is.EqualTo(remaining));
            AssertLabels();
            Click("Resume");
            yield return null;
            Click("Action");
            Assert.That(_battle.Snapshot.Active.Cell, Is.EqualTo(Board.Cell(2, 3)));
            Click("Action");
            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(1), "Repeated tap also defended.");
            Click("Pause");
            yield return null;
            Click("Surrender");
            yield return null;
            Assert.That(_battle.Snapshot.Result, Is.EqualTo(MatchResult.VictoryB));
            Assert.That(Label("Winner"), Is.EqualTo("Победа красных"));
            AssertLabels();
            Click("Rematch");
            yield return null;
            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(1));
            Assert.That(_battle.Snapshot.Points, Is.EqualTo(4));
            Assert.That(_battle.Snapshot.Ships[1].Cell, Is.EqualTo(Board.StartCell(1)));
            Assert.That(_battle.Snapshot.Finished, Is.False);
        }

        [UnityTest]
        public IEnumerator Chart_UsesMapAndSeededShots_RemovesSunkenShip()
        {
            AssertLabels();
            TapCell(4, 1);
            Assert.That(Label("Order"), Is.EqualTo("Скала"));
            TapCell(5, 3);
            Assert.That(Label("Order"), Is.EqualTo("Остров"));
            TapCell(4, 0);
            Assert.That(_battle.Snapshot.Points, Is.EqualTo(4));
            AssertLabels();
            TapCell(4, 0);
            Move(7, 6);
            Assert.That(_battle.Snapshot.ActiveId, Is.EqualTo(1));
            Click("End turn");
            Click("End turn");
            Click("End turn");
            Move(8, 1);
            Assert.That(_battle.Snapshot.ActiveId, Is.Zero);
            Move(6, 0);
            TapCell(8, 1);
            Assert.That(Label("Action/Label"), Is.EqualTo("Атаковать"));
            Assert.That(Label("Details"), Does.Contain("80%"));
            AssertLabels();
            Click("Diagnostics");
            yield return null;
            AssertLabels();
            Input("HP input").text = "1";
            Click("Apply HP");
            Assert.That(_battle.Snapshot.Ships[5].Health, Is.EqualTo(1));
            TapCell(8, 1);
            TapCell(8, 1);
            yield return null;
            Assert.That(_battle.Snapshot.Ships[5].IsAlive, Is.False);
            Assert.That(GameObject.Find("Ship 5"), Is.Null);
            Assert.That(_battle.Snapshot.Occupant(Board.Cell(8, 1)), Is.EqualTo(-1));
            Assert.That(_battle.Snapshot.Team, Is.EqualTo(Team.B));
            AssertLabels();
        }

        [UnityTest]
        public IEnumerator Diagnostics_RejectsBadSeedAndClearsOverridesOnNewMatch()
        {
            yield return SetSeed("4294967296");
            Assert.That(_battle.Seed, Is.EqualTo(7));
            Assert.That(Label("Hint"), Does.Contain("4294967295"));
            Click("Shot mode");
            Assert.That(_battle.Snapshot.ShotOverride, Is.EqualTo(ShotOverride.Hit));
            Click("Diagnostics");
            yield return null;
            Click("Shot mode");
            Assert.That(_battle.Snapshot.ShotOverride, Is.EqualTo(ShotOverride.Miss));
            yield return SetSeed("0");
            yield return null;
            Assert.That(_battle.Seed, Is.Zero);
            Assert.That(_battle.Snapshot.ShotOverride, Is.EqualTo(ShotOverride.Normal));
            Assert.That(_battle.Snapshot.Team, Is.EqualTo(Team.B));
            Click("Action");
            Assert.That(_battle.Snapshot.Ships[3].IsArmored, Is.True);
            Assert.That(_battle.Snapshot.Team, Is.EqualTo(Team.A));
            Click("End turn");
            Assert.That(_battle.Snapshot.Ships[3].IsArmored, Is.False);
        }

        [UnityTest]
        public IEnumerator SeedSeven_EliminatesTheFleetOnTheFixedMapThroughNormalControls()
        {
            // Both sides use ordinary taps. Red passes after the opening deployment.
            Turn(0, Board.Cell(4, 0));
            Turn(3, Board.Cell(7, 6));
            Turn(1, Board.Cell(4, 3));
            Turn(4, Board.Cell(8, 3));
            Turn(2, Board.Cell(3, 5));
            Turn(5, Board.Cell(8, 1));
            yield return null;

            BlueTurn(0, 5, Board.Cell(6, 0));
            BlueTurn(1, -1, Board.Cell(5, 2));
            BlueTurn(2, 3, Board.Cell(4, 5));
            yield return null;
            BlueTurn(0, 5, Board.Cell(7, 1));
            BlueTurn(1, 4, Board.Cell(6, 1));
            BlueTurn(2, 3, Board.Cell(5, 5));
            Assert.That(_battle.Snapshot.Ships[3].Health, Is.EqualTo(25), "Fifth shot should miss.");
            yield return null;
            BlueTurn(0, 5);
            BlueTurn(1, 4);
            BlueTurn(2, 3);
            Assert.That(_battle.Snapshot.Ships[3].IsAlive, Is.False);
            yield return null;
            BlueTurn(0, 5);
            BlueTurn(1, 4);
            BlueTurn(2, -1);
            Turn(0, target: 5);
            yield return null;
            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(31));
            Assert.That(_battle.Snapshot.Result, Is.EqualTo(MatchResult.VictoryA));
            Assert.That(Label("Winner"), Is.EqualTo("Победа синих"));
            AssertLabels();
            Click("Back to menu");
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(_battle == null, Is.True);
        }

        private void BlueTurn(int actor, int target, int destination = -1)
        {
            Turn(actor, destination, target);
            Assert.That(_battle.Snapshot.Team, Is.EqualTo(Team.B));
            Click("End turn");
        }

        private void Turn(int actor, int destination = -1, int target = -1)
        {
            int turn = _battle.Snapshot.Turn;
            Assert.That(_battle.Snapshot.ActiveId, Is.EqualTo(actor), "Turn " + turn);
            if (destination >= 0)
            {
                Move(destination % Board.Width, destination / Board.Width);
                Assert.That(_battle.Snapshot.Ships[actor].Cell, Is.EqualTo(destination), "Turn " + turn);
            }

            if (target >= 0)
            {
                int cell = _battle.Snapshot.Ships[target].Cell;
                TapCell(cell % Board.Width, cell / Board.Width);
                Assert.That(Label("Action/Label"), Is.EqualTo("Атаковать"), "Turn " + turn);
                AssertLabels();
                TapCell(cell % Board.Width, cell / Board.Width);
            }

            if (!_battle.Snapshot.Finished && _battle.Snapshot.Turn == turn)
            {
                Click("End turn");
            }
        }

        private static IEnumerator SetSeed(string seed)
        {
            Click("Diagnostics");
            yield return null;
            Input("Seed input").text = seed;
            Click("New seed");
            yield return null;
        }

        private static TMP_InputField Input(string name)
        {
            return GameObject.Find(name).GetComponent<TMP_InputField>();
        }

        private static string Label(string name)
        {
            return GameObject.Find(name).GetComponent<TMP_Text>().text;
        }

        private void Move(int x, int y)
        {
            TapCell(x, y);
            TapCell(x, y);
        }

        private void TapCell(int x, int y)
        {
            Vector2 point = _sea.rect.min + new Vector2((x + 0.5f) * _sea.rect.width / Board.Width,
                (y + 0.5f) * _sea.rect.height / Board.Height);
            Click(_sea, point);
        }

        private static void Click(string name)
        {
            GameObject target = GameObject.Find(name);
            Assert.That(target, Is.Not.Null, name);
            RectTransform rect = (RectTransform)target.transform;
            Click(rect, rect.rect.center);
        }

        private static void Click(RectTransform target, Vector2 localPosition)
        {
            Canvas.ForceUpdateCanvases();
            EventSystem system = EventSystem.current;
            PointerEventData pointer = new PointerEventData(system)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(localPosition))
            };
            List<RaycastResult> hits = new List<RaycastResult>();
            system.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty, target.name);
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
            Assert.That(handler, Is.EqualTo(target.gameObject), target.name);
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static void AssertLabels()
        {
            Canvas.ForceUpdateCanvases();
            foreach (TMP_Text label in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                label.ForceMeshUpdate();
                string value = label.text.Replace("\u200B", "").Replace("\n", "");
                Assert.That(label.isTextOverflowing, Is.False, label.text);
                Assert.That(label.renderedWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + 2), label.text);
                Assert.That(label.renderedHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 2),
                    label.text);
                Assert.That(label.font.HasCharacters(value, out uint[] missing, true), Is.True, label.text);
            }
        }
    }
}
