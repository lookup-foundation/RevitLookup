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
using Autodesk.Revit.UI;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Selection;
using RevitLookup.Threading;

namespace RevitLookup.Playground.Tests.Revit.Selection;

[InheritsTests]
internal sealed class EmulatedWindowSelectionTests : RevitSelectionContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLogger.Instance);

    public EmulatedWindowSelectionTests()
    {
        Selection = new WindowSelection(new UIControlledApplication(_addin.Revit.Session), new RevitThread(_addin.Revit, TimeProvider.System), _addin.Model);
        var wall = (Wall)_addin.Revit.Session.ActiveDocument!.Walls[0].Object;
        Sources = (CreateSource(wall), CreateSource(wall.WallType!));
    }

    protected override IRevitSelection<Document> Selection { get; }
    protected override (InspectedSource<Document> Element, InspectedSource<Document> Type) Sources { get; }

    [Test]
    public async Task FindReferences_LinkedElementWhileOtherDocumentIsActive_ReturnsReferencesInDocumentWithLink()
    {
        // Arrange
        var document = _addin.Revit.Session.ActiveDocument!;
        var linkedWall = document.GetLinkedDocument(document.GetElements("RVT Links")[0]).Walls[0];
        _addin.Revit.OpenDocument(ModelSize.Empty);

        // Act
        var references = Run(() => Selection.FindReferences(CreateSource((Element)linkedWall.Object)));

        // Assert
        await Assert.That(references!.Document).IsEqualTo(document.Object);
        await Assert.That(references.References).IsNotEmpty();
    }

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override TResult Run<TResult>(Func<TResult> call)
    {
        return _addin.Revit.Run(call);
    }

    private static InspectedSource<Document> CreateSource(Element element)
    {
        return new InspectedSource<Document>(element, element.Document, $"{element.Id}");
    }
}
