using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class AdPlacementFlowTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = SaveKey + ".backup";
        private bool hadSave, hadBackup;
        private string originalSave, originalBackup;
        private GameManager game;
        private GameUI ui;
        private RewardedAdsConfig config;
        private RewardedProvider energy, revive;
        private InterstitialProvider interstitial;
        private double now;

        private sealed class RewardedProvider : IRewardedAdProvider, IRewardedAdExposure, IRewardedAdCloseEvents
        {
            private string pending;
            public string LastRequest { get; private set; }
            public int Shows { get; private set; }
            public bool IsReady => pending == null;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready placement fixture";
            public event Action<string, RewardedEnergyOutcome> Finished;
            public event Action<string> Shown;
            public event Action<string> Closed;
            public bool TryShow(string requestId)
            {
                if (!IsReady) return false;
                pending = LastRequest = requestId;
                Shows++;
                Shown?.Invoke(requestId);
                return true;
            }
            public void Reward(string requestId)
            {
                pending = null;
                Finished?.Invoke(requestId, RewardedEnergyOutcome.Rewarded);
                Closed?.Invoke(requestId);
            }
            public void Dispose() { pending = null; Finished = null; Shown = null; Closed = null; }
        }

        private sealed class InterstitialProvider : IInterstitialAdProvider
        {
            public int Shows { get; private set; }
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready interstitial fixture";
            public event Action<string> Shown;
            public event Action<string, InterstitialAdOutcome> Finished;
            public bool TryShow(string requestId)
            {
                Shows++;
                Shown?.Invoke(requestId);
                Finished?.Invoke(requestId, InterstitialAdOutcome.Closed);
                return true;
            }
            public void Dispose() { Shown = null; Finished = null; }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            originalSave = PlayerPrefs.GetString(SaveKey); originalBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, fixture); PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            game.enabled = false;
            config = UnityEngine.Object.Instantiate(Resources.Load<RewardedAdsConfig>("RewardedAdsConfig"));
            var configField = typeof(GameManager).GetField("adConfig", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(configField, Is.Not.Null, "The placement configuration must be bound before testing its gates.");
            configField.SetValue(game, config);
            energy = new RewardedProvider(); revive = new RewardedProvider();
            game.ConfigureRewardedEnergy(energy);
            game.ConfigureRewardedRevive(revive);
            interstitial = new InterstitialProvider();
            now = 0d;
            game.ConfigureInterstitialAds(interstitial, () => now);
            now = 180d;
            for (int i = 0; i < 5; i++) Assert.That(game.Progression.TrySpendEnergy(), Is.True);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Ad placements cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (config != null) UnityEngine.Object.Destroy(config);
            if (hadSave) PlayerPrefs.SetString(SaveKey, originalSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, originalBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
            LogAssert.NoUnexpectedReceived();
        }

        [TestCase(GameState.Ready)]
        [TestCase(GameState.Playing)]
        [TestCase(GameState.Countdown)]
        [TestCase(GameState.Paused)]
        public void EnergyVideoCannotInterruptMovementOrItsPreparation(GameState state)
        {
            game.StartGame(GameMode.Classic);
            if (state != GameState.Ready) game.SetDirection(Vector2Int.right);
            if (state == GameState.Paused || state == GameState.Countdown) game.Pause();
            if (state == GameState.Countdown) game.Resume();
            Assert.That(game.State, Is.EqualTo(state));
            var head = game.Snake.Cells[0];
            int energyBefore = game.Progression.Energy;

            game.RequestRewardedEnergy();

            Assert.That(energy.Shows, Is.Zero, "A ready SDK must not open a video over gameplay or its countdown.");
            Assert.That(game.RewardedAdBusy, Is.False);
            Assert.That(game.State, Is.EqualTo(state));
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Assert.That(game.Progression.Energy, Is.EqualTo(energyBefore));
        }

        [Test]
        public void DisabledEnergyPlacementHidesItsActionAndRejectsDirectRequests()
        {
            SetPlacementFlag("enableRewardedEnergy", false);
            ui.ShowEnergyDepleted(1);
            game.RequestRewardedEnergy();

            Assert.That(energy.Shows, Is.Zero);
            Assert.That(ui.transform.Find("SafeArea/Energy/Rewarded").gameObject.activeSelf, Is.False);
            Assert.That(ui.transform.Find("SafeArea/Energy/Close").GetComponent<Button>().interactable, Is.True);
        }

        [Test]
        public void DisabledRevivePlacementHidesItsActionAndPreservesResultNavigation()
        {
            SetPlacementFlag("enableRewardedRevive", false);
            FinishRun();

            Assert.That(game.RequestRewardedRevive(), Is.False);
            Assert.That(revive.Shows, Is.Zero);
            Assert.That(ui.transform.Find("SafeArea/GameOver/RewardedRevive").gameObject.activeSelf, Is.False);
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
        }

        [Test]
        public void DisabledInterstitialPlacementContinuesTheThirdResultImmediately()
        {
            SetPlacementFlag("enableInterstitial", false);
            for (int i = 0; i < 3; i++)
            {
                FinishRun();
                game.ShowMenu();
                Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
                Assert.That(game.InterstitialAds.IsShowing, Is.False);
            }
            Assert.That(interstitial.Shows, Is.Zero, "Disabled placement must bypass even a ready SDK after its grace period.");
        }

        [Test]
        public void DisabledAdsKeepRewardedActionsAndInterstitialsUnavailable()
        {
            typeof(GameManager).GetProperty("MonetizationEnabled").SetValue(game, false);
            ui.ShowEnergyDepleted(1);
            game.RequestRewardedEnergy();
            Assert.That(energy.Shows, Is.Zero);
            Assert.That(ui.transform.Find("SafeArea/Energy/Rewarded").gameObject.activeSelf, Is.False);
            ui.CloseEnergy();
            for (int i = 0; i < 3; i++)
            {
                FinishRun();
                Assert.That(game.RequestRewardedRevive(), Is.False);
                Assert.That(ui.transform.Find("SafeArea/GameOver/RewardedRevive").gameObject.activeSelf, Is.False);
                game.ShowMenu();
            }
            Assert.That(revive.Shows, Is.Zero);
            Assert.That(interstitial.Shows, Is.Zero);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
        }

        [Test]
        public void MenuEnergyPlacementGrantsOnlyOneConfirmedReward()
        {
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            int before = game.Progression.Energy;
            game.RequestRewardedEnergy();
            game.RequestRewardedEnergy();
            Assert.That(energy.Shows, Is.EqualTo(1));
            Assert.That(game.RewardedAdBusy, Is.True);
            Assert.That(game.Progression.Energy, Is.EqualTo(before), "Opening a video must not grant its reward.");
            string request = energy.LastRequest;
            energy.Reward(request);
            energy.Reward(request);
            Assert.That(game.Progression.Energy, Is.EqualTo(before + 5));
            Assert.That(game.Progression.RewardedAdsRemaining, Is.EqualTo(2));
            Assert.That(game.RewardedAdBusy, Is.False);
            Assert.That(new ProgressionService(new SaveManager()).Energy, Is.EqualTo(before + 5));
        }

        private void SetPlacementFlag(string fieldName, bool enabled)
        {
            var field = typeof(RewardedAdsConfig).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing configurable advertising placement: " + fieldName);
            field.SetValue(config, enabled);
            Assert.That(typeof(GameManager).GetField("adConfig", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
            game.UpdateSettings();
        }

        private void FinishRun()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Letters.Reset();
            var cells = (HashSet<Vector2Int>)game.ObstacleCells;
            cells.Clear();
            cells.Add(game.Snake.NextCell(false));
            game.Step();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
        }
    }
}
