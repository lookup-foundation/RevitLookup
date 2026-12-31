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

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Tests.Threading;

internal sealed class RevitQueueExtensionsTests
{
    private readonly FakeRevitThread _revitThread = new();
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task RunWhenReadyAsync_FailedStep_RunsOnce()
    {
        // Arrange
        using var queue = new RevitQueue(_revitThread, _timeProvider);
        var runCount = 0;

        // Act
        var request = queue.RunWhenReadyAsync(CreateSteps, NullLogger.Instance);
        _revitThread.RunAll();
        await request;

        // Assert
        await Assert.That(runCount).IsEqualTo(1);

        IEnumerable<object?> CreateSteps()
        {
            yield return null;
            runCount++;

            throw new ContractException(new NotFoundError { MissingPart = "Mark" });
        }
    }

    [Test]
    public async Task RunWhenReadyAsync_DisposedQueue_CompletesWithoutRun()
    {
        // Arrange
        var queue = new RevitQueue(_revitThread, _timeProvider);
        var runCount = 0;

        // Act
        var request = queue.RunWhenReadyAsync(CreateSteps, NullLogger.Instance);
        queue.Dispose();
        _revitThread.RunAll();
        await request;

        // Assert
        await Assert.That(runCount).IsEqualTo(0);

        IEnumerable<object?> CreateSteps()
        {
            runCount++;

            yield return runCount;
        }
    }
}
