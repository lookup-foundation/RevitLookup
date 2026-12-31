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

using Autodesk.Revit.DB;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Model;

internal sealed class SampleDocumentTests
{
    [Test]
    [Arguments(ModelSize.Empty, 0)]
    [Arguments(ModelSize.Medium, 5_000)]
    [Arguments(ModelSize.Large, 300_000)]
    public async Task Elements_ModelSize_ContainsExactNumberOfModelElements(ModelSize modelSize, int expectedCount)
    {
        // Act
        var document = new SampleSession(2027).OpenDocument(modelSize);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.Elements.Count(static element => element.Category.HasLevel)).IsEqualTo(expectedCount);
            await Assert.That(SampleCategory.GetModelElementCount(modelSize)).IsEqualTo(expectedCount);
        }
    }

    [Test]
    [Arguments(ModelSize.Empty)]
    [Arguments(ModelSize.Medium)]
    [Arguments(ModelSize.Large)]
    public async Task GetElements_EachModelSize_ContainsLevelsViewsAndMaterials(ModelSize modelSize)
    {
        // Act
        var document = new SampleSession(2027).OpenDocument(modelSize);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.GetElements("Levels")).IsNotEmpty();
            await Assert.That(document.GetElements("Views")).IsNotEmpty();
            await Assert.That(document.GetElements("Materials")).IsNotEmpty();
        }
    }

    [Test]
    public async Task GetElement_TextOfId_ReturnsNull()
    {
        // Arrange
        var document = new SampleSession(2027).OpenDocument(ModelSize.Medium);
        var wall = document.Walls[0];

        // Act
        var elementById = document.Object.GetElement($"{wall.Id}");
        var elementByUniqueId = document.Object.GetElement(wall.UniqueId);

        // Assert
        await Assert.That(elementById).IsNull();
        await Assert.That(elementByUniqueId).IsEqualTo(wall.Object);
    }

    [Test]
    [Arguments("Views", "Floor Plan: Level 1")]
    [Arguments("Schedules", "Schedule: Room Finish Schedule")]
    [Arguments("Sheets", "Sheet: A100 - Level 1 Plan")]
    public async Task Title_View_StartsWithTypeOfView(string category, string expectedTitle)
    {
        // Arrange
        var view = new SampleSession(2027).OpenDocument(ModelSize.Medium).GetElements(category)[0];

        // Act
        var title = ((View)view.Object).Title;

        // Assert
        await Assert.That(title).IsEqualTo(expectedTitle);
    }

    [Test]
    public async Task Elements_SecondSession_AreSame()
    {
        // Act
        var firstDocument = new SampleSession(2027).OpenDocument(ModelSize.Medium);
        var secondDocument = new SampleSession(2027).OpenDocument(ModelSize.Medium);

        // Assert
        await Assert.That(firstDocument.Elements.Select(Describe)).IsEquivalentTo(secondDocument.Elements.Select(Describe), CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(ModelSize.Empty)]
    [Arguments(ModelSize.Medium)]
    [Arguments(ModelSize.Large)]
    public async Task Elements_SecondProjectOfSize_HaveSameIdentifiers(ModelSize size)
    {
        // Arrange
        var session = new SampleSession(2027);

        // Act
        var firstDocument = session.OpenDocument(size);
        var secondDocument = session.OpenDocument(size);

        // Assert
        await Assert.That(firstDocument.Elements.Select(static element => (element.Id, element.UniqueId)).SequenceEqual(secondDocument.Elements.Select(static element => (element.Id, element.UniqueId)))).IsTrue();
    }

    [Test]
    [Arguments("Walls", BuiltInParameter.CURVE_ELEM_LENGTH)]
    [Arguments("Rooms", BuiltInParameter.ROOM_AREA)]
    [Arguments("Floors", BuiltInParameter.HOST_AREA_COMPUTED)]
    public async Task Elements_SecondProjectOfSize_HaveOtherValues(string category, BuiltInParameter identifier)
    {
        // Arrange
        var session = new SampleSession(2027);
        var firstValues = GetValues(session.OpenDocument(ModelSize.Medium));

        // Act
        var secondValues = GetValues(session.OpenDocument(ModelSize.Medium));

        // Assert
        await Assert.That(firstValues.Zip(secondValues).Count(static values => values.First != values.Second)).IsGreaterThan(firstValues.Length / 2);

        string?[] GetValues(SampleDocument document) => [.. document.GetElements(category).Select(element => element.Parameters.Single(parameter => parameter.Identifier is BuiltInParameter value && value == identifier).ValueText)];
    }

    [Test]
    public async Task Categories_EachVersion_ExistInRevitApi()
    {
        // Arrange
        var names = Enumerable.Range(2021, 7).Select(static version => GetNames(version, "BuiltInCategory")).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            foreach (var category in SampleCategory.All)
            {
                await Assert.That(names.All(namesOfVersion => namesOfVersion.Contains($"{category.Identifier}"))).IsTrue().Because($"{category.Identifier}");
            }
        }
    }

    [Test]
    public async Task Parameters_EachCategory_ExistInRevitApi()
    {
        // Arrange
        var names = GetNames(2021, "BuiltInParameter");
        var document = new SampleSession(2021).OpenDocument(ModelSize.Medium);

        // Act
        var parameters = SampleCategory.All.SelectMany(category => document.GetElements(category.Name).Take(1).Concat(document.GetElementTypes(category.Name))).SelectMany(static element => element.Parameters);

        // Assert
        await Assert.That(parameters.Select(static parameter => parameter.Identifier).OfType<BuiltInParameter>().Select(static identifier => $"{identifier}").Distinct().Except(names)).IsEmpty();
    }

    [Test]
    public async Task Delete_Wall_DeletesItsOpenings()
    {
        // Arrange
        var document = new SampleSession(2027).OpenDocument(ModelSize.Medium);
        var door = (SampleFamilyInstance)document.GetElements("Doors")[0];
        var wall = door.FindHost()!;
        using var transaction = new SampleTransaction(document, "Delete");
        transaction.Start();

        // Act
        var deletedElements = document.Delete([wall]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(deletedElements).Contains(door);
            await Assert.That(document.FindElement(wall.Id)).IsNull();
            await Assert.That(document.GetElements("Doors")).DoesNotContain(door);
        }
    }

    private static string[] GetNames(int revitVersion, string className)
    {
        return [.. ApiIdentifiers.GetClasses(revitVersion).Single(identifierClass => identifierClass.Name == className).Identifiers.Select(static identifier => identifier.Name)];
    }

    private static string Describe(SampleElement element)
    {
        return $"{element.Title} {element.Object.GetType()} {element.UniqueId} {element.Level?.Name} {element.Geometry?.Box} {(element.Category.Name == "Sheets" ? string.Join(';', SheetLayout.GetViewports(element).Select(static viewport => viewport.Place! with { Sheet = null!, View = null! })) : null)} {string.Join(';', element.Parameters.Select(static parameter => $"{parameter.Name}={parameter.ValueText}"))}";
    }
}
