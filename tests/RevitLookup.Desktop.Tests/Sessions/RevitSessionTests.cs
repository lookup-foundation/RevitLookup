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

using RevitLookup.Contracts.Selection;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class RevitSessionTests
{
    private readonly RevitSession _session = new();

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task IsSelectionRequested_EventOfRequest_IsTrueOnlyForItsSelection(bool isEventBeforeResponse)
    {
        // Arrange
        var response = new TaskCompletionSource();
        var request = _session.RequestSelectionAsync(() => response.Task);

        // Act
        if (!isEventBeforeResponse)
        {
            response.SetResult();
            await request;
        }

        _session.Update(new SelectionState { ObjectIds = ["1"] });
        var isRequested = _session.IsSelectionRequested;
        _session.Update(new SelectionState { ObjectIds = ["2"] });

        // Assert
        await Assert.That(isRequested).IsTrue();
        await Assert.That(_session.IsSelectionRequested).IsFalse();
        response.TrySetResult();
        await request;
    }

    [Test]
    public async Task IsSelectionRequested_SelectionAfterFailedRequest_IsFalse()
    {
        // Act
        await Assert.That(() => _session.RequestSelectionAsync(static () => Task.FromException(new InvalidOperationException("The document is closed.")))).Throws<InvalidOperationException>();
        _session.Update(new SelectionState { ObjectIds = ["1"] });

        // Assert
        await Assert.That(_session.IsSelectionRequested).IsFalse();
    }
}
