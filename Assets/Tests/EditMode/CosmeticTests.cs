using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class CosmeticTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        bool hadSave, hadBackup;
        string originalSave, originalBackup;

        [SetUp]
        public void PreservePreferences()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            originalSave = PlayerPrefs.GetString(SaveKey); originalBackup = PlayerPrefs.GetString(BackupKey);
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(BackupKey);
        }

        [TearDown]
        public void RestorePreferences()
        {
            if (hadSave) PlayerPrefs.SetString(SaveKey, originalSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, originalBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void CatalogUsesStableUniqueIdsAndOnlyOnePaidSkin()
        {
            Assert.That(CosmeticCatalog.All.Count, Is.EqualTo(8));
            var ids = new HashSet<string>(); int premium = 0;
            foreach (var definition in CosmeticCatalog.All)
            {
                Assert.That(ids.Add(definition.Id), Is.True);
                Assert.That(definition.Title, Is.Not.Empty);
                Assert.That(definition.SnakeColor.a, Is.EqualTo(1));
                Assert.That(definition.BoardDark, Is.Not.EqualTo(definition.BoardLight));
                if (definition.IsPremium) premium++;
            }
            Assert.That(premium, Is.EqualTo(1));
            Assert.That(CosmeticCatalog.Get("neon").ProductId, Is.EqualTo("com.alexgreed.snakewords.skin_neon"));
            Assert.That(CosmeticCatalog.Get("missing"), Is.Null);
        }

        [Test]
        public void NewPlayerGetsClassicAndLockedSkinsCannotBeSelected()
        {
            var save = new SaveManager(); var progression = new ProgressionService(save);
            using (var cosmetics = new CosmeticService(save, progression))
            {
                Assert.That(cosmetics.Current.Id, Is.EqualTo("classic"));
                Assert.That(cosmetics.IsUnlocked("classic"), Is.True);
                Assert.That(cosmetics.IsUnlocked("mint"), Is.False);
                Assert.That(cosmetics.IsUnlocked("neon"), Is.False);
                Assert.That(cosmetics.Select("mint"), Is.False);
                Assert.That(cosmetics.Select("missing"), Is.False);
                Assert.That(cosmetics.Current.Id, Is.EqualTo("classic"));
            }
        }

        [Test]
        public void BestStarsUnlockMintWithoutSpendingCampaignStars()
        {
            var save = new SaveManager(); var progression = new ProgressionService(save);
            using (var cosmetics = new CosmeticService(save, progression))
            {
                CompleteStars(progression, 9);
                Assert.That(cosmetics.IsUnlocked("mint"), Is.False);
                progression.CompleteLevel(4, 1, "four");
                Assert.That(progression.TotalStars, Is.EqualTo(10));
                Assert.That(cosmetics.IsUnlocked("mint"), Is.True);
                Assert.That(cosmetics.Select("mint"), Is.True);
                Assert.That(cosmetics.Current.Id, Is.EqualTo("mint"));
                Assert.That(progression.TotalStars, Is.EqualTo(10));
                Assert.That(cosmetics.IsUnlocked("sunset"), Is.False);
            }
        }

        [Test]
        public void SunsetRequiresThirtyStarsAndReplaysCannotFarmUnlockStars()
        {
            var save = new SaveManager(); var progression = new ProgressionService(save);
            using (var cosmetics = new CosmeticService(save, progression))
            {
                for (int i = 1; i <= 9; i++) progression.CompleteLevel(i, 3, "level-" + i);
                progression.CompleteLevel(10, 2, "ten");
                progression.CompleteLevel(1, 3, "replay");
                Assert.That(progression.TotalStars, Is.EqualTo(29));
                Assert.That(cosmetics.Select("sunset"), Is.False);
                progression.CompleteLevel(10, 3, "ten-improved");
                Assert.That(cosmetics.IsUnlocked("sunset"), Is.True);
                Assert.That(cosmetics.Select("sunset"), Is.True);
            }
        }

        [Test]
        public void SelectedEarnedSkinSurvivesReload()
        {
            var save = new SaveManager(); var progression = new ProgressionService(save);
            CompleteStars(progression, 12);
            using (var cosmetics = new CosmeticService(save, progression)) Assert.That(cosmetics.Select("mint"), Is.True);
            var reloaded = new SaveManager();
            using (var restored = new CosmeticService(reloaded, new ProgressionService(reloaded)))
                Assert.That(restored.Current.Id, Is.EqualTo("mint"));
        }

        [Test]
        public void PaidOwnershipRestoresPremiumSkinWhileUnknownProductDoesNot()
        {
            PlayerPrefs.SetString(SaveKey, "{\"commerce\":{\"selectedCosmeticId\":\"neon\",\"ownedProductIds\":[\"com.alexgreed.snakewords.skin_neon\"]}}");
            var save = new SaveManager();
            using (var cosmetics = new CosmeticService(save, new ProgressionService(save)))
            {
                Assert.That(cosmetics.IsUnlocked("neon"), Is.True);
                Assert.That(cosmetics.Current.Id, Is.EqualTo("neon"));
            }
            PlayerPrefs.SetString(SaveKey, "{\"commerce\":{\"selectedCosmeticId\":\"neon\",\"ownedProductIds\":[\"unknown\"]}}");
            save = new SaveManager();
            using (var cosmetics = new CosmeticService(save, new ProgressionService(save)))
            {
                Assert.That(cosmetics.IsUnlocked("neon"), Is.False);
                Assert.That(cosmetics.Current.Id, Is.EqualTo("classic"));
            }
        }

        [TestCase("missing")]
        [TestCase("mint")]
        public void InvalidOrLockedSelectionFallsBackToClassicAndPersistsRepair(string selected)
        {
            PlayerPrefs.SetString(SaveKey, "{\"commerce\":{\"selectedCosmeticId\":\"" + selected + "\"}}");
            var save = new SaveManager();
            using (var cosmetics = new CosmeticService(save, new ProgressionService(save)))
                Assert.That(cosmetics.Current.Id, Is.EqualTo("classic"));
            StringAssert.Contains("\"selectedCosmeticId\":\"classic\"", PlayerPrefs.GetString(SaveKey));
        }

        [Test]
        public void SelectionNotifiesExactlyOnceAndDisposedServiceRejectsMutations()
        {
            var save = new SaveManager(); var progression = new ProgressionService(save);
            CompleteStars(progression, 12);
            var cosmetics = new CosmeticService(save, progression); int changes = 0;
            cosmetics.Changed += () => changes++;
            Assert.That(cosmetics.Select("mint"), Is.True);
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(cosmetics.Select("mint"), Is.True);
            Assert.That(changes, Is.EqualTo(1));
            cosmetics.Dispose();
            Assert.That(cosmetics.Select("classic"), Is.False);
            Assert.That(changes, Is.EqualTo(1));
        }

        static void CompleteStars(ProgressionService progression, int total)
        {
            for (int level = 1; total > 0; level++)
            {
                int stars = Math.Min(3, total);
                Assert.That(progression.CompleteLevel(level, stars, "fixture-" + level), Is.True);
                total -= stars;
            }
        }
    }
}
