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

using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Testing.Contracts;

namespace RevitLookup.Backend.Tests.Geometry;

[InheritsTests]
internal sealed class FakeRevitViewsTests : RevitViewsContract<SampleDocument>
{
    private readonly FakeRevitViews _views = new();

    public FakeRevitViewsTests()
    {
        _views.ViewDocuments[Documents.Linked] = Documents.Active;
    }

    protected override IRevitViews<SampleDocument> Views => _views;
    protected override (SampleDocument Active, SampleDocument Linked) Documents { get; } = (new SampleDocument("d:1"), new SampleDocument("d:2"));
    protected override int ShapeCount => _views.Shapes.Count;
}
