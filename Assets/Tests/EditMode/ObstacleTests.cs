using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class ObstacleTests
    {
        [Test]
        public void AllModesOfferObstaclesFromTheFirstAttempt()
        {
            var modes = new GameModeManager();
            foreach (GameMode mode in new[] { GameMode.Classic, GameMode.Timed, GameMode.Daily })
            {
                modes.Configure(mode, .3f, 5, new System.DateTime(2026, 10, 11));
                Assert.That(modes.ObstacleCount, Is.InRange(8, 12), mode.ToString());
            }
            Assert.That(CampaignCatalog.Get(1).ObstacleCount, Is.EqualTo(3));
            Assert.That(CampaignCatalog.Get(30).ObstacleCount, Is.EqualTo(17));
        }

        [TestCase(4, 4)]
        [TestCase(5, 5)]
        [TestCase(6, 8)]
        public void SmallBoardsRetainAmpleOpenTerrainEvenWhenTooManyObstaclesAreRequested(int width, int height)
        {
            var grid = new GridManager(width, height);
            var snake = new SnakeController(grid, Mathf.Min(width, 4));
            for (int seed = 0; seed < 24; seed++)
            {
                var obstacles = new ObstacleManager(grid, new System.Random(seed));
                obstacles.GrowTo(grid.Capacity, snake.Cells, null, snake.Direction);
                Assert.That(obstacles.Cells.Count, Is.LessThanOrEqualTo(grid.Capacity / 5), "seed " + seed);
                Assert.That(Reachable(grid, snake.Cells[0], null, obstacles.Cells).Count,
                    Is.EqualTo(grid.Capacity - obstacles.Cells.Count));
                Assert.That(obstacles.Contains(grid.Wrap(snake.Cells[0] + snake.Direction)), Is.False);
                Assert.That(obstacles.Contains(grid.Wrap(snake.Cells[0] + snake.Direction * 2)), Is.False);
            }
        }

        [TestCase(10, 16)]
        [TestCase(12, 16)]
        public void DenseLayoutsKeepLettersReachableWithoutCreatingSingleExitTerrainPockets(int width, int height)
        {
            var grid = new GridManager(width, height);
            var snake = new SnakeController(grid);
            for (int seed = 0; seed < 64; seed++)
            {
                var letters = new LetterSpawner(grid, new System.Random(seed ^ 71));
                letters.EnsureLetters('К', 6, snake.Cells);
                var obstacles = new ObstacleManager(grid, new System.Random(seed));
                Assert.That(obstacles.GrowTo(24, snake.Cells, letters.Letters, snake.Direction), Is.EqualTo(24), "seed " + seed);
                var reachable = Reachable(grid, snake.Cells[0], snake.Cells, obstacles.Cells);
                foreach (var letter in letters.Letters)
                    Assert.That(reachable.Contains(letter.Key), Is.True, "seed " + seed + " letter " + letter.Key);
                for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (obstacles.Contains(cell)) continue;
                        int exits = 0;
                        foreach (Vector2Int delta in new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left })
                            if (grid.Contains(cell + delta) && !obstacles.Contains(cell + delta)) exits++;
                        Assert.That(exits, Is.GreaterThanOrEqualTo(2), "seed " + seed + " cell " + cell);
                    }
            }
        }

        [TestCase(1)]
        [TestCase(300)]
        [TestCase(20261005)]
        public void ObstaclesAvoidSnakeLettersAndKeepAllTerrainConnected(int seed)
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            var letters = new LetterSpawner(grid, new System.Random(seed ^ 71));
            letters.EnsureLetters('К', 6, snake.Cells);
            var obstacles = new ObstacleManager(grid, new System.Random(seed));
            Assert.That(obstacles.GrowTo(10, snake.Cells, letters.Letters, snake.Direction), Is.EqualTo(10));
            Assert.That(obstacles.Cells.Count, Is.EqualTo(10));
            foreach (Vector2Int blocked in obstacles.Cells)
            {
                Assert.That(grid.Contains(blocked), Is.True);
                Assert.That(letters.Letters.ContainsKey(blocked), Is.False);
                for (int i = 0; i < snake.Cells.Count; i++)
                    Assert.That(blocked, Is.Not.EqualTo(snake.Cells[i]));
            }
            Assert.That(obstacles.Contains(grid.Wrap(snake.Cells[0] + snake.Direction)), Is.False);
            Assert.That(obstacles.Contains(grid.Wrap(snake.Cells[0] + snake.Direction * 2)), Is.False);
            Assert.That(Reachable(grid, snake.Cells[0], null, obstacles.Cells).Count,
                Is.EqualTo(grid.Capacity - obstacles.Cells.Count));
        }

        [Test]
        public void ObstaclesProtectTheTwoStepCorridorAcrossAWrappedEdge()
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            for (int i = 0; i < 4; i++)
                Assert.That(snake.TryStep(false, false, out string reason), Is.True, reason);
            Assert.That(snake.Cells[0].x, Is.EqualTo(9));
            var obstacles = new ObstacleManager(grid, new System.Random(18));
            Assert.That(obstacles.GrowTo(10, snake.Cells, null, snake.Direction), Is.EqualTo(10));
            Assert.That(obstacles.Contains(new Vector2Int(0, snake.Cells[0].y)), Is.False);
            Assert.That(obstacles.Contains(new Vector2Int(1, snake.Cells[0].y)), Is.False);
        }

        [Test]
        public void GrowingObstacleSetsPersistAndRepeatWithTheSameSeed()
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            var first = new ObstacleManager(grid, new System.Random(20261005));
            var second = new ObstacleManager(grid, new System.Random(20261005));
            Assert.That(first.GrowTo(2, snake.Cells, null, snake.Direction), Is.EqualTo(2));
            Assert.That(second.GrowTo(2, snake.Cells, null, snake.Direction), Is.EqualTo(2));
            var initial = new List<Vector2Int>(first.Cells);
            CollectionAssert.AreEquivalent(first.Cells, second.Cells);
            Assert.That(first.GrowTo(6, snake.Cells, null, snake.Direction), Is.EqualTo(4));
            Assert.That(second.GrowTo(6, snake.Cells, null, snake.Direction), Is.EqualTo(4));
            CollectionAssert.AreEquivalent(first.Cells, second.Cells);
            foreach (Vector2Int cell in initial) Assert.That(first.Contains(cell), Is.True);
            Assert.That(first.GrowTo(3, snake.Cells, null, snake.Direction), Is.Zero);
            Assert.That(first.Cells.Count, Is.EqualTo(6));
            first.Reset();
            Assert.That(first.Cells.Count, Is.Zero);
        }

        [Test]
        public void AccessibleLettersRemainReachableThroughANarrowSnakeGap()
        {
            var grid = new GridManager(10, 8);
            var snake = new List<Vector2Int> { new Vector2Int(2, 4) };
            for (int y = 0; y < grid.Height; y++)
                if (y != 4) snake.Add(new Vector2Int(4, y));
            var letters = new Dictionary<Vector2Int, char>
            {
                [new Vector2Int(7, 4)] = 'К',
                [new Vector2Int(8, 5)] = 'О'
            };
            var before = Reachable(grid, snake[0], snake, null);
            var obstacles = new ObstacleManager(grid, new System.Random(311));
            Assert.That(obstacles.GrowTo(10, snake, letters, Vector2Int.right), Is.EqualTo(10));
            var after = Reachable(grid, snake[0], snake, obstacles.Cells);
            foreach (Vector2Int cell in before)
                if (!obstacles.Contains(cell)) Assert.That(after.Contains(cell), Is.True, cell.ToString());
            foreach (var letter in letters) Assert.That(after.Contains(letter.Key), Is.True);
        }

        [Test]
        public void ANearlyFullSnakeLeavesNoRoomForNewObstacles()
        {
            var grid = new GridManager(4, 4);
            var snake = new SnakeController(grid, 12);
            var obstacles = new ObstacleManager(grid, new System.Random(40));
            Assert.That(obstacles.GrowTo(10, snake.Cells, null, snake.Direction), Is.Zero);
            Assert.That(obstacles.Cells.Count, Is.Zero);
        }

        [Test]
        public void SnakeCollisionsIncludeObstaclesAndKeepTheFailedStepUnchanged()
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            snake.QueueDirection(Vector2Int.up);
            Vector2Int previous = snake.Cells[0];
            var blocked = new HashSet<Vector2Int> { snake.NextCell(false) };
            Assert.That(snake.TryStep(true, false, out string reason, blocked), Is.False);
            Assert.That(reason, Is.EqualTo("Столкновение с препятствием"));
            Assert.That(snake.Cells[0], Is.EqualTo(previous));
            Assert.That(snake.Length, Is.EqualTo(4));
            Assert.That(snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
        }

        [Test]
        public void LettersRespectTheLiveObstacleCollectionAndRejectBlockedPlacement()
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            var blocked = new HashSet<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(9, 15) };
            var letters = new LetterSpawner(grid, new System.Random(120), blocked);
            Assert.That(letters.AddAt(new Vector2Int(0, 0), 'К'), Is.False);
            Assert.That(letters.AddAt(new Vector2Int(1, 0), 'К'), Is.True);
            blocked.Add(new Vector2Int(1, 0));
            foreach (char required in "КОТЁЖИК")
            {
                letters.EnsureLetters(required, 6, snake.Cells);
                Assert.That(letters.Letters.Count, Is.EqualTo(6));
                Assert.That(letters.Letters.Values, Does.Contain(required));
                foreach (var letter in letters.Letters)
                    Assert.That(blocked.Contains(letter.Key), Is.False);
            }
        }

        [Test]
        public void AnUnreachableRequiredLetterGetsAnAccessibleReplacement()
        {
            var grid = new GridManager(5, 5);
            var snake = new List<Vector2Int> { new Vector2Int(1, 2) };
            for (int y = 0; y < 5; y++) snake.Add(new Vector2Int(2, y));
            var letters = new LetterSpawner(grid, new System.Random(133));
            Assert.That(letters.AddAt(new Vector2Int(4, 2), 'К'), Is.True);
            Assert.That(letters.AddAt(new Vector2Int(0, 0), 'А'), Is.True);
            letters.EnsureLetters('К', 2, snake);
            Assert.That(letters.Letters[new Vector2Int(0, 0)], Is.EqualTo('К'));
            Assert.That(letters.Letters.Count, Is.EqualTo(2));
        }

        [Test]
        public void GridFreeCellSearchHonoursObstacles()
        {
            var grid = new GridManager(2, 2);
            var blocked = new HashSet<Vector2Int>
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1)
            };
            Assert.That(grid.IsFree(new Vector2Int(0, 0), null, null, blocked), Is.False);
            Assert.That(grid.TryGetRandomFree(null, null, new System.Random(15), out Vector2Int cell, blocked), Is.True);
            Assert.That(cell, Is.EqualTo(new Vector2Int(1, 1)));
            blocked.Add(cell);
            Assert.That(grid.TryGetRandomFree(null, null, new System.Random(15), out _, blocked), Is.False);
        }

        private static HashSet<Vector2Int> Reachable(GridManager grid, Vector2Int start,
            IReadOnlyList<Vector2Int> snake, IReadOnlyCollection<Vector2Int> obstacles)
        {
            var blocked = obstacles == null ? new HashSet<Vector2Int>() : new HashSet<Vector2Int>(obstacles);
            if (snake != null)
                for (int i = 0; i < snake.Count; i++)
                    if (snake[i] != start) blocked.Add(snake[i]);
            var reached = new HashSet<Vector2Int> { start };
            var pending = new Queue<Vector2Int>();
            var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                Vector2Int current = pending.Dequeue();
                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int next = current + directions[i];
                    if (grid.Contains(next) && !blocked.Contains(next) && reached.Add(next)) pending.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
