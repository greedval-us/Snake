using TMPro;
using UnityEngine;

namespace SnakeWords
{
    public sealed class LetterItem : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer tile;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private NeonArt art;
        [SerializeField] private Sprite keycapShape;
        [SerializeField] private SpriteRenderer face;
        [SerializeField] private SpriteRenderer contactShadow;
        private Vector3 tileRestPosition, labelRestPosition, faceRestPosition;
        private bool depthInitialized;
        private float cellScale;
        private float spawnElapsed;
        private float pulseElapsed;
        private bool requiredLetter;
        private bool animationPaused;
        private Color keycapBorder = new Color32(131, 167, 197, 255);
        private Color keycapFace = new Color32(241, 248, 251, 255);
        public char Letter { get; private set; }

        private void Awake()
        {
            if (art == null) art = Resources.Load<NeonArt>("NeonArt");
            EnsureDepth();
        }

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            art = Resources.Load<NeonArt>("NeonArt");
            keycapShape = sprite;
            tile = new GameObject("LetterFrame").AddComponent<SpriteRenderer>();
            tile.transform.SetParent(transform, false);
            tile.sortingOrder = 4;
            tile.sprite = keycapShape != null ? keycapShape : art != null ? art.LetterDecoy : null;
            tile.color = keycapShape != null ? (Color)new Color32(131, 167, 197, 255) : Color.white;
            var textObject = new GameObject("Letter", typeof(RectTransform));
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(0, 0, -0.05f);
            label = textObject.AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSize = 7.4f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(0.85f, 0.85f);
            label.text = "А";
            label.color = Color.white;
            label.GetComponent<MeshRenderer>().sortingOrder = 9;
            depthInitialized = false;
            EnsureDepth();
        }

        private void EnsureDepth()
        {
            if (tile == null || depthInitialized) return;
            tileRestPosition = tile.transform.localPosition;
            if (label != null) labelRestPosition = label.transform.localPosition;
            if (contactShadow == null)
            {
                var existing = transform.Find("Letter contact shadow");
                contactShadow = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
                if (contactShadow == null)
                {
                    contactShadow = new GameObject("Letter contact shadow").AddComponent<SpriteRenderer>();
                    contactShadow.transform.SetParent(transform, false);
                }
            }
            contactShadow.sortingOrder = tile.sortingOrder - 1;
            contactShadow.color = new Color(.015f, .025f, .035f, .38f);
            contactShadow.transform.localPosition = tileRestPosition + new Vector3(.025f, -.065f, .02f);
            contactShadow.transform.localScale = new Vector3(1.02f, .98f, 1f);
            if (keycapShape != null)
            {
                if (face == null)
                {
                    var existing = transform.Find("Letter keycap face");
                    face = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
                    if (face == null)
                    {
                        face = new GameObject("Letter keycap face").AddComponent<SpriteRenderer>();
                        face.transform.SetParent(transform, false);
                    }
                }
                face.sprite = keycapShape;
                face.sortingOrder = tile.sortingOrder + 1;
                faceRestPosition = tileRestPosition + Vector3.up * .025f;
                face.transform.localPosition = faceRestPosition;
                face.transform.localScale = new Vector3(.88f, .88f, 1f);
                face.color = new Color32(239, 247, 251, 255);
                if (label != null) label.fontSize = 7.4f;
            }
            depthInitialized = true;
        }

        public void ApplyCosmetic(CosmeticDefinition definition)
        {
            CosmeticDefinition style = definition ?? CosmeticCatalog.Classic;
            Color accent = Color.Lerp(style.AccentColor, style.BoardLight, .35f);
            // The material of the cap follows the board, while its light face and
            // dark ink stay readable. Gold always means the next required letter.
            keycapBorder = Color.Lerp(new Color32(131, 167, 197, 255), accent, .24f);
            keycapFace = Color.Lerp(new Color32(241, 248, 251, 255), accent, .14f);
            keycapBorder.a = keycapFace.a = 1f;
            RefreshKeycapColors();
        }

        private void RefreshKeycapColors()
        {
            if (keycapShape == null) return;
            if (tile != null)
                tile.color = requiredLetter ? (Color)new Color32(241, 154, 39, 255) : keycapBorder;
            if (face != null)
                face.color = requiredLetter ? (Color)new Color32(255, 220, 108, 255) : keycapFace;
            if (label != null)
            {
                label.color = requiredLetter ? new Color32(69, 35, 5, 255) : new Color32(20, 40, 63, 255);
                // Match the underline in the word prompt, even with color filters enabled.
                label.fontStyle = requiredLetter ? FontStyles.Bold | FontStyles.Underline : FontStyles.Bold;
            }
        }

        public void SetCell(char letter, Vector3 position, float cellSize, bool required)
        {
            bool changedLetter = Letter != letter;
            bool spawned = !gameObject.activeSelf || changedLetter || (transform.localPosition - position).sqrMagnitude > 0.000001f;
            Letter = letter;
            requiredLetter = required;
            cellScale = cellSize * 0.95f;
            transform.localPosition = position;
            if (spawned) spawnElapsed = 0f;
            if (tile != null)
            {
                if (keycapShape != null)
                {
                    tile.sprite = keycapShape;
                }
                else if (art != null)
                {
                    Sprite frame = required ? art.LetterCorrect : art.LetterDecoy;
                    if (frame != null && tile.sprite != frame) tile.sprite = frame;
                    tile.color = Color.white;
                }
                else tile.color = required ? new Color(0.045f, 0.24f, 0.22f) : new Color(0.095f, 0.1f, 0.23f);
            }
            if (label != null)
            {
                label.color = keycapShape != null ? (Color)new Color32(20, 40, 63, 255)
                    : required ? new Color(.88f, .93f, .84f) : new Color(.91f, .92f, .89f);
                if (changedLetter) label.SetText(letter.ToString());
            }
            EnsureDepth();
            RefreshKeycapColors();
            if (contactShadow != null && tile != null) contactShadow.sprite = tile.sprite;
            UpdateScale();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void SetAnimationPaused(bool paused) => animationPaused = paused;

        private void LateUpdate()
        {
            if (animationPaused) return;
            spawnElapsed += Time.deltaTime;
            pulseElapsed += Time.deltaTime;
            UpdateScale();
        }

        private void UpdateScale()
        {
            float progress = Mathf.Clamp01(spawnElapsed / .24f);
            // Ease out with one restrained overshoot, so a new letter lands like a
            // small raised tile without moving its logical grid cell.
            float back = progress - 1f;
            float settled = 1f + 2.70158f * back * back * back + 1.70158f * back * back;
            float pop = Mathf.LerpUnclamped(.76f, 1f, settled);
            float pulse = requiredLetter ? 1f + .012f * Mathf.Sin(pulseElapsed * 2.4f) : 1f;
            float scale = cellScale * pop * pulse;
            transform.localScale = new Vector3(scale, scale, 1f);
            if (depthInitialized)
            {
                float lift = .025f + (requiredLetter ? .010f * Mathf.Sin(pulseElapsed * 2.4f) : 0f);
                lift += .055f * (1f - progress);
                var offset = new Vector3(0f, lift, 0f);
                tile.transform.localPosition = tileRestPosition + offset;
                if (face != null) face.transform.localPosition = faceRestPosition + offset;
                if (label != null) label.transform.localPosition = labelRestPosition + offset + (keycapShape != null ? Vector3.up * .025f : Vector3.zero);
            }
        }

        private void OnDisable()
        {
            spawnElapsed = pulseElapsed = 0f;
            if (cellScale > 0f) transform.localScale = new Vector3(cellScale, cellScale, 1f);
            if (!depthInitialized) return;
            tile.transform.localPosition = tileRestPosition;
            if (face != null) face.transform.localPosition = faceRestPosition;
            if (label != null) label.transform.localPosition = labelRestPosition;
        }
    }
}
