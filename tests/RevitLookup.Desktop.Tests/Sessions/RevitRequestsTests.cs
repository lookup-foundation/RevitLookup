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

using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class RevitRequestsTests
{
    [Test]
    public async Task SendAsync_ClosedConnectionAfterCancellation_IsCanceled()
    {
        // Arrange
        var session = new RevitSession(new ImmediateSynchronizationContext());
        session.UpdateState(new SessionState { Documents = [], BackgroundColor = "#FFFFFF" });
        using var requests = new RevitRequests(session);
        using var cancellation = new CancellationTokenSource();
        var response = new TaskCompletionSource<bool>();
        var request = requests.SendAsync(_ => response.Task, cancellation.Token);

        // Act
        await cancellation.CancelAsync();
        response.SetException(new ConnectionLostException());
        await ((Task)request).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

        // Assert
        await Assert.That(request.IsCanceled).IsTrue();
    }
}
