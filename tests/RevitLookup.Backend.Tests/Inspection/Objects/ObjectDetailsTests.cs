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

using System.Text;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;
using CompoundStructureLayer = RevitLookup.Contracts.Inspection.Previews.CompoundStructureLayer;

namespace RevitLookup.Backend.Tests.Inspection.Objects;

internal sealed class ObjectDetailsTests : IDisposable
{
    private readonly InspectionClient _client = new(new DescriptorMapBuilder()
        .Add<SampleWallType>(static wallType => new SampleWallTypeDescriptor(wallType))
        .Add<SampleImage>(static _ => new SampleImageDescriptor())
        .Add<SampleWall>(static wall => new SampleElementDescriptor(wall))
        .Add<SampleRule>(static rule => new SampleRuleDescriptor(rule))
        .Build());

    private readonly SampleWall _wall;
    private readonly SampleWallType _wallType;

    public ObjectDetailsTests()
    {
        _wallType = _client.Document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.5) } });
        _wall = _client.Document.Add(new SampleWall { Id = 42 });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Open_Element_ContainsItsCommands(CancellationToken cancellationToken)
    {
        // Act
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Assert
        await Assert.That(wall.Actions.Select(static action => action.Id)).IsEquivalentTo(["select", "show", "delete"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Describe_OneObject_ChecksItsCommandsAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var result = await DescribeAsync([wall.ObjectId], cancellationToken);

        // Assert
        await Assert.That(result[0].Actions).IsNotEmpty();
        await Assert.That(_client.Elements.CheckedElements).IsEquivalentTo(new SampleElement[] { _wall, _wall });
    }

    [Test]
    public async Task Describe_SeveralObjects_ChecksNoCommand(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);
        var wallType = await _client.OpenAsync("7", cancellationToken);
        _client.Elements.CheckedElements.Clear();

        // Act
        var result = await DescribeAsync([wall.ObjectId, wallType.ObjectId], cancellationToken);

        // Assert
        await Assert.That(result.Select(static description => description.Actions.Count)).IsEquivalentTo([0, 0]);
        await Assert.That(_client.Elements.CheckedElements).IsEmpty();
    }

    [Test]
    [Arguments("7", PreviewKind.CompoundStructure)]
    [Arguments("42", null)]
    public async Task Open_Object_NamesItsDrawing(string path, PreviewKind? expectedKind, CancellationToken cancellationToken)
    {
        // Act
        var description = await _client.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(description.PreviewKind).IsEqualTo(expectedKind);
    }

    [Test]
    public async Task GetPreview_ObjectWithDrawing_ReturnsItsData(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = await _client.OpenAsync("7", cancellationToken);

        // Act
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wallType.ObjectId }, cancellationToken));

        // Assert
        var width = new QuantityValue { Value = 152.4, Unit = "mm", InternalValue = 0.5, Text = "152.4 mm" };
        var structure = await Assert.That(preview).IsTypeOf<CompoundStructurePreview>();
        await Assert.That(structure!.Layers).IsEquivalentTo([new CompoundStructureLayer { Function = "Brick", WidthMillimeters = 152.4, Width = width }]);
        await Assert.That(structure.Width).IsEqualTo(width);
    }

    [Test]
    public async Task GetPreview_ElementWithBox_ReturnsPositiveSides(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.Shape = new BoxModel(new ModelVector(1, 2, 0), new ModelVector(0, 0, 3), AxisOffset: 0.1);
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken));

        // Assert
        var shape = (ShapePreview)preview;
        using (Assert.Multiple())
        {
            await Assert.That(wall.PreviewKind).IsEqualTo(PreviewKind.Shape);
            await Assert.That((shape.ShapeKind, shape.DocumentId, shape.Path)).IsEqualTo((ShapeKind.BoundingBox, "d:1", "42"));
            await Assert.That(shape.Size!.Select(static side => side.Text)).IsEquivalentTo(["304.8 mm", "609.6 mm", "914.4 mm"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetPreview_ShapeWithoutSides_HasNoSize(CancellationToken cancellationToken)
    {
        // Arrange
        _wall.Shape = new PointModel(new ModelVector(1, 2, 3));
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken));

        // Assert
        await Assert.That(((ShapePreview)preview).Size).IsNull();
    }

    [Test]
    public async Task GetPreview_ImageWithoutDocument_ReceivesTheLimits(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.Objects["Icon"] = new SampleImage(4000, 3000);
        _client.Model.CloseDocument(_client.Document);
        var image = await _client.OpenAsync("Icon", cancellationToken);

        // Act
        var request = new GetPreviewRequest { ObjectId = image.ObjectId, MaxWidthPixels = 552, MaxHeightPixels = 316 };
        var preview = await _client.SendAsync(inspection => inspection.GetPreviewAsync(request, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(image.PreviewKind).IsEqualTo(PreviewKind.Image);
            await Assert.That(Encoding.UTF8.GetString(((ImagePreview)preview).Content)).IsEqualTo("552 × 316");
        }
    }

    [Test]
    public async Task Open_Rule_ContainsItsSummary(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Identifiers.Objects["Rule"] = new SampleRule(isEnabled: true, "The rule finds views with shadows.");

        // Act
        var rule = await _client.OpenAsync("Rule", cancellationToken);
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rule.Summary).IsEqualTo("The rule finds views with shadows.");
            await Assert.That(wall.Summary).IsNull();
        }
    }

    [Test]
    public async Task Open_Collection_CountsItsItems(CancellationToken cancellationToken)
    {
        // Act
        var layers = await _client.OpenAsync("7.Layers", cancellationToken);
        var layer = await _client.OpenAsync("7.Layers[0]", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(layers.ItemCount).IsEqualTo(1);
            await Assert.That(layer.ItemCount).IsNull();
        }
    }

    [Test]
    public async Task GetPreview_ObjectWithoutDrawing_FailsWithItsIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var exception = await Assert.That(async () => await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken))).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = wall.ObjectId });
    }

    [Test]
    public async Task GetPreview_DeletedElement_FailsWithObjectDeleted(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = await _client.OpenAsync("7", cancellationToken);
        _client.Document.Elements.Remove(_wallType.Id);

        // Act
        var exception = await Assert.That(async () => await _client.SendAsync(inspection => inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wallType.ObjectId }, cancellationToken))).Throws<ContractException>();

        // Assert
        await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([wallType.ObjectId]);
    }

    private async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var result = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken));

        return result.Objects;
    }
}
