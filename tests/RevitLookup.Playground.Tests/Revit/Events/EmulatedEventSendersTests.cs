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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Tests.Events;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Tests.Revit.Events;

[InheritsTests]
internal sealed class EmulatedEventSendersTests : RevitEventSendersContract, IDisposable
{
    private readonly EmulatedAddin _addin = new(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);

    public EmulatedEventSendersTests()
    {
        Document = _addin.Revit.Session.ActiveDocument!.Object;
    }

    protected override IRevitEventSenders Senders => _addin.Events;
    protected override object Document { get; }

    public void Dispose()
    {
        _addin.Dispose();
    }

    protected override void Close()
    {
        _addin.Revit.CloseDocument(_addin.Revit.Session.ActiveDocument!);
    }
}
