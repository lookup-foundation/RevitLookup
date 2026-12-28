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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class PreviewSourceExtensionsTests : DocumentTest
{
    /// <summary>
    ///     The difference in millimeters that the conversion from feet causes.
    /// </summary>
    private const double Tolerance = 1e-6;

    [Test]
    public async Task ToContract_Wall_ReturnsLayersInMillimeters()
    {
        // Arrange
        const double width = 200;
        var wall = CreateWall();
        Change(() =>
        {
            var material = (Material)Document.GetElement(Material.Create(Document, "Test material"));
            material.Color = new Color(255, 128, 0);
            var structure = CompoundStructure.CreateSingleLayerCompoundStructure(MaterialFunctionAssignment.Structure, UnitUtils.ConvertToInternalUnits(width, UnitTypeId.Millimeters), material.Id);
            wall.WallType.SetCompoundStructure(structure);

            return structure;
        });

        // Act
        var source = GetPreviewSource(wall);
        var preview = (CompoundStructurePreview)source.ToContract(Document, "d:1", "1")!;

        // Assert
        var layer = preview.Layers.Single();
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.CompoundStructure);
            await Assert.That(layer.Function).IsEqualTo(nameof(MaterialFunctionAssignment.Structure));
            await Assert.That(layer.Material).IsEqualTo("Test material");
            await Assert.That(layer.Color).IsEqualTo("#FF8000");
            await Assert.That(layer.WidthMillimeters).IsEqualTo(width).Within(Tolerance);
        }
    }

    [Test]
    public async Task ToContract_RoomBetweenFourWalls_ReturnsOnePointPerCorner()
    {
        // Arrange
        XYZ[] corners = [XYZ.Zero, new XYZ(20, 0, 0), new XYZ(20, 10, 0), new XYZ(0, 10, 0)];
        var room = Change(() =>
        {
            var level = Level.Create(Document, elevation: 0);
            for (var index = 0; index < corners.Length; index++)
            {
                Wall.Create(Document, Line.CreateBound(corners[index], corners[(index + 1) % corners.Length]), level.Id, structural: false);
            }

            Document.Regenerate();
            return Document.Create.NewRoom(level, new UV(10, 5));
        });

        // Act
        var source = GetPreviewSource(room);
        var preview = (RoomBoundaryPreview)source.ToContract(Document, "d:1", "1")!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.RoomBoundary);
            await Assert.That(preview.Loops.Single().Points).Count().IsEqualTo(corners.Length);
        }
    }

    private static PreviewSource GetPreviewSource(object value)
    {
        return ((IDescriptorPreviewer)RevitDescriptors.Default.GetDescriptor(value)!).GetPreviewSource()!;
    }
}
