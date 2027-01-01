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

using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Views;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Documents;

internal sealed class SampleDocumentTests
{
    [Test]
    public async Task Elements_SecondSession_AreSame()
    {
        // Act
        var firstDocument = new SampleSession(2027).OpenDocument(ModelSize.Medium);
        var secondDocument = new SampleSession(2027).OpenDocument(ModelSize.Medium);

        // Assert
        await Assert.That(firstDocument.Elements.Select(Describe)).IsEquivalentTo(secondDocument.Elements.Select(Describe), CollectionOrdering.Matching);
    }

    private static string Describe(SampleElement element)
    {
        return $"{element.Title} {element.Object.GetType()} {element.UniqueId} {element.Level?.Name} {element.Geometry?.Box} {(element.Category.Name == "Sheets" ? string.Join(';', SheetLayout.GetViewports(element).Select(static viewport => viewport.Placement! with { Sheet = null!, View = null! })) : null)} {string.Join(';', element.Parameters.Select(static parameter => $"{parameter.Name}={parameter.ValueText}"))}";
    }
}
