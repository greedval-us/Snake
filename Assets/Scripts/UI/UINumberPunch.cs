using UnityEngine;

namespace SnakeWords
{
    [DisallowMultipleComponent]
    public sealed class UINumberPunch : MonoBehaviour
    {
        [SerializeField] private float duration = .22f;
        [SerializeField] private float amplitude = .075f;
        private Vector3 restScale;
        private float elapsed;
        private bool initialized, punching;

        private void OnEnable()
        {
            restScale = transform.localScale;
            initialized = true;
            punching = false;
        }

        public void Punch()
        {
            if (!isActiveAndEnabled) return;
            if (!initialized) { restScale = transform.localScale; initialized = true; }
            elapsed = 0f;
            punching = true;
        }

        private void Update()
        {
            if (!punching) return;
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float bump = Mathf.Sin(progress * Mathf.PI) * Mathf.Pow(1f - progress, .5f);
            transform.localScale = restScale * (1f + amplitude * bump);
            if (progress >= 1f) Restore();
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            punching = false;
            if (initialized) transform.localScale = restScale;
        }
    }
}
