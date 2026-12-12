using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class VisualDynamicsTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave;
        private string previousBackup;
        private bool hadSave;
        private bool hadBackup;
        private GameManager game;
        private GameUI ui;
        private Mouse testMouse;
        private Mouse previousMouse;
        private readonly List<Mouse> disabledMice = new List<Mouse>();
        private Touchscreen testTouchscreen;
        private bool inputSettingsOverridden;
        private bool previousRunInBackground;
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string testSave = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false,
                vibrationEnabled = false, controlType = 0, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, testSave);
            PlayerPrefs.SetString(BackupKey, testSave);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            ui = Object.FindAnyObjectByType<GameUI>();
            Assert.That(game, Is.Not.Null);
            Assert.That(ui, Is.Not.Null);
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (testMouse != null) { InputSystem.RemoveDevice(testMouse); testMouse = null; }
            foreach (var mouse in disabledMice)
                if (mouse.added) InputSystem.EnableDevice(mouse);
            disabledMice.Clear();
            if (previousMouse != null && previousMouse.added) previousMouse.MakeCurrent();
            previousMouse = null;
            if (testTouchscreen != null) { InputSystem.RemoveDevice(testTouchscreen); testTouchscreen = null; }
            if (inputSettingsOverridden)
            {
                InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
                Application.runInBackground = previousRunInBackground;
                inputSettingsOverridden = false;
            }
            var active = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Visual dynamics test cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ModesStartWithSafeObstaclesAndDailyLayoutRepeats()
        {
            foreach (GameMode mode in new[] { GameMode.Classic, GameMode.Levels, GameMode.Timed, GameMode.Daily })
            {
                game.StartGame(mode);
                game.SetDirection(Vector2Int.right);
                int expected = mode == GameMode.Classic ? 12 : mode == GameMode.Levels ? 3 : 8;
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                Assert.That(game.ObstacleCount, Is.EqualTo(expected), mode.ToString());
                Assert.That(game.ObstacleCells.Count, Is.EqualTo(expected));
                Assert.That(game.PendingObstacles, Is.Zero);
                Assert.That(game.ActiveTickInterval, Is.GreaterThan(0));
                AssertObstacleSafety();
                Assert.That(game.Letters.Letters.Values, Does.Contain(game.Words.NextLetter));
            }
            var dailyLayout = new HashSet<Vector2Int>(game.ObstacleCells);
            string dailyWord = game.TargetWord;
            game.Restart();
            game.SetDirection(Vector2Int.right);
            Assert.That(game.ObstacleCells, Is.EquivalentTo(dailyLayout));
            Assert.That(game.TargetWord, Is.EqualTo(dailyWord));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CompletedWordTelegraphsBlocksAndContinueActivatesThem()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            var initial = new HashSet<Vector2Int>(game.ObstacleCells);
            game.Words.SetWord("КОТ");
            CollectActualLetter('К');
            CollectActualLetter('О');
            CollectActualLetter('Т');
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            Assert.That(game.WordsCompleted, Is.EqualTo(1));
            Assert.That(game.PendingObstacles, Is.EqualTo(2));
            Assert.That(game.ObstacleCount, Is.EqualTo(12), "New telegraphed blocks become active after Continue; the initial terrain stays active.");
            var announced = new HashSet<Vector2Int>(game.ObstacleCells);
            Assert.That(announced.Count, Is.EqualTo(14));
            var additions = new HashSet<Vector2Int>(announced);
            additions.ExceptWith(initial);
            AssertObstacleSafety(additions);
            Assert.That(ui.transform.Find("NeonBackdrop").gameObject.activeSelf, Is.False, "The word overlay must retain the board preview.");
            var caption = ui.transform.Find("SafeArea/WordComplete/NextWord/Caption").GetComponent<TMP_Text>();
            Assert.That(caption.text, Does.Contain("+2"));
            Assert.That(ui.transform.Find("SafeArea/WordComplete").gameObject.activeInHierarchy, Is.True);
            var stoppedHead = game.Snake.Cells[0];
            game.Step();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(stoppedHead));
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.SetDirection(game.Snake.Direction);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.PendingObstacles, Is.Zero);
            Assert.That(game.ObstacleCount, Is.EqualTo(14));
            Assert.That(game.ObstacleCells, Is.EquivalentTo(announced));
            Assert.That(game.SnakeLength, Is.EqualTo(7));
            Assert.That(game.CurrentIndex, Is.Zero);
            Assert.That(game.Letters.Letters.Values, Does.Contain(game.Words.NextLetter));
            foreach (var cell in announced)
            {
                Assert.That(game.Letters.Letters.ContainsKey(cell), Is.False);
                Assert.That(game.Letters.AddAt(cell, 'А'), Is.False, "Letters cannot appear inside active blockers.");
            }
            var countLabel = ui.transform.Find("SafeArea/GameHUD/Obstacles").GetComponent<TMP_Text>();
            Assert.That(countLabel.text, Is.EqualTo("14"));
            game.Restart();
            game.SetDirection(Vector2Int.right);
            Assert.That(game.ObstacleCount, Is.EqualTo(12));
            Assert.That(game.PendingObstacles, Is.Zero);
            Assert.That(game.ObstacleCells.Count, Is.EqualTo(12));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ActualObstacleCollisionEndsGameWithoutMovingSnake()
        {
            game.StartGame(GameMode.Timed);
            game.SetDirection(Vector2Int.right);
            Assert.That(game.ObstacleCount, Is.EqualTo(8));
            ArrangeSnakeFacingExistingObstacle();
            game.Letters.Reset();
            var head = game.Snake.Cells[0];
            int length = game.SnakeLength;
            int gameOverEvents = 0;
            game.OnGameOver += () => gameOverEvents++;
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.StatusMessage, Does.Contain("препятствием"));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Assert.That(game.SnakeLength, Is.EqualTo(length));
            Assert.That(gameOverEvents, Is.EqualTo(1));
            Assert.That(ui.transform.Find("SafeArea/GameOver").gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.transform.Find("NeonBackdrop").gameObject.activeSelf, Is.False);
            game.Step();
            Assert.That(gameOverEvents, Is.EqualTo(1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShortContinuousMouseDragQueuesTurnsWithoutLiftingFinger()
        {
            EnableUnfocusedSyntheticInput();
            // SnakeInput polls Mouse.current. A physical mouse move between frames can
            // otherwise replace the device that is holding this synthetic drag.
            previousMouse = Mouse.current;
            foreach (var device in InputSystem.devices)
            {
                if (!(device is Mouse mouse) || !mouse.enabled) continue;
                disabledMice.Add(mouse);
                InputSystem.DisableDevice(mouse);
            }
            testMouse = InputSystem.AddDevice<Mouse>("ContinuousSwipeTestMouse");
            testMouse.MakeCurrent();
            InputSystem.EnableDevice(testMouse);
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            Canvas.ForceUpdateCanvases();
            yield return null;
            Vector2 start = RectTransformUtility.WorldToScreenPoint(null, ui.BoardRect.position);
            float pixelScale = Object.FindAnyObjectByType<SnakeInput>().SwipeThresholdPixels / 20f;
            QueueMouse(start, true);
            yield return null;
            Assert.That(Mouse.current, Is.SameAs(testMouse));
            Assert.That(testMouse.leftButton.isPressed, Is.True);
            QueueMouse(start + Vector2.up * (19 * pixelScale), true);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right), "19px motion must remain below the 20px swipe threshold.");
            Vector2 position = start + Vector2.up * (21 * pixelScale);
            QueueMouse(position, true);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up), "A short 21px swipe must already turn the snake.");
            position += Vector2.left * (21 * pixelScale);
            QueueMouse(position, true);
            yield return null;
            var head = game.Snake.Cells[0];
            StepWithoutLetter();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up));
            StepWithoutLetter();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up + Vector2Int.left), "Both turns must preserve the order drawn in one gesture.");
            foreach (var direction in new[] { Vector2Int.down, Vector2Int.right, Vector2Int.up, Vector2Int.left })
            {
                head = game.Snake.Cells[0];
                position += (Vector2)direction * (21 * pixelScale);
                QueueMouse(position, true);
                yield return null;
                Assert.That(testMouse.leftButton.isPressed, Is.True);
                Assert.That(game.Snake.PlannedDirection, Is.EqualTo(direction));
                StepWithoutLetter();
                Assert.That(game.Snake.Cells[0], Is.EqualTo(head + direction));
            }
            QueueMouse(position, false);
            yield return null;
            Assert.That(testMouse.leftButton.isPressed, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AndroidTouchDragQueuesConsecutiveTurnsWhileTouchIsHeld()
        {
            EnableUnfocusedSyntheticInput();
            testTouchscreen = InputSystem.AddDevice<Touchscreen>("ContinuousSwipeTestTouchscreen");
            testTouchscreen.MakeCurrent();
            InputSystem.EnableDevice(testTouchscreen);
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            Canvas.ForceUpdateCanvases();
            yield return null;
            Vector2 position = RectTransformUtility.WorldToScreenPoint(null, ui.BoardRect.position);
            float distance = Object.FindAnyObjectByType<SnakeInput>().SwipeThresholdPixels * 1.2f;
            QueueTouch(position, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(testTouchscreen.primaryTouch.press.isPressed, Is.True);
            position += Vector2.up * distance;
            QueueTouch(position, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            position += Vector2.left * distance;
            QueueTouch(position, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.That(testTouchscreen.primaryTouch.press.isPressed, Is.True);
            var head = game.Snake.Cells[0];
            StepWithoutLetter();
            StepWithoutLetter();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up + Vector2Int.left));
            QueueTouch(position, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(testTouchscreen.primaryTouch.press.isPressed, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private void AssertObstacleSafety(IEnumerable<Vector2Int> corridorCells = null)
        {
            var head = game.Snake.Cells[0];
            foreach (var cell in game.ObstacleCells)
            {
                Assert.That(game.Grid.Contains(cell), Is.True);
                CollectionAssert.DoesNotContain((ICollection)game.Snake.Cells, cell);
                Assert.That(game.Letters.Letters.ContainsKey(cell), Is.False);
            }
            foreach (var cell in corridorCells ?? game.ObstacleCells)
            {
                Assert.That(cell, Is.Not.EqualTo(game.Grid.Wrap(head + game.Snake.PlannedDirection)));
                Assert.That(cell, Is.Not.EqualTo(game.Grid.Wrap(head + game.Snake.PlannedDirection * 2)));
            }
        }

        private void CollectActualLetter(char letter)
        {
            // Keep the real obstacles in this fixture and navigate around them. A third
            // forward step is no longer guaranteed to be free on the denser starting map.
            if (!CanCollectInDirection(game.Snake.PlannedDirection))
                foreach (Vector2Int direction in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
                    if (direction != -game.Snake.Direction && CanCollectInDirection(direction))
                    {
                        game.SetDirection(direction);
                        break;
                    }
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(false), letter), Is.True);
            game.Step();
        }

        private bool CanCollectInDirection(Vector2Int direction)
        {
            Vector2Int destination = game.Snake.Cells[0] + direction;
            return game.Grid.IsFree(destination, game.Snake.Cells, null, game.ObstacleCells);
        }

        private void StepWithoutLetter()
        {
            // Synthetic gesture tests isolate input order from the obstacle route.
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
        }

        private void ArrangeSnakeFacingExistingObstacle()
        {
            // Only the test fixture repositions the model, avoiding a random route through other blockers.
            var blocked = new HashSet<Vector2Int>(game.ObstacleCells);
            foreach (var obstacle in blocked)
            {
                foreach (var direction in new[] { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down })
                {
                    var body = new List<Vector2Int>(4);
                    for (int i = 1; i <= 4; i++)
                    {
                        var cell = obstacle - direction * i;
                        if (!game.Grid.Contains(cell) || blocked.Contains(cell)) break;
                        body.Add(cell);
                    }
                    if (body.Count != 4) continue;
                    game.Snake.Reset(4);
                    var cells = game.Snake.Cells as List<Vector2Int>;
                    Assert.That(cells, Is.Not.Null);
                    cells.Clear();
                    cells.AddRange(body);
                    typeof(SnakeController).GetProperty("Direction", BindingFlags.Instance | BindingFlags.Public)
                        .SetValue(game.Snake, direction);
                    Assert.That(game.Snake.NextCell(false), Is.EqualTo(obstacle));
                    return;
                }
            }
            Assert.Fail("No valid four-segment fixture can face an existing blocker.");
        }

        private void EnableUnfocusedSyntheticInput()
        {
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousRunInBackground = Application.runInBackground;
            inputSettingsOverridden = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
        }

        private void QueueMouse(Vector2 position, bool held)
        {
            testMouse.MakeCurrent();
            InputSystem.QueueStateEvent(testMouse, new MouseState { position = position }.WithButton(MouseButton.Left, held));
        }

        private void QueueTouch(Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
        {
            testTouchscreen.MakeCurrent();
            InputSystem.QueueStateEvent(testTouchscreen, new TouchState { touchId = 1, position = position, phase = phase, pressure = .5f });
        }
    }
}
