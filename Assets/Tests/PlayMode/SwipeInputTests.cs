using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class SwipeInputTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private bool hadSave;
        private bool hadBackup;
        private string previousSave;
        private string previousBackup;
        private GameManager game;
        private GameUI ui;
        private SnakeInput input;
        private Touchscreen touchscreen;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private bool previousRunInBackground;
        private bool mergingBeforeGameplay;
        private readonly List<InputDevice> disabledDevices = new List<InputDevice>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string testSave = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, controlType = 0, wrapWalls = true
            });
            PlayerPrefs.SetString(SaveKey, testSave);
            PlayerPrefs.SetString(BackupKey, testSave);
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousRunInBackground = Application.runInBackground;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            foreach (var device in InputSystem.devices)
            {
                if (!device.enabled || (!(device is Mouse) && !(device is Touchscreen))) continue;
                disabledDevices.Add(device);
                InputSystem.DisableDevice(device);
            }
            touchscreen = InputSystem.AddDevice<Touchscreen>("SwipeRegressionTouchscreen");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            ui = Object.FindAnyObjectByType<GameUI>();
            input = Object.FindAnyObjectByType<SnakeInput>();
            Assert.That(game, Is.Not.Null);
            Assert.That(input, Is.Not.Null);
            game.enabled = false;
            mergingBeforeGameplay = InputSystem.settings.disableRedundantEventsMerging;
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (touchscreen != null) InputSystem.RemoveDevice(touchscreen);
            foreach (var device in disabledDevices)
                if (device.added) InputSystem.EnableDevice(device);
            disabledDevices.Clear();
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            Application.runInBackground = previousRunInBackground;
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Swipe input test cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator FirstSwipeStartsTheRunAndKeepsTheNextCornerOfTheSameGesture()
        {
            game.Restart();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Vector2 start = Center;
            float distance = input.SwipeThresholdPixels * 1.1f;
            Touch(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(1, start + Vector2.up * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            Touch(1, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            Touch(1, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Vector2Int head = game.Snake.Cells[0];
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.up));
            Step();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up + Vector2Int.left));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HeldTouchOnPadTurnsTheVisibleHeadBeforeTheNextGridStep()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Vector2 up = PadPoint(Vector2.up);
            var ribbon = Object.FindAnyObjectByType<SnakeRibbon>();
            var head = ribbon.transform.Find("Head");
            Vector2Int initialCell = game.Snake.Cells[0];
            float initialY = head.localPosition.y;
            float normalInterval = game.ActiveTickInterval;

            Touch(1, up, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval * .5f));
            for (int frame = 0; frame < 4 && head.localPosition.y <= initialY; frame++)
                yield return null;
            Assert.That(head.localPosition.y, Is.GreaterThan(initialY));
            Assert.That(Vector3.Dot(head.right, Vector3.up), Is.GreaterThan(0f),
                "The painted head must start steering while the pad is held, before the logical tick.");
            Assert.That(game.Snake.Cells[0], Is.EqualTo(initialCell));
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.AdvanceClock(normalInterval * .51f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(initialCell + Vector2Int.up));
            Touch(1, up, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));
        }

        [UnityTest]
        public IEnumerator BoardHoldDoublesTravelButKeepsCellPhaseAndTimedModeClock()
        {
            game.StartGame(GameMode.Timed);
            game.SetDirection(Vector2Int.right);
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            var head = game.Snake.Cells[0];
            float normalInterval = game.ActiveTickInterval;
            float initialTime = game.TimeRemaining;
            game.AdvanceClock(normalInterval * .25f);
            Touch(1, Center, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval * .5f));
            Assert.That(game.MovementProgress, Is.EqualTo(.25f).Within(.0001f));
            game.AdvanceClock(normalInterval * .25f);
            Assert.That(game.MovementProgress, Is.EqualTo(.75f).Within(.0001f));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            game.AdvanceClock(normalInterval * .13f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.right));
            Assert.That(game.TimeRemaining, Is.EqualTo(initialTime - normalInterval * .63f).Within(.0001f));

            float phaseAtRelease = game.MovementProgress;
            Touch(1, Center, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));
            Assert.That(game.MovementProgress, Is.EqualTo(phaseAtRelease).Within(.0001f));
            game.AdvanceClock(normalInterval * .5f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.right));
            game.AdvanceClock(normalInterval * .5f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.right * 2));
        }

        [UnityTest]
        public IEnumerator NextWordRequiresAFreshSwipeAndReleasesSpeedOnCancelOrPause()
        {
            Vector2 start = Center;
            Vector2 turn = start + Vector2.up * input.SwipeThresholdPixels * 1.1f;
            Touch(4, start, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            CompleteWordAndContinue();
            Touch(4, turn, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Touch(4, turn, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;

            float normalInterval = game.ActiveTickInterval;
            Touch(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            game.AdvanceClock(1f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.MovementProgress, Is.Zero);
            Touch(1, turn, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval * .5f));
            Touch(2, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(2, start, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval * .5f));
            Touch(1, turn, UnityEngine.InputSystem.TouchPhase.Canceled);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));

            Touch(3, start, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval * .5f));
            game.Pause();
            game.Resume();
            game.AdvanceClock(1f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));
            Touch(3, start, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CleanShortReleaseTurnsAndDiagonalReleaseDoesNot()
        {
            Vector2 start = Center;
            float distance = input.SwipeThresholdPixels;
            Touch(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(1, start + Vector2.up * (distance * .65f), UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            game.Snake.Reset(4);
            Touch(2, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(2, start + new Vector2(distance * 1.2f, distance * 1.15f), UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right), "A diagonal release needs a clear dominant axis.");
        }

        [UnityTest]
        public IEnumerator SeveralMovedSamplesForAHeldTouchKeepBothCorners()
        {
            Vector2 start = Center;
            float distance = input.SwipeThresholdPixels * 1.1f;
            Touch(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Touch(1, start + Vector2.up * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            Touch(1, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            Touch(1, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Assert.That(game.Snake.LastQueuedDirection, Is.EqualTo(Vector2Int.left));
            Step();
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.left));
        }

        [UnityTest]
        public IEnumerator PressOnAnOverlayOrOutsideBoardNeverStartsASwipe()
        {
            float normalInterval = game.ActiveTickInterval;
            var blocker = new GameObject("Swipe test UI blocker", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = blocker.GetComponent<RectTransform>();
            rect.SetParent(ui.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(1000, 1000);
            rect.position = ui.BoardRect.position;
            blocker.GetComponent<Image>().raycastTarget = true;
            Canvas.ForceUpdateCanvases();
            Touch(1, Center, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));
            Touch(1, Center + Vector2.up * input.SwipeThresholdPixels * 2f, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Object.Destroy(blocker);
            yield return null;
            Touch(2, new Vector2(-10, -10), UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.EqualTo(normalInterval));
            Touch(2, Center + Vector2.up * input.SwipeThresholdPixels * 2f, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
        }

        [UnityTest]
        public IEnumerator ASecondFingerAndCanceledReleaseCannotSteerTheFirstGesture()
        {
            Vector2 start = Center;
            float distance = input.SwipeThresholdPixels * 1.1f;
            Touch(1, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(2, start, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(2, start + Vector2.up * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Touch(1, start + Vector2.up * distance, UnityEngine.InputSystem.TouchPhase.Moved);
            Touch(2, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Ended);
            Touch(1, start + (Vector2.up + Vector2.left) * distance, UnityEngine.InputSystem.TouchPhase.Canceled);
            yield return null;
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.up));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up), "Canceled motion must not add a left turn.");
        }

        [UnityTest]
        public IEnumerator AThirdQuickCornerWaitsForTheNextFreeQueueSlot()
        {
            DrawThreeCorners();
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.up));
            yield return null;
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.left));
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.down));
        }

        [UnityTest]
        public IEnumerator CancelingANewTouchPreservesTheCompletedSwipesLastCorner()
        {
            Vector2 position = Center;
            Touch(1, position, UnityEngine.InputSystem.TouchPhase.Began);
            foreach (var direction in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down })
            {
                position += (Vector2)direction * input.SwipeThresholdPixels * 1.1f;
                Touch(1, position, UnityEngine.InputSystem.TouchPhase.Moved);
            }
            Touch(1, position, UnityEngine.InputSystem.TouchPhase.Ended);
            Touch(2, Center, UnityEngine.InputSystem.TouchPhase.Began);
            Touch(2, Center, UnityEngine.InputSystem.TouchPhase.Canceled);
            yield return null;

            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.up));
            yield return null;
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.left));
            Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.down));
        }

        [UnityTest]
        public IEnumerator CancelingATouchDiscardsItsUncommittedThirdCorner()
        {
            Vector2 position = Center;
            Touch(1, position, UnityEngine.InputSystem.TouchPhase.Began);
            foreach (var direction in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down })
            {
                position += (Vector2)direction * input.SwipeThresholdPixels * 1.1f;
                Touch(1, position, UnityEngine.InputSystem.TouchPhase.Moved);
            }
            Touch(1, position, UnityEngine.InputSystem.TouchPhase.Canceled);
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Assert.That(game.Snake.LastQueuedDirection, Is.EqualTo(Vector2Int.left), "Cancel must retain both committed corners.");
            Step();
            yield return null;
            Step();
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.left));
        }

        [UnityTest]
        public IEnumerator EventMergingSettingIsRestoredOutsideSwipeGameplay()
        {
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.True);
            game.Settings.controlType = 1;
            game.UpdateSettings();
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.EqualTo(mergingBeforeGameplay));
            game.Settings.controlType = 0;
            game.UpdateSettings();
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.True);
            input.enabled = false;
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.EqualTo(mergingBeforeGameplay));
            input.enabled = true;
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.True);
            game.Pause();
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.EqualTo(mergingBeforeGameplay));
            game.Resume();
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.EqualTo(mergingBeforeGameplay));
            game.AdvanceClock(1f);
            Assert.That(InputSystem.settings.disableRedundantEventsMerging, Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AStaleThirdCornerExpiresInsteadOfExecutingAfterAStall()
        {
            DrawThreeCorners();
            yield return new WaitForSecondsRealtime(.5f);
            Step();
            yield return null;
            Step();
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.left));
        }

        [UnityTest]
        public IEnumerator PauseCountdownFocusAndControlChangesRequireANewPress()
        {
            Vector2 start = Center;
            Pointer(start, true, true, false);
            game.Pause();
            game.Resume();
            Pointer(start + Vector2.up * 200, false, true, false);
            game.AdvanceClock(1f);
            Pointer(start + Vector2.up * 200, false, true, false);
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Pointer(start, true, true, false);
            InvokeInput("OnApplicationFocus", false);
            Pointer(start + Vector2.up * 200, false, true, false);
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Pointer(start, true, true, false);
            game.Settings.controlType = 1;
            yield return null;
            game.Settings.controlType = 0;
            yield return null;
            Pointer(start + Vector2.up * 200, false, true, false);
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Pointer(start, true, true, false);
            Pointer(start + Vector2.up * input.SwipeThresholdPixels * 1.1f, false, true, false);
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
        }

        [UnityTest]
        public IEnumerator NextWordWaitsForANewPadPressAndStartsOnPointerDown()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Vector2 right = PadPoint(Vector2.right);
            float normalInterval = game.ActiveTickInterval;
            Touch(1, right, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.ActiveTickInterval, Is.LessThan(normalInterval));
            CompleteWordAndContinue();
            Vector2Int head = game.Snake.Cells[0];
            yield return null;
            game.AdvanceClock(5f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Touch(1, right, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Vector2 up = PadPoint(Vector2.up);
            Touch(2, up, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Touch(2, up, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return null;
        }

        private void CompleteWordAndContinue()
        {
            foreach (char letter in game.TargetWord)
            {
                game.Letters.Reset();
                ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
                Assert.That(game.Letters.AddAt(game.Snake.NextCell(true), letter), Is.True);
                game.Step();
            }
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
        }

        private Vector2 Center => RectTransformUtility.WorldToScreenPoint(null, ui.BoardRect.position);

        private Vector2 PadPoint(Vector2 direction)
        {
            var pad = (RectTransform)ui.transform.Find("SafeArea/GameHUD/DirectionButtons");
            return RectTransformUtility.WorldToScreenPoint(null,
                pad.TransformPoint(pad.rect.center + direction * pad.rect.width * .35f));
        }

        private void Touch(int id, Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
        {
            touchscreen.MakeCurrent();
            InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, position = position, phase = phase, pressure = .5f });
        }

        private void DrawThreeCorners()
        {
            Vector2 position = Center;
            Pointer(position, true, true, false);
            foreach (var direction in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down })
            {
                position += (Vector2)direction * input.SwipeThresholdPixels * 1.1f;
                Pointer(position, false, true, false);
            }
            Pointer(position, false, false, true);
        }

        private void Pointer(Vector2 position, bool pressed, bool held, bool released) => InvokeInput("HandlePointer", position, pressed, held, released);

        private void InvokeInput(string method, params object[] arguments)
        {
            typeof(SnakeInput).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(input, arguments);
        }

        private void Step()
        {
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
        }
    }
}
