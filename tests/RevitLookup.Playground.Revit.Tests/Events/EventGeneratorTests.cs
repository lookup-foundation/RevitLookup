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

using System.Threading.Channels;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Descriptors.Documents;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Events;

internal sealed class EventGeneratorTests
{
    private const int Seed = 1;

    [Test]
    public async Task Create_SameSeed_ReturnsSameEvents()
    {
        // Act
        var events = CreateEvents(Seed);
        var repeatedEvents = CreateEvents(Seed);
        var otherEvents = CreateEvents(seed: 2);

        // Assert
        await Assert.That(repeatedEvents).IsEquivalentTo(events, CollectionOrdering.Matching);
        await Assert.That(otherEvents.SequenceEqual(events)).IsFalse();
    }

    [Test]
    [Arguments(2021, ModelSize.Medium)]
    [Arguments(2022, ModelSize.Medium)]
    [Arguments(2023, ModelSize.Medium)]
    [Arguments(2024, ModelSize.Medium)]
    [Arguments(2025, ModelSize.Medium)]
    [Arguments(2026, ModelSize.Medium)]
    [Arguments(2027, ModelSize.Medium)]
    [Arguments(2027, ModelSize.Empty)]
    public async Task Create_ManyEvents_ReturnsEachEventWithReadableArguments(int revitVersion, ModelSize modelSize, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion, modelSize);
        var events = Channel.CreateUnbounded<RecordedEvent>();
        connection.Client.Events.Raised += (_, recordedEvent) => events.Writer.TryWrite(recordedEvent);
        var names = (await connection.Client.Events.GetNamesAsync(cancellationToken)).Names;
        await connection.Client.Events.SubscribeAsync(new SubscribeRequest { Names = names }, cancellationToken);
        var generator = new EventGenerator(connection.Addin.Revit, connection.Addin.Events.ArgumentTypes, Seed);

        // Act
        const int eventCount = 1_000;
        for (var index = 0; index < eventCount; index++)
        {
            connection.Addin.Events.Raise(generator.Create(connection.Addin.Events.SubscribedNames)!);
        }

