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

using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.Objects;
using TUnit.Assertions.Enums;

namespace RevitLookup.Descriptors.Tests.Inspection.Elements;

internal sealed class RevitParametersTests : DocumentTest
{
    private readonly string _definitionFilePath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.txt");
    private readonly RevitParameters _parameters = new();

    [After(Test)]
    public void DeleteDefinitionFile()
    {
        File.Delete(_definitionFilePath);
    }

    [Test]
    public async Task GetDefinition_Length_HasItsGroupAndIdentifier()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var definition = _parameters.GetDefinition(wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH));

        // Assert
#if REVIT2022_OR_GREATER
        var expectedGroup = LabelUtils.GetLabelForGroup(GroupTypeId.Geometry);
#else
        var expectedGroup = LabelUtils.GetLabelFor(BuiltInParameterGroup.PG_GEOMETRY);
#endif
        await Assert.That(definition).IsEqualTo(new ParameterDefinition(expectedGroup, nameof(BuiltInParameter.CURVE_ELEM_LENGTH), Guid: null, ParameterStorage.Number, typeof(double), IsReadOnly: true));
    }

    [Test]
    public async Task GetVisibleParameters_Wall_ReturnsTheOrderOfThePropertiesPalette()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var visibleParameters = _parameters.GetVisibleParameters(wall);
        var parameters = _parameters.GetParameters(wall);

        // Assert
        await Assert.That(visibleParameters.Select(_parameters.GetId)).IsEquivalentTo(wall.GetOrderedParameters().Select(static parameter => parameter.Id.ToInt64()), CollectionOrdering.Matching);
        await Assert.That(parameters).Count().IsEqualTo(wall.Parameters.Size);
    }

    [Test]
    public async Task GetCollectionParameters_CollectionsOfWall_ReturnsTheirItems()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var countOfSet = _parameters.GetCollectionParameters(wall.Parameters).Count;
        var countOfMap = _parameters.GetCollectionParameters(wall.ParametersMap).Count;
        var countOfList = _parameters.GetCollectionParameters(wall.GetOrderedParameters()).Count;
        var countOfIds = _parameters.GetCollectionParameters(wall.GetMaterialIds(returnPaintMaterials: false)).Count;

        // Assert
        await Assert.That((countOfSet, countOfMap, countOfList, countOfIds)).IsEqualTo((wall.Parameters.Size, wall.ParametersMap.Size, wall.GetOrderedParameters().Count, 0));
    }

    [Test]
    public async Task FindParameter_IdentifierAndName_ReturnTheSameParameter()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var parameter = (Parameter?)_parameters.FindBuiltInParameter(wall, _parameters.ParseBuiltInParameter("curve_elem_length")!);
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
    [Arguments("No such parameter")]
    [Arguments("1")]
    [Arguments("INVALID")]
    public async Task ParseBuiltInParameter_OtherText_ReturnsNull(string name)
    {
        // Act
        var builtInParameter = _parameters.ParseBuiltInParameter(name);

        // Assert
        await Assert.That(builtInParameter).IsNull();
    }

    [Test]
    public async Task FindSharedParameter_TwoParametersWithSameName_SelectsEachByGuid()
    {
        // Arrange
        var wall = CreateWall();
        Guid[] guids = [BindSharedParameter(wall, "Fire compartment"), BindSharedParameter(wall, "Fire compartment")];

        // Act
        var foundGuids = guids.Select(guid => _parameters.GetDefinition(_parameters.FindSharedParameter(wall, guid)!).Guid);
        var parameters = _parameters.FindParameters(wall, "Fire compartment");

        // Assert
        await Assert.That(foundGuids).IsEquivalentTo(guids.Select(static guid => (Guid?)guid), CollectionOrdering.Matching);
        await Assert.That(parameters).Count().IsEqualTo(2);
    }

    [Test]
    public async Task ReadContent_ParametersOfWall_HaveTheValuesOfRevit()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var length = _parameters.ReadContent(wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH));
        var roomBounding = _parameters.ReadContent(wall.get_Parameter(BuiltInParameter.WALL_ATTR_ROOM_BOUNDING));
        var level = _parameters.ReadContent(wall.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT));
        var comments = _parameters.ReadContent(wall.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(length).IsEqualTo(new ParameterContent(ParameterStorage.Number, wall.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH).AsDouble(), SpecTypeId.Length));
            await Assert.That(roomBounding).IsEqualTo(new ParameterContent(ParameterStorage.YesNo, 1, Specification: null));
            await Assert.That(level).IsEqualTo(new ParameterContent(ParameterStorage.ElementId, wall.LevelId, Specification: null));
            await Assert.That(comments).IsEqualTo(new ParameterContent(ParameterStorage.Text, Value: null, Specification: null));
        }
    }

    [Test]
    [Arguments("1500.5")]
    [Arguments("1500,5")]
    [Arguments("1500.5 mm")]
    public async Task TryParseNumber_ProjectWithDecimalComma_AcceptsPointAndComma(string text)
    {
        // Arrange
        var offset = CreateWall().get_Parameter(BuiltInParameter.WALL_BASE_OFFSET);

        Change(() =>
        {
            var units = Document.GetUnits();
            units.DigitGroupingSymbol = DigitGroupingSymbol.Dot;
            units.DecimalSymbol = DecimalSymbol.Comma;
            Document.SetUnits(units);

            return true;
        });

        // Act
        var isNumber = _parameters.TryParseNumber(offset, SpecTypeId.Length, text, out var number, out _);

        // Assert
        await Assert.That(isNumber).IsTrue();
        await Assert.That(number).IsEqualTo(1500.5 / 304.8).Within(1e-9);
    }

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
