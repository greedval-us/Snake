using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SnakeWords
{
    /// <summary>
    /// Animates only the painted face and its direct children. The Button's layout and raycast
    /// rectangle stay fixed, and ScrollRect keeps ownership of drag events.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] UnityEngine.UI.Button button;
        [SerializeField] UnityEngine.UI.Shadow shadow;
        UIShadedSurface surface;
        RectTransform[] children;
        Vector2[] childOrigins;
        Vector2 childOffset;
        Vector2 shadowOrigin;
        PointerEventData pressedPointer;
        Vector2 pressPosition;
        bool held, hovered, selected, configured;
        float amount, velocity;

        public static UIButtonFeedback Apply(UnityEngine.UI.Button button, UnityEngine.UI.Shadow shadow = null)
        {
            if (button == null) return null;
            var feedback = button.GetComponent<UIButtonFeedback>();
            if (feedback == null) feedback = button.gameObject.AddComponent<UIButtonFeedback>();
            feedback.Configure(button, shadow);
            return feedback;
        }

        public void Configure(UnityEngine.UI.Button target, UnityEngine.UI.Shadow faceShadow = null)
        {
            RestoreVisuals();
            button = target != null ? target : GetComponent<UnityEngine.UI.Button>();
            shadow = faceShadow != null ? faceShadow : GetComponent<UnityEngine.UI.Shadow>();
            var image = button != null ? button.targetGraphic as UnityEngine.UI.Image : null;
            if (image == null) image = GetComponent<UnityEngine.UI.Image>();
            surface = image != null ? image.GetComponent<UIShadedSurface>() : null;
            if (surface == null && image != null) surface = UIShadedSurface.Apply(image);
            int count = transform.childCount;
            children = new RectTransform[count];
            childOrigins = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                children[i] = transform.GetChild(i) as RectTransform;
                if (children[i] != null) childOrigins[i] = children[i].anchoredPosition;
            }
            shadowOrigin = shadow != null ? shadow.effectDistance : Vector2.zero;
            configured = true;
            ResetFeedback();
        }

        public void SetShadowRestDistance(Vector2 distance)
        {
            shadowOrigin = distance;
            ApplyVisuals();
        }

        void Awake()
        {
            if (!configured) Configure(button, shadow);
        }

        void Update()
        {
            if (!CanInteract())
            {
                if (held || hovered || selected || amount != 0 || velocity != 0) ResetFeedback();
                return;
            }
            if (held && pressedPointer != null)
            {
                int threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 10;
                if (pressedPointer.dragging || (pressedPointer.position - pressPosition).sqrMagnitude > threshold * threshold)
                {
                    held = hovered = selected = false;
                    pressedPointer = null;
                }
            }
            float target = held ? 1 : (hovered || selected ? -.2f : 0);
            if (Mathf.Abs(amount - target) < .0005f && Mathf.Abs(velocity) < .004f)
            {
                if (amount != target || velocity != 0)
                {
                    amount = target; velocity = 0; ApplyVisuals();
                }
                return;
            }
            // Small fixed substeps keep a lightly damped spring stable after a slow UI frame.
            float remaining = Mathf.Min(Time.unscaledDeltaTime, .05f);
            while (remaining > 0)
            {
                float step = Mathf.Min(remaining, .01f);
                velocity += ((target - amount) * 784f - velocity * 43.68f) * step;
                amount += velocity * step;
                remaining -= step;
            }
            ApplyVisuals();
        }

        bool CanInteract()
        {
            return button != null && button.IsActive() && button.IsInteractable();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left || !CanInteract() || held) return;
            held = hovered = true;
            pressedPointer = eventData;
            pressPosition = eventData.position;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
            if (pressedPointer != null && pressedPointer.pointerId != eventData.pointerId) return;
            held = false;
            pressedPointer = null;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (CanInteract() && (eventData == null || !eventData.dragging)) hovered = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            if (pressedPointer != null && eventData != null && pressedPointer.pointerId != eventData.pointerId) return;
            held = false;
            pressedPointer = null;
        }

        public void OnSelect(BaseEventData eventData) { selected = CanInteract(); }
        public void OnDeselect(BaseEventData eventData) { selected = false; }

        void ApplyVisuals()
        {
            if (surface != null) surface.SetFeedback(amount);
            MoveChildren(Vector2.down * (amount * 3f));
            if (shadow != null) shadow.effectDistance = shadowOrigin * (1 - Mathf.Clamp01(amount) * .58f);
        }

        void MoveChildren(Vector2 offset)
        {
            if (children == null || childOffset == offset) return;
            for (int i = 0; i < children.Length; i++)
            {
                var child = children[i];
                if (child == null) continue;
                // A screen can reposition its content while this button is highlighted or held.
                if (child.anchoredPosition != childOrigins[i] + childOffset)
                    childOrigins[i] = child.anchoredPosition;
                child.anchoredPosition = childOrigins[i] + offset;
            }
            childOffset = offset;
        }

        void RestoreVisuals()
        {
            if (surface != null) surface.SetFeedback(0);
            MoveChildren(Vector2.zero);
            if (shadow != null && configured) shadow.effectDistance = shadowOrigin;
        }

        void ResetFeedback()
        {
            held = hovered = selected = false;
            pressedPointer = null;
            amount = velocity = 0;
            RestoreVisuals();
        }

        void OnDisable() { ResetFeedback(); }
    }
}
