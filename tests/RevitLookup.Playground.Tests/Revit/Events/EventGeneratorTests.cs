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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Events;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Events;

internal sealed class EventGeneratorTests
{
    [Test]
    [Arguments(ModelSize.Empty)]
    [Arguments(ModelSize.Medium)]
    public async Task Create_SameProject_ReturnsSameEvents(ModelSize size)
    {
        // Act
        var events = CreateEvents(size);
        var repeatedEvents = CreateEvents(size);

        // Assert
        await Assert.That(events).IsEquivalentTo(repeatedEvents, CollectionOrdering.Matching);
        await Assert.That(events.Distinct().Count()).IsGreaterThan(10);
    }

    private static IReadOnlyList<string> CreateEvents(ModelSize size)
    {
        using var addin = new EmulatedAddin(2027, size, TimeProvider.System, NullLoggerFactory.Instance);
        var generator = new EventGenerator(addin.Revit, addin.Events.ArgumentTypes);
        var names = addin.Events.ArgumentTypes.Keys.ToHashSet();

        return
        [
            .. Enumerable.Range(0, 200)
                .Select(_ => generator.Create(names)!)
                .Select(static randomEvent => $"{randomEvent.Name}, {randomEvent.Values("Path")}, {randomEvent.Values("Position")}, {randomEvent.CalledFrom}")
        ];
    }
}
