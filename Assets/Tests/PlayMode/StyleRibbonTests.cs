using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class StyleRibbonTests
    {
        private GameObject owner;
        private SnakeRibbon ribbon;
        private static readonly Vector2Int[] straight =
        {
            new Vector2Int(6, 4), new Vector2Int(5, 4), new Vector2Int(4, 4),
            new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4)
        };

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Style ribbon test");
            ribbon = owner.AddComponent<SnakeRibbon>();
            ribbon.Initialize(Resources.Load<NeonArt>("NeonArt"));
            ribbon.Render(straight, Vector3.zero, 1f, true, .2f, 12, 16);
            ribbon.SetPaused(true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(owner);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void ShortSnakeRestoresItsMeshAfterALongerOrEmptyPose()
        {
            var shortBody = new[] { straight[0], straight[1] };
            ribbon.Render(shortBody, Vector3.zero, 1f, true, .2f, 12, 16);
            Mesh mesh = ribbon.GeneratedMesh;
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var colors = mesh.colors;
            var uvs = mesh.uv;

            foreach (var other in new[] { straight, System.Array.Empty<Vector2Int>() })
            {
                ribbon.Render(other, Vector3.zero, 1f, true, .2f, 12, 16);
                Assert.That(mesh.vertexCount, Is.Not.EqualTo(vertices.Length));
                ribbon.Render(shortBody, Vector3.zero, 1f, true, .2f, 12, 16);
                CollectionAssert.AreEqual(vertices, mesh.vertices);
                CollectionAssert.AreEqual(triangles, mesh.triangles);
                CollectionAssert.AreEqual(colors, mesh.colors);
                CollectionAssert.AreEqual(uvs, mesh.uv);
            }
        }

        [Test]
        public void SelectingSoftAndSlenderStylesChangesWidthWhileTheSnakeIsPaused()
        {
            Vector3[] originalPoints = CopyPoints();
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            float softWidth = ribbon.GeneratedMesh.bounds.size.y;
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("neon"));
            float slenderWidth = ribbon.GeneratedMesh.bounds.size.y;
            Assert.That(softWidth - slenderWidth, Is.GreaterThan(.12f),
                "Selecting a style must immediately change its silhouette, even without a movement tick.");
            CollectionAssert.AreEqual(originalPoints, ribbon.DisplayPoints,
                "Appearance selection must not move the snake or alter game cells.");
        }

        [Test]
        public void LongOrganicTailAndShortRobotTailHaveDistinctTipsThatStillConverge()
        {
            Assert.That(CosmeticCatalog.Get("robot"), Is.Not.Null);
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("sunset"));
            Vector3 organicTip = TailTip();
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("robot"));
            Vector3 robotTip = TailTip();
            Assert.That(robotTip.x - organicTip.x, Is.GreaterThan(.2f),
                "An organic tail and a robot tail must have different lengths.");
            Assert.That(TailWidth(), Is.LessThan(.001f), "The robot tip remains watertight.");
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("sunset"));
            Assert.That(TailWidth(), Is.LessThan(.001f), "The long organic tip remains watertight.");
            Assert.That(owner.GetComponentsInChildren<SpriteRenderer>().Length, Is.EqualTo(1),
                "Each tail is part of the same continuous body mesh.");
        }

        [Test]
        public void SoftAndFoldedStylesProduceDifferentBendsOnTheSameCells()
        {
            Assert.That(CosmeticCatalog.Get("origami"), Is.Not.Null);
            ribbon.Render(new[]
            {
                new Vector2Int(5, 5), new Vector2Int(4, 5), new Vector2Int(4, 4),
                new Vector2Int(4, 3), new Vector2Int(3, 3), new Vector2Int(2, 3)
            }, Vector3.zero, 1f, true, .2f, 12, 16);
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            float softCornerDistance = CenterlineDistance(new Vector3(4, 5, 0));
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("origami"));
            float foldedCornerDistance = CenterlineDistance(new Vector3(4, 5, 0));
            Assert.That(softCornerDistance - foldedCornerDistance, Is.GreaterThan(.04f),
                "Soft curves must visibly round a corner more than folded paper edges.");
        }

        [Test]
        public void StyleSelectionChangesTheHeadDrawingAndAtlasWithoutRecoloringItsPixels()
        {
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            var head = owner.GetComponentInChildren<SpriteRenderer>();
            Sprite firstHead = head.sprite;
            Texture firstAtlas = owner.GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("sunset"));
            Material material = owner.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(head.sprite, Is.Not.SameAs(firstHead), "Styles must use different authored heads.");
            Assert.That(material.mainTexture, Is.Not.SameAs(firstAtlas), "Styles must use different authored atlases.");
            Assert.That(head.sharedMaterial, Is.SameAs(material), "Head and tapered body must share the same material.");
            Assert.That(material.shader.name, Is.EqualTo("Sprites/Default"), "Authored textures retain their original RGB detail.");
            Assert.That(material.color, Is.EqualTo(Color.white));
        }

        [Test]
        public void AuthoredBodyTextureMeetsAtEveryRepeatWithoutJumpingBetweenDifferentEdgePixels()
        {
            Assert.That(CosmeticArt.Load("mint"), Is.Not.Null);
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("mint"));
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            Vector2[] uv = ribbon.GeneratedMesh.uv;
            int connectedRows = 0;
            for (int i = 4; i < vertices.Length; i += 4)
            {
                if (Vector3.Distance(vertices[i - 2], vertices[i]) > .0001f
                    || Vector3.Distance(vertices[i - 1], vertices[i + 1]) > .0001f) continue;
                connectedRows++;
                Assert.That(Vector2.Distance(uv[i - 2], uv[i]), Is.LessThan(.0001f),
                    "Connected body rows must sample the same upper pixel at a repeated texture boundary.");
                Assert.That(Vector2.Distance(uv[i - 1], uv[i + 1]), Is.LessThan(.0001f),
                    "Connected body rows must sample the same lower pixel at a repeated texture boundary.");
            }
            Assert.That(connectedRows, Is.GreaterThan(20), "The fixture must cover several body and tapered-tail repeats.");
        }

        private Vector3[] CopyPoints()
        {
            var copy = new Vector3[ribbon.DisplayPoints.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = ribbon.DisplayPoints[i];
            return copy;
        }

        private Vector3 TailTip()
        {
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            return (vertices[vertices.Length - 2] + vertices[vertices.Length - 1]) * .5f;
        }

        private float TailWidth()
        {
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            return Vector3.Distance(vertices[vertices.Length - 2], vertices[vertices.Length - 1]);
        }

        private float CenterlineDistance(Vector3 corner)
        {
            float closest = float.PositiveInfinity;
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            for (int i = 0; i < vertices.Length; i += 2)
                closest = Mathf.Min(closest, Vector3.Distance((vertices[i] + vertices[i + 1]) * .5f, corner));
            return closest;
        }
    }
}
