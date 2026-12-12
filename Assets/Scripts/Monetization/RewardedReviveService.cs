using System;

namespace SnakeWords
{
    public interface IRewardedAdCloseEvents
    {
        event Action<string> Closed;
    }

    public sealed class RewardedReviveService : IDisposable
    {
        readonly IRewardedAdProvider provider;
        readonly IRewardedAdExposure exposure;
        readonly IRewardedAdCloseEvents closeEvents;
        readonly Func<string, bool> eligible;
        readonly Func<string, bool> grant;
        string attemptId;
        string requestId;
        string requestAttempt;
        bool pending;
        bool closed;
        bool confirmedReward;
        bool exposureReported;
        bool disposed;

        public RewardedEnergyState State { get; private set; }
        public string PlacementName { get; }
        public string StatusMessage { get; private set; }
        public bool IsBusy => !disposed && pending;
        public bool CanRequest => !disposed && !pending && !Used && attemptId != null &&
            provider.IsReady && eligible(attemptId);
        public bool IsEditorTest => provider.IsEditorTest;
        public bool Used { get; private set; }
        public event Action Changed;
        public event Action FullScreenShown;

        public RewardedReviveService(IRewardedAdProvider adProvider, Func<string, bool> canGrant, Func<string, bool> grantReward,
            string placementName = AdPlacements.RewardedRevive)
        {
            provider = adProvider ?? throw new ArgumentNullException(nameof(adProvider));
            PlacementName = AdPlacements.Normalize(placementName, AdPlacements.RewardedRevive);
            eligible = canGrant ?? throw new ArgumentNullException(nameof(canGrant));
            grant = grantReward ?? throw new ArgumentNullException(nameof(grantReward));
            exposure = provider as IRewardedAdExposure;
            closeEvents = provider as IRewardedAdCloseEvents;
            provider.Finished += OnFinished;
            if (exposure != null) exposure.Shown += OnShown;
            if (closeEvents != null) closeEvents.Closed += OnClosed;
            Refresh();
        }

        public void BeginAttempt(string id)
        {
            if (disposed) return;
            InvalidateAttempt();
            attemptId = string.IsNullOrWhiteSpace(id) ? null : id;
            Used = false;
            State = RewardedEnergyState.Unavailable;
            Refresh();
        }

        public void InvalidateAttempt()
        {
            attemptId = null;
            requestId = null;
            requestAttempt = null;
            pending = false;
            confirmedReward = false;
            closed = false;
        }

        public void Refresh()
        {
            if (disposed || pending || Used) return;
            var previous = State;
            string previousMessage = StatusMessage;
            if (!provider.IsReady)
            {
                State = RewardedEnergyState.Unavailable;
                StatusMessage = L10n.Tr("Видео пока недоступно. Можно начать заново.", "Video is unavailable. You can start again.");
            }
            else if (State == RewardedEnergyState.Unavailable || StatusMessage == null)
            {
                State = RewardedEnergyState.Ready;
                StatusMessage = L10n.Tr("Один раз за попытку • счёт и буквы сохранятся", "Once per run • keep your score and letters");
            }
            if (State != previous || StatusMessage != previousMessage) Changed?.Invoke();
        }

        public bool Request()
        {
            if (!CanRequest) return false;
            // Starting a new voluntary request supersedes a cancelled request and its late callbacks.
            requestId = Guid.NewGuid().ToString("N");
            requestAttempt = attemptId;
            pending = true;
            closed = false;
            confirmedReward = false;
            exposureReported = false;
            State = provider.IsEditorTest ? RewardedEnergyState.EditorChoice : RewardedEnergyState.Showing;
            StatusMessage = L10n.Tr("Просмотр видео…", "Watching video…");
            string requestedId = requestId;
            bool accepted;
            try
            {
                accepted = provider is IPlacementRewardedAdProvider placed
                    ? placed.TryShow(requestedId, PlacementName) : provider.TryShow(requestedId);
            }
            catch (Exception) { accepted = false; }
            if (!accepted && requestId == requestedId)
            {
                pending = false;
                requestId = null;
                State = RewardedEnergyState.Failed;
                StatusMessage = L10n.Tr("Не удалось открыть видео. Продолжение не использовано.", "Could not open video. Your continue is still available.");
            }
            Changed?.Invoke();
            return accepted;
        }

        public bool ResolveEditorTest(RewardedEnergyOutcome outcome)
        {
            if (disposed || !pending || State != RewardedEnergyState.EditorChoice) return false;
#if UNITY_EDITOR
            var simulated = provider as EditorSimulatedRewardedAdProvider;
            return simulated != null && simulated.Resolve(outcome);
#else
            return false;
#endif
        }

        void OnShown(string id)
        {
            if (disposed || !pending || id != requestId || exposureReported) return;
            exposureReported = true;
            FullScreenShown?.Invoke();
        }

        void OnClosed(string id)
        {
            if (disposed || id == null || id != requestId) return;
            closed = true;
            if (confirmedReward) SettleReward();
        }

        void OnFinished(string id, RewardedEnergyOutcome outcome)
        {
            if (disposed || id == null || id != requestId || requestAttempt != attemptId) return;
            if (outcome == RewardedEnergyOutcome.Rewarded)
            {
                confirmedReward = true;
                if (closeEvents == null) closed = true;
                if (closed) SettleReward();
                return;
            }
            if (confirmedReward) return;
            pending = false;
            closed = true;
            State = outcome == RewardedEnergyOutcome.Cancelled ? RewardedEnergyState.Cancelled : RewardedEnergyState.Failed;
            StatusMessage = outcome == RewardedEnergyOutcome.Cancelled ?
                L10n.Tr("Видео закрыто. Продолжение не использовано.", "Video closed. Your continue is still available.") : L10n.Tr("Ошибка видео. Продолжение не использовано.", "Video error. Your continue is still available.");
            // Failed display cannot later produce a legitimate reward; cancelled playback may.
            if (outcome != RewardedEnergyOutcome.Cancelled) requestId = null;
            Changed?.Invoke();
        }

        void SettleReward()
        {
            if (Used || requestId == null) return;
            string rewardedAttempt = requestAttempt;
            requestId = null;
            pending = false;
            bool allowed = attemptId == rewardedAttempt && eligible(rewardedAttempt);
            Used = allowed;
            bool granted = allowed && grant(rewardedAttempt);
            Used = granted;
            State = granted ? RewardedEnergyState.Rewarded : RewardedEnergyState.Unavailable;
            StatusMessage = granted ? L10n.Tr("Продолжение получено", "Continue received") : L10n.Tr("Продолжение для этой попытки уже недоступно.", "A continue is no longer available for this run.");
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            provider.Finished -= OnFinished;
            if (exposure != null) exposure.Shown -= OnShown;
            if (closeEvents != null) closeEvents.Closed -= OnClosed;
            provider.Dispose();
            InvalidateAttempt();
            Changed = null;
            FullScreenShown = null;
        }
    }
}
