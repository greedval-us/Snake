using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class ServicesTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        bool hadSave;
        bool hadBackup;
        string originalSave;
        string originalBackup;

        [SetUp]
        public void PreservePreferences()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            originalSave = PlayerPrefs.GetString(SaveKey);
            originalBackup = PlayerPrefs.GetString(BackupKey);
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(BackupKey);
        }

        [TearDown]
        public void RestorePreferences()
        {
            if (hadSave) PlayerPrefs.SetString(SaveKey, originalSave);
            else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, originalBackup);
            else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void NewSaveEnablesFeedbackAndKeepsStatisticsEmpty()
        {
            SaveData data = new SaveManager().Data;
            Assert.That(data.soundEnabled, Is.True);
            Assert.That(data.musicEnabled, Is.True);
            Assert.That(data.vibrationEnabled, Is.True);
            Assert.That(data.controlType, Is.EqualTo(1));
            Assert.That(data.wrapWalls, Is.True);
            Assert.That(data.tutorialCompleted, Is.False);
            Assert.That(data.highScore, Is.Zero);
            Assert.That(data.gamesPlayed, Is.Zero);
            Assert.That(data.modeRecords, Is.Empty);
        }

        [Test]
        public void PreferencesAndRecordsSurviveReload()
        {
            var save = new SaveManager();
            save.Data.soundEnabled = false;
            save.Data.musicEnabled = false;
            save.Data.vibrationEnabled = false;
            save.Data.controlType = 1;
            save.Data.tutorialCompleted = true;
            save.Data.hardDifficulty = true;
            save.Data.wrapWalls = false;
            save.BeginGame();
            save.RecordGame(300, 8, 2, GameMode.Classic);
            save.RecordGame(100, 7, 1, GameMode.Classic);

            var reloaded = new SaveManager();
            Assert.That(reloaded.Data.soundEnabled, Is.False);
            Assert.That(reloaded.Data.musicEnabled, Is.False);
            Assert.That(reloaded.Data.vibrationEnabled, Is.False);
            Assert.That(reloaded.Data.controlType, Is.EqualTo(1));
            Assert.That(reloaded.Data.tutorialCompleted, Is.True);
            Assert.That(reloaded.Data.hardDifficulty, Is.True);
            Assert.That(reloaded.Data.wrapWalls, Is.False);
            Assert.That(reloaded.Data.highScore, Is.EqualTo(300));
            Assert.That(reloaded.Data.maxSnakeLength, Is.EqualTo(8));
            Assert.That(reloaded.Data.wordsCompleted, Is.EqualTo(3));
            Assert.That(reloaded.Data.gamesPlayed, Is.EqualTo(1));
            Assert.That(reloaded.BestForMode(GameMode.Classic), Is.EqualTo(300));
        }

        [Test]
        public void CorruptPrimarySaveRecoversFromBackup()
        {
            var save = new SaveManager();
            save.RecordGame(720, 13, 4, GameMode.Timed);
            PlayerPrefs.SetString(SaveKey, "invalid save data");
            var restored = new SaveManager();
            Assert.That(restored.Data.highScore, Is.EqualTo(720));
            Assert.That(restored.Data.wordsCompleted, Is.EqualTo(4));
            Assert.That(restored.BestForMode(GameMode.Timed), Is.EqualTo(720));
        }

        [Test]
        public void OlderSaveKeepsDefaultsForNewSettings()
        {
            PlayerPrefs.SetString(SaveKey, "{\"highScore\":70,\"controlType\":99}");
            SaveData data = new SaveManager().Data;
            Assert.That(data.highScore, Is.EqualTo(70));
            Assert.That(data.soundEnabled && data.musicEnabled && data.vibrationEnabled, Is.True);
            Assert.That(data.controlType, Is.EqualTo(1));
            Assert.That(data.wrapWalls, Is.True);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LegacySaveUsesArrowsOnceAndPreservesProgress(int schemaVersion)
        {
            var legacy = new SaveData
            {
                schemaVersion = schemaVersion,
                controlType = 0,
                highScore = 840,
                gamesPlayed = 12,
                tutorialCompleted = true,
                soundEnabled = false
            };
            legacy.progression.initialized = true;
            legacy.progression.energy = 7;
            legacy.progression.seasonXp = 120;
            legacy.progression.levels.Add(new LevelProgressData { level = 4, bestStars = 3 });
            legacy.commerce.removeAds = true;
            legacy.commerce.ownedProductIds.Add("remove_ads");
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(legacy));

            var migrated = new SaveManager();

            Assert.That(migrated.Data.controlType, Is.EqualTo(1));
            Assert.That(migrated.Data.schemaVersion, Is.EqualTo(4));
            Assert.That(migrated.Data.highScore, Is.EqualTo(840));
            Assert.That(migrated.Data.gamesPlayed, Is.EqualTo(12));
            Assert.That(migrated.Data.tutorialCompleted, Is.True);
            Assert.That(migrated.Data.soundEnabled, Is.False);
            Assert.That(migrated.Data.progression.initialized, Is.True);
            Assert.That(migrated.Data.progression.energy, Is.EqualTo(7));
            Assert.That(migrated.Data.progression.seasonXp, Is.EqualTo(120));
            Assert.That(migrated.Data.progression.levels[0].level, Is.EqualTo(4));
            Assert.That(migrated.Data.progression.levels[0].bestStars, Is.EqualTo(3));
            Assert.That(migrated.Data.commerce.removeAds, Is.True);
            Assert.That(migrated.Data.commerce.ownedProductIds, Is.EqualTo(new[] { "remove_ads" }));
            Assert.That(JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)).schemaVersion, Is.EqualTo(4));

            migrated.Data.controlType = 0;
            migrated.Save();
            Assert.That(new SaveManager().Data.controlType, Is.Zero, "A later explicit swipe choice must survive reload.");
        }

        [Test]
        public void UnversionedSwipeSaveMigratesToArrows()
        {
            PlayerPrefs.SetString(SaveKey, "{\"highScore\":70,\"controlType\":0}");

            var migrated = new SaveManager();

            Assert.That(migrated.Data.controlType, Is.EqualTo(1));
            Assert.That(migrated.Data.highScore, Is.EqualTo(70));
            Assert.That(JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey)).schemaVersion, Is.EqualTo(4));
        }

        [TestCase(4)]
        [TestCase(5)]
        public void CurrentOrFutureSaveKeepsExplicitSwipeChoice(int schemaVersion)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new SaveData
            {
                schemaVersion = schemaVersion,
                controlType = 0
            }));

            var save = new SaveManager();
            save.Save();
            var reloaded = new SaveManager();

            Assert.That(reloaded.Data.controlType, Is.Zero);
            Assert.That(reloaded.Data.schemaVersion, Is.EqualTo(schemaVersion));
        }

        [Test]
        public void LegacyBackupMigratesWhenPrimaryIsCorrupt()
        {
            PlayerPrefs.SetString(SaveKey, "invalid save data");
            PlayerPrefs.SetString(BackupKey, "{\"schemaVersion\":3,\"controlType\":0,\"highScore\":720}");

            var restored = new SaveManager();

            Assert.That(restored.Data.controlType, Is.EqualTo(1));
            Assert.That(restored.Data.highScore, Is.EqualTo(720));
            Assert.That(PlayerPrefs.GetString(SaveKey), Is.EqualTo(PlayerPrefs.GetString(BackupKey)));
            Assert.That(JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(BackupKey)).schemaVersion, Is.EqualTo(4));
        }

        [Test]
        public void FirstWordIsSavedImmediatelyAndCountedOnceOnRetryAndSessionEnd()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save);
            int counted = 0;
            progression.RecordSessionWord(1, ref counted);
            Assert.That(new SaveManager().HasCompletedFirstWord, Is.True);
            Assert.That(new SaveManager().Data.wordsCompleted, Is.EqualTo(1));
            int xp = progression.SeasonXp;
            progression.RecordSessionWord(1, ref counted);
            Assert.That(progression.SeasonXp, Is.EqualTo(xp));

            save.RecordGame(150, 8, 1, GameMode.Classic, counted);
            progression.RecordSessionWord(2, ref counted);
            save.RecordGame(230, 12, 2, GameMode.Classic, counted);
            Assert.That(new SaveManager().Data.wordsCompleted, Is.EqualTo(2));
        }

        [Test]
        public void LocalAchievementsAndClassicBestAreRecoveredFromExistingProgress()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save);
            Assert.That(save.HasCompletedFirstWord, Is.False);
            Assert.That(progression.CompletedLevels, Is.Zero);
            Assert.That(progression.HasEarnedThreeStars, Is.False);
            save.RecordGame(170, 9, 1, GameMode.Classic);
            save.RecordGame(950, 18, 4, GameMode.Timed);
            progression.CompleteLevel(1, 2, "attempt-one");

            var reloaded = new SaveManager();
            var restored = new ProgressionService(reloaded);
            Assert.That(reloaded.HasCompletedFirstWord, Is.True);
            Assert.That(reloaded.BestForMode(GameMode.Classic), Is.EqualTo(170));
            Assert.That(restored.CompletedLevels, Is.EqualTo(1));
            Assert.That(restored.HasEarnedThreeStars, Is.False);

            restored.CompleteLevel(1, 3, "attempt-two");
            Assert.That(new ProgressionService(new SaveManager()).HasEarnedThreeStars, Is.True);
        }

        [Test]
        public void LegacyGlobalScoreDoesNotBecomeAClassicRecordOrAWordAchievement()
        {
            PlayerPrefs.SetString(SaveKey, "{\"highScore\":920}");
            var save = new SaveManager();
            Assert.That(save.BestForMode(GameMode.Classic), Is.Zero);
            Assert.That(save.HasCompletedFirstWord, Is.False);
        }
    }
}
