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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Inspection;

[InheritsTests]
internal sealed class RevitElementsTests : RevitElementsContract<Document>
{
    protected override IRevitElements<Document> Elements => Project.Services.GetRequiredService<IRevitElements<Document>>();
    protected override Document Document => Project.Document;
    protected override (long Id, string UniqueId) Wall => (Project.Wall.Id.ToInt64(), Project.Wall.UniqueId);
}
