using TMPro;
using UnityEngine;

namespace SnakeWords
{
    public sealed class SnakeSegment : MonoBehaviour
    {
        const float ArtScale = 1.15f;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private NeonArt art;
        private Vector3 startPosition;
        private Vector3 targetPosition;
        private float moveElapsed;
        private float moveDuration;
        private bool hasPosition;
        private bool moving;
        private bool animationPaused;
        private CosmeticDefinition cosmetic = CosmeticCatalog.Classic;
        private Material cosmeticMaterial, defaultMaterial;

        public void ApplyCosmetic(CosmeticDefinition definition)
        {
            cosmetic = definition ?? CosmeticCatalog.Classic;
            if (body == null) return;
            if (defaultMaterial == null) defaultMaterial = body.sharedMaterial;
            if (cosmetic.Id == CosmeticCatalog.Classic.Id)
                body.sharedMaterial = defaultMaterial;
            else
            {
                if (cosmeticMaterial == null)
                    cosmeticMaterial = CosmeticMaterials.Create(body.sprite != null ? body.sprite.texture : Texture2D.whiteTexture, cosmetic);
                else CosmeticMaterials.Apply(cosmeticMaterial, cosmetic);
                body.sharedMaterial = cosmeticMaterial;
            }
            if (art != null || cosmetic.Id != CosmeticCatalog.Classic.Id) body.color = Color.white;
        }

        private void Awake()
        {
            if (art == null) art = Resources.Load<NeonArt>("NeonArt");
            ApplyCosmetic(cosmetic);
        }

        public void Build(TMP_FontAsset font, Sprite sprite)
        {
            art = Resources.Load<NeonArt>("NeonArt");
            body = new GameObject("SnakeArt").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform, false);
            body.sortingOrder = 6;
            body.sprite = art != null && art.SnakeBody != null ? art.SnakeBody : sprite;
            body.color = art != null ? Color.white : new Color(0.22f, 0.96f, 0.47f);
            body.transform.localScale = Vector3.one * (art != null ? ArtScale : 0.9f);
            ApplyCosmetic(cosmetic);
        }

        public void SetShape(Vector3 position, float size, Vector2Int towardHead, Vector2Int towardTail,
            bool head, bool tail, bool snap, float duration)
        {
            bool newSegment = !hasPosition || !gameObject.activeSelf;
            bool wrapped = hasPosition && (position - transform.localPosition).sqrMagnitude > size * size * 2.25f;
            bool changedPosition = (position - targetPosition).sqrMagnitude > 0.000001f;
            if (snap || newSegment || wrapped)
            {
                transform.localPosition = position;
                startPosition = position;
                targetPosition = position;
                moving = false;
            }
            else if (changedPosition)
            {
                startPosition = transform.localPosition;
                targetPosition = position;
                moveElapsed = 0f;
                moveDuration = Mathf.Max(0.02f, duration);
                moving = true;
            }
            hasPosition = true;
            transform.localScale = new Vector3(size, size, 1f);
            ApplyShape(Cardinal(towardHead), Cardinal(towardTail), head, tail);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        private void ApplyShape(Vector2Int towardHead, Vector2Int towardTail, bool head, bool tail)
        {
            if (body == null) return;
            body.sortingOrder = head ? 8 : 6;
            if (art == null)
            {
                body.color = cosmetic.Id == CosmeticCatalog.Classic.Id
                    ? (head ? new Color(0.48f, 1f, 0.57f) : new Color(0.18f, 0.83f, 0.39f))
                    : Color.white;
                return;
            }
            Sprite sprite;
            float angle;
            Vector3 offset;
            if (head)
            {
                Vector2Int facing = towardHead != Vector2Int.zero ? towardHead : -towardTail;
                sprite = art.SnakeHead;
                angle = DirectionAngle(facing);
                offset = new Vector3(0f, 0.055f, 0f);
            }
            else if (tail)
            {
                sprite = art.SnakeTail;
                angle = DirectionAngle(towardHead != Vector2Int.zero ? -towardHead : towardTail);
                offset = new Vector3(0f, -0.025f, 0f);
            }
            else if (towardHead != Vector2Int.zero && towardTail != Vector2Int.zero && towardHead != -towardTail)
            {
                bool left = towardHead == Vector2Int.left || towardTail == Vector2Int.left;
                bool up = towardHead == Vector2Int.up || towardTail == Vector2Int.up;
                sprite = art.SnakeCorner;
                angle = left ? (up ? 0f : 90f) : (up ? 270f : 180f);
                // Align the painted bend's two open ends with adjacent cell centers.
                offset = new Vector3(-0.21f, 0.23f, 0f);
            }
            else
            {
                sprite = art.SnakeBody;
                angle = towardHead.x == 0 && towardHead.y != 0 ? 90f : 0f;
                offset = new Vector3(0f, 0.055f, 0f);
            }
            if (sprite != null) body.sprite = sprite;
            body.color = Color.white;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            body.transform.localRotation = rotation;
            body.transform.localPosition = rotation * (offset * ArtScale);
            float scale = head ? 1.55f : ArtScale;
            body.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private static Vector2Int Cardinal(Vector2Int direction)
        {
            if (direction.x != 0) return new Vector2Int(direction.x > 0 ? 1 : -1, 0);
            return direction.y == 0 ? Vector2Int.zero : new Vector2Int(0, direction.y > 0 ? 1 : -1);
        }

        private static float DirectionAngle(Vector2Int direction)
        {
            return direction == Vector2Int.zero ? 0f : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        public void SetCell(Vector3 position, float size, bool head, Vector2Int direction, bool snap)
        {
            SetShape(position, size, direction, -direction, head, false, snap, 0.18f);
        }

        public void SetAnimationPaused(bool paused) => animationPaused = paused;

        private void LateUpdate()
        {
            if (!moving || animationPaused) return;
            moveElapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(moveElapsed / moveDuration);
            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, progress);
            if (progress >= 1f) moving = false;
        }

        private void OnDestroy()
        {
            if (cosmeticMaterial != null) Destroy(cosmeticMaterial);
        }
    }
}
