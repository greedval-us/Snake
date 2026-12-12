using System;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class RewardedLateCallbackTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = SaveKey + ".backup";
        bool hadSave, hadBackup;
        string originalSave, originalBackup;

        sealed class Provider : IRewardedAdProvider
        {
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public string RequestId;
            public event Action<string, RewardedEnergyOutcome> Finished;
            public bool TryShow(string requestId) { RequestId = requestId; return true; }
            public void Emit(string id, RewardedEnergyOutcome outcome) { Finished?.Invoke(id, outcome); }
            public void Dispose() { }
        }

        [SetUp]
        public void SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey); hadBackup = PlayerPrefs.HasKey(BackupKey);
            originalSave = PlayerPrefs.GetString(SaveKey); originalBackup = PlayerPrefs.GetString(BackupKey);
            PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.DeleteKey(BackupKey);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadSave) PlayerPrefs.SetString(SaveKey, originalSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, originalBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        ProgressionService ProgressionWithRoom()
        {
            var progression = new ProgressionService(new SaveManager());
            for (int i = 0; i < 6; i++) progression.TrySpendEnergy();
            return progression;
        }

        [Test]
        public void ConfirmedRewardAfterCloseGraceStillGrantsExactlyOnce()
        {
            var progression = ProgressionWithRoom();
            var provider = new Provider();
            using (var ads = new RewardedEnergyService(progression, provider))
            {
                Assert.That(ads.Request(), Is.True);
                string request = provider.RequestId;
                provider.Emit(request, RewardedEnergyOutcome.Cancelled);
                Assert.That(progression.Energy, Is.EqualTo(4));
                provider.Emit(request, RewardedEnergyOutcome.Rewarded);
                Assert.That(progression.Energy, Is.EqualTo(9));
                provider.Emit(request, RewardedEnergyOutcome.Rewarded);
                Assert.That(progression.Energy, Is.EqualTo(9));
                Assert.That(progression.RewardedAdsRemaining, Is.EqualTo(2));
            }
        }

        [Test]
        public void LateOldRewardDoesNotSettleOrOverwriteTheNewPendingAd()
        {
            var progression = ProgressionWithRoom();
            var provider = new Provider();
            using (var ads = new RewardedEnergyService(progression, provider))
            {
                ads.Request(); string first = provider.RequestId;
                provider.Emit(first, RewardedEnergyOutcome.Cancelled);
                Assert.That(ads.Request(), Is.True); string second = provider.RequestId;
                provider.Emit(first, RewardedEnergyOutcome.Rewarded);
                Assert.That(progression.Energy, Is.EqualTo(9));
                Assert.That(ads.State, Is.EqualTo(RewardedEnergyState.Showing));
                provider.Emit(second, RewardedEnergyOutcome.Rewarded);
                Assert.That(progression.Energy, Is.EqualTo(10));
                Assert.That(progression.RewardedAdsRemaining, Is.EqualTo(1));
            }
        }

        [Test]
        public void UnknownAndDisposedCallbacksCannotGrantEnergy()
        {
            var progression = ProgressionWithRoom();
            var provider = new Provider();
            var ads = new RewardedEnergyService(progression, provider);
            ads.Request(); string request = provider.RequestId;
            provider.Emit("unknown", RewardedEnergyOutcome.Rewarded);
            Assert.That(progression.Energy, Is.EqualTo(4));
            ads.Dispose();
            provider.Emit(request, RewardedEnergyOutcome.Rewarded);
            Assert.That(progression.Energy, Is.EqualTo(4));
        }
    }
}
