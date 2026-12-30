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

using LookupEngine.Abstractions.Decomposition;
using LookupEngine.Abstractions.Enums;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Hosts;
using RevitLookup.Descriptors.Views;
using TUnit.Assertions.Enums;

namespace RevitLookup.Descriptors.Tests.Elements;

internal sealed class ElementDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_Wall_HasNameWithId()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var decomposition = Decompose(wall);

        // Assert
        await Assert.That(decomposition.Name).IsEqualTo($"{wall.Name}, ID{wall.Id}");
    }

    [Test]
    [Arguments(ViewType.FloorPlan)]
    [Arguments(ViewType.DrawingSheet)]
    [Arguments(ViewType.Schedule)]
    [Arguments(ViewType.Undefined)]
    public async Task Decompose_View_HasTitleWithId(ViewType viewType)
    {
        // Arrange
        var view = Change(() => CreateView(viewType));

        // Act
        var decomposition = Decompose(view);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(decomposition.Name).IsEqualTo($"{view.Title}, ID{view.Id}");
            await Assert.That(view.Title).Contains(view.Name).And.IsNotEqualTo(view.Name);
        }
    }

    [Test]
    public async Task Decompose_Wall_HasExtensionsOfEachDescribedType()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var decomposition = Decompose(wall);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(decomposition.GetMember("IsJoinAllowedAtEnd").DeclaringTypeName).IsEqualTo(nameof(Wall));
            await Assert.That(decomposition.GetMember(nameof(HostObjectUtils.GetSideFaces)).DeclaringTypeName).IsEqualTo(nameof(HostObject));
            await Assert.That(decomposition.GetMember("CanBeDeleted").DeclaringTypeName).IsEqualTo(nameof(Element));
        }
    }

    [Test]
    public async Task Decompose_Wall_DisablesDispose()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var decomposition = Decompose(wall);

        // Assert
        await Assert.That(decomposition.GetMembers(nameof(Element.Dispose)).Select(static member => member.State)).All(static state => state == MemberState.Disabled);
    }

    [Test]
    public async Task Decompose_WallInDocumentWithoutView_HasNoValueForActiveView()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var isHidden = Decompose(wall).GetMember(nameof(Element.IsHidden));

        // Assert
        await Assert.That((IEnumerable<IVariant>)isHidden.Value.RawValue!).IsEmpty().Because("Revit has no active view without its interface");
    }

    [Test]
    public async Task Decompose_MemberWithSeveralArguments_NamesVariantsByArguments()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var joins = (IEnumerable<IVariant>)Decompose(wall).GetMember("IsJoinAllowedAtEnd").Value.RawValue!;
        var types = (IEnumerable<IVariant>)Decompose(Document).GetMember(nameof(Document.GetDefaultElementTypeId)).Value.RawValue!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(joins.Select(static join => join.Description!)).IsEquivalentTo(["Start", "End"]);
            await Assert.That(types.Select(static type => type.Description!)).ContainsOnly(static name => Enum.GetNames(typeof(ElementTypeGroup)).Contains(name));
        }
    }

    [Test]
    public async Task Decompose_PaintedWall_NamesVariantsByMaterials()
    {
        // Arrange
        var wall = CreateWall();
        var brickId = Change(() => PrepareMaterials(wall));

        // Act
        var decomposition = Decompose(wall);
        var areas = decomposition.GetVariants(nameof(Element.GetMaterialArea));
        var volumes = decomposition.GetVariants(nameof(Element.GetMaterialVolume));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(areas.Select(static area => area.Description!)).IsEquivalentTo(["Brick", "Plaster, paint"], CollectionOrdering.Matching);
            await Assert.That(areas[0].Value).IsEqualTo(wall.GetMaterialArea(brickId, usePaintMaterial: false));
            await Assert.That(volumes.Select(static volume => volume.Description!)).IsEquivalentTo(["Brick"]);
            await Assert.That(volumes[0].Value).IsEqualTo(wall.GetMaterialVolume(brickId));
        }
    }

    [Test]
    public async Task GetTitle_MissingElement_ReturnsId()
    {
        // Arrange
        var wall = CreateWall();
        var wallId = wall.Id;
        var title = ElementDescriptor.GetTitle(Document, wallId);

        // Act
        Change(() => Document.Delete(wallId));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).EndsWith($", ID{wallId}");
            await Assert.That(ElementDescriptor.GetTitle(Document, wallId)).IsEqualTo($"ID{wallId}");
        }
    }

    [Test]
    public async Task Decompose_MemberWithElementId_ReturnsElement()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var decomposition = Decompose(wall);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(decomposition.GetMember(nameof(Element.LevelId)).Value.RawValue).IsTypeOf<Level>();
            await Assert.That(decomposition.GetMember(nameof(Element.Id)).Value.RawValue).IsTypeOf<ElementId>().Because("the member contains the ID of the object itself");
            await Assert.That(decomposition.GetMember(nameof(Element.OwnerViewId)).Value.RawValue).IsTypeOf<ElementId>().Because("a wall has no owner view");
        }
    }

    [Test]
    public async Task GetDescriptor_Element_HasIdAsAlias()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var descriptor = RevitDescriptors.Default.GetDescriptor(wall);

        // Assert
        await Assert.That(descriptor!.Aliases).IsEquivalentTo([wall.Id.ToString()]);
    }

    [Test]
    public async Task GetDescriptor_DerivedType_ReturnsNearestDescriptor()
    {
        // Arrange
        var wall = CreateWall();
        var level = Document.GetElement(wall.LevelId);

        // Act
        var wallDescriptor = RevitDescriptors.Default.GetDescriptor(wall);
        var levelDescriptor = RevitDescriptors.Default.GetDescriptor(level);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallDescriptor).IsTypeOf<WallDescriptor>();
            await Assert.That(levelDescriptor).IsTypeOf<DatumPlaneDescriptor>();
        }
    }

    [Test]
    public async Task RowText_TwoWallsOfOneType_Differs()
    {
        // Arrange
        var wall = CreateWall();
        var neighbor = CreateWall();

        // Act
        var wallText = GetRowText(wall);
        var neighborText = GetRowText(neighbor);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(neighbor.Name).IsEqualTo(wall.Name);
            await Assert.That(wallText).IsEqualTo(wall.Id.ToString());
            await Assert.That(neighborText).IsEqualTo(neighbor.Id.ToString());
        }
    }

    [Test]
    public async Task RowText_WallWithMark_ReturnsMark()
    {
        // Arrange
        const string mark = "W-01";
        var wall = CreateWall();
        Change(() => wall.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(mark));

        // Act
        var rowText = GetRowText(wall);

        // Assert
        await Assert.That(rowText).IsEqualTo(mark);
    }

    /// <summary>
    ///     Creates a wall type with one layer of brick and paints the exterior face of the wall with plaster.
    /// </summary>
    /// <returns>The ID of the brick.</returns>
    private ElementId PrepareMaterials(Wall wall)
    {
        var brickId = Material.Create(Document, "Brick");
        var plasterId = Material.Create(Document, "Plaster");

        var wallType = (WallType)wall.WallType.Duplicate("Brick wall");
        wallType.SetCompoundStructure(CompoundStructure.CreateSingleLayerCompoundStructure(MaterialFunctionAssignment.Structure, width: 1, brickId));
        wall.WallType = wallType;
        Document.Regenerate();

        var faceReference = HostObjectUtils.GetSideFaces(wall, ShellLayerType.Exterior)[0];
        Document.Paint(wall.Id, (Face)wall.GetGeometryObjectFromReference(faceReference), plasterId);

        return brickId;
    }

    private static string? GetRowText(Element element)
    {
        return ((IDescriptorAnnotator)RevitDescriptors.Default.GetDescriptor(element)!).RowText;
    }

    /// <summary>
    ///     Creates a view of a type, or a template from a floor plan if the type is <see cref="ViewType.Undefined" />.
    /// </summary>
    private View CreateView(ViewType viewType)
    {
        if (viewType is ViewType.DrawingSheet)
        {
            return ViewSheet.Create(Document, ElementId.InvalidElementId);
        }

        if (viewType is ViewType.Schedule)
        {
            return ViewSchedule.CreateSchedule(Document, new ElementId(BuiltInCategory.OST_Walls));
        }

        var familyType = new FilteredElementCollector(Document).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>().First(static familyType => familyType.ViewFamily == ViewFamily.FloorPlan);
        var plan = ViewPlan.Create(Document, familyType.Id, Level.Create(Document, elevation: 0).Id);

        return viewType is ViewType.Undefined ? plan.CreateViewTemplate() : plan;
    }
}
