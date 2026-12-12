using System;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class ProgressionTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        bool hadSave, hadBackup;
        string originalSave, originalBackup;
        FakeClock clock;

        sealed class FakeClock : IClock
        {
            public long UtcNowSeconds { get; set; }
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
            clock = new FakeClock { UtcNowSeconds = new DateTimeOffset(2026, 10, 8, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds() };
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
        public void LegacySaveMigratesOnceWithoutRefillingOnReload()
        {
            PlayerPrefs.SetString(SaveKey, "{\"highScore\":420,\"soundEnabled\":false,\"tutorialCompleted\":true}");
            var save = new SaveManager();
            var service = new ProgressionService(save, clock);
            Assert.That(service.Energy, Is.EqualTo(10));
            Assert.That(service.TrySpendEnergy(), Is.True);
            var reloaded = new SaveManager();
            var restored = new ProgressionService(reloaded, clock);
            Assert.That(restored.Energy, Is.EqualTo(9));
            Assert.That(reloaded.Data.highScore, Is.EqualTo(420));
            Assert.That(reloaded.Data.soundEnabled, Is.False);
            Assert.That(reloaded.Data.tutorialCompleted, Is.True);
        }

        [Test]
        public void EnergyRecoversAtTwentyMinutesAndKeepsPartialIntervalAcrossReload()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            service.TrySpendEnergy();
            service.TrySpendEnergy();
            clock.UtcNowSeconds += 1199;
            service.Refresh();
            Assert.That(service.Energy, Is.EqualTo(8));
            Assert.That(service.SecondsToNextEnergy, Is.EqualTo(1));
            clock.UtcNowSeconds += 601;
            service.Refresh();
            var restored = new ProgressionService(new SaveManager(), clock);
            Assert.That(restored.Energy, Is.EqualTo(9));
            Assert.That(restored.SecondsToNextEnergy, Is.EqualTo(600));
            clock.UtcNowSeconds += 600;
            restored.Refresh();
            Assert.That(restored.Energy, Is.EqualTo(10));
        }

        [Test]
        public void LongAbsenceCapsEnergyAndDoesNotBankRecoveryAtFull()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            service.TrySpendEnergy();
            clock.UtcNowSeconds += 10 * 86400;
            service.Refresh();
            Assert.That(service.Energy, Is.EqualTo(10));
            clock.UtcNowSeconds += 10000;
            Assert.That(service.TrySpendEnergy(), Is.True);
            Assert.That(service.SecondsToNextEnergy, Is.EqualTo(1200));
        }

        [Test]
        public void ClockRollbackCannotGiveRecoveryOrResetDailyProgress()
        {
            var save = new SaveManager();
            var service = new ProgressionService(save, clock);
            service.TrySpendEnergy();
            service.RecordWord();
            clock.UtcNowSeconds += 600;
            service.Refresh();
            save.Save();
            clock.UtcNowSeconds -= 86400;
            service = new ProgressionService(new SaveManager(), clock);
            Assert.That(service.Energy, Is.EqualTo(9));
            Assert.That(service.SecondsToNextEnergy, Is.EqualTo(600));
            Assert.That(service.GetDailyTask(0).Progress, Is.EqualTo(1));
            clock.UtcNowSeconds += 86400 + 600;
            service.Refresh();
            Assert.That(service.Energy, Is.EqualTo(10));
        }

        [Test]
        public void EmptyEnergyRejectsAttemptAndZeroSurvivesReload()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            for (int i = 0; i < 10; i++) Assert.That(service.TrySpendEnergy(), Is.True);
            Assert.That(service.TrySpendEnergy(), Is.False);
            var restored = new ProgressionService(new SaveManager(), clock);
            Assert.That(restored.Energy, Is.Zero);
            Assert.That(restored.SecondsToNextEnergy, Is.EqualTo(1200));
        }

        [Test]
        public void MalformedProgressionRepairsCollectionsAndKeepsBestValidStars()
        {
            var save = new SaveManager();
            var original = new ProgressionService(save, clock);
            ProgressionData data = save.Data.progression;
            data.energy = -9;
            data.seasonXp = -20;
            data.lastObservedUtc = long.MaxValue;
            data.energyRegenAnchorUtc = long.MaxValue;
            data.levels.Add(null);
            data.levels.Add(new LevelProgressData { level = 1, bestStars = 1 });
            data.levels.Add(new LevelProgressData { level = 1, bestStars = 7 });
            data.levels.Add(new LevelProgressData { level = ProgressionService.LevelCount + 1, bestStars = 3 });
            data.claimedDailyTasks = null;
            data.claimedPassTiers = null;
            data.completedAttemptIds = null;
            data.rewardedAdRequestIds = null;
            save.Save();
            var repaired = new ProgressionService(new SaveManager(), clock);
            Assert.That(repaired.Energy, Is.Zero);
            Assert.That(repaired.SeasonXp, Is.Zero);
            Assert.That(repaired.SecondsToNextEnergy, Is.EqualTo(1200));
            Assert.That(repaired.CompletedLevels, Is.EqualTo(1));
            Assert.That(repaired.GetBestStars(1), Is.EqualTo(3));
            Assert.That(repaired.UnlockedLevel, Is.EqualTo(2));
            Assert.That(repaired.GetDailyTask(0).Claimed, Is.False);
        }

        [Test]
        public void CompletionIsIdempotentAndReplayImprovesStarsWithoutFirstWinXp()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            Assert.That(service.CompleteLevel(1, 2, "attempt-1"), Is.True);
            Assert.That(service.CompleteLevel(1, 3, "attempt-1"), Is.False);
            Assert.That(service.SeasonXp, Is.EqualTo(20));
            Assert.That(service.UnlockedLevel, Is.EqualTo(2));
            Assert.That(service.CompleteLevel(3, 3, "locked"), Is.False);
            Assert.That(service.CompleteLevel(1, 3, "replay-1"), Is.True);
            Assert.That(service.GetBestStars(1), Is.EqualTo(3));
            Assert.That(service.TotalStars, Is.EqualTo(3));
            Assert.That(service.CompletedLevels, Is.EqualTo(1));
            Assert.That(service.SeasonXp, Is.EqualTo(20));
            service = new ProgressionService(new SaveManager(), clock);
            Assert.That(service.CompleteLevel(1, 3, "replay-1"), Is.False);
        }

        [Test]
        public void DailyTasksRequireTheirOwnGoalsAndCanBeClaimedOnlyOnce()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            Assert.That(service.ClaimDailyTask(0), Is.False);
            for (int i = 0; i < 3; i++) service.RecordWord();
            for (int i = 0; i < 15; i++) service.RecordCorrectLetter();
            service.CompleteLevel(1, 1, "daily-level");
            Assert.That(service.ClaimDailyTask(0), Is.True);
            Assert.That(service.ClaimDailyTask(1), Is.True);
            Assert.That(service.ClaimDailyTask(2), Is.True);
            Assert.That(service.ClaimDailyTask(2), Is.False);
            Assert.That(service.SeasonXp, Is.EqualTo(125));
            clock.UtcNowSeconds += 86400;
            service.Refresh();
            Assert.That(service.GetDailyTask(0).Progress, Is.Zero);
            Assert.That(service.GetDailyTask(1).Claimed, Is.False);
            Assert.That(service.ClaimDailyTask(2), Is.False);
        }

        [Test]
        public void WordXpStopsAtDailyCapAndResumesAfterUtcMidnight()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            for (int i = 0; i < 25; i++) service.RecordWord();
            Assert.That(service.SeasonXp, Is.EqualTo(100));
            clock.UtcNowSeconds += 86400;
            service.RecordWord();
            Assert.That(service.SeasonXp, Is.EqualTo(105));
        }

        [Test]
        public void DailyTasksResetAtUtcMidnightRatherThanTwentyFourHoursAfterLaunch()
        {
            clock.UtcNowSeconds = new DateTimeOffset(2026, 10, 8, 23, 59, 59, TimeSpan.Zero).ToUnixTimeSeconds();
            var service = new ProgressionService(new SaveManager(), clock);
            for (int i = 0; i < 3; i++) service.RecordWord();
            Assert.That(service.ClaimDailyTask(0), Is.True);
            Assert.That(service.DailySecondsRemaining, Is.EqualTo(1));
            clock.UtcNowSeconds++;
            service.Refresh();
            Assert.That(service.GetDailyTask(0).Progress, Is.Zero);
            Assert.That(service.GetDailyTask(0).Claimed, Is.False);
            Assert.That(service.SeasonXp, Is.EqualTo(45));
            Assert.That(service.DailySecondsRemaining, Is.EqualTo(86400));
        }

        [Test]
        public void AdRewardsDeduplicatePersistentlyAndRespectDailyLimit()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            for (int i = 0; i < 10; i++) service.TrySpendEnergy();
            Assert.That(service.TryGrantAdReward("ad-1"), Is.True);
            Assert.That(service.Energy, Is.EqualTo(5));
            Assert.That(service.TryGrantAdReward("ad-1"), Is.False);
            Assert.That(service.TryGrantAdReward("ad-2"), Is.True);
            Assert.That(service.Energy, Is.EqualTo(10));
            Assert.That(service.TryGrantAdReward("full"), Is.False);
            service.TrySpendEnergy();
            Assert.That(service.TryGrantAdReward("ad-3"), Is.True);
            service.TrySpendEnergy();
            Assert.That(service.TryGrantAdReward("ad-4"), Is.False);
            Assert.That(service.RewardedAdsRemaining, Is.Zero);
            clock.UtcNowSeconds += 86400;
            service = new ProgressionService(new SaveManager(), clock);
            service.TrySpendEnergy();
            Assert.That(service.TryGrantAdReward("ad-1"), Is.False);
            Assert.That(service.TryGrantAdReward("ad-4"), Is.True);
            Assert.That(service.RewardedAdsRemaining, Is.EqualTo(2));
        }

        [Test]
        public void EnergyPassRewardWaitsForSpaceAndDoesNotConsumeClaimAtFull()
        {
            var save = new SaveManager();
            var service = new ProgressionService(save, clock);
            save.Data.progression.seasonXp = 200;
            Assert.That(service.IsPassUnlocked(1), Is.True);
            Assert.That(service.ClaimPassReward(1), Is.False);
            Assert.That(service.IsPassClaimed(1), Is.False);
            service.TrySpendEnergy();
            Assert.That(service.ClaimPassReward(1), Is.False);
            service.TrySpendEnergy();
            Assert.That(service.ClaimPassReward(1), Is.True);
            Assert.That(service.Energy, Is.EqualTo(10));
            Assert.That(service.ClaimPassReward(1), Is.False);
        }

        [Test]
        public void NewSeasonResetsPassButRetainsCampaignAndPermanentTitle()
        {
            var save = new SaveManager();
            var service = new ProgressionService(save, clock);
            service.CompleteLevel(1, 3, "season-level");
            save.Data.progression.seasonXp = 4000;
            Assert.That(service.ClaimPassReward(20), Is.True);
            Assert.That(service.ClaimPassReward(5), Is.True);
            Assert.That(service.BadgeTitle, Is.EqualTo("Мастер слов"));
            clock.UtcNowSeconds += 30 * 86400;
            service.Refresh();
            Assert.That(service.SeasonXp, Is.Zero);
            Assert.That(service.IsPassClaimed(20), Is.False);
            Assert.That(service.BadgeTitle, Is.EqualTo("Мастер слов"));
            Assert.That(service.GetBestStars(1), Is.EqualTo(3));
            Assert.That(service.SeasonSecondsRemaining, Is.EqualTo(30 * 86400));
        }

        [Test]
        public void LongAbsenceAdvancesSeasonBoundariesWithoutMovingThePersonalCalendar()
        {
            var save = new SaveManager();
            var service = new ProgressionService(save, clock);
            save.Data.progression.seasonXp = 1000;
            service.ClaimPassReward(5);
            clock.UtcNowSeconds += 75 * 86400;
            service.Refresh();
            Assert.That(service.SeasonXp, Is.Zero);
            Assert.That(service.SeasonSecondsRemaining, Is.EqualTo(15 * 86400));
            Assert.That(service.BadgeTitle, Is.EqualTo("Собиратель слов"));
        }

        [Test]
        public void UnavailableProviderNeverGrantsEnergy()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            service.TrySpendEnergy();
            using (var ads = new RewardedEnergyService(service, new UnavailableRewardedAdProvider()))
            {
                Assert.That(ads.State, Is.EqualTo(RewardedEnergyState.Unavailable));
                Assert.That(ads.Request(), Is.False);
                Assert.That(ads.ResolveEditorTest(RewardedEnergyOutcome.Rewarded), Is.False);
                Assert.That(service.Energy, Is.EqualTo(9));
            }
        }

