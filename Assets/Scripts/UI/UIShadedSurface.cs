using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords
{
    /// <summary>Soft light from above, applied to existing sprite vertices without another material.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Image))]
    public sealed class UIShadedSurface : BaseMeshEffect
    {
        [SerializeField, Range(0, .4f)] float intensity = .18f;
        float feedback;

        public static UIShadedSurface Apply(UnityEngine.UI.Image image, float intensity = .18f)
        {
            if (image == null) return null;
            var surface = image.GetComponent<UIShadedSurface>();
            if (surface == null) surface = image.gameObject.AddComponent<UIShadedSurface>();
            surface.Configure(intensity);
            return surface;
        }

        public void Configure(float strength)
        {
            intensity = Mathf.Clamp(strength, 0, .4f);
            if (graphic != null) graphic.SetVerticesDirty();
        }

        internal void SetFeedback(float amount)
        {
            amount = Mathf.Clamp(amount, -.35f, 1.1f);
            if (Mathf.Approximately(feedback, amount)) return;
            feedback = amount;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0) return;
            Rect bounds = graphic.rectTransform.rect;
            float height = Mathf.Max(.001f, bounds.height);
            float scale = 1 - feedback * .022f;
            Vector2 center = bounds.center;
            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                float up = Mathf.Clamp01((vertex.position.y - bounds.yMin) / height);
                float light = 1 + intensity * Mathf.Lerp(-.7f, .7f, up);
                Color color = vertex.color;
                color.r = Mathf.Clamp01(color.r * light);
                color.g = Mathf.Clamp01(color.g * light);
                color.b = Mathf.Clamp01(color.b * light);
                vertex.color = color;
                vertex.position.x = center.x + (vertex.position.x - center.x) * scale;
                vertex.position.y = center.y + (vertex.position.y - center.y) * scale - feedback * 3f;
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
