using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class CountdownCampaignTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave;
        private string previousBackup;
        private bool hadSave;
        private bool hadBackup;
        private GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string testSave = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, testSave);
            PlayerPrefs.SetString(BackupKey, testSave);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Countdown campaign cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator NewGameWaitsForDirectionWithoutMovingOrSpendingTime()
        {
            game.StartGame(GameMode.Timed);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.TargetWord, Is.Not.Empty);
            Assert.That(game.Letters.Letters.Values, Does.Contain(game.Words.NextLetter));
            var head = game.Snake.Cells[0];
            game.SetDirection(Vector2Int.zero);
            game.SetDirection(Vector2Int.one);
            game.Step();
            game.AdvanceClock(180f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right));
            Assert.That(game.TimeRemaining, Is.EqualTo(120f));
            game.SetDirection(Vector2Int.up);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.TimeRemaining, Is.EqualTo(120f));
            game.Letters.Reset();
            game.AdvanceClock(.31f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head), "The first move must wait for the full slower tick.");
            game.AdvanceClock(.02f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head + Vector2Int.up));
            Assert.That(game.TimeRemaining, Is.EqualTo(119.67f).Within(.001f));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FirstLeftArrowStartsSafelyFromTheOtherEndOfTheSnake()
        {
            game.StartGame(GameMode.Classic);
            int length = game.SnakeLength;
            var tail = game.Snake.Cells[length - 1];
            game.SetDirection(Vector2Int.left);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(tail));
            Assert.That(game.SnakeLength, Is.EqualTo(length));
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(tail + Vector2Int.left));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResumeBeforeTheFirstDirectionKeepsWaitingAndPlayingResumeGivesOneSecondGrace()
        {
            game.StartGame(GameMode.Classic);
            game.AdvanceClock(1.25f);
            var head = game.Snake.Cells[0];
            game.Pause();
            game.AdvanceClock(30f);
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            game.SetDirection(Vector2Int.up);
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            game.Resume();
            game.AdvanceClock(12f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            game.SetDirection(Vector2Int.up);
            game.Pause();
            game.Resume();
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            Assert.That(game.CountdownRemaining, Is.EqualTo(1f));
            game.AdvanceClock(.75f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            game.Pause();
            game.AdvanceClock(4f);
            game.Resume();
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            Assert.That(game.CountdownRemaining, Is.EqualTo(.25f).Within(.001f));
            game.AdvanceClock(.25f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.right), "A queued turn must not survive pause.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NextTimedWordWaitsForALegalDirectionWithoutMovingOrSpendingTime()
        {
            game.StartGame(GameMode.Timed);
            game.SetDirection(Vector2Int.right);
            int energy = game.Progression.Energy;
            game.Words.SetWord("КОТ");
            Collect('К'); Collect('О'); Collect('Т');
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            var head = game.Snake.Cells[0];
            var body = new List<Vector2Int>(game.Snake.Cells);
            var direction = game.Snake.Direction;
            float remaining = game.TimeRemaining;
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.CountdownRemaining, Is.Zero);
            Assert.That(game.CurrentIndex, Is.Zero);
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            game.SetDirection(-direction);
            game.Step();
            game.AdvanceClock(180f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Snake.Cells, Is.EqualTo(body));
            Assert.That(game.Snake.Direction, Is.EqualTo(direction));
            Assert.That(game.TimeRemaining, Is.EqualTo(remaining));
            game.SetDirection(Vector2Int.up);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Assert.That(game.Snake.PlannedDirection, Is.EqualTo(Vector2Int.up));
            game.Pause(); game.Resume();
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CampaignWinUnlocksNextLevelAndRestartKeepsSelectedLevel()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            int energy = game.Progression.Energy;
            int quoteWords = game.CampaignDefinition.QuoteWords.Count;
            Assert.That(game.LevelWordGoal, Is.EqualTo(quoteWords));
            Assert.That(game.ObstacleCount, Is.EqualTo(3));
            CompleteCampaignQuote();
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.LastLevelStars, Is.EqualTo(3));
            Assert.That(game.LastLevelXp, Is.EqualTo(quoteWords * 5 + 20));
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(2));
            Assert.That(game.Progression.CompletedLevels, Is.EqualTo(1));
            int savedXp = game.Progression.SeasonXp;
            game.ContinueAfterWord(); game.Step(); game.AdvanceClock(50f);
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.Progression.SeasonXp, Is.EqualTo(savedXp), "A finished attempt cannot award twice.");
            var savedProgress = new ProgressionService(new SaveManager());
            Assert.That(savedProgress.UnlockedLevel, Is.EqualTo(2));
            Assert.That(savedProgress.GetBestStars(1), Is.EqualTo(3));
            game.Restart();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.CampaignLevel, Is.EqualTo(1), "Retry must retain the selected level rather than select next unlocked.");
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            Assert.That(game.Score, Is.Zero);
            Assert.That(game.TargetWord, Is.EqualTo(game.CampaignDefinition.QuoteWords[0]));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CampaignErrorsReduceStarsAndReplayDoesNotRepeatFirstWinXp()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            var quote = game.CampaignDefinition;
            CollectCampaignWord(quote.QuoteWords[0]);
            StartNextCampaignWord(quote.QuoteWords[1]);
            ResetCampaignPath();
            Collect(game.Words.NextLetter);
            int collected = game.CurrentIndex;
            int length = game.SnakeLength;
            Collect(game.Words.NextLetter == 'А' ? 'Б' : 'А');
            Assert.That(game.CurrentIndex, Is.EqualTo(collected), "Campaign mistakes retain the collected prefix.");
            Assert.That(game.SnakeLength, Is.EqualTo(length), "A decoy does not grow the snake.");
            CompleteCampaignQuote();
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.LastLevelStars, Is.EqualTo(2));
            Assert.That(game.LastLevelXp, Is.EqualTo(quote.QuoteWords.Count * 5 + 20));
            Assert.That(game.Progression.GetBestStars(1), Is.EqualTo(2));
            game.Restart();
            game.SetDirection(Vector2Int.right);
            CompleteCampaignQuote();
            Assert.That(game.LastLevelStars, Is.EqualTo(3));
            Assert.That(game.LastLevelXp, Is.EqualTo(quote.QuoteWords.Count * 5));
            Assert.That(game.Progression.GetBestStars(1), Is.EqualTo(3));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LockedLevelAndExhaustedEnergyDoNotStartOrChargeAttempts()
        {
            int energy = game.Progression.Energy;
            int attempts = game.Settings.gamesPlayed;
            Assert.That(game.StartLevel(2), Is.False);
            Assert.That(game.StartLevel(0), Is.False);
            Assert.That(game.StartLevel(31), Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            while (game.Progression.TrySpendEnergy()) { }
            Assert.That(game.StartLevel(1), Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FreeModesStartWithoutEnergyAndNeverSpendIt()
        {
            while (game.Progression.TrySpendEnergy()) { }
            foreach (var mode in new[] { GameMode.Classic, GameMode.Timed, GameMode.Daily })
            {
                game.StartGame(mode);
                Assert.That(game.State, Is.EqualTo(GameState.Ready));
                Assert.That(game.Mode, Is.EqualTo(mode));
                Assert.That(game.Progression.Energy, Is.Zero);
                game.SetDirection(Vector2Int.right);
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                game.Restart();
                Assert.That(game.State, Is.EqualTo(GameState.Ready));
                Assert.That(game.Progression.Energy, Is.Zero);
                game.ShowMenu();
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DuplicateCampaignPlayDoesNotSpendButExplicitRestartDoes()
        {
            int energy = game.Progression.Energy;
            Assert.That(game.StartLevel(1), Is.True);
            int attempts = game.Settings.gamesPlayed;
            game.AdvanceClock(1f);
            Assert.That(game.StartLevel(1), Is.False);
            game.StartGame(GameMode.Levels);
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.SetDirection(Vector2Int.right);
            Assert.That(game.StartLevel(1), Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            game.Restart();
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 2));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts + 1));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EnergyRefusalPreservesPausedSessionAndItsSelectedMode()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Pause();
            var snake = game.Snake;
            string word = game.TargetWord;
            int attempts = game.Settings.gamesPlayed;
            while (game.Progression.TrySpendEnergy()) { }
            Assert.That(game.StartLevel(1), Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            Assert.That(game.Mode, Is.EqualTo(GameMode.Classic));
            Assert.That(game.Snake, Is.SameAs(snake));
            Assert.That(game.TargetWord, Is.EqualTo(word));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TutorialCostsNothingUntilPreparedAttemptActuallyBegins()
        {
            game.Settings.tutorialCompleted = false;
            int energy = game.Progression.Energy;
            int attempts = game.Settings.gamesPlayed;
            game.StartGame(GameMode.Levels);
            Assert.That(game.State, Is.EqualTo(GameState.Tutorial));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            game.CompleteTutorial();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts + 1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MultiWordCampaignWinsOnlyAfterItsGoalAndNeverEscalatesWithinLevel()
        {
            for (int id = 1; id <= 5; id++)
                game.Settings.progression.levels.Add(new LevelProgressData { level = id, bestStars = 3 });
            game.Progression.Refresh();
            Assert.That(game.StartLevel(6), Is.True);
            game.SetDirection(Vector2Int.right);
            float speed = game.ActiveTickInterval;
            int blockers = game.ObstacleCount;
            var quote = game.CampaignDefinition;
            int energy = game.Progression.Energy;
            Assert.That(game.LevelWordGoal, Is.EqualTo(quote.QuoteWords.Count));
            for (int i = 0; i < quote.QuoteWords.Count; i++)
            {
                CollectCampaignWord(quote.QuoteWords[i]);
                Assert.That(game.WordsCompleted, Is.EqualTo(i + 1));
                Assert.That(game.CampaignLevel, Is.EqualTo(6));
                Assert.That(game.ActiveTickInterval, Is.EqualTo(speed));
                Assert.That(game.Progression.Energy, Is.EqualTo(energy));
                if (i == quote.QuoteWords.Count - 1) break;
                Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
                Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(6), "Intermediate quote words cannot unlock the next level.");
                Assert.That(game.ObstacleCells.Count, Is.EqualTo(blockers), "Completing a word cannot increase campaign obstacle difficulty.");
                StartNextCampaignWord(quote.QuoteWords[i + 1]);
                Assert.That(game.ObstacleCount, Is.EqualTo(blockers));
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.WordsCompleted, Is.EqualTo(quote.QuoteWords.Count));
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(7));
            Assert.That(game.ActiveTickInterval, Is.EqualTo(speed));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CampaignCollisionDoesNotUnlockOrAwardStars()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            var cells = (List<Vector2Int>)game.Snake.Cells;
            cells.Clear();
            cells.AddRange(new[] { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(4, 2), new Vector2Int(3, 2) });
            game.Letters.Reset();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(1));
            Assert.That(game.Progression.CompletedLevels, Is.Zero);
            Assert.That(game.Progression.GetBestStars(1), Is.Zero);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FinalCampaignWordWinsAtTheGrowthLimitWithoutGameOver()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            var quote = game.CampaignDefinition;
            for (int i = 0; i < quote.QuoteWords.Count - 1; i++)
            {
                CollectCampaignWord(quote.QuoteWords[i]);
                StartNextCampaignWord(quote.QuoteWords[i + 1]);
            }
            game.Snake.Reset(game.CampaignSnakeLimit);
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            Assert.That(game.SnakeLength, Is.EqualTo(28), "Campaign growth leaves most of the board available for quote letters.");
            int defeats = 0;
            game.OnGameOver += () => defeats++;
            string finalWord = quote.QuoteWords[quote.QuoteWords.Count - 1];
            Assert.That(game.TargetWord, Is.EqualTo(finalWord));
            for (int i = 0; i < finalWord.Length; i++)
            {
                Collect(finalWord[i]);
                Assert.That(game.SnakeLength, Is.EqualTo(game.CampaignSnakeLimit), "Correct letters at the cap must advance the quote without growing.");
                Assert.That(game.CurrentIndex, Is.EqualTo(i + 1));
                if (i < finalWord.Length - 1) Assert.That(game.State, Is.EqualTo(GameState.Playing));
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.WordsCompleted, Is.EqualTo(quote.QuoteWords.Count));
            Assert.That(defeats, Is.Zero);
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(2));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void CampaignDifficultyStaysFixedWithinAQuoteAndChangesGraduallyAcrossStableLevels()
        {
            var modes = new GameModeManager();
            float previousSpeed = .38f;
            int previousLetters = 3, previousObstacles = 3;
            for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
            {
                var quote = CampaignCatalog.Get(id);
                modes.ConfigureCampaign(quote, new System.DateTime(2026, 10, 10));
                Assert.That(modes.Level, Is.EqualTo(id), "Existing save IDs must continue to select the same campaign level.");
                Assert.That(modes.RequiredWords, Is.EqualTo(quote.QuoteWords.Count), "The goal includes every word of the selected quote.");
                Assert.That(modes.WrapWalls, Is.True);
                Assert.That(modes.TickInterval, Is.InRange(.2499f, .3801f));
                Assert.That(previousSpeed - modes.TickInterval, Is.InRange(-.0001f, .01f));
                Assert.That(modes.LetterCount, Is.InRange(3, 6));
                Assert.That(modes.LetterCount - previousLetters, Is.InRange(0, 1));
                Assert.That(modes.ObstacleCount, Is.InRange(3, 24));
                Assert.That(modes.ObstacleCount - previousObstacles, Is.InRange(0, 1));
                foreach (string word in quote.QuoteWords)
                    Assert.That(word.Length, Is.InRange(modes.MinimumWordLength, modes.MaximumWordLength), "Quote words must fit the selected word bounds.");
                float speed = modes.TickInterval;
                int letters = modes.LetterCount, obstacles = modes.ObstacleCount, goal = modes.RequiredWords;
                modes.OnWordCompleted(1);
                modes.OnWordCompleted(goal);
                Assert.That(modes.Level, Is.EqualTo(id));
                Assert.That(modes.TickInterval, Is.EqualTo(speed));
                Assert.That(modes.LetterCount, Is.EqualTo(letters));
                Assert.That(modes.ObstacleCount, Is.EqualTo(obstacles));
                Assert.That(modes.RequiredWords, Is.EqualTo(goal));
                previousSpeed = speed; previousLetters = letters; previousObstacles = obstacles;
            }
        }

        private void CompleteCampaignQuote()
        {
            var quote = game.CampaignDefinition;
            for (int i = game.WordsCompleted; i < quote.QuoteWords.Count; i++)
            {
                CollectCampaignWord(quote.QuoteWords[i]);
                Assert.That(game.WordsCompleted, Is.EqualTo(i + 1));
                if (i == quote.QuoteWords.Count - 1)
                    Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
                else StartNextCampaignWord(quote.QuoteWords[i + 1]);
            }
        }

        private void CollectCampaignWord(string expectedWord)
        {
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.TargetWord, Is.EqualTo(expectedWord), "Campaign words must follow the quote in their original order.");
            for (int i = game.CurrentIndex; i < expectedWord.Length; i++)
            {
                ResetCampaignPath();
                Collect(expectedWord[i]);
                Assert.That(game.CurrentIndex, Is.EqualTo(i + 1));
                if (i < expectedWord.Length - 1) Assert.That(game.State, Is.EqualTo(GameState.Playing));
            }
        }

        private void ResetCampaignPath()
        {
            // These tests isolate quote/progression transitions from navigation difficulty.
            game.Snake.Reset(4);
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
        }

        private void StartNextCampaignWord(string nextWord)
        {
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete), "Every nonfinal quote word needs an intermediate result.");
            int energy = game.Progression.Energy;
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.CountdownRemaining, Is.Zero);
            Assert.That(game.TargetWord, Is.EqualTo(nextWord));
            Assert.That(game.CurrentIndex, Is.Zero);
            Vector2Int head = game.Snake.Cells[0];
            game.Step();
            game.AdvanceClock(15f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            game.SetDirection(game.Snake.Direction);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy), "The next word belongs to the same campaign attempt.");
        }

        private void Collect(char letter)
        {
            // Quote transitions use a synthetic straight route; obstacle
            // reachability and collisions are verified by the dedicated obstacle fixtures.
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(game.IsCampaign || game.Settings.wrapWalls), letter), Is.True);
            game.Step();
        }
    }
}
