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
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Events;

[InheritsTests]
internal sealed class FakeEventSendersTests : RevitEventSendersContract
{
    private readonly SampleDocument _document;
    private readonly FakeEventSenders _senders = new(new FakeRevitModel(SystemDescriptors.Default));

    public FakeEventSendersTests()
    {
        _document = _senders.OpenDocument("d:1");
    }

    protected override IRevitEventSenders Senders => _senders;
    protected override object Document => _document;

    protected override void Close()
    {
        _senders.CloseDocument(_document);
    }
}
