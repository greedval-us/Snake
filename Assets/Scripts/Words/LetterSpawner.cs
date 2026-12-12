using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public sealed class LetterSpawner
    {
        private const string RussianAlphabet = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
        private const string EnglishAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private readonly GameLanguage language;
        private string Alphabet => language == GameLanguage.English ? EnglishAlphabet : RussianAlphabet;
        public GameLanguage Language => language;
        private readonly GridManager grid;
        private readonly System.Random rng;
        private readonly IReadOnlyCollection<Vector2Int> blocked;
        private readonly bool[] reachable;
        private readonly int[] frontier;
        private readonly Dictionary<Vector2Int, char> letters = new Dictionary<Vector2Int, char>();
        private readonly List<Vector2Int> removeScratch = new List<Vector2Int>();
        private readonly Dictionary<char, int> missingWordLetters = new Dictionary<char, int>();
        private readonly HashSet<Vector2Int> wordCells = new HashSet<Vector2Int>();

        public IReadOnlyDictionary<Vector2Int, char> Letters => letters;

        public LetterSpawner(GridManager grid, System.Random rng,
            IReadOnlyCollection<Vector2Int> blocked = null, GameLanguage language = GameLanguage.Russian)
        {
            this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
            this.blocked = blocked;
            this.language = language;
            reachable = new bool[grid.Capacity];
            frontier = new int[grid.Capacity];
        }

        public void Reset()
        {
            letters.Clear();
        }

        public bool AddAt(Vector2Int cell, char letter)
        {
            if (!WordData.IsLetter(letter, language))
                throw new ArgumentException("The letter must belong to the session alphabet.", nameof(letter));
            if (!grid.Contains(cell) || GridManager.IsBlocked(cell, blocked) || letters.ContainsKey(cell)) return false;
            letters.Add(cell, char.ToUpperInvariant(letter));
            return true;
        }

        public bool TryTake(Vector2Int cell, out char letter)
        {
            if (!letters.TryGetValue(cell, out letter)) return false;
            letters.Remove(cell);
            return true;
        }

        public void EnsureWordLetters(string word, int currentIndex, int decoyCount,
            IReadOnlyList<Vector2Int> snake, Vector2Int direction = default, bool wrap = false)
        {
            word = WordData.Normalize(word);
            if (!WordData.IsValid(word, 1, int.MaxValue, language))
                throw new ArgumentException("A word must belong to the session alphabet.", nameof(word));
            if (currentIndex < 0 || currentIndex > word.Length)
                throw new ArgumentOutOfRangeException(nameof(currentIndex));
            if (currentIndex == word.Length)
            {
                letters.Clear();
                return;
            }

            if (snake != null && snake.Count > 0)
                grid.FillReachable(snake[0], snake, blocked, reachable, frontier, wrap);
            else
                for (int i = 0; i < reachable.Length; i++) reachable[i] = true;

            // Existing tiles remain collectible in the approach. Only new placements and swaps avoid it.
            Vector2Int first = new Vector2Int(-1, -1), second = first;
            if (snake != null && snake.Count > 0 && direction != Vector2Int.zero)
            {
                first = snake[0] + direction;
                second = first + direction;
                if (wrap) { first = grid.Wrap(first); second = grid.Wrap(second); }
            }

            // A larger free area cannot change which letters or decoys fit.
            long slotsNeeded = (long)(word.Length - currentIndex) + Math.Max(0, decoyCount);
            int available = 0;
            for (int y = 0; y < grid.Height && available < slotsNeeded; y++)
                for (int x = 0; x < grid.Width && available < slotsNeeded; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (cell != first && cell != second && grid.IsFree(cell, snake, null, blocked)) available++;
                }
            char firstTile = ExistingTile(first, snake);
            char secondTile = second == first ? default : ExistingTile(second, snake);
            int fixedDecoys = (firstTile != default && word.IndexOf(firstTile) < 0 ? 1 : 0)
                + (secondTile != default && word.IndexOf(secondTile) < 0 ? 1 : 0);

            // Reserve the remaining word before allocating any space to decoys.
            // On a crowded board its earliest letters take priority; later ones
            // appear as the snake frees cells and consumes the prefix.
            missingWordLetters.Clear();
            int wordEnd = currentIndex;
            for (; wordEnd < word.Length; wordEnd++)
            {
                char character = word[wordEnd];
                if (character == firstTile) firstTile = default;
                else if (character == secondTile) secondTile = default;
                else if (available > 0) available--;
                else break;
                missingWordLetters.TryGetValue(character, out int count);
                missingWordLetters[character] = count + 1;
            }
            int desiredDecoys = Math.Min(Math.Max(0, decoyCount), available + fixedDecoys);

            // Preserve surviving tiles, preferring reachable copies when the
            // same character occurs several times in the word.
            wordCells.Clear();
            ReserveWordCell(first, snake);
            ReserveWordCell(second, snake);
            ReserveWordCells(snake, true);
            ReserveWordCells(snake, false);
            removeScratch.Clear();
            int keptDecoys = 0;
            int freeDecoySlots = Math.Max(0, desiredDecoys - fixedDecoys);
            foreach (var pair in letters)
            {
                if (wordCells.Contains(pair.Key)) continue;
                bool valid = grid.IsFree(pair.Key, snake, null, blocked);
                bool inApproach = pair.Key == first || pair.Key == second;
                if (valid && word.IndexOf(pair.Value) < 0 && keptDecoys < desiredDecoys && (inApproach || freeDecoySlots > 0))
                {
                    keptDecoys++;
                    if (!inApproach) freeDecoySlots--;
                }
                else removeScratch.Add(pair.Key);
            }
            for (int i = 0; i < removeScratch.Count; i++) letters.Remove(removeScratch[i]);

            for (int i = currentIndex; i < wordEnd; i++)
            {
                char character = word[i];
                if (missingWordLetters[character] == 0) continue;
                if (!TryGetFree(snake, out Vector2Int cell, true, first, second)
                    && !TryGetFree(snake, out cell, false, first, second)) break;
                letters.Add(cell, character);
                missingWordLetters[character]--;
            }

            MakeNextLetterReachable(word[currentIndex], snake, first, second);
            if (keptDecoys >= desiredDecoys) return;
            int alphabetChoices = 0;
            for (int i = 0; i < Alphabet.Length; i++)
                if (word.IndexOf(Alphabet[i]) < 0) alphabetChoices++;
            while (keptDecoys < desiredDecoys && alphabetChoices > 0
                && TryGetFree(snake, out Vector2Int cell, false, first, second))
            {
                int selected = rng.Next(alphabetChoices);
                for (int i = 0; i < Alphabet.Length; i++)
                    if (word.IndexOf(Alphabet[i]) < 0 && selected-- == 0)
                    {
                        letters.Add(cell, Alphabet[i]);
                        keptDecoys++;
                        break;
                    }
            }
        }

        private char ExistingTile(Vector2Int cell, IReadOnlyList<Vector2Int> snake) =>
            letters.TryGetValue(cell, out char tile) && grid.IsFree(cell, snake, null, blocked) ? tile : default;

        private void ReserveWordCell(Vector2Int cell, IReadOnlyList<Vector2Int> snake)
        {
            char tile = ExistingTile(cell, snake);
            if (!missingWordLetters.TryGetValue(tile, out int count) || count == 0 || !wordCells.Add(cell)) return;
            missingWordLetters[tile] = count - 1;
        }

        private void ReserveWordCells(IReadOnlyList<Vector2Int> snake, bool reachableOnly)
        {
            foreach (var pair in letters)
            {
                if (!reachableOnly || IsReachable(pair.Key)) ReserveWordCell(pair.Key, snake);
            }
        }

        private void MakeNextLetterReachable(char required, IReadOnlyList<Vector2Int> snake,
            Vector2Int first, Vector2Int second)
        {
            if (HasRequired(required, true) || !HasRequired(required)) return;
            Vector2Int requiredCell = default;
            foreach (var pair in letters)
                if (pair.Value == required) { requiredCell = pair.Key; break; }
            if (TryGetFree(snake, out Vector2Int free, true, first, second))
            {
                letters.Remove(requiredCell);
                letters.Add(free, required);
                return;
            }
            // Exchange with a reachable tile. If the old cell is in the approach,
            // place the displaced letter elsewhere or defer it until space opens.
            Vector2Int swapCell = default;
            bool found = false;
            foreach (var pair in letters)
                if (pair.Key != first && pair.Key != second && IsReachable(pair.Key))
                { swapCell = pair.Key; found = true; break; }
            if (!found) return;
            char displaced = letters[swapCell];
            if (requiredCell == first || requiredCell == second)
            {
                letters.Remove(requiredCell);
                if (TryGetFree(snake, out Vector2Int elsewhere, false, first, second)) letters.Add(elsewhere, displaced);
            }
            else letters[requiredCell] = displaced;
            letters[swapCell] = required;
        }

        public void EnsureLetters(char required, int count, IReadOnlyList<Vector2Int> snake)
        {
            if (!WordData.IsLetter(required, language)) return;
            required = char.ToUpperInvariant(required);
            removeScratch.Clear();
            foreach (var pair in letters)
            {
                if (!grid.Contains(pair.Key) || GridManager.IsBlocked(pair.Key, blocked)
                    || IsSnakeCell(pair.Key, snake)) removeScratch.Add(pair.Key);
            }
            for (int i = 0; i < removeScratch.Count; i++) letters.Remove(removeScratch[i]);

            int available = grid.Capacity - (snake == null ? 0 : snake.Count) - (blocked == null ? 0 : blocked.Count);
            int desiredCount = Math.Min(Math.Max(1, count), Math.Max(0, available));
            if (desiredCount == 0)
            {
                letters.Clear();
                return;
            }

            if (snake != null && snake.Count > 0)
                grid.FillReachable(snake[0], snake, blocked, reachable, frontier);
            else
                for (int i = 0; i < reachable.Length; i++) reachable[i] = true;

            while (letters.Count > desiredCount)
            {
                if (!TryFindReplaceable(required, out Vector2Int removeCell))
                    removeCell = FindFirstLetter();
                letters.Remove(removeCell);
            }
            if (!HasRequired(required, true))
            {
                if (TryFindReplaceable(required, out Vector2Int replaceCell, true))
                    letters[replaceCell] = required;
                else if (TryGetFree(snake, out Vector2Int free, true))
                {
                    if (letters.Count >= desiredCount) letters.Remove(FindFirstLetter());
                    letters.Add(free, required);
                }
                else if (!HasRequired(required))
                {
                    if (letters.Count < desiredCount && grid.TryGetRandomFree(snake, letters, rng, out free, blocked))
                        letters.Add(free, required);
                    else if (TryFindReplaceable(required, out replaceCell)) letters[replaceCell] = required;
                }
            }

            while (letters.Count < desiredCount && grid.TryGetRandomFree(snake, letters, rng, out Vector2Int cell, blocked))
                letters.Add(cell, Alphabet[rng.Next(Alphabet.Length)]);
        }

        private bool HasRequired(char required, bool reachableOnly = false)
        {
            foreach (var pair in letters)
                if (pair.Value == required && (!reachableOnly || IsReachable(pair.Key))) return true;
            return false;
        }

        private bool TryFindReplaceable(char required, out Vector2Int cell, bool reachableOnly = false)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    cell = new Vector2Int(x, y);
                    if (letters.TryGetValue(cell, out char letter) && letter != required
                        && (!reachableOnly || IsReachable(cell))) return true;
                }
            }
            cell = default;
            return false;
        }

        private Vector2Int FindFirstLetter()
        {
            foreach (var pair in letters)
                if (!IsReachable(pair.Key)) return pair.Key;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (letters.ContainsKey(cell)) return cell;
                }
            return default;
        }

        private bool IsReachable(Vector2Int cell) => reachable[cell.y * grid.Width + cell.x];

        private bool TryGetFree(IReadOnlyList<Vector2Int> snake, out Vector2Int cell, bool reachableOnly,
            Vector2Int? first = null, Vector2Int? second = null)
        {
            cell = default;
            int count = 0;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    var candidate = new Vector2Int(x, y);
                    if (candidate == first || candidate == second || (reachableOnly && !IsReachable(candidate))
                        || !grid.IsFree(candidate, snake, letters, blocked)) continue;
                    if (rng.Next(++count) == 0) cell = candidate;
                }
            return count > 0;
        }

        private static bool IsSnakeCell(Vector2Int cell, IReadOnlyList<Vector2Int> snake)
        {
            if (snake == null) return false;
            for (int i = 0; i < snake.Count; i++)
                if (snake[i] == cell) return true;
            return false;
        }
    }
}
