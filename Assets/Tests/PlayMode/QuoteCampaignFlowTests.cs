using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SnakeWords.Tests
{
    public sealed class QuoteCampaignFlowTests
    {
        private const string Key = "SnakeWords.Save.v1";
        private const string Backup = "SnakeWords.Save.v1.backup";
        private string saved, backup;
        private bool hadSave, hadBackup;
        private GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(Key); hadBackup = PlayerPrefs.HasKey(Backup);
            saved = PlayerPrefs.GetString(Key); backup = PlayerPrefs.GetString(Backup);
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("Quote flow cleanup"));
            yield return SceneManager.UnloadSceneAsync(old);
            if (hadSave) PlayerPrefs.SetString(Key, saved); else PlayerPrefs.DeleteKey(Key);
            if (hadBackup) PlayerPrefs.SetString(Backup, backup); else PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator FirstThreeQuotesStartWithAReachableLetterAfterTwoClearSteps()
        {
            var previousLanguage = L10n.Language;
            try
            {
                foreach (var language in new[] { GameLanguage.Russian, GameLanguage.English })
                {
                    L10n.SetLanguage(language);
                    for (int level = 1; level <= 3; level++)
                    {
                        Assert.That(game.StartLevel(level), Is.True);
                        game.SetDirection(game.Snake.Direction);
                        for (int step = 0; step < 2; step++)
                        {
                            game.Step();
                            Assert.That(game.State, Is.EqualTo(GameState.Playing));
                            Assert.That(game.Score, Is.Zero);
                        }
                        Assert.That(game.Letters.Letters[game.Snake.NextCell(true)], Is.EqualTo(game.Words.NextLetter));
                        game.Step();
                        Assert.That(game.Score, Is.GreaterThan(0));
                        game.Progression.CompleteLevel(level, 3, "opening-test-" + language + level);
                        game.ShowMenu();
                    }
                }
            }
            finally { L10n.SetLanguage(previousLanguage); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampaignMistakeKeepsCollectedLettersAndDoesNotGrowSnake()
        {
            Assert.That(game.StartLevel(1), Is.True);
            game.SetDirection(Vector2Int.right);
            game.Words.SetWord("КОТ");
            Collect('К');
            int length = game.SnakeLength;
            Collect('А');
            Assert.That(game.CurrentIndex, Is.EqualTo(1), "A mistake must preserve the collected quote letters.");
            Assert.That(game.Words.NextLetter, Is.EqualTo('О'));
            Assert.That(game.SnakeLength, Is.EqualTo(length), "Only correct letters grow the snake.");
            Collect('О'); Collect('Т');
            Assert.That(game.WordsCompleted, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChangingOnlyTheTopOfTheViewportRefitsTheBoard()
        {
            game.StartGame(GameMode.Classic);
            game.SetDirection(Vector2Int.right);
            yield return null;
            var board = Object.FindAnyObjectByType<BoardView>();
            Canvas.ForceUpdateCanvases();
            board.SendMessage("LateUpdate");
            var topCell = board.transform.Find("Pooled board visuals/Cell " + (game.Grid.Capacity - 1));
            Assert.That(topCell, Is.Not.Null);
            float previousTop = topCell.position.y;
            var area = Object.FindAnyObjectByType<GameUI>().BoardRect;
            Vector2 lowerAnchor = area.anchorMin;
            area.anchorMax = new Vector2(area.anchorMax.x, area.anchorMax.y - .10f);
            Canvas.ForceUpdateCanvases();
            board.SendMessage("LateUpdate");
            Assert.That(area.anchorMin, Is.EqualTo(lowerAnchor));
            Assert.That(topCell.position.y, Is.LessThan(previousTop - .1f), "Changing only the upper HUD boundary must resize the board.");
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            Assert.That(Camera.main.WorldToScreenPoint(topCell.position).y, Is.LessThan(corners[2].y));
        }

        [UnityTest]
        public IEnumerator CampaignCollectsTheActualQuotationInOrderWithoutExtraEnergy()
        {
            Assert.That(game.StartLevel(1), Is.True);
            int energy = game.Progression.Energy;
            var definition = game.CampaignDefinition;
            game.SetDirection(Vector2Int.right);
            for (int index = 0; index < definition.QuoteWords.Count; index++)
            {
                Assert.That(game.TargetWord, Is.EqualTo(definition.QuoteWords[index]));
                game.Snake.Reset(4);
                string target = game.TargetWord;
                foreach (char letter in target) Collect(letter);
                Assert.That(game.WordsCompleted, Is.EqualTo(index + 1));
                if (index + 1 < definition.RequiredWords)
                {
                    Assert.That(game.State, Is.EqualTo(GameState.WordComplete));
                    Assert.That(game.Progression.CompletedLevels, Is.Zero);
                    game.ContinueAfterWord();
                    Assert.That(game.State, Is.EqualTo(GameState.Ready));
                    game.SetDirection(game.Snake.Direction);
                }
            }
            Assert.That(game.State, Is.EqualTo(GameState.LevelComplete));
            Assert.That(game.Progression.Energy, Is.EqualTo(energy));
            Assert.That(game.Progression.UnlockedLevel, Is.EqualTo(2));
            var ui = Object.FindAnyObjectByType<GameUI>();
            var result = ui.transform.Find("SafeArea/LevelComplete/Quote").GetComponent<TMPro.TMP_Text>();
            Assert.That(result.text, Does.Contain(definition.QuoteText));
            Assert.That(result.text, Does.Contain(definition.QuoteAuthor));
            yield return null;
        }

        [UnityTest]
        public IEnumerator GamepadFitsBelowTheBoard()
        {
            game.Settings.controlType = 1;
            game.StartLevel(1);
            Canvas.ForceUpdateCanvases();
            var ui = Object.FindAnyObjectByType<GameUI>();
            var hud = ui.transform.Find("SafeArea/GameHUD");
            var controls = (RectTransform)hud.Find("DirectionButtons");
            var up = (RectTransform)controls.Find("Up");
            var down = (RectTransform)controls.Find("Down");
            var left = (RectTransform)controls.Find("Left");
            var right = (RectTransform)controls.Find("Right");
            Assert.That(up.position.y, Is.GreaterThan(left.position.y));
            Assert.That(down.position.y, Is.LessThan(left.position.y));
            Assert.That(left.position.x, Is.LessThan(up.position.x));
            Assert.That(right.position.x, Is.GreaterThan(up.position.x));
            Assert.That(left.position.y, Is.EqualTo(right.position.y).Within(.1));
            var corners = new Vector3[4];
            ui.BoardRect.GetWorldCorners(corners);
            var controlCorners = new Vector3[4];
            controls.GetWorldCorners(controlCorners);
            Assert.That(controls.rect.width, Is.EqualTo(controls.rect.height).Within(.1f));
            Assert.That(controlCorners[2].y < corners[0].y || controlCorners[0].x > corners[2].x, Is.True,
                "The gamepad must sit below or beside the board without covering a cell.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator StatisticsStayAboveTheWordInBothControlModes()
        {
            var ui = Object.FindAnyObjectByType<GameUI>();
            var hud = ui.transform.Find("SafeArea/GameHUD");
            foreach (var mode in new[] { GameMode.Classic, GameMode.Levels })
            {
                game.StartGame(mode);
                foreach (int controlType in new[] { 1, 0 })
                {
                    game.Settings.controlType = controlType;
                    game.UpdateSettings();
                    Canvas.ForceUpdateCanvases();
                    var bar = (RectTransform)hud.Find("StatsBar");
                    var word = (RectTransform)hud.Find("WordCard");
                    var target = (RectTransform)hud.Find("TargetWord");
                    var progress = (RectTransform)hud.Find("WordProgress");
                    var score = (RectTransform)hud.Find("Score");
                    var lastAboveBoard = (RectTransform)hud.Find(game.IsCampaign ? "QuoteProgress" : "WordProgress");
                    Assert.That(bar.anchorMin.y, Is.GreaterThan(word.anchorMax.y));
                    Assert.That(target.anchorMax.y, Is.LessThanOrEqualTo(word.anchorMax.y));
                    Assert.That(progress.anchorMin.y, Is.GreaterThanOrEqualTo(word.anchorMin.y));
                    Assert.That(progress.anchorMax.y, Is.LessThanOrEqualTo(target.anchorMin.y));
                    Assert.That(bar.anchorMax.y, Is.LessThan(score.anchorMin.y));
                    Assert.That(lastAboveBoard.anchorMin.y, Is.GreaterThan(ui.BoardRect.anchorMax.y));
                    float previousRight = bar.anchorMin.x;
                    foreach (var name in new[] { "LengthHeading", "Length", "ObstacleHeading", "Obstacles", "ComboHeading", "Combo" })
                    {
                        var stat = (RectTransform)hud.Find(name);
                        Assert.That(stat.anchorMin.y, Is.EqualTo(bar.anchorMin.y), name);
                        Assert.That(stat.anchorMax.y, Is.EqualTo(bar.anchorMax.y), name);
                        Assert.That(stat.anchorMin.x, Is.GreaterThanOrEqualTo(previousRight), name);
                        Assert.That(stat.anchorMax.x, Is.LessThanOrEqualTo(bar.anchorMax.x), name);
                        previousRight = stat.anchorMax.x;
                    }
                    game.SetDirection(Vector2Int.right);
                }
                game.ShowMenu();
            }
            yield return null;
        }

        private void Collect(char letter)
        {
            // Isolate the quotation/progression contract from the generated navigation route.
            ((System.Collections.Generic.HashSet<Vector2Int>)game.ObstacleCells).Clear();
            game.Letters.Reset();
            Assert.That(game.Letters.AddAt(game.Snake.NextCell(true), letter), Is.True);
            game.Step();
        }
    }
}
