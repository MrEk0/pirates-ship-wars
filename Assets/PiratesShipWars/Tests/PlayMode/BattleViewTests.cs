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

        private const string TipsKey = "PSW.Tutorial.Completed";
        private int _savedTips;

        [SetUp]
        public void SaveTips()
        {
            _savedTips = PlayerPrefs.GetInt(TipsKey, -1);
            PlayerPrefs.SetInt(TipsKey, 0);
        }

        [TearDown]
        public void RestoreTips()
        {
            if (_savedTips == -1)
            {
                PlayerPrefs.DeleteKey(TipsKey);
            }
            else
            {
                PlayerPrefs.SetInt(TipsKey, _savedTips);
            }
        }

        [UnityTest]
        public IEnumerator BotTurn_AllowsInspectionAndPauseButNotPlayerOrders()
        {
            yield return AgainstBot("0");
            Assert.That(_battle.IsBotTurn, Is.True);
            BattleSnapshot before = _battle.Snapshot;
            TapCell(1, 3);
            Assert.That(Label("Order"), Does.Contain("Фрегат"));
            Assert.That(GameObject.Find("End turn").GetComponent<Button>().IsInteractable(), Is.False);
            Click("End turn");
            Click("Action");
            TapCell(9, 5);
            TapCell(9, 5);
            Assert.That(_battle.Snapshot, Is.SameAs(before));
            Click("Pause");
            double time = _battle.RemainingSeconds;
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(_battle.Snapshot, Is.SameAs(before));
            Assert.That(_battle.RemainingSeconds, Is.EqualTo(time));
            Click("Surrender");
            yield return null;
            Assert.That(Label("Winner"), Is.EqualTo("Поражение"));
            Assert.That(_battle.Snapshot.Result, Is.EqualTo(MatchResult.VictoryB));
            AssertLabels();
            Click("Rematch");
            yield return null;
            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(1));
            Assert.That(_battle.Seed, Is.Not.Zero);
            Assert.That(_battle.Map.Config.Board.SameLayout(before.Config.Board), Is.False);
            Assert.That(_battle.Snapshot.ShotOverride, Is.EqualTo(ShotOverride.Normal));
            Assert.That(_battle.Snapshot.Finished, Is.False);
        }

        [UnityTest]
        public IEnumerator PlayerOrder_ConsumesHintOnceAndBotReturnsControl()
        {
            yield return AgainstBot("7");
            Assert.That(Label("Order"), Is.EqualTo("Подсказка"));
            AssertLabels();
            TapCell(1, 2);
            Assert.That(PlayerPrefs.GetInt(TipsKey), Is.Zero);
            TapCell(1, 2);
            Assert.That(PlayerPrefs.GetInt(TipsKey), Is.EqualTo(1));
            Assert.That(_battle.IsAnimating, Is.True);
            yield return Settle();
            Assert.That(Label("Details"), Does.Contain("Укрепление"));
            Click("End turn");
            Assert.That(PlayerPrefs.GetInt(TipsKey), Is.EqualTo(9));
            Assert.That(_battle.IsBotTurn, Is.True);
            double deadline = Time.realtimeSinceStartupAsDouble + 8;
            while ((_battle.IsBotTurn || _battle.IsAnimating) && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(3));
            Assert.That(_battle.IsBotTurn, Is.False);
            Assert.That(GameObject.Find("End turn").GetComponent<Button>().IsInteractable(), Is.True);
            AssertLabels();
        }

        [UnityTest]
        public IEnumerator MenuToResult_BotPlaysToCompletionAndRematchResetsTheFleet()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(Label("Play/Label"), Is.EqualTo("Играть против бота"));
            Click("Play");
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != "Battle" && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            yield return null;
            _battle = Object.FindFirstObjectByType<BattleBootstrap>();
            Assert.That(_battle.Map, Is.Not.Null);
            yield return AgainstBot("7");
            Click("Diagnostics");
            yield return null;
            Click("Speed");
            Assert.That(Label("Speed/Label"), Is.EqualTo("Скорость x6"));
            AssertLabels();
            Click("Close debug");
            yield return null;
            List<float> frames = new List<float>(4096);
            long startBytes = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (!_battle.Snapshot.Finished && Time.realtimeSinceStartupAsDouble < deadline)
            {
                frames.Add(Time.unscaledDeltaTime * 1000);
                if (!_battle.IsBotTurn && !_battle.IsAnimating)
                {
                    Click("End turn");
                }

                yield return null;
            }

            yield return Settle();
            Assert.That(_battle.Snapshot.Result, Is.EqualTo(MatchResult.VictoryB));
            Assert.That(Label("Winner"), Is.EqualTo("Поражение"));
            AssertLabels();
            TestContext.WriteLine("PvE final turn=" + _battle.Snapshot.Turn);
            long endBytes = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            frames.Sort();
            Assert.That(frames.Count, Is.Positive);
            TestContext.WriteLine(System.FormattableString.Invariant(
                $"Editor PvE x6 frames={frames.Count} p50ms={frames[frames.Count / 2]:F3} p95ms={frames[(frames.Count * 95 - 1) / 100]:F3} peakMs={frames[frames.Count - 1]:F3} startBytes={startBytes} endBytes={endBytes}"));
            Click("Rematch");
            yield return null;
            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(1));
            Assert.That(_battle.Seed, Is.Not.EqualTo(7));
            foreach (ShipSnapshot ship in _battle.Snapshot.Ships)
            {
                Assert.That(ship.Cell, Is.EqualTo(Board.StartCell(ship.Id)));
                Assert.That(ship.Health, Is.EqualTo(ship.Stats.MaxHealth));
                Assert.That(ship.EndCells, Is.Empty);
            }
        }

        [UnityTest]
        public IEnumerator LastMap_SurvivesReturnToMenuWithAllCells()
        {
            yield return AgainstBot(uint.MaxValue.ToString());
            GeneratedMap map = _battle.Map;
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            MapRecord record = JsonUtility.FromJson<MapRecord>(PlayerPrefs.GetString(MapRecord.Key));
            Assert.That(record.Seed, Is.EqualTo(uint.MaxValue));
            Assert.That(record.GeneratorVersion, Is.EqualTo(map.Version));
            Assert.That(record.UsedFallback, Is.EqualTo(map.UsedFallback));
            Assert.That(record.AttemptIndex, Is.EqualTo(map.UsedFallback ? -1 : map.Rejections.Count));
            Assert.That(record.Cells, Has.Length.EqualTo(Board.Size));
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Assert.That(record.Cells[cell], Is.EqualTo(map.Config.Board[cell]));
            }
        }

        private IEnumerator AgainstBot(string seed)
        {
            Click("Diagnostics");
            yield return null;
            Input("Seed input").text = seed;
            Click("New seed");
            yield return null;
            Assert.That(_battle.Map.Seed, Is.EqualTo(uint.Parse(seed)));
        }

        [UnityTest]
        public IEnumerator Motion_FreezesTimeRejectsOrdersAndIgnoresStaleCompletion()
        {
            BattleOcean ocean = _sea.GetComponent<BattleOcean>();
            BattleSnapshot initial = _battle.Snapshot;
            Move(3, 1);
            BattleSnapshot committed = _battle.Snapshot;
            BattlePlayback first = _battle.Playback;
            Assert.That(first, Is.Not.Null);
            Assert.That(ocean.Presented, Is.SameAs(initial));
            Assert.That(committed.Active.Cell, Is.EqualTo(Board.Cell(3, 1)));
            _battle.StepPlayback(0.12f);
            Vector2 halfway = ocean.Ships[0].Position;
            Assert.That(halfway.x, Is.EqualTo(BattleOcean.Center(Board.Cell(1, 1)).x + 53).Within(1));
            double time = _battle.RemainingSeconds;
            Click("Action");
            Click("End turn");
            TapCell(3, 1);
            Assert.That(_battle.Snapshot, Is.SameAs(committed));
            Click("Pause");
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(_battle.RemainingSeconds, Is.EqualTo(time));
            Assert.That(ocean.Ships[0].Position, Is.EqualTo(halfway));
            Click("Resume");
            yield return Settle();
            Assert.That(ocean.Presented, Is.SameAs(committed));
            Assert.That(ocean.Ships[0].Position, Is.EqualTo(BattleOcean.Center(committed.Active.Cell)));
            TapCell(3, 1);
            _battle.Complete(first);
            Assert.That(ocean.Presented, Is.SameAs(committed));
            _battle.StartMatch(7, true);
            Move(1, 2);
            BattlePlayback next = _battle.Playback;
            _battle.Complete(first);
            Assert.That(_battle.Playback, Is.SameAs(next));
            _battle.StepPlayback(5.1f);
            Assert.That(next.Expired, Is.True);
            Assert.That(_battle.IsAnimating, Is.False);
            Assert.That(ocean.Presented, Is.SameAs(_battle.Snapshot));
            Assert.That(ocean.Ships[0].Position, Is.EqualTo(BattleOcean.Center(Board.Cell(1, 2))));
        }

        [UnityTest]
        public IEnumerator CancelAndExit_ReleaseAnimationAndRestoreCurrentSnapshot()
        {
            Move(3, 1);
            _battle.StepPlayback(0.11f);
            _battle.CancelPlayback();
            _battle.CancelPlayback();
            Assert.That(_battle.IsAnimating, Is.False);
            Assert.That(_sea.GetComponent<BattleOcean>().Presented, Is.SameAs(_battle.Snapshot));
            Click("End turn");
            Move(8, 5);
            Assert.That(_battle.IsAnimating, Is.True);
            Click("Return");
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (_battle != null && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(_battle == null, Is.True);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
        }

        [UnityTest]
        public IEnumerator Landscape_SafeAreasKeepCellsSquareAndEdgeClicksOnBoard()
        {
            BattleOcean ocean = _sea.GetComponent<BattleOcean>();
            BattleLayout layout = _sea.GetComponentInParent<BattleLayout>();
            Rect canvas = ((RectTransform)layout.transform.parent).rect;
            Vector3[] corners = new Vector3[4];
            foreach (float aspect in new[] { 16f / 9, 19.5f / 9, 20f / 9, 4f / 3 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float height = Mathf.Min(canvas.height, canvas.width / aspect);
                    float width = height * aspect;
                    float inset = width * 0.045f;
                    Rect safe = new Rect(-width / 2 + (side < 0 ? inset : 0), -height * 0.48f,
                        width - inset, height * 0.96f);
                    layout.Fit(safe);
                    yield return null;
                    Assert.That(layout.Compact, Is.EqualTo(aspect < 1.5f));
                    AssertLabels();
                    _sea.GetWorldCorners(corners);
                    float step = Vector3.Distance(corners[0], corners[3]) / Board.Width;
                    Assert.That(Vector3.Distance(corners[0], corners[1]) / Board.Height, Is.EqualTo(step).Within(0.1f));
                    foreach (string name in new[] { "Sea", "Pause", "End turn", "Return", "Action", "Queue A", "Queue B", "Diagnostics" })
                    {
                        RectTransform control = (RectTransform)GameObject.Find(name).transform;
                        control.GetWorldCorners(corners);
                        foreach (Vector3 point in corners)
                        {
                            Vector2 local = layout.transform.parent.InverseTransformPoint(point);
                            Assert.That(safe.Contains(local), Is.True, name + " " + aspect + " " + side);
                        }
                    }

                    RectTransform seed = (RectTransform)GameObject.Find("Seed").transform;
                    seed.GetWorldCorners(corners);
                    float seedRight = corners[2].x;
                    ((RectTransform)GameObject.Find("Diagnostics").transform).GetWorldCorners(corners);
                    Assert.That(seedRight, Is.LessThan(corners[0].x), "Seed overlaps debug button.");
                    Assert.That(ocean.CellAt(_sea.rect.max), Is.EqualTo(-1));
                    Assert.That(ocean.CellAt(_sea.rect.min - Vector2.one), Is.EqualTo(-1));
                    foreach (int cell in new[] { 0, 11, 72, 83 })
                    {
                        Vector2 center = BattleOcean.Center(cell);
                        Assert.That(ocean.CellAt(center), Is.EqualTo(cell));
                        Vector2 rim = center + new Vector2(Mathf.Sign(center.x), Mathf.Sign(center.y)) * 52;
                        Assert.That(ocean.CellAt(rim), Is.EqualTo(cell));
                        Click(_sea, rim);
                        Assert.That(ocean.SelectedCell, Is.EqualTo(cell));
                    }

                    TapCell(2, 1);
                    Assert.That(Label("Order"), Is.EqualTo("Маршрут"));
                    AssertLabels();
                }
            }

            layout.Fit(canvas);
        }

        [UnityTest]
        public IEnumerator Miss_UsesCommittedOutcomeAndPausesInBackground()
        {
            Turn(0, Board.Cell(4, 0));
            Turn(3, Board.Cell(7, 6));
            Turn(1);
            Turn(4);
            Turn(2);
            Turn(5, Board.Cell(8, 1));
            Move(6, 0);
            StepToEnd();
            for (int i = 0; i < 2; i++)
            {
                Click("Diagnostics");
                yield return null;
                Click("Shot mode");
                yield return null;
            }

            Assert.That(_battle.Snapshot.ShotOverride, Is.EqualTo(ShotOverride.Miss));
            int hp = _battle.Snapshot.Ships[5].Health;
            TapCell(8, 1);
            TapCell(8, 1);
            BattlePlayback playback = _battle.Playback;
            Assert.That(playback, Is.Not.Null);
            _battle.StepPlayback(0.08f);
            RectTransform shot = GameObject.Find("Shot").GetComponent<RectTransform>();
            Assert.That(shot.GetComponent<Image>().enabled, Is.True);
            Vector2 position = shot.anchoredPosition;
            double remaining = _battle.RemainingSeconds;
            _battle.SendMessage("OnApplicationPause", true);
            _battle.StepPlayback(6);
            yield return null;
            Assert.That(_battle.Playback, Is.SameAs(playback));
            Assert.That(shot.anchoredPosition, Is.EqualTo(position));
            Assert.That(_battle.RemainingSeconds, Is.EqualTo(remaining));
            _battle.SendMessage("OnApplicationPause", false);
            _battle.StepPlayback(0.35f);
            Assert.That(Label("Damage"), Is.EqualTo("Промах"));
            AssertLabels();
            StepToEnd();
            Assert.That(_battle.Snapshot.Ships[5].Health, Is.EqualTo(hp));
            Assert.That(GameObject.Find("Damage"), Is.Null);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Pair_UsesSameMapBothInitiativesAndRecordsOnlyFinishedSessions()
        {
            var results = new List<MatchMetrics>();
            _battle.StartPlaytest(7, Team.A, results.Add);
            Board original = _battle.Map.Config.Board;
            Assert.That(_battle.IsBotTurn, Is.False);
            Assert.That(_battle.Studying, Is.True);
            Assert.That(GameObject.Find("Diagnostics"), Is.Null);
            yield return null;
            Click("End turn");
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while ((_battle.IsBotTurn || _battle.IsAnimating) && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(_battle.Snapshot.Turn, Is.EqualTo(3));
            Click("Pause");
            yield return null;
            Click("Surrender");
            yield return null;
            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Seconds, Is.Positive);
            Assert.That(results[0].Decisions, Is.Not.Empty);
            Assert.That(results[0].Csv(true), Does.Contain(",A,VictoryB,Surrender,"));
            _battle.StartPlaytest(7, Team.B, results.Add);
            Assert.That(_battle.Map.Config.Board.SameLayout(original), Is.True);
            Assert.That(_battle.IsBotTurn, Is.True);
            yield return null;
            Click("Pause");
            yield return null;
            Click("Surrender");
            yield return null;
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results[1].Csv(true), Does.Contain(",B,VictoryB,Surrender,"));
            Assert.That(results[1].Commands, Is.EqualTo(1));
            _battle.StartPlaytest(8, Team.A, results.Add);
            _battle.StartMatch(7);
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(_battle.Studying, Is.False);
            Assert.That(GameObject.Find("Diagnostics"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator WarmMenuToBattle_SamplesFiveLoadsWithFreshSessions()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            for (int visit = 0; visit < 5; visit++)
            {
                double started = Time.realtimeSinceStartupAsDouble;
                Click("Play");
                yield return AwaitScene("Battle");
                _battle = Object.FindFirstObjectByType<BattleBootstrap>();
                Assert.That(_battle.Map, Is.Not.Null);
                Assert.That(_battle.Snapshot.Turn, Is.EqualTo(1));
                double ms = (Time.realtimeSinceStartupAsDouble - started) * 1000;
                TestContext.WriteLine(System.FormattableString.Invariant(
                    $"Editor warm load {visit + 1} seed={_battle.Seed} ms={ms:F3}"));
                Click("Return");
                yield return AwaitScene("MainMenu");
                Assert.That(_battle == null, Is.True);
            }
        }

        private static IEnumerator AwaitScene(string scene)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 15;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
        }
#endif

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
        public IEnumerator Fleet_InstantiatesMirroredPrefabsAndReplacesThemOnRematch()
        {
            Assert.That(Object.FindObjectsByType<BattleSceneManager>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            BattleOcean ocean = _sea.GetComponent<BattleOcean>();
            ShipView[] previous = ocean.Ships;
            Assert.That(previous, Has.Length.EqualTo(Board.ShipCount));
            var sizes = new[] { new Vector2(40, 67), new Vector2(49, 80), new Vector2(60, 92) };
            foreach (ShipSnapshot ship in _battle.Snapshot.Ships)
            {
                int slot = Board.FleetSlot(ship.Id);
                ShipView view = previous[ship.Id];
                Assert.That(view.Position, Is.EqualTo(BattleOcean.Center(ship.Cell)));
                Assert.That(view.Heading, Is.EqualTo(ship.Team == Team.A ? 90 : -90));
                Assert.That(((RectTransform)view.transform.Find("Visual")).sizeDelta, Is.EqualTo(sizes[slot]));
                Assert.That(view.GetComponentInChildren<TMP_Text>().text, Is.EqualTo(
                    ship.Stats.DisplayName[0] + " " + ship.Health));
                Assert.That(view.Portrait, Is.Not.Null);
                if (ship.Team == Team.B)
                {
                    Assert.That(view.Portrait, Is.Not.EqualTo(previous[slot].Portrait));
                    Assert.That(ship.Stats.TypeId, Is.EqualTo(_battle.Snapshot.Ships[slot].Stats.TypeId));
                }
            }

            _battle.Rematch();
            yield return null;
            Assert.That(ocean.GetComponentsInChildren<ShipView>(true), Has.Length.EqualTo(Board.ShipCount));
            foreach (ShipView old in previous)
            {
                Assert.That(old == null, Is.True);
            }

            AssertLabels();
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
            yield return Settle();
            Move(7, 6);
            yield return Settle();
            Assert.That(_battle.Snapshot.ActiveId, Is.EqualTo(1));
            Click("End turn");
            Click("End turn");
            Click("End turn");
            Move(8, 1);
            yield return Settle();
            Assert.That(_battle.Snapshot.ActiveId, Is.Zero);
            Move(6, 0);
            yield return Settle();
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
            Assert.That(GameObject.Find("Ship 5").GetComponent<ShipView>().Smoking, Is.True);
            TapCell(8, 1);
            TapCell(8, 1);
            Assert.That(_battle.Snapshot.Ships[5].IsAlive, Is.False);
            Assert.That(GameObject.Find("Ship 5"), Is.Not.Null);
            _battle.StepPlayback(0.52f);
            Assert.That(Label("Damage"), Is.EqualTo("-1"));
            Assert.That(_battle.IsAnimating, Is.True);
            Click("End turn");
            yield return Settle();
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
                StepToEnd();
                Assert.That(_battle.Snapshot.Ships[actor].Cell, Is.EqualTo(destination), "Turn " + turn);
            }

            if (target >= 0)
            {
                int cell = _battle.Snapshot.Ships[target].Cell;
                TapCell(cell % Board.Width, cell / Board.Width);
                Assert.That(Label("Action/Label"), Is.EqualTo("Атаковать"), "Turn " + turn);
                AssertLabels();
                TapCell(cell % Board.Width, cell / Board.Width);
                StepToEnd();
            }

            if (!_battle.Snapshot.Finished && _battle.Snapshot.Turn == turn)
            {
                Click("End turn");
            }
        }

        private IEnumerator Settle()
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 7;
            while (_battle.IsAnimating && Time.realtimeSinceStartupAsDouble < deadline)
            {
                yield return null;
            }

            Assert.That(_battle.IsAnimating, Is.False);
            yield return null;
        }

        private void StepToEnd()
        {
            BattlePlayback active = _battle.Playback;
            Assert.That(active, Is.Not.Null);
            for (int i = 0; i < 80 && _battle.IsAnimating; i++)
            {
                _battle.StepPlayback(0.05f);
            }

            Assert.That(active.Expired || _battle.IsAnimating, Is.False);
            Assert.That(_sea.GetComponent<BattleOcean>().Presented, Is.SameAs(_battle.Snapshot));
        }

        private static IEnumerator SetSeed(string seed)
        {
            Click("Diagnostics");
            yield return null;
            Input("Seed input").text = seed;
            Click("Manual");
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
