using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class RibbonTests
    {
        private GameObject testObject;
        private SnakeRibbon ribbon;
        private float previousTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            var art = Resources.Load<NeonArt>("NeonArt");
            Assert.That(art, Is.Not.Null, "The project art resource must exist.");
            testObject = new GameObject("Snake ribbon test");
            ribbon = testObject.AddComponent<SnakeRibbon>();
            ribbon.Initialize(art);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (testObject != null) Object.Destroy(testObject);
            Time.timeScale = previousTimeScale;
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AContinuousMeshCoversEveryLinkAtSeveralTurns()
        {
            var cells = new[]
            {
                new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(3, 3),
                new Vector2Int(3, 2), new Vector2Int(2, 2), new Vector2Int(1, 2)
            };
            Vector3 origin = new Vector3(2f, 3f, 0f);
            const float size = 0.75f;
            ribbon.Render(cells, origin, size, true, 0.2f, 10, 16);
            yield return null;
            yield return null;
            Assert.That(ribbon.VisibleSections, Is.EqualTo(1));
            AssertFiniteGeometry(ribbon.GeneratedMesh, 10 * size, 16 * size);
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            int[] triangles = ribbon.GeneratedMesh.triangles;
            for (int i = 1; i < cells.Length; i++)
            {
                Vector3 midpoint = (Position(cells[i - 1], origin, size) + Position(cells[i], origin, size)) * 0.5f;
                Assert.That(MeshCovers(vertices, triangles, midpoint), Is.True,
                    "The continuous body must cover the link between cells " + (i - 1) + " and " + i);
            }
        }

        [UnityTest]
        public IEnumerator InterpolationMovesBetweenCellsAndPauseFreezesExactly()
        {
            var before = new[]
            {
                new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4)
            };
            var after = new[]
            {
                new Vector2Int(4, 5), new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4)
            };
            Vector3 origin = new Vector3(2f, 3f, 0f);
            const float size = 0.75f;
            ribbon.Render(before, origin, size, true, 1f, 10, 16);
            yield return null;
            ribbon.Render(after, origin, size, false, 1f, 10, 16);
            yield return null;
            yield return null;
            Vector3 start = Position(before[0], origin, size);
            Vector3 target = Position(after[0], origin, size);
            Vector3 middle = ribbon.DisplayPoints[0];
            float distance = Vector3.Distance(start, target);
            Assert.That(Vector3.Distance(start, middle), Is.GreaterThan(0.00001f));
            Assert.That(Vector3.Distance(start, middle), Is.LessThan(distance));
            Assert.That(Vector3.Distance(target, middle), Is.GreaterThan(0.00001f));
            ribbon.SetPaused(true);
            Vector3[] frozen = CopyPoints(ribbon.DisplayPoints);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                CollectionAssert.AreEqual(frozen, ribbon.DisplayPoints, "Paused body positions must remain exact.");
            }
            ribbon.SetPaused(false);
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(frozen[0], ribbon.DisplayPoints[0]), Is.GreaterThan(0.00001f));
        }

        [UnityTest]
        public IEnumerator WrappedCellsCreateTwoSectionsWithoutATriangleAcrossTheBoard()
        {
            var before = new[]
            {
                new Vector2Int(9, 4), new Vector2Int(8, 4), new Vector2Int(7, 4), new Vector2Int(6, 4)
            };
            var after = new[]
            {
                new Vector2Int(0, 4), new Vector2Int(9, 4), new Vector2Int(8, 4), new Vector2Int(7, 4)
            };
            ribbon.Render(before, Vector3.zero, 1f, true, 0.2f, 10, 16);
            yield return null;
            ribbon.Render(after, Vector3.zero, 1f, false, 0.5f, 10, 16);
            yield return null;
            yield return null;
            Assert.That(ribbon.VisibleSections, Is.EqualTo(2));
            AssertFiniteGeometry(ribbon.GeneratedMesh, 12f, 18f);
            Vector3[] vertices = ribbon.GeneratedMesh.vertices;
            int[] triangles = ribbon.GeneratedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                float first = vertices[triangles[i]].x;
                float second = vertices[triangles[i + 1]].x;
                float third = vertices[triangles[i + 2]].x;
                float width = Mathf.Max(first, Mathf.Max(second, third)) - Mathf.Min(first, Mathf.Min(second, third));
                Assert.That(width, Is.LessThan(3f), "A wrap must not create a triangle bridging opposite edges.");
            }
        }

        [UnityTest]
        public IEnumerator GrowingDuringATurnKeepsGeometryFiniteAndInsideTheLocalArea()
        {
            var before = new[]
            {
                new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4)
            };
            var after = new[]
            {
                new Vector2Int(4, 5), new Vector2Int(4, 4), new Vector2Int(3, 4),
                new Vector2Int(2, 4), new Vector2Int(1, 4)
            };
            ribbon.Render(before, Vector3.zero, 1f, true, 0.2f, 10, 16);
            yield return null;
            ribbon.Render(after, Vector3.zero, 1f, false, 0.6f, 10, 16);
            AssertFiniteGeometry(ribbon.GeneratedMesh, 6f, 4f);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                Assert.That(ribbon.DisplayPoints.Count, Is.EqualTo(after.Length));
                foreach (Vector3 point in ribbon.DisplayPoints) AssertFinite(point);
                AssertFiniteGeometry(ribbon.GeneratedMesh, 6f, 4f);
            }
        }

        [UnityTest]
        public IEnumerator GrowingKeepsTheStationaryTailFacingItsOriginalDirection()
        {
            var before = new[]
            {
                new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4)
            };
            var grown = new[]
            {
                new Vector2Int(5, 4), new Vector2Int(4, 4), new Vector2Int(3, 4),
                new Vector2Int(2, 4), new Vector2Int(1, 4)
            };
            ribbon.Render(before, Vector3.zero, 1f, true, 0.2f, 10, 16);
            yield return null;
            Vector3[] beforeVertices = ribbon.GeneratedMesh.vertices;
            Vector3 tip = (beforeVertices[beforeVertices.Length - 2] + beforeVertices[beforeVertices.Length - 1]) * 0.5f;
            Assert.That(tip.x, Is.LessThan(1f), "The tapered tip must face away from the body.");
            ribbon.Render(grown, Vector3.zero, 1f, false, 0.6f, 10, 16);
            Vector3[] grownVertices = ribbon.GeneratedMesh.vertices;
            Vector3 grownTip = (grownVertices[grownVertices.Length - 2] + grownVertices[grownVertices.Length - 1]) * 0.5f;
            Assert.That(Vector3.Distance(tip, grownTip), Is.LessThan(0.0001f),
                "A tail that remains in its cell during growth must retain its position and direction.");
            AssertFiniteGeometry(ribbon.GeneratedMesh, 6f, 3f);
        }

        [UnityTest]
        public IEnumerator SnapResetReplacesLengthAndPositionsWithoutContinuingTheOldMove()
        {
            var oldCells = new[]
            {
                new Vector2Int(5, 5), new Vector2Int(4, 5), new Vector2Int(3, 5),
                new Vector2Int(2, 5), new Vector2Int(1, 5)
            };
            var movingCells = new[]
            {
                new Vector2Int(5, 6), new Vector2Int(5, 5), new Vector2Int(4, 5),
                new Vector2Int(3, 5), new Vector2Int(2, 5), new Vector2Int(1, 5)
            };
            var resetCells = new[]
            {
                new Vector2Int(7, 3), new Vector2Int(6, 3), new Vector2Int(5, 3)
            };
            ribbon.Render(oldCells, Vector3.zero, 1f, true, 0.2f, 10, 16);
            yield return null;
            ribbon.Render(movingCells, Vector3.zero, 1f, false, 0.8f, 10, 16);
            yield return null;
            ribbon.SetPaused(true);
            ribbon.Render(resetCells, Vector3.zero, 1f, true, 0.2f, 10, 16);
            yield return null;
            Assert.That(ribbon.DisplayPoints.Count, Is.EqualTo(resetCells.Length));
            Vector3[] expected = new Vector3[resetCells.Length];
            for (int i = 0; i < expected.Length; i++) expected[i] = Position(resetCells[i], Vector3.zero, 1f);
            CollectionAssert.AreEqual(expected, ribbon.DisplayPoints);
            ribbon.SetPaused(false);
            yield return null;
            yield return null;
            CollectionAssert.AreEqual(expected, ribbon.DisplayPoints);
            Assert.That(ribbon.VisibleSections, Is.EqualTo(1));
            AssertFiniteGeometry(ribbon.GeneratedMesh, 5f, 3f);
        }

        private static Vector3 Position(Vector2Int cell, Vector3 origin, float size)
        {
            return origin + new Vector3(cell.x * size, cell.y * size, 0f);
        }

        private static Vector3[] CopyPoints(IReadOnlyList<Vector3> points)
        {
            var copy = new Vector3[points.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = points[i];
            return copy;
        }

        private static void AssertFiniteGeometry(Mesh mesh, float maximumWidth, float maximumHeight)
        {
            Assert.That(mesh, Is.Not.Null);
            Assert.That(mesh.vertexCount, Is.GreaterThan(0));
            Vector3[] vertices = mesh.vertices;
            foreach (Vector3 vertex in vertices) AssertFinite(vertex);
            Vector2[] coordinates = mesh.uv;
            Assert.That(coordinates.Length, Is.EqualTo(vertices.Length));
            foreach (Vector2 coordinate in coordinates)
            {
                Assert.That(float.IsNaN(coordinate.x) || float.IsInfinity(coordinate.x), Is.False);
                Assert.That(float.IsNaN(coordinate.y) || float.IsInfinity(coordinate.y), Is.False);
                Assert.That(coordinate.x, Is.InRange(-0.00001f, 1.00001f));
                Assert.That(coordinate.y, Is.InRange(-0.00001f, 1.00001f));
            }
            int[] triangles = mesh.triangles;
            Assert.That(triangles.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(triangles.Length % 3, Is.Zero);
            foreach (int index in triangles) Assert.That(index, Is.InRange(0, vertices.Length - 1));
            AssertFinite(mesh.bounds.center);
            AssertFinite(mesh.bounds.size);
            Assert.That(mesh.bounds.size.x, Is.GreaterThan(0f).And.LessThanOrEqualTo(maximumWidth));
            Assert.That(mesh.bounds.size.y, Is.GreaterThan(0f).And.LessThanOrEqualTo(maximumHeight));
        }

        private static void AssertFinite(Vector3 value)
        {
            Assert.That(float.IsNaN(value.x) || float.IsInfinity(value.x), Is.False);
            Assert.That(float.IsNaN(value.y) || float.IsInfinity(value.y), Is.False);
            Assert.That(float.IsNaN(value.z) || float.IsInfinity(value.z), Is.False);
        }

        private static bool MeshCovers(Vector3[] vertices, int[] triangles, Vector3 point)
        {
            const float tolerance = 0.0001f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                if (Mathf.Abs(Cross(a, b, c)) < tolerance) continue;
                float first = Cross(a, b, point);
                float second = Cross(b, c, point);
                float third = Cross(c, a, point);
                if ((first >= -tolerance && second >= -tolerance && third >= -tolerance)
                    || (first <= tolerance && second <= tolerance && third <= tolerance)) return true;
            }
            return false;
        }

        private static float Cross(Vector3 a, Vector3 b, Vector3 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }
    }
}
