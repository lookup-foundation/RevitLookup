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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedInspectionTests
{
    private const string Wall = "875211";
    private const string Room = "675211";

    [Test]
    [Arguments($"{Wall}.WallType.GetCompoundStructure()", "Autodesk.Revit.DB.CompoundStructure", "CompoundStructure")]
    [Arguments($"{Wall}.Parameters[\"Length\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "CURVE_ELEM_LENGTH")]
    [Arguments($"{Wall}.Parameters[\"CURVE_ELEM_LENGTH\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "CURVE_ELEM_LENGTH")]
    [Arguments($"{Wall}.Parameters[\"Studs at 16\\\"\"].Definition", "Autodesk.Revit.DB.InternalDefinition", "Studs at 16\"")]
    [Arguments("575211.Color", "Autodesk.Revit.DB.Color", "#AA5C46")]
    [Arguments($"{Wall}.Parameters[\"Length\"].GetUnitTypeId()", "Autodesk.Revit.DB.ForgeTypeId", "autodesk.unit.unit:millimeters-1.0.0")]
    [Arguments($"{Wall}.Geometry[\"Active view\"][0].Faces[2]", "Autodesk.Revit.DB.PlanarFace", "PlanarFace")]
    [Arguments($"{Room}.Level", "Autodesk.Revit.DB.Level", "Level 1")]
    [Arguments("Document.ActiveView", "Autodesk.Revit.DB.ViewPlan", "Floor Plan: Level 1")]
    [Arguments("Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]", "Autodesk.Windows.RibbonButton", "Wall")]
    [Arguments("Commands[\"ArchitecturalWall\"]", "Autodesk.Revit.UI.RevitCommandId", "Architectural Wall")]
    public async Task Open_Path_ReturnsObject(string path, string expectedType, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var sameObject = await connection.OpenAsync(openObject.Path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openObject.Type).IsEqualTo(expectedType);
            await Assert.That(openObject.Name).IsEqualTo(expectedName);
            await Assert.That(sameObject.Type).IsEqualTo(expectedType);
        }
    }

    [Test]
    public async Task Open_PathOfCategoryFromParameter_ReturnsCategory(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var parameters = await connection.ReadAsync(wall.ObjectId, cancellationToken, "Parameters[\"ELEM_CATEGORY_PARAM\"]");
        var description = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [((ObjectValue)parameters[0].Value!).ObjectId] }, cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(description.Objects[0].Path, cancellationToken);

        // Assert
        await Assert.That((openObject.Type, openObject.Name)).IsEqualTo(("Autodesk.Revit.DB.Category", "Walls"));
    }

    [Test]
    public async Task Describe_Wall_ContainsClassesPreviewAndActions(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wall.BaseTypes.Take(2)).IsEquivalentTo(["Autodesk.Revit.DB.HostObject", "Autodesk.Revit.DB.Element"]);
            await Assert.That(wall.Element).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = 875211 });
            await Assert.That(wall.PreviewKind).IsEqualTo(PreviewKind.CompoundStructure);
            await Assert.That(wall.Actions.Select(static action => action.Id)).IsEquivalentTo(["select", "show", "delete"], CollectionOrdering.Matching);
            await Assert.That(wall.Actions[^1]).IsEqualTo(new ObjectAction { Id = "delete", Name = "Delete", Shortcut = "Delete", CanExecute = true, ChangesModel = true });
        }
    }

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task Describe_RevitVersion_ContainsOnlyItsActions(int revitVersion, bool canSelectGeometry, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var face = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0]", cancellationToken);

        // Assert
        await Assert.That(face.Actions.Any(static action => action.Id == "select")).IsEqualTo(canSelectGeometry);
    }

    [Test]
    [Arguments("Application")]
    [Arguments("Document")]
    [Arguments("UIApplication")]
    public async Task Read_ObjectWithEvents_NamesTheirHandlers(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var members = await connection.ReadAsync(openObject.ObjectId, cancellationToken);
        var events = members.Where(static member => member.Kind is MemberKind.Event).ToArray();

        // Assert
        await Assert.That(events).IsNotEmpty();
        await Assert.That(events.Where(static member => member.Value?.Text is not { } name || !name.Contains("EventHandler", StringComparison.Ordinal) || name.Any(static letter => letter is '.' or '`' or '[')).Select(static member => member.Name)).IsEmpty();
    }

    [Test]
    public async Task GetItems_CurveLoop_ReturnsItsCurves(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var curveLoop = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0].GetEdgesAsCurveLoops()[0]", cancellationToken);

        // Act
        var items = await connection.Client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = curveLoop.ObjectId }, cancellationToken);
        var curves = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(curveLoop.ItemCount).IsEqualTo(4);
            await Assert.That(((ObjectValue)curveLoop.Value!).Quantity).IsNotNull();
            await Assert.That(curves.Objects.Select(static curve => curve.Type)).IsEquivalentTo(Enumerable.Repeat("Autodesk.Revit.DB.Line", 4));
            await Assert.That(curves.Objects.Select(static curve => ((ObjectValue)curve.Value!).Quantity)).DoesNotContain((QuantityValue?)null);
        }
    }

    [Test]
    public async Task Evaluate_LookupParameter_ReturnsParameterOfElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var member = await EvaluateAsync(connection, wall, "LookupParameter", ["Comments"], cancellationToken);
        var otherMember = await EvaluateAsync(connection, wall, "LookupParameter", ["Missing"], cancellationToken);
        var uncalledMember = await EvaluateAsync(connection, wall, "LookupParameter", [], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((member.Value as ObjectValue)?.Text).IsEqualTo("Comments");
            await Assert.That(otherMember.Value).IsTypeOf<NullValue>();
            await Assert.That(uncalledMember.State).IsEqualTo(MemberState.ArgumentsRequired);
        }
    }

    [Test]
    public async Task Evaluate_GetElement_SelectsOverloadByArgument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        var wall = connection.Addin.Revit.Session.ActiveDocument!.Walls[0];

        // Act
        var memberById = await EvaluateAsync(connection, document, "GetElement", [$"{wall.Id}"], cancellationToken);
        var memberByUniqueId = await EvaluateAsync(connection, document, "GetElement", [wall.UniqueId], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(memberById.Parameters![0].Type).IsEqualTo("Autodesk.Revit.DB.ElementId");
            await Assert.That(memberByUniqueId.Parameters![0].Type).IsEqualTo("System.String");
            await Assert.That(memberById.Value!.Text).IsEqualTo(memberByUniqueId.Value!.Text);
        }
    }

    [Test]
    public async Task Read_SharedParametersWithSameName_HaveDifferentPaths(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var parameters = result.Members.Where(static member => member is { Kind: MemberKind.Parameter, Name: "Fire Compartment" }).ToArray();
        var expectedTexts = connection.Addin.Revit.Session.ActiveDocument!.Walls[0].Parameters.Where(static parameter => parameter.Name == "Fire Compartment").Select(static parameter => parameter.ValueText!);

        // Act
        var members = await connection.ReadAsync(wall.ObjectId, cancellationToken, [.. parameters.Select(InspectionPath.CreateMemberPath)]);
        var parameter = await connection.OpenAsync($"{Wall}.{InspectionPath.CreateMemberPath(parameters[1])}", cancellationToken);
        var guid = await connection.ReadAsync(parameter.ObjectId, cancellationToken, "GUID");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(members.Select(static member => member.Value!.Text)).IsEquivalentTo(expectedTexts, CollectionOrdering.Matching);
            await Assert.That(guid[0].Value!.Text).IsEqualTo(parameters[1].Guid!.Value.ToString());
        }
    }

    [Test]
    public async Task GetMembers_ParameterWithUniqueName_HasNoGuid(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);

        // Assert
        await Assert.That(result.Members.Where(static member => member.Guid is not null).Select(static member => member.Name)).IsEquivalentTo(["Fire Compartment", "Fire Compartment"]);
    }

    [Test]
    public async Task GetPreview_WallAndRoom_ReturnsDrawings(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var room = await connection.OpenAsync(Room, cancellationToken);
        var width = await connection.ReadAsync(wall.ObjectId, cancellationToken, "WallType.Parameters[\"Width\"]");

        // Act
        var wallPreview = (CompoundStructurePreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken);
        var roomPreview = (RoomBoundaryPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = room.ObjectId }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallPreview.Layers.Sum(static layer => layer.WidthMillimeters)).IsEqualTo(((QuantityValue)width[0].Value!).Value).Within(1e-9);
            await Assert.That(wallPreview.Layers.Select(static layer => layer.MaterialElement)).DoesNotContain(static material => material is null);
            await Assert.That(roomPreview.Loops.Single().Segments).Count().IsEqualTo(4);
        }
    }

    [Test]
    public async Task GetMembers_Wall_ContainsGroupsAndIdentifiersOfParameters(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = wall.ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var parameters = result.Members.Where(static member => member.Kind is MemberKind.Parameter).ToArray();
        var length = parameters.Single(static member => member.Name == "Length");
        var sharedParameter = parameters.Single(static member => member.Name == "Studs at 16\"");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((length.Group, length.BuiltInParameter)).IsEqualTo(("Dimensions", "CURVE_ELEM_LENGTH"));
            await Assert.That((sharedParameter.Group, sharedParameter.BuiltInParameter)).IsEqualTo(("Structural", null));
            await Assert.That(parameters.Select(static member => member.Group!).Distinct()).IsEquivalentTo(["Constraints", "Construction", "Structural", "Dimensions", "Identity Data", "IFC Parameters", "Other"], CollectionOrdering.Matching);
            await Assert.That(result.Members.Where(static member => member.Kind is not MemberKind.Parameter && (member.Group ?? member.BuiltInParameter) is not null)).IsEmpty();
        }
    }

    [Test]
    [Arguments("Rules[\"Overlapping walls\"]")]
    [Arguments("Updaters[\"Door Mark Updater\"]")]
    [Arguments("Services[\"IFCExporterService\"]")]
    public async Task Open_RegisteredObject_ContainsSummary(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openObject.Summary).IsNotNullOrWhiteSpace();
            await Assert.That(wall.Summary).IsNull();
        }
    }

    [Test]
    public async Task GetPreview_SheetAndMaterial_ReturnsViewsAndColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var sheet = await connection.OpenAsync($"{document.GetElements("Sheets")[0].Id}", cancellationToken);
        var material = await connection.OpenAsync($"{document.GetElements("Materials")[0].Id}", cancellationToken);

        // Act
        var sheetPreview = (SheetPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = sheet.ObjectId }, cancellationToken);
        var materialPreview = (ColorPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = material.ObjectId }, cancellationToken);
        var viewports = (CollectionValue)(await connection.ReadAsync(sheet.ObjectId, cancellationToken, "GetAllViewports"))[0].Value!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((sheet.PreviewKind, material.PreviewKind)).IsEqualTo((PreviewKind.Sheet, PreviewKind.Color));
            await Assert.That((sheetPreview.WidthMillimeters, sheetPreview.HeightMillimeters)).IsEqualTo((841, 594));
            await Assert.That(sheetPreview.Viewports).IsNotEmpty();
            await Assert.That(sheetPreview.Viewports.Select(static viewport => viewport.Name)).IsEquivalentTo(viewports.FirstItems.Select(static item => item[..item.IndexOf(", ID", StringComparison.Ordinal)]));
            await Assert.That(materialPreview.Color).IsEqualTo("#AA5C46");
        }
    }

    private static Task<InspectedMember> EvaluateAsync(EmulatedConnection connection, InspectedObject inspectedObject, string memberName, string[] arguments, CancellationToken cancellationToken)
    {
        return connection.Client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = inspectedObject.ObjectId, MemberName = memberName, Arguments = arguments, IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
    }
}
