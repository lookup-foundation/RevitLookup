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
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

[InheritsTests]
internal sealed class EmulatedModelTests : RevitModelContract<Document>, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

    public EmulatedModelTests()
    {
        var document = _addin.Revit.Session.ActiveDocument!;
        Document = document.Object;
        LinkedDocument = document.GetLinkedDocument(document.GetElements("RVT Links")[0]).Object;
    }

    protected override IServiceProvider Services => _addin.Services;
    protected override Document Document { get; }
    protected override Document LinkedDocument { get; }
    protected override (long First, long Second) ElementIds => (875211, _addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0].Id);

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
}
