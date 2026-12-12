using System;
using NUnit.Framework;

namespace SnakeWords.Tests
{
    public sealed class InterstitialAdServiceTests
    {
        sealed class AdProvider : IInterstitialAdProvider
        {
            public bool Ready = true;
            public bool AcceptShow = true;
            public bool ThrowOnReady;
            public bool ThrowOnShow;
            public int ShowCalls;
            public bool Disposed;
            public string LastRequest;
            public Action<AdProvider> DuringShow;
            public bool IsReady { get { if (ThrowOnReady) throw new InvalidOperationException(); return Ready; } }
            public bool IsEditorTest { get { return false; } }
            public string StatusMessage { get { return "test provider"; } }
            public event Action<string> Shown;
            public event Action<string, InterstitialAdOutcome> Finished;

            public bool TryShow(string requestId)
            {
                ShowCalls++;
                LastRequest = requestId;
                if (ThrowOnShow) throw new InvalidOperationException();
                if (DuringShow != null) DuringShow(this);
                return AcceptShow;
            }

            public void Display(string requestId = null) { if (Shown != null) Shown(requestId ?? LastRequest); }
            public void Finish(InterstitialAdOutcome outcome, string requestId = null) { if (Finished != null) Finished(requestId ?? LastRequest, outcome); }
            public void Dispose() { Disposed = true; }
        }

        double now;
        AdProvider provider;
        InterstitialAdService service;
        int continuations;

        [SetUp]
        public void SetUp()
        {
            now = 1000;
            provider = new AdProvider();
            service = new InterstitialAdService(provider, () => now);
            continuations = 0;
        }

        [TearDown]
        public void TearDown() { service.Dispose(); }

        void Continue() { continuations++; }

        void ThreeResults(string prefix = "run")
        {
            service.RegisterCompletedRun(prefix + "1");
            service.RegisterCompletedRun(prefix + "2");
            service.RegisterCompletedRun(prefix + "3");
        }

        [Test]
        public void FirstTwoCompletedRunsNeverInterruptTheTransition()
        {
            now = 2000;
            service.RegisterCompletedRun("1");
            Assert.That(service.TryShowAtResultBoundary("1", Continue), Is.False);
            service.RegisterCompletedRun("2");
            Assert.That(service.TryShowAtResultBoundary("2", Continue), Is.False);
            Assert.That(continuations, Is.EqualTo(2));
            Assert.That(provider.ShowCalls, Is.Zero);
        }

        [Test]
        public void ThirdCompletedRunShowsOnlyAtTheResultBoundaryAndCloseContinuesOnce()
        {
            now = 1120;
            ThreeResults();
            Assert.That(provider.ShowCalls, Is.Zero);
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.True);
            Assert.That(service.IsShowing, Is.True);
            Assert.That(continuations, Is.Zero);
            provider.Display();
            provider.Finish(InterstitialAdOutcome.Closed);
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(service.CompletedRunsSinceAd, Is.Zero);
        }

        [Test]
        public void SessionGraceSkipsEarlyResultsWithoutDroppingAccumulatedRuns()
        {
            ThreeResults();
            now = 1119.99;
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            now = 1120;
            service.RegisterCompletedRun("run4");
            Assert.That(service.TryShowAtResultBoundary("run4", Continue), Is.True);
        }

        [Test]
        public void DuplicateAndEmptyRunIdsDoNotCountAsMoreGames()
        {
            now = 2000;
            Assert.That(service.RegisterCompletedRun("one"), Is.True);
            Assert.That(service.RegisterCompletedRun("one"), Is.False);
            Assert.That(service.RegisterCompletedRun(null), Is.False);
            Assert.That(service.RegisterCompletedRun(" "), Is.False);
            Assert.That(service.CompletedRunsSinceAd, Is.EqualTo(1));
            Assert.That(service.TryShowAtResultBoundary("one", Continue), Is.False);
            Assert.That(provider.ShowCalls, Is.Zero);
        }

