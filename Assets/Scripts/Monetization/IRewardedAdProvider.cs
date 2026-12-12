using System;

namespace SnakeWords
{
    public enum RewardedEnergyState { Unavailable, Ready, Loading, EditorChoice, Showing, Rewarded, Cancelled, Failed }
    public enum RewardedEnergyOutcome { Rewarded, Cancelled, Failed }

    // A real adapter reports Rewarded only on the SDK's confirmed reward callback.
    // Closing an ad is not evidence that a delayed reward will never arrive.
    public interface IRewardedAdProvider : IDisposable
    {
        bool IsReady { get; }
        bool IsEditorTest { get; }
        string StatusMessage { get; }
        event Action<string, RewardedEnergyOutcome> Finished;
        bool TryShow(string requestId);
    }

    public interface IRewardedAdExposure
    {
        event Action<string> Shown;
    }

    // Optional extension for adapters that support placement names. Existing providers
    // continue to work through TryShow(requestId).
    public interface IPlacementRewardedAdProvider : IRewardedAdProvider
    {
        bool TryShow(string requestId, string placementName);
    }

    public sealed class UnavailableRewardedAdProvider : IRewardedAdProvider
    {
        public bool IsReady => false;
        public bool IsEditorTest => false;
        public string StatusMessage { get; }
        public event Action<string, RewardedEnergyOutcome> Finished { add { } remove { } }

        public UnavailableRewardedAdProvider(string reason = null)
        {
            StatusMessage = reason ?? L10n.Tr("Реклама пока недоступна: подключение LevelPlay не завершено.", "Ads are not available yet. Please try again later.");
        }

        public bool TryShow(string requestId) => false;
        public void Dispose() { }
    }

#if UNITY_EDITOR
    public sealed class EditorSimulatedRewardedAdProvider : IRewardedAdProvider, IRewardedAdExposure
    {
        string pendingId;
        bool disposed;
        public bool IsReady => !disposed && pendingId == null;
        public bool IsEditorTest => true;
        public string StatusMessage => L10n.Tr("Тест рекламы в редакторе: выберите награду, отмену или ошибку.", "Editor ad test: choose reward, cancel or error.");
        public event Action<string, RewardedEnergyOutcome> Finished;
        public event Action<string> Shown;

        public bool TryShow(string requestId)
        {
            if (!IsReady || string.IsNullOrWhiteSpace(requestId)) return false;
            pendingId = requestId;
            Shown?.Invoke(requestId);
            return true;
        }

        public bool Resolve(RewardedEnergyOutcome outcome)
        {
            if (disposed || pendingId == null || !Enum.IsDefined(typeof(RewardedEnergyOutcome), outcome)) return false;
            string requestId = pendingId;
            pendingId = null;
            Finished?.Invoke(requestId, outcome);
            return true;
        }

        public void Dispose()
        {
            disposed = true;
            pendingId = null;
            Finished = null;
            Shown = null;
        }
    }
#endif

    public static class RewardedAdProviderFactory
    {
        public static IRewardedAdProvider Create(RewardedAdsConfig config = null)
        {
#if UNITY_EDITOR
            if (config == null || config.EditorTestMode) return new EditorSimulatedRewardedAdProvider();
            return new UnavailableRewardedAdProvider(L10n.Tr("Тест рекламы в редакторе выключен в RewardedAdsConfig.", "Editor ad test is disabled in RewardedAdsConfig."));
#else
            return new UnavailableRewardedAdProvider();
#endif
        }
    }
}
