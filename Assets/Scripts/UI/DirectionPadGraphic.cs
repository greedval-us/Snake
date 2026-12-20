using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    /// <summary>The shared pad face and its four independently highlighted direction sectors.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DirectionPadGraphic : MaskableGraphic
    {
        private static readonly Vector2[] Arm = {
            new Vector2(-.32f, .37f), new Vector2(-.32f, .76f), new Vector2(-.21f, .87f),
            new Vector2(.21f, .87f), new Vector2(.32f, .76f), new Vector2(.32f, .37f)
        };

        [SerializeField] private Vector2Int direction;

        public void Configure(Vector2Int value)
        {
            direction = value;
            raycastTarget = direction != Vector2Int.zero;
            SetVerticesDirty();
        }

        public override bool Raycast(Vector2 screenPoint, Camera eventCamera)
        {
            if (direction == Vector2Int.zero || !base.Raycast(screenPoint, eventCamera)) return false;
            var pad = (RectTransform)rectTransform.parent.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pad, screenPoint, eventCamera, out var point))
                return false;
            point -= pad.rect.center;
            float radius = pad.rect.width * .5f;
            float distance = point.sqrMagnitude;
            if (distance < radius * radius * .018f || distance > radius * radius) return false;
            // Split the circle on its diagonals, including the gaps beside the painted arms.
            float along = Vector2.Dot(point, (Vector2)direction);
            float across = point.x * direction.y - point.y * direction.x;
            return along >= Mathf.Abs(across);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (direction != Vector2Int.zero)
            {
                DrawChevron(mesh, rect);
                return;
            }

            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            Vector2 center = rect.center;
            DrawDisc(mesh, center, radius, new Color32(53, 104, 119, 255));
            DrawDisc(mesh, center, radius * .979f, new Color32(16, 30, 43, 255));
            DrawCross(mesh, center + Vector2.down * (radius * .028f), radius, new Color32(6, 16, 26, 255));
            DrawCross(mesh, center, radius, new Color32(80, 132, 146, 255));
            DrawCross(mesh, center, radius * .969f, new Color32(36, 57, 72, 255));
            DrawDisc(mesh, center, radius * .135f, new Color32(16, 32, 46, 255));
            DrawDisc(mesh, center, radius * .105f, new Color32(52, 83, 96, 255));
            DrawDisc(mesh, center, radius * .046f, new Color32(104, 226, 200, 255));
        }

        private static void DrawDisc(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
        {
            const int segments = 64;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float angle = -2 * Mathf.PI * i / segments;
                var edge = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + edge * radius, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
            }
        }

        private static void DrawCross(VertexHelper mesh, Vector2 center, float radius, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            Vector2 up = Vector2.up;
            for (int arm = 0; arm < 4; arm++)
            {
                var right = new Vector2(up.y, -up.x);
                foreach (var point in Arm)
                    {
                    var offset = right * point.x + up * point.y;
                    var shade = Color32.Lerp(tint, new Color32(110, 178, 190, 255), Mathf.Max(0f, offset.y) * .22f);
                    mesh.AddVert(center + offset * radius, shade, Vector2.zero);
                }
                up = right;
            }
            int count = 4 * Arm.Length;
            for (int i = 0; i < count; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % count);
        }

        private void DrawChevron(VertexHelper mesh, Rect rect)
        {
            Vector2 up = direction;
            var right = new Vector2(up.y, -up.x);
            float radius = Mathf.Min(rect.width, rect.height);
            Vector2 center = rect.center + up * (radius * .06f);
            right *= radius * .18f;
            up *= radius * .16f;
            mesh.AddVert(center - right - up * .2f, color, Vector2.zero);
            mesh.AddVert(center + up * .8f, color, Vector2.zero);
            mesh.AddVert(center + right - up * .2f, color, Vector2.zero);
            mesh.AddVert(center + right * .73f - up * .52f, color, Vector2.zero);
            mesh.AddVert(center + up * .22f, color, Vector2.zero);
            mesh.AddVert(center - right * .73f - up * .52f, color, Vector2.zero);
            mesh.AddTriangle(0, 1, 4);
            mesh.AddTriangle(0, 4, 5);
            mesh.AddTriangle(1, 2, 3);
            mesh.AddTriangle(1, 3, 4);
        }
    }
}
