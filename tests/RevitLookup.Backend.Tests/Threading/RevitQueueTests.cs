// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Threading;

internal sealed class RevitQueueTests
{
    private readonly FakeRevitThread _revitThread = new();
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(1, 50)]
    [Arguments(20, 2)]
    [Arguments(50, 1)]
    public async Task RunAsync_LongRequest_RunsInTimeSlicesWithinFiftyMilliseconds(int stepMilliseconds, int expectedSteps, CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var steps = new List<int>();
        var timeSlices = new List<(TimeSpan Time, int StepCount)>();

        // Act
        var request = queue.RunAsync(CreateSteps(200, steps, TimeSpan.FromMilliseconds(stepMilliseconds)), cancellationToken);

        while (_revitThread.HasPostedAction)
        {
            var start = _timeProvider.GetTimestamp();
            var completedSteps = steps.Count;
            _revitThread.RunIdle();
            timeSlices.Add((_timeProvider.GetElapsedTime(start), steps.Count - completedSteps));
        }

        // Assert
        await Assert.That(await request).IsEqualTo("200 steps");

        using (Assert.Multiple())
        {
            await Assert.That(timeSlices).All(timeSlice => timeSlice.Time <= TimeSpan.FromMilliseconds(50));
            await Assert.That(timeSlices[0].StepCount).IsEqualTo(expectedSteps);
        }
    }

    [Test]
    public async Task RunAsync_StepLongerThanTimeSlice_EndsTheTimeSliceAfterTheStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var steps = new List<int>();

        // Act
        var request = queue.RunAsync(CreateSteps(2, steps, TimeSpan.FromSeconds(1)), cancellationToken);
        _revitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(steps).Count().IsEqualTo(1);
            await Assert.That(request.IsCompleted).IsFalse();
        }
    }

    [Test]
    public async Task RunAsync_TwoRequests_RunInTheOrderOfTheirArrival(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var visibleSteps = new List<int>();
        var remainingSteps = new List<int>();

        // Act
        var visibleRequest = queue.RunAsync(CreateSteps(60, visibleSteps, TimeSpan.FromMilliseconds(1)), cancellationToken);
        var remainingRequest = queue.RunAsync(CreateSteps(60, remainingSteps, TimeSpan.FromMilliseconds(1)), cancellationToken);
        _revitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(visibleSteps).Count().IsEqualTo(50);
            await Assert.That(remainingSteps).IsEmpty();
        }

        _revitThread.RunAll();
        await Task.WhenAll(visibleRequest, remainingRequest);
        await Assert.That(remainingSteps).Count().IsEqualTo(60);
    }

    [Test]
    public async Task RunFirstAsync_StartedAndWaitingRequests_RunsBeforeTheirNextStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var startedSteps = new List<int>();
        var waitingSteps = new List<int>();
        var startedRequest = queue.RunAsync(CreateSteps(60, startedSteps, TimeSpan.FromMilliseconds(1)), cancellationToken);
        var waitingRequest = queue.RunAsync(CreateSteps(10, waitingSteps, TimeSpan.FromMilliseconds(1)), cancellationToken);
        _revitThread.RunIdle();

        // Act
        var firstRequest = queue.RunFirstAsync(CreateSteps(50, [], TimeSpan.FromMilliseconds(1)), cancellationToken);
        _revitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await firstRequest).IsEqualTo("50 steps");
            await Assert.That(startedSteps).Count().IsEqualTo(50);
            await Assert.That(waitingSteps).IsEmpty();
        }

        _revitThread.RunAll();
        await Assert.That(await startedRequest).IsEqualTo("60 steps");
        await Assert.That(await waitingRequest).IsEqualTo("10 steps");
    }

    [Test]
    public async Task RunAsync_CanceledWaitingRequests_LeaveTheQueueImmediately(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var canceledSteps = new List<int>();
        var canceledRequests = Enumerable.Range(0, 10).Select(_ => queue.RunAsync(CreateSteps(50, canceledSteps, TimeSpan.FromMilliseconds(1)), cancellation.Token)).ToArray();
        var nextRequest = queue.RunAsync(static () => "Next", cancellationToken);

        // Act
        await cancellation.CancelAsync();
        _revitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await nextRequest).IsEqualTo("Next");
            await Assert.That(canceledSteps).IsEmpty();
            await Assert.That(async () => await Task.WhenAll(canceledRequests)).Throws<OperationCanceledException>();
        }
    }

    [Test]
    public async Task RunAsync_CanceledBetweenTimeSlices_RunsNoFurtherStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var steps = new List<int>();

        // Act
        var request = queue.RunAsync(CreateSteps(200, steps, TimeSpan.FromMilliseconds(1)), cancellation.Token);
        _revitThread.RunIdle();
        await cancellation.CancelAsync();
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await request).Throws<OperationCanceledException>();

        using (Assert.Multiple())
        {
            await Assert.That(steps).Count().IsEqualTo(50);
            await Assert.That(_revitThread.HasPostedAction).IsFalse();
        }
    }

    [Test]
    public async Task RunAsync_CanceledDuringStep_RunsNoFurtherStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var stepCount = 0;

        // Act
        var request = queue.RunAsync(CancelInFirstStep(), cancellation.Token);
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await request).Throws<OperationCanceledException>();
        await Assert.That(stepCount).IsEqualTo(1);
        return;

        IEnumerable<string?> CancelInFirstStep()
        {
            stepCount++;
            cancellation.Cancel();
            yield return null;

            stepCount++;
            yield return "Completed";
        }
    }

    [Test]
    public async Task RunAsync_CanceledBetweenTimeSlices_EndsItsStepsOnRevitThread(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var isEnded = false;

        // Act
        var request = queue.RunAsync(RunUntilCancellation(), cancellation.Token);
        _revitThread.RunIdle();
        await cancellation.CancelAsync();
        var isEndedByClient = isEnded;
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await request).Throws<OperationCanceledException>();

        using (Assert.Multiple())
        {
            await Assert.That(isEndedByClient).IsFalse();
            await Assert.That(isEnded).IsTrue();
        }

        return;

        IEnumerable<string?> RunUntilCancellation()
        {
            try
            {
                while (true)
                {
                    _timeProvider.Advance(TimeSpan.FromSeconds(1));
                    yield return null;
                }
            }
            finally
            {
                isEnded = true;
            }
        }
    }

    [Test]
    public async Task RunAsync_CanceledRequest_DoesNotBlockTheNextRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var canceledRequest = queue.RunAsync(CreateSteps(200, [], TimeSpan.FromMilliseconds(1)), cancellation.Token);
        var nextRequest = queue.RunAsync(static () => "Next", cancellationToken);
        await cancellation.CancelAsync();
        _revitThread.RunIdle();

        // Assert
        await Assert.That(await nextRequest).IsEqualTo("Next");
        await Assert.That(async () => await canceledRequest).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task RunAsync_FailedStep_FailsOnlyItsRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);

        // Act
        var failedRequest = queue.RunAsync<string>(static () => throw new InvalidOperationException("The object is not valid."), cancellationToken);
        var nextRequest = queue.RunAsync(static () => "Next", cancellationToken);
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await failedRequest).Throws<InvalidOperationException>().WithMessage("The object is not valid.");
        await Assert.That(await nextRequest).IsEqualTo("Next");
    }

    [Test]
    [Arguments(WaitReason.DialogOpen)]
    [Arguments(WaitReason.CommandActive)]
    public async Task WaitReason_BlockedRevit_NamesTheReasonAfterOneSecond(WaitReason waitReason, CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var reasons = new List<WaitReason?>();
        queue.WaitReasonChanged += (_, _) => reasons.Add(queue.WaitReason);
        _revitThread.WaitReason = waitReason;

        // Act
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromMilliseconds(999));
        var earlyReason = queue.WaitReason;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        _revitThread.RunIdle();

        // Assert
        await Assert.That(await request).IsEqualTo("Value");

        using (Assert.Multiple())
        {
            await Assert.That(earlyReason).IsNull();
            await Assert.That(reasons).IsEquivalentTo([waitReason, (WaitReason?)null], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task WaitReason_RequestStartedDuringCheck_IsNull(CancellationToken cancellationToken)
    {
        // Arrange
        FakeRevitThread? revitThread = null;
        revitThread = new FakeRevitThread { CheckingWaitReason = () => revitThread!.RunIdle() };
        using var queue = new RevitQueue(revitThread, _timeProvider);
        var reasons = new List<WaitReason?>();
        queue.WaitReasonChanged += (_, _) => reasons.Add(queue.WaitReason);

        // Act
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await request).IsEqualTo("Value");
            await Assert.That(reasons).IsEmpty().Because("Revit already runs the requests again");
        }
    }

    [Test]
    [Arguments(WaitReason.DialogOpen)]
    [Arguments(WaitReason.CommandActive)]
    public async Task RunAsync_BlockedRevit_FailsWithTheReasonAfterThirtySeconds(WaitReason waitReason, CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        _revitThread.WaitReason = waitReason;

        // Act
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(29));
        var isCompletedEarly = request.IsCompleted;
        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        // Assert
        var exception = await Assert.That(async () => await request).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(isCompletedEarly).IsFalse();
            await Assert.That(exception!.Error).IsEqualTo(new RequestTimeoutError { WaitReason = waitReason });
        }
    }

    [Test]
    [Arguments(WaitReason.CommandActive, WaitReason.ScriptActive)]
    [Arguments(WaitReason.DialogOpen, WaitReason.DialogOpen)]
    public async Task RunScriptAsync_LongScript_FailsWaitingRequestWithReason(WaitReason threadReason, WaitReason expectedReason, CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var reasons = new List<WaitReason?>();
        queue.WaitReasonChanged += (_, _) => reasons.Add(queue.WaitReason);
        _revitThread.WaitReason = threadReason;
        Task<string>? expiredRequest = null;
        Task<string>? laterRequest = null;

        // Act
        var script = queue.RunScriptAsync(RunScript(), cancellationToken);
        _revitThread.RunAll();

        // Assert
        var exception = await Assert.That(async () => await expiredRequest!).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new RequestTimeoutError { WaitReason = expectedReason });
            await Assert.That(await script).IsEqualTo("Script").Because("the time limit is only for the start of a step");
            await Assert.That(await laterRequest!).IsEqualTo("Later");
            await Assert.That(reasons).IsEquivalentTo([expectedReason, (WaitReason?)null], CollectionOrdering.Matching);
        }

        IEnumerable<string> RunScript()
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            expiredRequest = queue.RunAsync(static () => "Expired", cancellationToken);
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            laterRequest = queue.RunAsync(static () => "Later", cancellationToken);
            _timeProvider.Advance(TimeSpan.FromSeconds(29));

            yield return "Script";
        }
    }

    [Test]
    public async Task RunAsync_DialogDuringStep_FailsWaitingRequestWithReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        WaitReason? reasonOfDialog = null;
        WaitReason? reasonAfterDialog = null;
        Task<string>? expiredRequest = null;
        Task<string>? laterRequest = null;

        // Act
        var request = queue.RunAsync(ShowDialog(), cancellationToken);
        _revitThread.RunAll();

        // Assert
        var exception = await Assert.That(async () => await expiredRequest!).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new RequestTimeoutError { WaitReason = WaitReason.DialogOpen });
            await Assert.That(await request).IsEqualTo("Deleted");
            await Assert.That(await laterRequest!).IsEqualTo("Later");
            await Assert.That(reasonOfDialog).IsEqualTo(WaitReason.DialogOpen);
            await Assert.That(reasonAfterDialog).IsNull();
        }

        return;

        IEnumerable<string> ShowDialog()
        {
            _revitThread.WaitReason = WaitReason.DialogOpen;
            expiredRequest = queue.RunAsync(static () => "Expired", cancellationToken);
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            reasonOfDialog = queue.WaitReason;
            laterRequest = queue.RunAsync(static () => "Later", cancellationToken);
            _timeProvider.Advance(TimeSpan.FromSeconds(29));

            _revitThread.WaitReason = WaitReason.CommandActive;
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            reasonAfterDialog = queue.WaitReason;

            yield return "Deleted";
        }
    }

    [Test]
    public async Task RunAsync_LongStepWithoutDialog_DelaysWaitingRequestWithoutReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var reasons = new List<WaitReason?>();
        queue.WaitReasonChanged += (_, _) => reasons.Add(queue.WaitReason);
        Task<string>? waitingRequest = null;

        // Act
        var request = queue.RunAsync(ReadSlowMember(), cancellationToken);
        _revitThread.RunAll();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await request).IsEqualTo("Volume");
            await Assert.That(await waitingRequest!).IsEqualTo("Waiting");
            await Assert.That(reasons).IsEmpty();
        }

        return;

        IEnumerable<string> ReadSlowMember()
        {
            waitingRequest = queue.RunAsync(static () => "Waiting", cancellationToken);
            _timeProvider.Advance(TimeSpan.FromSeconds(31));

            yield return "Volume";
        }
    }

    [Test]
    public async Task RunScriptAsync_NoOtherRequest_HasNoReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        WaitReason? waitReason = null;

        // Act
        var script = queue.RunScriptAsync(RunScript(), cancellationToken);
        _revitThread.RunAll();

        // Assert
        await Assert.That(await script).IsEqualTo("Script");
        await Assert.That(waitReason).IsNull();

        IEnumerable<string> RunScript()
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(30));
            waitReason = queue.WaitReason;

            yield return "Script";
        }
    }

    [Test]
    public async Task WaitReason_ClosedDialogAfterTimeout_IsNull(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        _revitThread.WaitReason = WaitReason.DialogOpen;

        // Act
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(30));
        var blockedReason = queue.WaitReason;
        _revitThread.RunIdle();

        // Assert
        await Assert.That(async () => await request).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(blockedReason).IsEqualTo(WaitReason.DialogOpen);
            await Assert.That(queue.WaitReason).IsNull();
        }
    }

    [Test]
    public async Task RunAsync_RequestLongerThanTimeout_CompletesWhileRevitRunsTimeSlices(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);

        // Act
        var request = queue.RunAsync(CreateSteps(100, [], TimeSpan.FromSeconds(1)), cancellationToken);
        _revitThread.RunAll();

        // Assert
        await Assert.That(await request).IsEqualTo("100 steps");
        await Assert.That(queue.WaitReason).IsNull();
    }

    [Test]
    public async Task RunAsync_RefusedEvent_PostsTheTimeSliceAgain(CancellationToken cancellationToken)
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        _revitThread.IsRefusing = true;

        // Act
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        _revitThread.IsRefusing = false;
        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        _revitThread.RunIdle();

        // Assert
        await Assert.That(await request).IsEqualTo("Value");
    }

    [Test]
    public async Task Dispose_WaitingRequest_CancelsIt(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RevitQueue(_revitThread, _timeProvider);
        var steps = new List<int>();

        // Act
        var request = queue.RunAsync(CreateSteps(1, steps, TimeSpan.Zero), cancellationToken);
        queue.Dispose();
        _revitThread.RunAll();

        // Assert
        await Assert.That(async () => await request).Throws<OperationCanceledException>();
        await Assert.That(async () => await queue.RunAsync(static () => "Value", cancellationToken)).Throws<ObjectDisposedException>();
        await Assert.That(steps).IsEmpty();
    }

    private IEnumerable<string?> CreateSteps(int count, List<int> completedSteps, TimeSpan stepTime)
    {
        for (var i = 1; i <= count; i++)
        {
            _timeProvider.Advance(stepTime);
            completedSteps.Add(i);
            yield return i == count ? $"{count} steps" : null;
        }
    }
}
