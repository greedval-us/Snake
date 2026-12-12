using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class RibbonPolishTests
    {
        private GameObject owner;
        private SnakeRibbon ribbon;
        private NeonArt art;

        [SetUp]
        public void SetUp()
        {
            art = Resources.Load<NeonArt>("NeonArt");
            Assert.That(art, Is.Not.Null);
            owner = new GameObject("Tail continuity test");
            ribbon = owner.AddComponent<SnakeRibbon>();
            ribbon.Initialize(art);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(owner);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void FirstRenderFacesAlongTheSnakeWithoutAnEarlierPose()
        {
            var cells = new[] { new Vector2Int(4, 5), new Vector2Int(4, 4), new Vector2Int(4, 3) };
            ribbon.Render(cells, Vector3.zero, 1f, false, .2f, 12, 16);
            Assert.That(Vector3.Dot(owner.transform.Find("Head").right, Vector3.up), Is.GreaterThan(.999f));
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        public void BodyMeshContinuesThroughTailCellInEveryDirection(int x, int y)
        {
            var direction = new Vector2Int(x, y);
            var tailCell = new Vector2Int(5, 6);
            var cells = new[] { tailCell + direction * 3, tailCell + direction * 2, tailCell + direction, tailCell };
            Vector3 origin = new Vector3(2, -1, 0);
            const float size = 0.75f;
            ribbon.Render(cells, origin, size, true, 0.2f, 12, 16);

            Vector3 tailCenter = origin + new Vector3(tailCell.x, tailCell.y, 0) * size;
            Vector3 outward = new Vector3(-x, -y, 0);
            Assert.That(MeshCovers(ribbon.GeneratedMesh, tailCenter), Is.True,
                "The body material must cover the tail cell, without a separate painted tail.");
            Assert.That(MeshCovers(ribbon.GeneratedMesh, tailCenter + outward * size * 0.2f), Is.True,
                "The same mesh must continue outward into the tapered tip.");
            foreach (var sprite in owner.GetComponentsInChildren<SpriteRenderer>())
                Assert.That(sprite.sprite, Is.Not.EqualTo(art.SnakeTail), "The mismatched tail sprite must not overlay the taper.");
        }

        [Test]
        public void TailNarrowsContinuouslyToOneTipUsingTheBodyTexture()
        {
            var cells = new[] { new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4) };
            ribbon.Render(cells, Vector3.zero, 1, true, 0.2f, 10, 16);
            Mesh mesh = ribbon.GeneratedMesh;
            Vector3[] vertices = mesh.vertices;
            float previousWidth = float.PositiveInfinity;
            bool foundTaper = false;
            for (int i = 0; i < vertices.Length; i += 2)
            {
                Vector3 center = (vertices[i] + vertices[i + 1]) * 0.5f;
                float width = Vector3.Distance(vertices[i], vertices[i + 1]);
                if (center.x > 1.65f) continue;
                Assert.That(width, Is.LessThanOrEqualTo(previousWidth + 0.0001f), "A tail must not swell or step wider toward its tip.");
                if (width < 0.45f && width > 0.02f) foundTaper = true;
                previousWidth = width;
            }
            Assert.That(foundTaper, Is.True, "Several mesh rows must form a gradual taper.");
            Assert.That(previousWidth, Is.LessThan(0.001f), "Both sides of the ribbon must meet at one tip.");
            Assert.That((vertices[vertices.Length - 2] + vertices[vertices.Length - 1]).x * 0.5f, Is.LessThan(0.7f));
            var classicArt = CosmeticArt.Load("classic");
            Texture expectedTexture = classicArt != null ? classicArt.Atlas : art.SnakeBody.texture;
            Assert.That(owner.GetComponent<MeshRenderer>().sharedMaterial.mainTexture, Is.SameAs(expectedTexture));
            for (int i = 4; i < vertices.Length; i += 4)
            {
                Assert.That(Vector3.Distance(vertices[i - 2], vertices[i]), Is.LessThan(0.0001f));
                Assert.That(Vector3.Distance(vertices[i - 1], vertices[i + 1]), Is.LessThan(0.0001f));
            }
        }

        [TestCase("classic", 1)]
        [TestCase("robot", -1)]
        [TestCase("mint", -1)]
        public void BothShouldersMeetThePaintedHeadThroughoutTheTurn(string style, int turn)
        {
            var look = CosmeticCatalog.Get(style);
            var skin = CosmeticArt.Load(style);
            ribbon.ApplyCosmetic(look);
            const float size = .75f;
            var cells = new[] { new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4) };
            ribbon.Render(cells, Vector3.one, size, true, .2f, 12, 16);
            var head = owner.GetComponentInChildren<SpriteRenderer>().transform;
            Vector3 straightSocket = owner.transform.InverseTransformPoint(head.TransformPoint(skin.HeadNeck));

            ribbon.ShowTurn(new Vector2Int(0, turn), .2f);
            Vector3 socket = owner.transform.InverseTransformPoint(head.TransformPoint(skin.HeadNeck));
            Assert.That(Vector3.Distance(socket, straightSocket), Is.LessThan(.0001f),
                "Accepting input must not move the neck attachment.");
            var after = new[] { cells[0] + new Vector2Int(0, turn), cells[0], cells[1], cells[2] };
            bool sawBend = false;
            for (int frame = 0; frame < 32; frame++)
            {
                if (frame == 16) ribbon.Render(after, Vector3.one, size, false, .2f, 12, 16);
                AdvanceRibbon(.2f / 16);
                Vector3 forward = head.localRotation * Vector3.right;
                Vector3 across = head.localRotation * Vector3.up;
                sawBend |= forward.x > .15f && forward.y * turn > .15f;
                socket = owner.transform.InverseTransformPoint(head.TransformPoint(skin.HeadNeck));
                float diameter = size * look.BodyDiameter;
                Mesh mesh = ribbon.GeneratedMesh;
                Vector3[] vertices = mesh.vertices;
                Assert.That(Mathf.Abs(Vector3.Dot((vertices[0] - vertices[1]).normalized, forward)), Is.LessThan(.001f));
                foreach (float shoulder in new[] { -.40f, 0f, .40f })
                {
                    Vector3 underSprite = socket + forward * (.06f * diameter) + across * (shoulder * diameter);
                    Assert.That(MeshCovers(mesh, underSprite), Is.True,
                        "The ribbon must extend beneath both opaque sides of the authored neck.");
                }
            }
            Assert.That(sawBend, Is.True, "The shoulders should be exercised at an intermediate angle.");
        }

        [TestCase(1f)]
        [TestCase(2f)]
        public void BufferedCornersKeepThePaintedHeadFacingAlongItsTravel(float speed)
        {
            const float tick = .32f;
            const int samplesPerTick = 32;
            const int commitUp = samplesPerTick * 3 / 4;
            const int commitLeft = commitUp + samplesPerTick;
            var cells = new[] { new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4) };
            var towardCorner = new[] { cells[0] + Vector2Int.right, cells[0], cells[1], cells[2] };
            var upward = new[] { towardCorner[0] + Vector2Int.up, towardCorner[0], towardCorner[1], towardCorner[2] };
            var leftward = new[] { upward[0] + Vector2Int.left, upward[0], upward[1], upward[2] };
            ribbon.ApplyCosmetic(CosmeticCatalog.Get("robot"));
            typeof(SnakeRibbon).GetProperty("PlaybackRate", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(ribbon, speed);
            ribbon.Render(cells, Vector3.zero, 1f, true, tick, 12, 16);
            ribbon.Render(towardCorner, Vector3.zero, 1f, false, tick, 12, 16);
            AdvanceRibbon(tick * .25f / speed);
            var head = owner.GetComponentInChildren<SpriteRenderer>().transform;
            bool sawUpRight = false, sawUpLeft = false;
            for (int frame = 0; frame < commitLeft + samplesPerTick; frame++)
            {
                Vector3 before = head.localPosition;
                Vector3 facing = head.right;
                if (frame == 0) ribbon.ShowTurn(Vector2Int.up, tick * .75f);
                if (frame == commitUp)
                {
                    ribbon.Render(upward, Vector3.zero, 1f, false, tick, 12, 16);
                    ribbon.ShowTurn(Vector2Int.left, tick);
                }
                if (frame == commitLeft) ribbon.Render(leftward, Vector3.zero, 1f, false, tick, 12, 16);
                Assert.That(Vector3.Distance(before, head.localPosition), Is.LessThan(.0001f), "Pose jumped on frame " + frame);
                Assert.That(Vector3.Angle(facing, head.right), Is.LessThan(.1f), "Facing snapped on frame " + frame);

                AdvanceRibbon(tick / (samplesPerTick * speed));
                Vector3 travel = head.localPosition - before;
                Assert.That(Vector3.Angle(facing, head.right), Is.LessThan(23f), "Abrupt turn on frame " + frame);
                if (travel.sqrMagnitude > .000001f)
                    Assert.That(Vector3.Angle(travel, facing + head.right), Is.LessThan(16f),
                        "The head slid away from the direction it was facing on frame " + frame);
                sawUpRight |= head.right.y > .25f && head.right.x > .25f;
                sawUpLeft |= head.right.y > .25f && head.right.x < -.25f;
            }
            Assert.That(sawUpRight && sawUpLeft, Is.True, "Both corners must contain a visible intermediate heading.");
            Assert.That(Vector3.Dot(head.right, Vector3.left), Is.GreaterThan(.95f));
            Assert.That(head.localPosition.y, Is.EqualTo(leftward[0].y).Within(.2f));
        }

        private void AdvanceRibbon(float seconds)
        {
            typeof(SnakeRibbon).GetMethod("AdvanceAnimation", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(ribbon, new object[] { seconds });
        }

        [Test]
        public void TheMiddleOfTheBodyFollowsTheSameCornerThroughoutTheStep()
        {
            var corner = new Vector2Int(5, 7);
            var before = new[]
            {
                new Vector2Int(9, 7), new Vector2Int(8, 7), new Vector2Int(7, 7), new Vector2Int(6, 7), corner,
                new Vector2Int(5, 6), new Vector2Int(5, 5), new Vector2Int(5, 4), new Vector2Int(5, 3), new Vector2Int(5, 2)
            };
            var after = new Vector2Int[before.Length];
            after[0] = before[0] + Vector2Int.right;
            System.Array.Copy(before, 0, after, 1, before.Length - 1);
            const float tick = .32f;
            ribbon.Render(before, Vector3.zero, 1f, true, tick, 12, 16);
            Vector3 cornerCenter = new Vector3(corner.x, corner.y, 0);
            float restingDistance = DistanceToCenterline(ribbon.GeneratedMesh, cornerCenter);
            Assert.That(restingDistance, Is.LessThan(.25f), "The resting spine must follow the corner cell.");
            ribbon.Render(after, Vector3.zero, 1f, false, tick, 12, 16);
            for (int quarter = 1; quarter <= 4; quarter++)
            {
                AdvanceRibbon(tick * .25f);
                Assert.That(DistanceToCenterline(ribbon.GeneratedMesh, cornerCenter), Is.EqualTo(restingDistance).Within(.04f),
                    "The bend must stay in place while the body travels through it. Quarter " + quarter);
            }
        }

        private static float DistanceToCenterline(Mesh mesh, Vector3 point)
        {
            var vertices = mesh.vertices;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < vertices.Length; i += 4)
            {
                Vector3 start = (vertices[i] + vertices[i + 1]) * .5f;
                Vector3 end = (vertices[i + 2] + vertices[i + 3]) * .5f;
                Vector3 span = end - start;
                float t = Mathf.Clamp01(Vector3.Dot(point - start, span) / span.sqrMagnitude);
                closest = Mathf.Min(closest, Vector3.Distance(point, start + t * span));
            }
            return closest;
        }

        [Test]
        public void ALastMomentTurnContinuesThroughTheGridStep()
        {
            const float tick = .32f;
            const float remaining = tick * .01f;
            var cells = new[] { new Vector2Int(4, 4), new Vector2Int(3, 4), new Vector2Int(2, 4) };
            var right = new[] { cells[0] + Vector2Int.right, cells[0], cells[1] };
            var up = new[] { right[0] + Vector2Int.up, right[0], right[1] };
            ribbon.Render(cells, Vector3.zero, 1f, true, tick, 12, 16);
            ribbon.Render(right, Vector3.zero, 1f, false, tick, 12, 16);
            AdvanceRibbon(tick - remaining);
            var head = owner.GetComponentInChildren<SpriteRenderer>().transform;
            Vector3 before = head.localPosition;
            ribbon.ShowTurn(Vector2Int.up, remaining);
            AdvanceRibbon(remaining);
            Assert.That(Vector3.Angle(Vector3.right, head.right), Is.LessThan(23f),
                "The last 1% of a tick must not compress an entire right-angle turn into one frame.");
            Assert.That(Vector3.Distance(before, head.localPosition), Is.LessThan(.07f));
            Vector3 facingAtStep = head.right;
            Vector3 positionAtStep = head.localPosition;
            ribbon.Render(up, Vector3.zero, 1f, false, tick, 12, 16);
            Assert.That(Vector3.Angle(facingAtStep, head.right), Is.LessThan(.1f));
            Assert.That(Vector3.Distance(positionAtStep, head.localPosition), Is.LessThan(.0001f));
            for (int i = 0; i < 32; i++) AdvanceRibbon(tick / 32);
            Assert.That(head.right.y, Is.GreaterThan(.95f));
        }

        [Test]
        public void TurningAfterWrapKeepsTheHeadAndMeshAtTheBoardEdges()
        {
            const float tick = .3f;
            var before = new[] { new Vector2Int(11, 5), new Vector2Int(10, 5), new Vector2Int(9, 5) };
            var wrapped = new[] { new Vector2Int(0, 5), before[0], before[1] };
            var upward = new[] { new Vector2Int(0, 6), wrapped[0], wrapped[1] };
            ribbon.Render(before, Vector3.zero, 1f, true, tick, 12, 16);
            ribbon.Render(wrapped, Vector3.zero, 1f, false, tick, 12, 16);
            var head = owner.GetComponentInChildren<SpriteRenderer>().transform;
            for (int frame = 0; frame < 32; frame++)
            {
                if (frame == 8) ribbon.ShowTurn(Vector2Int.up, tick * .5f);
                if (frame == 16) ribbon.Render(upward, Vector3.zero, 1f, false, tick, 12, 16);
                AdvanceRibbon(tick / 16);
                Assert.That(head.localPosition.x < 1f || head.localPosition.x > 10f, Is.True,
                    "Wrapping during a turn must not show a head crossing the middle of the board.");
                Vector3[] vertices = ribbon.GeneratedMesh.vertices;
                int[] triangles = ribbon.GeneratedMesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    float a = vertices[triangles[i]].x;
                    float b = vertices[triangles[i + 1]].x;
                    float c = vertices[triangles[i + 2]].x;
                    Assert.That(Mathf.Max(a, Mathf.Max(b, c)) - Mathf.Min(a, Mathf.Min(b, c)), Is.LessThan(2f));
                }
            }
            Assert.That(head.right.y, Is.GreaterThan(.95f));
            Assert.That(head.localPosition.y, Is.EqualTo(6f).Within(.2f));
        }

        [Test]
        public void AnIsolatedWrappedTailStillGetsATaperWithoutAnArenaSpanningTriangle()
        {
            var cells = new[]
            {
                new Vector2Int(3, 4), new Vector2Int(2, 4), new Vector2Int(1, 4),
                new Vector2Int(0, 4), new Vector2Int(9, 4)
            };
            ribbon.Render(cells, Vector3.zero, 1, true, 0.2f, 10, 16);
            Mesh mesh = ribbon.GeneratedMesh;
            Assert.That(ribbon.VisibleSections, Is.EqualTo(2));
            Assert.That(MeshCovers(mesh, new Vector3(9, 4, 0)), Is.True);
            Assert.That(MeshCovers(mesh, new Vector3(8.8f, 4, 0)), Is.True);
            Vector3[] vertices = mesh.vertices;
            Assert.That(Vector3.Distance(vertices[vertices.Length - 2], vertices[vertices.Length - 1]), Is.LessThan(0.001f));
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Assert.That(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Is.LessThan(2f));
            }
        }

        private static bool MeshCovers(Mesh mesh, Vector3 point)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                if (Mathf.Abs(Cross(a, b, c)) < 0.000001f) continue;
                float ab = Cross(a, b, point), bc = Cross(b, c, point), ca = Cross(c, a, point);
                if (ab >= -0.00001f && bc >= -0.00001f && ca >= -0.00001f || ab <= 0.00001f && bc <= 0.00001f && ca <= 0.00001f) return true;
            }
            return false;
        }

        private static float Cross(Vector3 a, Vector3 b, Vector3 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
