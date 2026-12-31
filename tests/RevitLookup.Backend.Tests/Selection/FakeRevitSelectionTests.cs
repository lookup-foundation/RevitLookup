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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Testing.Contracts;

namespace RevitLookup.Backend.Tests.Selection;

[InheritsTests]
internal sealed class FakeRevitSelectionTests : RevitSelectionContract<SampleDocument>
{
    public FakeRevitSelectionTests()
    {
        var document = new SampleDocument("d:1");
        SampleBuilding.AddTo(document);
        Sources = (new InspectedSource<SampleDocument>(document.Elements[201], document, "201"), new InspectedSource<SampleDocument>(document.Elements[101], document, "101"));

        var linkedDocument = new SampleDocument("d:2") { Host = document };
        SampleBuilding.AddTo(linkedDocument);
        LinkedElement = new InspectedSource<SampleDocument>(linkedDocument.Elements[201], linkedDocument, "731204.GetLinkDocument().201");
    }

    protected override IRevitSelection<SampleDocument> Selection { get; } = new FakeRevitSelection();
    protected override (InspectedSource<SampleDocument> Element, InspectedSource<SampleDocument> Type) Sources { get; }
    protected override InspectedSource<SampleDocument>? Geometry { get; } = new(new SampleLayer("Brick", width: 0.3), Document: null, "201.Layers[0]");
    protected override InspectedSource<SampleDocument>? LinkedElement { get; }
}
