using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SnakeWords
{
    public sealed class BoardView : MonoBehaviour
    {
        [SerializeField] private SnakeSegment segmentPrefab;
        [SerializeField] private LetterItem letterPrefab;
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private RectTransform boardRect;
        private GridManager grid;
        private GameManager game;
        private NeonArt art;
        private Transform visualRoot;
        private SpriteRenderer backdrop, frame;
        private SnakeRibbon ribbon;
        private readonly List<LetterItem> letterViews = new List<LetterItem>();
        private readonly List<Vector2Int> letterCells = new List<Vector2Int>();
        private readonly List<bool> letterUsed = new List<bool>();
        private readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> arenaEdges = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> blockers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> blockerShadows = new List<SpriteRenderer>();
        private readonly List<bool> previews = new List<bool>();
        private readonly List<Burst> bursts = new List<Burst>();
        private IReadOnlyList<Vector2Int> currentSnake;
        private IReadOnlyDictionary<Vector2Int, char> currentLetters;
        private IReadOnlyCollection<Vector2Int> currentObstacles, pending;
        private char requiredLetter;
        private bool hard;
        private Camera gameCamera;
        private float cellSize, shake;
        private Vector3 origin, lastCorner, lastUpperCorner;
        private readonly Vector3[] corners = new Vector3[4];
        private Vector2Int screenSize;
        private Rect lastArea;
        private int burstCursor;
        private CosmeticDefinition cosmetic = CosmeticCatalog.Classic;
        private CosmeticArt cosmeticArt;

        public void ApplyCosmetic(CosmeticDefinition definition)
        {
            cosmetic = definition ?? CosmeticCatalog.Classic;
            cosmeticArt = CosmeticArt.Load(cosmetic.Id);
            if (ribbon != null) ribbon.ApplyCosmetic(cosmetic);
            foreach (var letter in letterViews) letter.ApplyCosmetic(cosmetic);
            if (frame != null) frame.color = cosmetic.FrameColor;
            foreach (var edge in arenaEdges) edge.color = cosmetic.EdgeColor;
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].sprite = cosmeticArt != null && cosmeticArt.Floor != null ? cosmeticArt.Floor : art != null ? art.Floor : tileSprite;
                tiles[i].color = TileColor(i);
                SetSpriteSize(tiles[i], cellSize * 1.03f);
            }
            foreach (var blocker in blockers)
                blocker.sprite = cosmeticArt != null && cosmeticArt.Obstacle != null ? cosmeticArt.Obstacle : art != null ? art.Obstacle : tileSprite;
            ResetEffects(); burstCursor = 0;
            foreach (var burst in bursts)
                burst.view.sprite = cosmeticArt != null && cosmeticArt.Particle != null ? cosmeticArt.Particle : tileSprite;
            DrawObstacles();
        }

        private Color TileColor(int index)
        {
            if (art == null && (cosmeticArt == null || cosmeticArt.Floor == null) && cosmetic.Id == CosmeticCatalog.Classic.Id)
                return new Color(0.065f, 0.095f, 0.155f);
            float x = (index % grid.Width + 0.5f) / grid.Width * 2f - 1f;
            float y = (index / grid.Width + 0.5f) / grid.Height * 2f - 1f;
            float centerLight = 1f - Mathf.Clamp01((x * x + y * y) * 0.5f);
            // Keep the original floor palette, but make repeated details quieter than
            // the snake and letter tiles on small screens.
            if (cosmeticArt != null && cosmeticArt.Floor != null)
                return Color.Lerp(new Color(.60f, .60f, .60f, .25f), new Color(.72f, .72f, .72f, .34f), centerLight);
            float checker = ((index % grid.Width + index / grid.Width) & 1) == 0 ? 0.008f : -0.008f;
            return Color.Lerp(cosmetic.BoardDark, cosmetic.BoardLight, centerLight)
                + new Color(checker, checker, checker, 0f);
        }
        private sealed class Burst
        {
            public SpriteRenderer view;
            public Vector3 start, velocity;
            public Color color;
            public float age = 1f;
            public float lifetime, angle, spin, size;
            public CosmeticEffectStyle style;
        }
        public void Configure(SnakeSegment segment, LetterItem letter, Sprite sprite, TMP_FontAsset fontAsset, RectTransform area)
        {
            segmentPrefab = segment; letterPrefab = letter; tileSprite = sprite; font = fontAsset; boardRect = area;
        }
        public void BindGame(GameManager manager)
        {
            game = manager;
            if (ribbon != null) ribbon.BindGame(manager);
        }
        private SpriteRenderer MakeSprite(string title, Sprite sprite, int order)
        {
            var view = new GameObject(title).AddComponent<SpriteRenderer>();
            view.transform.SetParent(visualRoot, false);
            view.sprite = sprite; view.sortingOrder = order;
            return view;
        }
        private static void SetSpriteSize(SpriteRenderer view, float diameter)
        {
            if (view.sprite == null || diameter <= 0) return;
            Vector2 bounds = view.sprite.bounds.size;
            view.transform.localScale = new Vector3(diameter / Mathf.Max(.001f, bounds.x),
                diameter / Mathf.Max(.001f, bounds.y), 1f);
        }
        public void Initialize(GridManager model)
        {
            grid = model; art = Resources.Load<NeonArt>("NeonArt"); gameCamera = Camera.main;
            if (gameCamera != null) gameCamera.backgroundColor = UIFactory.Background;
            visualRoot = new GameObject("Pooled board visuals").transform;
            visualRoot.SetParent(transform, false);
            var snakeVisual = new GameObject("Continuous snake");
            snakeVisual.transform.SetParent(visualRoot, false);
            ribbon = snakeVisual.AddComponent<SnakeRibbon>();
            ribbon.Initialize(art);
            if (art != null)
            {
                backdrop = MakeSprite("Neon atmosphere", art.Background, -10);
                backdrop.enabled = false;
                frame = MakeSprite("Arena backdrop", tileSprite, -2);
                frame.drawMode = SpriteDrawMode.Sliced;
                frame.color = cosmetic.FrameColor;
                for (int i = 0; i < 4; i++)
                {
                    var edge = MakeSprite("Arena edge " + i, tileSprite, -1);
                    edge.color = cosmetic.EdgeColor;
                    arenaEdges.Add(edge);
                }
            }
            for (int i = 0; i < grid.Capacity; i++)
            {
                var tile = MakeSprite("Cell " + i, art != null ? art.Floor : tileSprite, 0);
                tile.color = TileColor(i);
                tiles.Add(tile);
            }
            for (int i = 0; i < Mathf.Min(20, grid.Capacity); i++)
            {
                var letter = Instantiate(letterPrefab, visualRoot);
                letter.gameObject.SetActive(false); letterViews.Add(letter);
                letterCells.Add(default); letterUsed.Add(false);
            }
            // The obstacle budget reaches 24 including announced cells. Keep its
            // pool independent from the much smaller set of letter tiles.
            for (int i = 0; i < Mathf.Min(32, grid.Capacity); i++)
            {
                var shadow = MakeSprite("Obstacle contact shadow " + i, art != null ? art.Obstacle : tileSprite, 2);
                shadow.gameObject.SetActive(false); blockerShadows.Add(shadow);
                var blocker = MakeSprite("Stone obstacle " + i, art != null ? art.Obstacle : tileSprite, 3);
                blocker.gameObject.SetActive(false); blockers.Add(blocker); previews.Add(false);
            }
            for (int i = 0; i < 48; i++)
            {
                var burst = new Burst { view = MakeSprite("Pickup spark " + i, tileSprite, 12) };
                burst.view.gameObject.SetActive(false); bursts.Add(burst);
            }
            ApplyCosmetic(cosmetic);
            Canvas.ForceUpdateCanvases(); FitBoard(); SetVisible(false);
        }
        public void SetVisible(bool visible)
        {
            if (visualRoot == null) return;
            if (visualRoot.gameObject.activeSelf == visible) return;
            visualRoot.gameObject.SetActive(visible);
            if (visible) { Canvas.ForceUpdateCanvases(); FitBoard(); }
        }
        public void SetPaused(bool paused)
        {
            ribbon.SetPaused(paused);
            foreach (var letter in letterViews) letter.SetAnimationPaused(paused);
        }
        public void ShowTurn(Vector2Int direction) =>
            ribbon.ShowTurn(direction, game.BaseTickInterval * (1f - game.MovementProgress));
        public void CancelTurn() => ribbon.CancelTurn();
        public void ResetEffects()
        {
            shake = 0;
            foreach (var burst in bursts) { burst.age = 1f; burst.view.gameObject.SetActive(false); }
            if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
        }
        public void SetObstacles(IReadOnlyCollection<Vector2Int> cells, IReadOnlyCollection<Vector2Int> telegraph)
        {
            currentObstacles = cells; pending = telegraph; DrawObstacles();
        }
        private bool IsPreview(Vector2Int cell)
        {
            if (pending != null) foreach (var candidate in pending) if (candidate == cell) return true;
            return false;
        }
        private void DrawObstacles()
        {
            int index = 0;
            if (currentObstacles != null) foreach (var cell in currentObstacles)
            {
                if (index >= blockers.Count) break;
                var view = blockers[index]; previews[index] = IsPreview(cell);
                view.transform.localPosition = Position(cell);
                SetSpriteSize(view, cellSize * 1.04f);
                view.color = previews[index] ? new Color(1f, 1f, 1f, .55f) : Color.white;
                var shadow = blockerShadows[index];
                shadow.sprite = view.sprite;
                shadow.transform.localPosition = view.transform.localPosition + new Vector3(cellSize * .025f, cellSize * -.075f, 0f);
                SetSpriteSize(shadow, cellSize * 1.05f);
                shadow.color = new Color(.015f, .025f, .035f, previews[index] ? .14f : .40f);
                shadow.gameObject.SetActive(true);
                view.gameObject.SetActive(true); index++;
            }
            for (; index < blockers.Count; index++)
            {
                blockers[index].gameObject.SetActive(false);
                blockerShadows[index].gameObject.SetActive(false);
            }
        }
        public void PlayPickup(Vector2Int cell, bool correct)
        {
            if (bursts.Count == 0) return;
            bool originalArt = cosmeticArt != null && cosmeticArt.Particle != null;
            Color color = correct ? (originalArt ? Color.white : cosmetic.AccentColor) : new Color(.95f, .55f, .50f);
            for (int i = 0; i < 6; i++)
            {
                var burst = bursts[burstCursor++ % bursts.Count];
                float angle = i * Mathf.PI / 3f;
                burst.start = Position(cell);
                burst.velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * cellSize * 1.3f;
                burst.color = color; burst.age = 0;
                burst.style = cosmetic.EffectStyle; burst.angle = angle;
                burst.spin = (i % 2 == 0 ? 1f : -1f) * (140f + i * 24f);
                burst.lifetime = burst.style == CosmeticEffectStyle.Bubble ? .9f
                    : burst.style == CosmeticEffectStyle.Star ? 1.05f
                    : burst.style == CosmeticEffectStyle.Spark ? .4f : .65f;
                burst.size = burst.style == CosmeticEffectStyle.Gear ? .20f : .16f;
                burst.view.transform.localPosition = burst.start; burst.view.gameObject.SetActive(true);
                UpdateBurst(burst, 0f);
            }
            if (!correct) shake = 0.16f;
        }
        private void UpdateBurst(Burst burst, float deltaTime)
        {
            burst.age += deltaTime;
            float life = Mathf.Clamp01(burst.age / burst.lifetime);
            if (life >= 1f) { burst.view.gameObject.SetActive(false); return; }
            float t = burst.age;
            Vector3 offset = burst.velocity * t;
            Vector2 stretch = Vector2.one;
            float size = burst.size * (1f - life * .75f);
            float rotation = burst.angle * Mathf.Rad2Deg + burst.spin * t;
            switch (burst.style)
            {
                case CosmeticEffectStyle.Bubble:
                    offset = new Vector3(Mathf.Cos(burst.angle) * cellSize * t * .40f + Mathf.Sin(t * 6f + burst.angle) * cellSize * t * .12f,
                        cellSize * t * (.70f + .15f * Mathf.Sin(burst.angle)), 0f);
                    size = burst.size * (.8f + life * .55f); rotation = 0f;
                    break;
                case CosmeticEffectStyle.Ember:
                    float radius = cellSize * t * .9f;
                    offset = new Vector3(Mathf.Cos(burst.angle + t * 3.8f) * radius,
                        Mathf.Sin(burst.angle + t * 3.8f) * radius + cellSize * t * .45f, 0f);
                    size *= .75f;
                    break;
                case CosmeticEffectStyle.Spark:
                    offset *= 1.4f * (1f - life * .5f);
                    stretch = new Vector2(1.8f, .45f); rotation = burst.angle * Mathf.Rad2Deg;
                    break;
                case CosmeticEffectStyle.Paper:
                    offset.x += Mathf.Sin(t * 18f + burst.angle) * cellSize * t * .22f;
                    offset.y -= cellSize * t * t * .8f;
                    stretch.x = .65f + Mathf.Abs(Mathf.Cos(t * 12f + burst.angle)) * .4f;
                    break;
                case CosmeticEffectStyle.Gear:
                    offset *= .65f; offset.y -= cellSize * t * t * .6f;
                    rotation += t * 180f;
                    break;
                case CosmeticEffectStyle.Shard:
                    offset *= 1.35f; offset.y -= cellSize * t * t;
                    stretch = new Vector2(.55f, 1.4f); rotation = burst.angle * Mathf.Rad2Deg - 90f;
                    break;
                case CosmeticEffectStyle.Star:
                    offset *= .4f;
                    offset.x += Mathf.Sin(t * 7f + burst.angle) * cellSize * t * .2f;
                    offset.y += cellSize * t * .42f;
                    size *= .85f + .15f * Mathf.Cos(t * 14f);
                    break;
                default:
                    offset.x += Mathf.Sin(t * 9f + burst.angle) * cellSize * t * .18f;
                    offset.y -= cellSize * t * t * .65f;
                    stretch = new Vector2(.72f, 1f);
                    break;
            }
            burst.view.transform.localPosition = burst.start + offset;
            burst.view.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            SetSpriteSize(burst.view, cellSize * size);
            Vector3 scale = burst.view.transform.localScale;
            burst.view.transform.localScale = new Vector3(scale.x * stretch.x, scale.y * stretch.y, 1f);
            Color color = burst.color; color.a *= 1f - life;
            burst.view.color = color;
        }
        private void LateUpdate()
        {
            if (visualRoot == null || !visualRoot.gameObject.activeSelf) return;
            ribbon.PlaybackRate = game != null ? game.MovementRate : 1f;
            boardRect.GetWorldCorners(corners);
            if (screenSize.x != Screen.width || screenSize.y != Screen.height || lastArea != Screen.safeArea ||
                corners[0] != lastCorner || corners[2] != lastUpperCorner) FitBoard();
            for (int i = 0; i < blockers.Count; i++) if (previews[i] && blockers[i].gameObject.activeSelf)
                blockers[i].color = new Color(1f, 1f, 1f, 0.5f + 0.15f * (Mathf.Sin(Time.unscaledTime * 2f) * 0.5f + 0.5f));
            foreach (var burst in bursts)
            {
                if (burst.view.gameObject.activeSelf) UpdateBurst(burst, Time.deltaTime);
            }
            shake = Mathf.Max(0, shake - Time.deltaTime);
            visualRoot.localPosition = shake > 0 ? new Vector3(Mathf.Sin(Time.time * 90f), Mathf.Cos(Time.time * 73f), 0) * shake * cellSize * 0.35f : Vector3.zero;
        }
        private void FitBoard()
        {
            if (boardRect == null || gameCamera == null) return;
            boardRect.GetWorldCorners(corners); lastCorner = corners[0]; lastUpperCorner = corners[2];
            Vector2 lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            float depth = -gameCamera.transform.position.z;
            Vector3 a = gameCamera.ScreenToWorldPoint(new Vector3(lower.x, lower.y, depth));
            Vector3 b = gameCamera.ScreenToWorldPoint(new Vector3(upper.x, upper.y, depth));
            const float framePadding = .6f;
            cellSize = Mathf.Min((b.x - a.x) / (grid.Width + framePadding), (b.y - a.y) / (grid.Height + framePadding));
            origin = new Vector3((a.x + b.x - (grid.Width - 1) * cellSize) * 0.5f, (a.y + b.y - (grid.Height - 1) * cellSize) * 0.5f, 0);
            screenSize = new Vector2Int(Screen.width, Screen.height); lastArea = Screen.safeArea;
            if (backdrop != null)
            {
                backdrop.transform.position = new Vector3(gameCamera.transform.position.x, gameCamera.transform.position.y, 0);
                float height = gameCamera.orthographicSize * 2f;
                backdrop.transform.localScale = new Vector3(height * gameCamera.aspect / backdrop.sprite.bounds.size.x, height / backdrop.sprite.bounds.size.y, 1);
            }
            if (frame != null)
            {
                frame.transform.localPosition = origin + new Vector3((grid.Width - 1) * cellSize * 0.5f, (grid.Height - 1) * cellSize * 0.5f, 0);
                frame.size = new Vector2((grid.Width + framePadding) * cellSize, (grid.Height + framePadding) * cellSize);
                float halfWidth = (grid.Width + 0.2f) * cellSize * 0.5f;
                float halfHeight = (grid.Height + 0.2f) * cellSize * 0.5f;
                for (int i = 0; i < arenaEdges.Count; i++)
                {
                    bool horizontal = i < 2;
                    arenaEdges[i].transform.localPosition = frame.transform.localPosition + (horizontal
                        ? new Vector3(0, i == 0 ? -halfHeight : halfHeight, 0)
                        : new Vector3(i == 2 ? -halfWidth : halfWidth, 0, 0));
                    arenaEdges[i].transform.localScale = horizontal
                        ? new Vector3(halfWidth * 2f, cellSize * 0.045f, 1)
                        : new Vector3(cellSize * 0.045f, halfHeight * 2f, 1);
                }
            }
            for (int i = 0; i < tiles.Count; i++)
            {
                tiles[i].transform.localPosition = Position(new Vector2Int(i % grid.Width, i / grid.Width));
                SetSpriteSize(tiles[i], cellSize * 1.03f);
            }
            DrawObstacles();
            if (currentSnake != null)
            {
                Render(currentSnake, currentLetters, requiredLetter, hard, true);
                if (game != null && game.State == GameState.Playing && game.Snake.PlannedDirection != game.Snake.Direction)
                    ShowTurn(game.Snake.PlannedDirection);
            }
        }
        private Vector3 Position(Vector2Int cell) => origin + new Vector3(cell.x * cellSize, cell.y * cellSize, 0);
        private Vector2Int Direction(Vector2Int difference)
        {
            if (Mathf.Abs(difference.x) > 1) difference.x = -System.Math.Sign(difference.x);
            if (Mathf.Abs(difference.y) > 1) difference.y = -System.Math.Sign(difference.y);
            return difference;
        }
        public void Render(IReadOnlyList<Vector2Int> snake, IReadOnlyDictionary<Vector2Int, char> letters, char required, bool hardDifficulty, bool snap = false)
        {
            currentSnake = snake; currentLetters = letters; requiredLetter = required; hard = hardDifficulty;
            ribbon.Render(snake, origin, cellSize, snap, game != null ? game.BaseTickInterval : 0.17f, grid.Width, grid.Height);
            for (int i = 0; i < letterUsed.Count; i++) letterUsed[i] = false;
            foreach (var entry in letters)
            {
                int index = -1;
                // Keep every surviving tile in the same pooled view. Otherwise
                // removing one dictionary entry makes all later letters pop in
                // again even though they never left their cells.
                for (int i = 0; i < letterViews.Count; i++)
                    if (letterViews[i].gameObject.activeSelf && letterCells[i] == entry.Key) { index = i; break; }
                if (index < 0)
                    for (int i = 0; i < letterViews.Count; i++)
                        if (!letterUsed[i] && (!letterViews[i].gameObject.activeSelf || !letters.ContainsKey(letterCells[i])))
                        { index = i; break; }
                if (index < 0) continue;
                letterUsed[index] = true; letterCells[index] = entry.Key;
                letterViews[index].SetCell(entry.Value, Position(entry.Key), cellSize, !hard && entry.Value == required);
            }
            for (int i = 0; i < letterViews.Count; i++) if (!letterUsed[i]) letterViews[i].gameObject.SetActive(false);
        }
    }
}
