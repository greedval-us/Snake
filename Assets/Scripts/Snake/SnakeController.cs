using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public sealed class SnakeController
    {
        private readonly GridManager grid;
        private readonly List<Vector2Int> cells;
        private readonly Vector2Int[] directionQueue = new Vector2Int[2];
        private int queuedCount;
        private int pendingGrowth;

        public IReadOnlyList<Vector2Int> Cells => cells;
        public Vector2Int Direction { get; private set; }
        public Vector2Int PlannedDirection => queuedCount > 0 ? directionQueue[0] : Direction;
        public Vector2Int LastQueuedDirection => queuedCount > 0 ? directionQueue[queuedCount - 1] : Direction;
        public bool HasRoomForTurn => queuedCount < directionQueue.Length;
        public int Length => cells.Count;

        public SnakeController(GridManager grid, int initialLength = 4)
        {
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            cells = new List<Vector2Int>(grid.Capacity);
            Reset(initialLength);
        }

        public void Reset(int length)
        {
            if (length < 1 || length > grid.Capacity)
                throw new ArgumentOutOfRangeException(nameof(length));
            cells.Clear();
            queuedCount = 0;
            pendingGrowth = 0;
            Direction = Vector2Int.right;
            if (length <= grid.Width)
            {
                int headX = Math.Max(grid.Width / 2, Math.Min(length, grid.Width - 2));
                headX = Math.Max(length - 1, headX);
                int headY = grid.Height / 2;
                for (int i = 0; i < length; i++) cells.Add(new Vector2Int(headX - i, headY));
                // A long starting snake can bend its tail one cell to leave both ends an exit.
                if (cells[length - 1].x == 0 && length > 1 && headY > 0 && length < grid.Width)
                    cells[length - 1] = cells[length - 2] + Vector2Int.down;
                return;
            }

            // A continuous serpentine path also permits large custom starting lengths.
            for (int i = length - 1; i >= 0; i--)
            {
                int row = i / grid.Width;
                int column = i % grid.Width;
                cells.Add(new Vector2Int((row & 1) == 0 ? column : grid.Width - 1 - column, row));
            }
            Direction = cells[0] - cells[1];
        }

        internal bool ChooseOpeningDirection(Vector2Int direction)
        {
            if (direction != -Direction) return QueueDirection(direction);
            // Either end can lead until the first move, without moving the body onto a letter or wall.
            cells.Reverse();
            Direction = direction;
            return true;
        }

        public bool QueueDirection(Vector2Int direction)
        {
            if (direction != Vector2Int.up && direction != Vector2Int.down
                && direction != Vector2Int.left && direction != Vector2Int.right) return false;
            Vector2Int previous = LastQueuedDirection;
            if (direction == -previous) return false;
            if (direction == previous) return true;
            if (queuedCount >= directionQueue.Length) return false;
            directionQueue[queuedCount++] = direction;
            return true;
        }

        public void ClearQueuedDirections()
        {
            queuedCount = 0;
        }

        public Vector2Int NextCell(bool wrap)
        {
            Vector2Int next = cells[0] + PlannedDirection;
            return wrap ? grid.Wrap(next) : next;
        }

        public void Grow()
        {
            if (pendingGrowth < grid.Capacity) pendingGrowth++;
        }

        public bool TryRevive(IReadOnlyCollection<Vector2Int> obstacles,
            out IReadOnlyCollection<Vector2Int> safetyCells)
        {
            safetyCells = null;
            int length = Math.Min(cells.Count, grid.Capacity - 2);
            if (length < 1) return false;
            var blocked = obstacles == null ? new HashSet<Vector2Int>() : new HashSet<Vector2Int>(obstacles);
            List<Vector2Int> bestPath = null;
            int bestHead = -1;
            int bestScore = int.MaxValue;
            for (int orientation = 0; orientation < 8; orientation++)
            {
                bool vertical = (orientation & 4) != 0;
                int columns = vertical ? grid.Height : grid.Width;
                int rows = vertical ? grid.Width : grid.Height;
                var path = new List<Vector2Int>(grid.Capacity);
                for (int row = 0; row < rows; row++)
                    for (int index = 0; index < columns; index++)
                    {
                        int column = (row & 1) == 0 ? index : columns - 1 - index;
                        int x = vertical ? row : column;
                        int y = vertical ? column : row;
                        if ((orientation & 1) != 0) x = grid.Width - 1 - x;
                        if ((orientation & 2) != 0) y = grid.Height - 1 - y;
                        path.Add(new Vector2Int(x, y));
                    }
                for (int head = length - 1; head + 2 < path.Count; head++)
                {
                    Vector2Int direction = path[head + 1] - path[head];
                    if (path[head + 2] - path[head + 1] != direction) continue;
                    int overlaps = 0;
                    for (int index = head - length + 1; index <= head + 2; index++)
                        if (blocked.Contains(path[index])) overlaps++;
                    Vector2Int delta = path[head] - cells[0];
                    int score = overlaps * grid.Capacity * 2 + Math.Abs(delta.x) + Math.Abs(delta.y);
                    if (score >= bestScore) continue;
                    bestPath = path;
                    bestHead = head;
                    bestScore = score;
                }
            }
            if (bestPath == null) return false;
            cells.Clear();
            for (int index = bestHead; index > bestHead - length; index--) cells.Add(bestPath[index]);
            Direction = bestPath[bestHead + 1] - bestPath[bestHead];
            queuedCount = 0;
            pendingGrowth = 0;
            var safety = new List<Vector2Int>(length + 2);
            for (int index = bestHead - length + 1; index <= bestHead + 2; index++) safety.Add(bestPath[index]);
            safetyCells = safety;
            return true;
        }

        public bool TryStep(bool grow, bool wrap, out string reason,
            IReadOnlyCollection<Vector2Int> obstacles = null)
        {
            return TryStep(grow, wrap, out reason, out _, obstacles);
        }

        internal bool TryStep(bool grow, bool wrap, out string reason, out string failureReason,
            IReadOnlyCollection<Vector2Int> obstacles)
        {
            Vector2Int direction = PlannedDirection;
            Vector2Int next = cells[0] + direction;
            reason = string.Empty;
            failureReason = null;
            if (wrap) next = grid.Wrap(next);
            else if (!grid.Contains(next))
            {
                failureReason = "wall";
                reason = L10n.Tr("Столкновение со стеной", "You hit a wall");
                return false;
            }

            if (GridManager.IsBlocked(next, obstacles))
            {
                failureReason = "obstacle";
                reason = L10n.Tr("Столкновение с препятствием", "You hit an obstacle");
                return false;
            }

            bool keepTail = grow || pendingGrowth > 0;
            int occupiedCount = keepTail ? cells.Count : cells.Count - 1;
            for (int i = 0; i < occupiedCount; i++)
            {
                if (cells[i] != next) continue;
                failureReason = "self";
                reason = L10n.Tr("Столкновение с хвостом", "You hit your tail");
                return false;
            }

            Direction = direction;
            if (queuedCount > 0)
            {
                directionQueue[0] = directionQueue[1];
                queuedCount--;
            }
            if (keepTail)
            {
                cells.Add(cells[cells.Count - 1]);
                pendingGrowth = Math.Max(0, pendingGrowth + (grow ? 1 : 0) - 1);
            }
            for (int i = cells.Count - 1; i > 0; i--) cells[i] = cells[i - 1];
            cells[0] = next;
            return true;
        }
    }
}
