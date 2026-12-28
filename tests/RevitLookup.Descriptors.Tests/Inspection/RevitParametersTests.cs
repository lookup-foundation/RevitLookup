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

    [After(Test)]
    public void DeleteDefinitionFile()
    {
        File.Delete(_definitionFilePath);
    }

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
    public async Task GetAllInCollection_CollectionsOfWall_HaveTheOrderOfTheWall()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameterIds = GetIds(RevitParameters.GetAll(wall));
        var idsOfSet = GetIds(RevitParameters.GetAllInCollection(wall.Parameters));
        var idsOfMap = GetIds(RevitParameters.GetAllInCollection(wall.ParametersMap));
        var idsOfList = GetIds(RevitParameters.GetAllInCollection(wall.GetOrderedParameters()));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(idsOfSet.SequenceEqual(parameterIds)).IsTrue();
            await Assert.That(idsOfMap).Count().IsEqualTo(wall.ParametersMap.Size);
            await Assert.That(idsOfMap.SequenceEqual(parameterIds.Intersect(idsOfMap))).IsTrue();
            await Assert.That(idsOfList).Count().IsEqualTo(wall.GetOrderedParameters().Count);
            await Assert.That(idsOfList.SequenceEqual(parameterIds.Intersect(idsOfList))).IsTrue();
        }

        static ElementId[] GetIds(IReadOnlyList<Parameter> parameters) => [.. parameters.Select(static parameter => parameter.Id)];
    }

    [Test]
    public async Task GetAllInCollection_OtherCollections_ReturnsNoParameters()
    {
        // Arrange
        var wall = CreateWall();
        var otherWall = CreateWall();
        List<Parameter> parametersOfTwoWalls = [wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH), otherWall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH)];

        // Act
        var parameters = RevitParameters.GetAllInCollection(parametersOfTwoWalls);
        var parametersOfIds = RevitParameters.GetAllInCollection(wall.GetMaterialIds(returnPaintMaterials: false));

        // Assert
        await Assert.That(parameters).IsEmpty();
        await Assert.That(parametersOfIds).IsEmpty();
    }

    [Test]
    public async Task FindInCollection_Identifier_ReturnsParameterOfTheWall()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameter = RevitParameters.FindInCollection(wall.ParametersMap, nameof(BuiltInParameter.CURVE_ELEM_LENGTH));
        var missingParameter = RevitParameters.FindInCollection(wall.ParametersMap, "No such parameter");

        // Assert
        await Assert.That(parameter!.Id).IsEqualTo(new ElementId(BuiltInParameter.CURVE_ELEM_LENGTH));
        await Assert.That(missingParameter).IsNull();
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
    public async Task Find_SharedParametersWithSameName_SelectsEachByGuid()
    {
        // Arrange
        var wall = CreateWall();
        Guid[] guids = [BindSharedParameter(wall, "Fire compartment"), BindSharedParameter(wall, "Fire compartment")];

        // Act
        var declarations = guids.Select(guid => RevitParameters.Describe(RevitParameters.Find(wall, guid.ToString())!, wall)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(declarations.Select(static declaration => declaration.Name)).IsEquivalentTo(["Fire compartment", "Fire compartment"]);
            await Assert.That(declarations.Select(static declaration => declaration.Guid)).IsEquivalentTo(guids.Select(static guid => (Guid?)guid), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Read_ParametersOfWall_HaveTheValuesOfTheProject()
    {
        // Arrange
        var wall = CreateWall();
        var converter = new RevitUnits().CreateConverter(UnitSystem.Project, Document);

        // Act
        var length = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH), converter);
        var roomBounding = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING), converter);
        var level = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT), converter);
        var comments = RevitParameters.Read(wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS), converter);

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
