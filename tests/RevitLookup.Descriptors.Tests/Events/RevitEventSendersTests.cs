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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Tests.Events;

namespace RevitLookup.Descriptors.Tests.Events;

[InheritsTests]
internal sealed class RevitEventSendersTests : RevitEventSendersContract
{
    protected override IRevitEventSenders Senders => Project.Services.GetRequiredService<IRevitEventSenders>();
    protected override object Document => Project.Document;

    protected override void Close()
    {
        Project.Close();
    }
}