        [Test]
        public void UnregisteredResultCannotShowAnAd()
        {
            now = 2000;
            ThreeResults();
            Assert.That(service.TryShowAtResultBoundary("abandoned", Continue), Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(provider.ShowCalls, Is.Zero);
        }

        [Test]
        public void NoFillContinuesImmediatelyAndDoesNotRetryTheSameResult()
        {
            now = 2000;
            ThreeResults();
            provider.Ready = false;
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            provider.Ready = true;
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(provider.ShowCalls, Is.Zero);
            Assert.That(service.CompletedRunsSinceAd, Is.EqualTo(3));
        }

        [Test]
        public void SdkDecliningTheRequestContinuesWithoutResettingTheRunCount()
        {
            now = 2000;
            ThreeResults();
            provider.AcceptShow = false;
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(service.CompletedRunsSinceAd, Is.EqualTo(3));
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(continuations, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SdkReadinessAndShowExceptionsNeverBlockLeavingResults(bool readiness)
        {
            now = 2000;
            ThreeResults();
            provider.ThrowOnReady = readiness;
            provider.ThrowOnShow = !readiness;
            Assert.DoesNotThrow(() => service.TryShowAtResultBoundary("run3", Continue));
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
        }

        [Test]
        public void SynchronousCloseCannotLeaveAnAdPendingOrInvokeContinuationTwice()
        {
            now = 2000;
            ThreeResults();
            provider.DuringShow = ad => { ad.Display(); ad.Finish(InterstitialAdOutcome.Closed); };
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.True);
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(service.CompletedRunsSinceAd, Is.Zero);
        }

        [Test]
        public void SynchronousFailureContinuesOnceAndKeepsTheAccumulatedRuns()
        {
            now = 2000;
            ThreeResults();
            provider.DuringShow = ad => ad.Finish(InterstitialAdOutcome.Failed);
            service.TryShowAtResultBoundary("run3", Continue);
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
            Assert.That(service.CompletedRunsSinceAd, Is.EqualTo(3));
        }

        [Test]
        public void ForeignAndLateCallbacksCannotCloseTheCurrentAd()
        {
            now = 2000;
            ThreeResults();
            service.TryShowAtResultBoundary("run3", Continue);
            string oldRequest = provider.LastRequest;
            provider.Finish(InterstitialAdOutcome.Closed, "foreign");
            Assert.That(service.IsShowing, Is.True);
            Assert.That(continuations, Is.Zero);
            provider.Display();
            provider.Finish(InterstitialAdOutcome.Closed);
            now = 2120;
            ThreeResults("next");
            service.TryShowAtResultBoundary("next3", Continue);
            provider.Finish(InterstitialAdOutcome.Failed, oldRequest);
            Assert.That(service.IsShowing, Is.True);
            Assert.That(continuations, Is.EqualTo(1));
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(continuations, Is.EqualTo(2));
        }

        [Test]
        public void FullScreenCooldownStillAppliesAfterThreeMoreShortGames()
        {
            now = 2000;
            ThreeResults();
            service.TryShowAtResultBoundary("run3", Continue);
            provider.Display();
            provider.Finish(InterstitialAdOutcome.Closed);
            ThreeResults("next");
            now = 2119.99;
            Assert.That(service.TryShowAtResultBoundary("next3", Continue), Is.False);
            now = 2120;
            service.RegisterCompletedRun("next4");
            Assert.That(service.TryShowAtResultBoundary("next4", Continue), Is.True);
        }

        [Test]
        public void RewardedAdSuppressesTheNextInterstitialWithoutCountingAsAGame()
        {
            now = 2000;
            ThreeResults();
            service.NotifyRewardedAdShown();
            Assert.That(service.CompletedRunsSinceAd, Is.EqualTo(3));
            now = 2119.99;
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            now = 2120;
            service.RegisterCompletedRun("run4");
            Assert.That(service.TryShowAtResultBoundary("run4", Continue), Is.True);
        }

        [Test]
        public void ClosingWithoutAShownCallbackStillCountsAnActualAdExposure()
        {
            now = 2000;
            ThreeResults();
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.True);
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(service.CompletedRunsSinceAd, Is.Zero);
            ThreeResults("next");
            now = 2100;
            Assert.That(service.TryShowAtResultBoundary("next3", Continue), Is.False);
        }

        [Test]
        public void FailureAfterDisplayStillEnforcesTheFullscreenCooldown()
        {
            now = 2000;
            ThreeResults();
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.True);
            provider.Display();
            provider.Finish(InterstitialAdOutcome.Failed);
            Assert.That(service.CompletedRunsSinceAd, Is.Zero);
            ThreeResults("next");
            now = 2100;
            Assert.That(service.TryShowAtResultBoundary("next3", Continue), Is.False);
        }

        [Test]
        public void DuplicateBoundaryWhileShowingDoesNotCreateAnotherTransition()
        {
            now = 2000;
            ThreeResults();
            service.TryShowAtResultBoundary("run3", Continue);
            Assert.That(service.TryShowAtResultBoundary("run3", Continue), Is.False);
            Assert.That(provider.ShowCalls, Is.EqualTo(1));
            Assert.That(continuations, Is.Zero);
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(continuations, Is.EqualTo(1));
        }

        [Test]
        public void DisposeUnblocksOnePendingTransitionAndIgnoresSdkCallbacks()
        {
            now = 2000;
            ThreeResults();
            service.TryShowAtResultBoundary("run3", Continue);
            Assert.That(service.IsShowing, Is.True);
            Assert.That(continuations, Is.Zero);
            service.Dispose();
            service.Dispose();
            provider.Finish(InterstitialAdOutcome.Closed);
            Assert.That(provider.Disposed, Is.True);
            Assert.That(service.IsShowing, Is.False);
            Assert.That(continuations, Is.EqualTo(1));
        }
    }
}