#if UNITY_EDITOR
        [Test]
        public void EditorAdsRequireExplicitRewardAndRejectRepeatedResolution()
        {
            var service = new ProgressionService(new SaveManager(), clock);
            for (int i = 0; i < 5; i++) service.TrySpendEnergy();
            using (var ads = new RewardedEnergyService(service, new EditorSimulatedRewardedAdProvider()))
            {
                Assert.That(ads.Request(), Is.True);
                Assert.That(ads.State, Is.EqualTo(RewardedEnergyState.EditorChoice));
                Assert.That(ads.ResolveEditorTest(RewardedEnergyOutcome.Cancelled), Is.True);
                Assert.That(service.Energy, Is.EqualTo(5));
                Assert.That(ads.Request(), Is.True);
                ads.ResolveEditorTest(RewardedEnergyOutcome.Failed);
                Assert.That(service.Energy, Is.EqualTo(5));
                Assert.That(ads.Request(), Is.True);
                ads.ResolveEditorTest(RewardedEnergyOutcome.Rewarded);
                Assert.That(service.Energy, Is.EqualTo(10));
                Assert.That(ads.ResolveEditorTest(RewardedEnergyOutcome.Rewarded), Is.False);
                Assert.That(service.RewardedAdsRemaining, Is.EqualTo(2));
            }
        }
#endif
    }
}
