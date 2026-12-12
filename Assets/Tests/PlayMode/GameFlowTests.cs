using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class GameFlowTests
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
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false, vibrationEnabled = false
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
            var empty = SceneManager.CreateScene("Test cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator CompleteGameFlowAndWrongLetterAcceptance()
        {
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Letters.Letters.Count, Is.EqualTo(game.TargetWord.Length + 5));
            game.Snake.Reset(5);
            game.Words.SetWord("КОТ");
            Collect('К');
            Assert.That(game.SnakeLength, Is.EqualTo(6));
            Assert.That(game.CurrentIndex, Is.EqualTo(1));
            Collect('О');
            Assert.That(game.SnakeLength, Is.EqualTo(7));
            Assert.That(game.CurrentIndex, Is.EqualTo(2));
            Collect('А');
            Assert.That(game.SnakeLength, Is.EqualTo(7), "A wrong letter must not make the board more crowded.");
            Assert.That(game.CurrentIndex, Is.Zero);
            Assert.That(game.Combo, Is.EqualTo(1));
            game.SetDirection(Vector2Int.up);
            Collect('К'); Collect('О'); Collect('Т');
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            Assert.That(game.LastCompletedWord, Is.EqualTo("КОТ"));
            Assert.That(game.Score, Is.EqualTo(150));
            Assert.That(game.SnakeLength, Is.EqualTo(10));
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.SetDirection(game.Snake.Direction);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.TargetWord, Is.Not.EqualTo("КОТ"));
            Assert.That(game.CurrentIndex, Is.Zero);
            Assert.That(game.SnakeLength, Is.EqualTo(10));
            var pausedHead = game.Snake.Cells[0];
            game.Pause();
            game.SetDirection(Vector2Int.right);
            game.Step();
            Assert.That(game.Snake.Cells[0], Is.EqualTo(pausedHead));
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            game.Resume();
            game.AdvanceClock(1f);
            // This acceptance test targets tail collision; obstacle collision has a separate fixture.
            string failureReason = null;
            game.OnRunFailed += (mode, level, reason, boost) => failureReason = reason;
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            game.SetDirection(Vector2Int.left); game.Step();
            game.Letters.Reset();
            game.SetDirection(Vector2Int.down); game.Step();
            game.Letters.Reset();
            game.SetDirection(Vector2Int.right); game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.StatusMessage, Does.Contain("хвост"));
            Assert.That(failureReason, Is.EqualTo("self"));
            var saved = new SaveManager();
            Assert.That(saved.Data.highScore, Is.EqualTo(150));
            Assert.That(saved.Data.wordsCompleted, Is.EqualTo(1));
            Assert.That(saved.Data.maxSnakeLength, Is.EqualTo(10));
            game.Restart();
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.SnakeLength, Is.EqualTo(4));
            Assert.That(game.Score, Is.Zero);
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DefaultClassicGameWrapsAcrossTheBoardEdge()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            var head = game.Snake.Cells[0];
            for (int x = head.x; x < game.Grid.Width; x++)
            {
                game.Letters.Reset();
                game.Step();
            }
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(new Vector2Int(0, head.y)));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TutorialAndAllModesCanStart()
        {
            game.Settings.tutorialCompleted = false;
            game.StartGame(GameMode.Classic);
            Assert.That(game.State, Is.EqualTo(GameState.Tutorial));
            game.CompleteTutorial();
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.Settings.tutorialCompleted, Is.True);
            foreach (GameMode mode in new[] { GameMode.Classic, GameMode.Levels, GameMode.Timed, GameMode.Daily })
            {
                game.ShowMenu();
                game.Settings.progression.energy = 5;
                game.Progression.Refresh();
                game.StartGame(mode);
                game.SetDirection(Vector2Int.right);
                Assert.That(game.Mode, Is.EqualTo(mode));
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
                if (game.IsCampaign) Assert.That(game.TargetWord, Is.EqualTo(game.CampaignDefinition.QuoteWords[0]));
                else Assert.That(game.TargetWord.Length, Is.InRange(3, 8));
                Assert.That(game.Letters.Letters.Values, Does.Contain(game.Words.NextLetter));
            }
            if (game.Mode == GameMode.Daily)
            {
                string dailyWord = game.TargetWord;
                game.Restart();
                game.SetDirection(Vector2Int.right);
                Assert.That(game.TargetWord, Is.EqualTo(dailyWord));
            }
            game.Settings.controlType = 1;
            game.UpdateSettings();
            Assert.That(new SaveManager().Data.controlType, Is.EqualTo(1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FirstWordIsReportedOnlyForPlayersWithoutPreviousWords(bool hasLegacyRecord)
        {
            if (hasLegacyRecord) game.Settings.modeRecords.Add(new ModeRecord { words = 1 });
            var firstWords = new List<(GameMode mode, int level)>();
            game.OnFirstWordCompleted += (mode, level) => firstWords.Add((mode, level));
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            string word = game.Words.Language == GameLanguage.English ? "CAT" : "КОТ";
            game.Words.SetWord(word);
            Collect(word[0]); Collect(word[1]);
            Assert.That(firstWords, Is.Empty);
            Collect(word[2]);
            Assert.That(firstWords.Count, Is.EqualTo(hasLegacyRecord ? 0 : 1));
            if (!hasLegacyRecord) Assert.That(firstWords[0], Is.EqualTo((GameMode.Levels, 1)));
            Assert.That(new SaveManager().HasCompletedFirstWord, Is.True);

            game.ShowMenu();
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Words.SetWord(word);
            foreach (char letter in word) Collect(letter);
            Assert.That(firstWords.Count, Is.EqualTo(hasLegacyRecord ? 0 : 1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CampaignCollisionCapturesTheLevelAndBoostAtImpact(bool held)
        {
            var failures = new List<(GameMode, int, string, bool)>();
            game.OnRunFailed += (mode, level, reason, boost) => failures.Add((mode, level, reason, boost));
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            ((HashSet<Vector2Int>)game.ObstacleCells).Add(game.Snake.NextCell(false));
            Object.FindAnyObjectByType<SnakeInput>().SetPadHeld(7, held);
            game.Step();
            game.Step();
            Assert.That(failures, Is.EqualTo(new[] { (GameMode.Levels, 1, "obstacle", held) }));
        }

        [Test]
        public void TimedRunReportsTimeExpiry()
        {
            var failures = new List<(GameMode, int, string)>();
            game.OnRunFailed += (mode, level, reason, boost) => failures.Add((mode, level, reason));
            game.StartGame(GameMode.Timed);
            game.SetDirection(Vector2Int.right);
            game.AdvanceClock(3600f);
            Assert.That(failures, Is.EqualTo(new[] { (GameMode.Timed, 0, "timeout") }));
        }

        [Test]
        public void FillingTheBoardEndsTheRunWithoutReportingALoss()
        {
            int failures = 0;
            game.OnRunFailed += (mode, level, reason, boost) => failures++;
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            var destination = game.Snake.NextCell(false);
            var remainingCells = new HashSet<Vector2Int>(game.Snake.Cells) { destination };
            var obstacles = (HashSet<Vector2Int>)game.ObstacleCells;
            obstacles.Clear();
            for (int y = 0; y < game.Grid.Height; y++)
            for (int x = 0; x < game.Grid.Width; x++)
            {
                var cell = new Vector2Int(x, y);
                if (!remainingCells.Contains(cell)) obstacles.Add(cell);
            }
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(destination, game.Words.NextLetter), Is.True);
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.SnakeLength, Is.EqualTo(remainingCells.Count));
            Assert.That(failures, Is.Zero);
        }

        private void Collect(char letter)
        {
            // This fixture checks letter/scoring transitions; obstacle navigation has its own suite.
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(false), letter), Is.True);
            game.Step();
        }
    }
}
