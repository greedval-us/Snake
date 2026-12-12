using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class ExpandedCampaignProgressionTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = SaveKey + ".backup";
        string saved, backup;
        bool hadSave, hadBackup;

        [SetUp]
        public void Preserve()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); saved = PlayerPrefs.GetString(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey); backup = PlayerPrefs.GetString(BackupKey);
        }

        [TearDown]
        public void Restore()
        {
            if (hadSave) PlayerPrefs.SetString(SaveKey, saved); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, backup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void ExistingThirtyLevelSaveKeepsNinetyStarsAndUnlocksNewChapter()
        {
            var fixture = new SaveData();
            for (int id = 1; id <= 30; id++)
                fixture.progression.levels.Add(new LevelProgressData { level = id, bestStars = 3 });
            string json = JsonUtility.ToJson(fixture);
            PlayerPrefs.SetString(SaveKey, json); PlayerPrefs.SetString(BackupKey, json);
            var progression = new ProgressionService(new SaveManager());
            Assert.That(progression.TotalStars, Is.EqualTo(90));
            Assert.That(progression.CompletedLevels, Is.EqualTo(30));
            Assert.That(progression.UnlockedLevel, Is.EqualTo(31));
            Assert.That(progression.CompleteLevel(31, 2, "new-chapter"), Is.True);
            var reloaded = new ProgressionService(new SaveManager());
            Assert.That(reloaded.TotalStars, Is.EqualTo(92));
            Assert.That(reloaded.GetBestStars(30), Is.EqualTo(3));
            Assert.That(reloaded.UnlockedLevel, Is.EqualTo(32));
        }

        [Test]
        public void EveryExpandedLevelCanBeSavedAndLastLevelDoesNotUnlockBeyondCatalog()
        {
            string json = JsonUtility.ToJson(new SaveData());
            PlayerPrefs.SetString(SaveKey, json); PlayerPrefs.SetString(BackupKey, json);
            var progression = new ProgressionService(new SaveManager());
            for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
                Assert.That(progression.CompleteLevel(id, 3, "expanded-" + id), Is.True, "Level " + id);
            Assert.That(progression.TotalStars, Is.EqualTo(180));
            Assert.That(progression.CompletedLevels, Is.EqualTo(60));
            Assert.That(progression.UnlockedLevel, Is.EqualTo(60));
            Assert.That(progression.CompleteLevel(61, 3, "invalid"), Is.False);
            Assert.That(new ProgressionService(new SaveManager()).TotalStars, Is.EqualTo(180));
        }

        [Test]
        public void EnglishSpawnerNeverIntroducesCyrillicDecoys()
        {
            var grid = new GridManager(12, 16);
            var snake = new SnakeController(grid, 4);
            var spawner = new LetterSpawner(grid, new System.Random(174), language: GameLanguage.English);
            for (int i = 0; i < 50; i++)
            {
                spawner.Reset();
                spawner.EnsureLetters('A', 20, snake.Cells);
                bool required = false;
                foreach (var entry in spawner.Letters)
                {
                    Assert.That(entry.Value >= 'A' && entry.Value <= 'Z', Is.True, entry.Value.ToString());
                    required |= entry.Value == 'A';
                }
                Assert.That(required, Is.True);
            }
            Assert.Throws<System.ArgumentException>(() => spawner.AddAt(new Vector2Int(0, 0), 'Я'));
        }
    }
}
