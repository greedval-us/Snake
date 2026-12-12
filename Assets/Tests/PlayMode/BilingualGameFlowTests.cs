using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class BilingualGameFlowTests
    {
        const string Key = "SnakeWords.Save.v1";
        const string Backup = Key + ".backup";
        const string LanguageKey = "SnakeWords.Language";
        string saved, backup, language;
        bool hadSave, hadBackup, hadLanguage;
        GameLanguage previousLanguage;
        GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(Key); saved = PlayerPrefs.GetString(Key);
            hadBackup = PlayerPrefs.HasKey(Backup); backup = PlayerPrefs.GetString(Backup);
            hadLanguage = PlayerPrefs.HasKey(LanguageKey); language = PlayerPrefs.GetString(LanguageKey);
            yield return L10n.Initialize();
            previousLanguage = L10n.Language;
            L10n.SetLanguage(GameLanguage.English);
            string fixture = JsonUtility.ToJson(new SaveData { tutorialCompleted = true,
                soundEnabled = false, musicEnabled = false, vibrationEnabled = false });
            PlayerPrefs.SetString(Key, fixture); PlayerPrefs.SetString(Backup, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Bilingual cleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            L10n.SetLanguage(previousLanguage);
            if (hadLanguage) PlayerPrefs.SetString(LanguageKey, language); else PlayerPrefs.DeleteKey(LanguageKey);
            if (hadSave) PlayerPrefs.SetString(Key, saved); else PlayerPrefs.DeleteKey(Key);
            if (hadBackup) PlayerPrefs.SetString(Backup, backup); else PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator EnglishClassicUsesEnglishWordsAndLetters()
        {
            game.StartGame(GameMode.Classic);
            Assert.That(game.SessionLanguage, Is.EqualTo(GameLanguage.English));
            string openingWord = game.TargetWord;
            Assert.That(WordData.IsValid(openingWord, 3, 3, GameLanguage.English), Is.True);
            foreach (var entry in game.Letters.Letters)
                Assert.That(entry.Value >= 'A' && entry.Value <= 'Z', Is.True, entry.Value.ToString());
            game.SetDirection(Vector2Int.right);
            foreach (char letter in openingWord) Collect(letter);
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            Assert.That(game.LastCompletedWord, Is.EqualTo(openingWord));
            Assert.That(game.Score, Is.GreaterThan(0));
            game.ContinueAfterWord();
            Assert.That(game.TargetWord.Length, Is.EqualTo(4));
            game.Restart();
            Assert.That(game.TargetWord.Length, Is.EqualTo(3));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnglishQuoteFinishesAndAwardsSharedCampaignStars()
        {
            Assert.That(game.StartLevel(1), Is.True);
            var definition = game.CampaignDefinition;
            Assert.That(definition.Language, Is.EqualTo(GameLanguage.English));
            game.SetDirection(Vector2Int.right);
            for (int index = 0; index < definition.RequiredWords; index++)
            {
                Assert.That(game.TargetWord, Is.EqualTo(definition.QuoteWords[index]));
                game.Snake.Reset(4);
                foreach (char letter in game.TargetWord) Collect(letter);
                if (index + 1 < definition.RequiredWords)
                {
                    game.ContinueAfterWord();
                    game.SetDirection(game.Snake.Direction);
                }
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.LastLevelStars, Is.EqualTo(3));
            L10n.SetLanguage(GameLanguage.Russian);
            Assert.That(game.Progression.GetBestStars(1), Is.EqualTo(3));
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator LocaleChangeDoesNotAlterQuoteDuringAnAttempt()
        {
            game.StartLevel(1);
            var definition = game.CampaignDefinition;
            L10n.SetLanguage(GameLanguage.Russian);
            Assert.That(game.CampaignDefinition.QuoteText, Is.EqualTo(definition.QuoteText));
            Assert.That(game.TargetWord, Is.EqualTo(definition.QuoteWords[0]));
            game.ShowMenu();
            game.StartGame(GameMode.Classic);
            Assert.That(game.SessionLanguage, Is.EqualTo(GameLanguage.Russian));
            Assert.That(WordData.IsValid(game.TargetWord), Is.True);
            yield return null;
        }

        void Collect(char letter)
        {
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(true), letter), Is.True);
            game.Step();
        }
    }
}
