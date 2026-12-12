using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public sealed class GridManager
    {
        private readonly bool[] unavailableScratch;
        public int Width { get; }
        public int Height { get; }
        public int Capacity { get; }

        public GridManager(int width, int height)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height));
            Width = width;
            Height = height;
            Capacity = checked(width * height);
            unavailableScratch = new bool[Capacity];
        }

        public bool Contains(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Width && cell.y >= 0 && cell.y < Height;
        }

        public Vector2Int Wrap(Vector2Int cell)
        {
            return new Vector2Int((cell.x % Width + Width) % Width, (cell.y % Height + Height) % Height);
        }

        public bool IsFree(Vector2Int cell, IReadOnlyList<Vector2Int> snake,
            IReadOnlyDictionary<Vector2Int, char> letters, IReadOnlyCollection<Vector2Int> blocked = null)
        {
            if (!Contains(cell) || IsBlocked(cell, blocked) || (letters != null && letters.ContainsKey(cell))) return false;
            if (snake == null) return true;
            for (int i = 0; i < snake.Count; i++)
                if (snake[i] == cell) return false;
            return true;
        }

        public bool TryGetRandomFree(IReadOnlyList<Vector2Int> snake,
            IReadOnlyDictionary<Vector2Int, char> letters, System.Random rng, out Vector2Int cell,
            IReadOnlyCollection<Vector2Int> blocked = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            cell = default;
            int freeCount = 0;
            // Reservoir sampling stays uniform even when only one free cell remains.
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    var candidate = new Vector2Int(x, y);
                    if (!IsFree(candidate, snake, letters, blocked)) continue;
                    freeCount++;
                    if (rng.Next(freeCount) == 0) cell = candidate;
                }
            }
            return freeCount > 0;
        }

        public static bool IsBlocked(Vector2Int cell, IReadOnlyCollection<Vector2Int> blocked)
        {
            if (blocked == null || blocked.Count == 0) return false;
            if (blocked is HashSet<Vector2Int> set) return set.Contains(cell);
            if (blocked is IReadOnlyList<Vector2Int> list)
            {
                for (int i = 0; i < list.Count; i++) if (list[i] == cell) return true;
                return false;
            }
            foreach (Vector2Int candidate in blocked) if (candidate == cell) return true;
            return false;
        }

        internal int FillReachable(Vector2Int start, IReadOnlyList<Vector2Int> snake,
            IReadOnlyCollection<Vector2Int> blocked, bool[] reachable, int[] frontier, bool wrap = false)
        {
            Array.Clear(reachable, 0, Capacity);
            Array.Clear(unavailableScratch, 0, Capacity);
            if (!Contains(start)) return 0;
            if (snake != null)
                for (int i = 0; i < snake.Count; i++)
                    if (Contains(snake[i]) && snake[i] != start)
                        unavailableScratch[snake[i].y * Width + snake[i].x] = true;
            if (blocked is HashSet<Vector2Int> set)
            {
                foreach (Vector2Int cell in set) MarkUnavailable(cell);
            }
            else if (blocked is IReadOnlyList<Vector2Int> list)
            {
                for (int i = 0; i < list.Count; i++) MarkUnavailable(list[i]);
            }
            else if (blocked != null)
            {
                foreach (Vector2Int cell in blocked) MarkUnavailable(cell);
            }
            int startIndex = start.y * Width + start.x;
            if (unavailableScratch[startIndex]) return 0;
            int read = 0;
            int write = 1;
            reachable[startIndex] = true;
            frontier[0] = startIndex;
            while (read < write)
            {
                int index = frontier[read++];
                int x = index % Width;
                if (x > 0) Visit(index - 1, reachable, frontier, ref write);
                else if (wrap) Visit(index + Width - 1, reachable, frontier, ref write);
                if (x + 1 < Width) Visit(index + 1, reachable, frontier, ref write);
                else if (wrap) Visit(index - Width + 1, reachable, frontier, ref write);
                if (index >= Width) Visit(index - Width, reachable, frontier, ref write);
                else if (wrap) Visit(index + Capacity - Width, reachable, frontier, ref write);
                if (index + Width < Capacity) Visit(index + Width, reachable, frontier, ref write);
                else if (wrap) Visit(index - Capacity + Width, reachable, frontier, ref write);
            }
            return write;
        }

        private void Visit(int index, bool[] reachable, int[] frontier, ref int write)
        {
            if (reachable[index] || unavailableScratch[index]) return;
            reachable[index] = true;
            frontier[write++] = index;
        }

        private void MarkUnavailable(Vector2Int cell)
        {
            if (Contains(cell)) unavailableScratch[cell.y * Width + cell.x] = true;
        }
    }
}
