using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    public sealed class RewardedEnergyService : IDisposable
    {
        readonly ProgressionService progression;
        readonly IRewardedAdProvider provider;
        readonly IRewardedAdExposure exposure;
        readonly HashSet<string> requestedIds = new HashSet<string>(StringComparer.Ordinal);
        string pendingId;
        bool processingResult;
        bool disposed;

        public RewardedEnergyState State { get; private set; }
        public string PlacementName { get; }
        public string StatusMessage { get; private set; }
        public event Action Changed;
        public event Action FullScreenShown;

        public RewardedEnergyService(ProgressionService progressionService, IRewardedAdProvider adProvider = null,
            string placementName = AdPlacements.RewardedEnergy)
        {
            progression = progressionService ?? throw new ArgumentNullException(nameof(progressionService));
            provider = adProvider ?? RewardedAdProviderFactory.Create(Resources.Load<RewardedAdsConfig>("RewardedAdsConfig"));
            PlacementName = AdPlacements.Normalize(placementName, AdPlacements.RewardedEnergy);
            provider.Finished += OnFinished;
            exposure = provider as IRewardedAdExposure;
            if (exposure != null) exposure.Shown += OnShown;
            progression.Changed += OnProgressionChanged;
            UpdateAvailability();
        }

        public void Refresh()
        {
            if (disposed) return;
            progression.Refresh();
            if (UpdateAvailability()) Changed?.Invoke();
        }

        public bool Request()
        {
            if (disposed || pendingId != null || processingResult) return false;
            Refresh();
            if (!provider.IsReady || progression.Energy >= ProgressionService.EnergyCap || progression.RewardedAdsRemaining <= 0) return false;
            pendingId = Guid.NewGuid().ToString("N");
            requestedIds.Add(pendingId);
            State = provider.IsEditorTest ? RewardedEnergyState.EditorChoice : RewardedEnergyState.Showing;
            StatusMessage = provider.IsEditorTest ? provider.StatusMessage : L10n.Tr("Просмотр рекламы…", "Watching ad…");
            string requestId = pendingId;
            bool accepted;
            try
            {
                accepted = provider is IPlacementRewardedAdProvider placed
                    ? placed.TryShow(requestId, PlacementName) : provider.TryShow(requestId);
            }
            catch (Exception) { accepted = false; }
            // A provider may complete synchronously and a Changed listener can request
            // another ad before TryShow returns. Only release this request's pending state.
            if (!accepted && pendingId == requestId)
            {
                requestedIds.Remove(requestId);
                pendingId = null;
                State = RewardedEnergyState.Failed;
                StatusMessage = L10n.Tr("Не удалось открыть рекламу. Энергия не начислена.", "Could not open the ad. No energy was added.");
                Changed?.Invoke();
                return false;
            }
            Changed?.Invoke();
            return accepted;
        }

        public bool ResolveEditorTest(RewardedEnergyOutcome outcome)
        {
            if (disposed || State != RewardedEnergyState.EditorChoice || pendingId == null) return false;
#if UNITY_EDITOR
            if (provider is EditorSimulatedRewardedAdProvider testProvider) return testProvider.Resolve(outcome);
#endif
            return false;
        }

        void OnFinished(string requestId, RewardedEnergyOutcome outcome)
        {
            if (disposed || requestId == null || !requestedIds.Contains(requestId)) return;
            bool currentRequest = requestId == pendingId;
            // Native SDKs may confirm a reward after close, including while a newer ad is pending.
            if (!currentRequest && outcome != RewardedEnergyOutcome.Rewarded) return;
            if (outcome == RewardedEnergyOutcome.Rewarded) requestedIds.Remove(requestId);
            if (currentRequest) pendingId = null;
            processingResult = true;
            if (outcome == RewardedEnergyOutcome.Rewarded)
            {
                bool granted = progression.TryGrantAdReward(requestId);
                if (pendingId == null)
                {
                    State = granted ? RewardedEnergyState.Rewarded : RewardedEnergyState.Unavailable;
                    StatusMessage = granted ? L10n.Tr("Награда начислена: до +5 энергии.", "Reward received: up to +5 energy.") : L10n.Tr("Награда сейчас недоступна: запас энергии или дневной лимит заполнен.", "Reward unavailable: energy is full or the daily limit is reached.");
                }
            }
            else if (outcome == RewardedEnergyOutcome.Cancelled)
            {
                State = RewardedEnergyState.Cancelled;
                StatusMessage = L10n.Tr("Просмотр отменён. Энергия не начислена.", "Video cancelled. No energy was added.");
            }
            else
            {
                State = RewardedEnergyState.Failed;
                StatusMessage = L10n.Tr("Ошибка рекламы. Энергия не начислена.", "Ad error. No energy was added.");
            }
            processingResult = false;
            Changed?.Invoke();
        }

        void OnShown(string requestId)
        {
            if (!disposed && requestId == pendingId) FullScreenShown?.Invoke();
        }

        void OnProgressionChanged()
        {
            if (disposed || processingResult) return;
            if (UpdateAvailability()) Changed?.Invoke();
        }

        bool UpdateAvailability()
        {
            if (pendingId != null || processingResult) return false;
            RewardedEnergyState previousState = State;
            string previousMessage = StatusMessage;
            if (!provider.IsReady)
            {
                State = RewardedEnergyState.Unavailable;
                StatusMessage = provider.StatusMessage;
            }
            else if (progression.Energy >= ProgressionService.EnergyCap || progression.RewardedAdsRemaining <= 0)
            {
                if (State != RewardedEnergyState.Rewarded)
                {
                    State = RewardedEnergyState.Unavailable;
                    StatusMessage = progression.Energy >= ProgressionService.EnergyCap ? L10n.Tr("Энергия уже заполнена.", "Energy is already full.") : L10n.Tr("Дневной лимит рекламы исчерпан. Он обновится в полночь UTC.", "Daily ad limit reached. It resets at midnight UTC.");
                }
            }
            else if (State == RewardedEnergyState.Unavailable || StatusMessage == null)
            {
                State = RewardedEnergyState.Ready;
                StatusMessage = provider.IsEditorTest ? L10n.Tr("Тест рекламы в редакторе: результат выбирается вручную.", "Editor ad test: choose the outcome manually.") : L10n.Tr("Реклама готова.", "Ad ready.");
            }
            return State != previousState || StatusMessage != previousMessage;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            progression.Changed -= OnProgressionChanged;
            provider.Finished -= OnFinished;
            if (exposure != null) exposure.Shown -= OnShown;
            provider.Dispose();
            requestedIds.Clear();
            pendingId = null;
            Changed = null;
            FullScreenShown = null;
        }
    }
}
