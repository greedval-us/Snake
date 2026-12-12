using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class DeferredProgressSaveTests
    {
        private const string SaveKey = "SnakeWords.Save.v1";
        private const string BackupKey = "SnakeWords.Save.v1.backup";
        private bool hadSave, hadBackup;
        private string originalSave, originalBackup;

        private sealed class FixedClock : IClock
        {
            public long UtcNowSeconds => 1795780800;
        }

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
        public void LetterPickupsKeepProgressInMemoryWithoutRewritingPreferences()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save, new FixedClock());
            string persisted = PlayerPrefs.GetString(SaveKey);
            int notifications = 0;
            progression.Changed += () => notifications++;

            for (int i = 0; i < 20; i++) progression.RecordCorrectLetter();

            Assert.That(progression.GetDailyTask(1).Progress, Is.EqualTo(15));
            Assert.That(notifications, Is.EqualTo(15));
            Assert.That(PlayerPrefs.GetString(SaveKey), Is.EqualTo(persisted),
                "Ordinary letter collection must not serialize or flush preferences in the movement frame.");
            Assert.That(PlayerPrefs.GetString(BackupKey), Is.EqualTo(persisted));
        }

        [Test]
        public void PendingLettersSurviveFlushAndReload()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save, new FixedClock());
            for (int i = 0; i < 7; i++) progression.RecordCorrectLetter();

            Assert.That(save.HasPendingChanges, Is.True);
            save.FlushPending();

            Assert.That(save.HasPendingChanges, Is.False);
            var restored = new ProgressionService(new SaveManager(), new FixedClock());
            Assert.That(restored.GetDailyTask(1).Progress, Is.EqualTo(7));
            Assert.That(PlayerPrefs.GetString(BackupKey), Is.EqualTo(PlayerPrefs.GetString(SaveKey)));
        }

        [Test]
        public void WordCompletionImmediatelyPersistsPendingLettersAndWordAchievement()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save, new FixedClock());
            progression.RecordCorrectLetter();
            int recorded = 0;

            progression.RecordSessionWord(1, ref recorded);

            var restored = new SaveManager();
            Assert.That(restored.Data.progression.dailyCorrectLetters, Is.EqualTo(1));
            Assert.That(restored.Data.wordsCompleted, Is.EqualTo(1));
            Assert.That(restored.Data.progression.seasonXp, Is.EqualTo(5));
            Assert.That(save.HasPendingChanges, Is.False);
        }

        [Test]
        public void EnergyTransactionImmediatelyPersistsPendingLetters()
        {
            var save = new SaveManager();
            var progression = new ProgressionService(save, new FixedClock());
            for (int i = 0; i < 3; i++) progression.RecordCorrectLetter();

            Assert.That(progression.TrySpendEnergy(), Is.True);

            var restored = new ProgressionService(new SaveManager(), new FixedClock());
            Assert.That(restored.Energy, Is.EqualTo(9));
            Assert.That(restored.GetDailyTask(1).Progress, Is.EqualTo(3));
            Assert.That(save.HasPendingChanges, Is.False);
        }

        [Test]
        public void CleanFlushDoesNotOverwriteNewerSavedSettings()
        {
            var clean = new SaveManager();
            new ProgressionService(clean, new FixedClock());
            var updated = new SaveManager();
            updated.Data.musicEnabled = false;
            updated.Save();

            clean.FlushPending();

            Assert.That(new SaveManager().Data.musicEnabled, Is.False);
        }
    }
}
