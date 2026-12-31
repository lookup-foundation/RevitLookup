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

using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Tests.Inspection.Model;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.EntryPoints;

internal sealed class RevitEntryPointsTests
{
    private readonly RevitEntryPoints<SampleDocument> _entryPoints = new(new FakeRevitRegistries(), new FakeRevitModel());

    [Test]
    public async Task GetChildren_RunningRevit_ListsApplicationsAndRegisteredObjects()
    {
        // Act
        var children = GetChildren("Revit");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_entryPoints.Root.Name).IsEqualTo("Autodesk Revit 2027");
            await Assert.That(children.Select(static child => child.Name)).IsEquivalentTo(["Application", "UIApplication", "UIControlledApplication", "UI components", "Commands", "Performance adviser", "Updaters", "Schemas", "External services"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Find_PathOfEachChild_ReturnsItsObject()
    {
        // Act
        var children = GetChildren("Revit");

        // Assert
        foreach (var child in children)
        {
            var value = _entryPoints.Find(child.Path);

            await Assert.That(value).IsNotNull();
            await Assert.That(child.Value is null || child.Value == value).IsTrue();
        }

        await Assert.That(_entryPoints.Find("Missing")).IsNull();
    }

    [Test]
    [Arguments("Commands", """Architectural Wall = Commands["ArchitecturalWall"]; Door = Commands["Door"]""")]
    [Arguments("Schemas", """door = Schemas["7b1d9d3c-52a4-4c63-8a0e-5f7f1c9f3a21"]; Panel = Schemas["0f8c1f6e-7a55-4c39-9a4e-0d2d1f1f7b10"]""")]
    public async Task GetChildren_ObjectsWithKeys_SortsThemByName(string path, string expectedChildren)
    {
        // Act
        var children = GetChildren(path);

        // Assert
        await Assert.That(Describe(children)).IsEqualTo(expectedChildren);
    }

    [Test]
    [Arguments("PerformanceAdviser", """Views with shadows = Rules["Views with shadows"]; Unused materials = Rules["Unused materials"]""")]
    [Arguments("Services", "Export = Services[0]; Export = Services[1]; Preview of a wall = Services[2]")]
    [Arguments("""Ribbon["Structure"]["Build"]""", """Wall = Ribbon["Structure"]["Build"]["Wall"]; SampleRibbonPart = Ribbon["Structure"]["Build"][1]""")]
    public async Task GetChildren_ObjectsWithNames_HaveDifferentPathsOfOneLine(string path, string expectedChildren)
    {
        // Act
        var children = GetChildren(path);

        // Assert
        await Assert.That(Describe(children)).IsEqualTo(expectedChildren);
    }

    [Test]
    [Arguments("Door", "Door")]
    [Arguments("ArchitecturalWall", "Architectural Wall")]
    [Arguments("DWFMarkup", "DWF Markup")]
    [Arguments("Default3DView", "Default 3D View")]
    [Arguments("Insert2DElementsFromFile", "Insert 2D Elements From File")]
    [Arguments("Structural Columns", "Structural Columns")]
    public async Task SeparateWords_NameInTheApi_ReturnsItsWords(string name, string expectedWords)
    {
        // Act
        var words = name.SeparateWords();

        // Assert
        await Assert.That(words).IsEqualTo(expectedWords);
    }

    private IReadOnlyList<EntryPoint> GetChildren(string path)
    {
        return _entryPoints.Root.Find(path)!.GetChildren!.Invoke();
    }

    private static string Describe(IEnumerable<EntryPoint> entryPoints)
    {
        return string.Join("; ", entryPoints.Select(static entryPoint => $"{entryPoint.Name} = {entryPoint.Path}"));
    }
}
