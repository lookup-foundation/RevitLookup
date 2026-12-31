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

using Autodesk.Revit.DB;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedUnitsTests
{
    private const string Wall = "875211";
    private const string Solid = $"{Wall}.Geometry[\"Active view\"][0]";

    [Test]
    [Arguments(false, UnitSystem.Project, UnitSystem.Metric)]
    [Arguments(true, UnitSystem.Project, UnitSystem.Imperial)]
    [Arguments(true, UnitSystem.Metric, UnitSystem.Metric)]
    [Arguments(false, UnitSystem.Imperial, UnitSystem.Imperial)]
    public async Task Read_VectorsOfFace_HasRequestedUnitsOnlyForPoint(bool isImperialProject, UnitSystem units, UnitSystem expectedUnits, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.ChangeUnits(isImperialProject ? ProjectUnits.Imperial : ProjectUnits.Metric);
        var face = await connection.OpenAsync($"{Solid}.Faces[0]", cancellationToken);
        var request = new ReadMembersRequest { ObjectIds = [face.ObjectId], MemberPaths = ["Origin", "FaceNormal", "XVector"], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = units };

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);

        // Assert
        var vectors = result.Objects[0].Members.Select(static member => (VectorValue)member.Value!).ToArray();
        var expectedCoordinates = new[] { vectors[0].X, vectors[0].Y, vectors[0].Z }.Select(coordinate => ConvertLength(coordinate, expectedUnits));
        using (Assert.Multiple())
        {
            await Assert.That(vectors[0].Quantities!).IsEquivalentTo(expectedCoordinates, CollectionOrdering.Matching);
            await Assert.That(vectors.Skip(1)).All(static direction => direction.Quantities is null);
        }
    }

    [Test]
    [Arguments(Solid, "Solid")]
    [Arguments($"{Solid}.Faces[0]", "PlanarFace")]
    [Arguments($"{Solid}.Edges[0]", "Edge")]
    [Arguments($"{Wall}.Location.Curve", "Line")]
    [Arguments($"{Solid}.Faces[0].GetEdgesAsCurveLoops()[0]", "CurveLoop")]
    public async Task Describe_ObjectWithQuantity_HasNameOfClassAndRequestedUnits(string path, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var metric = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = path }, cancellationToken);
        var imperial = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [metric.ObjectId], Units = UnitSystem.Imperial }, cancellationToken);

        // Assert
        var metricQuantity = ((ObjectValue)metric.Value!).Quantity!;
        var imperialQuantity = ((ObjectValue)imperial.Objects[0].Value!).Quantity!;
        using (Assert.Multiple())
        {
            await Assert.That(metric.Name).IsEqualTo(expectedName);
            await Assert.That(metric.Description).IsEqualTo(metricQuantity.Text);
            await Assert.That(metricQuantity.Unit).StartsWith("m");
            await Assert.That(imperial.Objects[0].Description).IsEqualTo(imperialQuantity.Text);
            await Assert.That(imperialQuantity.Unit).IsIn("Feet and fractional inches", "SF", "CF");
            await Assert.That(imperialQuantity.InternalValue).IsEqualTo(metricQuantity.InternalValue);
        }
    }

    [Test]
    public async Task GetPreview_ImperialUnits_AddsThemToFixedMillimeters(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var structure = (CompoundStructurePreview)await GetPreviewAsync(Wall);
        var room = (RoomBoundaryPreview)await GetPreviewAsync($"{connection.Addin.Revit.Session.ActiveDocument!.GetElements("Rooms")[0].Id}");
        var sheet = (SheetPreview)await GetPreviewAsync($"{connection.Addin.Revit.Session.ActiveDocument!.GetElements("Sheets")[0].Id}");
        var box = (ShapePreview)await GetPreviewAsync($"{Wall}.BoundingBox[\"Model\"]");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(structure.Layers.Select(static layer => Math.Round(layer.Width.InternalValue * 304.8, 9))).IsEquivalentTo(structure.Layers.Select(static layer => Math.Round(layer.WidthMillimeters, 9)), CollectionOrdering.Matching);
            await Assert.That(structure.Width.Text).IsEqualTo(ConvertLength(SampleQuantity.FromMillimeters(connection.Addin.Revit.Session.ActiveDocument!.Walls[0].WidthMillimeters).InternalValue, UnitSystem.Imperial).Text);
            await Assert.That(room.Area.Unit).IsEqualTo("SF");
            await Assert.That(sheet.Width.Value * 304.8).IsEqualTo(sheet.WidthMillimeters).Within(1e-9);
            await Assert.That(sheet.Height.Value * 304.8).IsEqualTo(sheet.HeightMillimeters).Within(1e-9);
            await Assert.That(box.Size!.Select(static side => Math.Round(side.Value * 304.8, 3))).IsEquivalentTo(GetSize(box.Points), CollectionOrdering.Matching);
        }

        static double[] GetSize(IReadOnlyList<ShapePoint> points)
        {
            return [Math.Round(points[1].XMillimeters - points[0].XMillimeters, 3), Math.Round(points[1].YMillimeters - points[0].YMillimeters, 3), Math.Round(points[1].ZMillimeters - points[0].ZMillimeters, 3)];
        }

        async Task<ObjectPreview> GetPreviewAsync(string path)
        {
            var description = await connection.OpenAsync(path, cancellationToken);

            return await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = description.ObjectId, Units = UnitSystem.Imperial }, cancellationToken);
        }
    }

    [Test]
    public async Task Convert_Number_ReturnsItsMeanings(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var metric = await ConvertAsync(UnitSystem.Project);
        var imperial = await ConvertAsync(UnitSystem.Imperial);

        // Assert
        await Assert.That(metric).IsEquivalentTo(["304.8 mm", "0.09290304 m²", "0.028316846592 m³", "57.2957795130823°"], CollectionOrdering.Matching);
        await Assert.That(imperial).IsEquivalentTo(["1' - 0\"", "1 SF", "1 CF", "57.2957795130823°"], CollectionOrdering.Matching);

        async Task<IEnumerable<string>> ConvertAsync(UnitSystem units)
        {
            var result = await connection.Client.Inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = wall.ObjectId, Value = 1, Units = units }, cancellationToken);

            return [result.Length.Text, result.Area.Text, result.Volume.Text, result.Angle.Text];
        }
    }

    private static QuantityValue ConvertLength(double feet, UnitSystem units)
    {
        return new QuantityConverter<Document>(new RevitUnits(), document: null, units).Convert(feet, QuantityKind.Length);
    }
}
