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
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sessions;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ContentThrottleTests
{
    private static readonly TimeSpan Millisecond = TimeSpan.FromMilliseconds(1);
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly ContentThrottle _throttle;
    private int _updateCount;

    public ContentThrottleTests()
    {
        _throttle = new ContentThrottle(_timeProvider, () => _updateCount++);
    }

    [Test]
    public async Task Report_CompleteContent_UpdatesOnce()
    {
        // Act
        _throttle.Start();
        Advance(Millisecond);
        var countBeforeResponse = _updateCount;
        _throttle.Report(isComplete: true);
        var countAfterResponse = _updateCount;
        Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countBeforeResponse).IsEqualTo(0);
            await Assert.That(countAfterResponse).IsEqualTo(1);
            await Assert.That(_updateCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Report_IncompleteContent_UpdatesOnceInDelay()
    {
        // Act
        _throttle.Start();
        var times = new List<int>();

        for (var time = 0; time < 700; time++)
        {
            var previousCount = _updateCount;
            _throttle.Report(isComplete: false);
            Advance(Millisecond);

            if (_updateCount > previousCount)
            {
                times.Add(time + 1);
            }
        }

        // Assert
        await Assert.That(times).IsEquivalentTo([300, 600]);
    }

    [Test]
    public async Task SkipInterval_UpdateWithoutContent_ShowsNextContentAtOnce()
    {
        // Arrange
        _throttle.Start();
        Advance(InspectorViewModel.ReplacementDelay);

        // Act
        _throttle.SkipInterval();
        _throttle.Report(isComplete: false);
        var countAfterFirstContent = _updateCount;
        _throttle.Report(isComplete: true);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countAfterFirstContent).IsEqualTo(2);
            await Assert.That(_updateCount).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Start_ActiveReplacement_ContinuesItsDelay()
    {
        // Act
        _throttle.Start();
        Advance(InspectorViewModel.ReplacementDelay - Millisecond);
        _throttle.Start();
        Advance(Millisecond);

        // Assert
        await Assert.That(_updateCount).IsEqualTo(1);
    }

    [Test]
    public async Task Stop_ActiveReplacement_CancelsUpdate()
    {
        // Act
        _throttle.Start();
        _throttle.Stop();
        Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        await Assert.That(_updateCount).IsEqualTo(0);
    }

    private void Advance(TimeSpan time)
    {
        _timeProvider.Advance(time);
        ConnectedDesktop.Settle();
    }
}
