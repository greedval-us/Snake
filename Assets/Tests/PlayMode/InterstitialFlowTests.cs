using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class InterstitialFlowTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave, previousBackup;
        private bool hadSave, hadBackup;
        private double now;
        private GameManager game;
        private ControlledInterstitialProvider provider;

        // The SDK is the only substitute: scenes, run completion, energy and transitions are real.
        private sealed class ControlledInterstitialProvider : IInterstitialAdProvider
        {
            private string pendingId;
            public bool Ready = true;
            public bool AcceptShow = true;
            public bool IsReady => Ready && pendingId == null;
            public bool IsEditorTest => false;
            public string StatusMessage => "Controlled interstitial SDK";
            public string PendingId => pendingId;
            public event Action<string> Shown;
            public event Action<string, InterstitialAdOutcome> Finished;

            public bool TryShow(string requestId)
            {
                if (!IsReady || !AcceptShow) return false;
                pendingId = requestId;
                Shown?.Invoke(requestId);
                return true;
            }

            public void Finish(InterstitialAdOutcome outcome = InterstitialAdOutcome.Closed)
            {
                string requestId = pendingId;
                pendingId = null;
                Finished?.Invoke(requestId, outcome);
            }

            public void RepeatFinish(string requestId)
            {
                Finished?.Invoke(requestId, InterstitialAdOutcome.Closed);
            }

            public void Dispose()
            {
                pendingId = null;
                Shown = null;
                Finished = null;
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string fixture = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, fixture);
            PlayerPrefs.SetString(BackupKey, fixture);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = UnityEngine.Object.FindAnyObjectByType<GameManager>();
            Assert.That(game, Is.Not.Null);
            game.enabled = false;
            now = 0;
            provider = new ControlledInterstitialProvider();
            game.ConfigureInterstitialAds(provider, () => now);
            now = 180; // The player has already had the initial two-minute ad-free grace period.
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Interstitial flow cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ThirdFinishedRunWaitsAtResultAndFreezesGameplayUntilAdCloses()
        {
            FinishClassicRun();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            FinishClassicRun();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            FinishClassicRun();
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.EqualTo(3));
            Assert.That(game.InterstitialAds.IsShowing, Is.False, "Results must remain readable until the player leaves them.");

            var head = game.Snake.Cells[0];
            game.Restart();
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            game.SetDirection(Vector2Int.up);
            game.Step();
            game.AdvanceClock(10f);
            Assert.That(game.Snake.Cells[0], Is.EqualTo(head));
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));

            provider.Finish();
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.AdvanceClock(3f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AbandonBeforeMovementPauseRestartAndWordCompleteDoNotCountAsFinishedRuns()
        {
            game.StartGame(GameMode.Classic);
            game.ShowMenu();
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            game.Pause();
            game.Restart();
            game.SetDirection(Vector2Int.right);
            game.Words.SetWord("КОТ");
            Collect('К'); Collect('О'); Collect('Т');
            Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.Zero);
            game.ContinueAfterWord();
            game.ShowMenu();

            FinishClassicRun();
            game.ShowMenu();
            FinishClassicRun();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.EqualTo(2));
            FinishClassicRun();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            provider.Finish();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DuplicateCampaignRestartDuringAdChargesOnlyOneNewAttempt()
        {
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.EqualTo(3));
            int energy = game.Progression.Energy;
            int attempts = game.Settings.gamesPlayed;

            game.Restart();
            string requestId = provider.PendingId;
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            game.Restart();
            game.ShowMenu();
            Assert.That(game.StartLevel(1), Is.False);
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts));

            provider.Finish();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.CampaignLevel, Is.EqualTo(1));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts + 1));
            provider.RepeatFinish(requestId);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(attempts + 1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CooldownWaitsForANewResultInsteadOfInterruptingTheNextGame()
        {
            FinishThreeClassicRuns();
            game.ShowMenu();
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            provider.Finish();
            now = 181;

            FinishThreeClassicRuns();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            now = 301;
            game.AdvanceClock(.01f);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            CollideWithWall();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            provider.Finish();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator UnavailableAdContinuesAndBecomingReadyDoesNotReuseAnOldResult()
        {
            provider.Ready = false;
            FinishThreeClassicRuns();
            game.Restart();
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            provider.Ready = true;
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            FinishClassicRun();
            game.ShowMenu();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            provider.Finish();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FailedAdDoesNotBlockTheRequestedTransition()
        {
            FinishThreeClassicRuns();
            game.Restart();
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            provider.Finish(InterstitialAdOutcome.Failed);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LockedLevelAndNoEnergyRefusalsNeverOpenAnInterstitial()
        {
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            Assert.That(game.InterstitialAds.CompletedRunsSinceAd, Is.EqualTo(3));
            Assert.That(game.StartLevel(30), Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            while (game.Progression.TrySpendEnergy()) { }
            game.Restart();
            Assert.That(game.Progression.Energy, Is.Zero);
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            Assert.That(game.StartLevel(1), Is.False);
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CampaignResultNavigationResumesOnceAndKeepsOtherScreensUsable()
        {
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            game.ShowMenu();
            FinishCampaignRun();
            var ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            int energy = game.Progression.Energy;
            ui.OpenCampaign();
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            Assert.That(ui.transform.Find("SafeArea/Campaign").gameObject.activeSelf, Is.False);
            Assert.That(ui.transform.Find("SafeArea/Interstitial").gameObject.activeSelf, Is.True);
            provider.Finish();
            Assert.That(ui.transform.Find("SafeArea/Campaign").gameObject.activeSelf, Is.True);
            Assert.That(ui.transform.Find("SafeArea/Interstitial").gameObject.activeSelf, Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));

            ui.OpenBattlePass();
            Assert.That(ui.transform.Find("SafeArea/BattlePass").gameObject.activeSelf, Is.True);
            Assert.That(game.InterstitialAds.IsShowing, Is.False);
            ui.CloseLocalScreen();
            Assert.That(ui.transform.Find("SafeArea/Campaign").gameObject.activeSelf, Is.True);
            Assert.That(game.StartLevel(1), Is.True);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy - 1));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator QuoteResultMainMenuWaitsForAdAndPreservesRewards()
        {
            FinishClassicRun();
            game.ShowMenu();
            FinishClassicRun();
            game.ShowMenu();
            FinishCampaignRun();
            var safe = UnityEngine.Object.FindAnyObjectByType<GameUI>().transform.Find("SafeArea");
            var menu = safe.Find("LevelComplete/MainMenu").GetComponent<Button>();
            Assert.That(menu.isActiveAndEnabled && menu.interactable, Is.True);
            Assert.That(safe.Find("LevelComplete/NextLevel").gameObject.activeInHierarchy, Is.True);
            Assert.That(safe.Find("ReturnToMenu").gameObject.activeInHierarchy, Is.False);
            int energy = game.Progression.Energy;
            int xp = game.Progression.SeasonXp;

            menu.onClick.Invoke();
            string request = provider.PendingId;
            Assert.That(game.InterstitialAds.IsShowing, Is.True);
            Assert.That(menu.interactable, Is.False);
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            provider.Finish();
            provider.RepeatFinish(request);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            var saved = new ProgressionService(new SaveManager());
            Assert.That(saved.GetBestStars(1), Is.EqualTo(3));
            Assert.That(saved.UnlockedLevel, Is.EqualTo(2));
            Assert.That(saved.SeasonXp, Is.EqualTo(xp));
            Assert.That(saved.Energy, Is.EqualTo(energy));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FinalQuoteReturnsToMainMenuFromTheFirstActionRow()
        {
            int lastLevel = ProgressionService.LevelCount;
            for (int level = 1; level < lastLevel; level++)
                game.Settings.progression.levels.Add(new LevelProgressData { level = level, bestStars = 3 });
            game.Progression.Refresh();
            FinishCampaignRun(lastLevel);
            yield return null;

            var safe = UnityEngine.Object.FindAnyObjectByType<GameUI>().transform.Find("SafeArea");
            var menu = safe.Find("LevelComplete/MainMenu").GetComponent<Button>();
            var next = (RectTransform)safe.Find("LevelComplete/NextLevel");
            var rect = (RectTransform)menu.transform;
            Assert.That(next.gameObject.activeSelf, Is.False);
            Assert.That(rect.anchorMax.y, Is.EqualTo(next.anchorMax.y));
            Assert.That(safe.Find("ReturnToMenu").gameObject.activeInHierarchy, Is.False);

            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(menu));
            ExecuteEvents.Execute(menu.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(safe.Find("MainMenu").gameObject.activeInHierarchy, Is.True);
            var saved = new ProgressionService(new SaveManager());
            Assert.That(saved.CompletedLevels, Is.EqualTo(lastLevel));
            Assert.That(saved.GetBestStars(lastLevel), Is.EqualTo(3));
            LogAssert.NoUnexpectedReceived();
        }

        private void FinishThreeClassicRuns()
        {
            FinishClassicRun();
            game.ShowMenu();
            FinishClassicRun();
            game.ShowMenu();
            FinishClassicRun();
        }

        private void FinishClassicRun()
        {
            game.StartGame(GameMode.Classic);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.SetDirection(Vector2Int.right);
            CollideWithWall();
        }

        private void CollideWithWall()
        {
            for (int step = 0; step < game.Grid.Capacity && game.State == GameState.Playing; step++)
            {
                game.Letters.Reset();
                game.Step();
            }
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
        }

        private void FinishCampaignRun(int level = 1)
        {
            Assert.That(game.StartLevel(level), Is.True);
            game.SetDirection(Vector2Int.right);
            int wordCount = game.CampaignDefinition.QuoteWords.Count;
            for (int index = 0; index < wordCount; index++)
            {
                string target = game.TargetWord;
                foreach (char letter in target)
                {
                    game.Snake.Reset(4);
                    Collect(letter);
                }
                if (index + 1 < wordCount)
                {
                    Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
                    game.ContinueAfterWord();
                    game.SetDirection(game.Snake.Direction);
                }
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
        }

        private void Collect(char letter)
        {
            // Advertising flow is independent of the generated obstacle route.
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(game.IsCampaign), letter), Is.True);
            game.Step();
        }
    }
}
