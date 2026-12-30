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
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Tests.Threading;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Sessions;

internal sealed class RevitStateTests
{
    [Test]
    public async Task Changed_UpdateAndWait_ContainsLastDocumentsAndReason(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var revitThread = new FakeRevitThread { WaitReason = WaitReason.DialogOpen };
        using var queue = new RevitQueue(revitThread, timeProvider);
        var state = new RevitState(queue, new SessionState { Documents = [], BackgroundColor = "#FFFFFF" });
        var openState = new SessionState { Documents = [new OpenDocument { Id = "d:1", Name = "Tower.rvt", IsActive = true }], BackgroundColor = "#000000" };
        var states = new List<SessionState>();
        state.Changed += (_, changedState) => states.Add(changedState);

        // Act
        state.Update(openState);
        var request = queue.RunAsync(static () => "Value", cancellationToken);
        timeProvider.Advance(RevitQueue.WaitNoticeTime);
        revitThread.RunIdle();
        await request;

        // Assert
        await Assert.That(states).IsEquivalentTo([openState, openState with { WaitReason = WaitReason.DialogOpen }, openState], CollectionOrdering.Matching);
        await Assert.That(state.Current).IsEqualTo(openState);
    }
}
