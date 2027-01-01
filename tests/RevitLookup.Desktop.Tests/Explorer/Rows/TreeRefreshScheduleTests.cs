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
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector;

namespace RevitLookup.Desktop.Tests.Explorer.Rows;

internal sealed class TreeRefreshScheduleTests
{
    [Test]
    public async Task Report_ChangesDuringUpdate_StartsOneUpdateAfterDelay()
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var update = new TaskCompletionSource();
        var updateCount = 0;
        using var schedule = new TreeRefreshSchedule(timeProvider, () =>
        {
            updateCount++;

            return update.Task;
        });

        // Act
        schedule.Report();
        var firstCount = updateCount;
        schedule.Report();
        schedule.Report();
        update.SetResult();
        timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        var countBeforeDelay = updateCount;
        timeProvider.Advance(TimeSpan.FromMilliseconds(1));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstCount).IsEqualTo(1).Because("a person sees the first change at once");
            await Assert.That(countBeforeDelay).IsEqualTo(1);
            await Assert.That(updateCount).IsEqualTo(2);
        }
    }
}
