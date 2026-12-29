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
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Threading;

namespace RevitLookup.Playground.Revit.Tests.Sessions;

internal sealed class RevitThreadTests : IDisposable
{
    private readonly RevitQueue _queue;
    private readonly EmulatedRevit _revit;
    private readonly FakeTimeProvider _timeProvider = new();

    public RevitThreadTests()
    {
        _revit = new EmulatedRevit(2027, ModelSize.Empty, _timeProvider);
        _queue = new RevitQueue(new RevitThread(_revit, _timeProvider), _timeProvider);
    }

    [Test]
    [Arguments(1)]
    [Arguments(900)]
    public async Task TryPost_Delay_StartsAfterDelay(int milliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        _revit.Delay = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        var request = _queue.RunAsync(static () => "Wall", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromMilliseconds(milliseconds) - TimeSpan.FromTicks(1));
        var isCompletedBeforeDelay = request.IsCompleted;
        _timeProvider.Advance(TimeSpan.FromTicks(1));

        // Assert
        await Assert.That(await request).IsEqualTo("Wall");
        await Assert.That(isCompletedBeforeDelay).IsFalse();
    }

    [Test]
    public async Task TryPost_NoDelay_StartsWithoutClock(CancellationToken cancellationToken)
    {
        // Act
        var result = await _queue.RunAsync(static () => "Wall", cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo("Wall");
    }

    [Test]
    public async Task TryPost_CanceledSlowMember_BlocksNextRequestUntilItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var memberEnd = new ManualResetEventSlim();
        var memberStart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var slowRequest = _queue.RunAsync(ReadSlowMember, cancellation.Token);
        await memberStart.Task.WaitAsync(cancellationToken);
        var nextRequest = _queue.RunAsync(static () => "Door", cancellationToken);
        await cancellation.CancelAsync();
        var isCompletedBeforeEnd = nextRequest.IsCompleted;
        memberEnd.Set();

        // Assert
        await Assert.That(await nextRequest).IsEqualTo("Door");
        await Assert.That(async () => await slowRequest).Throws<OperationCanceledException>();
        await Assert.That(isCompletedBeforeEnd).IsFalse();

        string ReadSlowMember()
        {
            memberStart.SetResult();
            memberEnd.Wait(cancellationToken);

            return "Wall";
        }
    }

    [Test]
    public async Task TryPost_RequestAfterEndOfFirst_WaitsForNextDelay(CancellationToken cancellationToken)
    {
        // Arrange
        _revit.Delay = TimeSpan.FromSeconds(1);
        var firstRequest = _queue.RunAsync(static () => "Wall", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        await firstRequest;

        // Act
        var secondRequest = _queue.RunAsync(static () => "Door", cancellationToken);

        // Assert
        await Assert.That(secondRequest.IsCompleted).IsFalse();
        await AdvanceUntilCompletedAsync(secondRequest, cancellationToken);
        await Assert.That(await secondRequest).IsEqualTo("Door");
    }

    [Test]
    [Arguments(true, WaitReason.DialogOpen)]
    [Arguments(false, WaitReason.CommandActive)]
    public async Task GetWaitReason_RevitBlockedLongerThanLimit_FailsRequestWithReason(bool isDialogOpen, WaitReason expectedReason, CancellationToken cancellationToken)
    {
        // Arrange
        _revit.IsDialogOpen = isDialogOpen;
        _revit.IsCommandActive = !isDialogOpen;

        // Act
        var request = _queue.RunAsync(static () => "Wall", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(30));

        // Assert
        var exception = await Assert.That(async () => await request).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new RequestTimeoutError { WaitReason = expectedReason });
    }

    [Test]
    public async Task TryPost_DialogCloses_StartsRequest(CancellationToken cancellationToken)
    {
        // Arrange
        _revit.IsDialogOpen = true;

        // Act
        var request = _queue.RunAsync(static () => "Wall", cancellationToken);
        var isCompletedBeforeClose = request.IsCompleted;
        _revit.IsDialogOpen = false;

        // Assert
        await Assert.That(await request).IsEqualTo("Wall");
        await Assert.That(isCompletedBeforeClose).IsFalse();
    }

    [Test]
    public async Task TryPost_DialogOpensDuringDelay_WaitsForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        _revit.Delay = TimeSpan.FromMilliseconds(100);
        var request = _queue.RunAsync(static () => "Wall", cancellationToken);

        // Act
        _revit.IsDialogOpen = true;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(100));
        var isCompletedBeforeClose = request.IsCompleted;
        _revit.IsDialogOpen = false;

        // Assert
        await Assert.That(await request).IsEqualTo("Wall");
        await Assert.That(isCompletedBeforeClose).IsFalse();
    }

    [Test]
    public async Task TryPost_CanceledWaitingRequests_LeaveQueueAtOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        _revit.Delay = TimeSpan.FromMilliseconds(100);
        var canceledRequests = Enumerable.Range(0, 10).Select(_ => _queue.RunAsync(static () => "Wall", cancellation.Token)).ToArray();

        // Act
        await cancellation.CancelAsync();
        await Assert.That(async () => await Task.WhenAll(canceledRequests)).Throws<OperationCanceledException>();
        var nextRequest = _queue.RunAsync(static () => "Door", cancellationToken);
        _timeProvider.Advance(TimeSpan.FromMilliseconds(100));

        // Assert
        await Assert.That(await nextRequest).IsEqualTo("Door");
        await Assert.That(canceledRequests).All(request => request.IsCanceled);
    }

    public void Dispose()
    {
        _queue.Dispose();
    }

    private async Task AdvanceUntilCompletedAsync(Task request, CancellationToken cancellationToken)
    {
        while (!request.IsCompleted)
        {
            _timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }
}
