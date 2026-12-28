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
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Tests.Sessions;

internal sealed class RequestQueueTests
{
    private readonly EmulatedRevit _revit = new(2027, ModelSize.Empty);
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(ResponseDelay.Short, 100)]
    [Arguments(ResponseDelay.Long, 1000)]
    public async Task Run_Delay_CompletesAfterDelay(ResponseDelay delay, int milliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        _revit.Delay = delay;

        // Act
        var request = queue.RunAsync(static () => 1, cancellationToken);
        _timeProvider.Advance(TimeSpan.FromMilliseconds(milliseconds - 1));
        var isCompletedBeforeDelay = request.IsCompleted;
        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));

        // Assert
        await Assert.That(await request).IsEqualTo(1);
        await Assert.That(isCompletedBeforeDelay).IsFalse();
    }

    [Test]
    public async Task Run_NoDelay_CompletesAtOnce(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);

        // Act
        var request = queue.RunAsync(static () => 1, cancellationToken);

        // Assert
        await Assert.That(request.IsCompletedSuccessfully).IsTrue();
    }

    [Test]
    public async Task Run_CanceledSlowMember_BlocksNextRequestUntilItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var slowRequest = queue.RunAsync(static () => 1, static _ => TimeSpan.FromSeconds(10), cancellation.Token);
        var nextRequest = queue.RunAsync(static () => 2, cancellationToken);
        await cancellation.CancelAsync();
        _timeProvider.Advance(TimeSpan.FromSeconds(9));
        var isCompletedBeforeEnd = nextRequest.IsCompleted;
        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        // Assert
        await Assert.That(await nextRequest).IsEqualTo(2);
        await Assert.That(await slowRequest).IsEqualTo(1);
        await Assert.That(isCompletedBeforeEnd).IsFalse();
    }

    [Test]
    public async Task Run_SecondRequest_WaitsForFirst(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        _revit.Delay = ResponseDelay.Long;

        // Act
        var firstRequest = queue.RunAsync(static () => 1, cancellationToken);
        var secondRequest = queue.RunAsync(static () => 2, cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        await firstRequest;

        // Assert
        await Assert.That(secondRequest.IsCompleted).IsFalse();
    }

    [Test]
    [Arguments(true, WaitReason.DialogOpen)]
    [Arguments(false, WaitReason.CommandActive)]
    public async Task Run_RevitBlockedLongerThanLimit_FailsWithReason(bool isDialogOpen, WaitReason expectedReason, CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        _revit.IsDialogOpen = isDialogOpen;
        _revit.IsCommandActive = !isDialogOpen;

        // Act
        var request = queue.RunAsync(static () => 1, cancellationToken);
        _timeProvider.Advance(RequestQueue.TimeLimit);

        // Assert
        var exception = await Assert.That(async () => await request).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new RequestTimeoutError { WaitReason = expectedReason });
    }

    [Test]
    public async Task Run_DialogCloses_Completes(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        _revit.IsDialogOpen = true;

        // Act
        var request = queue.RunAsync(static () => 1, cancellationToken);
        var isCompletedBeforeClose = request.IsCompleted;
        _revit.IsDialogOpen = false;

        // Assert
        await Assert.That(await request).IsEqualTo(1);
        await Assert.That(isCompletedBeforeClose).IsFalse();
    }

    [Test]
    public async Task Run_CanceledWaitingRequests_LeaveQueueAtOnce(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        using var cancellation = new CancellationTokenSource();
        _revit.Delay = ResponseDelay.Long;
        var canceledRequests = Enumerable.Range(0, 10).Select(_ => queue.RunAsync(static () => 1, cancellation.Token)).ToArray();

        // Act
        await cancellation.CancelAsync();
        await Assert.That(async () => await Task.WhenAll(canceledRequests)).Throws<OperationCanceledException>();
        var nextRequest = queue.RunAsync(static () => 2, cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        // Assert
        await Assert.That(await nextRequest).IsEqualTo(2);
        await Assert.That(canceledRequests).All(request => request.IsCanceled);
    }

    [Test]
    public async Task Run_Canceled_GivesTurnToNextRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var queue = new RequestQueue(_revit, _timeProvider);
        using var cancellation = new CancellationTokenSource();
        _revit.Delay = ResponseDelay.Long;

        // Act
        var canceledRequest = queue.RunAsync(static () => 1, cancellation.Token);
        await cancellation.CancelAsync();
        await Assert.That(async () => await canceledRequest).Throws<OperationCanceledException>();
        _revit.Delay = ResponseDelay.None;

        // Assert
        await Assert.That(await queue.RunAsync(static () => 2, cancellationToken)).IsEqualTo(2);
    }
}
