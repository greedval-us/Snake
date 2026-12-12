using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class GameplayTests
    {
        [Serializable]
        private sealed class WordJson
        {
            public List<WordData> entries;
        }

        [Test]
        public void WrongLetterResetsWordButStillGrowsSnakeAcceptance()
        {
            var snake = new SnakeController(new GridManager(20, 16), 5);
            var words = new WordManager(null, new System.Random(10));
            words.SetWord("КОТ");

            Collect(snake, words, 'К');
            Assert.That(snake.Length, Is.EqualTo(6));
            Assert.That(words.CurrentIndex, Is.EqualTo(1));

            Collect(snake, words, 'О');
            Assert.That(snake.Length, Is.EqualTo(7));
            Assert.That(words.CurrentIndex, Is.EqualTo(2));

            Assert.That(Collect(snake, words, 'А'), Is.EqualTo(LetterResult.Wrong));
            Assert.That(snake.Length, Is.EqualTo(8));
            Assert.That(words.CurrentIndex, Is.Zero);
            Assert.That(words.NextLetter, Is.EqualTo('К'));
        }

        [Test]
        public void TurnsRejectReversalAndQueueAtMostTwoCorners()
        {
            var snake = new SnakeController(new GridManager(10, 16));
            Assert.That(snake.QueueDirection(Vector2Int.left), Is.False);
            Assert.That(snake.QueueDirection(new Vector2Int(1, 1)), Is.False);
            Assert.That(snake.QueueDirection(new Vector2Int(int.MinValue, 0)), Is.False);
            Assert.That(snake.QueueDirection(Vector2Int.up), Is.True);
            Assert.That(snake.QueueDirection(Vector2Int.down), Is.False);
            Assert.That(snake.QueueDirection(Vector2Int.left), Is.True);
            Assert.That(snake.QueueDirection(Vector2Int.down), Is.False);
            Assert.That(snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            Vector2Int planned = snake.NextCell(false);
            Assert.That(snake.TryStep(false, false, out string reason), Is.True, reason);
            Assert.That(snake.Cells[0], Is.EqualTo(planned));
            Assert.That(snake.Direction, Is.EqualTo(Vector2Int.up));
            Assert.That(snake.PlannedDirection, Is.EqualTo(Vector2Int.left));
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
            Assert.That(snake.Direction, Is.EqualTo(Vector2Int.left));
        }

        [Test]
        public void DepartingTailCellIsLegalUnlessTheSnakeGrows()
        {
            var moving = MakeTailLoop();
            Assert.That(moving.NextCell(false), Is.EqualTo(moving.Cells[moving.Length - 1]));
            Assert.That(moving.TryStep(false, false, out string reason), Is.True, reason);
            Assert.That(moving.Length, Is.EqualTo(4));

            var growing = MakeTailLoop();
            Vector2Int before = growing.Cells[0];
            Assert.That(growing.TryStep(true, false, out reason), Is.False);
            Assert.That(reason, Does.Contain("хвост"));
            Assert.That(growing.Cells[0], Is.EqualTo(before));
            Assert.That(growing.Length, Is.EqualTo(4));
        }

        [Test]
        public void EatingAndDeferredGrowthBothRemainAccountedFor()
        {
            var snake = new SnakeController(new GridManager(20, 16), 4);
            snake.Grow();
            Assert.That(snake.TryStep(true, false, out string reason), Is.True, reason);
            Assert.That(snake.Length, Is.EqualTo(5));
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
            Assert.That(snake.Length, Is.EqualTo(6));
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
            Assert.That(snake.Length, Is.EqualTo(6));
        }

        [Test]
        public void WallsEndBoundedGamesAndWrapInClassic()
        {
            var bounded = new SnakeController(new GridManager(3, 4), 2);
            Assert.That(bounded.TryStep(false, false, out string reason), Is.True, reason);
            Assert.That(bounded.TryStep(false, false, out reason), Is.False);
            Assert.That(reason, Does.Contain("стеной"));

            var wrapped = new SnakeController(new GridManager(3, 4), 2);
            Assert.That(wrapped.TryStep(false, true, out reason), Is.True, reason);
            Assert.That(wrapped.TryStep(false, true, out reason), Is.True, reason);
            Assert.That(wrapped.Cells[0].x, Is.Zero);
        }

        [Test]
        public void SpawnerAlwaysContainsRequiredLetterAndAvoidsSnake()
        {
            var grid = new GridManager(10, 16);
            var snake = new SnakeController(grid);
            var spawner = new LetterSpawner(grid, new System.Random(123));
            const string requiredLetters = "КОТМОЛОКОЁЖИКЯБЛОКО";
            for (int index = 0; index < requiredLetters.Length; index++)
            {
                char required = requiredLetters[index];
                spawner.EnsureLetters(required, 7, snake.Cells);
                Assert.That(spawner.Letters.Count, Is.EqualTo(7));
                bool requiredFound = false;
                Vector2Int requiredCell = default;
                foreach (var pair in spawner.Letters)
                {
                    Assert.That(grid.Contains(pair.Key), Is.True);
                    for (int i = 0; i < snake.Cells.Count; i++)
                        Assert.That(pair.Key, Is.Not.EqualTo(snake.Cells[i]));
                    if (pair.Value == required)
                    {
                        requiredFound = true;
                        requiredCell = pair.Key;
                    }
                }
                Assert.That(requiredFound, Is.True);
                Assert.That(spawner.TryTake(requiredCell, out char taken), Is.True);
                Assert.That(taken, Is.EqualTo(required));
            }
        }

        [Test]
        public void RequiredLetterReplacesDecoyWhenThereIsNoFreeCell()
        {
            var grid = new GridManager(3, 3);
            var snakeCells = new List<Vector2Int>();
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    if (x != 2 || y != 2) snakeCells.Add(new Vector2Int(x, y));
            var spawner = new LetterSpawner(grid, new System.Random(44));
            Assert.That(spawner.AddAt(new Vector2Int(2, 2), 'А'), Is.True);
            spawner.EnsureLetters('Я', 7, snakeCells);
            Assert.That(spawner.Letters.Count, Is.EqualTo(1));
            Assert.That(spawner.Letters[new Vector2Int(2, 2)], Is.EqualTo('Я'));
            Assert.That(grid.TryGetRandomFree(snakeCells, spawner.Letters,
                new System.Random(44), out _), Is.False);
        }

        [Test]
        public void WordCompletionAwardsBonusAndNewWordKeepsTheSnake()
        {
            var snake = new SnakeController(new GridManager(20, 16), 4);
            var words = new WordManager(null, new System.Random(20));
            var score = new ScoreManager();
            words.SetWord("КОТ");
            score.ProcessLetter(Collect(snake, words, 'К'));
            score.ProcessLetter(Collect(snake, words, 'О'));
            score.ProcessLetter(Collect(snake, words, 'Т'));
            Assert.That(score.Score, Is.EqualTo(130));
            Assert.That(score.LastWordBonus, Is.EqualTo(100));
            Assert.That(score.Combo, Is.EqualTo(2));
            Assert.That(score.WordsCompleted, Is.EqualTo(1));
            Assert.That(words.LastCompletedWord, Is.EqualTo("КОТ"));
            Assert.That(words.CurrentIndex, Is.EqualTo(3));
            Assert.That(snake.Length, Is.EqualTo(7));
            words.SetWord("СЫР");
            Assert.That(snake.Length, Is.EqualTo(7));
            Assert.That(words.CurrentIndex, Is.Zero);
            score.ProcessLetter(LetterResult.WordCompleted);
            Assert.That(score.Score, Is.EqualTo(340));
            Assert.That(score.LastWordBonus, Is.EqualTo(200));
            score.ProcessLetter(LetterResult.Wrong);
            Assert.That(score.Combo, Is.EqualTo(1));
            Assert.That(score.Score, Is.EqualTo(340));
        }

        [Test]
        public void TimedModeExpiresAfter120SecondsAndCampaignDifficultyStaysFixed()
        {
            var modes = new GameModeManager();
            modes.Configure(GameMode.Timed, 0.2f, 6, new DateTime(2026, 10, 5));
            Assert.That(modes.DurationSeconds, Is.EqualTo(120f));
            Assert.That(modes.AdvanceTime(119f), Is.False);
            Assert.That(modes.RemainingSeconds, Is.EqualTo(1f));
            Assert.That(modes.AdvanceTime(1f), Is.True);
            Assert.That(modes.RemainingSeconds, Is.Zero);
            modes.ConfigureCampaign(CampaignCatalog.Get(6), new DateTime(2026, 10, 5));
            float campaignSpeed = modes.TickInterval;
            int campaignLetters = modes.LetterCount;
            modes.OnWordCompleted(2);
            modes.OnWordCompleted(12);
            Assert.That(modes.Level, Is.EqualTo(6));
            Assert.That(modes.TickInterval, Is.EqualTo(campaignSpeed));
            Assert.That(modes.LetterCount, Is.EqualTo(campaignLetters));
            Assert.That(modes.RequiredWords, Is.EqualTo(CampaignCatalog.Get(6).QuoteWords.Count));
            Assert.That(modes.WrapWalls, Is.True);
            float previousSpeed = .38f;
            int previousObstacles = 0;
            for (int id = 1; id <= 30; id++)
            {
                var level = CampaignCatalog.Get(id);
                Assert.That(level.Id, Is.EqualTo(id));
                Assert.That(level.TickInterval, Is.InRange(.24999f, .38001f));
                Assert.That(previousSpeed - level.TickInterval, Is.InRange(-.00001f, .005f));
                Assert.That(level.ObstacleCount, Is.InRange(previousObstacles, 17));
                Assert.That(level.LetterCount, Is.InRange(3, 6));
                previousSpeed = level.TickInterval;
                previousObstacles = level.ObstacleCount;
            }
            Assert.That(CampaignCatalog.Get(30).TickInterval, Is.EqualTo(.25f).Within(.00001f));
            modes.Configure(GameMode.Classic, 0.2f, 6, new DateTime(2026, 10, 5));
            Assert.That(modes.WrapWalls, Is.True);
            Assert.That(modes.AdvanceTime(1000f), Is.False);
        }

        [Test]
        public void RussianDictionaryRetainsItsOriginalCategoriesAndAddsMoreWords()
        {
            WordJson data = ReadWords();
            Assert.That(data.entries.Count, Is.GreaterThanOrEqualTo(350));
            var uniqueWords = new HashSet<string>(StringComparer.Ordinal);
            var categories = new HashSet<string>(StringComparer.Ordinal);
            foreach (WordData entry in data.entries)
            {
                Assert.That(WordData.IsValid(entry.word), Is.True, entry.word);
                Assert.That(uniqueWords.Add(entry.word), Is.True, entry.word);
                categories.Add(entry.category);
            }
            CollectionAssert.IsSubsetOf(new[]
            {
                "Животные", "Еда", "Природа", "Предметы", "Транспорт", "Дом", "Школа"
            }, categories);
            Assert.That(categories.Count, Is.GreaterThanOrEqualTo(10));
        }

        [Test]
        public void DailyWordsStayDeterministicEvenWithDifferentLetterSpawning()
        {
            int seed = GameModeManager.DailySeed(new DateTime(2026, 10, 5));
            Assert.That(seed, Is.EqualTo(20261005));
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            try
            {
                database.SetEntries(ReadWords().entries);
                var wordsA = new WordManager(database, new System.Random(seed));
                var wordsB = new WordManager(database, new System.Random(seed));
                var grid = new GridManager(10, 16);
                var snake = new SnakeController(grid);
                var letters = new LetterSpawner(grid, new System.Random(seed ^ 7919));
                for (int i = 0; i < 20; i++)
                {
                    string selectedA = wordsA.SelectNext();
                    letters.Reset();
                    letters.EnsureLetters(wordsA.NextLetter, 7, snake.Cells);
                    Assert.That(wordsB.SelectNext(), Is.EqualTo(selectedA));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(database);
            }
        }

        private static LetterResult Collect(SnakeController snake, WordManager words, char letter)
        {
            Assert.That(snake.TryStep(true, false, out string reason), Is.True, reason);
            return words.EatLetter(letter);
        }

        private static SnakeController MakeTailLoop()
        {
            var snake = new SnakeController(new GridManager(10, 16), 4);
            snake.QueueDirection(Vector2Int.up);
            Assert.That(snake.TryStep(false, false, out string reason), Is.True, reason);
            snake.QueueDirection(Vector2Int.left);
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
            snake.QueueDirection(Vector2Int.down);
            return snake;
        }

        private static WordJson ReadWords()
        {
            string path = Path.Combine(Application.dataPath, "Data/Words/words.json");
            return JsonUtility.FromJson<WordJson>(File.ReadAllText(path));
        }
    }
}
