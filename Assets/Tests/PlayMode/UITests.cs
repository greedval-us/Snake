using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class UITests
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
        private InputSettings.BackgroundBehavior previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;
        private bool previousRunInBackground;
        private bool inputSettingsOverridden;
        private readonly List<Mouse> disabledMice = new List<Mouse>();
        private Mouse previousCurrentMouse;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string testSave = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false, vibrationEnabled = false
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
            if (previousCurrentMouse != null && previousCurrentMouse.added)
                previousCurrentMouse.MakeCurrent();
            previousCurrentMouse = null;
            if (inputSettingsOverridden)
            {
                InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
                Application.runInBackground = previousRunInBackground;
                inputSettingsOverridden = false;
            }
            var active = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("UI test cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ActualMenuAndPauseButtonsNavigateAndPersistControl()
        {
            Click("MainMenu/Records");
            AssertVisible("Records");
            Click("Records/Back");
            AssertVisible("MainMenu");
            Click("MainMenu/Tutorial");
            AssertVisible("Tutorial");
            Click("Tutorial/Done");
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            AssertVisible("MainMenu");

            Click("MainMenu/Settings");
            AssertVisible("Settings");
            Click("Settings/Buttons");
            Assert.That(game.Settings.controlType, Is.EqualTo(1));
            Assert.That(new SaveManager().Data.controlType, Is.EqualTo(1));
            Click("Settings/Back");

            game.Settings.tutorialCompleted = false;
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Tutorial));
            AssertVisible("Tutorial");
            Click("Tutorial/Done");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(Find("GameHUD/Countdown").gameObject.activeInHierarchy, Is.False);
            Click("GameHUD/DirectionButtons/Right");
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Settings.tutorialCompleted, Is.True);
            AssertVisible("GameHUD/DirectionButtons");

            Click("GameHUD/PauseButton");
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            Click("Pause/Settings");
            AssertVisible("Settings");
            Click("Settings/Swipe");
            Click("Settings/Back");
            AssertVisible("Pause");
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            Click("Pause/Resume");
            game.AdvanceClock(1f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Click("GameHUD/PauseButton");
            Click("Pause/Restart");
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.CurrentIndex, Is.Zero);
            Click("GameHUD/PauseButton");
            Click("Pause/MainMenu");
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            AssertVisible("MainMenu");

            string[] names = { "Classic", "Levels" };
            GameMode[] modes = { GameMode.Classic, GameMode.Levels };
            for (int i = 0; i < modes.Length; i++)
            {
                ui.OpenModes();
                AssertVisible("Modes");
                Click("Modes/" + names[i]);
                if (modes[i] == GameMode.Levels)
                {
                    AssertVisible("Campaign");
                    Click("Campaign/Start");
                }
                game.SetDirection(Vector2Int.right);
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                Assert.That(game.Mode, Is.EqualTo(modes[i]));
                Click("GameHUD/PauseButton");
                Click("Pause/MainMenu");
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DirectionButtonsTurnSnakeInFourDirections()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            StartFreeClassic();
            string[] names = { "Up", "Left", "Down", "Right" };
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right };
            for (int i = 0; i < directions.Length; i++)
            {
                var head = game.Snake.Cells[0];
                Click("GameHUD/DirectionButtons/" + names[i]);
                game.Letters.Reset();
                game.Step();
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                Assert.That(game.Snake.Cells[0], Is.EqualTo(head + directions[i]));
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FirstDirectionStartsOnPressWithoutRepeatingOnRelease()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            var up = Find("GameHUD/DirectionButtons/Up").gameObject;
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            var head = game.Snake.Cells[0];
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.pointerDownHandler);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            game.Letters.Reset();
            game.Step();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up), "Turn must work while the button is still held.");
            Click("GameHUD/DirectionButtons/Left");
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.pointerUpHandler);
            up.GetComponent<Button>().onClick.Invoke();
            game.Letters.Reset();
            game.Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.left));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.left), "Release must not queue the earlier turn again.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SlidingAcrossThePadTurnsOncePerSectorWithoutLifting()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            Click("MainMenu/Play");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var pad = (RectTransform)Find("GameHUD/DirectionButtons");
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            RaycastPad(pad, pointer, Vector2.zero);
            var center = pointer.pointerCurrentRaycast.gameObject;
            Assert.That(center == null || center.GetComponentInParent<DirectionPress>() == null, Is.True);

            RaycastPad(pad, pointer, Vector2.up);
            var up = ExecuteEvents.GetEventHandler<IPointerDownHandler>(pointer.pointerCurrentRaycast.gameObject);
            Assert.That(up, Is.SameAs(pad.Find("Up").gameObject));
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.pointerDownHandler);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            game.Letters.Reset();
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.up));

            RaycastPad(pad, pointer, Vector2.left);
            var leftHit = pointer.pointerCurrentRaycast.gameObject;
            Assert.That(leftHit.GetComponentInParent<Button>().transform, Is.EqualTo(pad.Find("Left")));
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.dragHandler);
            game.Step();
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.left));
            game.SetDirection(Vector2Int.down);
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(up, pointer, ExecuteEvents.endDragHandler);
            game.Step();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Direction, Is.EqualTo(Vector2Int.down), "A drag inside the same sector must not enqueue another left turn.");
        }

        private static void RaycastPad(RectTransform pad, PointerEventData pointer, Vector2 direction)
        {
            Vector2 point = pad.rect.center + direction * (pad.rect.width * .35f);
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, pad.TransformPoint(point));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            pointer.pointerCurrentRaycast = hits.Count == 0 ? default : hits[0];
        }

        [UnityTest]
        public IEnumerator ThreeQuickArrowCornersSurviveSwitchToButtons()
        {
            game.Settings.controlType = 0;
            game.UpdateSettings();
            StartFreeClassic();
            yield return null;

            // Switch and press in the same frame: Update must not discard the latest corner.
            game.Settings.controlType = 1;
            game.UpdateSettings();
            var visibleHead = Object.FindAnyObjectByType<SnakeRibbon>().transform.Find("Head");
            var facingBeforeInput = visibleHead.localRotation;
            Vector3 positionBeforeInput = visibleHead.localPosition;
            Click("GameHUD/DirectionButtons/Up");
            Click("GameHUD/DirectionButtons/Left");
            Click("GameHUD/DirectionButtons/Down");
            Assert.That(Quaternion.Angle(visibleHead.localRotation, facingBeforeInput), Is.LessThan(.1f));
            Assert.That(Vector3.Distance(visibleHead.localPosition, positionBeforeInput), Is.LessThan(.0001f),
                "Queueing corners cannot displace the visible head between animation frames.");
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.left, Vector2Int.down };
            foreach (var direction in directions)
            {
                var head = game.Snake.Cells[0];
                yield return null;
                Assert.That(game.Snake.PlannedDirection, Is.EqualTo(direction),
                    "The control must register the next turn before its grid step.");
                Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
                game.Letters.Reset();
                game.Step();
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                Assert.That(game.Snake.Cells[0], Is.EqualTo(head + direction),
                    "Every quick arrow corner must reach a separate snake tick.");
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ArrowInputDoesNotLeakThroughPauseAndCountdown()
        {
            game.Settings.controlType = 1;
            game.UpdateSettings();
            StartFreeClassic();
            Click("GameHUD/DirectionButtons/Up");
            Click("GameHUD/DirectionButtons/Left");
            Click("GameHUD/DirectionButtons/Down");
            yield return null;
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Click("GameHUD/PauseButton");

            // Invoke callbacks directly to cover events already dispatched when the HUD hides.
            Find("GameHUD/DirectionButtons/Up").GetComponent<Button>().onClick.Invoke();
            Click("Pause/Resume");
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            Find("GameHUD/DirectionButtons/Left").GetComponent<Button>().onClick.Invoke();
            FinishCountdown();
            yield return null;

            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right),
                "Resuming must clear the turn that was cancelled by pausing.");
            var head = game.Snake.Cells[0];
            game.Letters.Reset();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.right),
                "Queued and overflow turns must clear on pause; countdown presses must be ignored.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MouseSwipesTurnSnakeInFourDirections()
        {
            previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            previousRunInBackground = Application.runInBackground;
            inputSettingsOverridden = true;
            // The automated runner can execute without a focused Game View. Keep only this
            // test's synthetic device events in the player loop, then restore the original settings.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            previousCurrentMouse = Mouse.current;
            // OS mouse events also call MakeCurrent. Isolate synthetic events during
            // this test, and restore every enabled native mouse during teardown.
            foreach (var device in InputSystem.devices)
            {
                if (!(device is Mouse mouse) || !mouse.enabled) continue;
                disabledMice.Add(mouse);
                InputSystem.DisableDevice(mouse);
            }
            testMouse = InputSystem.AddDevice<Mouse>("SnakeWordsTestMouse");
            testMouse.MakeCurrent();
            InputSystem.EnableDevice(testMouse);
            game.Settings.controlType = 0;
            game.UpdateSettings();
            StartFreeClassic();
            Canvas.ForceUpdateCanvases();
            yield return null;
            Vector2 start = RectTransformUtility.WorldToScreenPoint(null, ui.BoardRect.position);
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right };
            float distance = Mathf.Max(140, Mathf.Min(Screen.width, Screen.height) * .3f);
            foreach (var direction in directions)
            {
                var head = game.Snake.Cells[0];
                testMouse.MakeCurrent();
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = start }.WithButton(MouseButton.Left));
                yield return null;
                Assert.That(testMouse.leftButton.isPressed, Is.True, "Synthetic mouse press must reach the player loop.");
                Assert.That(Mouse.current, Is.SameAs(testMouse));
                Vector2 end = start + (Vector2)direction * distance;
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = end }.WithButton(MouseButton.Left));
                yield return null;
                Assert.That(game.Snake.PlannedDirection, Is.EqualTo(direction), "Swipe must queue a turn before the game tick.");
                game.Letters.Reset();
                game.Step();
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                Assert.That(game.Snake.Cells[0], Is.EqualTo(head + direction), "Swipe " + direction);
                InputSystem.QueueStateEvent(testMouse, new MouseState { position = end });
                yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }

        private Transform Find(string path)
        {
            var result = ui.transform.Find("SafeArea/" + path);
            Assert.That(result, Is.Not.Null, path);
            return result;
        }
        private void FinishCountdown()
        {
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            game.AdvanceClock(3f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
        }
        private void StartFreeClassic()
        {
            Click("MainMenu/Play");
            game.SetDirection(Vector2Int.right);
            // These fixtures test direction-button/swipe dispatch, using an open route.
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
        }
        private void Click(string path)
        {
            var button = Find(path).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, path);
            Assert.That(button.gameObject.activeInHierarchy, Is.True, path);
            Assert.That(button.interactable, Is.True, path);
            button.onClick.Invoke();
        }
        private void AssertVisible(string path) { Assert.That(Find(path).gameObject.activeInHierarchy, Is.True, path); }
    }
}
