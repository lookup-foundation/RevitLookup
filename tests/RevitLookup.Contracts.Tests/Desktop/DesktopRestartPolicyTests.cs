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
using RevitLookup.Contracts.Desktop;
using TUnit.Assertions.Enums;

namespace RevitLookup.Contracts.Tests.Desktop;

internal sealed class DesktopRestartPolicyTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    [Arguments(0, 0, true)]
    [Arguments(150, 150, true)]
    [Arguments(150, 151, false)]
    [Arguments(301, 0, false)]
    public async Task RecordFailure_ThirdFailure_ReturnsTrueWithinFiveMinutes(int secondsToSecondFailure, int secondsToThirdFailure, bool expectedResult)
    {
        // Arrange
        var policy = new DesktopRestartPolicy(_timeProvider);

        // Act
        var first = policy.RecordFailure();
        _timeProvider.Advance(TimeSpan.FromSeconds(secondsToSecondFailure));
        var second = policy.RecordFailure();
        _timeProvider.Advance(TimeSpan.FromSeconds(secondsToThirdFailure));
        var third = policy.RecordFailure();

        // Assert
        await Assert.That((first, second, third)).IsEqualTo((false, false, expectedResult));
    }

    [Test]
    public async Task RecordFailure_AfterLimit_StartsFromZero()
    {
        // Arrange
        var policy = new DesktopRestartPolicy(_timeProvider);

        // Act
        var results = Enumerable.Range(0, 6).Select(_ => policy.RecordFailure()).ToArray();

        // Assert
        await Assert.That(results).IsEquivalentTo([false, false, true, false, false, true], CollectionOrdering.Matching);
    }
}
