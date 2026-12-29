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

using LookupEngine.Descriptors;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Backend.Inspection.Elements;

namespace RevitLookup.Backend.Tests.Inspection.Model;

[InheritsTests]
internal sealed class FakeRevitElementsTests : RevitElementsContract<SampleDocument>
{
    private readonly FakeRevitModel _model = new(SystemDescriptors.Default);

    public FakeRevitElementsTests()
    {
        Elements = new FakeRevitElements(_model, new FakeTimeProvider());
        Document = _model.OpenDocument("d:1");
        SampleBuilding.AddTo(Document);
        Document.ActiveView = Document.Add(new SampleView { Id = 501, VisibleElements = [Wall.Id] });
    }

    protected override IRevitElements<SampleDocument> Elements { get; }
    protected override SampleDocument Document { get; }
    protected override (long Id, string UniqueId) Wall => (203, FakeRevitElements.CreateUniqueId(203));

    protected override void Close()
    {
        _model.CloseDocument(Document);
    }

    protected override long GetElementId(object element)
    {
        return ((SampleElement)element).Id;
    }
}
