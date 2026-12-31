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

using RevitLookup.Testing.Contracts;

namespace RevitLookup.Backend.Tests.Inspection.Model;

[InheritsTests]
internal sealed class FakeRevitModelTests : RevitModelContract<SampleDocument>, IDisposable
{
    private readonly InspectionClient _client = new();

    public FakeRevitModelTests()
    {
        var wall = Document.Add(new SampleWall { Id = ElementIds.First, Name = "Exterior - Brick" });
        wall.Parameters.Add(new SampleParameter("Mark", "W-1") { Group = "Identity Data", BuiltInParameter = "ALL_MODEL_MARK" });
        wall.Parameters.Add(new SampleParameter("Fire Compartment", "A") { Guid = Guid.Parse("0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0") });
        Document.Add(new SampleLevel { Id = ElementIds.Second, Name = "Level 1" });
        _client.Identifiers.Objects["BuiltInCategory.OST_Walls"] = "Walls";
        _client.Identifiers.Objects["UnitTypeId.Millimeters"] = "Millimeters";
        LinkedDocument = _client.Model.OpenLink(Document, linkId: 731204, "d:2");
    }

    protected override IServiceProvider Services => _client.Services;
    protected override SampleDocument Document => _client.Document;
    protected override SampleDocument LinkedDocument { get; }
    protected override (long First, long Second) ElementIds => (875211, 311);

    public void Dispose()
    {
        _client.Dispose();
    }

    protected override void Close()
    {
        _client.Model.CloseDocument(Document);
    }
}
