using System;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class AdPlacementProviderTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        bool hadSave, hadBackup;
        string previousSave, previousBackup;

        class LegacyRewardedProvider : IRewardedAdProvider
        {
            public int LegacyShows;
            public string RequestId;
            public bool ThrowOnShow;
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public event Action<string, RewardedEnergyOutcome> Finished;
            public bool TryShow(string requestId)
            {
                LegacyShows++;
                RequestId = requestId;
                if (ThrowOnShow) throw new InvalidOperationException("SDK display failure");
                return true;
            }
            public void Dispose() { }
            public void Complete(string requestId, RewardedEnergyOutcome outcome) => Finished?.Invoke(requestId, outcome);
        }

        sealed class PlacedRewardedProvider : LegacyRewardedProvider, IPlacementRewardedAdProvider
        {
            public int PlacedShows;
            public string Placement;
            public bool AcceptShow = true;
            public Action<string> DuringShow;
            public bool TryShow(string requestId, string placementName)
            {
                PlacedShows++;
                RequestId = requestId;
                Placement = placementName;
                if (ThrowOnShow) throw new InvalidOperationException("SDK display failure");
                bool accepted = AcceptShow;
                DuringShow?.Invoke(requestId);
                return accepted;
            }
        }

        class LegacyInterstitialProvider : IInterstitialAdProvider
        {
            public int LegacyShows;
            public string RequestId;
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public event Action<string> Shown { add { } remove { } }
            public event Action<string, InterstitialAdOutcome> Finished { add { } remove { } }
            public bool TryShow(string requestId) { LegacyShows++; RequestId = requestId; return true; }
            public void Dispose() { }
        }

        sealed class PlacedInterstitialProvider : LegacyInterstitialProvider, IPlacementInterstitialAdProvider
        {
            public int PlacedShows;
            public string Placement;
            public bool TryShow(string requestId, string placementName)
            {
                PlacedShows++;
                RequestId = requestId;
                Placement = placementName;
                return true;
            }
        }

        sealed class FixedClock : IClock
        {
            public long UtcNowSeconds => 1795780800;
        }

        [SetUp]
        public void PreservePreferences()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            previousSave = PlayerPrefs.GetString(SaveKey);
            previousBackup = PlayerPrefs.GetString(BackupKey);
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(BackupKey);
        }

        [TearDown]
        public void RestorePreferences()
        {
            if (hadSave) PlayerPrefs.SetString(SaveKey, previousSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, previousBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void ReviveRoutesItsPlacementAndPreservesTheRequestId()
        {
            var provider = new PlacedRewardedProvider();
            using (var service = new RewardedReviveService(provider, id => true, id => true, "  continue_custom  "))
            {
                service.BeginAttempt("attempt");
                Assert.That(service.Request(), Is.True);
                Assert.That(provider.Placement, Is.EqualTo("continue_custom"));
                Assert.That(provider.RequestId, Is.Not.Null.And.Not.Empty);
                Assert.That(provider.PlacedShows, Is.EqualTo(1));
                Assert.That(provider.LegacyShows, Is.Zero);
                Assert.That(service.Request(), Is.False, "A placement name must not bypass the pending request guard.");
            }
        }

        [Test]
        public void EnergyRoutesItsOwnPlacement()
        {
            var progression = new ProgressionService(new SaveManager(), new FixedClock());
            Assert.That(progression.TrySpendEnergy(), Is.True);
            var provider = new PlacedRewardedProvider();
            using (var service = new RewardedEnergyService(progression, provider, "  energy_custom  "))
            {
                Assert.That(service.Request(), Is.True);
                Assert.That(provider.Placement, Is.EqualTo("energy_custom"));
                Assert.That(provider.RequestId, Is.Not.Null.And.Not.Empty);
                Assert.That(provider.PlacedShows, Is.EqualTo(1));
                Assert.That(provider.LegacyShows, Is.Zero);
                Assert.That(service.Request(), Is.False);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EnergyDisplayExceptionReleasesTheRequestAndAllowsRetry(bool placementAware)
        {
            var progression = new ProgressionService(new SaveManager(), new FixedClock());
            Assert.That(progression.TrySpendEnergy(), Is.True);
            LegacyRewardedProvider provider = placementAware
                ? new PlacedRewardedProvider() : new LegacyRewardedProvider();
            provider.ThrowOnShow = true;
            using (var service = new RewardedEnergyService(progression, provider))
            {
                bool accepted = true;
                Assert.DoesNotThrow(() => accepted = service.Request());
                Assert.That(accepted, Is.False);
                Assert.That(service.State, Is.EqualTo(RewardedEnergyState.Failed));
                Assert.That(progression.Energy, Is.EqualTo(ProgressionService.EnergyCap - 1));
                provider.ThrowOnShow = false;
                Assert.That(service.Request(), Is.True, "An SDK exception must not leave a pending request that blocks every retry.");
            }
        }

        [Test]
        public void ARejectedOlderDisplayCannotClearANewerSynchronousEnergyRequest()
        {
            var progression = new ProgressionService(new SaveManager(), new FixedClock());
            while (progression.Energy > 0) Assert.That(progression.TrySpendEnergy(), Is.True);
            var provider = new PlacedRewardedProvider { AcceptShow = false };
            provider.DuringShow = id =>
            {
                if (provider.PlacedShows != 1) return;
                provider.AcceptShow = true;
                provider.Complete(id, RewardedEnergyOutcome.Rewarded);
            };
            using (var service = new RewardedEnergyService(progression, provider))
            {
                bool retried = false;
                bool nextAccepted = false;
                service.Changed += () =>
                {
                    if (retried || service.State != RewardedEnergyState.Rewarded) return;
                    retried = true;
                    nextAccepted = service.Request();
                };
                Assert.That(service.Request(), Is.False);
                Assert.That(retried && nextAccepted, Is.True);
                Assert.That(progression.Energy, Is.EqualTo(5));
                Assert.That(service.State, Is.EqualTo(RewardedEnergyState.Showing),
                    "The older display return value must not cancel a newer request opened by its synchronous completion.");
                Assert.That(service.Request(), Is.False, "The newer request remains pending.");
                provider.Complete(provider.RequestId, RewardedEnergyOutcome.Rewarded);
                Assert.That(progression.Energy, Is.EqualTo(ProgressionService.EnergyCap));
                Assert.That(service.State, Is.EqualTo(RewardedEnergyState.Rewarded));
            }
        }

        [Test]
        public void InterstitialRoutesOnlyAfterAnEligibleCompletedResult()
        {
            var provider = new PlacedInterstitialProvider();
            int continuations = 0;
            using (var service = new InterstitialAdService(provider, () => 1000d, 1, 0d, 0d,
                placementName: "  results_custom  "))
            {
                Assert.That(service.TryShowAtResultBoundary("run", () => continuations++), Is.False);
                Assert.That(provider.PlacedShows, Is.Zero);
                Assert.That(continuations, Is.EqualTo(1));
                service.RegisterCompletedRun("run");
                Assert.That(service.TryShowAtResultBoundary("run", () => continuations++), Is.True);
                Assert.That(provider.Placement, Is.EqualTo("results_custom"));
                Assert.That(provider.RequestId, Is.Not.Null.And.Not.Empty);
                Assert.That(provider.PlacedShows, Is.EqualTo(1));
                Assert.That(provider.LegacyShows, Is.Zero);
                Assert.That(continuations, Is.EqualTo(1), "Navigation waits only for an accepted ad.");
            }
            Assert.That(continuations, Is.EqualTo(2), "Disposal still releases a pending result transition.");
        }

        [Test]
        public void LegacyProvidersStillReceiveRequestsForAllThreePlacements()
        {
            var revive = new LegacyRewardedProvider();
            using (var service = new RewardedReviveService(revive, id => true, id => true))
            {
                service.BeginAttempt("attempt");
                Assert.That(service.Request(), Is.True);
                Assert.That(revive.LegacyShows, Is.EqualTo(1));
            }
            var progression = new ProgressionService(new SaveManager(), new FixedClock());
            Assert.That(progression.TrySpendEnergy(), Is.True);
            var energy = new LegacyRewardedProvider();
            using (var service = new RewardedEnergyService(progression, energy))
            {
                Assert.That(service.Request(), Is.True);
                Assert.That(energy.LegacyShows, Is.EqualTo(1));
            }
            var interstitial = new LegacyInterstitialProvider();
            using (var service = new InterstitialAdService(interstitial, () => 1000d, 1, 0d, 0d))
            {
                service.RegisterCompletedRun("run");
                Assert.That(service.TryShowAtResultBoundary("run", () => { }), Is.True);
                Assert.That(interstitial.LegacyShows, Is.EqualTo(1));
            }
        }

        [Test]
        public void BlankSerializedPlacementNamesUseStableDefaults()
        {
            var config = ScriptableObject.CreateInstance<RewardedAdsConfig>();
            try
            {
                JsonUtility.FromJsonOverwrite("{\"rewardedRevivePlacement\":\"  \",\"rewardedEnergyPlacement\":\"\",\"interstitialPlacement\":null}", config);
                Assert.That(config.RewardedRevivePlacement, Is.EqualTo(AdPlacements.RewardedRevive));
                Assert.That(config.RewardedEnergyPlacement, Is.EqualTo(AdPlacements.RewardedEnergy));
                Assert.That(config.InterstitialPlacement, Is.EqualTo(AdPlacements.Interstitial));
                JsonUtility.FromJsonOverwrite("{\"rewardedRevivePlacement\":\"  continue_custom  \",\"rewardedEnergyPlacement\":\"  refill_custom  \",\"interstitialPlacement\":\"  result_custom  \"}", config);
                Assert.That(config.RewardedRevivePlacement, Is.EqualTo("continue_custom"));
                Assert.That(config.RewardedEnergyPlacement, Is.EqualTo("refill_custom"));
                Assert.That(config.InterstitialPlacement, Is.EqualTo("result_custom"));
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }

        [Test]
        public void BlankDirectServicePlacementsUseTheCorrectFormatDefaults()
        {
            using (var service = new RewardedReviveService(new LegacyRewardedProvider(), id => true, id => true, " "))
                Assert.That(service.PlacementName, Is.EqualTo(AdPlacements.RewardedRevive));
            var progression = new ProgressionService(new SaveManager(), new FixedClock());
            using (var service = new RewardedEnergyService(progression, new LegacyRewardedProvider(), null))
                Assert.That(service.PlacementName, Is.EqualTo(AdPlacements.RewardedEnergy));
            using (var service = new InterstitialAdService(new LegacyInterstitialProvider(), placementName: ""))
                Assert.That(service.PlacementName, Is.EqualTo(AdPlacements.Interstitial));
        }
    }
}
