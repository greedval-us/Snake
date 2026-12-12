using System;
using NUnit.Framework;

namespace SnakeWords.Tests
{
    public sealed class AdFreeEntitlementTests
    {
        sealed class Provider : IInterstitialAdProvider
        {
            public bool IsReady => true;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public int Shows;
            public event Action<string> Shown;
            public event Action<string, InterstitialAdOutcome> Finished;
            public bool TryShow(string id) { Shows++; Shown?.Invoke(id); Finished?.Invoke(id, InterstitialAdOutcome.Closed); return true; }
            public void Dispose() { }
        }

        [Test]
        public void OwnedAdFreeEntitlementSkipsForcedAdAndContinuesImmediately()
        {
            var provider = new Provider(); double clock = 0; bool owned = false;
            using (var ads = new InterstitialAdService(provider, () => clock, isAdFree: () => owned))
            {
                clock = 180;
                for (int i = 1; i <= 3; i++) ads.RegisterCompletedRun(i.ToString());
                owned = true; int continued = 0;
                ads.TryShowAtResultBoundary("3", () => continued++);
                Assert.That(provider.Shows, Is.Zero);
                Assert.That(continued, Is.EqualTo(1));
                Assert.That(ads.IsShowing, Is.False);
                Assert.That(ads.CompletedRunsSinceAd, Is.EqualTo(3));
                owned = false;
                ads.RegisterCompletedRun("4");
                ads.TryShowAtResultBoundary("4", () => continued++);
                Assert.That(provider.Shows, Is.EqualTo(1));
                Assert.That(continued, Is.EqualTo(2));
            }
        }
    }
}
