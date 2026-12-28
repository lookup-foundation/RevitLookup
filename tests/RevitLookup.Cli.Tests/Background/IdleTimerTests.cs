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
using RevitLookup.Cli.Background;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class IdleTimerTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task Elapsed_WithoutConnection_IsCanceledAfterFiveMinutes()
    {
        // Arrange
        using var timer = new IdleTimer(_timeProvider);

        // Act
        _timeProvider.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromTicks(1));
        var isElapsedEarly = timer.Elapsed.IsCancellationRequested;
        _timeProvider.Advance(TimeSpan.FromTicks(1));

        // Assert
        await Assert.That(isElapsedEarly).IsFalse();
        await Assert.That(timer.Elapsed.IsCancellationRequested).IsTrue();
    }

    [Test]
    public async Task RemoveConnection_LastConnection_StartsTimeout()
    {
        // Arrange
        using var timer = new IdleTimer(_timeProvider);
        timer.AddConnection();
        timer.AddConnection();

        // Act
        timer.RemoveConnection();
        _timeProvider.Advance(TimeSpan.FromMinutes(5));
        var isElapsedWithConnection = timer.Elapsed.IsCancellationRequested;

        timer.RemoveConnection();
        _timeProvider.Advance(TimeSpan.FromMinutes(5));

        // Assert
        await Assert.That(isElapsedWithConnection).IsFalse();
        await Assert.That(timer.Elapsed.IsCancellationRequested).IsTrue();
    }
}
