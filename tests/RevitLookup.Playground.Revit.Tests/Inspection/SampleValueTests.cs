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

using System.Reflection;
using System.Text.Json.Serialization;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using MemberFilter = RevitLookup.Contracts.Inspection.Members.MemberFilter;

namespace RevitLookup.Playground.Revit.Tests.Inspection;

/// <summary>
///     Lists a member of the samples for each kind of value that the window shows.
/// </summary>
internal sealed class SampleValueTests
{
    private const string Wall = "875211";
    private const string CurtainWall = "875246";
    private const string Level = "525211";
    private const string Material = "575211";
    private const string Room = "675211";
    private const string Solid = $"{Wall}.Geometry[0][0]";
    private const string RibbonButton = "Ribbon[\"Architecture\"][\"Build\"][\"Wall\"]";

    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task Read_MemberOfSample_ReturnsKindOfValue(string path, string member, Type expectedType, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var value = (await ReadAsync(connection, path, member, cancellationToken)).Value;

        // Assert
        await Assert.That(value?.GetType()).IsEqualTo(expectedType);
        await Assert.That(value!.Text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(Wall, "CurtainGrid", NullShape.Object)]
    [Arguments(Wall, "Comments", NullShape.Text)]
    [Arguments($"{Material}.Category", "LineColor", NullShape.Color)]
    public async Task Read_MemberWithoutValue_ReturnsItsShape(string path, string member, NullShape expectedShape, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var value = (await ReadAsync(connection, path, member, cancellationToken)).Value;

        // Assert
        await Assert.That((value as NullValue)?.Shape).IsEqualTo(expectedShape);
    }

    [Test]
    [Arguments(Wall, "Width", MemberState.Evaluated)]
    [Arguments(Wall, "Flip", MemberState.Deferred)]
    [Arguments("Samples[\"Sample 1\"]", "GetViewTitle", MemberState.ArgumentsRequired)]
    [Arguments(Wall, "IsValidTargetAttachment", MemberState.ArgumentsRequired)]
    [Arguments(Wall, "Dispose", MemberState.Disabled)]
    [Arguments(Wall, "GetTopFaces", MemberState.Failed)]
    public async Task Read_MemberOfSample_ReturnsState(string path, string member, MemberState expectedState, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var filter = new MemberFilter { IncludeStaticMembers = true, IncludeUnsupported = true };

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var declarations = (await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = openObject.ObjectId, Filter = filter }, cancellationToken)).Members;
        var declaration = declarations.Single(declaration => declaration.Name == member);
        var state = declaration.State is MemberState.Pending ? (await ReadAsync(connection, path, member, cancellationToken)).State : declaration.State;

        // Assert
        await Assert.That(state).IsEqualTo(expectedState);
    }

    [Test]
    [Arguments(Wall, PreviewKind.CompoundStructure)]
    [Arguments(Room, PreviewKind.RoomBoundary)]
    [Arguments("350211", PreviewKind.Shape)]
    [Arguments("750211", PreviewKind.Sheet)]
    [Arguments(Material, PreviewKind.Color)]
    [Arguments($"{RibbonButton}.Image", PreviewKind.Image)]
    public async Task Open_Sample_HasKindOfPreview(string path, PreviewKind expectedKind, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(openObject.PreviewKind).IsEqualTo(expectedKind);
    }

    [Test]
    [Arguments("350211", ShapeKind.BoundingBox)]
    [Arguments($"{Solid}.Faces[0]", ShapeKind.Face)]
    [Arguments($"{Solid}.Faces[0].Triangulate()", ShapeKind.Mesh)]
    [Arguments(Solid, ShapeKind.Solid)]
    [Arguments($"{Wall}.Location.Curve", ShapeKind.Curve)]
    [Arguments($"{Solid}.Faces[0].GetEdgesAsCurveLoops()[0]", ShapeKind.CurveLoop)]
    [Arguments($"{Wall}.Location.Curve.Origin", ShapeKind.Point)]
    public async Task GetPreview_Geometry_ReturnsKindOfShape(string path, ShapeKind expectedKind, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var preview = await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = openObject.ObjectId }, cancellationToken);

        // Assert
        await Assert.That((preview as ShapePreview)?.ShapeKind).IsEqualTo(expectedKind);
    }

    [Test]
    public async Task GetValues_ContractWithKindsOfValues_HasExampleOfEachKind()
    {
        // Arrange
        Type[] otherExamples = [typeof(NullValue), typeof(VoidValue), typeof(UnknownValue)];

        // Act
        var kinds = typeof(InspectedValue).GetCustomAttributes<JsonDerivedTypeAttribute>().Select(static attribute => attribute.DerivedType);
        var examples = GetValues().Select(static value => value.Type);

        // Assert
        await Assert.That(kinds.Except(examples)).IsEquivalentTo(otherExamples).Because("a missing value and a method without a result have their own tests");
    }

    public static IEnumerable<(string Path, string Member, Type Type, string Text)> GetValues()
    {
        yield return (Level, "Name", typeof(TextValue), "Level 1");
        yield return ("300211", "Edited by", typeof(TextValue), "");
        yield return (Wall, "Pinned", typeof(BooleanValue), "false");
        yield return (Wall, "Width", typeof(NumberValue), "0.385498687664042");
        yield return (Wall, "Unconnected Height", typeof(QuantityValue), "4250 mm");
        yield return (Wall, "Orientation", typeof(VectorValue), "-0.3420201433, -0.9396926208, 0");
        yield return ($"{Wall}.Location.Curve", "Origin", typeof(VectorValue), "95.21028111351706, 66.79715261384516, -0.8202099737532808");
        yield return (Material, "Color", typeof(ColorValue), "#AA5C46");
        yield return (Wall, "CrossSection", typeof(EnumValue), "Vertical");
        yield return ("Document", "PathName", typeof(FileValue), @"C:\Projects\Snowdon Towers Sample Architectural.rvt");
        yield return ($"{Wall}.GetOrderedParameters()[8].Definition", "GetDataType", typeof(ForgeTypeIdValue), "autodesk.spec.aec:length-1.0.0");
        yield return (Wall, "CreatedPhaseId", typeof(ObjectValue), "New Construction, ID2002");
        yield return (Wall, "GroupId", typeof(InvalidElementIdValue), "-1");
        yield return (RibbonButton, "Image", typeof(ImageValue), "16 × 16 pixels");
        yield return (Wall, "WallType", typeof(ObjectValue), "Interior - 118mm Partition, ID8300");
        yield return (CurtainWall, "CurtainGrid", typeof(ObjectValue), "CurtainGrid");
        yield return (Wall, "FindInserts", typeof(CollectionValue), "3 items");
        yield return (Wall, "GetStackedWallMemberIds", typeof(CollectionValue), "0 items");
    }

    private static async Task<InspectedMember> ReadAsync(EmulatedConnection connection, string path, string member, CancellationToken cancellationToken)
    {
        var openObject = await connection.OpenAsync(path, cancellationToken);
        var members = await connection.ReadAsync(openObject.ObjectId, cancellationToken);

        return members.Single(value => value.Name == member);
    }
}
