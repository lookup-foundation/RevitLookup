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

using Nice3point.Revit.Toolkit;
using Nice3point.TUnit.Revit;
using RevitLookup.Backend.Threading;
using RevitLookup.Threading;

namespace RevitLookup.Descriptors.Tests.Threading;

internal sealed class RevitThreadTests : RevitApiUiTest
{
    [Test]
    public async Task RunAsync_FromThreadPool_CallsRevitOnItsThread(CancellationToken cancellationToken)
    {
        // Arrange
        var revitThreadId = Environment.CurrentManagedThreadId;
        using var queue = new RevitQueue(new RevitThread(UiApplication.MainWindowHandle), TimeProvider.System);

        // Act
        var result = await Task.Run(() => queue.RunAsync(static () => new StepContext(Environment.CurrentManagedThreadId, RevitContext.IsRevitInApiMode), cancellationToken), cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new StepContext(revitThreadId, IsRevitInApiMode: true));
    }

    private sealed record StepContext(int ThreadId, bool IsRevitInApiMode);
}
