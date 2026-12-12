using TMPro;
using UnityEngine;

namespace SnakeWords
{
    /// <summary>Serialized source pair keeps scene-authored captions live after a locale switch.</summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedCaption : MonoBehaviour
    {
        [SerializeField] private string russian;
        [SerializeField] private string english;
        [SerializeField] private TMP_Text target;
        private string rendered;

        public static void Bind(TMP_Text label, string value)
        {
            if (!L10n.TryGetPair(value, out var pair)) return;
            var binding = label.GetComponent<LocalizedCaption>();
            if (!binding) binding = label.gameObject.AddComponent<LocalizedCaption>();
            binding.target = label;
            binding.russian = pair.russian;
            binding.english = pair.english;
            binding.rendered = value;
            binding.Refresh();
        }

        private void OnEnable()
        {
            L10n.Changed -= Refresh;
            L10n.Changed += Refresh;
            Refresh();
        }
        private void OnDisable() { L10n.Changed -= Refresh; }
        private void Refresh()
        {
            if (!target || string.IsNullOrEmpty(russian)) return;
            // Dynamic statistics own their text once it differs from the authored placeholder.
            if (rendered != null && target.text != rendered) return;
            rendered = L10n.Tr(russian, english);
            target.text = rendered;
        }
    }
}
