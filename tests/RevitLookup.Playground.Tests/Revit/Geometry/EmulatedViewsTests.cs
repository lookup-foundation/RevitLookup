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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Tests.Geometry;
using RevitLookup.Geometry.Rendering;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Sessions;

namespace RevitLookup.Playground.Tests.Revit.Geometry;

[InheritsTests]
internal sealed class EmulatedViewsTests : RevitViewsContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

    public EmulatedViewsTests()
    {
        var document = _addin.Revit.Session.ActiveDocument!;
        Views = new RevitViews(new RevitSession(_addin.Revit.Session));
        Documents = (document.Object, document.GetLinkedDocument(document.GetElements("RVT Links")[0]).Object);
    }

    protected override IRevitViews<Document> Views { get; }
    protected override (Document Active, Document Linked) Documents { get; }
    protected override int ShapeCount => _addin.Revit.Session.Shapes.Count;

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override TResult Run<TResult>(Func<TResult> call)
    {
        return _addin.Revit.Run(call);
    }
}
