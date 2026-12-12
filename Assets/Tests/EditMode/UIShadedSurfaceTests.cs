using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class UIShadedSurfaceTests
    {
        [Test]
        public void SurfaceAddsLightFromAboveWithoutChangingAlphaOrSpriteCoordinates()
        {
            var root = new GameObject("Surface test", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var mesh = new VertexHelper();
            try
            {
                root.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 100);
                var type = Type.GetType("SnakeWords.UIShadedSurface, SnakeWords.Runtime");
                Assert.That(type, Is.Not.Null, "Cards and buttons need the shared dimensional surface.");
                var effect = (BaseMeshEffect)type.GetMethod("Apply", BindingFlags.Public | BindingFlags.Static)
                    .Invoke(null, new object[] { root.GetComponent<UnityEngine.UI.Image>(), .2f });
                var vertex = UIVertex.simpleVert;
                vertex.color = new Color32(100, 140, 180, 110);
                vertex.position = new Vector3(-100, -50, 0); vertex.uv0 = new Vector2(.1f, .2f); mesh.AddVert(vertex);
                vertex.position = new Vector3(-100, 50, 0); vertex.uv0 = new Vector2(.1f, .8f); mesh.AddVert(vertex);
                vertex.position = new Vector3(100, 50, 0); vertex.uv0 = new Vector2(.9f, .8f); mesh.AddVert(vertex);
                vertex.position = new Vector3(100, -50, 0); vertex.uv0 = new Vector2(.9f, .2f); mesh.AddVert(vertex);
                mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(2, 3, 0);
                effect.ModifyMesh(mesh);
                UIVertex bottom = default, top = default;
                mesh.PopulateUIVertex(ref bottom, 0); mesh.PopulateUIVertex(ref top, 1);
                Assert.That(top.color.r, Is.GreaterThan(bottom.color.r));
                Assert.That(top.color.g, Is.GreaterThan(bottom.color.g));
                Assert.That(top.color.b, Is.GreaterThan(bottom.color.b));
                Assert.That(top.color.a, Is.EqualTo(110), "The sprite's transparent edges must remain transparent.");
                Assert.That(bottom.color.a, Is.EqualTo(110));
                Assert.That(top.uv0, Is.EqualTo(new Vector4(.1f, .8f, 0, 0)));
                Assert.That(bottom.uv0, Is.EqualTo(new Vector4(.1f, .2f, 0, 0)));
                Assert.That(mesh.currentVertCount, Is.EqualTo(4));
                Assert.That(top.position, Is.EqualTo(new Vector3(-100, 50, 0)));
                Assert.That(bottom.position, Is.EqualTo(new Vector3(-100, -50, 0)));
            }
            finally
            {
                mesh.Dispose();
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
