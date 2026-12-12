using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class RewardedReviveTests
    {
        sealed class Provider : IRewardedAdProvider, IRewardedAdExposure, IRewardedAdCloseEvents
        {
            public bool Ready = true;
            public bool Accept = true;
            public bool IsReady => Ready;
            public bool IsEditorTest => false;
            public string StatusMessage => "Ready";
            public string RequestId;
            public event Action<string, RewardedEnergyOutcome> Finished;
            public event Action<string> Shown;
            public event Action<string> Closed;
            public bool TryShow(string requestId)
            {
                if (!Accept) return false;
                RequestId = requestId;
                Shown?.Invoke(requestId);
                return true;
            }
            public void Result(string id, RewardedEnergyOutcome result) => Finished?.Invoke(id, result);
            public void Close(string id) => Closed?.Invoke(id);
            public void Dispose() { }
        }

        [Test]
        public void ConfirmedRewardWaitsForCloseAndGrantsOnlyOncePerAttempt()
        {
            var provider = new Provider();
            int grants = 0;
            using (var service = new RewardedReviveService(provider, id => id == "attempt", id => { grants++; return true; }))
            {
                service.BeginAttempt("attempt");
                Assert.That(service.Request(), Is.True);
                string request = provider.RequestId;
                Assert.That(service.Request(), Is.False, "Double taps cannot open a second ad.");
                provider.Result(request, RewardedEnergyOutcome.Rewarded);
                Assert.That(grants, Is.Zero, "A reward callback must not run a countdown behind a native ad.");
                Assert.That(service.IsBusy, Is.True);
                provider.Close(request);
                Assert.That(grants, Is.EqualTo(1));
                Assert.That(service.Used, Is.True);
                provider.Result(request, RewardedEnergyOutcome.Rewarded);
                provider.Close(request);
                Assert.That(grants, Is.EqualTo(1));
                Assert.That(service.Request(), Is.False);
            }
        }

        [Test]
        public void CancelAndFailureLeaveTheAttemptEligibleForAnotherVoluntaryRequest()
        {
            var provider = new Provider();
            int grants = 0;
            using (var service = new RewardedReviveService(provider, id => true, id => { grants++; return true; }))
            {
                service.BeginAttempt("attempt");
                foreach (var outcome in new[] { RewardedEnergyOutcome.Cancelled, RewardedEnergyOutcome.Failed })
                {
                    Assert.That(service.Request(), Is.True);
                    provider.Close(provider.RequestId);
                    provider.Result(provider.RequestId, outcome);
                    Assert.That(grants, Is.Zero);
                    Assert.That(service.Used, Is.False);
                    Assert.That(service.IsBusy, Is.False);
                }
                Assert.That(service.Request(), Is.True);
            }
        }

        [Test]
        public void LateRewardAfterCancellationCanResumeOnlyTheSameCurrentAttempt()
        {
            var provider = new Provider();
            int grants = 0;
            bool eligible = true;
            using (var service = new RewardedReviveService(provider, id => eligible, id => { grants++; return true; }))
            {
                service.BeginAttempt("attempt");
                service.Request();
                string request = provider.RequestId;
                provider.Close(request);
                provider.Result(request, RewardedEnergyOutcome.Cancelled);
                provider.Result(request, RewardedEnergyOutcome.Rewarded);
                Assert.That(grants, Is.EqualTo(1));
                service.BeginAttempt("another");
                service.Request();
                string another = provider.RequestId;
                provider.Close(another);
                provider.Result(another, RewardedEnergyOutcome.Cancelled);
                eligible = false;
                provider.Result(another, RewardedEnergyOutcome.Rewarded);
                Assert.That(grants, Is.EqualTo(1));
            }
        }

        [Test]
        public void ANewRequestInvalidatesTheOldCancelledRequestAndItsLateReward()
        {
            var provider = new Provider();
            int grants = 0;
            using (var service = new RewardedReviveService(provider, id => true, id => { grants++; return true; }))
            {
                service.BeginAttempt("attempt");
                service.Request(); string first = provider.RequestId;
                provider.Close(first); provider.Result(first, RewardedEnergyOutcome.Cancelled);
                Assert.That(service.Request(), Is.True); string second = provider.RequestId;
                provider.Result(first, RewardedEnergyOutcome.Rewarded);
                Assert.That(grants, Is.Zero);
                Assert.That(service.IsBusy, Is.True);
                provider.Result(second, RewardedEnergyOutcome.Rewarded); provider.Close(second);
                Assert.That(grants, Is.EqualTo(1));
            }
        }

        [Test]
        public void InvalidationNewAttemptAndDisposalRejectStaleOrUnknownRewards()
        {
            var provider = new Provider();
            int grants = 0;
            var service = new RewardedReviveService(provider, id => true, id => { grants++; return true; });
            service.BeginAttempt("attempt"); service.Request(); string first = provider.RequestId;
            provider.Result("unknown", RewardedEnergyOutcome.Rewarded);
            service.InvalidateAttempt();
            provider.Result(first, RewardedEnergyOutcome.Rewarded); provider.Close(first);
            service.BeginAttempt("second"); service.Request(); string second = provider.RequestId;
            service.BeginAttempt("third");
            provider.Result(second, RewardedEnergyOutcome.Rewarded); provider.Close(second);
            service.Request(); string third = provider.RequestId;
            service.Dispose();
            provider.Result(third, RewardedEnergyOutcome.Rewarded); provider.Close(third);
            Assert.That(grants, Is.Zero);
        }

        [Test]
        public void UnavailableOrRejectedAdsNeverConsumeReviveOrEmitExposure()
        {
            var provider = new Provider { Ready = false };
            int grants = 0, shown = 0;
            using (var service = new RewardedReviveService(provider, id => true, id => { grants++; return true; }))
            {
                service.FullScreenShown += () => shown++;
                service.BeginAttempt("attempt");
                Assert.That(service.Request(), Is.False);
                provider.Ready = true; provider.Accept = false;
                Assert.That(service.Request(), Is.False);
                Assert.That(service.Used, Is.False);
                Assert.That(grants, Is.Zero);
                Assert.That(shown, Is.Zero);
            }
        }

        [TestCase(4)]
        [TestCase(28)]
        [TestCase(120)]
        public void PlacementPreservesLengthAndLeavesTwoSafeForwardMoves(int length)
        {
            var grid = new GridManager(12, 16);
            var snake = new SnakeController(grid, length);
            snake.QueueDirection(Vector2Int.up);
            var blocked = new HashSet<Vector2Int>();
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++) blocked.Add(new Vector2Int(x, y));
            Assert.That(snake.TryRevive(blocked, out var safety), Is.True);
            foreach (var cell in safety) blocked.Remove(cell);
            Assert.That(snake.Length, Is.EqualTo(length));
            var seen = new HashSet<Vector2Int>();
            for (int i = 0; i < snake.Cells.Count; i++)
            {
                Assert.That(grid.Contains(snake.Cells[i]), Is.True);
                Assert.That(seen.Add(snake.Cells[i]), Is.True);
                if (i > 0) Assert.That((snake.Cells[i] - snake.Cells[i - 1]).sqrMagnitude, Is.EqualTo(1));
            }
            Assert.That(snake.PlannedDirection, Is.EqualTo(snake.Direction));
            Assert.That(snake.TryStep(true, false, out var firstReason, blocked), Is.True, firstReason);
            Assert.That(snake.TryStep(true, false, out var secondReason, blocked), Is.True, secondReason);
        }

        [Test]
        public void NearFullPlacementKeepsRoomForTwoMovesAndTinyImpossibleGridIsUntouched()
        {
            var snake = new SnakeController(new GridManager(12, 16), 191);
            Assert.That(snake.TryRevive(null, out var safety), Is.True);
            Assert.That(snake.Length, Is.EqualTo(190));
            Assert.That(snake.TryStep(false, false, out var reason), Is.True, reason);
            Assert.That(snake.TryStep(false, false, out reason), Is.True, reason);
            var tiny = new SnakeController(new GridManager(2, 2), 2);
            var original = new List<Vector2Int>(tiny.Cells);
            Assert.That(tiny.TryRevive(null, out safety), Is.False);
            Assert.That(tiny.Cells, Is.EqualTo(original));
        }
    }
}
