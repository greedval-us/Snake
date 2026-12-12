using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class WholeWordBoardFlowTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave, previousBackup;
        private bool hadSave, hadBackup;
        private GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string json = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false,
                soundEnabled = false, vibrationEnabled = false
            });
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.SetString(BackupKey, json);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Whole word cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ClassicShowsWholeWordAndUnrelatedLettersBeforeMovement()
        {
            game.StartGame(GameMode.Classic);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            AssertWholeWord(5);
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuoteCampaignShowsEveryLetterOfItsCurrentWord()
        {
            Assert.That(game.StartLevel(1), Is.True);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            int decoys = Mathf.Clamp(game.CampaignDefinition.LetterCount - 1, 2, 5);
            AssertWholeWord(decoys);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WrongClassicLetterRestoresWholeWordWithoutGrowingSnake()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Words.SetWord("КОТ");
            Collect('К');
            Assert.That(game.CurrentIndex, Is.EqualTo(1));
            int length = game.SnakeLength;
            Collect('А');
            Assert.That(game.CurrentIndex, Is.Zero);
            Assert.That(game.SnakeLength, Is.EqualTo(length));
            AssertWholeWord(5);
            yield return null;
        }

        [UnityTest]
        public IEnumerator NextWordAppearsInFullBeforeChoosingADirection()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Words.SetWord("КОТ");
            Collect('К'); Collect('О'); Collect('Т');
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            game.ContinueAfterWord();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            AssertWholeWord(5);
            game.SetDirection(game.Snake.Direction);
            for (int step = 0; step < 2; step++)
            {
                Assert.That(game.Letters.Letters.ContainsKey(game.Snake.NextCell(true)), Is.False);
                game.Step();
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
            }
            yield return null;
        }

        private void AssertWholeWord(int decoys)
        {
            var needed = new Dictionary<char, int>();
            for (int i = game.CurrentIndex; i < game.TargetWord.Length; i++)
            {
                char letter = game.TargetWord[i];
                needed.TryGetValue(letter, out int count);
                needed[letter] = count + 1;
            }
            int unrelated = 0;
            foreach (var tile in game.Letters.Letters)
            {
                Assert.That(GridManager.IsBlocked(tile.Key, game.ObstacleCells), Is.False);
                if (needed.TryGetValue(tile.Value, out int count)) needed[tile.Value] = count - 1;
                else
                {
                    Assert.That(game.TargetWord.IndexOf(tile.Value), Is.LessThan(0));
                    unrelated++;
                }
            }
            foreach (var count in needed) Assert.That(count.Value, Is.Zero, count.Key.ToString());
            Assert.That(unrelated, Is.EqualTo(decoys));
        }

        private void Collect(char letter)
        {
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(true), letter), Is.True);
            game.Step();
        }
    }
}
