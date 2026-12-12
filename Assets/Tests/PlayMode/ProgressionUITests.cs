using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class ProgressionUITests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private bool hadSave;
        private bool hadBackup;
        private string previousSave;
        private string previousBackup;
        private GameManager game;
        private GameUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            string testSave = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, musicEnabled = false, soundEnabled = false,
                vibrationEnabled = false, controlType = 1
            });
            PlayerPrefs.SetString(SaveKey, testSave);
            PlayerPrefs.SetString(BackupKey, testSave);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
            ui = Object.FindAnyObjectByType<GameUI>();
            Assert.That(game, Is.Not.Null);
            Assert.That(ui, Is.Not.Null);
            game.enabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var active = SceneManager.GetActiveScene();
            var empty = SceneManager.CreateScene("Progression UI cleanup");
            SceneManager.SetActiveScene(empty);
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator CampaignStartAndActualVictoryButtonsKeepProgress()
        {
            Click("MainMenu/Campaign");
            Click("Campaign/Start");
            Assert.That(game.IsCampaign, Is.True);
            Assert.That(game.CampaignLevel, Is.EqualTo(1));
            Assert.That(game.Progression.Energy, Is.EqualTo(9));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(Find("GameHUD/Countdown").gameObject.activeSelf, Is.False);
            Assert.That(Text("GameHUD/Status"), Is.EqualTo(L10n.Tr("Нажми стрелку, чтобы начать", "Press an arrow to start")));
            Assert.That(ui.transform.Find("NeonBackdrop").gameObject.activeSelf, Is.False);
            Vector2 gamepadViewport = ui.BoardRect.rect.size;
            game.Settings.controlType = 0;
            game.UpdateSettings();
            Assert.That(Text("GameHUD/Status"), Is.EqualTo(L10n.Tr("Свайпни по полю, чтобы начать", "Swipe on the board to start")));
            Vector2 swipeViewport = ui.BoardRect.rect.size;
            Assert.That(swipeViewport.x * swipeViewport.y, Is.GreaterThan(gamepadViewport.x * gamepadViewport.y),
                "Swipe controls return the gamepad space to the board.");
            game.Settings.controlType = 1;
            game.UpdateSettings();
            var word = Find("GameHUD/TargetWord").GetComponent<TMP_Text>();
            Assert.That(word.isActiveAndEnabled, Is.True);
            Assert.That(word.text, Is.Not.Empty, "The player can read the target before choosing a direction.");
            // Activating the HUD schedules its Canvas and TMP layout for this frame.
            // Check rendered characters after that lifecycle, not the previous inactive mesh.
            Canvas.ForceUpdateCanvases();
            yield return null;
            word.ForceMeshUpdate();
            Assert.That(word.rectTransform.rect.width, Is.GreaterThan(0), "The visible word must have layout space.");
            Assert.That(word.textInfo.characterCount, Is.GreaterThan(0), "The word must produce rendered characters.");
            Assert.That(word.GetParsedText().Replace(" ", ""), Is.EqualTo(game.TargetWord));
            game.AdvanceClock(15f);
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Click("GameHUD/DirectionButtons/Right");
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            Assert.That(Find("GameHUD/Countdown").gameObject.activeSelf, Is.False);

            var quote = game.CampaignDefinition;
            int energy = game.Progression.Energy;
            for (int i = 0; i < quote.QuoteWords.Count; i++)
            {
                string expectedWord = quote.QuoteWords[i];
                Assert.That(game.TargetWord, Is.EqualTo(expectedWord));
                foreach (char letter in expectedWord) Collect(letter);
                Assert.That(game.WordsCompleted, Is.EqualTo(i + 1));
                if (i == quote.QuoteWords.Count - 1) break;
                Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
                AssertVisible("WordComplete");
                Assert.That(Find("LevelComplete").gameObject.activeSelf, Is.False, "The victory screen belongs only to the final quote word.");
                Assert.That(Text("WordComplete/Word"), Does.Contain(expectedWord));
                Click("WordComplete/NextWord");
                Assert.That(game.State, Is.EqualTo(GameState.Ready));
                Assert.That(Find("GameHUD/Countdown").gameObject.activeSelf, Is.False);
                AssertVisible("GameHUD/DirectionButtons");
                Assert.That(game.TargetWord, Is.EqualTo(quote.QuoteWords[i + 1]));
                Assert.That(game.Progression.Energy, Is.EqualTo(energy));
                Click("GameHUD/DirectionButtons/Right");
                Assert.That(game.State, Is.EqualTo(GameState.Playing));
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            AssertVisible("LevelComplete");
            Assert.That(Text("LevelComplete/Quote"), Does.Contain(quote.QuoteText));
            Assert.That(Text("LevelComplete/Quote"), Does.Contain(quote.QuoteAuthor));
            Assert.That(game.LastLevelStars, Is.EqualTo(3));
            Assert.That(game.LastLevelXp, Is.GreaterThan(0));
            Assert.That(Text("LevelComplete/Reward"), Does.Contain(game.LastLevelXp.ToString()));
            int earnedXp = game.Progression.SeasonXp;
            Click("LevelComplete/BattlePass");
            AssertVisible("BattlePass");
            Click("BattlePass/Back");
            AssertVisible("LevelComplete");
            Assert.That(game.Progression.SeasonXp, Is.EqualTo(earnedXp));
            Click("LevelComplete/NextLevel");
            Assert.That(game.CampaignLevel, Is.EqualTo(2));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Progression.Energy, Is.EqualTo(8));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WholeTargetWordRemainsVisibleInShortHudLine()
        {
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            game.Words.SetWord("ВНИМАНИЕ");
            game.UpdateSettings();
            var word = Find("GameHUD/TargetWord").GetComponent<TMP_Text>();
            // This height reproduces a wide Game View's HUD line independently of
            // which aspect ratio the editor happens to use while running tests.
            word.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 46);
            Canvas.ForceUpdateCanvases();
            yield return null;
            word.ForceMeshUpdate();
            Assert.That(word.GetParsedText().Replace(" ", ""), Is.EqualTo("ВНИМАНИЕ"));
            int visibleLetters = 0;
            for (int i = 0; i < word.textInfo.characterCount; i++)
            {
                var character = word.textInfo.characterInfo[i];
                if (character.character == ' ') continue;
                Assert.That(character.isVisible, Is.True, "Every target letter must be drawn.");
                visibleLetters++;
            }
            Assert.That(visibleLetters, Is.EqualTo(8));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EnergyModalPreservesMapSelectionAndRequiresEditorResult()
        {
            Assert.That(game.Progression.CompleteLevel(1, 3, "ui-energy-unlock"), Is.True);
            for (int i = 0; i < ProgressionService.EnergyCap; i++)
                Assert.That(game.Progression.TrySpendEnergy(), Is.True);
            Click("MainMenu/Campaign");
            Assert.That(Find("Campaign").GetComponent<CampaignUI>().SelectedLevel, Is.EqualTo(2));
            Click("Campaign/Start");
            AssertVisible("Energy");
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.Progression.Energy, Is.Zero);
            if (!game.MonetizationEnabled)
            {
                Assert.That(Find("Energy/Rewarded").gameObject.activeInHierarchy, Is.False);
                AssertVisible("Energy/Timer");
                Click("Energy/Close");
                AssertVisible("Campaign");
                yield break;
            }
            Assert.That(Text("Energy/Rewarded/Caption"), Does.Contain("редактор"));
            Click("Energy/Rewarded");
            AssertVisible("Energy/EditorResultChoices");
            Assert.That(game.Progression.Energy, Is.Zero, "Opening the editor test must not grant anything.");
            Click("Energy/EditorResultChoices/Cancel");
            Assert.That(game.Progression.Energy, Is.Zero);
            Assert.That(game.Progression.RewardedAdsRemaining, Is.EqualTo(3));
            Click("Energy/Rewarded");
            Click("Energy/EditorResultChoices/Error");
            Assert.That(game.Progression.Energy, Is.Zero);
            Assert.That(game.Progression.RewardedAdsRemaining, Is.EqualTo(3));
            Click("Energy/Rewarded");
            var staleReward = Find("Energy/EditorResultChoices/Reward").GetComponent<Button>();
            Click("Energy/EditorResultChoices/Reward");
            Assert.That(game.Progression.Energy, Is.EqualTo(5));
            Assert.That(game.Progression.RewardedAdsRemaining, Is.EqualTo(2));
            staleReward.onClick.Invoke();
            Assert.That(game.Progression.Energy, Is.EqualTo(5), "A repeated result callback must not repeat the reward.");
            Click("Energy/Close");
            AssertVisible("Campaign");
            Assert.That(Find("Campaign").GetComponent<CampaignUI>().SelectedLevel, Is.EqualTo(2));
            Click("Campaign/Start");
            Assert.That(game.CampaignLevel, Is.EqualTo(2));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Progression.Energy, Is.EqualTo(4));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PassAndDailyButtonsClaimOnceAndDoNotDuplicateRows()
        {
            game.Progression.RecordWord(); game.Progression.RecordWord(); game.Progression.RecordWord();
            game.Settings.progression.seasonXp = 200;
            game.Settings.progression.energy = 5;
            game.UpdateSettings();
            ui.OpenBattlePass();
            Assert.That(Find("BattlePass/RewardList/Viewport/Content").childCount, Is.EqualTo(20));
            const string passClaim = "BattlePass/RewardList/Viewport/Content/Tier_01/Claim";
            Click(passClaim);
            Assert.That(game.Progression.Energy, Is.EqualTo(7));
            Assert.That(game.Progression.IsPassClaimed(1), Is.True);
            Assert.That(Find(passClaim).GetComponent<Button>().interactable, Is.False);
            Find(passClaim).GetComponent<Button>().onClick.Invoke();
            Assert.That(game.Progression.Energy, Is.EqualTo(7));
            Click("BattlePass/Back");
            ui.OpenBattlePass();
            Assert.That(Find("BattlePass/RewardList/Viewport/Content").childCount, Is.EqualTo(20));
            Assert.That(Text(passClaim + "/Caption"), Is.EqualTo("Получено"));
            Click("BattlePass/Back");
            ui.OpenDailyTasks();
            const string dailyClaim = "DailyTasks/TaskList/Viewport/Content/Task_0/Claim";
            Click(dailyClaim);
            Assert.That(game.Progression.SeasonXp, Is.EqualTo(230));
            Assert.That(game.Progression.GetDailyTask(0).Claimed, Is.True);
            Find(dailyClaim).GetComponent<Button>().onClick.Invoke();
            Assert.That(game.Progression.SeasonXp, Is.EqualTo(230));
            Click("DailyTasks/Back");
            ui.OpenDailyTasks();
            Assert.That(Find("DailyTasks/TaskList/Viewport/Content").childCount, Is.EqualTo(3));
            Assert.That(Text(dailyClaim + "/Caption"), Is.EqualTo("Получено"));
            var saved = new SaveManager().Data.progression;
            Assert.That(saved.claimedPassTiers, Does.Contain(1));
            Assert.That(saved.claimedDailyTasks, Does.Contain(0));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CampaignListRevealsCurrentLevelAndFreeModeWorksWithoutEnergy()
        {
            for (int level = 1; level < 20; level++)
                Assert.That(game.Progression.CompleteLevel(level, 3, "ui-scroll-" + level), Is.True);
            game.Settings.progression.energy = 0;
            game.UpdateSettings();
            Click("MainMenu/Campaign");
            yield return null;
            yield return null;
            var list = Find("Campaign/LevelList").GetComponent<ScrollRect>();
            Assert.That(list.verticalNormalizedPosition, Is.LessThan(.7f));
            Assert.That(Find("Campaign").GetComponent<CampaignUI>().SelectedLevel, Is.EqualTo(20));
            Assert.That(Find("Campaign/LevelList/Viewport/Content").childCount, Is.EqualTo(CampaignCatalog.TotalLevels));
            Assert.That(Find("Campaign/LevelList/Viewport/Content/Level_21").GetComponent<Button>().interactable, Is.False);
            Click("Campaign/Back");
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.IsCampaign, Is.False);
            Assert.That(game.Progression.Energy, Is.Zero);
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            LogAssert.NoUnexpectedReceived();
        }

        private void Collect(char letter)
        {
            // Progression/UI transitions use real pickups on a fresh safe local path.
            game.Snake.Reset(4);
            ((HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(true), letter), Is.True);
            game.Step();
        }
        private Transform Find(string path)
        {
            var result = ui.transform.Find("SafeArea/" + path);
            Assert.That(result, Is.Not.Null, path);
            return result;
        }
        private string Text(string path) => Find(path).GetComponent<TMP_Text>().text;
        private void Click(string path)
        {
            var button = Find(path).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, path);
            Assert.That(button.gameObject.activeInHierarchy, Is.True, path);
            Assert.That(button.interactable, Is.True, path);
            button.onClick.Invoke();
        }
        private void AssertVisible(string path) => Assert.That(Find(path).gameObject.activeInHierarchy, Is.True, path);
    }
}
