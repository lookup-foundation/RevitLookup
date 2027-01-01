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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Values;

internal sealed class QuantityUnitSystemTests : IDisposable
{
    private readonly InspectionClient _client = new(new DescriptorMapBuilder()
        .Add<SampleWallType>(static wallType => new SampleWallTypeDescriptor(wallType))
        .Add<SampleEdge>(static edge => new SampleEdgeDescriptor(edge))
        .Build());

    public QuantityUnitSystemTests()
    {
        var wall = _client.Document.Add(new SampleWall { Id = 42 });
        wall.Parameters.Add(new SampleParameter("Length", new SampleLength(10)));
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        _client.Identifiers.Objects["Height"] = new SampleLength(10);
        _client.Identifiers.Objects["Box"] = new SampleBox();
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, "3048 mm")]
    [Arguments(QuantityUnitSystem.Metric, "3048 mm")]
    [Arguments(QuantityUnitSystem.Imperial, "10 ft")]
    public async Task Read_ParameterAndMemberWithUnit_HaveTheUnitsOfTheRequest(QuantityUnitSystem units, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var height = await _client.OpenAsync("Height", cancellationToken);

        // Act
        var parameters = await _client.SendAsync(inspection => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest([wall.ObjectId], ["Parameters[\"Length\"]"]) with { Units = units }, cancellationToken));
        var members = await _client.SendAsync(inspection => inspection.ReadMembersAsync(InspectionClient.CreateReadRequest([height.ObjectId], ["Feet"]) with { Units = units }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parameters.Objects[0].Members[0].Value!.Text).IsEqualTo(expectedText);
            await Assert.That(members.Objects[0].Members[0].Value!.Text).IsEqualTo(expectedText);
        }
    }

    [Test]
    public async Task Read_ParameterOfCollection_HasTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var collection = await _client.OpenAsync("42.ParameterSet", cancellationToken);
        var request = InspectionClient.CreateReadRequest([collection.ObjectId], ["Parameters[\"Length\"]"]) with { Units = QuantityUnitSystem.Imperial };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value!.Text).IsEqualTo("10 ft");
    }

    [Test]
    public async Task Evaluate_MemberWithUnit_HasTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var height = await _client.OpenAsync("Height", cancellationToken);
        var request = new EvaluateMemberRequest { ObjectId = height.ObjectId, MemberName = "Feet", Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 20, Units = QuantityUnitSystem.Imperial };

        // Act
        var member = await _client.SendAsync(inspection => inspection.EvaluateAsync(request, cancellationToken));

        // Assert
        await Assert.That(member.Value!.Text).IsEqualTo("10 ft");
    }

    [Test]
    public async Task GetPreview_Layers_HaveTheUnitsOfTheRequest(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = await _client.OpenAsync("7", cancellationToken);

        // Act
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wallType.ObjectId, Units = QuantityUnitSystem.Imperial }, cancellationToken));

        // Assert
        var structure = (CompoundStructurePreview)preview;
        using (Assert.Multiple())
        {
            await Assert.That(structure.Layers[0].Width.Text).IsEqualTo("0.5 ft");
            await Assert.That(structure.Layers[0].WidthMillimeters).IsEqualTo(152.4);
            await Assert.That(structure.Width.Text).IsEqualTo("0.5 ft");
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, "SampleEdge, 304.8 mm", new[] { "SampleEdge, 304.8 mm", "SampleEdge, 609.6 mm", "SampleEdge, 3048 mm" })]
    [Arguments(QuantityUnitSystem.Metric, "SampleEdge, 304.8 mm", new[] { "SampleEdge, 304.8 mm", "SampleEdge, 609.6 mm", "SampleEdge, 3048 mm" })]
    [Arguments(QuantityUnitSystem.Imperial, "SampleEdge, 1 ft", new[] { "SampleEdge, 1 ft", "SampleEdge, 2 ft", "SampleEdge, 10 ft" })]
    public async Task Read_ObjectsWithQuantity_HaveTheUnitsOfTheRequest(QuantityUnitSystem units, string expectedText, string[] expectedItems, CancellationToken cancellationToken)
    {
        // Arrange
        var box = await _client.OpenAsync("Box", cancellationToken);
        var request = InspectionClient.CreateReadRequest([box.ObjectId], [nameof(SampleBox.ShortestEdge), nameof(SampleBox.Edges)]) with { Units = units };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        var edge = (ObjectValue)result.Objects[0].Members[0].Value!;
        var edges = (CollectionValue)result.Objects[0].Members[1].Value!;
        using (Assert.Multiple())
        {
            await Assert.That(edge.Text).IsEqualTo(expectedText);
            await Assert.That(edge.Quantity!.InternalValue).IsEqualTo(1);
            await Assert.That(edges.FirstItems).IsEquivalentTo(expectedItems, CollectionOrdering.Matching);
            await Assert.That(edges.FirstQuantities!.Select(quantity => quantity!.InternalValue)).IsEquivalentTo([1d, 2d, 10d], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, new[] { "3048 mm", "-609.6 mm", "0 mm" })]
    [Arguments(QuantityUnitSystem.Metric, new[] { "3048 mm", "-609.6 mm", "0 mm" })]
    [Arguments(QuantityUnitSystem.Imperial, new[] { "10 ft", "-2 ft", "0 ft" })]
    public async Task Read_Point_HasCoordinatesInUnitsOfTheRequest(QuantityUnitSystem units, string[] expectedCoordinates, CancellationToken cancellationToken)
    {
        // Arrange
        var box = await _client.OpenAsync("Box", cancellationToken);
        var request = InspectionClient.CreateReadRequest([box.ObjectId], [nameof(SampleBox.Corner), nameof(SampleBox.Direction)]) with { Units = units };

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        var corner = (VectorValue)result.Objects[0].Members[0].Value!;
        var direction = (VectorValue)result.Objects[0].Members[1].Value!;
        using (Assert.Multiple())
        {
            await Assert.That(corner.Text).IsEqualTo("10, -2, 0");
            await Assert.That(corner.Quantities!.Select(static coordinate => coordinate.Text)).IsEquivalentTo(expectedCoordinates, CollectionOrdering.Matching);
            await Assert.That(corner.Quantities!.Select(static coordinate => coordinate.InternalValue)).IsEquivalentTo([10d, -2d, 0d], CollectionOrdering.Matching);
            await Assert.That(direction.Quantities).IsNull();
        }
    }

    [Test]
    public async Task Read_CollectionWithoutQuantities_HasNoList(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = await _client.OpenAsync("7", cancellationToken);
        var request = InspectionClient.CreateReadRequest([wallType.ObjectId], [nameof(SampleWallType.Layers)]);

        // Act
        var result = await _client.SendAsync(inspection => inspection.ReadMembersAsync(request, cancellationToken));

        // Assert
        await Assert.That(((CollectionValue)result.Objects[0].Members[0].Value!).FirstQuantities).IsNull();
    }

    [Test]
    [Arguments(QuantityUnitSystem.Project, "3048 mm")]
    [Arguments(QuantityUnitSystem.Metric, "3048 mm")]
    [Arguments(QuantityUnitSystem.Imperial, "10 ft")]
    public async Task Describe_ObjectWithQuantity_HasTheUnitsOfTheRequest(QuantityUnitSystem units, string expectedDescription, CancellationToken cancellationToken)
    {
        // Act
        var edge = await _client.SendAsync(inspection => inspection.OpenAsync(new OpenObjectRequest { Path = "Box.Edges[2]", Units = units }, cancellationToken));
        var description = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [edge.ObjectId], Units = units }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(edge.Name).IsEqualTo("SampleEdge");
            await Assert.That(edge.Description).IsEqualTo(expectedDescription);
            await Assert.That(((ObjectValue)edge.Value!).Quantity!.InternalValue).IsEqualTo(10);
            await Assert.That(description.Objects[0].Description).IsEqualTo(expectedDescription);
        }
    }

    [Test]
    public async Task Open_ObjectWithoutDocument_HasItsQuantity(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.CloseDocument(_client.Document);

        // Act
        var edge = await _client.OpenAsync("Box.ShortestEdge", cancellationToken);

        // Assert
        await Assert.That(edge.Description).IsEqualTo("304.8 mm");
    }

    [Test]
    public async Task Convert_NumberOfElement_ReceivesItsDocument(CancellationToken cancellationToken)
    {
        // Act
        var result = await ConvertAsync("42", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Length.Text).IsEqualTo("2 ft");
            await Assert.That(result.Angle.Unit).IsEqualTo("d:1");
        }
    }

    [Test]
    public async Task Convert_NumberWithoutOpenDocument_ReceivesNoDocument(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.CloseDocument(_client.Document);

        // Act
        var result = await ConvertAsync("Height", cancellationToken);

        // Assert
        await Assert.That(result.Angle.Unit).IsEqualTo("No document");
    }

    private async Task<ConvertNumberResult> ConvertAsync(string path, CancellationToken cancellationToken)
    {
        var inspectedObject = await _client.OpenAsync(path, cancellationToken);

        return await _client.SendAsync(inspection => inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = inspectedObject.ObjectId, Value = 2, Units = QuantityUnitSystem.Imperial }, cancellationToken));
    }
}
