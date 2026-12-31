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

using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Previews;
using RevitLookup.Inspection.Values;
using TUnit.Assertions.Enums;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class PreviewSourceExtensionsTests : DocumentTest
{
    /// <summary>
    ///     The difference in millimeters that the conversion from feet causes.
    /// </summary>
    private const double Tolerance = 1e-6;

    private readonly QuantityConverter<Document> _converter = new(new RevitUnits(), document: null, UnitSystem.Metric);

    [Test]
    public async Task ToContract_Wall_ReturnsLayersInMillimeters()
    {
        // Arrange
        const double width = 200;
        var wall = CreateWall();
        var material = CreateMaterial();
        Change(() =>
        {
            var structure = CompoundStructure.CreateSingleLayerCompoundStructure(MaterialFunctionAssignment.Structure, UnitUtils.ConvertToInternalUnits(width, UnitTypeId.Millimeters), material.Id);
            wall.WallType.SetCompoundStructure(structure);

            return structure;
        });

        // Act
        var source = GetPreviewSource(wall);
        var preview = (CompoundStructurePreview)source.ToContract(Document, "d:1", "1", _converter)!;

        // Assert
        var layer = preview.Layers.Single();
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.CompoundStructure);
            await Assert.That(layer.Function).IsEqualTo(nameof(MaterialFunctionAssignment.Structure));
            await Assert.That(layer.Material).IsEqualTo("Test material");
            await Assert.That(layer.MaterialElement).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = material.Id.ToInt64() });
            await Assert.That(layer.Color).IsEqualTo("#FF8000");
            await Assert.That(layer.WidthMillimeters).IsEqualTo(width).Within(Tolerance);
            await Assert.That(layer.Width.Text).IsEqualTo("200 mm");
            await Assert.That(preview.Width.Text).IsEqualTo("200 mm");
        }
    }

    [Test]
    public async Task ToContract_RoomBetweenFourWalls_ReturnsOneSegmentPerWall()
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
        var preview = (RoomBoundaryPreview)source.ToContract(Document, "d:1", "1", _converter)!;

        // Assert
        var segments = preview.Loops.Single().Segments;
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.RoomBoundary);
            await Assert.That(segments).Count().IsEqualTo(corners.Length);
            await Assert.That(preview.Area.InternalValue).IsEqualTo(room.Area);
            await Assert.That(preview.Area.Unit).IsEqualTo("m²");
            await Assert.That(segments.Select(static segment => segment.Points.Count)).IsEquivalentTo([2, 2, 2, 2]);
            await Assert.That(segments[0].Points[^1].XMillimeters).IsEqualTo(segments[1].Points[0].XMillimeters).Within(Tolerance);
            await Assert.That(segments[0].Points[^1].YMillimeters).IsEqualTo(segments[1].Points[0].YMillimeters).Within(Tolerance);
        }
    }

    [Test]
    public async Task ToContract_RotatedBox_ReturnsPositiveSizes()
    {
        // Arrange
        var box = new BoundingBoxXYZ { Min = XYZ.Zero, Max = new XYZ(1, 2, 3), Transform = Transform.CreateRotation(XYZ.BasisZ, Math.PI) };

        // Act
        var preview = (ShapePreview)GetPreviewSource(box).ToContract(Document, "d:1", "1", _converter)!;

        // Assert
        await Assert.That(preview.Size!.Select(static size => Math.Round(size.InternalValue, 9))).IsEquivalentTo([1.0, 2.0, 3.0], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ToContract_Material_ReturnsItsColor()
    {
        // Arrange
        var material = CreateMaterial();

        // Act
        var source = GetPreviewSource(material);
        var preview = source.ToContract(Document, "d:1", "1", _converter);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.Color);
            await Assert.That(preview).IsEqualTo(new ColorPreview { Color = "#FF8000" });
        }
    }

    [Test]
    public async Task ToContract_SheetWithView_ReturnsThePlaceOfTheView()
    {
        // Arrange
        var sheet = Change(() =>
        {
            var viewType = new FilteredElementCollector(Document)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .First(static viewType => viewType.ViewFamily is ViewFamily.Drafting);
            var view = ViewDrafting.Create(Document, viewType.Id);
            view.Name = "Section detail";
            Document.Create.NewDetailCurve(view, Line.CreateBound(XYZ.Zero, new XYZ(10, 10, 0)));

            var viewSheet = ViewSheet.Create(Document, ElementId.InvalidElementId);
            Viewport.Create(Document, viewSheet.Id, view.Id, XYZ.Zero);

            return viewSheet;
        });

        // Act
        var source = GetPreviewSource(sheet);
        var preview = (SheetPreview)source.ToContract(Document, "d:1", "1", _converter)!;

        // Assert
        var viewport = preview.Viewports.Single();
        using (Assert.Multiple())
        {
            await Assert.That(source.Kind).IsEqualTo(PreviewKind.Sheet);
            await Assert.That(preview.WidthMillimeters).IsPositive();
            await Assert.That(preview.HeightMillimeters).IsPositive();
            await Assert.That(preview.Width.Value).IsEqualTo(preview.WidthMillimeters).Within(Tolerance);
            await Assert.That(preview.Height.Value).IsEqualTo(preview.HeightMillimeters).Within(Tolerance);
            await Assert.That(viewport.Name).IsEqualTo("Section detail");
            await Assert.That(viewport.WidthMillimeters).IsPositive();
            await Assert.That(viewport.HeightMillimeters).IsPositive();
        }
    }

    private Material CreateMaterial()
    {
        return Change(() =>
        {
            var material = (Material)Document.GetElement(Material.Create(Document, "Test material"));
            material.Color = new Color(255, 128, 0);

            return material;
        });
    }

    private static PreviewSource GetPreviewSource(object value)
    {
        return ((IDescriptorPreviewer)RevitDescriptors.Default.GetDescriptor(value)!).GetPreviewSource()!;
    }
}
