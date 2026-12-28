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

using LookupEngine.Abstractions.Enums;

namespace RevitLookup.Descriptors.Tests.Parameters;

internal sealed class ParameterDescriptorTests : DocumentTest
{
    private readonly string _definitionFilePath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.txt");

    [After(Test)]
    public void DeleteDefinitionFile()
    {
        File.Delete(_definitionFilePath);
    }

    [Test]
    public async Task GetDescriptor_BuiltInParameter_HasEnumerationNamesAsAliases()
    {
        // Arrange
        var parameter = CreateWall().get_Parameter(BuiltInParameter.ALL_MODEL_MARK);

        // Act
        var descriptor = RevitDescriptors.Default.GetDescriptor(parameter)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(descriptor.Name).IsEqualTo(parameter.Definition.Name);
            await Assert.That(descriptor.Aliases).Contains(nameof(BuiltInParameter.ALL_MODEL_MARK));
            await Assert.That(descriptor.Aliases).Contains(nameof(BuiltInParameter.DOOR_NUMBER)).Because("both names have the same value");
        }
    }

    [Test]
    public async Task GetDescriptor_SharedParameter_HasGuidAsAlias()
    {
        // Arrange
        var wall = CreateWall();
        var definition = CreateExternalDefinition();
        Change(() =>
        {
            var categories = Application.Create.NewCategorySet();
            categories.Insert(wall.Category);
            return Document.ParameterBindings.Insert(definition, Application.Create.NewInstanceBinding(categories));
        });

        // Act
        var descriptor = RevitDescriptors.Default.GetDescriptor(wall.get_Parameter(definition.GUID))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(descriptor.Name).IsEqualTo(definition.Name);
            await Assert.That(descriptor.Aliases).IsEquivalentTo([definition.GUID.ToString()]);
        }
    }

    [Test]
    public async Task Decompose_ExternalDefinition_AddsNoParameterToDocument()
    {
        // Arrange
        var definition = CreateExternalDefinition();

        // Act
        var decomposition = Decompose(definition);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(decomposition.GetMember("GetOrCreateRebarShapeParameterElementId").State).IsEqualTo(MemberState.Disabled);
            await Assert.That(SharedParameterElement.Lookup(Document, definition.GUID)).IsNull();
        }
    }

    private ExternalDefinition CreateExternalDefinition()
    {
        File.WriteAllText(_definitionFilePath, string.Empty);
        Application.SharedParametersFilename = _definitionFilePath;
#if REVIT2022_OR_GREATER
        var options = new ExternalDefinitionCreationOptions("Test parameter", SpecTypeId.String.Text);
#else
        var options = new ExternalDefinitionCreationOptions("Test parameter", ParameterType.Text);
#endif

        return (ExternalDefinition)Application.OpenSharedParameterFile().Groups.Create("Test group").Definitions.Create(options);
    }
}
