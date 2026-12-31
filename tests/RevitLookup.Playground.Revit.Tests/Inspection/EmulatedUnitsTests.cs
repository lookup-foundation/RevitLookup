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

using System.Globalization;
using System.Threading.Channels;
using Autodesk.Revit.DB;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Assertions.Enums;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Playground.Revit.Tests.Inspection;

internal sealed class EmulatedUnitsTests
{
    private const string Wall = "875211";
    private const string Height = "Parameters[\"Unconnected Height\"]";
    private const string Solid = $"{Wall}.Geometry[\"Active view\"][0]";

    [Test]
    [Arguments(false, UnitSystem.Project, UnitSystem.Metric)]
    [Arguments(true, UnitSystem.Project, UnitSystem.Imperial)]
    [Arguments(true, UnitSystem.Metric, UnitSystem.Metric)]
    [Arguments(false, UnitSystem.Imperial, UnitSystem.Imperial)]
    public async Task Read_Parameter_HasRequestedUnits(bool isImperialProject, UnitSystem units, UnitSystem expectedUnits, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.ChangeUnits(isImperialProject ? ProjectUnits.Imperial : ProjectUnits.Metric);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var request = new ReadMembersRequest { ObjectIds = [wall.ObjectId], MemberPaths = [Height], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = units };

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value!.Text).IsEqualTo(ConvertLength(GetHeight(connection), expectedUnits).Text);
    }

    [Test]
    [Arguments("Parameters")]
    [Arguments("ParametersMap")]
    [Arguments("GetOrderedParameters()")]
    public async Task Read_ParameterOfCollection_HasRequestedUnits(string member, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var collection = await connection.OpenAsync($"{Wall}.{member}", cancellationToken);
        var request = new ReadMembersRequest { ObjectIds = [collection.ObjectId], MemberPaths = [Height], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = UnitSystem.Imperial };

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);
        var conversions = await connection.Client.Inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = collection.ObjectId, Value = 1, Units = UnitSystem.Imperial }, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value!.Text).IsEqualTo(ConvertLength(GetHeight(connection), UnitSystem.Imperial).Text);
        await Assert.That(conversions.Length.Text).IsEqualTo("1' - 0\"");
    }

    [Test]
    [Arguments("Walls")]
    [Arguments("Rooms")]
    [Arguments("Ducts")]
    public async Task Read_ParametersInOtherUnits_HaveSameInternalValues(string category, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var element = connection.Addin.Revit.Session.ActiveDocument!.GetElements(category).MaxBy(static element => element.Parameters.Count(IsQuantity))!;
        var description = await connection.OpenAsync($"{element.Id}", cancellationToken);
        var paths = element.Parameters.Where(IsQuantity).Select(static parameter => $"Parameters[\"{parameter.Identifier}\"]").ToArray();

        // Act
        var metric = await ReadAsync(UnitSystem.Metric);
        var imperial = await ReadAsync(UnitSystem.Imperial);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(metric.Select(static quantity => quantity.Unit)).IsNotEmpty().And.ContainsOnly(static unit => unit is "mm" or "m²" or "m³" or "°");
            await Assert.That(imperial.Select(static quantity => quantity.Unit)).ContainsOnly(static unit => unit is "Feet and fractional inches" or "SF" or "CF" or "°");
            await Assert.That(imperial.Select(static quantity => quantity.InternalValue)).IsEquivalentTo(metric.Select(static quantity => quantity.InternalValue), CollectionOrdering.Matching);
        }

        static bool IsQuantity(SampleParameter parameter) => parameter.Value is SampleQuantity;

        async Task<QuantityValue[]> ReadAsync(UnitSystem units)
        {
            var request = new ReadMembersRequest { ObjectIds = [description.ObjectId], MemberPaths = paths, MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = units };
            var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);

            return [.. result.Objects[0].Members.Select(static member => (QuantityValue)member.Value!)];
        }
    }

    [Test]
    public async Task Read_AsDouble_HasRequestedUnits(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var parameter = await connection.OpenAsync($"{Wall}.{Height}", cancellationToken);
        var request = new ReadMembersRequest { ObjectIds = [parameter.ObjectId], MemberPaths = ["AsDouble()"], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = UnitSystem.Imperial };

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value).IsEqualTo(ConvertLength(GetHeight(connection), UnitSystem.Imperial));
    }

    [Test]
    [Arguments(false, UnitSystem.Project, "m²")]
    [Arguments(true, UnitSystem.Project, "SF")]
    [Arguments(true, UnitSystem.Metric, "m²")]
    [Arguments(false, UnitSystem.Imperial, "SF")]
    public async Task Read_FacesOfSolid_HaveDifferentAreasInRequestedUnits(bool isImperialProject, UnitSystem units, string expectedUnit, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.ChangeUnits(isImperialProject ? ProjectUnits.Imperial : ProjectUnits.Metric);
        var solid = await connection.OpenAsync(Solid, cancellationToken);
        var request = new ReadMembersRequest { ObjectIds = [solid.ObjectId], MemberPaths = ["Faces"], MaxItemCount = 100, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = units };

        // Act
        var result = await connection.Client.Inspection.ReadMembersAsync(request, cancellationToken);

        // Assert
        var faces = (CollectionValue)result.Objects[0].Members[0].Value!;
        using (Assert.Multiple())
        {
            await Assert.That(faces.FirstQuantities!.Select(static area => area!.Unit)).ContainsOnly(unit => unit == expectedUnit);
            await Assert.That(faces.FirstQuantities!.Select(static area => area!.InternalValue).Distinct().Count()).IsGreaterThan(2);
            await Assert.That(faces.FirstItems).IsEquivalentTo(faces.FirstQuantities!.Select(static area => $"PlanarFace, {area!.Text}"), CollectionOrdering.Matching);
        }
    }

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
        var request = new ReadMembersRequest { ObjectIds = [face.ObjectId], MemberPaths = ["Origin", "FaceNormal", "XVector", "YVector"], MaxItemCount = 3, MaxTextLength = 100, TimeLimitMilliseconds = 1000, Units = units };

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

        static double[] GetSize(IReadOnlyList<ShapePoint> points) => [Math.Round(points[1].XMillimeters - points[0].XMillimeters, 3), Math.Round(points[1].YMillimeters - points[0].YMillimeters, 3), Math.Round(points[1].ZMillimeters - points[0].ZMillimeters, 3)];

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

    [Test]
    public async Task ChangeUnits_TwoProjects_ChangesAndReportsActiveProject(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var revit = connection.Addin.Revit;
        var otherProject = revit.Session.Documents[0];
        var project = revit.OpenDocument(ModelSize.Medium);
        var documents = Channel.CreateUnbounded<OpenDocument>();
        connection.Client.Session.UnitsChanged += (_, document) => documents.Writer.TryWrite(document);

        // Act
        revit.ChangeUnits(ProjectUnits.Imperial);
        var documentOfChange = await documents.Reader.ReadAsync(cancellationToken);
        var height = await ReadHeightAsync(project);
        var otherHeight = await ReadHeightAsync(otherProject);
        revit.Undo();
        var documentOfUndo = await documents.Reader.ReadAsync(cancellationToken);
        var heightAfterUndo = await ReadHeightAsync(project);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((documentOfChange.Id, documentOfUndo.Id)).IsEqualTo((project.Id, project.Id));
            await Assert.That(height).Contains("' - ");
            await Assert.That(otherHeight).EndsWith(" mm");
            await Assert.That(heightAfterUndo).EndsWith(" mm");
        }

        async Task<string> ReadHeightAsync(SampleDocument document)
        {
            var wall = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = Wall, DocumentId = document.Id }, cancellationToken);
            var members = await connection.ReadAsync(wall.ObjectId, cancellationToken, Height);

            return members[0].Value!.Text;
        }
    }

    [Test]
    public async Task Undo_ProjectUnits_ChangesOnlyItsProject(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var revit = connection.Addin.Revit;
        var firstProject = revit.Session.Documents[0];
        revit.ChangeUnits(ProjectUnits.Imperial);
        var secondProject = revit.OpenDocument(ModelSize.Empty);

        // Act
        var canUndoSecondProject = revit.CanUndo;
        revit.Undo();
        var unitsAfterUndoInSecondProject = firstProject.Units;
        revit.ActivateDocument(firstProject);
        var transactionName = revit.LastTransactionName;
        revit.Undo();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondProject.Units).IsSameReferenceAs(ProjectUnits.Metric).Because("each new project is metric");
            await Assert.That(canUndoSecondProject).IsFalse();
            await Assert.That(unitsAfterUndoInSecondProject).IsSameReferenceAs(ProjectUnits.Imperial);
            await Assert.That(transactionName).IsEqualTo("Project Units");
            await Assert.That(firstProject.Units).IsSameReferenceAs(ProjectUnits.Metric);
            await Assert.That(revit.CanUndo).IsFalse();
        }
    }

    [Test]
    public async Task Write_ImperialProject_ReadsFeetAndInches(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.ChangeUnits(ProjectUnits.Imperial);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [new MemberChange { ObjectId = wall.ObjectId, MemberPath = Height, Value = "10' - 6\"" }], MaxItemCount = 3, MaxTextLength = 100 }, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value).IsEqualTo(new QuantityValue { Value = 10.5, Unit = "Feet and fractional inches", InternalValue = 10.5, Text = "10' - 6\"" });
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Find_ConditionOnLength_HasUnitsOfProject(bool isImperial, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var units = isImperial ? ProjectUnits.Imperial : ProjectUnits.Metric;
        connection.Addin.Revit.ChangeUnits(units);
        var condition = string.Create(CultureInfo.InvariantCulture, $"Unconnected Height={ConvertLength(GetHeight(connection), isImperial ? UnitSystem.Imperial : UnitSystem.Metric).Value}");

        // Act
        var result = await connection.Client.Search.FindAsync(new FindElementsRequest { Category = "Walls", Conditions = [condition], Skip = 0, Take = 1 }, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Path).IsEqualTo(Wall);
    }

    private static double GetHeight(EmulatedConnection connection)
    {
        return connection.Addin.Revit.Session.ActiveDocument!.Walls[0].Object.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)!.AsDouble();
    }

    private static QuantityValue ConvertLength(double feet, UnitSystem units)
    {
        return new QuantityConverter(new Units(units is UnitSystem.Imperial ? ProjectUnits.Imperial : ProjectUnits.Metric)).Convert(feet, SpecTypeId.Length);
    }
}
