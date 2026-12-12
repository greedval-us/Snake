using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class BootstrapAdmissionTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = SaveKey + ".backup";
        bool hadSave, hadBackup;
        string previousSave, previousBackup;
        GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); previousSave = PlayerPrefs.GetString(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey); previousBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false,
                musicEnabled = false, vibrationEnabled = false
            });
            PlayerPrefs.SetString(SaveKey, fixture); PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Bootstrap admission cleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator LocalizationBootstrapCannotReturnAnAdmittedGameToMenu()
        {
            yield return AdmitDuringStartup(false);
        }

        [UnityTest]
        public IEnumerator AutoStartCannotReplaceAGameAdmittedDuringLocalizationBootstrap()
        {
            yield return AdmitDuringStartup(true);
        }

        IEnumerator AdmitDuringStartup(bool startInGame)
        {
            game.StartInGame = startInGame;
            var method = typeof(GameManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            // Drive the real startup coroutine to its localization await. This controls
            // the admission timing without resetting global Addressables/Localization state.
            var startup = (IEnumerator)method.Invoke(game, null);
            Assert.That(startup.MoveNext(), Is.True);
            object initialization = startup.Current;

            game.StartGame(GameMode.Classic);
            string admittedAttempt = game.AttemptId;
            string admittedWord = game.TargetWord;
            Assert.That(admittedAttempt, Is.Not.Null.And.Not.Empty);
            game.enabled = true;
            yield return initialization;
            while (startup.MoveNext()) yield return startup.Current;
            game.enabled = false;

            Assert.That(game.AttemptId, Is.EqualTo(admittedAttempt), "Bootstrap must keep the admitted attempt.");
            Assert.That(game.TargetWord, Is.EqualTo(admittedWord));
            Assert.That(game.State, Is.EqualTo(GameState.Ready),
                "A late bootstrap completion must not return an active game to its menu.");
        }
    }
}
