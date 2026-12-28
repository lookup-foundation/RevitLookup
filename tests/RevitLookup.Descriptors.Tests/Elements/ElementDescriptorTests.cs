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
using RevitLookup.Descriptors.Hosts;
using RevitLookup.Descriptors.Views;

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

    private static string? GetRowText(Element element)
    {
        return ((IDescriptorAnnotator)RevitDescriptors.Default.GetDescriptor(element)!).RowText;
    }
}
