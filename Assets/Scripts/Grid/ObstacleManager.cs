using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public sealed class ObstacleManager
    {
        private readonly GridManager grid;
        private readonly System.Random rng;
        private readonly HashSet<Vector2Int> cells = new HashSet<Vector2Int>();
        private readonly bool[] baselineReachable;
        private readonly bool[] candidateReachable;
        private readonly int[] frontier;
        private readonly List<Vector2Int> wallScratch = new List<Vector2Int>();
        private readonly List<Vector2Int> selectedWall = new List<Vector2Int>();
        private readonly bool horizontalWalls;
        private bool nextWallFromHighEdge;
        private int lastWallLine = -1;
        private Vector2Int segmentEnd;
        private Vector2Int segmentDirection;
        private int segmentLength;

        public IReadOnlyCollection<Vector2Int> Cells => cells;

        public ObstacleManager(GridManager grid, System.Random rng)
        {
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
            baselineReachable = new bool[grid.Capacity];
            candidateReachable = new bool[grid.Capacity];
            frontier = new int[grid.Capacity];
            horizontalWalls = grid.Width <= grid.Height;
            nextWallFromHighEdge = rng.Next(2) == 0;
        }

        public bool Contains(Vector2Int cell) => cells.Contains(cell);
        public bool RemoveAt(Vector2Int cell)
        {
            bool removed = cells.Remove(cell);
            if (removed && cell == segmentEnd) segmentLength = 0;
            return removed;
        }

        public void Reset()
        {
            cells.Clear();
            segmentLength = 0;
            lastWallLine = -1;
        }

        public int GrowTo(int desired, IReadOnlyList<Vector2Int> snake,
            IReadOnlyDictionary<Vector2Int, char> letters, Vector2Int direction, Vector2Int? extraSafeCell = null)
        {
            // A dense standard map stays navigable, and custom small boards must not
            // inherit the same absolute obstacle count as the normal 12 x 16 field.
            int densityLimit = (int)((long)grid.Capacity * 17 / 100);
            desired = Math.Min(Math.Max(0, desired), densityLimit);
            int before = cells.Count;
            if (desired <= before) return 0;
            Vector2Int head = snake != null && snake.Count > 0
                ? snake[0] : new Vector2Int(grid.Width / 2, grid.Height / 2);
            Vector2Int firstStep = grid.Wrap(head + direction);
            Vector2Int secondStep = grid.Wrap(head + direction * 2);
            int snakeCount = snake == null ? 0 : snake.Count;
            int letterCount = letters == null ? 0 : letters.Count;
            int wallLength = Math.Min(Math.Min(grid.Width, grid.Height) - 2, Math.Max(3, desired / 2));
            while (cells.Count < desired)
            {
                int freeTerrain = grid.Capacity - snakeCount - cells.Count;
                if (freeTerrain <= Math.Max(6, letterCount + 3)) break;
                int accessible = grid.FillReachable(head, snake, cells, baselineReachable, frontier);
                if (accessible <= Math.Max(3, letterCount + 2)) break;

                // Alternating edge walls leave their passages on opposite sides of
                // the board, making the route through the letters a deliberate choice.
                int wallBudget = Math.Min(desired - cells.Count, freeTerrain - Math.Max(6, letterCount + 3));
                wallBudget = Math.Min(wallBudget, accessible - Math.Max(3, letterCount + 2));
                if (TryAddWall(Math.Min(wallLength, wallBudget), head, firstStep,
                    secondStep, snake, letters, extraSafeCell)) continue;

                int startCount = 0;
                int extensionCount = 0;
                Vector2Int selectedStart = default;
                Vector2Int selectedExtension = default;
                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        var candidate = new Vector2Int(x, y);
                        if (Math.Abs(candidate.x - head.x) + Math.Abs(candidate.y - head.y) <= 2
                            || candidate == firstStep || candidate == secondStep || candidate == extraSafeCell
                            || !grid.IsFree(candidate, snake, letters, cells)) continue;
                        bool extension = IsSegmentExtension(candidate);
                        int adjacent = CountObstacleNeighbours(candidate);
                        // Short straight walls create a route around them. Separate walls
                        // retain a gap; they cannot merge into branches or long barriers.
                        if (adjacent > 0 && (!extension || adjacent != 1)) continue;
                        cells.Add(candidate);
                        bool valid = KeepsNeighbourExits(candidate) && PreservesConnectivity(head, snake);
                        cells.Remove(candidate);
                        if (!valid) continue;
                        if (extension)
                        {
                            extensionCount++;
                            if (rng.Next(extensionCount) == 0) selectedExtension = candidate;
                        }
                        else
                        {
                            startCount++;
                            if (rng.Next(startCount) == 0) selectedStart = candidate;
                        }
                    }
                }
                if (startCount == 0 && extensionCount == 0) break;
                bool extend = extensionCount > 0 && (startCount == 0 || rng.Next(5) != 0);
                Vector2Int selected = extend ? selectedExtension : selectedStart;
                cells.Add(selected);
                segmentDirection = extend ? selected - segmentEnd : Vector2Int.zero;
                segmentLength = extend ? segmentLength + 1 : 1;
                segmentEnd = selected;
            }
            return cells.Count - before;
        }

        private bool TryAddWall(int length, Vector2Int head, Vector2Int firstStep,
            Vector2Int secondStep, IReadOnlyList<Vector2Int> snake,
            IReadOnlyDictionary<Vector2Int, char> letters, Vector2Int? extraSafeCell)
        {
            int cross = horizontalWalls ? grid.Width : grid.Height;
            int depth = horizontalWalls ? grid.Height : grid.Width;
            if (length < 3 || cross < 5 || depth < 7) return false;
            int validCount = 0;
            int selectedLine = -1;
            selectedWall.Clear();
            for (int line = 2; line < depth - 2; line++)
            {
                // At least two open rows between barriers give a growing snake
                // room to turn while it crosses toward the next offset passage.
                if (lastWallLine >= 0 && Math.Abs(line - lastWallLine) < 3) continue;
                wallScratch.Clear();
                for (int index = 0; index < length; index++)
                {
                    int along = nextWallFromHighEdge ? cross - 1 - index : index;
                    var candidate = horizontalWalls ? new Vector2Int(along, line) : new Vector2Int(line, along);
                    if (Math.Abs(candidate.x - head.x) + Math.Abs(candidate.y - head.y) <= 2
                        || candidate == firstStep || candidate == secondStep || candidate == extraSafeCell
                        || !grid.IsFree(candidate, snake, letters, cells)) break;
                    wallScratch.Add(candidate);
                }
                if (wallScratch.Count != length) continue;
                for (int i = 0; i < wallScratch.Count; i++) cells.Add(wallScratch[i]);
                bool valid = PreservesConnectivity(head, snake);
                for (int i = 0; valid && i < wallScratch.Count; i++)
                    valid = KeepsNeighbourExits(wallScratch[i]);
                for (int i = 0; i < wallScratch.Count; i++) cells.Remove(wallScratch[i]);
                if (!valid || rng.Next(++validCount) != 0) continue;
                selectedWall.Clear();
                selectedWall.AddRange(wallScratch);
                selectedLine = line;
            }
            if (selectedLine < 0) return false;
            for (int i = 0; i < selectedWall.Count; i++) cells.Add(selectedWall[i]);
            lastWallLine = selectedLine;
            nextWallFromHighEdge = !nextWallFromHighEdge;
            segmentLength = 0;
            return true;
        }

        private bool IsSegmentExtension(Vector2Int candidate)
        {
            if (segmentLength == 0 || segmentLength >= 3 || !cells.Contains(segmentEnd)) return false;
            Vector2Int delta = candidate - segmentEnd;
            if (Math.Abs(delta.x) + Math.Abs(delta.y) != 1) return false;
            return segmentLength == 1 || delta == segmentDirection;
        }

        private int CountObstacleNeighbours(Vector2Int cell)
        {
            int count = 0;
            if (cells.Contains(cell + Vector2Int.up)) count++;
            if (cells.Contains(cell + Vector2Int.right)) count++;
            if (cells.Contains(cell + Vector2Int.down)) count++;
            if (cells.Contains(cell + Vector2Int.left)) count++;
            return count;
        }

        private bool KeepsNeighbourExits(Vector2Int candidate)
        {
            return HasTwoExits(candidate + Vector2Int.up)
                && HasTwoExits(candidate + Vector2Int.right)
                && HasTwoExits(candidate + Vector2Int.down)
                && HasTwoExits(candidate + Vector2Int.left);
        }

        private bool HasTwoExits(Vector2Int cell)
        {
            if (!grid.Contains(cell) || cells.Contains(cell)) return true;
            int count = 0;
            if (grid.Contains(cell + Vector2Int.up) && !cells.Contains(cell + Vector2Int.up)) count++;
            if (grid.Contains(cell + Vector2Int.right) && !cells.Contains(cell + Vector2Int.right)) count++;
            if (grid.Contains(cell + Vector2Int.down) && !cells.Contains(cell + Vector2Int.down)) count++;
            if (grid.Contains(cell + Vector2Int.left) && !cells.Contains(cell + Vector2Int.left)) count++;
            return count >= 2;
        }

        private bool PreservesConnectivity(Vector2Int head, IReadOnlyList<Vector2Int> snake)
        {
            int terrainCount = grid.FillReachable(head, null, cells, candidateReachable, frontier);
            if (terrainCount != grid.Capacity - cells.Count) return false;
            grid.FillReachable(head, snake, cells, candidateReachable, frontier);
            // Preserve the whole currently accessible region, including existing target letters.
            for (int i = 0; i < grid.Capacity; i++)
                if (baselineReachable[i] && !candidateReachable[i]
                    && !cells.Contains(new Vector2Int(i % grid.Width, i / grid.Width))) return false;
            return true;
        }
    }
}
