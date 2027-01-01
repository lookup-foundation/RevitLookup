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

using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection.Documents;

internal sealed class LinkedDocumentTests : IDisposable
{
    private const string LinkPath = "731204.GetLinkDocument()";

    private readonly InspectionClient _client = new();
    private readonly SampleDocument _link;

    public LinkedDocumentTests()
    {
        _client.Document.Add(new SampleWall { Id = 42, Name = "Host wall" });
        _link = _client.Model.OpenLink(_client.Document, 731204, "d:2");
        _link.Add(new SampleWall { Id = 42, Name = "Linked wall" });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments("42", "d:2", $"{LinkPath}.42", "Linked wall")]
    [Arguments($"{LinkPath}.42", null, $"{LinkPath}.42", "Linked wall")]
    [Arguments($"{LinkPath}.42", "d:2", $"{LinkPath}.42", "Linked wall")]
    [Arguments($"{LinkPath}.42", "d:1", $"{LinkPath}.42", "Linked wall")]
    [Arguments("42", null, "42", "Host wall")]
    public async Task Open_Element_HasThePathThroughItsLink(string path, string? documentId, string expectedPath, string expectedName, CancellationToken cancellationToken)
    {
        // Act
        var wall = await _client.OpenAsync(path, cancellationToken, documentId);

        // Assert
        await Assert.That((wall.Path, wall.Name)).IsEqualTo((expectedPath, expectedName));
    }

    [Test]
    public async Task Open_PathOfLinkedElement_OpensTheSameElement(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken, "d:2");

        // Act
        var openWall = await _client.OpenAsync(wall.Path, cancellationToken);

        // Assert
        await Assert.That(openWall.Element).IsEqualTo(wall.Element);
    }

    [Test]
    public async Task Open_ElementOfNestedLink_HasThePathThroughBothLinks(CancellationToken cancellationToken)
    {
        // Arrange
        var nestedLink = _client.Model.OpenLink(_link, 15, "d:3");
        nestedLink.Add(new SampleWall { Id = 7 });

        // Act
        var wall = await _client.OpenAsync("7", cancellationToken, "d:3");
        var openWall = await _client.OpenAsync(wall.Path, cancellationToken, "d:3");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wall.Path).IsEqualTo($"{LinkPath}.15.GetLinkDocument().7");
            await Assert.That(openWall.Element).IsEqualTo(wall.Element);
        }
    }

    [Test]
    public async Task Open_MissingElementOfLink_FailsWithItsId(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await _client.OpenAsync($"{LinkPath}.99", cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "99" });
    }

    [Test]
    public async Task Read_PathThroughLink_ReturnsTheLinkedValue(CancellationToken cancellationToken)
    {
        // Arrange
        var link = await _client.OpenAsync("731204", cancellationToken);

        // Act
        var members = await _client.ReadAsync(link.ObjectId, ["GetLinkDocument().42.Name"], cancellationToken);

        // Assert
        await Assert.That(members[0].Value).IsEqualTo(new TextValue { Text = "Linked wall" });
    }
}
