using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SnakeWords.Tests
{
    public sealed class LocalizationUITests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private string save, backup, language;
        private bool hadSave, hadBackup, hadLanguage;
        private GameManager game;
        private GameUI ui;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); save = PlayerPrefs.GetString(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey); backup = PlayerPrefs.GetString(BackupKey);
            hadLanguage = PlayerPrefs.HasKey(L10n.PreferenceKey); language = PlayerPrefs.GetString(L10n.PreferenceKey);
            string clean = JsonUtility.ToJson(new SaveData { tutorialCompleted = true, musicEnabled = false, soundEnabled = false, vibrationEnabled = false });
            PlayerPrefs.SetString(SaveKey, clean); PlayerPrefs.SetString(BackupKey, clean);
            PlayerPrefs.SetString(L10n.PreferenceKey, "ru");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            for (int frame = 0; frame < 300; frame++)
            {
                game = Object.FindAnyObjectByType<GameManager>();
                ui = Object.FindAnyObjectByType<GameUI>();
                if (game != null && ui != null && game.Progression != null) break;
                yield return null;
            }
            Assert.That(game?.Progression, Is.Not.Null, "Localized game bootstrap did not finish.");
            game.enabled = false;
            yield return L10n.Initialize();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            L10n.SetLanguage(GameLanguage.Russian);
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            var active = SceneManager.GetActiveScene();
            var cleanup = SceneManager.CreateScene("Localization UI cleanup");
            SceneManager.SetActiveScene(cleanup);
            yield return SceneManager.UnloadSceneAsync(active);
            Restore(SaveKey, hadSave, save); Restore(BackupKey, hadBackup, backup); Restore(L10n.PreferenceKey, hadLanguage, language);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator SettingsLanguageButtonsRefreshBakedCaptionsAndUnityLocale()
        {
            ui.OpenSettings();
            Find("Settings/EnglishLanguage").GetComponent<Button>().onClick.Invoke();
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            Assert.That(LocalizationSettings.SelectedLocale.Identifier.Code, Is.EqualTo("en"));
            Assert.That(PlayerPrefs.GetString(L10n.PreferenceKey), Is.EqualTo("en"));
            Assert.That(Find("Settings/Heading").GetComponent<TMP_Text>().text, Is.EqualTo("Settings"));
            Assert.That(Find("Settings/Sound/Label").GetComponent<TMP_Text>().text, Is.EqualTo("Sound"));
            var privacy = Find("Settings/PrivacyPolicy").GetComponent<Button>();
            Assert.That(privacy.IsActive() && privacy.IsInteractable(), Is.True);
            Assert.That(privacy.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Privacy policy"));
            var footer = (RectTransform)privacy.transform;
            var back = (RectTransform)Find("Settings/Back");
            Assert.That(footer.anchorMin.x, Is.GreaterThan(back.anchorMax.x));
            Assert.That(footer.anchorMin.y, Is.EqualTo(back.anchorMin.y));
            Assert.That(footer.anchorMax.y, Is.EqualTo(back.anchorMax.y));
            Find("Settings/Back").GetComponent<Button>().onClick.Invoke();
            Assert.That(Find("MainMenu/Title").GetComponent<TMP_Text>().text, Is.EqualTo("Word Snake"));
            Assert.That(Find("MainMenu/Play/Caption").GetComponent<TMP_Text>().text, Is.EqualTo("Play"));
            ui.OpenSettings();
            Find("Settings/RussianLanguage").GetComponent<Button>().onClick.Invoke();
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            Assert.That(Find("Settings/Heading").GetComponent<TMP_Text>().text, Is.EqualTo("Настройки"));
            Assert.That(privacy.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("Политика конфиденциальности"));
            Find("Settings/Back").GetComponent<Button>().onClick.Invoke();
            Assert.That(Find("MainMenu/Play/Caption").GetComponent<TMP_Text>().text, Is.EqualTo("Играть"));
        }

        [UnityTest]
        public IEnumerator RecordsShowLocalScoresAndAchievementsInBothLanguages()
        {
            game.Settings.highScore = 900;
            game.Settings.modeRecords.Add(new ModeRecord { mode = (int)GameMode.Classic, highScore = 240, words = 3 });
            var level = new LevelProgressData { level = 1, bestStars = 2 };
            game.Settings.progression.levels.Add(level);
            ui.OpenRecords();
            Assert.That(Find("Records/HighScore/Value").GetComponent<TMP_Text>().text, Is.EqualTo("900"));
            Assert.That(Find("Records/ClassicBest/Value").GetComponent<TMP_Text>().text, Is.EqualTo("240"));
            foreach (var language in new[] { GameLanguage.Russian, GameLanguage.English })
            {
                L10n.SetLanguage(language);
                yield return LocalizationSettings.InitializationOperation;
                yield return null;
                bool english = language == GameLanguage.English;
                Assert.That(Find("Records/ClassicBest/Title").GetComponent<TMP_Text>().text,
                    Is.EqualTo(english ? "Classic best" : "Рекорд классики"));
                Assert.That(Find("Records/Achievements/Heading").GetComponent<TMP_Text>().text,
                    Is.EqualTo(english ? "Achievements" : "Достижения"));
                foreach (string award in new[] { "FirstWord", "FirstQuote" })
                    Assert.That(Find("Records/Achievements/" + award + "/State").GetComponent<TMP_Text>().text,
                        Is.EqualTo(english ? "Completed" : "Выполнено"));
                Assert.That(Find("Records/Achievements/ThreeStars/State").GetComponent<TMP_Text>().text,
                    Is.EqualTo(english ? "In progress" : "В процессе"));
            }
            level.bestStars = 3;
            game.UpdateSettings();
            Assert.That(Find("Records/Achievements/ThreeStars/State").GetComponent<TMP_Text>().text, Is.EqualTo("Completed"));
            Find("Records/Back").GetComponent<Button>().onClick.Invoke();
            Assert.That(Find("MainMenu").gameObject.activeInHierarchy, Is.True);
        }

        [UnityTest]
        public IEnumerator EnglishCampaignAndShopUseExpandedTotalsAndTranslatedAuthors()
        {
            L10n.SetLanguage(GameLanguage.English);
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            ui.OpenCampaign();
            string summary = Find("Campaign/Summary").GetComponent<TMP_Text>().text;
            Assert.That(summary, Does.Contain("/ " + ProgressionService.LevelCount));
            Assert.That(summary, Does.Contain("/ " + ProgressionService.LevelCount * 3));
            string author = Find("Campaign/LevelList/Viewport/Content/Level_01/Title").GetComponent<TMP_Text>().text;
            Assert.That(Regex.IsMatch(author, "[А-Яа-яЁё]"), Is.False, author);
            ui.OpenShop();
            Assert.That(Find("Shop/Heading").GetComponent<TMP_Text>().text, Is.EqualTo("Shop and styles"));
            Assert.That(Find("Shop/Stars").GetComponent<TMP_Text>().text, Does.Contain("/ " + ProgressionService.LevelCount * 3));
        }

        [UnityTest]
        public IEnumerator SwitchingLanguageKeepsBestStarsAndSeparateSaveProgress()
        {
            string before = PlayerPrefs.GetString(SaveKey);
            int stars = game.Progression.TotalStars;
            L10n.SetLanguage(GameLanguage.English);
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            L10n.SetLanguage(GameLanguage.Russian);
            yield return LocalizationSettings.InitializationOperation;
            yield return null;
            Assert.That(game.Progression.TotalStars, Is.EqualTo(stars));
            Assert.That(PlayerPrefs.GetString(SaveKey), Is.EqualTo(before));
        }

        private Transform Find(string path)
        {
            var found = ui.transform.Find("SafeArea/" + path);
            Assert.That(found, Is.Not.Null, path);
            return found;
        }
        private static void Restore(string key, bool existed, string value)
        {
            if (existed) PlayerPrefs.SetString(key, value); else PlayerPrefs.DeleteKey(key);
        }
    }
}
