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

using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class RequestCancellationTests
{
    [Test]
    public async Task Restart_ActiveRequest_CancelsOnlyThisRequest()
    {
        // Arrange
        using var cancellation = new RequestCancellation();
        var activeToken = cancellation.Token;

        // Act
        cancellation.Restart();

        // Assert
        await Assert.That(activeToken.IsCancellationRequested).IsTrue();
        await Assert.That(cancellation.Token.IsCancellationRequested).IsFalse();
    }

    [Test]
    public async Task Dispose_RequestAfterDisposal_IsCanceled()
    {
        // Arrange
        var cancellation = new RequestCancellation();

        // Act
        cancellation.Dispose();
        var request = Task.Delay(Timeout.InfiniteTimeSpan, cancellation.Token);

        // Assert
        await Assert.That(request.IsCanceled).IsTrue();
    }
}
