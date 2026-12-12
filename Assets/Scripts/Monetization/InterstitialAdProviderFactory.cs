using System;

namespace SnakeWords
{
#if UNITY_EDITOR
    public sealed class EditorSimulatedInterstitialAdProvider : IInterstitialAdProvider
    {
        string pendingId;
        bool disposed;
        public bool IsReady => !disposed && pendingId == null;
        public bool IsEditorTest => true;
        public string StatusMessage => L10n.Tr("Тест межстраничной рекламы в редакторе.", "Editor interstitial ad test.");
        public event Action<string> Shown;
        public event Action<string, InterstitialAdOutcome> Finished;

        public bool TryShow(string requestId)
        {
            if (!IsReady || string.IsNullOrWhiteSpace(requestId)) return false;
            pendingId = requestId;
            Shown?.Invoke(requestId);
            return true;
        }

        public bool Resolve(InterstitialAdOutcome outcome)
        {
            if (disposed || pendingId == null || !Enum.IsDefined(typeof(InterstitialAdOutcome), outcome)) return false;
            string requestId = pendingId;
            pendingId = null;
            Finished?.Invoke(requestId, outcome);
            return true;
        }

        public void Dispose() { disposed = true; pendingId = null; Shown = null; Finished = null; }
    }
#endif

    public static class InterstitialAdProviderFactory
    {
        public static IInterstitialAdProvider Create(RewardedAdsConfig config = null)
        {
#if UNITY_EDITOR
            if (config == null || config.EditorTestMode) return new EditorSimulatedInterstitialAdProvider();
            return new UnavailableInterstitialAdProvider(L10n.Tr("Тест рекламы в редакторе выключен.", "Editor ad test is disabled."));
#else
            return new UnavailableInterstitialAdProvider();
#endif
        }
    }
}
