using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class RewardedReviveFlowTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = SaveKey + ".backup";
        bool hadSave, hadBackup;
        string originalSave, originalBackup;
        GameManager game;
        Provider provider;

        sealed class Provider : IRewardedAdProvider, IRewardedAdExposure, IRewardedAdCloseEvents
        {
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public string RequestId;
            public int Requests;
            public event Action<string, RewardedEnergyOutcome> Finished;
            public event Action<string> Shown;
            public event Action<string> Closed;
            public bool TryShow(string id) { RequestId = id; Requests++; Shown?.Invoke(id); return true; }
            public void Result(string id, RewardedEnergyOutcome result) => Finished?.Invoke(id, result);
            public void Close(string id) => Closed?.Invoke(id);
            public void RewardAndClose() { Result(RequestId, RewardedEnergyOutcome.Rewarded); Close(RequestId); }
            public void Dispose() { }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            originalSave = PlayerPrefs.GetString(SaveKey); originalBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, fixture); PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            game.enabled = false;
            provider = new Provider();
            game.ConfigureRewardedRevive(provider);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Revive cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, originalSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, originalBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ReviveKeepsAttemptEnergyScoreAndWordPrefixAndWaitsForAdClose()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            CollectWord();
            game.ContinueAfterWord(); game.SetDirection(game.Snake.Direction);
            Collect(game.Words.NextLetter);
            Collide();
            int score = game.Score, index = game.CurrentIndex, energy = game.Progression.Energy;
            int length = game.SnakeLength, attempts = game.Settings.gamesPlayed, completed = game.WordsCompleted;
            string attempt = game.AttemptId, word = game.TargetWord;
            Assert.That(game.RequestRewardedRevive(), Is.True);
            Assert.That(game.RequestRewardedRevive(), Is.False);
            game.ShowMenu(); game.Restart();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            provider.Result(provider.RequestId, RewardedEnergyOutcome.Rewarded);
            game.AdvanceClock(20f);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            provider.Close(provider.RequestId);
            Assert.That(game.State, Is.EqualTo(GameState.Countdown));
            Assert.That(game.CountdownRemaining, Is.EqualTo(3f));
            Assert.That(game.AttemptAssisted, Is.True);
            Assert.That(game.AttemptId, Is.EqualTo(attempt));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            Assert.That(game.Score, Is.EqualTo(score));
            Assert.That(game.TargetWord, Is.EqualTo(word));
            Assert.That(game.CurrentIndex, Is.EqualTo(index));
            Assert.That(game.WordsCompleted, Is.EqualTo(completed));
            Assert.That(game.SnakeLength, Is.EqualTo(length));
            var head = game.Snake.Cells[0];
            game.AdvanceClock(2.99f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            game.AdvanceClock(.01f);
            game.Letters.Reset(); game.Step(); game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.Playing), "Two forward moves must be safe after placement.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CancelFailureAndLateRewardDoNotSpendOrDuplicateTheRevive()
        {
            game.StartGame(GameMode.Classic); game.SetDirection(Vector2Int.right); Collide();
            int attempts = game.Settings.gamesPlayed;
            Assert.That(game.RequestRewardedRevive(), Is.True);
            string first = provider.RequestId;
            provider.Close(first); provider.Result(first, RewardedEnergyOutcome.Cancelled);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.AttemptAssisted, Is.False);
            Assert.That(game.RequestRewardedRevive(), Is.True);
            string second = provider.RequestId;
            provider.Result(first, RewardedEnergyOutcome.Rewarded);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            provider.Close(second); provider.Result(second, RewardedEnergyOutcome.Failed);
            Assert.That(game.AttemptAssisted, Is.False);
            Assert.That(game.RequestRewardedRevive(), Is.True);
            string third = provider.RequestId;
            provider.RewardAndClose();
            game.AdvanceClock(3f); Collide();
            provider.Result(third, RewardedEnergyOutcome.Rewarded); provider.Close(third);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.RequestRewardedRevive(), Is.False);
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LeavingTheResultRejectsALateRewardEvenIfAnotherAttemptHasEnded()
        {
            game.StartGame(GameMode.Classic); game.SetDirection(Vector2Int.right); Collide();
            game.RequestRewardedRevive(); string old = provider.RequestId;
            provider.Close(old); provider.Result(old, RewardedEnergyOutcome.Cancelled);
            game.ShowMenu();
            provider.Result(old, RewardedEnergyOutcome.Rewarded);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            game.StartGame(GameMode.Classic); game.SetDirection(Vector2Int.right); Collide();
            provider.Result(old, RewardedEnergyOutcome.Rewarded);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.AttemptAssisted, Is.False);
            Assert.That(game.RequestRewardedRevive(), Is.True);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TimedTimeoutReviveGivesFifteenSecondsAfterTheCountdown()
        {
            game.StartGame(GameMode.Timed); game.SetDirection(Vector2Int.right);
            game.AdvanceClock(121f);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.TimeRemaining, Is.Zero);
            game.RequestRewardedRevive(); provider.RewardAndClose();
            Assert.That(game.TimeRemaining, Is.EqualTo(15f));
            game.AdvanceClock(3f);
            Assert.That(game.TimeRemaining, Is.EqualTo(15f));
            game.AdvanceClock(.1f);
            Assert.That(game.TimeRemaining, Is.EqualTo(14.9f).Within(.001f));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AssistedQuoteCapsStarsAndRecordsWordsOnlyOnceAcrossBothDefeats()
        {
            game.StartLevel(1); game.SetDirection(Vector2Int.right);
            CollectWord(); game.ContinueAfterWord(); game.SetDirection(game.Snake.Direction); Collide();
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(1), "The defeat saves progress before Android can kill the app.");
            game.RequestRewardedRevive(); provider.RewardAndClose(); game.AdvanceClock(3f);
            while (game.State == GameState.Playing)
            {
                CollectWord();
                if (game.State != GameState.WordComplete) break;
                game.ContinueAfterWord(); game.SetDirection(game.Snake.Direction);
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.LastLevelStars, Is.EqualTo(2));
            Assert.That(game.Progression.GetBestStars(1), Is.EqualTo(2));
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(game.LevelWordGoal));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(1));
            var ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            string result = ui.transform.Find("SafeArea/LevelComplete/Result").GetComponent<TMP_Text>().text;
            Assert.That(result, Does.Contain("С продолжением"));
            game.ShowMenu();
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(game.LevelWordGoal), "Leaving the result cannot add words again.");
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ASecondDefeatSavesOnlyNewWordsAndNewAttemptRestoresReviveEligibility()
        {
            game.StartGame(GameMode.Classic); game.SetDirection(Vector2Int.right);
            game.Words.SetWord("КОТ"); CollectWord();
            game.ContinueAfterWord(); game.SetDirection(game.Snake.Direction); Collide();
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(1));
            game.RequestRewardedRevive(); provider.RewardAndClose(); game.AdvanceClock(3f);
            game.Words.SetWord("ДОМ"); CollectWord();
            game.ContinueAfterWord(); game.SetDirection(game.Snake.Direction); Collide();
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(2));
            game.Restart(); game.SetDirection(Vector2Int.right); Collide();
            Assert.That(game.AttemptAssisted, Is.False);
            Assert.That(game.RequestRewardedRevive(), Is.True);
            Assert.That(game.Settings.wordsCompleted, Is.EqualTo(2));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        void CollectWord()
        {
            while (game.State == GameState.Playing && game.CurrentIndex < game.TargetWord.Length)
                Collect(game.Words.NextLetter);
        }

        void Collect(char letter)
        {
            game.Snake.Reset(4);
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(game.IsCampaign), letter), Is.True);
            game.Step();
        }

        void Collide()
        {
            game.Snake.Reset(4);
            var cells = (List<Vector2Int>)game.Snake.Cells;
            cells.Clear();
            cells.AddRange(new[] { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(4, 2), new Vector2Int(3, 2) });
            game.Letters.Reset();
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
        }
    }
}
