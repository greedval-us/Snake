using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SnakeWords
{
    public sealed class InterstitialAdService : IDisposable
    {
        readonly IInterstitialAdProvider provider;
        readonly Func<double> clock;
        readonly Func<bool> isAdFree;
        readonly int completedRunsPerAd;
        readonly double minimumIntervalSeconds;
        readonly double sessionGraceSeconds;
        readonly double sessionStartedAt;
        readonly HashSet<string> completedRuns = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> consumedBoundaries = new HashSet<string>(StringComparer.Ordinal);
        double lastFullscreenAt = double.NegativeInfinity;
        string pendingRequestId;
        Action pendingContinuation;
        bool pendingWasShown;
        bool disposed;

        public bool IsShowing { get { return pendingRequestId != null; } }
        public string PlacementName { get; }
        public bool IsEditorTest { get { return provider.IsEditorTest; } }
        public int CompletedRunsSinceAd { get; private set; }

        public InterstitialAdService(IInterstitialAdProvider adProvider = null, Func<double> monotonicClock = null,
            int completedRunsPerAd = 3, double minimumIntervalSeconds = 120, double sessionGraceSeconds = 120,
            Func<bool> isAdFree = null, string placementName = AdPlacements.Interstitial)
        {
            if (completedRunsPerAd < 1) throw new ArgumentOutOfRangeException(nameof(completedRunsPerAd));
            if (!IsValidDuration(minimumIntervalSeconds)) throw new ArgumentOutOfRangeException(nameof(minimumIntervalSeconds));
            if (!IsValidDuration(sessionGraceSeconds)) throw new ArgumentOutOfRangeException(nameof(sessionGraceSeconds));
            provider = adProvider ?? new UnavailableInterstitialAdProvider();
            PlacementName = AdPlacements.Normalize(placementName, AdPlacements.Interstitial);
            clock = monotonicClock ?? MonotonicSeconds;
            this.isAdFree = isAdFree ?? (() => false);
            this.completedRunsPerAd = completedRunsPerAd;
            this.minimumIntervalSeconds = minimumIntervalSeconds;
            this.sessionGraceSeconds = sessionGraceSeconds;
            sessionStartedAt = clock();
            provider.Shown += OnShown;
            provider.Finished += OnFinished;
        }

        // The caller registers only a real game over or a completed quotation.
        public bool RegisterCompletedRun(string runId)
        {
            if (disposed || string.IsNullOrWhiteSpace(runId) || !completedRuns.Add(runId)) return false;
            if (CompletedRunsSinceAd < int.MaxValue) CompletedRunsSinceAd++;
            return true;
        }

        // Rewarded ads share the full-screen cooldown but never count as a played game.
        public void NotifyRewardedAdShown()
        {
            if (!disposed) lastFullscreenAt = clock();
        }

        // A normal skip continues immediately. Repeated clicks on the same result, or
        // clicks during a pending request, cannot enqueue another transition or retry.
        public bool TryShowAtResultBoundary(string runId, Action continuation)
        {
            if (continuation == null) throw new ArgumentNullException(nameof(continuation));
            if (disposed)
            {
                continuation();
                return false;
            }
            if (pendingRequestId != null) return false;
            if (string.IsNullOrWhiteSpace(runId) || !completedRuns.Contains(runId))
            {
                continuation();
                return false;
            }
            if (!consumedBoundaries.Add(runId)) return false;

            double now = clock();
            if (isAdFree() || CompletedRunsSinceAd < completedRunsPerAd || now - sessionStartedAt < sessionGraceSeconds ||
                now - lastFullscreenAt < minimumIntervalSeconds || !ProviderIsReady())
            {
                continuation();
                return false;
            }

            string requestId = Guid.NewGuid().ToString("N");
            pendingRequestId = requestId;
            pendingContinuation = continuation;
            pendingWasShown = false;
            bool accepted;
            try
            {
                accepted = provider is IPlacementInterstitialAdProvider placed
                    ? placed.TryShow(requestId, PlacementName) : provider.TryShow(requestId);
            }
            catch (Exception) { accepted = false; }
            // The SDK may already have completed synchronously inside TryShow.
            if (!accepted && pendingRequestId == requestId) CompletePending(false);
            return accepted;
        }

        bool ProviderIsReady()
        {
            try { return provider.IsReady; }
            catch (Exception) { return false; }
        }

        void OnShown(string requestId)
        {
            if (disposed || pendingRequestId == null || requestId != pendingRequestId || pendingWasShown) return;
            RecordExposure();
        }

        void OnFinished(string requestId, InterstitialAdOutcome outcome)
        {
            if (disposed || pendingRequestId == null || requestId != pendingRequestId) return;
            CompletePending(outcome == InterstitialAdOutcome.Closed);
        }

        void RecordExposure()
        {
            pendingWasShown = true;
            lastFullscreenAt = clock();
            CompletedRunsSinceAd = 0;
        }

        void CompletePending(bool closed)
        {
            // Closed is also evidence of exposure if an adapter omitted Shown.
            if (closed && !pendingWasShown) RecordExposure();
            Action continuation = pendingContinuation;
            pendingRequestId = null;
            pendingContinuation = null;
            pendingWasShown = false;
            if (continuation != null) continuation();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            provider.Shown -= OnShown;
            provider.Finished -= OnFinished;
            try { provider.Dispose(); }
            catch (Exception) { /* A broken SDK must not trap a result transition. */ }
            CompletePending(false);
        }

        static bool IsValidDuration(double value)
        {
            return value >= 0 && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        static double MonotonicSeconds()
        {
            return (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
        }
    }
}
