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

using System.Collections.Concurrent;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Tests.Model.Elements;

internal sealed class ElementValuesTests
{
    private readonly SampleDocument _document = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!;

    [Test]
    public async Task FindValue_AnotherOrderOnSeveralThreads_ReturnsSameValues()
    {
        // Arrange
        const int elementsInCategory = 3;

        // Act
        var values = new ConcurrentDictionary<string, string>();
        foreach (var (path, readValue) in CreateReaders())
        {
            values[path] = readValue();
        }

        var valuesOfOtherSession = new ConcurrentDictionary<string, string>();
        Parallel.ForEach(CreateReaders().Reverse(), reader => valuesOfOtherSession[reader.Path] = reader.ReadValue());

        // Assert
        await Assert.That(values.Where(value => valuesOfOtherSession[value.Key] != value.Value)).IsEmpty();

        static IEnumerable<(string Path, Func<string> ReadValue)> CreateReaders()
        {
            var catalog = new ApiCatalog(2027);
            var session = new SampleSession(2027, ModelSize.Medium, catalog);
            var defaultValues = new DefaultValues(session, catalog);
            var members = new ObjectMembers(catalog);

            return SampleCategory.All
                .SelectMany(category => session.Document!.GetElements(category.Name).Take(elementsInCategory).Concat(session.Document.GetElementTypes(category.Name).Take(elementsInCategory)))
                .SelectMany(element => members.GetMembers(element).Where(static member => member is { State: MemberState.Pending, Parameter: null }).Select(member => (
                    $"{element.Id}.{member.Declaration.Kind}.{member.DeclaringType}.{member.Declaration.Name}",
                    (Func<string>)(() => Describe(element.FindValue(member.Declaration.Name) ?? defaultValues.Create(element, member.Declaration))))));
        }
    }

    [Test]
    [Arguments("Walls", "CurtainGrid")]
    [Arguments("Walls", "SketchId")]
    [Arguments("Walls", "DesignOption")]
    [Arguments("Walls", "DemolishedPhaseId")]
    [Arguments("Walls", "GetJoinedElements")]
    [Arguments("Walls", "GetEntitySchemaGuids")]
    [Arguments("Doors", "Room")]
    [Arguments("Doors", "FromRoom")]
    [Arguments("Furniture", "GroupId")]
    [Arguments("Furniture", "DesignOption")]
    [Arguments("Structural Framing", "AssemblyInstanceId")]
    [Arguments("Materials", "StructuralAssetId")]
    [Arguments("Views", "ViewTemplateId")]
    [Arguments("Sheets", "GetAllRevisionIds")]
    public async Task FindValue_OptionalMember_HasValueForSomeElements(string category, string memberName)
    {
        // Act
        var values = _document.GetElements(category).Select(element => element.FindValue(memberName)!.Value).ToArray();
        var emptyCount = values.Count(static value => value.Value is NullValue or InvalidElementIdValue or SampleCollection { ItemCount: 0 });

        // Assert
        await Assert.That(emptyCount).IsBetween(1, values.Length - 1);
    }

    [Test]
    [Arguments("Walls", "ALL_MODEL_MARK")]
    [Arguments("Walls", "ALL_MODEL_INSTANCE_COMMENTS")]
    [Arguments("Furniture", "ALL_MODEL_INSTANCE_COMMENTS")]
    public async Task Parameters_OptionalText_HasValueForSomeElements(string category, string parameterName)
    {
        // Act
        var texts = _document.GetElements(category).Select(element => element.Parameters.Single(parameter => parameter.BuiltInParameter == parameterName).ValueText).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts.Count(static text => text is null)).IsGreaterThan(texts.Length / 2);
            await Assert.That(texts.OfType<string>().Distinct().Count()).IsGreaterThan(5);
        }
    }

    [Test]
    public async Task Parameters_EachQuantity_HasDataTypeOfItsKind()
    {
        // Act
        var types = SampleCategory.All
            .SelectMany(category => _document.GetElements(category.Name).Concat(_document.GetElementTypes(category.Name)))
            .SelectMany(static element => element.Parameters)
            .Where(static parameter => parameter.Value is SampleQuantity)
            .Select(static parameter => (Kind: $"{((SampleQuantity)parameter.Value.Value!).Kind}", DataType: ((parameter.FindValue("Definition")!.Value.Value as SampleObject)?.FindValue("GetDataType")!.Value.Value as InspectedValue)?.Text))
            .Distinct()
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(types.Select(static type => type.Kind)).IsEquivalentTo(Enum.GetNames<QuantityKind>());
            await Assert.That(types.Where(static type => type.DataType != type.Kind)).IsEmpty();
        }
    }

    [Test]
    public async Task DemolishedPhaseId_EachElement_FollowsCreatedPhase()
    {
        // Act
        var phases = _document.Elements
            .Where(static element => element.Category.HasLevel)
            .Select(static element => (element.Text, Created: element.FindValue("CreatedPhaseId")?.Value as SampleObject, Demolished: element.FindValue("DemolishedPhaseId")?.Value as SampleObject))
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(phases.Where(static phase => phase.Created is null)).IsEmpty();
            await Assert.That(phases.Where(static phase => phase.Demolished is not null && phase.Created!.Name != ProjectElement.PhaseNames[0])).IsEmpty();
        }
    }

    [Test]
    public async Task GetJoinedElements_EachWall_IsMutual()
    {
        // Act
        var pairs = GetPairs("Walls");
        var reversedPairs = GetPairs("Floors").Select(static pair => (pair.Other, pair.Element));

        // Assert
        await Assert.That(pairs).IsNotEmpty();
        await Assert.That(pairs.ToHashSet().SetEquals(reversedPairs)).IsTrue();

        (SampleObject Element, SampleObject Other)[] GetPairs(string category)
        {
            return [.. _document.GetElements(category).SelectMany(static element => ((SampleCollection)element.FindValue("GetJoinedElements")!.Value.Value!).GetItems().Select(other => ((SampleObject)element, other)))];
        }
    }

    [Test]
    public async Task GetAllPlacedViews_EachSheet_ContainsViewsOfNoOtherSheet()
    {
        // Act
        var viewsOfSheets = _document.GetElements("Sheets").Select(static sheet => ((SampleCollection)sheet.FindValue("GetAllPlacedViews")!.Value.Value!).GetItems().ToArray()).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(viewsOfSheets.Where(static views => views.Length == 0)).IsEmpty();
            await Assert.That(viewsOfSheets.SelectMany(static views => views).Select(static view => view.Text)).HasDistinctItems();
        }
    }

    private static string Describe(SampleValue value)
    {
        return value switch
        {
            SampleObject item => $"{item.Type} {item.Text} {item.Description}",
            SampleCollection collection => $"{collection.Text}: {string.Join(';', collection.GetItems().Take(3).Select(static item => $"{item.Type} {item.Text} {item.Description}"))}",
            SampleFailure failure => failure.Message,
            var other => $"{other.Value}"
        };
    }
}
