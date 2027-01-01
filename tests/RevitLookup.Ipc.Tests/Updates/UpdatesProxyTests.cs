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
using RevitLookup.Ipc.Updates;
using RevitLookup.Testing.Updates;

namespace RevitLookup.Ipc.Tests.Updates;

internal sealed class UpdatesProxyTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task GetState_LaterConnection_ReturnsStateOfBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var updates = new FakeUpdates();
        updates.Report(new UpdateState { Stage = UpdateStage.Available });
        var proxy = new UpdatesProxy(Timeout, _timeProvider);

        // Act
        var state = proxy.GetStateAsync(cancellationToken);
        var isCompletedBefore = state.IsCompleted;
        proxy.Connect(updates);

        // Assert
        await Assert.That(isCompletedBefore).IsFalse();
        await Assert.That((await state).Stage).IsEqualTo(UpdateStage.Available);
    }

    [Test]
    public async Task GetState_WithoutConnection_ThrowsAfterTimeout(CancellationToken cancellationToken)
    {
        // Arrange
        var proxy = new UpdatesProxy(Timeout, _timeProvider);

        // Act
        var state = proxy.GetStateAsync(cancellationToken);
        _timeProvider.Advance(Timeout);

        // Assert
        await Assert.That(async () => await state).Throws<TimeoutException>();
    }

    [Test]
    public async Task Connect_NextBackgroundProcess_RaisesItsEvents()
    {
        // Arrange
        var previousUpdates = new FakeUpdates();
        var nextUpdates = new FakeUpdates();
        var proxy = new UpdatesProxy(Timeout, _timeProvider);
        proxy.Connect(previousUpdates);
        proxy.Disconnect(previousUpdates);
        proxy.Connect(nextUpdates);
        var states = new List<UpdateState>();
        proxy.StateChanged += (_, state) => states.Add(state);
        var available = new UpdateState { Stage = UpdateStage.Available };

        // Act
        previousUpdates.Report(new UpdateState { Stage = UpdateStage.Latest });
        nextUpdates.Report(available);

        // Assert
        await Assert.That(states).IsEquivalentTo([available]);
    }

    [Test]
    public async Task Check_NextBackgroundProcess_ReachesIt(CancellationToken cancellationToken)
    {
        // Arrange
        var previousUpdates = new FakeUpdates();
        var nextUpdates = new FakeUpdates();
        var proxy = new UpdatesProxy(Timeout, _timeProvider);
        proxy.Connect(previousUpdates);
        proxy.Disconnect(previousUpdates);
        proxy.Connect(nextUpdates);

        // Act
        await proxy.CheckAsync(cancellationToken);

        // Assert
        await Assert.That(previousUpdates.Commands).IsEmpty();
        await Assert.That(nextUpdates.Commands).IsEquivalentTo(["Check"]);
    }

    [Test]
    public async Task ReportInstallation_WithoutConnection_ReturnsInstalling(CancellationToken cancellationToken)
    {
        // Arrange
        var proxy = new UpdatesProxy(Timeout, _timeProvider);
        var states = new List<UpdateState>();
        proxy.StateChanged += (_, state) => states.Add(state);

        // Act
        var pendingState = proxy.GetStateAsync(cancellationToken);
        proxy.ReportInstallation();
        proxy.ReportInstallation();

        // Assert
        await Assert.That((await pendingState).Stage).IsEqualTo(UpdateStage.Installing);
        await Assert.That(states).HasSingleItem();
    }

    [Test]
    public async Task Connect_AfterInstallation_ReturnsStateOfNextBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var updates = new FakeUpdates();
        updates.Report(new UpdateState { Stage = UpdateStage.Latest });
        var proxy = new UpdatesProxy(Timeout, _timeProvider);
        proxy.ReportInstallation();

        // Act
        proxy.Connect(updates);

        // Assert
        await Assert.That((await proxy.GetStateAsync(cancellationToken)).Stage).IsEqualTo(UpdateStage.Latest);
    }
}
