using System;

namespace SnakeWords
{
    public enum InterstitialAdOutcome { Closed, Failed }

    // Callbacks carry the request ID so delayed SDK events cannot finish a newer ad.
    public interface IInterstitialAdProvider : IDisposable
    {
        bool IsReady { get; }
        bool IsEditorTest { get; }
        string StatusMessage { get; }
        event Action<string> Shown;
        event Action<string, InterstitialAdOutcome> Finished;
        bool TryShow(string requestId);
    }

    public interface IPlacementInterstitialAdProvider : IInterstitialAdProvider
    {
        bool TryShow(string requestId, string placementName);
    }

    public sealed class UnavailableInterstitialAdProvider : IInterstitialAdProvider
    {
        public bool IsReady { get { return false; } }
        public bool IsEditorTest { get { return false; } }
        public string StatusMessage { get; private set; }
        public event Action<string> Shown { add { } remove { } }
        public event Action<string, InterstitialAdOutcome> Finished { add { } remove { } }

        public UnavailableInterstitialAdProvider(string reason = null)
        {
            StatusMessage = reason ?? L10n.Tr("Реклама пока недоступна: рекламный SDK не подключён.", "Ads are not available yet. Please try again later.");
        }

        public bool TryShow(string requestId) { return false; }
        public void Dispose() { }
    }
}
