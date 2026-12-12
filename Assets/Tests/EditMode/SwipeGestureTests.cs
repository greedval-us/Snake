using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class SwipeGestureTests
    {
        [Test]
        public void ThresholdUsesLogicalPixelsAndFallsBackForMissingOrImplausibleDpi()
        {
            Assert.That(SnakeInput.CalculateSwipeThresholdPixels(20f, 160f, new Vector2(1080, 1920)), Is.EqualTo(20f));
            Assert.That(SnakeInput.CalculateSwipeThresholdPixels(20f, 320f, new Vector2(1080, 1920)), Is.EqualTo(40f));
            foreach (float dpi in new[] { 0f, -1f, float.NaN, float.PositiveInfinity, 3000f })
                Assert.That(SnakeInput.CalculateSwipeThresholdPixels(20f, dpi, new Vector2(1080, 1920)), Is.EqualTo(40f));
            Assert.That(SnakeInput.CalculateSwipeThresholdPixels(20f, 0f, Vector2.zero), Is.EqualTo(20f));
        }

        [Test]
        public void ShortCleanFlickCommitsOnReleaseButSmallMotionDoesNot()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(Vector2.zero);
            Assert.That(gesture.Move(new Vector2(0, 13), 20f, false, out _), Is.False);
            Assert.That(gesture.Move(new Vector2(0, 13), 20f, true, out var direction), Is.True);
            Assert.That(direction, Is.EqualTo(Vector2Int.up));
            Assert.That(gesture.IsTracking, Is.False);
            gesture.Begin(Vector2.zero);
            Assert.That(gesture.Move(new Vector2(0, 8), 20f, true, out _), Is.False);
        }

        [Test]
        public void NearlyDiagonalNoiseWaitsUntilAnAxisIsClear()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(Vector2.zero);
            Assert.That(gesture.Move(new Vector2(25, 24), 20f, false, out _), Is.False);
            Assert.That(gesture.Move(new Vector2(35, 37), 20f, false, out _), Is.False);
            Assert.That(gesture.Move(new Vector2(40, 10), 20f, false, out var direction), Is.True);
            Assert.That(direction, Is.EqualTo(Vector2Int.right));
            Assert.That(gesture.Move(new Vector2(40, 10), 20f, true, out _), Is.False, "Releasing without a new segment must not repeat a turn.");
        }

        [Test]
        public void HeldFingerDrawsSeveralCornersWithoutLifting()
        {
            var gesture = new SwipeGesture();
            Vector2 position = Vector2.zero;
            gesture.Begin(position);
            foreach (var expected in new[] { Vector2Int.up, Vector2Int.left, Vector2Int.down })
            {
                position += (Vector2)expected * 21f;
                Assert.That(gesture.Move(position, 20f, false, out var actual), Is.True);
                Assert.That(actual, Is.EqualTo(expected));
            }
        }

        [Test]
        public void ResetRequiresANewPressBeforeMotionCanTurn()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(Vector2.zero);
            gesture.Reset();
            Assert.That(gesture.Move(new Vector2(0, 100), 20f, false, out _), Is.False);
            gesture.Begin(new Vector2(0, 100));
            Assert.That(gesture.Move(new Vector2(-21, 100), 20f, false, out var direction), Is.True);
            Assert.That(direction, Is.EqualTo(Vector2Int.left));
        }
    }
}
