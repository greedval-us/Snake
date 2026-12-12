using UnityEngine;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaController : MonoBehaviour
    {
        // Keep the portrait composition on tablets and in a wide Game view.
        private const float MaxContentAspect = 3f / 4f;
        private RectTransform rect;
        private Rect previousSafeArea;
        private Vector2Int previousScreenSize;

        private void Awake() { rect = GetComponent<RectTransform>(); Apply(); }
        private void OnEnable() { if (!rect) rect = GetComponent<RectTransform>(); Apply(); }
        private void Update()
        {
            if (previousSafeArea != Screen.safeArea || previousScreenSize.x != Screen.width || previousScreenSize.y != Screen.height) Apply();
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            previousSafeArea = Screen.safeArea;
            previousScreenSize = new Vector2Int(Screen.width, Screen.height);
            float inset = Mathf.Max(0f, (previousSafeArea.width - previousSafeArea.height * MaxContentAspect) * .5f);
            rect.anchorMin = new Vector2((previousSafeArea.xMin + inset) / Screen.width, previousSafeArea.yMin / Screen.height);
            rect.anchorMax = new Vector2((previousSafeArea.xMax - inset) / Screen.width, previousSafeArea.yMax / Screen.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
