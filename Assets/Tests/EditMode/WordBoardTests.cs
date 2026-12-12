using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class WordBoardTests
    {
        [TestCase(GameLanguage.Russian, "МОЛОКО", 'О', 3)]
        [TestCase(GameLanguage.English, "LETTER", 'T', 2)]
        public void EntireWordAppearsAtOnceIncludingEveryRepeatedLetter(GameLanguage language,
            string word, char repeated, int copies)
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            var letters = new LetterSpawner(grid, new System.Random(91), language: language);

            EnsureWord(letters, word, 0, 3, snake.Cells);

            Assert.That(letters.Letters.Count, Is.EqualTo(word.Length + 3));
            Assert.That(Count(letters, repeated), Is.EqualTo(copies));
            var wordTiles = new List<char>();
            foreach (var pair in letters.Letters)
            {
                Assert.That(grid.IsFree(pair.Key, snake.Cells, null), Is.True);
                if (word.IndexOf(pair.Value) >= 0) wordTiles.Add(pair.Value);
                else Assert.That(WordData.IsLetter(pair.Value, language), Is.True);
            }
            CollectionAssert.AreEquivalent(word.ToCharArray(), wordTiles);
        }

        [Test]
        public void CorrectPickupLeavesAllFutureLetterTilesInTheirOriginalCells()
        {
            var letters = new LetterSpawner(new GridManager(10, 16), new System.Random(28));
            EnsureWord(letters, "МОЛОКО", 0, 3, null);
            var before = new Dictionary<Vector2Int, char>(letters.Letters);
            Vector2Int collected = Find(letters, 'М');

            Assert.That(letters.TryTake(collected, out char letter), Is.True);
            Assert.That(letter, Is.EqualTo('М'));
            EnsureWord(letters, "МОЛОКО", 1, 3, null);

            Assert.That(letters.Letters.Count, Is.EqualTo(8));
            Assert.That(Count(letters, 'М'), Is.Zero);
            Assert.That(Count(letters, 'О'), Is.EqualTo(3));
            foreach (var pair in before)
                if (pair.Key != collected)
                    Assert.That(letters.Letters[pair.Key], Is.EqualTo(pair.Value));
        }

        [Test]
        public void TakingALaterLetterIsAMistakeAndReplenishesTheResetWord()
        {
            var letters = new LetterSpawner(new GridManager(10, 16), new System.Random(19));
            var words = new WordManager(null, new System.Random(12));
            words.SetWord("КОТ");
            EnsureWord(letters, words.TargetWord, words.CurrentIndex, 2, null);
            letters.TryTake(Find(letters, 'К'), out char first);
            Assert.That(words.EatLetter(first), Is.EqualTo(LetterResult.Correct));
            EnsureWord(letters, words.TargetWord, words.CurrentIndex, 2, null);

            letters.TryTake(Find(letters, 'Т'), out char future);
            Assert.That(words.EatLetter(future), Is.EqualTo(LetterResult.Wrong));
            EnsureWord(letters, words.TargetWord, words.CurrentIndex, 2, null);

            Assert.That(words.CurrentIndex, Is.Zero);
            Assert.That(Count(letters, 'К'), Is.EqualTo(1));
            Assert.That(Count(letters, 'О'), Is.EqualTo(1));
            Assert.That(Count(letters, 'Т'), Is.EqualTo(1));
            Assert.That(letters.Letters.Count, Is.EqualTo(5));
        }

        [Test]
        public void ARepeatedLetterPickupConsumesOnlyOneOfItsRemainingCopies()
        {
            var letters = new LetterSpawner(new GridManager(10, 16), new System.Random(47));
            EnsureWord(letters, "МОЛОКО", 1, 2, null);

            letters.TryTake(Find(letters, 'О'), out _);
            EnsureWord(letters, "МОЛОКО", 2, 2, null);

            Assert.That(Count(letters, 'О'), Is.EqualTo(2));
            Assert.That(Count(letters, 'Л'), Is.EqualTo(1));
            Assert.That(Count(letters, 'К'), Is.EqualTo(1));
            Assert.That(letters.Letters.Count, Is.EqualTo(6));
        }

        [Test]
        public void RequiredLettersReplaceDecoysWhenTheBoardHasLimitedSpace()
        {
            var grid = new GridManager(2, 2);
            var snake = new List<Vector2Int> { Vector2Int.zero };
            var letters = new LetterSpawner(grid, new System.Random(5));
            letters.AddAt(new Vector2Int(1, 0), 'А');
            letters.AddAt(new Vector2Int(0, 1), 'Б');
            letters.AddAt(new Vector2Int(1, 1), 'В');

            EnsureWord(letters, "КОТЫ", 0, 4, snake);

            CollectionAssert.AreEquivalent(new[] { 'К', 'О', 'Т' }, letters.Letters.Values);
            letters.TryTake(Find(letters, 'К'), out _);
            EnsureWord(letters, "КОТЫ", 1, 4, snake);
            CollectionAssert.AreEquivalent(new[] { 'О', 'Т', 'Ы' }, letters.Letters.Values);
        }

        [Test]
        public void UnreachableNextLetterMovesToAReachableCellWithoutLosingFutureLetters()
        {
            var grid = new GridManager(5, 5);
            var snake = new List<Vector2Int> { new Vector2Int(1, 2) };
            var blocked = new HashSet<Vector2Int>();
            for (int y = 0; y < 5; y++) blocked.Add(new Vector2Int(2, y));
            var letters = new LetterSpawner(grid, new System.Random(133), blocked);
            letters.AddAt(new Vector2Int(4, 2), 'К');
            letters.AddAt(new Vector2Int(0, 0), 'О');
            letters.AddAt(new Vector2Int(0, 1), 'Т');

            EnsureWord(letters, "КОТ", 0, 2, snake);

            Assert.That(Find(letters, 'К').x, Is.LessThan(2));
            Assert.That(letters.Letters[new Vector2Int(0, 0)], Is.EqualTo('О'));
            Assert.That(letters.Letters[new Vector2Int(0, 1)], Is.EqualTo('Т'));
            Assert.That(Count(letters, 'К'), Is.EqualTo(1));
            foreach (var pair in letters.Letters)
                Assert.That(grid.IsFree(pair.Key, snake, null, blocked), Is.True);
        }

        [Test]
        public void NewTilesLeaveTwoStepsOpenEvenAcrossAWrappedEdge()
        {
            var grid = new GridManager(6, 2);
            var snake = new[] { new Vector2Int(5, 0), new Vector2Int(4, 0) };
            var letters = new LetterSpawner(grid, new System.Random(3));
            letters.EnsureWordLetters("КОТ", 0, grid.Capacity, snake, Vector2Int.right, true);
            Assert.That(letters.Letters.Count, Is.EqualTo(8));
            Assert.That(letters.Letters.ContainsKey(Vector2Int.zero), Is.False);
            Assert.That(letters.Letters.ContainsKey(Vector2Int.right), Is.False);

            letters.Reset();
            letters.EnsureWordLetters("КОТ", 0, grid.Capacity, snake, Vector2Int.right, false);
            Assert.That(letters.Letters.Count, Is.EqualTo(10), "Solid edges end the protected approach at the wall.");
        }

        [Test]
        public void RefillPreservesVisibleApproachTilesAndDefersTheSuffixUntilSpaceOpens()
        {
            var grid = new GridManager(4, 1);
            var letters = new LetterSpawner(grid, new System.Random(3));
            letters.AddAt(Vector2Int.right, 'О');
            letters.AddAt(Vector2Int.right * 2, 'Я');
            var snake = new[] { Vector2Int.zero };
            letters.EnsureWordLetters("КОТ", 0, 3, snake, Vector2Int.right);
            Assert.That(letters.Letters[Vector2Int.right], Is.EqualTo('О'));
            Assert.That(letters.Letters[Vector2Int.right * 2], Is.EqualTo('Я'));
            Assert.That(letters.Letters[Vector2Int.right * 3], Is.EqualTo('К'));
            Assert.That(Count(letters, 'Т'), Is.Zero);

            snake[0] = Vector2Int.right * 2;
            letters.EnsureWordLetters("КОТ", 0, 3, snake, Vector2Int.right);
            Assert.That(letters.Letters[Vector2Int.zero], Is.EqualTo('Т'));
            Assert.That(letters.Letters[Vector2Int.right], Is.EqualTo('О'));
            Assert.That(letters.Letters[Vector2Int.right * 3], Is.EqualTo('К'));
        }

        [Test]
        public void AFullBoardSafelyRefillsMissingLettersWhenSpaceOpens()
        {
            var snake = new List<Vector2Int>
            {
                Vector2Int.zero, Vector2Int.right, Vector2Int.up, Vector2Int.one
            };
            var letters = new LetterSpawner(new GridManager(2, 2), new System.Random(9));
            EnsureWord(letters, "КОТ", 0, 2, snake);
            Assert.That(letters.Letters.Count, Is.Zero);

            snake.RemoveRange(1, 3);
            EnsureWord(letters, "КОТ", 0, 2, snake);
            CollectionAssert.AreEquivalent(new[] { 'К', 'О', 'Т' }, letters.Letters.Values);
        }

        private static int Count(LetterSpawner letters, char character)
        {
            int count = 0;
            foreach (var pair in letters.Letters) if (pair.Value == character) count++;
            return count;
        }

        private static Vector2Int Find(LetterSpawner letters, char character)
        {
            foreach (var pair in letters.Letters) if (pair.Value == character) return pair.Key;
            Assert.Fail("Missing word letter: " + character);
            return default;
        }

        private static void EnsureWord(LetterSpawner letters, string word, int index, int decoys,
            IReadOnlyList<Vector2Int> snake)
        {
            letters.EnsureWordLetters(word, index, decoys, snake);
        }
    }
}
