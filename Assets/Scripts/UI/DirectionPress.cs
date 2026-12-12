using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class DirectionPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        private Action press;
        private Action<int, bool> setHeld;
        private Button button;
        private bool triggeredOnPress;
        private Coroutine releaseGuard;
        private int? heldPointer;
        private DirectionPress lastSector;

        public void Initialize(Action callback, Action<int, bool> onHoldChanged = null)
        {
            press = callback;
            setHeld = onHoldChanged;
            button = GetComponent<Button>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            // The pad steers on contact. Its release can arrive after the HUD has reopened for a new word.
            eventData.eligibleForClick = false;
            if (heldPointer.HasValue || !button || !button.IsInteractable()) return;
            if (releaseGuard != null) { StopCoroutine(releaseGuard); releaseGuard = null; }
            heldPointer = eventData.pointerId;
            lastSector = this;
            triggeredOnPress = true;
            press?.Invoke();
            if (heldPointer.HasValue) setHeld?.Invoke(eventData.pointerId, true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (heldPointer != eventData.pointerId) return;
            var hit = eventData.pointerCurrentRaycast.gameObject;
            var sector = hit ? hit.GetComponentInParent<DirectionPress>() : null;
            if (sector && (sector.transform.parent != transform.parent || !sector.button || !sector.button.IsInteractable()))
                sector = null;
            if (sector == lastSector) return;
            // Unity keeps sending the drag to the first button. Move its pressed tint with the finger.
            if (lastSector) lastSector.button.OnPointerUp(eventData);
            lastSector = sector;
            setHeld?.Invoke(eventData.pointerId, sector != null);
            if (sector)
            {
                sector.button.OnPointerDown(eventData);
                sector.press?.Invoke();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (heldPointer != eventData.pointerId) return;
            setHeld?.Invoke(eventData.pointerId, false);
            heldPointer = null;
            if (lastSector && lastSector != this) lastSector.button.OnPointerUp(eventData);
            lastSector = null;
            if (releaseGuard != null) StopCoroutine(releaseGuard);
            releaseGuard = StartCoroutine(ClearAfterPointerClick());
        }

        public bool ConsumePointerClick()
        {
            bool alreadyTriggered = triggeredOnPress;
            triggeredOnPress = false;
            return alreadyTriggered;
        }

        private IEnumerator ClearAfterPointerClick()
        {
            yield return null;
            triggeredOnPress = false;
            releaseGuard = null;
        }

        private void OnDisable()
        {
            if (heldPointer.HasValue) setHeld?.Invoke(heldPointer.Value, false);
            heldPointer = null;
            lastSector = null;
            if (releaseGuard != null) StopCoroutine(releaseGuard);
            releaseGuard = null;
            triggeredOnPress = false;
        }
    }
}
