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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Testing.Contracts;

namespace RevitLookup.Backend.Tests.Inspection.Model;

[InheritsTests]
internal sealed class FakeRevitElementsTests : RevitElementsContract<SampleDocument>
{
    public FakeRevitElementsTests()
    {
        SampleBuilding.AddTo(Document);
        Document.ActiveView = Document.Add(new SampleView { Id = 501, VisibleElements = [Wall.Id] });
    }

    protected override IRevitElements<SampleDocument> Elements { get; } = new FakeRevitElements(new FakeTimeProvider());
    protected override SampleDocument Document { get; } = new("d:1");
    protected override (long Id, string UniqueId) Wall => (203, FakeRevitElements.CreateUniqueId(203));
}
