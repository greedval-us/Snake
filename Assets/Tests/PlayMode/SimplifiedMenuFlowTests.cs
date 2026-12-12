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
    public sealed class SimplifiedMenuFlowTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string previousSave, previousBackup;
        private bool hadSave, hadBackup;
        private GameManager game;
        private GameUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); previousSave = PlayerPrefs.GetString(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey); previousBackup = PlayerPrefs.GetString(BackupKey);
            string clean = JsonUtility.ToJson(new SaveData
            {
                tutorialCompleted = true, soundEnabled = false, musicEnabled = false,
                vibrationEnabled = false, wrapWalls = false
            });
            PlayerPrefs.SetString(SaveKey, clean); PlayerPrefs.SetString(BackupKey, clean);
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("Simplified menu cleanup"));
            yield return SceneManager.UnloadSceneAsync(active);
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator MainMenuIconsStaySquareInsideTheirButtons()
        {
            Canvas.ForceUpdateCanvases();
            foreach (string name in new[] { "Settings", "Records", "Tutorial", "Shop" })
            {
                var button = (RectTransform)Find("MainMenu/" + name);
                var icon = (RectTransform)button.Find("Icon");
                Assert.That(icon.rect.width, Is.GreaterThan(0), name);
                Assert.That(icon.rect.width, Is.EqualTo(icon.rect.height).Within(.1f), name);
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(button, icon);
                Assert.That(button.rect.Contains(bounds.min), Is.True, name);
                Assert.That(button.rect.Contains(bounds.max), Is.True, name);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator PrimaryPlayStartsClassicWhenCampaignEnergyIsEmpty()
        {
            while (game.Progression.Energy > 0) Assert.That(game.Progression.TrySpendEnergy(), Is.True);
            game.UpdateSettings();
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Mode, Is.EqualTo(GameMode.Classic));
            Assert.That(game.Progression.Energy, Is.Zero);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator QuoteCampaignStartsOnlyFromItsCampaignChoice()
        {
            Click("MainMenu/Campaign");
            Assert.That(Find("Campaign").gameObject.activeInHierarchy, Is.True);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Click("Campaign/Start");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Mode, Is.EqualTo(GameMode.Levels));
            Assert.That(game.Progression.Energy, Is.EqualTo(9));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HeaderMenuCanBeTappedBeforeTheFirstDirectionAndDuringAnActiveRun()
        {
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            // The raycaster only hits graphics the Canvas has rendered.
            yield return null;
            TapHeaderMenu();
            game.AdvanceClock(4f);
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(Find("ReturnToMenu").gameObject.activeInHierarchy, Is.False);

            Click("MainMenu/Campaign");
            Click("Campaign/Start");
            game.SetDirection(Vector2Int.right);
            Assert.That(game.State, Is.EqualTo(GameState.Playing));
            int spentEnergy = game.Progression.Energy;
            Click("GameHUD/PauseButton");
            Assert.That(Find("ReturnToMenu").gameObject.activeInHierarchy, Is.False);
            Click("Pause/Settings");
            ui.GoBack();
            Assert.That(game.State, Is.EqualTo(GameState.Paused));
            Assert.That(Find("Pause").gameObject.activeInHierarchy, Is.True);
            ui.GoBack();
            game.AdvanceClock(1f);
            yield return null;
            TapHeaderMenu();
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(game.Progression.Energy, Is.EqualTo(spentEnergy));
            Assert.That(game.Settings.gamesPlayed, Is.EqualTo(2));
            Click("MainMenu/Play");
            Assert.That(game.Mode, Is.EqualTo(GameMode.Classic));
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        private void TapHeaderMenu()
        {
            Canvas.ForceUpdateCanvases();
            var button = Find("ReturnToMenu").GetComponent<Button>();
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits[0].gameObject.GetComponentInParent<Button>(), Is.SameAs(button));
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator LossOffersAnInteractableMainMenuAndCanStartClassicAgain()
        {
            Click("MainMenu/Play");
            Assert.That(game.Mode, Is.EqualTo(GameMode.Classic));
            game.SetDirection(Vector2Int.right);
            for (int step = 0; step < game.Grid.Capacity && game.State == GameState.Playing; step++)
            {
                game.Letters.Reset();
                game.Step();
            }
            Assert.That(game.State, Is.EqualTo(GameState.GameOver));
            Click("GameOver/MainMenu");
            Assert.That(game.State, Is.EqualTo(GameState.MainMenu));
            Assert.That(Find("MainMenu").gameObject.activeInHierarchy, Is.True);
            Click("MainMenu/Play");
            Assert.That(game.State, Is.EqualTo(GameState.Ready));
            Assert.That(game.Mode, Is.EqualTo(GameMode.Classic));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        private Transform Find(string path)
        {
            var found = ui.transform.Find("SafeArea/" + path);
            Assert.That(found, Is.Not.Null, path);
            return found;
        }

        private void Click(string path)
        {
            var button = Find(path).GetComponent<Button>();
            Assert.That(button, Is.Not.Null, path);
            Assert.That(button.gameObject.activeInHierarchy, Is.True, path);
            Assert.That(button.interactable, Is.True, path);
            button.onClick.Invoke();
        }
    }
}
