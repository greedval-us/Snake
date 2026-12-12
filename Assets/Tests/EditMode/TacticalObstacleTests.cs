using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class TacticalObstacleTests
    {
        [TestCase(10, 16, 10)]
        [TestCase(10, 16, 12)]
        [TestCase(12, 16, 10)]
        [TestCase(12, 16, 12)]
        public void OpeningBarriersOfferOppositeSidePassagesWithRoomToTurn(int width, int height, int desired)
        {
            var grid = new GridManager(width, height);
            var snake = StartingSnake(width, height);
            for (int seed = 0; seed < 24; seed++)
            {
                var obstacles = new ObstacleManager(grid, new System.Random(seed));
                Assert.That(obstacles.GrowTo(desired, snake, null, Vector2Int.right), Is.EqualTo(desired));
                int minimumWallLength = Mathf.Min(width / 2, desired / 2);
                int longestWall = 0;
                int leftPassage = -1;
                int rightPassage = -1;
                for (int y = 2; y < height - 2; y++)
                {
                    int leftWall = 0;
                    while (leftWall < width && obstacles.Contains(new Vector2Int(leftWall, y))) leftWall++;
                    int rightWall = 0;
                    while (rightWall < width && obstacles.Contains(new Vector2Int(width - 1 - rightWall, y))) rightWall++;
                    longestWall = Mathf.Max(longestWall, leftWall, rightWall);
                    if (leftWall >= minimumWallLength) rightPassage = y;
                    if (rightWall >= minimumWallLength) leftPassage = y;
                }
                Assert.That(longestWall, Is.GreaterThanOrEqualTo(minimumWallLength), "seed " + seed);
                Assert.That(leftPassage, Is.GreaterThanOrEqualTo(0), "A wall must lead around its left end, seed " + seed);
                Assert.That(rightPassage, Is.GreaterThanOrEqualTo(0), "A second wall must lead around its right end, seed " + seed);
                Assert.That(Mathf.Abs(leftPassage - rightPassage), Is.GreaterThanOrEqualTo(3), "Passages need room to turn, seed " + seed);
            }
        }

        [Test]
        public void BarriersLeaveEveryWordLetterReachableAndProtectTheStartingCorridor()
        {
            var grid = new GridManager(12, 16);
            var snake = StartingSnake(12, 16);
            var letters = new Dictionary<Vector2Int, char>
            {
                [new Vector2Int(0, 3)] = 'П',
                [new Vector2Int(11, 4)] = 'Р',
                [new Vector2Int(3, 12)] = 'И',
                [new Vector2Int(8, 13)] = 'В',
                [new Vector2Int(6, 0)] = 'Е',
                [new Vector2Int(5, 15)] = 'Т'
            };
            for (int seed = 0; seed < 24; seed++)
            {
                var obstacles = new ObstacleManager(grid, new System.Random(seed));
                obstacles.GrowTo(24, snake, letters, Vector2Int.right);
                var reachable = Reachable(grid, snake[0], snake, obstacles.Cells);
                foreach (var letter in letters)
                {
                    Assert.That(obstacles.Contains(letter.Key), Is.False, "seed " + seed);
                    Assert.That(reachable.Contains(letter.Key), Is.True, "seed " + seed + " letter " + letter.Key);
                }
                Assert.That(obstacles.Contains(grid.Wrap(snake[0] + Vector2Int.right)), Is.False);
                Assert.That(obstacles.Contains(grid.Wrap(snake[0] + Vector2Int.right * 2)), Is.False);
            }
        }

        [TestCase(1, 12)]
        [TestCase(12, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 4)]
        public void NarrowBoardsStopSafelyWithoutClosingTheOnlyRoute(int width, int height)
        {
            var grid = new GridManager(width, height);
            var snake = new List<Vector2Int> { new Vector2Int(width / 2, height / 2) };
            var obstacles = new ObstacleManager(grid, new System.Random(13));
            obstacles.GrowTo(int.MaxValue, snake, null, Vector2Int.right);
            Assert.That(Reachable(grid, snake[0], null, obstacles.Cells).Count,
                Is.EqualTo(grid.Capacity - obstacles.Cells.Count));
        }

        [Test]
        public void WholeWallsPreserveSpaceForLettersAndTheSnakesNextTurns()
        {
            var grid = new GridManager(12, 16);
            var snake = StartingSnake(12, 16);
            var letters = new Dictionary<Vector2Int, char>();
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 12; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (snake.Contains(cell) || cell == new Vector2Int(0, 0)
                        || (y == 3 && x < 6) || (y == 12 && x >= 6)) continue;
                    letters.Add(cell, 'К');
                }
            var obstacles = new ObstacleManager(grid, new System.Random(13));
            obstacles.GrowTo(12, snake, letters, Vector2Int.right);
            Assert.That(grid.Capacity - snake.Count - letters.Count - obstacles.Cells.Count,
                Is.GreaterThanOrEqualTo(3));
        }

        private static List<Vector2Int> StartingSnake(int width, int height)
        {
            int x = width / 2;
            int y = height / 2;
            return new List<Vector2Int>
            {
                new Vector2Int(x, y), new Vector2Int(x - 1, y),
                new Vector2Int(x - 2, y), new Vector2Int(x - 3, y)
            };
        }

        private static HashSet<Vector2Int> Reachable(GridManager grid, Vector2Int start,
            IReadOnlyList<Vector2Int> snake, IReadOnlyCollection<Vector2Int> obstacles)
        {
            var blocked = new HashSet<Vector2Int>(obstacles);
            if (snake != null)
                for (int i = 1; i < snake.Count; i++) blocked.Add(snake[i]);
            var reached = new HashSet<Vector2Int> { start };
            var pending = new Queue<Vector2Int>();
            var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                Vector2Int current = pending.Dequeue();
                foreach (Vector2Int delta in directions)
                {
                    Vector2Int next = current + delta;
                    if (grid.Contains(next) && !blocked.Contains(next) && reached.Add(next)) pending.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
