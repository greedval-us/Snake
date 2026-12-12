using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class CosmeticVisualTests
    {
        GameObject owner;
        SnakeRibbon ribbon;
        NeonArt art;
        Material originalHeadMaterial;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Cosmetic continuity test");
            art = Resources.Load<NeonArt>("NeonArt");
            ribbon = owner.AddComponent<SnakeRibbon>(); ribbon.Initialize(art);
            ribbon.Render(new[] { new Vector2Int(3, 3), new Vector2Int(2, 3), new Vector2Int(1, 3) }, Vector3.zero, 1f, true, 0.2f, 12, 16);
            originalHeadMaterial = owner.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(owner); yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("classic")]
        [TestCase("mint")]
        [TestCase("sunset")]
        [TestCase("neon")]
        [TestCase("origami")]
        [TestCase("robot")]
        [TestCase("crystal")]
        [TestCase("cosmic")]
        public void EverySkinUsesItsOriginalArtForHeadBodyAndTailWithoutAtlasBleeding(string id)
        {
            var definition = CosmeticCatalog.Get(id);
            var styleArt = CosmeticArt.Load(id);
            Assert.That(definition, Is.Not.Null);
            Assert.That(styleArt, Is.Not.Null, "Every advertised style needs an imported original atlas.");
            ribbon.ApplyCosmetic(definition);
            Material body = owner.GetComponent<MeshRenderer>().sharedMaterial;
            var head = owner.GetComponentInChildren<SpriteRenderer>();
            Assert.That(body.shader.name, Is.EqualTo("Sprites/Default"));
            Assert.That(head.sharedMaterial, Is.SameAs(body));
            Assert.That(head.sprite, Is.SameAs(styleArt.Head));
            Assert.That(body.mainTexture, Is.SameAs(styleArt.Atlas));
            Assert.That(body.color, Is.EqualTo(Color.white), "Original art detail must remain untinted.");
            foreach (Vector2 uv in ribbon.GeneratedMesh.uv)
            {
                Assert.That(uv.x, Is.InRange(styleArt.BodyTextureRect.xMin - .00001f, styleArt.BodyTextureRect.xMax + .00001f));
                Assert.That(uv.y, Is.InRange(styleArt.BodyTextureRect.yMin - .00001f, styleArt.BodyTextureRect.yMax + .00001f));
            }
            Assert.That(owner.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(1), "Tail remains the same mesh as the body.");
        }

        [Test]
        public void ReturningToClassicRestoresOriginalMaterialAndGeometry()
        {
            var originalVertices = ribbon.GeneratedMesh.vertices;
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("sunset"));
            ribbon.ApplyCosmetic(CosmeticCatalog.Classic);
            Assert.That(owner.GetComponent<MeshRenderer>().sharedMaterial.shader.name, Is.EqualTo("Sprites/Default"));
            Assert.That(owner.GetComponentInChildren<SpriteRenderer>().sharedMaterial, Is.SameAs(originalHeadMaterial));
            Assert.That(ribbon.GeneratedMesh.vertices, Is.EqualTo(originalVertices));
        }
    }
}
