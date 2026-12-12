using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    /// <summary>A connected textured body tapers into its tail along one animated centerline.</summary>
    [DefaultExecutionOrder(150)] // BoardView supplies the current input speed before this ribbon advances.
    public sealed class SnakeRibbon : MonoBehaviour
    {
        private const float ReferenceDiameter = 0.56f;
        private const float MaxTurnLeadCells = .35f;
        private readonly List<Vector3> points = new List<Vector3>(192);
        private readonly List<Vector3> starts = new List<Vector3>(192);
        private readonly List<Vector3> targets = new List<Vector3>(192);
        private readonly List<Vector3> spine = new List<Vector3>(192);
        private readonly List<Vector3> curve = new List<Vector3>(1536);
        private readonly List<Vector3> samples = new List<Vector3>(2048);
        private readonly List<Vector3> vertices = new List<Vector3>(8192);
        private readonly List<Vector2> uvs = new List<Vector2>(8192);
        private readonly List<Color> colors = new List<Color>(8192);
        private readonly List<int> triangles = new List<int>(12288);
        private NeonArt art;
        private CosmeticArt cosmeticArt;
        private Rect bodyTextureRect;
        private bool mirrorTexture;
        private Mesh mesh;
        private Material material;
        private Material cosmeticMaterial, headDefaultMaterial;
        private Material authoredMaterial;
        private CosmeticDefinition cosmetic = CosmeticCatalog.Classic;
        private SpriteRenderer head;
        private float size, elapsed, duration;
        private Vector3 headFacing = Vector3.right;
        private Vector3 headStart, headControlA, headControlB, headEnd;
        private float headElapsed, headDuration;
        private float turnSide = 1f;
        private bool moving, headMoving, previewingTurn, paused;
        private GameManager game;
        private double consumedMovementTime;
        private int gridWidth, gridHeight;
        public Mesh GeneratedMesh => mesh;
        public IReadOnlyList<Vector3> DisplayPoints => points;
        public int VisibleSections { get; private set; }
        internal float PlaybackRate { get; set; } = 1f;

        internal void BindGame(GameManager manager)
        {
            game = manager;
            consumedMovementTime = game != null ? game.MovementTime : 0d;
        }

        private bool HasRunningClock => game != null && game.isActiveAndEnabled;

        public void ApplyCosmetic(CosmeticDefinition definition)
        {
            cosmetic = definition ?? CosmeticCatalog.Classic;
            cosmeticArt = CosmeticArt.Load(cosmetic.Id);
            if (cosmeticArt != null && (cosmeticArt.Atlas == null || cosmeticArt.Head == null
                || cosmeticArt.BodyTextureRect.width <= 0f || cosmeticArt.BodyTextureRect.height <= 0f))
                cosmeticArt = null;
            if (head == null) return;
            var renderer = GetComponent<MeshRenderer>();
            head.sprite = cosmeticArt != null ? cosmeticArt.Head : (art != null ? art.SnakeHead : null);
            head.color = Color.white;
            if (cosmeticArt != null)
            {
                if (authoredMaterial == null)
                    authoredMaterial = new Material(Shader.Find("Sprites/Default")) { name = "Snake authored style" };
                authoredMaterial.mainTexture = cosmeticArt.Atlas;
                renderer.sharedMaterial = authoredMaterial;
                head.sharedMaterial = authoredMaterial;
            }
            else if (cosmetic.Id == CosmeticCatalog.Classic.Id)
            {
                renderer.sharedMaterial = material;
                head.sharedMaterial = headDefaultMaterial;
            }
            else
            {
                // Keep the old palette available when an optional art resource is unavailable.
                if (cosmeticMaterial == null)
                    cosmeticMaterial = CosmeticMaterials.Create(material.mainTexture, cosmetic);
                else CosmeticMaterials.Apply(cosmeticMaterial, cosmetic);
                renderer.sharedMaterial = cosmeticMaterial;
                head.sharedMaterial = cosmeticMaterial;
            }
            // A paused board or unchanged target cells still need the selected silhouette now.
            if (cosmeticArt == null && authoredMaterial != null) authoredMaterial.mainTexture = null;
            Rebuild();
        }

        public void Initialize(NeonArt graphics)
        {
            if (mesh != null) return;
            art = graphics;
            mesh = new Mesh { name = "Continuous snake ribbon" };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sortingOrder = 6;
            material = new Material(Shader.Find("Sprites/Default")) { name = "Snake skin" };
            material.mainTexture = art != null && art.SnakeBody != null ? art.SnakeBody.texture : Texture2D.whiteTexture;
            renderer.sharedMaterial = material;
            head = MakeEnd("Head", art != null ? art.SnakeHead : null, 8);
            headDefaultMaterial = head.sharedMaterial;
            ApplyCosmetic(cosmetic);
        }

        private SpriteRenderer MakeEnd(string title, Sprite sprite, int order)
        {
            var renderer = new GameObject(title).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = Color.white;
            return renderer;
        }

        public void Render(IReadOnlyList<Vector2Int> cells, Vector3 origin, float cellSize, bool snap,
            float moveDuration, int width, int height)
        {
            if (mesh == null) Initialize(Resources.Load<NeonArt>("NeonArt"));
            size = cellSize; gridWidth = width; gridHeight = height;
            bool sameTargets = cells.Count == targets.Count;
            for (int i = 0; sameTargets && i < cells.Count; i++)
                sameTargets = (targets[i] - CellPosition(cells[i], origin)).sqrMagnitude < 0.000001f;
            if (sameTargets && !snap) return;
            if (HasRunningClock)
            {
                if (snap) consumedMovementTime = game.MovementTime;
                else AdvanceToClock(game.MovementStepTime, false);
            }
            bool firstPose = targets.Count == 0;
            bool headWrapped = cells.Count > 0 && !firstPose &&
                (CellPosition(cells[0], origin) - targets[0]).sqrMagnitude > size * size * 2.56f;
            previewingTurn = false;
            starts.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                Vector3 destination = CellPosition(cells[i], origin);
                Vector3 previous = i < points.Count ? points[i] : (points.Count > 0 ? points[points.Count - 1] : destination);
                // Wrapping moves that one point to the opposite boundary; it never flies through the arena.
                if (snap || (i < targets.Count && (targets[i] - destination).sqrMagnitude > size * size * 2.56f)) previous = destination;
                starts.Add(previous);
            }
            targets.Clear(); points.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                targets.Add(CellPosition(cells[i], origin));
                points.Add(snap ? targets[i] : starts[i]);
            }
            elapsed = 0; duration = Mathf.Max(0.02f, moveDuration); moving = !snap;
            headMoving = false;
            if (points.Count > 0)
            {
                Vector3 forward = targets.Count > 1 ? LocalDirection(targets[0] - targets[1]) : headFacing;
                if (firstPose || snap || headWrapped) headFacing = forward;
                else SetHeadPath(targets[0], forward, duration);
            }
            Rebuild();
        }

        private Vector3 CellPosition(Vector2Int cell, Vector3 origin) => origin + new Vector3(cell.x * size, cell.y * size, 0);
        public void SetPaused(bool value) => paused = value;

        public void ShowTurn(Vector2Int direction, float timeToStep)
        {
            if (points.Count == 0) return;
            Vector3 forward = new Vector3(direction.x, direction.y, 0);
            if (forward.sqrMagnitude != 1f) return;
            // Input can arrive before or after the simulation update. Start its preview at
            // the current clock sample, then LateUpdate only consumes new travel.
            if (HasRunningClock) AdvanceToClock(game.MovementTime);
            Vector3 corner = targets[0];
            Vector3 end = corner + forward * (size * MaxTurnLeadCells);
            // An input at the centre of the cell still needs room for the entry tangent.
            // Keep this small rounding inside the cell until the logical move is committed.
            float cross = Vector3.Cross(headFacing, forward).z;
            float approach = Vector3.Dot(corner - points[0], headFacing);
            end += headFacing * (Mathf.Max(0, size * .20f - approach) * Mathf.Abs(cross));
            previewingTurn = true;
            SetHeadPath(end, forward, Mathf.Max(timeToStep, duration * .55f));
        }

        public void CancelTurn()
        {
            if (!previewingTurn) return;
            if (HasRunningClock) AdvanceToClock(game.MovementTime);
            previewingTurn = false;
            // Clear the uncommitted turn, but retain a path back to the committed cell.
            // SetPaused freezes this path during the resume countdown; leaving headMoving
            // false would strand the head at the canceled preview until another cell tick.
            Vector3 forward = targets.Count > 1 ? LocalDirection(targets[0] - targets[1]) : headFacing;
            float remaining = HasRunningClock
                ? game.BaseTickInterval * (1f - game.MovementProgress)
                : duration - elapsed;
            SetHeadPath(targets[0], forward, Mathf.Max(.02f, remaining));
        }

        private void SetHeadPath(Vector3 end, Vector3 exitDirection, float seconds)
        {
            headStart = points[0];
            headEnd = end;
            float distance = Vector3.Distance(headStart, end);
            headMoving = distance > size * .0001f;
            if (!headMoving) return;
            float handle = distance / 3f;
            headControlA = headStart + headFacing * handle;
            headControlB = end - exitDirection * handle;
            headElapsed = 0f;
            headDuration = Mathf.Max(.02f, seconds);
            float cross = Vector3.Cross(headFacing, exitDirection).z;
            if (Mathf.Abs(cross) > .01f) turnSide = Mathf.Sign(cross);
        }

        private void LateUpdate() => AdvanceAnimation(Time.unscaledDeltaTime);

        internal void AdvanceAnimation(float deltaSeconds)
        {
            if (paused) return;
            if (HasRunningClock && game.State == GameState.Playing)
            {
                AdvanceToClock(game.MovementTime);
                return;
            }
            // Result screens finish the last committed move. Standalone/editor previews
            // also animate without an enabled gameplay clock, using the same unscaled time.
            if (game != null) consumedMovementTime = game.MovementTime;
            AdvanceTravel(deltaSeconds * PlaybackRate);
        }

        private void AdvanceToClock(double time, bool rebuild = true)
        {
            if (paused || time <= consumedMovementTime) return;
            float travel = (float)(time - consumedMovementTime);
            consumedMovementTime = time;
            AdvanceTravel(travel, rebuild);
        }

        private void AdvanceTravel(float movementDelta, bool rebuild = true)
        {
            if ((!moving && !headMoving) || movementDelta <= 0f) return;
            if (moving)
            {
                elapsed += movementDelta;
                float t = Mathf.Clamp01(elapsed / duration);
                for (int i = 1; i < points.Count; i++) points[i] = Vector3.Lerp(starts[i], targets[i], t);
                moving = t < 1f;
            }
            if (headMoving)
            {
                headElapsed += movementDelta;
                float t = Mathf.Clamp01(headElapsed / headDuration);
                Vector3 a = Vector3.Lerp(headStart, headControlA, t);
                Vector3 b = Vector3.Lerp(headControlA, headControlB, t);
                Vector3 c = Vector3.Lerp(headControlB, headEnd, t);
                Vector3 left = Vector3.Lerp(a, b, t), right = Vector3.Lerp(b, c, t);
                points[0] = Vector3.Lerp(left, right, t);
                // The derivative of this same Bézier is parallel to right - left.
                Vector3 tangent = right - left;
                if (tangent.sqrMagnitude > size * size * .00000001f) headFacing = tangent.normalized;
                headMoving = t < 1f;
            }
            if (rebuild) Rebuild();
        }

        private Vector3 LocalDirection(Vector3 delta)
        {
            if (Mathf.Abs(delta.x) > size * 1.6f) delta.x -= Mathf.Sign(delta.x) * gridWidth * size;
            if (Mathf.Abs(delta.y) > size * 1.6f) delta.y -= Mathf.Sign(delta.y) * gridHeight * size;
            return delta.sqrMagnitude < 0.000001f ? Vector3.right : delta.normalized;
        }

        private void Rebuild()
        {
            vertices.Clear(); uvs.Clear();
            VisibleSections = 0;
            if (points.Count == 0)
            {
                mesh.Clear(); head.gameObject.SetActive(false); return;
            }
            Vector3 headDirection = headFacing;
            Vector3 tailDirection = -headDirection;
            // On a growth step the new tail begins at the old tail: ignore coincident points.
            for (int i = points.Count - 2; i >= 0; i--)
            {
                Vector3 delta = points[points.Count - 1] - points[i];
                if (delta.sqrMagnitude < 0.000001f) continue;
                tailDirection = LocalDirection(delta);
                break;
            }
            Vector3 tailTip = points[points.Count - 1] + tailDirection * size * cosmetic.TailTipOffset;
            Vector2 sourceNeck = cosmeticArt != null ? cosmeticArt.HeadNeck
                : (art != null ? art.HeadNeck : new Vector2(-0.42f, 0));
            Vector2 headScale = cosmeticArt != null ? cosmeticArt.HeadScale * (cosmetic.BodyDiameter / ReferenceDiameter)
                : (art != null ? art.HeadScale : Vector2.one);
            head.transform.localPosition = points[0];
            head.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(headDirection.y, headDirection.x) * Mathf.Rad2Deg);
            Vector2 spriteScale = headScale * (size * cosmetic.HeadSize);
            head.transform.localScale = new Vector3(spriteScale.x, spriteScale.y, 1);
            head.gameObject.SetActive(true);
            Vector3 headNeck = points[0] + head.transform.localRotation *
                (Vector3)Vector2.Scale(sourceNeck, spriteScale);
            mirrorTexture = cosmeticArt != null;
            bodyTextureRect = mirrorTexture ? cosmeticArt.BodyTextureRect
                : (art != null ? art.BodyTextureRect : new Rect(0, 0, 1, 1));
            int start = 0;
            for (int i = 1; i <= points.Count; i++)
            {
                bool end = i == points.Count || (points[i] - points[i - 1]).sqrMagnitude > size * size * 2.56f;
                if (!end) continue;
                BuildSection(start, i - 1, headNeck, headDirection, tailTip);
                VisibleSections++;
                start = i;
            }
            UploadMesh();
        }

        private void UploadMesh()
        {
            int vertexCount = vertices.Count;
            bool topologyChanged = mesh.vertexCount != vertexCount;
            if (topologyChanged) mesh.Clear(false);
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);

            // Every quad has the same winding and tint. Shorter poses use a prefix of
            // the largest buffers so far, even when the snake splits across an edge.
            Color tint = art != null || mirrorTexture ? Color.white : new Color(.59f, .67f, .56f);
            bool tintChanged = colors.Count > 0 && colors[0] != tint;
            if (tintChanged) colors.Clear();
            if (topologyChanged || tintChanged)
            {
                while (colors.Count < vertexCount) colors.Add(tint);
                mesh.SetColors(colors, 0, vertexCount);
            }
            if (topologyChanged)
            {
                int indexCount = vertexCount / 4 * 6;
                for (int index = triangles.Count / 6 * 4; index < vertexCount; index += 4)
                {
                    triangles.Add(index); triangles.Add(index + 2); triangles.Add(index + 1);
                    triangles.Add(index + 2); triangles.Add(index + 3); triangles.Add(index + 1);
                }
                mesh.SetTriangles(triangles, 0, indexCount, 0, false);
            }
            mesh.RecalculateBounds();
        }

        private void BuildSection(int first, int last, Vector3 headNeck, Vector3 headDirection, Vector3 tailTip)
        {
            spine.Clear();
            bool unbroken = first == 0 && last == points.Count - 1;
            if (first > 0)
                spine.Add(points[first] - LocalDirection(points[first] - points[first - 1]) * size * .52f);
            spine.Add(first == 0 ? headNeck : points[first]);
            for (int i = first + 1; i <= last; i++)
            {
                // Interior bends belong to the cells the snake actually crossed. Moving all
                // the knots independently would slide each bend diagonally through the tile.
                Vector3 knot = unbroken ? targets[i] : points[i];
                if (unbroken && i == 1 &&
                    Vector3.Dot(headNeck - knot, LocalDirection(targets[0] - knot)) <= 0f) continue;
                if ((knot - spine[spine.Count - 1]).sqrMagnitude > .000001f) spine.Add(knot);
            }
            if (last == points.Count - 1)
                spine.Add(tailTip);
            else
                spine.Add(points[last] + LocalDirection(points[last + 1] - points[last]) * size * .52f);

            curve.Clear();
            for (int i = 0; i < spine.Count; i++)
            {
                Vector3 p = spine[i];
                if (i == 0 || i == spine.Count - 1)
                {
                    AddCurvePoint(p); continue;
                }
                Vector3 incoming = p - spine[i - 1], outgoing = spine[i + 1] - p;
                float incomingLength = incoming.magnitude, outgoingLength = outgoing.magnitude;
                Vector3 incomingDirection = incoming.normalized, outgoingDirection = outgoing.normalized;
                if (incomingLength < 0.00001f || outgoingLength < 0.00001f || Vector3.Dot(incomingDirection, outgoingDirection) > 0.995f)
                {
                    AddCurvePoint(p); continue;
                }
                float radius = Mathf.Min(size * cosmetic.CornerRadius, Mathf.Min(incomingLength, outgoingLength) * .44f);
                Vector3 a = p - incomingDirection * radius, b = p + outgoingDirection * radius;
                AddCurvePoint(a);
                for (int step = 1; step <= 8; step++)
                {
                    float t = step / 8f;
                    AddCurvePoint((1 - t) * (1 - t) * a + 2 * (1 - t) * t * p + t * t * b);
                }
            }
            if (curve.Count < 2) return;
            samples.Clear();
            // One axial row under the painted neck hides antialiased edges on either side.
            if (first == 0) samples.Add(headNeck + headDirection * (size * cosmetic.BodyDiameter * .18f));
            samples.Add(curve[0]);
            for (int i = 1; i < curve.Count; i++)
            {
                Vector3 start = curve[i - 1], end = curve[i];
                float length = Vector3.Distance(start, end);
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / (size * 0.12f)));
                if (first == 0 && i == 1 && Vector3.Dot((end - start).normalized, -headDirection) < .995f)
                    SampleNeckBend(start, end, headDirection, steps);
                else
                    for (int step = 1; step <= steps; step++) samples.Add(Vector3.Lerp(start, end, step / (float)steps));
            }
            float totalLength = 0;
            for (int i = 1; i < samples.Count; i++) totalLength += Vector3.Distance(samples[i - 1], samples[i]);
            bool hasTail = last == points.Count - 1;
            float taperLength = Mathf.Min(size * cosmetic.TailLength, totalLength);
            float distance = 0;
            Vector3 normalA = NormalAt(0);
            for (int i = 1; i < samples.Count; i++)
            {
                Vector3 a = samples[i - 1], b = samples[i];
                Vector3 normalB = NormalAt(i);
                float length = Vector3.Distance(a, b);
                float radiusA = RadiusAt(totalLength - distance, hasTail, taperLength);
                float radiusB = RadiusAt(totalLength - distance - length, hasTail, taperLength);
                if (first == 0 && i == 1) radiusA *= .9f;
                int interval = Mathf.FloorToInt(distance / size);
                float u = Mathf.Repeat(distance / size, 1f);
                float endU = u + length / size;
                if (endU > 1.00001f)
                {
                    float fraction = (1f - u) * size / length;
                    Vector3 split = Vector3.Lerp(a, b, fraction);
                    Vector3 splitNormal = Vector3.Lerp(normalA, normalB, fraction).normalized;
                    float splitRadius = Mathf.Lerp(radiusA, radiusB, fraction);
                    AddQuad(a, split, normalA, splitNormal, radiusA, splitRadius,
                        TextureU(u, interval), TextureU(1f, interval));
                    AddQuad(split, b, splitNormal, normalB, splitRadius, radiusB,
                        TextureU(0f, interval + 1), TextureU(endU - 1f, interval + 1));
                }
                else AddQuad(a, b, normalA, normalB, radiusA, radiusB,
                    TextureU(u, interval), TextureU(Mathf.Min(1, endU), interval));
                normalA = normalB;
                distance += length;
            }
        }

        private void SampleNeckBend(Vector3 start, Vector3 end, Vector3 facing, int steps)
        {
            Vector3 towardTail = (end - start).normalized;
            float handle = Mathf.Min(Vector3.Distance(start, end) * .45f, size * .4f);
            Vector3 a = start - facing * handle, b = end - towardTail * handle;
            // Two quick corners can turn the head back along a still-interpolating link.
            // Leave room on the turning side so the centerline has no zero-length tangent.
            float reversal = Mathf.InverseLerp(.7f, 1f, Vector3.Dot(towardTail, facing));
            b += new Vector3(-facing.y, facing.x, 0) * (turnSide * reversal * handle);
            steps = Mathf.Max(steps, 8);
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                samples.Add(u * u * u * start + 3f * u * u * t * a + 3f * u * t * t * b + t * t * t * end);
            }
        }

        private float TextureU(float value, int interval)
        {
            // Original body drawings need not have matching left/right pixels. Mirroring
            // alternate repeats makes adjacent quads meet on the same painted edge.
            return mirrorTexture && (interval & 1) != 0 ? 1f - value : value;
        }

        private void AddCurvePoint(Vector3 point)
        {
            if (curve.Count == 0 || (curve[curve.Count - 1] - point).sqrMagnitude > 0.000001f) curve.Add(point);
        }
        private Vector3 NormalAt(int index)
        {
            Vector3 tangent = samples[Mathf.Min(index + 1, samples.Count - 1)] - samples[Mathf.Max(0, index - 1)];
            if (tangent.sqrMagnitude < 0.000001f) tangent = Vector3.right;
            tangent.Normalize();
            return new Vector3(tangent.y, -tangent.x, 0);
        }
        private float RadiusAt(float remaining, bool hasTail, float taperLength)
        {
            float radius = size * cosmetic.BodyDiameter * 0.5f;
            if (!hasTail || taperLength <= 0.00001f || remaining >= taperLength) return radius;
            // Zero slope at the shoulder avoids a visible step; both sides meet at the tip.
            return radius * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(remaining / taperLength));
        }
        private void AddQuad(Vector3 a, Vector3 b, Vector3 normalA, Vector3 normalB,
            float radiusA, float radiusB, float u0, float u1)
        {
            if ((a - b).sqrMagnitude < 0.0000001f) return;
            vertices.Add(a + normalA * radiusA); vertices.Add(a - normalA * radiusA);
            vertices.Add(b + normalB * radiusB); vertices.Add(b - normalB * radiusB);
            float startU = bodyTextureRect.xMin + bodyTextureRect.width * u0;
            float endU = bodyTextureRect.xMin + bodyTextureRect.width * u1;
            uvs.Add(new Vector2(startU, bodyTextureRect.yMax)); uvs.Add(new Vector2(startU, bodyTextureRect.yMin));
            uvs.Add(new Vector2(endU, bodyTextureRect.yMax)); uvs.Add(new Vector2(endU, bodyTextureRect.yMin));
        }
        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (cosmeticMaterial != null) Destroy(cosmeticMaterial);
            if (authoredMaterial != null) Destroy(authoredMaterial);
        }
    }
}
