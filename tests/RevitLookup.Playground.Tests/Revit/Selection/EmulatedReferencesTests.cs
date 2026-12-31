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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Selection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Tests.Revit.Selection;

[InheritsTests]
internal sealed class EmulatedReferencesTests : RevitSelectionContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

    public EmulatedReferencesTests()
    {
        Selection = _addin.Services.GetRequiredService<IRevitSelection<Document>>();
        var document = _addin.Revit.Session.ActiveDocument!;
        var wall = (Wall)document.Walls[0].Object;
        Sources = (CreateSource(wall), CreateSource(wall.WallType!));
        Geometry = new InspectedSource<Document>(FindFace(wall), wall.Document, "Face");
        LinkedElement = CreateSource(document.GetLinkedDocument(document.GetElements("RVT Links")[0]).Walls[0].Object);
    }

    protected override IRevitSelection<Document> Selection { get; }
    protected override (InspectedSource<Document> Element, InspectedSource<Document> Type) Sources { get; }
    protected override InspectedSource<Document>? Geometry { get; }
    protected override InspectedSource<Document>? LinkedElement { get; }

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task GetReferences_Face_DependsOnVersion(int revitVersion, bool canSelect)
    {
        // Arrange
        using var addin = new EmulatedAddin(revitVersion, ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        var selection = addin.Services.GetRequiredService<IRevitSelection<Document>>();
        var face = FindFace(addin.Revit.Session.ActiveDocument!.Walls[0].Object);

        // Act
        var references = addin.Revit.Run(() => selection.GetReferences(face));

        // Assert
        await Assert.That(references is not null).IsEqualTo(canSelect);
    }

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override TResult Run<TResult>(Func<TResult> call)
    {
        return _addin.Revit.Run(call);
    }

    private static Face FindFace(Element element)
    {
        return element[new Options()]!.OfType<Solid>().First().Faces.Cast<Face>().First();
    }

    private static InspectedSource<Document> CreateSource(Element element)
    {
        return new InspectedSource<Document>(element, element.Document, $"{element.Id}");
    }
}
