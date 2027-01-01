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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Testing.Timing;

namespace RevitLookup.Backend.Tests.Geometry;

internal sealed class GeometryServiceTests : IDisposable
{
    private static readonly ShapeStyle BlueStyle = new() { Color = "#1E90FF", TransparencyPercent = 20 };

    private readonly InspectionClient _client = new();
    private readonly GeometryService<SampleDocument> _geometry;
    private readonly List<GeometryState> _states = [];
    private readonly FakeRevitViews _views = new();

    public GeometryServiceTests()
    {
        _geometry = ActivatorUtilities.CreateInstance<GeometryService<SampleDocument>>(_client.Services, _views, NullLogger<GeometryService<SampleDocument>>.Instance);
        _geometry.Changed += (_, state) => _states.Add(state);
    }

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Elements[201].Shape = new BoxModel(ModelVector.Zero, new ModelVector(10, 1, 8), AxisOffset: 0);
        _client.Document.Elements[202].Shape = new CurveModel(ShapeKind.Curve, [ModelVector.Zero, new ModelVector(10, 0, 0)]);
    }

    [After(Test)]
    public void Dispose()
    {
        _geometry.Dispose();
        _client.Dispose();
    }

    [Test]
    public async Task Draw_Element_ReportsVisibleShape(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);

        // Act
        var result = await DrawAsync(objectId, BlueStyle, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_views.Shapes[0].Document).IsSameReferenceAs(_client.Document);
            await Assert.That(_views.RefreshedDocumentIds).IsEquivalentTo(["d:1"]);
            await Assert.That(_states).Count().IsEqualTo(1);
            await Assert.That(_states[0].Shapes).IsEquivalentTo([
                new DrawnShape { ShapeId = result.ShapeId, ObjectId = objectId, ShapeKind = ShapeKind.BoundingBox, DocumentId = "d:1", Path = "201", Name = SampleBuilding.BrickTypeName }
            ]);
        }
    }

    [Test]
    public async Task Draw_ObjectWithoutGeometry_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("301", cancellationToken);

        // Act
        var exception = await Assert.That(async () => await DrawAsync(objectId, BlueStyle, cancellationToken)).Throws<ContractException>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = objectId });
            await Assert.That(_states).IsEmpty();
        }
    }

    [Test]
    public async Task Draw_ColorOfVisibleShape_ChangesOnlyStyle(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);
        var firstResult = await DrawAsync(objectId, BlueStyle, cancellationToken);
        var drawing = _views.Shapes[0].Drawing;

        // Act
        var secondResult = await DrawAsync(objectId, BlueStyle with { Color = "#FF0000" }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondResult).IsEqualTo(firstResult);
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_views.Shapes[0].Styles[0]).IsEqualTo(new LayerStyle(0xFF, 0, 0, Transparency: 0.2, IsVisible: true));
            await Assert.That(_views.Shapes[0].Drawing).IsSameReferenceAs(drawing).Because("a color doesn't change the vertices");
            await Assert.That(_views.RefreshedDocumentIds).Count().IsEqualTo(2);
            await Assert.That(_states).Count().IsEqualTo(1).Because("the list of the shapes is the same");
        }
    }

    [Test]
    public async Task Draw_SizeOfVisibleShape_ReplacesLayers(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("202", cancellationToken);
        await DrawAsync(objectId, BlueStyle, cancellationToken);
        var drawing = _views.Shapes[0].Drawing;

        // Act
        await DrawAsync(objectId, BlueStyle with { DiameterMillimeters = 100 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_views.Shapes[0].Drawing).IsNotSameReferenceAs(drawing);
        }
    }

    [Test]
    public async Task Draw_ReleasedObjectOfVisibleShape_ChangesShape(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);
        await DrawAsync(objectId, BlueStyle, cancellationToken);
        _client.Objects.Registry.Release([objectId]);

        // Act
        await DrawAsync(objectId, BlueStyle with { TransparencyPercent = 80 }, cancellationToken);

        // Assert
        await Assert.That(_views.Shapes[0].Styles[0].Transparency).IsEqualTo(0.8);
    }

    [Test]
    public async Task Draw_SamePathAgain_UpdatesGeometry(CancellationToken cancellationToken)
    {
        // Arrange
        var firstObjectId = await OpenAsync("201", cancellationToken);
        var firstResult = await DrawAsync(firstObjectId, BlueStyle, cancellationToken);
        _client.Document.Elements[201].Shape = new BoxModel(ModelVector.Zero, new ModelVector(20, 1, 8), AxisOffset: 0);
        var drawing = _views.Shapes[0].Drawing;

        // Act
        var secondResult = await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        var drawingOfSecondObject = _views.Shapes[0].Drawing;
        await DrawAsync(firstObjectId, BlueStyle, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondResult).IsEqualTo(firstResult);
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(drawingOfSecondObject).IsNotSameReferenceAs(drawing).Because("the element changed");
            await Assert.That(_views.Shapes[0].Drawing).IsSameReferenceAs(drawingOfSecondObject);
        }
    }

    [Test]
    public async Task Draw_InvalidColor_AddsNoShape(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);

        // Act
        await Assert.That(async () => await DrawAsync(objectId, BlueStyle with { Color = "blue" }, cancellationToken)).ThrowsException();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).IsEmpty();
            await Assert.That(_states).IsEmpty();
        }
    }

    [Test]
    public async Task Draw_LinkedDocument_AddsShapeToHostViews(CancellationToken cancellationToken)
    {
        // Arrange
        var link = _client.Model.OpenDocument("d:link");
        link.Add(new SampleElement { Id = 1, Shape = new PointModel(ModelVector.Zero) });
        _views.ViewDocuments.Add(link, _client.Document);
        var linkedObject = await _client.OpenAsync("1", cancellationToken, "d:link");

        // Act
        await DrawAsync(linkedObject.ObjectId, BlueStyle, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes[0].Document).IsSameReferenceAs(_client.Document);
            await Assert.That(_states[0].Shapes[0].DocumentId).IsEqualTo("d:link");
        }
    }

    [Test]
    public async Task Hide_OneShape_PreservesOther(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        var curve = await DrawAsync(await OpenAsync("202", cancellationToken), BlueStyle, cancellationToken);

        // Act
        await RunAsync(_geometry.HideAsync(new HideShapesRequest { ShapeIds = [wall.ShapeId] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_states[^1].Shapes.Select(shape => shape.ShapeId)).IsEquivalentTo([curve.ShapeId]);
        }
    }

    [Test]
    public async Task Hide_DrawnShape_RefreshesViews(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        _views.RefreshedDocumentIds.Clear();

        // Act
        await RunAsync(_geometry.HideAsync(new HideShapesRequest { ShapeIds = [wall.ShapeId] }, cancellationToken));

        // Assert
        await Assert.That(_views.RefreshedDocumentIds).IsEquivalentTo(["d:1"]);
    }

    [Test]
    public async Task Hide_UnknownShape_RaisesNoChange(CancellationToken cancellationToken)
    {
        // Act
        await RunAsync(_geometry.HideAsync(new HideShapesRequest { ShapeIds = ["s:99"] }, cancellationToken));

        // Assert
        await Assert.That(_states).IsEmpty();
    }

    [Test]
    public async Task CloseDocument_DrawnShapes_RemovesOnlyItsShapes(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Shape = new PointModel(ModelVector.Zero) });
        await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        var secondObject = await _client.OpenAsync("1", cancellationToken, "d:2");
        await DrawAsync(secondObject.ObjectId, BlueStyle, cancellationToken);

        // Act
        _client.Model.CloseDocument(_client.Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes.Select(shape => shape.Document.Id)).IsEquivalentTo(["d:2"]);
            await Assert.That(_states[^1].Shapes.Select(shape => shape.DocumentId)).IsEquivalentTo(["d:2"]);
        }
    }

    [Test]
    public async Task CloseDocument_Link_RemovesItsShapeFromHostViews(CancellationToken cancellationToken)
    {
        // Arrange
        var link = _client.Model.OpenDocument("d:link");
        link.Add(new SampleElement { Id = 1, Shape = new PointModel(ModelVector.Zero) });
        _views.ViewDocuments.Add(link, _client.Document);
        await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        var linkedObject = await _client.OpenAsync("1", cancellationToken, "d:link");
        await DrawAsync(linkedObject.ObjectId, BlueStyle, cancellationToken);

        // Act
        _client.Model.CloseDocument(link);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_states[^1].Shapes.Select(static shape => shape.Path)).IsEquivalentTo(["201"]);
        }
    }

    [Test]
    public async Task Delete_DrawnElement_ShapeIsVisible(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);
        await DrawAsync(objectId, BlueStyle, cancellationToken);
        _client.Document.Elements.Remove(201);

        // Act
        await DrawAsync(objectId, BlueStyle with { Color = "#00FF00" }, cancellationToken);

        // Assert
        await Assert.That(_views.Shapes[0].Styles[0].Green).IsEqualTo((byte)0xFF).Because("the drawing is a copy of the geometry");
    }

    [Test]
    public async Task Fail_DrawingOfView_RemovesShapeAndReportsMessage(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);
        var result = await DrawAsync(objectId, BlueStyle, cancellationToken);

        // Act
        _views.Shapes[0].Fail(new InvalidOperationException("The buffer is invalid."));
        var shapeCountDuringDrawing = _views.Shapes.Count;
        _client.RevitThread.RunAll();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(shapeCountDuringDrawing).IsEqualTo(1).Because("Revit doesn't permit the removal during the drawing");
            await Assert.That(_views.Shapes).IsEmpty();
            await Assert.That(_states[^1].Shapes).Count().IsEqualTo(1);
            await Assert.That(_states[^1].Shapes[0].ShapeId).IsEqualTo(result.ShapeId);
            await Assert.That(_states[^1].Shapes[0].ErrorMessage).IsEqualTo("The buffer is invalid.");
        }
    }

    [Test]
    public async Task Draw_FailedShape_ShowsItAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = await OpenAsync("201", cancellationToken);
        await DrawAsync(objectId, BlueStyle, cancellationToken);
        _views.Shapes[0].Fail(new InvalidOperationException("The buffer is invalid."));
        _client.RevitThread.RunAll();

        // Act
        await DrawAsync(objectId, BlueStyle, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_views.Shapes).Count().IsEqualTo(1);
            await Assert.That(_states[^1].Shapes).Count().IsEqualTo(1);
            await Assert.That(_states[^1].Shapes[0].ErrorMessage).IsNull();
        }
    }

    [Test]
    public async Task Dispose_DrawnShapes_ClearsViews(CancellationToken cancellationToken)
    {
        // Arrange
        await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);
        await DrawAsync(await OpenAsync("202", cancellationToken), BlueStyle, cancellationToken);

        // Act
        _geometry.Dispose();
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(_views.Shapes).IsEmpty();
    }

    [Test]
    public async Task Dispose_BlockedRevit_ClearsViewsAfterDialog(CancellationToken cancellationToken)
    {
        // Arrange
        await DrawAsync(await OpenAsync("201", cancellationToken), BlueStyle, cancellationToken);

        // Act
        _geometry.Dispose();
        _client.TimeProvider.Advance(TimeSpan.FromMinutes(1));

        // Assert
        await Polling.WaitUntilAsync(() =>
        {
            _client.RevitThread.RunAll();

            return _views.Shapes.Count == 0;
        }, cancellationToken);
    }

    private async Task<string> OpenAsync(string path, CancellationToken cancellationToken)
    {
        return (await _client.OpenAsync(path, cancellationToken)).ObjectId;
    }

    private Task<DrawShapeResult> DrawAsync(string objectId, ShapeStyle style, CancellationToken cancellationToken)
    {
        return _client.CompleteAsync(_geometry.DrawAsync(new DrawShapeRequest { ObjectId = objectId, Style = style }, cancellationToken));
    }

    private async Task RunAsync(Task response)
    {
        _client.RevitThread.RunAll();

        await response;
    }
}
