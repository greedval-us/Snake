using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace SnakeWords
{
    [DefaultExecutionOrder(-100)]
    public sealed class SnakeInput : MonoBehaviour
    {
        // Logical pixels at 160 DPI. Devices without reliable DPI use the 540px reference size.
        [SerializeField, Range(8, 100)] private float swipeThreshold = 20f;
        private readonly SwipeGesture gesture = new SwipeGesture();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private readonly HashSet<int> heldPadPointers = new HashSet<int>();
        private GameManager game;
        private RectTransform boardRect;
        private Canvas boardCanvas;
        private Finger activeFinger;
        private bool mouseGesture;
        private bool swipeHeldOnBoard, keyboardHeld;
        private bool touchInputThisFrame;
        private bool enhancedTouchEnabled;
        private bool preservesTouchEvents;
        private bool previousEventMerging;
        private bool hasPendingTurn;
        private bool activeTouchOwnsPendingTurn;
        private Vector2Int pendingTurn;
        private float pendingTurnExpires;
        private int lastControlType;
        public event System.Action BackPressed;
        internal bool SpeedHeld => isActiveAndEnabled && game != null && game.State == GameState.Playing &&
            (keyboardHeld || (game.Settings.controlType == 1 ? heldPadPointers.Count > 0 : swipeHeldOnBoard));

        public float SwipeThresholdPixels => CalculateSwipeThresholdPixels(swipeThreshold, Screen.dpi,
            new Vector2(Screen.width, Screen.height));

        public static float CalculateSwipeThresholdPixels(float logicalPixels, float dpi, Vector2 screenSize)
        {
            if (float.IsNaN(logicalPixels) || float.IsInfinity(logicalPixels)) logicalPixels = 20f;
            float scale;
            if (!float.IsNaN(dpi) && !float.IsInfinity(dpi) && dpi >= 72f && dpi <= 960f)
                scale = Mathf.Clamp(dpi / 160f, .5f, 6f);
            else
            {
                float shortSide = Mathf.Min(screenSize.x, screenSize.y);
                scale = shortSide > 0f && !float.IsNaN(shortSide) && !float.IsInfinity(shortSide)
                    ? Mathf.Clamp(shortSide / 540f, .5f, 4f) : 1f;
            }
            return Mathf.Clamp(logicalPixels, 8f, 100f) * scale;
        }

        public void Initialize(GameManager manager, RectTransform area)
        {
            if (game != null) game.Changed -= RefreshTouchEventMerging;
            game = manager;
            boardRect = area;
            boardCanvas = area ? area.GetComponentInParent<Canvas>() : null;
            lastControlType = game.Settings.controlType;
            ResetGesture();
            if (isActiveAndEnabled) game.Changed += RefreshTouchEventMerging;
            RefreshTouchEventMerging();
        }

        public void ResetGesture()
        {
            gesture.Reset();
            activeFinger = null;
            mouseGesture = false;
            swipeHeldOnBoard = keyboardHeld = false;
            heldPadPointers.Clear();
            hasPendingTurn = false;
            activeTouchOwnsPendingTurn = false;
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            enhancedTouchEnabled = true;
            EnhancedTouch.onFingerDown += HandleFingerDown;
            EnhancedTouch.onFingerMove += HandleFingerMove;
            EnhancedTouch.onFingerUp += HandleFingerUp;
            if (game != null)
            {
                game.Changed -= RefreshTouchEventMerging;
                game.Changed += RefreshTouchEventMerging;
            }
            RefreshTouchEventMerging();
        }

        private void OnDisable()
        {
            EnhancedTouch.onFingerDown -= HandleFingerDown;
            EnhancedTouch.onFingerMove -= HandleFingerMove;
            EnhancedTouch.onFingerUp -= HandleFingerUp;
            if (game != null) game.Changed -= RefreshTouchEventMerging;
            RestoreEventMerging();
            if (enhancedTouchEnabled) EnhancedTouchSupport.Disable();
            enhancedTouchEnabled = false;
            ResetGesture();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) ResetGesture(); }
        private void OnApplicationPause(bool paused) { if (paused) ResetGesture(); }

        private void Update()
        {
            bool receivedTouch = touchInputThisFrame;
            touchInputThisFrame = false;
            if (game == null) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                BackPressed?.Invoke();
            if (!CanSteer) { ResetGesture(); return; }
            SynchronizeControlType();
            if (keyboard != null)
            {
                ReadDirectionKeys(keyboard.upArrowKey, keyboard.wKey, Vector2Int.up);
                ReadDirectionKeys(keyboard.downArrowKey, keyboard.sKey, Vector2Int.down);
                ReadDirectionKeys(keyboard.leftArrowKey, keyboard.aKey, Vector2Int.left);
                ReadDirectionKeys(keyboard.rightArrowKey, keyboard.dKey, Vector2Int.right);
                keyboardHeld &= keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed ||
                    keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed ||
                    keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed || keyboard.dKey.isPressed;
            }
            else keyboardHeld = false;
            RetryPendingTurn();
            if (game.Settings.controlType != 0) return;
            // Touch callbacks handle every sample, including multiple corners delivered in one frame.
            // Ignore mouse emulation while any finger is touching the screen.
            if (receivedTouch || activeFinger != null || EnhancedTouch.activeTouches.Count > 0) return;
            var mouse = Mouse.current;
            if (mouse != null)
                HandlePointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame,
                    mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame);
        }

        private bool CanSteer => game != null && (game.State == GameState.Ready || game.State == GameState.Playing);
        private bool CanSwipe => CanSteer && game.Settings.controlType == 0;

        private void ReadDirectionKeys(UnityEngine.InputSystem.Controls.KeyControl arrow,
            UnityEngine.InputSystem.Controls.KeyControl alternate, Vector2Int direction)
        {
            if (!arrow.wasPressedThisFrame && !alternate.wasPressedThisFrame) return;
            SubmitDirection(direction);
            keyboardHeld = true;
        }

        public void SetPadHeld(int pointerId, bool held)
        {
            if (held && CanSteer && game.Settings.controlType == 1)
            {
                SynchronizeControlType();
                heldPadPointers.Add(pointerId);
            }
            else heldPadPointers.Remove(pointerId);
        }

        private void SynchronizeControlType()
        {
            if (game.Settings.controlType == lastControlType) return;
            lastControlType = game.Settings.controlType;
            ResetGesture();
        }

        private void RefreshTouchEventMerging()
        {
            if (game != null) SynchronizeControlType();
            if (!isActiveAndEnabled || !CanSwipe) { RestoreEventMerging(); return; }
            if (preservesTouchEvents) return;
            // Touchscreen merges adjacent Moved events before EnhancedTouch sees them.
            // Preserve the drawn corners during swipe gameplay, then restore the app's setting.
            previousEventMerging = InputSystem.settings.disableRedundantEventsMerging;
            preservesTouchEvents = true;
            InputSystem.settings.disableRedundantEventsMerging = true;
        }

        private void RestoreEventMerging()
        {
            if (!preservesTouchEvents) return;
            preservesTouchEvents = false;
            InputSystem.settings.disableRedundantEventsMerging = previousEventMerging;
        }

        private void HandleFingerDown(Finger finger)
        {
            touchInputThisFrame = true;
            if (!CanSwipe || activeFinger != null) return;
            SynchronizeControlType();
            // A real touch takes ownership from any emulated or previously held mouse drag.
            mouseGesture = false;
            swipeHeldOnBoard = false;
            gesture.Reset();
            if (!CanBeginGesture(finger.screenPosition)) return;
            activeFinger = finger;
            swipeHeldOnBoard = true;
            gesture.Begin(finger.screenPosition);
        }

        private void HandleFingerMove(Finger finger)
        {
            touchInputThisFrame = true;
            if (finger != activeFinger) return;
            if (!CanSwipe) { ResetGesture(); return; }
            swipeHeldOnBoard = IsOnBoard(finger.screenPosition);
            ProcessPosition(finger.screenPosition, false);
        }

        private void HandleFingerUp(Finger finger)
        {
            touchInputThisFrame = true;
            if (finger != activeFinger) return;
            if (CanSwipe && finger.lastTouch.phase != UnityEngine.InputSystem.TouchPhase.Canceled)
                ProcessPosition(finger.screenPosition, true);
            else
            {
                gesture.Reset();
                if (!CanSwipe || activeTouchOwnsPendingTurn) hasPendingTurn = false;
            }
            activeTouchOwnsPendingTurn = false;
            activeFinger = null;
            swipeHeldOnBoard = false;
        }

        private void HandlePointer(Vector2 position, bool pressed, bool held, bool released)
        {
            if (!CanSwipe) { ResetGesture(); return; }
            if (pressed)
            {
                mouseGesture = CanBeginGesture(position);
                if (mouseGesture) gesture.Begin(position);
            }
            if (!mouseGesture) return;
            swipeHeldOnBoard = held && !released && IsOnBoard(position);
            if (held || released) ProcessPosition(position, released);
            if (released) mouseGesture = false;
        }

        private bool IsOnBoard(Vector2 position)
        {
            if (!boardRect || !boardRect.gameObject.activeInHierarchy) return false;
            Camera camera = boardCanvas && boardCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? boardCanvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(boardRect, position, camera);
        }

        private bool CanBeginGesture(Vector2 position)
        {
            if (!IsOnBoard(position)) return false;
            var events = EventSystem.current;
            if (!events) return true;
            // Query this position now: IsPointerOverGameObject can describe the previous UI frame.
            uiHits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = position }, uiHits);
            foreach (var hit in uiHits)
                if (hit.module is GraphicRaycaster) return false;
            return true;
        }

        private void ProcessPosition(Vector2 position, bool released)
        {
            if (gesture.Move(position, SwipeThresholdPixels, released, out var direction))
                QueueDirection(direction, activeFinger != null);
        }

        public void SubmitDirection(Vector2Int direction) => QueueDirection(direction, false);

        private void QueueDirection(Vector2Int direction, bool fromActiveTouch)
        {
            if (!isActiveAndEnabled || !CanSteer) return;
            if (direction != Vector2Int.up && direction != Vector2Int.down
                && direction != Vector2Int.left && direction != Vector2Int.right) return;
            // A UI press can arrive before Update notices the newly selected control mode.
            // Clear the old gesture now, before accepting the first turn in the new mode.
            SynchronizeControlType();
            if (game.State == GameState.Ready)
            {
                game.SetDirection(direction);
                return;
            }
            var snake = game.Snake;
            if (direction == -snake.LastQueuedDirection || direction == snake.LastQueuedDirection)
            {
                hasPendingTurn = false;
                return;
            }
            if (snake.HasRoomForTurn)
            {
                game.SetDirection(direction);
                hasPendingTurn = false;
                return;
            }
            // Keep only the newest intent for at most one tick. A long input backlog is unsafe.
            if (hasPendingTurn && pendingTurn == direction)
            {
                // Another input can confirm the same turn while the original finger is down.
                activeTouchOwnsPendingTurn &= fromActiveTouch;
                return;
            }
            pendingTurn = direction;
            activeTouchOwnsPendingTurn = fromActiveTouch;
            pendingTurnExpires = Time.unscaledTime + Mathf.Clamp(game.ActiveTickInterval + .05f, .15f, .4f);
            hasPendingTurn = true;
        }

        private void RetryPendingTurn()
        {
            if (!hasPendingTurn) return;
            if (Time.unscaledTime > pendingTurnExpires) { hasPendingTurn = false; return; }
            if (game.Snake.HasRoomForTurn) SubmitDirection(pendingTurn);
        }
    }

    /// <summary>Recognizes independent axis-aligned segments of a continuous pointer gesture.</summary>
    public sealed class SwipeGesture
    {
        private Vector2 anchor;
        public bool IsTracking { get; private set; }

        public void Begin(Vector2 position) { anchor = position; IsTracking = true; }
        public void Reset() => IsTracking = false;

        public bool Move(Vector2 position, float threshold, bool released, out Vector2Int direction)
        {
            direction = Vector2Int.zero;
            if (!IsTracking) return false;
            Vector2 delta = position - anchor;
            float x = Mathf.Abs(delta.x);
            float y = Mathf.Abs(delta.y);
            float requiredDistance = threshold * (released ? .6f : 1f);
            bool recognized = Mathf.Max(x, y) >= requiredDistance && Mathf.Max(x, y) >= Mathf.Min(x, y) * 1.35f;
            if (recognized)
            {
                direction = x > y ? (delta.x > 0 ? Vector2Int.right : Vector2Int.left)
                    : (delta.y > 0 ? Vector2Int.up : Vector2Int.down);
                anchor = position;
            }
            if (released) Reset();
            return recognized;
        }
    }
}
