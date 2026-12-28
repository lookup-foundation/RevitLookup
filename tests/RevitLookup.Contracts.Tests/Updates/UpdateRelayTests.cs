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
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Contracts.Tests.Updates;

internal sealed class UpdateRelayTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task GetState_LaterConnection_ReturnsStateOfBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        var relay = new UpdateRelay(Timeout, _timeProvider);

        // Act
        var state = relay.GetStateAsync(cancellationToken);
        var isCompletedBefore = state.IsCompleted;
        relay.Connect(update.Service);

        // Assert
        await Assert.That(isCompletedBefore).IsFalse();
        await Assert.That((await state).Stage).IsEqualTo(UpdateStage.Available);
    }

    [Test]
    public async Task GetState_WithoutConnection_ThrowsAfterTimeout(CancellationToken cancellationToken)
    {
        // Arrange
        var relay = new UpdateRelay(Timeout, _timeProvider);

        // Act
        var state = relay.GetStateAsync(cancellationToken);
        _timeProvider.Advance(Timeout);

        // Assert
        await Assert.That(async () => await state).Throws<TimeoutException>();
    }

    [Test]
    public async Task Connect_NextBackgroundProcess_RaisesItsEvents(CancellationToken cancellationToken)
    {
        // Arrange
        await using var previousUpdate = new TestUpdate();
        await using var nextUpdate = new TestUpdate();
        var relay = new UpdateRelay(Timeout, _timeProvider);
        relay.Connect(previousUpdate.Service);
        relay.Disconnect(previousUpdate.Service);
        relay.Connect(nextUpdate.Service);
        var available = new TaskCompletionSource<UpdateState>(TaskCreationOptions.RunContinuationsAsynchronously);
        relay.StateChanged += (_, state) =>
        {
            if (state.Stage is UpdateStage.Available)
            {
                available.TrySetResult(state);
            }
        };

        // Act
        await previousUpdate.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        var isRaisedByPreviousProcess = available.Task.IsCompleted;
        await relay.CheckAsync(cancellationToken);

        // Assert
        await Assert.That(isRaisedByPreviousProcess).IsFalse();
        await Assert.That((await available.Task.WaitAsync(cancellationToken)).Release!.Version).IsEqualTo("2027.1.0");
    }

    [Test]
    public async Task ReportInstallation_WithoutConnection_ReturnsInstalling(CancellationToken cancellationToken)
    {
        // Arrange
        var relay = new UpdateRelay(Timeout, _timeProvider);
        var states = new List<UpdateState>();
        relay.StateChanged += (_, state) => states.Add(state);

        // Act
        var pendingState = relay.GetStateAsync(cancellationToken);
        relay.ReportInstallation();
        relay.ReportInstallation();

        // Assert
        await Assert.That((await pendingState).Stage).IsEqualTo(UpdateStage.Installing);
        await Assert.That(states).HasSingleItem();
    }

    [Test]
    public async Task Connect_AfterInstallation_ReturnsStateOfNextBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        var relay = new UpdateRelay(Timeout, _timeProvider);
        relay.ReportInstallation();

        // Act
        relay.Connect(update.Service);

        // Assert
        await Assert.That((await relay.GetStateAsync(cancellationToken)).Stage).IsEqualTo(UpdateStage.Checking);
    }
}