        var recordedEvents = await events.Reader.ReadAllAsync(cancellationToken).Take(eventCount).ToArrayAsync(cancellationToken);
        var members = new List<InspectedMember>();
        foreach (var recordedEvent in recordedEvents.DistinctBy(static recordedEvent => recordedEvent.Name))
        {
            members.AddRange(await connection.ReadAsync(recordedEvent.ObjectId, cancellationToken));
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recordedEvents.Select(static recordedEvent => recordedEvent.Name).Distinct()).IsEquivalentTo(names);
            await Assert.That(members.Where(static member => member.State is MemberState.Failed)).IsEmpty();
            await Assert.That(members.Where(static member => member is { ReturnType: "Autodesk.Revit.DB.Document", Value: NullValue })).IsEmpty();
        }
    }

    [Test]
    public async Task Create_FileExported_PathHasExtensionOfFormat()
    {
        // Act
        var fileExported = CreateEvent("Autodesk.Revit.ApplicationServices.Application.FileExported");

        // Assert
        await Assert.That(GetText(fileExported, "Path")).EndsWith($".{GetText(fileExported, "Format")}", StringComparison.OrdinalIgnoreCase);
    }

    [Test]
    public async Task Create_FamilyLoading_PathContainsNameOfFamily()
    {
        // Act
        var familyLoading = CreateEvent("Autodesk.Revit.ApplicationServices.Application.FamilyLoadingIntoDocument");

        // Assert
        await Assert.That(GetText(familyLoading, "FamilyPath")).Contains(GetText(familyLoading, "FamilyName"));
    }

    [Test]
    public async Task Create_DocumentChanged_DescribesTransaction()
    {
        // Act
        var documentChanged = CreateEvent(EmulatedEvent.DocumentChanged);

        // Assert
        var arguments = new DocumentChangedEventArgs { m_proxy = new EventValues(documentChanged.Values) };
        await Assert.That(new DocumentChangedEventArgsDescriptor(arguments).Description!).StartsWith($"{GetText(documentChanged, "GetTransactionNames")}: ");
    }

    [Test]
    public async Task Create_DocumentChanged_ReturnsElementsOfOperation()
    {
        // Act
        var events = CreateEvents(EmulatedEvent.DocumentChanged);
        var deletions = events.Where(static documentChanged => GetText(documentChanged, "GetTransactionNames") == "Delete Selection").ToArray();
        var modifications = events.Except(deletions).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(deletions).IsNotEmpty();
            await Assert.That(deletions).All(static deletion => CountItems(deletion, "GetDeletedElementIds") > 0 && CountItems(deletion, "GetModifiedElementIds") == 0);
            await Assert.That(modifications).IsNotEmpty();
            await Assert.That(modifications).All(static modification => CountItems(modification, "GetDeletedElementIds") == 0 && CountItems(modification, "GetModifiedElementIds") > 0);
        }
    }

    [Test]
    [Arguments("DocumentSaving", true)]
    [Arguments("DocumentOpening", true)]
    [Arguments("ViewPrinting", false)]
    [Arguments("DocumentSaved", false)]
    public async Task Create_EventBeforeOrAfterAction_IsCanceledOnlyIfCancellable(string name, bool isCancellable)
    {
        // Act
        var events = CreateEvents($"Autodesk.Revit.ApplicationServices.Application.{name}");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events).All(randomEvent => randomEvent.Values("Cancellable") is bool value && value == isCancellable);
            await Assert.That(events.Any(static randomEvent => randomEvent.Values("IsCancelled") is true)).IsEqualTo(isCancellable);
        }
    }

    [Test]
    [Arguments("FamilyLoadedIntoDocument", "NewFamilyId")]
    [Arguments("FileImported", "ImportedInstanceId")]
    public async Task Create_EventAfterAction_HasNewElementOnlyAfterSuccess(string name, string memberName)
    {
        // Act
        var events = CreateEvents($"Autodesk.Revit.ApplicationServices.Application.{name}");

        // Assert
        await Assert.That(events).All(randomEvent => randomEvent.Values(memberName) is ElementId == GetText(randomEvent, "Status") is "Succeeded");
    }

    [Test]
    public async Task Create_DocumentPrinted_HasOnlyViewsOfStatus()
    {
        // Act
        var events = CreateEvents("Autodesk.Revit.ApplicationServices.Application.DocumentPrinted");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events).All(static printed => CountItems(printed, "GetPrintedViewElementIds") > 0 == GetText(printed, "Status") is "Succeeded");
            await Assert.That(events).All(static printed => CountItems(printed, "GetFailedViewElementIds") > 0 == GetText(printed, "Status") is "Failed");
        }
    }

    [Test]
    [Arguments("Started", 0)]
    [Arguments("Finished", 100)]
    public async Task Create_ProgressChanged_PositionFollowsStage(string stage, int position)
    {
        // Act
        var events = CreateEvents("Autodesk.Revit.ApplicationServices.Application.ProgressChanged").Where(progress => GetText(progress, "Stage") == stage).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events).IsNotEmpty();
            await Assert.That(events).All(progress => progress.Values("Position") is int value && value == position);
        }
    }

    [Test]
    public async Task Create_ClosedDocument_ReturnsOnlyEventsOfApplication()
    {
        // Arrange
        using var addin = CreateAddin();
        var generator = new EventGenerator(addin.Revit, addin.Events.ArgumentTypes, Seed);
        addin.Revit.CloseDocument(addin.Revit.Session.ActiveDocument!);

        // Act
        var names = Enumerable.Range(0, 1_000).Select(_ => generator.Create(addin.Events.ArgumentTypes.Keys.ToHashSet())!.Name).ToHashSet();
        var documentEvent = generator.Create(new HashSet<string> { EmulatedEvent.DocumentChanged });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).Contains("Autodesk.Revit.UI.UIApplication.Idling");
            await Assert.That(names).DoesNotContain("Autodesk.Revit.ApplicationServices.Application.DocumentSaved");
            await Assert.That(documentEvent).IsNull();
        }
    }

    private static EmulatedAddin CreateAddin()
    {
        return new EmulatedAddin(revitVersion: 2027, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
    }

    private static EmulatedEvent CreateEvent(string name)
    {
        using var addin = CreateAddin();

        return new EventGenerator(addin.Revit, addin.Events.ArgumentTypes, Seed).Create(new HashSet<string> { name })!;
    }

    private static string[] CreateEvents(int seed)
    {
        using var addin = CreateAddin();
        var names = addin.Events.ArgumentTypes.Keys.ToHashSet();
        var generator = new EventGenerator(addin.Revit, addin.Events.ArgumentTypes, seed);

        return Enumerable.Range(0, 100)
            .Select(_ => generator.Create(names)!)
            .Select(randomEvent => $"{randomEvent.Name}, {randomEvent.CalledFrom}, {GetText(randomEvent, "GetTransactionNames")}, {GetText(randomEvent, "Status")}, {GetText(randomEvent, "Path")}")
            .ToArray();
    }

    private static EmulatedEvent[] CreateEvents(string name)
    {
        using var addin = CreateAddin();
        var generator = new EventGenerator(addin.Revit, addin.Events.ArgumentTypes, Seed);

        return Enumerable.Range(0, 100).Select(_ => generator.Create(new HashSet<string> { name })!).ToArray();
    }

    private static int CountItems(EmulatedEvent randomEvent, string memberName)
    {
        return randomEvent.Values(memberName) is IEnumerable<ElementId> items ? items.Count() : 0;
    }

    private static string GetText(EmulatedEvent randomEvent, string memberName)
    {
        return randomEvent.Values(memberName) switch
        {
            IEnumerable<string> texts => string.Join(", ", texts),
            var value => $"{value}"
        };
    }
}
