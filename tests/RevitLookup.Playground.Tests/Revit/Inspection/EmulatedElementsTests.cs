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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Inspection.Elements;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Sessions;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

[InheritsTests]
internal sealed class EmulatedElementsTests : RevitElementsContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLogger.Instance);

    public EmulatedElementsTests()
    {
        var session = _addin.Revit.Session;
        Elements = new RevitElements(new UIControlledApplication(session).ControlledApplication, new RevitSession(session));
        Document = session.ActiveDocument!.Object;
        var wall = session.ActiveDocument.Walls[0];
        Wall = (wall.Id, wall.UniqueId);
    }

    protected override IRevitElements<Document> Elements { get; }
    protected override Document Document { get; }
    protected override (long Id, string UniqueId) Wall { get; }

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override TResult Run<TResult>(Func<TResult> call)
    {
        return _addin.Revit.Run(call);
    }

    protected override void Close()
    {
        _addin.Revit.CloseDocument(_addin.Revit.Session.ActiveDocument!);
    }

    protected override long GetElementId(object element)
    {
        return ((Element)element).Id.Value;
    }
}
