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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;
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
        var document = new SampleSession(2027, modelSize, new ApiCatalog(2027)).Document!;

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
        var document = new SampleSession(2027, modelSize, new ApiCatalog(2027)).Document!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(document.GetElements("Levels")).IsNotEmpty();
            await Assert.That(document.GetElements("Views")).IsNotEmpty();
            await Assert.That(document.GetElements("Materials")).IsNotEmpty();
        }
    }

    [Test]
    [Arguments("Views", "Floor Plan: Level 1")]
    [Arguments("Schedules", "Schedule: Room Finish Schedule")]
    [Arguments("Sheets", "Sheet: A100 - Level 1 Plan")]
    public async Task FindValue_TitleOfView_StartsWithTypeOfView(string category, string expectedTitle)
    {
        // Arrange
        var view = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!.GetElements(category)[0];

        // Act
        var title = view.FindValue("Title")?.Value;

        // Assert
        await Assert.That(title).IsEqualTo(expectedTitle);
    }

    [Test]
    public async Task Elements_SecondSession_AreSame()
    {
        // Act
        var firstDocument = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!;
        var secondDocument = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!;

        // Assert
        await Assert.That(firstDocument.Elements.Select(Describe)).IsEquivalentTo(secondDocument.Elements.Select(Describe), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Categories_EachVersion_ExistInRevitApi()
    {
        // Arrange
        var catalogs = Enumerable.Range(2021, 7).Select(static version => new ApiCatalog(version)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            foreach (var category in SampleCategory.All)
            {
                await Assert.That(catalogs.All(catalog => catalog.GetEnumerationNames("Autodesk.Revit.DB.BuiltInCategory")!.Contains(category.BuiltInCategory))).IsTrue().Because(category.BuiltInCategory);
                await Assert.That(catalogs.All(catalog => catalog.HasClass(category.ElementClass))).IsTrue().Because(category.ElementClass);
                await Assert.That(catalogs.All(catalog => catalog.HasClass(category.TypeClass))).IsTrue().Because(category.TypeClass);
            }
        }
    }

    [Test]
    public async Task Parameters_EachCategory_ExistInRevitApi()
    {
        // Arrange
        var names = new ApiCatalog(2021).GetEnumerationNames("Autodesk.Revit.DB.BuiltInParameter")!;
        var document = new SampleSession(2021, ModelSize.Medium, new ApiCatalog(2021)).Document!;

        // Act
        var parameters = SampleCategory.All.SelectMany(category => document.GetElements(category.Name).Take(1).Concat(document.GetElementTypes(category.Name))).SelectMany(static element => element.Parameters);

        // Assert
        await Assert.That(parameters.Select(static parameter => parameter.BuiltInParameter).OfType<string>().Distinct().Except(names)).IsEmpty();
    }

    [Test]
    public async Task Delete_Wall_DeletesItsOpenings()
    {
        // Arrange
        var document = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!;
        var door = (SampleFamilyInstance)document.GetElements("Doors")[0];
        var wall = door.FindHost()!;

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

    private static string Describe(SampleElement element)
    {
        return $"{element.Text} {element.Type} {element.UniqueId} {element.Level?.Name} {element.Geometry?.Box} {(element.Category.Name == "Sheets" ? SheetLayout.CreatePreview(element, ProjectUnits.Metric) : null)} {string.Join(';', element.Parameters.Select(static parameter => $"{parameter.Name}={parameter.ValueText}"))}";
    }
}
