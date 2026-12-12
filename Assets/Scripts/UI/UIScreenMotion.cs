using UnityEngine;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIScreenMotion : MonoBehaviour
    {
        [SerializeField] private float duration = .24f;
        [SerializeField] private float rise = 10f;
        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 restPosition;
        private float restAlpha, elapsed;
        private bool initialized, revealing;

        public void Configure(float seconds = .24f, float verticalTravel = 10f)
        {
            Restore();
            duration = Mathf.Max(.01f, seconds);
            rise = Mathf.Max(0f, verticalTravel);
            Capture();
            if (Application.isPlaying && isActiveAndEnabled) Begin();
        }

        private void Capture()
        {
            rect = GetComponent<RectTransform>();
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            restPosition = rect.anchoredPosition;
            restAlpha = group.alpha;
            initialized = true;
        }

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (!initialized) Capture();
            Begin();
        }

        private void Begin()
        {
            elapsed = 0f;
            revealing = true;
            Apply(0f);
        }

        private void Update()
        {
            if (!revealing) return;
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            Apply(progress);
            if (progress >= 1f) Restore();
        }

        private void Apply(float progress)
        {
            float settled = 1f - Mathf.Pow(1f - progress, 3f);
            rect.anchoredPosition = restPosition + Vector2.down * (rise * (1f - settled));
            group.alpha = restAlpha * Mathf.Lerp(.35f, 1f, settled);
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            revealing = false;
            if (!initialized) return;
            if (rect != null) rect.anchoredPosition = restPosition;
            if (group != null) group.alpha = restAlpha;
        }
    }
}
