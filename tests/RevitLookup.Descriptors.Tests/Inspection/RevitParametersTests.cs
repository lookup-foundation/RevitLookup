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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Elements;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitParametersTests : DocumentTest
{
    [Test]
    public async Task Describe_Length_HasItsGroupAndIdentifier()
    {
        // Arrange
        var wall = CreateWall();
        var length = wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);

        // Act
        var declaration = RevitParameters.Describe(length, wall);

        // Assert
#if REVIT2022_OR_GREATER
        var expectedGroup = LabelUtils.GetLabelForGroup(GroupTypeId.Geometry);
#else
        var expectedGroup = LabelUtils.GetLabelFor(BuiltInParameterGroup.PG_GEOMETRY);
#endif
        await Assert.That(declaration).IsEqualTo(new InspectedMember
        {
            Kind = MemberKind.Parameter,
            Name = LabelUtils.GetLabelFor(BuiltInParameter.CURVE_ELEM_LENGTH),
            Group = expectedGroup,
            BuiltInParameter = nameof(BuiltInParameter.CURVE_ELEM_LENGTH),
            DeclaringType = "Autodesk.Revit.DB.Wall",
            ReturnType = "System.Double",
            CanWrite = false,
            State = MemberState.Pending
        });
    }

    [Test]
    public async Task GetAll_Wall_StartsWithThePropertiesPalette()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameters = RevitParameters.GetAll(wall);

        // Assert
        var visibleIds = wall.GetOrderedParameters().Select(static parameter => parameter.Id).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(parameters.Take(visibleIds.Length).Select(static parameter => parameter.Id).SequenceEqual(visibleIds)).IsTrue();
            await Assert.That(parameters).Count().IsEqualTo(wall.Parameters.Size);
        }
    }

    [Test]
    public async Task Find_IdentifierAndName_ReturnTheSameParameter()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameter = RevitParameters.Find(wall, nameof(BuiltInParameter.CURVE_ELEM_LENGTH));
        var namedParameter = RevitParameters.Find(wall, LabelUtils.GetLabelFor(BuiltInParameter.CURVE_ELEM_LENGTH));
        var missingParameter = RevitParameters.Find(wall, "No such parameter");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parameter!.Id).IsEqualTo(new ElementId(BuiltInParameter.CURVE_ELEM_LENGTH));
            await Assert.That(namedParameter!.Id).IsEqualTo(parameter.Id);
            await Assert.That(missingParameter).IsNull();
        }
    }

    [Test]
    public async Task Read_ParametersOfWall_HaveTheValuesOfTheProject()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var length = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH));
        var roomBounding = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING));
        var level = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT));
        var comments = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((QuantityValue)length).Text).IsEqualTo("3048 mm");
            await Assert.That(roomBounding).IsTypeOf<EnumValue>();
            await Assert.That(level).IsEqualTo(wall.LevelId);
            await Assert.That(((NullValue)comments).Shape).IsEqualTo(NullShape.Text);
        }
    }
}
