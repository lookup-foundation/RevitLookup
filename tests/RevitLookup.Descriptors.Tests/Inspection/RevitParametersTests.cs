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
using RevitLookup.Inspection.Values;
using TUnit.Assertions.Enums;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitParametersTests : DocumentTest
{
    private readonly string _definitionFilePath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.txt");
    private readonly RevitParameters _parameters = new(new RevitUnits());

    [After(Test)]
    public void DeleteDefinitionFile()
    {
        File.Delete(_definitionFilePath);
    }

    [Test]
    public async Task DescribeParameter_Length_HasItsGroupAndIdentifier()
    {
        // Arrange
        var wall = CreateWall();
        var length = wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);

        // Act
        var declaration = _parameters.DescribeParameter(length, wall);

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
    public async Task GetParameters_Wall_StartsWithThePropertiesPalette()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameters = _parameters.GetParameters(wall).Cast<Parameter>().ToArray();

        // Assert
        var visibleIds = wall.GetOrderedParameters().Select(static parameter => parameter.Id).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(parameters.Take(visibleIds.Length).Select(static parameter => parameter.Id).SequenceEqual(visibleIds)).IsTrue();
            await Assert.That(parameters).Count().IsEqualTo(wall.Parameters.Size);
        }
    }

    [Test]
    public async Task GetParameters_CollectionsOfWall_HaveTheOrderOfTheWall()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameterIds = GetIds(_parameters.GetParameters(wall));
        var idsOfSet = GetIds(_parameters.GetParameters(wall.Parameters));
        var idsOfMap = GetIds(_parameters.GetParameters(wall.ParametersMap));
        var idsOfList = GetIds(_parameters.GetParameters(wall.GetOrderedParameters()));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(idsOfSet.SequenceEqual(parameterIds)).IsTrue();
            await Assert.That(idsOfMap).Count().IsEqualTo(wall.ParametersMap.Size);
            await Assert.That(idsOfMap.SequenceEqual(parameterIds.Intersect(idsOfMap))).IsTrue();
            await Assert.That(idsOfList).Count().IsEqualTo(wall.GetOrderedParameters().Count);
            await Assert.That(idsOfList.SequenceEqual(parameterIds.Intersect(idsOfList))).IsTrue();
        }

        static ElementId[] GetIds(IReadOnlyList<object> parameters)
        {
            return [.. parameters.Cast<Parameter>().Select(static parameter => parameter.Id)];
        }
    }

    [Test]
    public async Task GetParameters_OtherCollections_ReturnsNoParameters()
    {
        // Arrange
        var wall = CreateWall();
        var otherWall = CreateWall();
        List<Parameter> parametersOfTwoWalls = [wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH), otherWall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH)];

        // Act
        var parameters = _parameters.GetParameters(parametersOfTwoWalls);
        var parametersOfIds = _parameters.GetParameters(wall.GetMaterialIds(returnPaintMaterials: false));

        // Assert
        await Assert.That(parameters).IsEmpty();
        await Assert.That(parametersOfIds).IsEmpty();
    }

    [Test]
    public async Task FindParameter_CollectionAndIdentifier_ReturnsParameterOfTheWall()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameter = (Parameter?)_parameters.FindParameter(wall.ParametersMap, nameof(BuiltInParameter.CURVE_ELEM_LENGTH));
        var missingParameter = _parameters.FindParameter(wall.ParametersMap, "No such parameter");

        // Assert
        await Assert.That(parameter!.Id).IsEqualTo(new ElementId(BuiltInParameter.CURVE_ELEM_LENGTH));
        await Assert.That(missingParameter).IsNull();
    }

    [Test]
    public async Task FindParameter_IdentifierAndName_ReturnTheSameParameter()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameter = (Parameter?)_parameters.FindParameter(wall, nameof(BuiltInParameter.CURVE_ELEM_LENGTH));
        var namedParameter = (Parameter?)_parameters.FindParameter(wall, LabelUtils.GetLabelFor(BuiltInParameter.CURVE_ELEM_LENGTH));
        var missingParameter = _parameters.FindParameter(wall, "No such parameter");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parameter!.Id).IsEqualTo(new ElementId(BuiltInParameter.CURVE_ELEM_LENGTH));
            await Assert.That(namedParameter!.Id).IsEqualTo(parameter.Id);
            await Assert.That(missingParameter).IsNull();
        }
    }

    [Test]
    public async Task FindParameter_SharedParametersWithSameName_SelectsEachByGuid()
    {
        // Arrange
        var wall = CreateWall();
        Guid[] guids = [BindSharedParameter(wall, "Fire compartment"), BindSharedParameter(wall, "Fire compartment")];

        // Act
        var declarations = guids.Select(guid => _parameters.DescribeParameter(_parameters.FindParameter(wall, guid.ToString())!, wall)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(declarations.Select(static declaration => declaration.Name)).IsEquivalentTo(["Fire compartment", "Fire compartment"]);
            await Assert.That(declarations.Select(static declaration => declaration.Guid)).IsEquivalentTo(guids.Select(static guid => (Guid?)guid), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task ReadParameter_ParametersOfWall_HaveTheValuesOfTheProject()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var length = _parameters.ReadParameter(wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH), UnitSystem.Project);
        var roomBounding = _parameters.ReadParameter(wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING), UnitSystem.Project);
        var level = _parameters.ReadParameter(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT), UnitSystem.Project);
        var comments = _parameters.ReadParameter(wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS), UnitSystem.Project);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((QuantityValue)length).Text).IsEqualTo("3048 mm");
            await Assert.That(roomBounding).IsTypeOf<EnumValue>();
            await Assert.That(level).IsEqualTo(wall.LevelId);
            await Assert.That(((NullValue)comments).Shape).IsEqualTo(NullShape.Text);
        }
    }

    // A definition file rejects a second parameter with the same name, therefore each parameter has a new file
    private Guid BindSharedParameter(Wall wall, string name)
    {
        File.WriteAllText(_definitionFilePath, string.Empty);
        Application.SharedParametersFilename = _definitionFilePath;
#if REVIT2022_OR_GREATER
        var options = new ExternalDefinitionCreationOptions(name, SpecTypeId.String.Text);
#else
        var options = new ExternalDefinitionCreationOptions(name, ParameterType.Text);
#endif
        var definition = (ExternalDefinition)Application.OpenSharedParameterFile().Groups.Create("Test group").Definitions.Create(options);

        Change(() =>
        {
            var categories = Application.Create.NewCategorySet();
            categories.Insert(wall.Category);

            return Document.ParameterBindings.Insert(definition, Application.Create.NewInstanceBinding(categories));
        });

        return definition.GUID;
    }
}
