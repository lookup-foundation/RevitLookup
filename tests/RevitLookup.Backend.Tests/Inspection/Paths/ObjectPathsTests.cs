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
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Tests.Events;
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Inspection.Paths;

internal sealed class ObjectPathsTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly ObjectPaths<SampleDocument> _paths;

    public ObjectPathsTests()
    {
        _paths = _client.Services.GetRequiredService<ObjectPaths<SampleDocument>>();
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments("42")]
    [Arguments("60f91daf-3dd7-4283-a86d-24137b73f3da-0000002a")]
    public async Task FindStart_IdOfElement_ReturnsElement(string name)
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 42, UniqueId = "60f91daf-3dd7-4283-a86d-24137b73f3da-0000002a" });

        // Act
        var start = _paths.FindStart(name, _client.Document);

        // Assert
        await Assert.That(start).IsSameReferenceAs(wall);
        await Assert.That(_paths.FindStart(name, document: null)).IsNull();
    }

    [Test]
    public async Task GetStart_ApplicationAndLayer_ReturnsOnlyPathOfApplication()
    {
        // Act
        var applicationPath = _paths.GetStart(new SampleApplication());
        var layerPath = _paths.GetStart(new SampleLayer("Brick", 0.4));

        // Assert
        await Assert.That(applicationPath).IsEqualTo("Application");
        await Assert.That(_paths.FindStart("Application", document: null)).IsTypeOf<SampleApplication>();
        await Assert.That(layerPath).IsNull();
    }

    [Test]
    public async Task GetIdentity_IdInTwoDocuments_DependsOnDocument()
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 42 });
        var otherDocument = _client.Model.OpenDocument("d:2");

        // Act
        var identity = _paths.GetIdentity(new SampleElementId(42), _client.Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(identity).IsNotNull();
            await Assert.That(_paths.GetIdentity(wall, otherDocument)).IsEqualTo(identity).Because("an element has its own document");
            await Assert.That(_paths.GetIdentity(new SampleElementId(42), otherDocument)).IsNotEqualTo(identity!);
            await Assert.That(_paths.GetIdentity(new SampleElementId(42), document: null)).IsNull();
        }
    }
}
